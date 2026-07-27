using System.Buffers.Binary;
using System.IO.Compression;
using System.Security.Cryptography;

namespace 引擎.数据.当前版本;

public sealed record R人物动作规则(
    int 动作号,
    IReadOnlyList<int> 物理帧序列);

public sealed record R人物显示规则(
    string 协议,
    string 来源表SHA256,
    IReadOnlyList<int> 人物R形象号,
    IReadOnlyList<R人物动作规则> 动作);

public static class 当前版本R人物显示规则
{
    public const string 协议 = "当前版本R人物显示规则/1";
    public const string 来源表SHA256 =
        "29139fbb4b59b18156a08bd5f40a2f754de408b01b354d9b4f07555aaffd7c6f";

    public static R人物显示规则 建立()
    {
        var 原始 = 解压当前表(
            "H4sIAAAAAAACA+XU5XMTURTG4R/u7loo7u4Ud01wd2dwpzgtDA7FobgTYPDg1iKhxWGwoQz2f3B22SWbmxsavjHD+8zZ2c3dWcm9ZyENaUlHejKQkUxkJgtZyUZ2cpCTXOQmD3nJR34KUJBCFKYIRSlGcUpQkghKUZpIylCWcpSnAhWpRGWqUJVqVKcGNalFbepQl3rUpwENaURjmtCUKJrRnBa0pBWtaUNb2tGeDnSkE53pQle60R0XbnqIXvSmD33pR38GMJBBYghD8YkRjGQUoxnDWMYxnolMkJrEZKaYEpjBTGYxmznMZR7ziWYBC1nEYpawlGUsJ0bu5GKlWMVq1rCWdaxnAxvZRBybpQzb2cFOdrGbePawl33s5wAHOcRhjnCUYxznBCfxcIrTws1ZznGBi1ziMl6ucFXqJjfMusVt8yyvJcFyR3FXESoeGfOIexq62PdL1NDFHrsfphTLAw1d7LGHltTySMOnoYs99lgRKsmKUHmiCO8sQ4ziTzPhfINQ0f/TKQ7BKyFQkiI+yHVF8l+w43Y8xweuSd995yvfpOdc5m9PecZz3vJDvgLOvDO3cb+Pt1q2sMLsV/8q2Sbb12ZvG17yKuA6Ri/abxir7YVEx8q385HPvCf1GN+v6UxjqsxoFMMYTE/pRl/APBl5wRvr+ItUZNB1PimGW6IV4famVyNJw5nz/7UzFv/ev03/9H6/8hN5/oncAAgAAA==");
        if (原始.Length != 2048)
        {
            throw new InvalidDataException($"当前版本R人物形象表长度错误：{原始.Length}。");
        }

        var 摘要 = Convert.ToHexStringLower(SHA256.HashData(原始));
        if (!string.Equals(摘要, 来源表SHA256, StringComparison.Ordinal))
        {
            throw new InvalidDataException($"当前版本R人物形象表摘要错误：{摘要}。");
        }

        var 形象 = new int[1024];
        for (var i = 0; i < 形象.Length; i += 1)
        {
            形象[i] = BinaryPrimitives.ReadUInt16LittleEndian(原始.AsSpan(i * 2, 2));
        }

        IReadOnlyList<R人物动作规则> 动作 =
        [
            new(0, [0, 1, 0, 2]),
            new(1, [3]),
            new(2, [4]),
            new(3, [5]),
            new(4, [6]),
            new(5, [7]),
            new(6, [8]),
            new(7, [9]),
            new(8, [10]),
            new(9, [11]),
            new(10, [12]),
            new(11, [13]),
            new(12, [14]),
            new(13, [15]),
            new(14, [16]),
            new(15, [17]),
            new(16, [18]),
            new(17, [19]),
        ];
        return new R人物显示规则(协议, 来源表SHA256, 形象, 动作);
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
