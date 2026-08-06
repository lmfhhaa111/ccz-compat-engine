using 引擎.表现.MonoGame;

namespace 完整路线验收器;

internal static class 程序入口
{
    [STAThread]
    private static void Main(string[] args)
    {
        var 模组包 = 读取必填文本参数(args, "--模组包");
        using var 游戏 = new 兼容引擎游戏(
            new 兼容引擎运行配置(
                自动退出帧: 读取整数参数(args, "--自动退出帧"),
                模组包目录: 模组包,
                验收截图路径: 读取文本参数(args, "--验收截图"),
                验收报告路径: 读取文本参数(args, "--验收报告"),
                跳过片头: args.Contains("--跳过片头", StringComparer.Ordinal),
                验收自动开始新游戏: args.Contains(
                    "--验收自动新游戏",
                    StringComparer.Ordinal),
                验收自动完整路线: args.Contains(
                    "--验收自动完整路线",
                    StringComparer.Ordinal),
                验收剧情覆盖模式: args.Contains(
                    "--验收剧情覆盖",
                    StringComparer.Ordinal),
                存档目录: 读取文本参数(args, "--存档目录"),
                启动读档路径: 读取文本参数(args, "--启动读档"),
                验收稳定后保存: args.Contains(
                    "--验收稳定后保存",
                    StringComparer.Ordinal),
                验收开场截图路径: 读取文本参数(args, "--验收开场截图"),
                验收画面截图目录: 读取文本参数(args, "--验收画面截图目录"),
                验收自动打开菜单页: 读取文本参数(args, "--验收自动打开菜单页"),
                验收记录自动快照: args.Contains("--验收自动快照", StringComparer.Ordinal)));

        游戏.Run();
    }

    private static int? 读取整数参数(string[] args, string 名称)
    {
        var 文本 = 读取文本参数(args, 名称);
        if (文本 is null)
        {
            return null;
        }

        if (!int.TryParse(文本, out var 数值) || 数值 <= 0)
        {
            throw new ArgumentException($"{名称}必须是大于0的整数。");
        }

        return 数值;
    }

    private static string 读取必填文本参数(string[] args, string 名称) =>
        读取文本参数(args, 名称)
        ?? throw new ArgumentException($"缺少必填参数：{名称}。");

    private static string? 读取文本参数(string[] args, string 名称)
    {
        for (var i = 0; i + 1 < args.Length; i += 1)
        {
            if (args[i] == 名称)
            {
                return args[i + 1];
            }
        }

        return null;
    }
}
