using System.Globalization;
using System.Security.Cryptography;
using 引擎.核心.模组;
using 引擎.核心.状态;
using 引擎.数据.模组包;

namespace 引擎.战斗;

/// <summary>
/// 直接从模组包里的Hitarea.e5解码结果读取普通攻击和施法范围。
/// 每隔8像素代表一个战场格，颜色58是原点，颜色38和40是可选格。
/// </summary>
public sealed class 第一阶段攻击范围模板
{
    private const int 模板宽 = 64;
    private const int 模板高 = 64;
    private const int 单格像素 = 8;
    private readonly Dictionary<int, HashSet<坐标>> 范围;
    private readonly Dictionary<int, 坐标[]> 排序偏移;

    public 第一阶段攻击范围模板(只读模组包 模组)
    {
        ArgumentNullException.ThrowIfNull(模组);
        var 索引 = 模组.读取已核对Json<E5资源索引>("数据/E5资源索引.json");
        var 资源 = 索引.资源
            .Where(项 => string.Equals(
                项.来源文件,
                "Hitarea.e5",
                StringComparison.OrdinalIgnoreCase))
            .OrderBy(项 => 项.条目号)
            .ToArray();
        if (资源.Length == 0)
        {
            throw new InvalidDataException("模组包没有Hitarea.e5攻击范围资源。");
        }

        var 文件缓存 = new Dictionary<string, byte[]>(StringComparer.OrdinalIgnoreCase);
        var 结果 = new Dictionary<int, HashSet<坐标>>();
        var 排序结果 = new Dictionary<int, 坐标[]>();
        for (var 下标 = 0; 下标 < 资源.Length; 下标 += 1)
        {
            var 当前 = 资源[下标];
            if (当前.条目号 != 下标)
            {
                throw new InvalidDataException(
                    $"Hitarea.e5攻击范围条目不连续：应为{下标}，实际为{当前.条目号?.ToString(CultureInfo.InvariantCulture) ?? "空"}。");
            }

            核对尺寸(当前, 下标);
            var 片段 = 当前.二进制片段.Single(项 => 项.名称 == "帧像素");
            if (!文件缓存.TryGetValue(片段.相对路径, out var 汇总))
            {
                汇总 = 模组.读取已核对资源(片段.相对路径);
                文件缓存.Add(片段.相对路径, 汇总);
            }

            if (片段.文件内偏移 < 0
                || 片段.文件内偏移 > int.MaxValue
                || 片段.字节数 != 模板宽 * 模板高
                || 片段.文件内偏移 + 片段.字节数 > 汇总.LongLength)
            {
                throw new InvalidDataException($"Hitarea.e5攻击范围模板{下标}的像素片段越界或尺寸错误。");
            }

            var 像素 = 汇总.AsSpan((int)片段.文件内偏移, 片段.字节数);
            var 实际摘要 = Convert.ToHexStringLower(SHA256.HashData(像素));
            if (!string.Equals(实际摘要, 片段.SHA256, StringComparison.OrdinalIgnoreCase))
            {
                throw new InvalidDataException($"Hitarea.e5攻击范围模板{下标}的像素摘要不一致。");
            }

            var 偏移 = 解码单张模板(像素, 下标);
            结果.Add(下标, 偏移.ToHashSet());
            排序结果.Add(下标, 偏移);
        }

        范围 = 结果;
        排序偏移 = 排序结果;
    }

    public int 模板数 => 范围.Count;

    public bool 包含(int 模板号, 坐标 攻击点, 坐标 目标点)
    {
        if (!范围.TryGetValue(模板号, out var 当前))
        {
            throw new InvalidDataException($"Hitarea.e5没有攻击范围模板{模板号}。");
        }

        return 当前.Contains(new 坐标(目标点.X - 攻击点.X, 目标点.Y - 攻击点.Y));
    }

    public IReadOnlyList<坐标> 取得偏移(int 模板号)
    {
        if (!排序偏移.TryGetValue(模板号, out var 当前))
        {
            throw new InvalidDataException($"Hitarea.e5没有攻击范围模板{模板号}。");
        }

        return 当前;
    }

    private static 坐标[] 解码单张模板(ReadOnlySpan<byte> 像素, int 模板号)
    {
        var 原点 = new List<坐标>();
        var 范围格 = new List<坐标>();
        for (var y = 0; y < 模板高; y += 单格像素)
        {
            for (var x = 0; x < 模板宽; x += 单格像素)
            {
                var 颜色 = 像素[y * 模板宽 + x];
                if (颜色 == 58)
                {
                    原点.Add(new 坐标(x, y));
                }

                if (颜色 is 38 or 40)
                {
                    范围格.Add(new 坐标(x, y));
                }
            }
        }

        // 当前资源第10张把整张8×8格都标成范围色，因此没有单独留下
        // 原点色。原程序和既有静态解析均以中央(32,32)作为它的原点。
        if (原点.Count == 0 && 模板号 == 10)
        {
            原点.Add(new 坐标(32, 32));
        }

        if (原点.Count != 1)
        {
            throw new InvalidDataException(
                $"Hitarea.e5攻击范围模板{模板号}没有唯一原点，实际找到{原点.Count}个。");
        }

        var 中心 = 原点[0];
        return 范围格
            .Select(项 => new 坐标(
                (项.X - 中心.X) / 单格像素,
                (项.Y - 中心.Y) / 单格像素))
            .ToArray();
    }

    private static void 核对尺寸(E5资源索引项 资源, int 模板号)
    {
        if (!读取整数属性(资源, "帧宽", out var 宽)
            || !读取整数属性(资源, "帧高", out var 高)
            || !读取整数属性(资源, "帧数", out var 帧数)
            || 宽 != 模板宽
            || 高 != 模板高
            || 帧数 != 1)
        {
            throw new InvalidDataException(
                $"Hitarea.e5攻击范围模板{模板号}不是预期的64×64单帧资源。");
        }
    }

    private static bool 读取整数属性(E5资源索引项 资源, string 名称, out int 值)
    {
        值 = 0;
        return 资源.属性.TryGetValue(名称, out var 文本)
            && int.TryParse(文本, NumberStyles.Integer, CultureInfo.InvariantCulture, out 值);
    }
}
