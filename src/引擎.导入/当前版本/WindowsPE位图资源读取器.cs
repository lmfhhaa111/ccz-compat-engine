using System.ComponentModel;
using System.Runtime.InteropServices;

namespace 引擎.导入.当前版本;

public static class WindowsPE位图资源读取器
{
    private const uint LoadLibraryAsDatafile = 0x00000002;
    private const uint LoadLibraryAsImageResource = 0x00000020;
    private static readonly nint 位图资源类型 = (nint)2;

    public static byte[] 读取DIB(string 程序路径, int 资源号)
    {
        if (!OperatingSystem.IsWindows())
        {
            throw new PlatformNotSupportedException("当前版本的PE资源导入只支持Windows。");
        }

        var 完整路径 = Path.GetFullPath(程序路径);
        var 模块 = LoadLibraryExW(
            完整路径,
            0,
            LoadLibraryAsDatafile | LoadLibraryAsImageResource);
        if (模块 == 0)
        {
            throw new Win32Exception(Marshal.GetLastWin32Error(), $"无法只读打开程序资源：{完整路径}");
        }

        try
        {
            var 资源 = FindResourceW(模块, (nint)资源号, 位图资源类型);
            if (资源 == 0)
            {
                throw new Win32Exception(
                    Marshal.GetLastWin32Error(),
                    $"程序中没有位图资源{资源号}：{完整路径}");
            }

            var 长度 = SizeofResource(模块, 资源);
            var 句柄 = LoadResource(模块, 资源);
            var 指针 = 句柄 == 0 ? 0 : LockResource(句柄);
            if (长度 == 0 || 指针 == 0 || 长度 > int.MaxValue)
            {
                throw new InvalidDataException($"位图资源{资源号}为空或长度不合法：{长度}。");
            }

            var 结果 = new byte[(int)长度];
            Marshal.Copy(指针, 结果, 0, 结果.Length);
            return 结果;
        }
        finally
        {
            _ = FreeLibrary(模块);
        }
    }

    [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    private static extern nint LoadLibraryExW(string lpFileName, nint hFile, uint dwFlags);

    [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    private static extern nint FindResourceW(nint hModule, nint lpName, nint lpType);

    [DllImport("kernel32.dll", SetLastError = true)]
    private static extern uint SizeofResource(nint hModule, nint hResInfo);

    [DllImport("kernel32.dll", SetLastError = true)]
    private static extern nint LoadResource(nint hModule, nint hResInfo);

    [DllImport("kernel32.dll")]
    private static extern nint LockResource(nint hResData);

    [DllImport("kernel32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool FreeLibrary(nint hModule);
}
