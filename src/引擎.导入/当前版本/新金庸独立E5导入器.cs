using System.Security.Cryptography;
using System.Text;
using 引擎.数据.当前版本;
using 引擎.数据.导入诊断;

namespace 引擎.导入.当前版本;

public static class 新金庸独立E5导入器
{
    private const string IMSG摘要 = "c5fc0b73b5a5e14affe3a286c5d9b3713a65e3eb4bb52867c2b4a2ea3faa34d9";
    private const string Star摘要 = "e416339e3d63fbbcaf9ef7913cb06709e3cd263de5f9dc01373e4b94753cddc1";
    private const string PERSON摘要 = "d1f9c5a08516f006221c0622f2193b0da0b4ed6ed956d3840cc5261dc388ac71";
    private const string Font摘要 = "66bb756f72ffdfbdf05fc61b206df2d46a6a8886884054eee5b950008a67dc5a";
    private const string Mark摘要 = "f5dd650b6df40115e02041f5f0a0a3bc3682db19509d62a4f68d1c473f98085d";
    private static readonly Encoding 中文编码 = 建立中文编码();

    private static readonly Mark分组[] Mark分组表 =
    [
        new("小标记组", 6, 8, 8),
        new("战场小图组", 17, 24, 24),
        new("48像素标记甲", 4, 48, 48),
        new("64像素标记甲", 4, 64, 64),
        new("48像素标记乙", 18, 48, 48),
        new("64像素标记乙", 6, 64, 64),
        new("48像素整屏底标", 1, 48, 48),
        new("界面16像素图组", 30, 16, 16),
        new("数字与符号字形组", 34, 8, 18),
        new("末尾24像素图", 1, 24, 24),
    ];

    public static IReadOnlyList<string> 预期文件名 { get; } =
        Array.AsReadOnly(new[] { "IMSG.E5", "star.e5", "PERSON.E5", "Font.e5", "Mark.e5" });

    public static 导入结果<IMSG文字表> 尝试导入IMSG(
        string 原文件相对路径,
        ReadOnlySpan<byte> 文件数据)
    {
        const int 单条字节数 = 200;
        const int 记录数 = 1946;
        var 基础问题 = 核对文件(原文件相对路径, 文件数据, 记录数 * 单条字节数, IMSG摘要, "IMSG文字表");
        if (基础问题 is not null)
        {
            return new 导入结果<IMSG文字表>(null, [基础问题]);
        }

        try
        {
            var 记录 = new List<IMSG文字记录>(记录数);
            for (var 记录号 = 0; 记录号 < 记录数; 记录号 += 1)
            {
                var 原始 = 文件数据.Slice(记录号 * 单条字节数, 单条字节数);
                var 零位置 = 原始.IndexOf((byte)0);
                var 文字字节 = 零位置 < 0 ? 原始 : 原始[..零位置];
                记录.Add(
                    new IMSG文字记录(
                        记录号,
                        取得IMSG分区(记录号),
                        中文编码.GetString(文字字节).Trim(),
                        原始.ToArray()));
            }

            return new 导入结果<IMSG文字表>(new IMSG文字表(IMSG摘要, 记录), []);
        }
        catch (DecoderFallbackException 异常)
        {
            return 失败<IMSG文字表>(
                原文件相对路径,
                "IMSG文字中存在不能按GB18030解码的字节。",
                异常.Message,
                "当前版本全部文字可按GB18030解码");
        }
    }

    public static 导入结果<Star扩展数据> 尝试导入Star(
        string 原文件相对路径,
        ReadOnlySpan<byte> 文件数据)
    {
        const int 物品数 = 50;
        const int 记录字节数 = 25;
        var 基础问题 = 核对文件(原文件相对路径, 文件数据, 6359, Star摘要, "star扩展数据");
        if (基础问题 is not null)
        {
            return new 导入结果<Star扩展数据>(null, [基础问题]);
        }

        try
        {
            var 物品 = new List<Star扩展物品>(物品数);
            for (var 记录号 = 0; 记录号 < 物品数; 记录号 += 1)
            {
                var 原始 = 文件数据.Slice(记录号 * 记录字节数, 记录字节数);
                var 名称槽 = 原始[..17];
                var 零位置 = 名称槽.IndexOf((byte)0);
                if (零位置 < 0)
                {
                    return 失败<Star扩展数据>(
                        原文件相对路径,
                        $"star第{记录号}条扩展物品名称没有零结尾。");
                }

                var 名称 = 中文编码.GetString(名称槽[..零位置]).Trim();
                if (名称.Length == 0)
                {
                    return 失败<Star扩展数据>(
                        原文件相对路径,
                        $"star第{记录号}条扩展物品名称为空。");
                }

                物品.Add(
                    new Star扩展物品(
                        104 + 记录号,
                        记录号,
                        名称,
                        原始[17],
                        原始[18],
                        原始[19],
                        原始[20],
                        原始[21],
                        原始[22],
                        原始[23],
                        原始[24],
                        原始.ToArray()));
            }

            var 未知区 = 文件数据.Slice(1250, 501).ToArray();
            var 覆盖图甲 = new 索引色图片(0, "star战场格覆盖图", 48, 48, 文件数据.Slice(1751, 2304).ToArray());
            var 覆盖图乙像素 = 文件数据.Slice(4055, 2304).ToArray();
            if (覆盖图乙像素.Any(字节 => 字节 != 0))
            {
                return 失败<Star扩展数据>(
                    原文件相对路径,
                    "当前版本star的第二块48×48覆盖图不是全零。",
                    "包含非零字节",
                    "2304个零字节");
            }

            var 覆盖图乙 = new 索引色图片(1, "star战场格覆盖图", 48, 48, 覆盖图乙像素);
            return new 导入结果<Star扩展数据>(
                new Star扩展数据(Star摘要, 物品, 未知区, 覆盖图甲, 覆盖图乙),
                []);
        }
        catch (DecoderFallbackException 异常)
        {
            return 失败<Star扩展数据>(
                原文件相对路径,
                "star物品名称中存在不能按GB18030解码的字节。",
                异常.Message,
                "当前版本全部名称可按GB18030解码");
        }
    }

    public static 导入结果<PERSON旧形象旁表> 尝试导入PERSON(
        string 原文件相对路径,
        ReadOnlySpan<byte> 文件数据)
    {
        var 基础问题 = 核对文件(原文件相对路径, 文件数据, 1025, PERSON摘要, "PERSON旧形象旁表");
        if (基础问题 is not null)
        {
            return new 导入结果<PERSON旧形象旁表>(null, [基础问题]);
        }

        var 非零人物数 = 计算非零字节数(文件数据[..1024]);
        if (文件数据[1024] != 0 || 非零人物数 != 48)
        {
            return 失败<PERSON旧形象旁表>(
                原文件相对路径,
                "PERSON当前版本应有1024个人物字节、48个非零值和1个零尾部。",
                $"非零人物={非零人物数}, 尾部={文件数据[1024]}",
                "非零人物=48, 尾部=0");
        }

        return new 导入结果<PERSON旧形象旁表>(
            new PERSON旧形象旁表(PERSON摘要, 文件数据[..1024].ToArray(), 文件数据[1024..].ToArray()),
            []);
    }

    public static 导入结果<Font字模表> 尝试导入Font(
        string 原文件相对路径,
        ReadOnlySpan<byte> 文件数据)
    {
        var 基础问题 = 核对文件(原文件相对路径, 文件数据, 1602, Font摘要, "Font字模表");
        if (基础问题 is not null)
        {
            return new 导入结果<Font字模表>(null, [基础问题]);
        }

        var 字模 = new List<单色字模>(50);
        for (var 字模号 = 0; 字模号 < 50; 字模号 += 1)
        {
            字模.Add(new 单色字模(字模号, 16, 16, 文件数据.Slice(字模号 * 32, 32).ToArray()));
        }

        var 尾部 = 文件数据[1600..].ToArray();
        if (!尾部.AsSpan().SequenceEqual(new byte[] { 0x01, 0xfc }))
        {
            return 失败<Font字模表>(
                原文件相对路径,
                "Font的2字节尾部不符合当前版本。",
                Convert.ToHexString(尾部),
                "01FC");
        }

        return new 导入结果<Font字模表>(new Font字模表(Font摘要, 字模, 尾部), []);
    }

    public static 导入结果<Mark图片表> 尝试导入Mark(
        string 原文件相对路径,
        ReadOnlySpan<byte> 文件数据)
    {
        var 基础问题 = 核对文件(原文件相对路径, 文件数据, 117282, Mark摘要, "Mark图片表");
        if (基础问题 is not null)
        {
            return new 导入结果<Mark图片表>(null, [基础问题]);
        }

        var 图片 = new List<索引色图片>(121);
        var 位置 = 0;
        foreach (var 分组 in Mark分组表)
        {
            for (var 组内号 = 0; 组内号 < 分组.数量; 组内号 += 1)
            {
                var 字节数 = 分组.宽 * 分组.高;
                图片.Add(
                    new 索引色图片(
                        图片.Count,
                        分组.名称,
                        分组.宽,
                        分组.高,
                        文件数据.Slice(位置, 字节数).ToArray()));
                位置 += 字节数;
            }
        }

        var 尾部 = 文件数据[位置..].ToArray();
        if (图片.Count != 121 || 位置 != 117280 || !尾部.AsSpan().SequenceEqual(new byte[] { 0, 0 }))
        {
            return 失败<Mark图片表>(
                原文件相对路径,
                "Mark的121张物理图片和2字节尾部没有正好覆盖文件。",
                $"图片={图片.Count}, 图片结束={位置}, 尾部={Convert.ToHexString(尾部)}",
                "图片=121, 图片结束=117280, 尾部=0000");
        }

        return new 导入结果<Mark图片表>(new Mark图片表(Mark摘要, 图片, 尾部), []);
    }

    private static Encoding 建立中文编码()
    {
        Encoding.RegisterProvider(CodePagesEncodingProvider.Instance);
        return Encoding.GetEncoding(
            "GB18030",
            EncoderFallback.ExceptionFallback,
            DecoderFallback.ExceptionFallback);
    }

    private static int 计算非零字节数(ReadOnlySpan<byte> 数据)
    {
        var 数量 = 0;
        foreach (var 字节 in 数据)
        {
            if (字节 != 0)
            {
                数量 += 1;
            }
        }

        return 数量;
    }

    private static string 取得IMSG分区(int 记录号) =>
        记录号 switch
        {
            <= 153 => "物品说明",
            162 => "招式说明开始标记",
            >= 163 and <= 236 => "招式说明",
            249 => "战役名称开始标记",
            >= 250 and <= 349 => "战役名称",
            >= 350 and <= 429 => "职业说明",
            649 => "撤退台词开始标记",
            >= 650 and <= 698 => "撤退台词",
            699 => "暴击台词开始标记",
            >= 700 and <= 798 => "暴击台词",
            >= 800 and <= 920 => "制作人员表",
            >= 922 => "人物列传",
            _ => "原始保留记录",
        };

    private static 导入问题? 核对文件(
        string 相对路径,
        ReadOnlySpan<byte> 数据,
        int 期望字节数,
        string 期望摘要,
        string 文件职责)
    {
        if (数据.Length != 期望字节数)
        {
            return new 导入问题(
                导入问题代码.已知记录长度不符,
                导入问题级别.错误,
                $"导入{文件职责}",
                $"{文件职责}长度不符合当前版本。",
                new 导入位置(相对路径),
                数据.Length.ToString(System.Globalization.CultureInfo.InvariantCulture),
                期望字节数.ToString(System.Globalization.CultureInfo.InvariantCulture),
                处理建议: "停止导入当前文件；禁止裁切、补零或套用其他版本边界。");
        }

        var 实际摘要 = Convert.ToHexStringLower(SHA256.HashData(数据));
        return 实际摘要 == 期望摘要
            ? null
            : new 导入问题(
                导入问题代码.文件摘要不符,
                导入问题级别.错误,
                $"导入{文件职责}",
                $"{文件职责}不是已经核验的当前版本。",
                new 导入位置(相对路径),
                实际摘要,
                期望摘要,
                处理建议: "为新文件版本建立独立适配器，禁止静默沿用当前字段。");
    }

    private static 导入结果<T> 失败<T>(
        string 相对路径,
        string 说明,
        string? 原值 = null,
        string? 期望值 = null) =>
        new(
            default,
            [
                new 导入问题(
                    导入问题代码.已知记录长度不符,
                    导入问题级别.错误,
                    "导入独立E5文件",
                    说明,
                    new 导入位置(相对路径),
                    原值,
                    期望值,
                    处理建议: "停止导入当前文件，回到已确认的文件边界核对。"),
            ]);

    private sealed record Mark分组(
        string 名称,
        int 数量,
        int 宽,
        int 高);
}
