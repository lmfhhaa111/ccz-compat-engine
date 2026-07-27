using 引擎.表现.MonoGame;

namespace 引擎.游戏;

internal static class 程序入口
{
    [STAThread]
    private static void Main(string[] args)
    {
        using var 游戏 = new 兼容引擎游戏(读取自动退出帧(args));
        游戏.Run();
    }

    private static int? 读取自动退出帧(string[] args)
    {
        for (var i = 0; i + 1 < args.Length; i += 1)
        {
            if (args[i] == "--自动退出帧"
                && int.TryParse(args[i + 1], out var 帧数)
                && 帧数 > 0)
            {
                return 帧数;
            }
        }

        return null;
    }
}
