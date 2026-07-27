using System.Buffers.Binary;
using 引擎.导入.原始格式;
using 引擎.导入.当前版本;
using 引擎.数据.导入诊断;

namespace 引擎.导入测试;

public sealed class LS封包与DATA测试
{
    [Fact]
    public void 太短的LS文件返回目录错误()
    {
        var 结果 = LS封包读取器.尝试读取("坏文件.E5", new byte[10]);

        Assert.False(结果.成功);
        Assert.Equal(导入问题代码.封包目录越界, 结果.问题.Single().代码);
    }

    [Fact]
    public void 错误LS文件头被明确拒绝()
    {
        var 数据 = new byte[0x11c];
        "NOPE"u8.CopyTo(数据);

        var 结果 = LS封包读取器.尝试读取("坏文件.E5", 数据);

        Assert.False(结果.成功);
        Assert.Contains("文件头", 结果.问题.Single().说明, StringComparison.Ordinal);
    }

    [Fact]
    public void 目录尾部不足十二字节时按填充处理()
    {
        var 数据 = new byte[0x124];
        "Ls12"u8.CopyTo(数据);
        BinaryPrimitives.WriteUInt32BigEndian(数据.AsSpan(0x110, 4), 4);
        BinaryPrimitives.WriteUInt32BigEndian(数据.AsSpan(0x114, 4), 4);
        BinaryPrimitives.WriteUInt32BigEndian(数据.AsSpan(0x118, 4), 0x120);
        数据.AsSpan(0x11c, 4).Fill(0x7f);
        new byte[] { 1, 2, 3, 4 }.CopyTo(数据, 0x120);

        var 结果 = LS封包读取器.尝试读取("带目录填充.E5", 数据);

        Assert.True(结果.成功);
        Assert.Single(结果.值!.条目);
        Assert.Equal([1, 2, 3, 4], 结果.值.条目[0].解码数据);
    }

    [Fact]
    [Trait("类别", "真实模组")]
    public void 当前真实DATA十个分区逐项一致()
    {
        var 模组目录 = Environment.GetEnvironmentVariable("E5_TEST_MOD_DIR");
        if (string.IsNullOrWhiteSpace(模组目录))
        {
            return;
        }

        var 文件数据 = File.ReadAllBytes(Path.Combine(模组目录, "DATA.E5"));
        var 封包结果 = LS封包读取器.尝试读取("DATA.E5", 文件数据);
        Assert.True(
            封包结果.成功,
            string.Join(Environment.NewLine, 封包结果.问题.Select(问题 => $"{问题.代码}: {问题.说明}")));
        var DATA结果 = 新金庸DATA导入器.尝试导入(封包结果.值!);

        Assert.True(DATA结果.成功);
        Assert.Equal(10, DATA结果.值!.分区.Count);
        Assert.Equal(1024, DATA结果.值.分区[0].记录数);
        Assert.Equal(74, DATA结果.值.分区[5].记录数);
        Assert.All(DATA结果.值.分区.Skip(6), 项 => Assert.Single(项.来源.未知字段));
    }

    [Fact]
    [Trait("类别", "真实模组")]
    public void 当前真实ITEM五个压缩条目与Node结果一致()
    {
        var 模组目录 = Environment.GetEnvironmentVariable("E5_TEST_MOD_DIR");
        if (string.IsNullOrWhiteSpace(模组目录))
        {
            return;
        }

        var 文件数据 = File.ReadAllBytes(Path.Combine(模组目录, "ITEM.E5"));
        var 结果 = LS封包读取器.尝试读取("ITEM.E5", 文件数据);

        Assert.True(
            结果.成功,
            string.Join(Environment.NewLine, 结果.问题.Select(问题 => $"{问题.代码}: {问题.说明}")));
        Assert.Equal("f792b677f50596be40e9e59ff25eeac3f045795e6a58e34bfd1447895c74458e", 结果.值!.文件SHA256);
        Assert.Equal(129, 结果.值.条目.Count);
        var 压缩条目 = 结果.值.条目.Where(项 => 项.已压缩).ToArray();
        Assert.Equal([10, 11, 15, 16, 17], 压缩条目.Select(项 => 项.零基条目号));
        Assert.Equal(
            [
                "eddb753e7afe4f67e25e0aa02b8754fd1ce3f9717562fdd15280a3eca486f834",
                "6fcd588713a98efc5183612fdbbb39261b10eb8cc27c24c02b95624ff65990c5",
                "f1f29d492cb68e0f626203dc3861e6de372d671d724272db7826b43857e09c5a",
                "07608516b7acbb625f617e5789e2cb3bbb7809d4644b912b20a190aa28c62b17",
                "29dd7e4de69bd12fbc1261173b5ff3361261dc9491b53045107da2a649b2ff63",
            ],
            压缩条目.Select(项 => 项.解码字节SHA256));
    }

    [Fact]
    [Trait("类别", "真实模组")]
    public void 当前二十一个LS文件全部由CSharp解码()
    {
        var 模组目录 = Environment.GetEnvironmentVariable("E5_TEST_MOD_DIR");
        if (string.IsNullOrWhiteSpace(模组目录))
        {
            return;
        }

        var 已通过文件 = new List<string>();
        foreach (var 文件名 in 新金庸LS文件导入器.预期文件名)
        {
            var 文件数据 = File.ReadAllBytes(Path.Combine(模组目录, 文件名));
            var 结果 = 新金庸LS文件导入器.尝试导入(文件名, 文件数据);

            Assert.True(
                结果.成功,
                string.Join(Environment.NewLine, 结果.问题.Select(问题 => $"{问题.代码}: {问题.说明}")));
            Assert.All(结果.值!.条目, 条目 => Assert.Equal(条目.解码字节数, 条目.解码数据.Length));
            已通过文件.Add(文件名);
        }

        Assert.Equal(21, 已通过文件.Count);
    }

    [Fact]
    public void 当前LS适配器拒绝未知文件名()
    {
        var 结果 = 新金庸LS文件导入器.尝试导入("没见过.e5", new byte[0x11c]);

        Assert.False(结果.成功);
        Assert.Equal(导入问题代码.不支持的文件格式, 结果.问题.Single().代码);
    }
}
