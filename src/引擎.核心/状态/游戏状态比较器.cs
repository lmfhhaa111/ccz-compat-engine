using System.Security.Cryptography;
using System.Text.Json;
using 引擎.数据.模组包;

namespace 引擎.核心.状态;

public static class 游戏状态比较器
{
    public static 游戏状态摘要 生成摘要(游戏状态 状态)
    {
        var 字节 = 模组包Json.序列化(状态);
        return new 游戏状态摘要(
            Convert.ToHexStringLower(SHA256.HashData(字节)),
            字节.LongLength,
            状态.身份与版本.本局ID,
            状态.身份与版本.状态代次,
            状态.游戏时钟.累计兼容时间格,
            状态.剧本解释器.剧本文件,
            状态.剧本解释器.场景号,
            状态.剧本解释器.段号,
            状态.剧本解释器.当前命令全局序号,
            状态.R剧情场景.自由R取得控制权,
            状态.战场.进行中,
            状态.战场.回合,
            状态.战场.当前选择记录号);
    }

    public static 状态差分报告 比较(游戏状态 甲, 游戏状态 乙)
    {
        var 甲字节 = 模组包Json.序列化(甲);
        var 乙字节 = 模组包Json.序列化(乙);
        using var 甲文档 = JsonDocument.Parse(甲字节);
        using var 乙文档 = JsonDocument.Parse(乙字节);
        var 差异 = new List<状态字段差异>();
        比较元素("$", 甲文档.RootElement, 乙文档.RootElement, 差异);
        return new 状态差分报告(
            Convert.ToHexStringLower(SHA256.HashData(甲字节)),
            Convert.ToHexStringLower(SHA256.HashData(乙字节)),
            差异);
    }

    private static void 比较元素(
        string 路径,
        JsonElement 甲,
        JsonElement 乙,
        List<状态字段差异> 差异)
    {
        if (甲.ValueKind != 乙.ValueKind)
        {
            差异.Add(new 状态字段差异(路径, 显示(甲), 显示(乙)));
            return;
        }

        if (甲.ValueKind == JsonValueKind.Object)
        {
            var 甲属性 = 甲.EnumerateObject().ToDictionary(项 => 项.Name, StringComparer.Ordinal);
            var 乙属性 = 乙.EnumerateObject().ToDictionary(项 => 项.Name, StringComparer.Ordinal);
            foreach (var 名称 in 甲属性.Keys.Concat(乙属性.Keys).Distinct().Order(StringComparer.Ordinal))
            {
                var 有甲 = 甲属性.TryGetValue(名称, out var 甲值);
                var 有乙 = 乙属性.TryGetValue(名称, out var 乙值);
                if (!有甲 || !有乙)
                {
                    差异.Add(new 状态字段差异(
                        $"{路径}.{名称}",
                        有甲 ? 显示(甲值.Value) : "<缺少>",
                        有乙 ? 显示(乙值.Value) : "<缺少>"));
                    continue;
                }

                比较元素($"{路径}.{名称}", 甲值.Value, 乙值.Value, 差异);
            }

            return;
        }

        if (甲.ValueKind == JsonValueKind.Array)
        {
            var 甲数组 = 甲.EnumerateArray().ToArray();
            var 乙数组 = 乙.EnumerateArray().ToArray();
            var 数量 = Math.Max(甲数组.Length, 乙数组.Length);
            for (var i = 0; i < 数量; i += 1)
            {
                if (i >= 甲数组.Length || i >= 乙数组.Length)
                {
                    差异.Add(new 状态字段差异(
                        $"{路径}[{i}]",
                        i < 甲数组.Length ? 显示(甲数组[i]) : "<缺少>",
                        i < 乙数组.Length ? 显示(乙数组[i]) : "<缺少>"));
                    continue;
                }

                比较元素($"{路径}[{i}]", 甲数组[i], 乙数组[i], 差异);
            }

            return;
        }

        if (!JsonElement.DeepEquals(甲, 乙))
        {
            差异.Add(new 状态字段差异(路径, 显示(甲), 显示(乙)));
        }
    }

    private static string 显示(JsonElement 值)
    {
        var 文本 = 值.GetRawText();
        return 文本.Length <= 160 ? 文本 : $"{文本[..157]}...";
    }
}

public sealed record 游戏状态摘要(
    string 状态SHA256,
    long 状态字节数,
    Guid 本局ID,
    long 状态代次,
    long 游戏内时间格,
    string 剧本文件,
    int 场景号,
    int 段号,
    int 当前命令全局序号,
    bool 自由R取得控制权,
    bool 战斗中,
    int 战斗回合,
    int? 当前战场记录号);

public sealed record 状态差分报告(
    string 甲状态SHA256,
    string 乙状态SHA256,
    IReadOnlyList<状态字段差异> 差异)
{
    public bool 完全一致 => 差异.Count == 0;
}

public sealed record 状态字段差异(
    string 字段路径,
    string 甲值,
    string 乙值);
