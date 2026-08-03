using System.Buffers.Binary;

namespace 引擎.表现.MonoGame;

public static class WindowsDIB画面解码器
{
    public static 已解码画面 解码八位索引色(byte[] 数据)
    {
        ArgumentNullException.ThrowIfNull(数据);
        if (数据.Length < 40)
        {
            throw new InvalidDataException("DIB资源短于BITMAPINFOHEADER。");
        }

        var 头长度 = BinaryPrimitives.ReadInt32LittleEndian(数据.AsSpan(0, 4));
        var 宽 = BinaryPrimitives.ReadInt32LittleEndian(数据.AsSpan(4, 4));
        var 原始高 = BinaryPrimitives.ReadInt32LittleEndian(数据.AsSpan(8, 4));
        var 平面数 = BinaryPrimitives.ReadUInt16LittleEndian(数据.AsSpan(12, 2));
        var 位数 = BinaryPrimitives.ReadUInt16LittleEndian(数据.AsSpan(14, 2));
        var 压缩 = BinaryPrimitives.ReadUInt32LittleEndian(数据.AsSpan(16, 4));
        var 使用颜色数 = BinaryPrimitives.ReadUInt32LittleEndian(数据.AsSpan(32, 4));
        if (头长度 < 40 || 宽 <= 0 || 原始高 == 0 || 平面数 != 1 || 位数 != 8 || 压缩 != 0)
        {
            throw new InvalidDataException(
                $"只支持未压缩八位索引色DIB，实际头/尺寸/平面/位数/压缩={头长度}/{宽}x{原始高}/{平面数}/{位数}/{压缩}。");
        }

        var 高 = Math.Abs(原始高);
        var 颜色数 = 使用颜色数 == 0 ? 256 : checked((int)使用颜色数);
        if (颜色数 is <= 0 or > 256)
        {
            throw new InvalidDataException($"DIB调色板颜色数不合法：{颜色数}。");
        }

        var 像素起点 = checked(头长度 + 颜色数 * 4);
        var 行字节 = checked((宽 + 3) & ~3);
        if (像素起点 + checked(行字节 * 高) > 数据.Length)
        {
            throw new InvalidDataException("DIB像素数据被截断。");
        }

        var 调色板 = new 像素颜色[颜色数];
        for (var i = 0; i < 颜色数; i += 1)
        {
            var 起点 = 头长度 + i * 4;
            调色板[i] = new 像素颜色(
                数据[起点 + 2],
                数据[起点 + 1],
                数据[起点],
                255);
        }

        var 像素 = new 像素颜色[checked(宽 * 高)];
        for (var y = 0; y < 高; y += 1)
        {
            var 来源Y = 原始高 > 0 ? 高 - 1 - y : y;
            for (var x = 0; x < 宽; x += 1)
            {
                var 颜色号 = 数据[像素起点 + 来源Y * 行字节 + x];
                if (颜色号 >= 颜色数)
                {
                    throw new InvalidDataException($"DIB像素使用了不存在的颜色号{颜色号}。");
                }

                像素[y * 宽 + x] = 调色板[颜色号];
            }
        }

        return new 已解码画面(宽, 高, 像素);
    }
}
