using 引擎.表现.MonoGame;

namespace 引擎.游戏;

internal static class 程序入口
{
    [STAThread]
    private static void Main(string[] args)
    {
        using var 游戏 = new 兼容引擎游戏(
            new 兼容引擎运行配置(
                读取整数参数(args, "--自动退出帧"),
                读取文本参数(args, "--模组包") ?? 取得随程序发布的模组包(),
                读取文本参数(args, "--验收截图"),
                读取文本参数(args, "--验收报告"),
                args.Contains("--跳过片头", StringComparer.Ordinal),
                args.Contains("--验收自动新游戏", StringComparer.Ordinal),
                args.Contains("--验收自动完成Demo", StringComparer.Ordinal),
                读取文本参数(args, "--存档目录"),
                读取文本参数(args, "--启动读档"),
                args.Contains("--验收稳定后保存", StringComparer.Ordinal)));
        游戏.Run();
    }

    private static string? 取得随程序发布的模组包()
    {
        var 路径 = Path.Combine(AppContext.BaseDirectory, "模组", "新金庸群侠传2");
        return Directory.Exists(路径) ? 路径 : null;
    }

    private static int? 读取整数参数(string[] args, string 名称)
    {
        for (var i = 0; i + 1 < args.Length; i += 1)
        {
            if (args[i] == 名称
                && int.TryParse(args[i + 1], out var 帧数)
                && 帧数 > 0)
            {
                return 帧数;
            }
        }

        return null;
    }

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
