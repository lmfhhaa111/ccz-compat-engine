using System.Buffers.Binary;
using System.Text;
using 引擎.数据.当前版本;
using 引擎.数据.导入诊断;

namespace 引擎.导入.当前版本;

public static class 新金庸DATA字段导入器
{
    private static readonly Encoding 中文编码 = 建立中文编码();

    public static 导入结果<DATA字段表> 尝试转换(新金庸DATA DATA)
    {
        ArgumentNullException.ThrowIfNull(DATA);
        if (DATA.文件SHA256 != 新金庸DATA导入器.当前文件SHA256
            || DATA.分区.Count != 10)
        {
            return 失败("DATA字段转换只接受已经通过当前版本门的10个分区。");
        }

        try
        {
            var 人物 = 转换人物(DATA.分区[0]);
            var 物品 = 转换物品(DATA.分区[1]);
            var 商店 = 转换商店(DATA.分区[2]);
            var 职业详细 = 转换职业详细(DATA.分区[3]);
            var 职业地形 = 转换职业地形(DATA.分区[4]);
            var 招式 = 转换招式(DATA.分区[5]);

            if (人物.Count != 1024
                || 物品.Count != 104
                || 商店.Count != 128
                || 职业详细.Count != 80
                || 职业地形.Count != 40
                || 招式.Count != 74
                || 招式.Any(当前 => 当前.名称.Length == 0)
                || 招式.Select(当前 => 当前.名称).Distinct(StringComparer.Ordinal).Count() != 74)
            {
                return 失败("DATA前六区的记录数或74个招式名称不符合当前版本。");
            }

            return new 导入结果<DATA字段表>(
                new DATA字段表(
                    人物,
                    物品,
                    商店,
                    职业详细,
                    职业地形,
                    招式,
                    DATA.分区.Skip(6).ToArray()),
                []);
        }
        catch (DecoderFallbackException 异常)
        {
            return 失败(
                "DATA名称存在不能按GB18030解码的字节。",
                异常.Message,
                "当前人物、物品和招式名称能按GB18030解码");
        }
    }

    private static List<DATA人物> 转换人物(新金庸DATA分区 分区)
    {
        var 结果 = new List<DATA人物>(1024);
        for (var 人物号 = 0; 人物号 < 1024; 人物号 += 1)
        {
            var 记录 = 分区.解码数据.AsSpan(人物号 * 32, 32);
            结果.Add(
                new DATA人物(
                    人物号,
                    解码名称(记录[..12]),
                    BinaryPrimitives.ReadUInt16LittleEndian(记录[0x0d..0x0f]),
                    记录[0x0f],
                    记录[0x10],
                    记录[0x11],
                    记录[0x12],
                    记录[0x13],
                    记录[0x14],
                    记录[0x15],
                    记录[0x16],
                    BinaryPrimitives.ReadUInt16LittleEndian(记录[0x17..0x19]),
                    记录[0x19],
                    记录[0x1a],
                    记录[0x1b],
                    记录[0x1c],
                    记录[0x1d],
                    记录[0x1e],
                    记录[0x1f],
                    记录.ToArray()));
        }

        return 结果;
    }

    private static List<DATA基础物品> 转换物品(新金庸DATA分区 分区)
    {
        var 结果 = new List<DATA基础物品>(104);
        for (var 物品号 = 0; 物品号 < 104; 物品号 += 1)
        {
            var 记录 = 分区.解码数据.AsSpan(物品号 * 25, 25);
            结果.Add(
                new DATA基础物品(
                    物品号,
                    解码名称(记录[..16]),
                    记录[0x11],
                    记录[0x12],
                    记录[0x13],
                    记录[0x14],
                    记录[0x15],
                    记录[0x16],
                    记录[0x17],
                    记录[0x18],
                    记录.ToArray()));
        }

        return 结果;
    }

    private static List<DATA商店> 转换商店(新金庸DATA分区 分区)
    {
        var 结果 = new List<DATA商店>(128);
        for (var 商店号 = 0; 商店号 < 128; 商店号 += 1)
        {
            var 记录 = 分区.解码数据.AsSpan(商店号 * 36, 36);
            结果.Add(
                new DATA商店(
                    商店号,
                    BinaryPrimitives.ReadUInt16LittleEndian(记录[..2]),
                    BinaryPrimitives.ReadUInt16LittleEndian(记录[2..4]),
                    记录[4..20].ToArray(),
                    记录[20..36].ToArray(),
                    商店号 < 127,
                    记录.ToArray()));
        }

        return 结果;
    }

    private static List<DATA职业详细> 转换职业详细(新金庸DATA分区 分区)
    {
        var 结果 = new List<DATA职业详细>(80);
        for (var 职业号 = 0; 职业号 < 80; 职业号 += 1)
        {
            var 记录 = 分区.解码数据.AsSpan(职业号 * 35, 35);
            结果.Add(
                new DATA职业详细(
                    职业号,
                    记录[0],
                    记录[1],
                    记录[2..7].ToArray(),
                    记录[7],
                    记录[8],
                    记录[9..35].ToArray(),
                    记录.ToArray()));
        }

        return 结果;
    }

    private static List<DATA职业地形> 转换职业地形(新金庸DATA分区 分区)
    {
        var 结果 = new List<DATA职业地形>(40);
        for (var 职业系号 = 0; 职业系号 < 40; 职业系号 += 1)
        {
            var 记录 = 分区.解码数据.AsSpan(职业系号 * 60, 60);
            结果.Add(
                new DATA职业地形(
                    职业系号,
                    记录[..30].ToArray(),
                    记录[30..60].ToArray(),
                    记录.ToArray()));
        }

        return 结果;
    }

    private static List<DATA招式> 转换招式(新金庸DATA分区 分区)
    {
        var 结果 = new List<DATA招式>(74);
        for (var 招式号 = 0; 招式号 < 74; 招式号 += 1)
        {
            var 记录 = 分区.解码数据.AsSpan(招式号 * 97, 97);
            结果.Add(
                new DATA招式(
                    招式号,
                    解码名称(记录[..10]),
                    记录[0x0b],
                    记录[0x0c],
                    记录[0x0d],
                    记录[0x0e],
                    记录[0x0f],
                    记录[0x10],
                    记录[0x11..0x61].ToArray(),
                    记录.ToArray()));
        }

        return 结果;
    }

    private static string 解码名称(ReadOnlySpan<byte> 名称槽)
    {
        var 零位置 = 名称槽.IndexOf((byte)0);
        var 文字字节 = 零位置 < 0 ? 名称槽 : 名称槽[..零位置];
        return 中文编码.GetString(文字字节).Trim();
    }

    private static Encoding 建立中文编码()
    {
        Encoding.RegisterProvider(CodePagesEncodingProvider.Instance);
        return Encoding.GetEncoding(
            "GB18030",
            EncoderFallback.ExceptionFallback,
            DecoderFallback.ExceptionFallback);
    }

    private static 导入结果<DATA字段表> 失败(
        string 说明,
        string? 原值 = null,
        string? 期望值 = null) =>
        new(
            null,
            [
                new 导入问题(
                    导入问题代码.已知记录长度不符,
                    导入问题级别.错误,
                    "转换DATA字段",
                    说明,
                    new 导入位置("DATA.E5"),
                    原值,
                    期望值,
                    处理建议: "停止DATA转换；回到固定分区和记录边界核对，不能跨区继续读取。"),
            ]);
}
