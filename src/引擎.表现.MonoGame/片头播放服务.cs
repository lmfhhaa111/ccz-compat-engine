using System.Runtime.InteropServices;

namespace 引擎.表现.MonoGame;

public enum 片头结束原因
{
    尚未结束,
    自然播放结束,
    玩家跳过,
}

public sealed class 片头流程控制器
{
    public 片头结束原因 结束原因 { get; private set; }
    public bool 应进入主菜单 => 结束原因 != 片头结束原因.尚未结束;

    public void 视频自然结束() => 结束原因 = 片头结束原因.自然播放结束;
    public void 玩家跳过() => 结束原因 = 片头结束原因.玩家跳过;
}

public sealed class Windows片头播放器 : IDisposable
{
    private const string 别名 = "ccz_new_engine_intro";
    private bool 已打开;

    public bool 正在播放 =>
        已打开 && string.Equals(查询("mode"), "playing", StringComparison.OrdinalIgnoreCase);

    public void 打开并播放(string 文件路径, nint 父窗口, int 宽, int 高)
    {
        if (!OperatingSystem.IsWindows())
        {
            throw new PlatformNotSupportedException("片头播放器只支持Windows。");
        }

        if (已打开)
        {
            throw new InvalidOperationException("片头已经打开。");
        }

        var 路径 = Path.GetFullPath(文件路径);
        if (!File.Exists(路径))
        {
            throw new FileNotFoundException("片头视频不存在。", 路径);
        }

        执行($"open \"{路径}\" type avivideo alias {别名} style child parent {父窗口}");
        try
        {
            已打开 = true;
            执行($"put {别名} window at 0 0 {宽} {高}");
            执行($"play {别名} from 0");
        }
        catch
        {
            Dispose();
            throw;
        }
    }

    public bool 已自然结束()
    {
        if (!已打开)
        {
            return false;
        }

        var 模式 = 查询("mode");
        var 位置 = 查询整数("position");
        var 长度 = 查询整数("length");
        return !string.Equals(模式, "playing", StringComparison.OrdinalIgnoreCase)
            && 长度 > 0
            && 位置 >= 长度;
    }

    public void 跳过并关闭()
    {
        Dispose();
    }

    private static void 执行(string 命令)
    {
        var 错误码 = mciSendStringW(命令, null, 0, 0);
        if (错误码 != 0)
        {
            throw new InvalidOperationException($"Windows无法执行片头命令：{取错误(错误码)}");
        }
    }

    private static string 查询(string 项目)
    {
        var 缓冲 = new char[128];
        var 错误码 = mciSendStringW($"status {别名} {项目}", 缓冲, 缓冲.Length, 0);
        if (错误码 != 0)
        {
            throw new InvalidOperationException($"Windows无法查询片头状态：{取错误(错误码)}");
        }

        return new string(缓冲).TrimEnd('\0').Trim();
    }

    private static int 查询整数(string 项目) =>
        int.TryParse(查询(项目), out var 值) ? 值 : 0;

    private static string 取错误(uint 错误码)
    {
        var 缓冲 = new char[256];
        return mciGetErrorStringW(错误码, 缓冲, 缓冲.Length)
            ? new string(缓冲).TrimEnd('\0')
            : $"MCI错误{错误码}";
    }

    public void Dispose()
    {
        if (!已打开)
        {
            return;
        }

        _ = mciSendStringW($"stop {别名}", null, 0, 0);
        _ = mciSendStringW($"close {别名}", null, 0, 0);
        已打开 = false;
    }

    [DllImport("winmm.dll", CharSet = CharSet.Unicode)]
    private static extern uint mciSendStringW(
        string lpstrCommand,
        [Out] char[]? lpstrReturnString,
        int uReturnLength,
        nint hwndCallback);

    [DllImport("winmm.dll", CharSet = CharSet.Unicode)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool mciGetErrorStringW(
        uint mcierr,
        [Out] char[] pszText,
        int cchText);
}
