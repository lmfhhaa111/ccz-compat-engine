using System.Runtime.InteropServices;
using System.Text;
using Microsoft.Win32;

namespace 引擎.表现.MonoGame;

public enum 片头结束原因
{
    尚未结束,
    自然播放结束,
    玩家跳过,
    无法播放,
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

        if (string.Equals(读取AVI视频编码(路径), "xvid", StringComparison.OrdinalIgnoreCase)
            && !已安装Xvid解码器())
        {
            throw new InvalidOperationException(
                "当前Windows没有Xvid解码器，已跳过片头并继续进入主菜单。");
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

    public static string? 读取AVI视频编码(string 文件路径)
    {
        var 数据 = new byte[4096];
        using var 文件 = File.OpenRead(文件路径);
        var 长度 = 文件.Read(数据, 0, 数据.Length);
        return 读取AVI视频编码(数据.AsSpan(0, 长度));
    }

    public static string? 读取AVI视频编码(ReadOnlySpan<byte> 数据)
    {
        ReadOnlySpan<byte> 流头标记 = "strh"u8;
        ReadOnlySpan<byte> 视频流标记 = "vids"u8;
        for (var 位置 = 0; 位置 + 16 <= 数据.Length; 位置 += 1)
        {
            if (!数据.Slice(位置, 4).SequenceEqual(流头标记)
                || !数据.Slice(位置 + 8, 4).SequenceEqual(视频流标记))
            {
                continue;
            }

            return Encoding.ASCII.GetString(数据.Slice(位置 + 12, 4)).TrimEnd('\0', ' ');
        }

        return null;
    }

    private static bool 已安装Xvid解码器()
    {
        foreach (var 视图 in new[] { RegistryView.Registry64, RegistryView.Registry32 })
        {
            using var 本机 = RegistryKey.OpenBaseKey(RegistryHive.LocalMachine, 视图);
            using var 驱动 = 本机.OpenSubKey(@"SOFTWARE\Microsoft\Windows NT\CurrentVersion\Drivers32");
            if (驱动?.GetValue("vidc.xvid") is not null)
            {
                return true;
            }
        }

        return false;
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
