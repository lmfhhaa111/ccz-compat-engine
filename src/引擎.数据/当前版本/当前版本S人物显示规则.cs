using System.Buffers.Binary;
using System.IO.Compression;
using System.Security.Cryptography;

namespace 引擎.数据.当前版本;

public sealed record S人物显示规则(
    string 协议,
    string 来源表SHA256,
    IReadOnlyList<int> 人物S特殊形象号);

/// <summary>
/// 当前游戏程序真正使用的S战场形象表和UNIT条目换算规则。
/// 外部PERSON.E5是旧制作旁表，不能代替这里的16位主表。
/// </summary>
public static class 当前版本S人物显示规则
{
    public const string 协议 = "当前版本S人物显示规则/1";
    public const string 来源表SHA256 =
        "01477932dc0618eae5fff7ce33d1384769f9b2f80b2c2346a22620f7e446cdc2";

    public static S人物显示规则 建立()
    {
        var 原始 = 解压当前表(
            "H4sIAAAAAAACA2NgwAYkGLCDOIYkhnAomwmIdRh4GTKg/EgGFiiEgVI03TEM8UBSFspjxGGHL5wVxRCNQw0nAz7gCoUwEI4mr89QyJDAYMegiKHTnkGbwZ8hGc7XBoogAxmGRJy2xjKIMjgw2OJ0M/FAGQiVkCCpIJxIOApGCuCEQ+JFVTBMiSBoTzUJEDXHMjDwACGELc3AhiTnzcANzFsQYAaFpABDItTwQCEhUIHErgJC4oEHEMNysiCDPJKMMVH6q9AgLlBJJBwFowAEAFuaBVoACAAA");
        if (原始.Length != 2048)
        {
            throw new InvalidDataException($"当前版本S人物形象表长度错误：{原始.Length}。");
        }

        var 摘要 = Convert.ToHexStringLower(SHA256.HashData(原始));
        if (!string.Equals(摘要, 来源表SHA256, StringComparison.Ordinal))
        {
            throw new InvalidDataException($"当前版本S人物形象表摘要错误：{摘要}。");
        }

        var 形象 = new int[1024];
        for (var i = 0; i < 形象.Length; i += 1)
        {
            形象[i] = BinaryPrimitives.ReadUInt16LittleEndian(原始.AsSpan(i * 2, 2));
        }

        return new S人物显示规则(协议, 来源表SHA256, 形象);
    }

    public static int 计算UNIT条目号(int S特殊形象号, int 职业号, int 阵营槽)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(S特殊形象号);
        ArgumentOutOfRangeException.ThrowIfNegative(职业号);
        ArgumentOutOfRangeException.ThrowIfNegative(阵营槽);
        var 逻辑号 = S特殊形象号 switch
        {
            0 => 职业号,
            < 33 => 80 + 3 * (S特殊形象号 - 1) + 职业号 % 3,
            _ => S特殊形象号 + 143,
        };
        var 条目号 = 逻辑号 < 80
            ? 3 * 逻辑号 + Math.Min(阵营槽, 2)
            : 逻辑号 + 160;
        if (条目号 is < 0 or >= 427)
        {
            throw new InvalidDataException(
                $"S形象{S特殊形象号}、职业{职业号}、阵营槽{阵营槽}换算到越界UNIT条目{条目号}。");
        }

        return 条目号;
    }

    private static byte[] 解压当前表(string 压缩Base64)
    {
        using var 输入 = new MemoryStream(Convert.FromBase64String(压缩Base64));
        using var 解压 = new GZipStream(输入, CompressionMode.Decompress);
        using var 输出 = new MemoryStream();
        解压.CopyTo(输出);
        return 输出.ToArray();
    }
}
