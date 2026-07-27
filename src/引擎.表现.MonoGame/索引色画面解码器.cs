using System.Buffers.Binary;
using 引擎.数据.当前版本;

namespace 引擎.表现.MonoGame;

public readonly record struct 像素颜色(byte 红, byte 绿, byte 蓝, byte 透明度);

public sealed record 已解码画面(int 宽, int 高, IReadOnlyList<像素颜色> 像素);

public static class 索引色画面解码器
{
    public static IReadOnlyList<像素颜色> 解码调色板(
        byte[] 蓝红绿字节,
        bool 分量已经是四位值 = false)
    {
        if (蓝红绿字节.Length % 3 != 0)
        {
            throw new InvalidDataException("调色板长度不是3的整数倍。");
        }

        var 结果 = new 像素颜色[蓝红绿字节.Length / 3];
        for (var i = 0; i < 结果.Length; i += 1)
        {
            var 起点 = i * 3;
            var 蓝 = 还原分量(蓝红绿字节[起点], 分量已经是四位值);
            var 红 = 还原分量(蓝红绿字节[起点 + 1], 分量已经是四位值);
            var 绿 = 还原分量(蓝红绿字节[起点 + 2], 分量已经是四位值);
            结果[i] = new 像素颜色(
                红,
                绿,
                蓝,
                255);
        }

        return 结果;
    }

    private static byte 还原分量(byte 原值, bool 已经是四位值)
    {
        if (已经是四位值)
        {
            if (原值 > 15)
            {
                throw new InvalidDataException($"内置调色板分量{原值}超过15。");
            }

            return (byte)(原值 * 16);
        }

        return (byte)((原值 >> 4) * 16);
    }

    public static 已解码画面 解码普通画面(
        int 宽,
        int 高,
        byte[] 索引,
        IReadOnlyList<像素颜色> 调色板,
        bool 零号透明)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(宽);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(高);
        if (索引.Length > 宽 * 高)
        {
            throw new InvalidDataException($"索引色画面数据过长：{索引.Length}>{宽 * 高}。");
        }

        var 结果 = new 像素颜色[宽 * 高];
        for (var i = 0; i < 结果.Length; i += 1)
        {
            var 颜色号 = i < 索引.Length ? 索引[i] : (byte)0;
            if (颜色号 >= 调色板.Count)
            {
                throw new InvalidDataException($"画面使用了调色板中不存在的颜色号{颜色号}。");
            }

            var 颜色 = 调色板[颜色号];
            结果[i] = 零号透明 && 颜色号 == 0
                ? new 像素颜色(0, 0, 0, 0)
                : 颜色;
        }

        return new 已解码画面(宽, 高, 结果);
    }

    public static 已解码画面 拼合战场图块(
        int 格宽,
        int 格高,
        int 图块边长,
        byte[] 图块像素,
        IReadOnlyList<像素颜色> 调色板)
    {
        var 每块 = checked(图块边长 * 图块边长);
        if (图块像素.Length != checked(格宽 * 格高 * 每块))
        {
            throw new InvalidDataException("HM图块像素长度与地图尺寸不符。");
        }

        var 宽 = checked(格宽 * 图块边长);
        var 高 = checked(格高 * 图块边长);
        var 平面索引 = new byte[checked(宽 * 高)];
        for (var 格Y = 0; 格Y < 格高; 格Y += 1)
        {
            for (var 格X = 0; 格X < 格宽; 格X += 1)
            {
                var 图块起点 = (格Y * 格宽 + 格X) * 每块;
                for (var 像素Y = 0; 像素Y < 图块边长; 像素Y += 1)
                {
                    图块像素.AsSpan(图块起点 + 像素Y * 图块边长, 图块边长)
                        .CopyTo(平面索引.AsSpan(
                            (格Y * 图块边长 + 像素Y) * 宽 + 格X * 图块边长,
                            图块边长));
                }
            }
        }

        return 解码普通画面(宽, 高, 平面索引, 调色板, false);
    }

    public static 已解码画面 解码单色字模(单色字模 字模)
    {
        if (字模.大端逐行位图.Length != 字模.高 * 2 || 字模.宽 != 16)
        {
            throw new InvalidDataException("当前Font字模不是已确认的16×16格式。");
        }

        var 像素 = new 像素颜色[字模.宽 * 字模.高];
        for (var y = 0; y < 字模.高; y += 1)
        {
            var 行 = BinaryPrimitives.ReadUInt16BigEndian(字模.大端逐行位图.AsSpan(y * 2, 2));
            for (var x = 0; x < 字模.宽; x += 1)
            {
                var 点亮 = (行 & (1 << (15 - x))) != 0;
                像素[y * 字模.宽 + x] = 点亮
                    ? new 像素颜色(255, 255, 255, 255)
                    : new 像素颜色(0, 0, 0, 0);
            }
        }

        return new 已解码画面(字模.宽, 字模.高, 像素);
    }
}
