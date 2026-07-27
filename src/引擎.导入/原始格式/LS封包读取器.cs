using System.Buffers.Binary;
using System.Security.Cryptography;
using System.Text;
using 引擎.导入.导入诊断;
using 引擎.数据.导入诊断;
using 引擎.数据.原始格式;

namespace 引擎.导入.原始格式;

public static class LS封包读取器
{
    private const int 字典起点 = 0x10;
    private const int 字典字节数 = 0x100;
    private const int 索引起点 = 0x110;
    private const int 索引项字节数 = 12;

    public static 导入结果<LS封包> 尝试读取(
        string 原文件相对路径,
        ReadOnlySpan<byte> 文件数据)
    {
        try
        {
            return new 导入结果<LS封包>(
                读取核心(原文件相对路径, 文件数据),
                []);
        }
        catch (LS读取异常 异常)
        {
            return new 导入结果<LS封包>(null, [异常.问题]);
        }
    }

    private static LS封包 读取核心(
        string 原文件相对路径,
        ReadOnlySpan<byte> 文件数据)
    {
        if (文件数据.Length < 索引起点 + 索引项字节数)
        {
            throw 目录失败(
                原文件相对路径,
                0,
                "文件太短，放不下LS头、字典和第一个目录项。",
                文件数据.Length.ToString(System.Globalization.CultureInfo.InvariantCulture),
                $"至少{索引起点 + 索引项字节数}字节");
        }

        var 文件头 = Encoding.ASCII.GetString(文件数据[..4]);
        if (文件头 is not ("Ls10" or "Ls11" or "Ls12"))
        {
            throw 目录失败(
                原文件相对路径,
                0,
                "文件头不是当前支持的LS版本。",
                文件头,
                "Ls10、Ls11或Ls12");
        }

        var 字典 = 文件数据.Slice(字典起点, 字典字节数).ToArray();
        var 目录 = 读取目录(原文件相对路径, 文件数据);
        var 条目 = new List<LS条目>(目录.Count);
        foreach (var 项 in 目录)
        {
            var 存储数据 = 文件数据.Slice(项.数据位置, 项.存储字节数);
            byte[] 解码数据;
            try
            {
                解码数据 = 解码(字典, 存储数据, 项.解码字节数);
            }
            catch (InvalidDataException 异常)
            {
                throw new LS读取异常(
                    导入问题工厂.LS解码错误(
                        原文件相对路径,
                        项.零基条目号,
                        异常.Message,
                        项.存储字节数.ToString(System.Globalization.CultureInfo.InvariantCulture),
                        项.解码字节数.ToString(System.Globalization.CultureInfo.InvariantCulture)));
            }

            条目.Add(
                new LS条目(
                    项.零基条目号,
                    项.索引位置,
                    项.存储字节数,
                    项.解码字节数,
                    项.数据位置,
                    计算SHA256(存储数据),
                    计算SHA256(解码数据),
                    解码数据));
        }

        return new LS封包(
            原文件相对路径,
            文件头,
            计算SHA256(文件数据),
            字典,
            条目);
    }

    private static List<LS目录项> 读取目录(
        string 原文件相对路径,
        ReadOnlySpan<byte> 文件数据)
    {
        var 结果 = new List<LS目录项>();
        var 第一段数据位置 = 0;
        for (var 位置 = 索引起点; 位置 + 索引项字节数 <= 文件数据.Length; 位置 += 索引项字节数)
        {
            if (第一段数据位置 > 0 && 位置 + 索引项字节数 > 第一段数据位置)
            {
                break;
            }

            var 存储字节数 = 读取正整数(文件数据.Slice(位置, 4));
            var 解码字节数 = 读取正整数(文件数据.Slice(位置 + 4, 4));
            var 数据位置 = 读取正整数(文件数据.Slice(位置 + 8, 4));
            if (存储字节数 == 0 && 解码字节数 == 0 && 数据位置 == 0)
            {
                break;
            }

            if (存储字节数 <= 0
                || 解码字节数 < 存储字节数
                || 数据位置 < 索引起点 + 索引项字节数
                || (long)数据位置 + 存储字节数 > 文件数据.Length)
            {
                throw 目录失败(
                    原文件相对路径,
                    位置,
                    "LS目录项的长度或数据位置越过文件边界。",
                    $"存储={存储字节数}, 解码={解码字节数}, 位置={数据位置}",
                    $"存储>0，解码>=存储，数据范围不超过{文件数据.Length}");
            }

            if (第一段数据位置 == 0)
            {
                第一段数据位置 = 数据位置;
            }

            if (数据位置 < 第一段数据位置)
            {
                throw 目录失败(
                    原文件相对路径,
                    位置 + 8,
                    "后续条目的数据位置跑到了第一段数据之前。",
                    数据位置.ToString(System.Globalization.CultureInfo.InvariantCulture),
                    $"不小于{第一段数据位置}");
            }

            结果.Add(
                new LS目录项(
                    结果.Count,
                    位置,
                    存储字节数,
                    解码字节数,
                    数据位置));
        }

        if (结果.Count == 0)
        {
            throw 目录失败(原文件相对路径, 索引起点, "LS封包没有可用目录项。");
        }

        var 目录结束 = 索引起点 + 结果.Count * 索引项字节数;
        if (第一段数据位置 < 目录结束)
        {
            throw 目录失败(
                原文件相对路径,
                索引起点,
                "第一段数据覆盖了尚未结束的LS目录。",
                第一段数据位置.ToString(System.Globalization.CultureInfo.InvariantCulture),
                $"不小于{目录结束}");
        }

        return 结果;
    }

    private static byte[] 解码(
        ReadOnlySpan<byte> 字典,
        ReadOnlySpan<byte> 存储数据,
        int 解码字节数)
    {
        if (存储数据.Length == 解码字节数)
        {
            return 存储数据.ToArray();
        }

        var 输出 = new byte[解码字节数];
        var 读取器 = new 位读取器(存储数据);
        var 输出位置 = 0;
        var 回溯距离 = 0;
        while (输出位置 < 输出.Length)
        {
            long 编码值 = 0;
            var 位数 = 0;
            while (true)
            {
                var 当前位 = 读取器.读位();
                编码值 = (编码值 << 1) | (uint)当前位;
                位数 += 1;
                if (当前位 == 0)
                {
                    break;
                }

                if (位数 > 31)
                {
                    throw new InvalidDataException("LS变长编码超过31位。");
                }
            }

            long 补充值 = 0;
            for (var i = 0; i < 位数; i += 1)
            {
                补充值 = (补充值 << 1) | (uint)读取器.读位();
            }

            编码值 += 补充值;
            if (回溯距离 == 0 && 编码值 >= 字典字节数)
            {
                var 距离 = 编码值 - 字典字节数;
                if (距离 <= 0 || 距离 > int.MaxValue)
                {
                    throw new InvalidDataException("LS回溯距离无效。");
                }

                回溯距离 = (int)距离;
                continue;
            }

            if (回溯距离 == 0)
            {
                if (编码值 < 0 || 编码值 >= 字典.Length)
                {
                    throw new InvalidDataException("LS字典编号越界。");
                }

                输出[输出位置] = 字典[(int)编码值];
                输出位置 += 1;
                continue;
            }

            var 复制字节数 = 编码值 + 3;
            if (复制字节数 > int.MaxValue)
            {
                throw new InvalidDataException("LS回溯复制长度过大。");
            }

            for (var i = 0; i < 复制字节数 && 输出位置 < 输出.Length; i += 1)
            {
                var 来源位置 = 输出位置 - 回溯距离;
                if (来源位置 < 0)
                {
                    throw new InvalidDataException("LS回溯位置越过已经解码的数据。");
                }

                输出[输出位置] = 输出[来源位置];
                输出位置 += 1;
            }

            回溯距离 = 0;
        }

        if (回溯距离 != 0)
        {
            throw new InvalidDataException("LS数据结束时仍有未完成的回溯距离。");
        }

        return 输出;
    }

    private static int 读取正整数(ReadOnlySpan<byte> 数据)
    {
        var 值 = BinaryPrimitives.ReadUInt32BigEndian(数据);
        return 值 > int.MaxValue ? -1 : (int)值;
    }

    private static string 计算SHA256(ReadOnlySpan<byte> 数据) =>
        Convert.ToHexStringLower(SHA256.HashData(数据));

    private static LS读取异常 目录失败(
        string 相对路径,
        long 文件内偏移,
        string 说明,
        string? 原值 = null,
        string? 期望值 = null) =>
        new(导入问题工厂.LS目录错误(相对路径, 文件内偏移, 说明, 原值, 期望值));

    private sealed record LS目录项(
        int 零基条目号,
        int 索引位置,
        int 存储字节数,
        int 解码字节数,
        int 数据位置);

    private sealed class LS读取异常(导入问题 问题) : Exception(问题.说明)
    {
        public 导入问题 问题 { get; } = 问题;
    }

    private ref struct 位读取器(ReadOnlySpan<byte> 数据)
    {
        private readonly ReadOnlySpan<byte> 数据 = 数据;
        private int 字节位置;
        private int 位位置 = 7;

        public int 读位()
        {
            if (字节位置 >= 数据.Length)
            {
                throw new InvalidDataException("LS压缩数据提前结束。");
            }

            var 值 = (数据[字节位置] >> 位位置) & 1;
            位位置 -= 1;
            if (位位置 < 0)
            {
                位位置 = 7;
                字节位置 += 1;
            }

            return 值;
        }
    }
}
