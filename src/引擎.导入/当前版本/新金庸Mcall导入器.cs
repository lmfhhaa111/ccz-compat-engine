using System.Security.Cryptography;
using 引擎.导入.原始格式;
using 引擎.数据.导入诊断;
using 引擎.数据.原始格式;

namespace 引擎.导入.当前版本;

public static class 新金庸Mcall导入器
{
    private static readonly Mcall规格[] 规格表 =
    [
        new(0, "d124aca9a1adfd0f89c7fe96f91f6853645b2be5e14ebe4108bc189fd1db88d4", 25, 25, 25, 1, 100, 240, 240, 16),
        new(1, "3829204cd6843fb9bffa6a7d4ecbddc27d19fbe0ca062e1a1712b28c3a5f5005", 26, 26, 26, 0, 100, 240, 240, 16),
        new(2, "2e096b551e0b20abb21d5712242a78a8052b21b1246893ce9dc6d0dc9a6f758c", 25, 25, 25, 0, 100, 240, 240, 16),
        new(3, "944667fddaaa329636f222470b77e5378d627531cc1ffc21e8022cc2442cb848", 25, 25, 25, 0, 100, 240, 240, 16),
        new(4, "95da2a5234eca9cf4416f7255b65800dd49229ce348288c20a76e16e519d6830", 30, 23, 0, 0, 100, 320, 240, 17),
        new(5, "fe86b9b67f0672cd5812e755e579b5eb49228eef31702aa0c06606fcc3fb8ada", 30, 30, 12, 0, 100, 300, 300, 12),
        new(6, "c8cf41d36a98fa4e22e3726709a20da40c3256ca08f8ea8f076ee19ed91e814d", 21, 21, 0, 0, 150, 300, 300, 13),
        new(7, "685bdad491a8ffcc24c1999820ea5e391743f6d1be184974394baf82e45ed803", 29, 29, 0, 0, 100, 300, 300, 14),
        new(8, "2c7de17d0d07633cb57bf1780986235d1020e0a5ec59e5401c5b5b228ae4bcc0", 32, 32, 6, 0, 100, 300, 300, 15),
    ];

    private static readonly Dictionary<string, Mcall规格> 按文件名 =
        规格表.ToDictionary(规格 => 规格.文件名, StringComparer.OrdinalIgnoreCase);

    public static IReadOnlyList<string> 预期文件名 { get; } =
        Array.AsReadOnly(规格表.Select(规格 => 规格.文件名).ToArray());

    public static 导入结果<E5动画> 尝试导入(
        string 原文件相对路径,
        ReadOnlySpan<byte> 文件数据)
    {
        var 文件名 = Path.GetFileName(原文件相对路径);
        if (!按文件名.TryGetValue(文件名, out var 规格))
        {
            return 失败(
                原文件相对路径,
                导入问题代码.不支持的文件格式,
                $"“{文件名}”不是当前MOD的Mcall00至Mcall08动画。",
                文件名,
                "Mcall00.e5至Mcall08.e5");
        }

        var 文件SHA256 = Convert.ToHexStringLower(SHA256.HashData(文件数据));
        if (文件SHA256 != 规格.SHA256)
        {
            return 失败(
                原文件相对路径,
                导入问题代码.文件摘要不符,
                $"Mcall{规格.编号:D2}不是已经核验的当前版本。",
                文件SHA256,
                规格.SHA256);
        }

        var 读取结果 = E5动画读取器.尝试读取(原文件相对路径, 文件数据);
        if (!读取结果.成功)
        {
            return 读取结果;
        }

        var 动画 = 读取结果.值!;
        var 实际头 = 形成头摘要(动画);
        var 期望头 = 规格.头摘要;
        if (实际头 != 期望头)
        {
            return 失败(
                原文件相对路径,
                导入问题代码.不支持的文件格式,
                $"Mcall{规格.编号:D2}动画头不符合当前版本。",
                实际头,
                期望头);
        }

        return 读取结果;
    }

    private static string 形成头摘要(E5动画 动画) =>
        $"记录={动画.播放记录数},主层={动画.主画面层数},遮罩={动画.辅助遮罩层数},调色板={动画.内置调色板数},时间={动画.每步间隔毫秒},尺寸={动画.帧宽}x{动画.帧高},事件={动画.整段音效或事件号}";

    private static 导入结果<E5动画> 失败(
        string 相对路径,
        string 代码,
        string 说明,
        string? 原值 = null,
        string? 期望值 = null) =>
        new(
            null,
            [
                new 导入问题(
                    代码,
                    导入问题级别.错误,
                    "导入Mcall动画",
                    说明,
                    new 导入位置(相对路径),
                    原值,
                    期望值,
                    处理建议: "停止导入当前动画；核对文件版本，不能猜帧数或忽略尾部。"),
            ]);

    private sealed record Mcall规格(
        int 编号,
        string SHA256,
        int 播放记录数,
        int 主画面层数,
        int 辅助遮罩层数,
        int 内置调色板数,
        uint 每步间隔毫秒,
        int 帧宽,
        int 帧高,
        uint 整段音效或事件号)
    {
        public string 文件名 => $"Mcall{编号:D2}.e5";

        public string 头摘要 =>
            $"记录={播放记录数},主层={主画面层数},遮罩={辅助遮罩层数},调色板={内置调色板数},时间={每步间隔毫秒},尺寸={帧宽}x{帧高},事件={整段音效或事件号}";
    }
}
