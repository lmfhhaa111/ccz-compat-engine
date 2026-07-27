using System.Buffers.Binary;
using System.Text;

namespace 引擎.表现.MonoGame;

public sealed record Wav格式(
    ushort 编码,
    ushort 声道数,
    uint 采样率,
    ushort 每样本位数);

public static class Wav格式识别器
{
    public static Wav格式 识别(ReadOnlySpan<byte> 数据)
    {
        if (数据.Length < 12
            || !数据[..4].SequenceEqual("RIFF"u8)
            || !数据.Slice(8, 4).SequenceEqual("WAVE"u8))
        {
            throw new InvalidDataException("文件不是RIFF WAVE。");
        }

        var 位置 = 12;
        while (位置 + 8 <= 数据.Length)
        {
            var 块名 = Encoding.ASCII.GetString(数据.Slice(位置, 4));
            var 长度 = checked((int)BinaryPrimitives.ReadUInt32LittleEndian(数据.Slice(位置 + 4, 4)));
            var 内容起点 = 位置 + 8;
            if (长度 < 0 || 内容起点 + 长度 > 数据.Length)
            {
                throw new InvalidDataException($"WAV的{块名}块越界。");
            }

            if (块名 == "fmt ")
            {
                if (长度 < 16)
                {
                    throw new InvalidDataException("WAV的fmt块短于16字节。");
                }

                return new Wav格式(
                    BinaryPrimitives.ReadUInt16LittleEndian(数据.Slice(内容起点, 2)),
                    BinaryPrimitives.ReadUInt16LittleEndian(数据.Slice(内容起点 + 2, 2)),
                    BinaryPrimitives.ReadUInt32LittleEndian(数据.Slice(内容起点 + 4, 4)),
                    BinaryPrimitives.ReadUInt16LittleEndian(数据.Slice(内容起点 + 14, 2)));
            }

            位置 = checked(内容起点 + 长度 + (长度 & 1));
        }

        throw new InvalidDataException("WAV缺少fmt块。");
    }
}
