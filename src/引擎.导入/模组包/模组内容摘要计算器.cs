using System.Buffers.Binary;
using System.Security.Cryptography;
using System.Text;
using 引擎.数据.模组包;

namespace 引擎.导入.模组包;

public static class 模组内容摘要计算器
{
    public static string 计算(
        string 引擎规则版本,
        string 格式适配器版本,
        string 导入器版本,
        IEnumerable<原始文件清单项> 原始文件)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(引擎规则版本);
        ArgumentException.ThrowIfNullOrWhiteSpace(格式适配器版本);
        ArgumentException.ThrowIfNullOrWhiteSpace(导入器版本);
        ArgumentNullException.ThrowIfNull(原始文件);

        using var 哈希 = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
        加字符串(哈希, 模组包协议.协议名称);
        加字符串(哈希, 引擎规则版本);
        加字符串(哈希, 格式适配器版本);
        加字符串(哈希, 导入器版本);

        foreach (var 文件 in 原始文件.OrderBy(项 => 项.相对路径, StringComparer.Ordinal))
        {
            加字符串(哈希, 文件.相对路径);
            加整数(哈希, 文件.字节数);
            加字符串(哈希, 文件.SHA256);
            加字符串(哈希, 文件.职责);
        }

        return Convert.ToHexStringLower(哈希.GetHashAndReset());
    }

    private static void 加字符串(IncrementalHash 哈希, string 值)
    {
        var 字节 = Encoding.UTF8.GetBytes(值);
        Span<byte> 长度 = stackalloc byte[sizeof(int)];
        BinaryPrimitives.WriteInt32LittleEndian(长度, 字节.Length);
        哈希.AppendData(长度);
        哈希.AppendData(字节);
    }

    private static void 加整数(IncrementalHash 哈希, long 值)
    {
        Span<byte> 字节 = stackalloc byte[sizeof(long)];
        BinaryPrimitives.WriteInt64LittleEndian(字节, 值);
        哈希.AppendData(字节);
    }
}
