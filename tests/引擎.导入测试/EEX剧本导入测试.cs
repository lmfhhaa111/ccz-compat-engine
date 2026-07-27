using System.Buffers.Binary;
using 引擎.导入.当前版本;

namespace 引擎.导入测试;

public sealed class EEX剧本导入测试
{
    [Fact]
    public void 最小剧本能保留正文块和来源位置()
    {
        var 数据 = 最小剧本(0x0D);

        var 结果 = 新金庸EEX导入器.尝试导入("R_00.EEX", 数据);

        Assert.True(结果.成功);
        var 剧本 = 结果.值!;
        Assert.Single(剧本.场景);
        Assert.Equal(2, 剧本.命令总数);
        var 入口 = 剧本.场景[0].段[0].命令[0];
        Assert.Equal("正文块入口", 入口.结构);
        Assert.NotNull(入口.子块);
        Assert.Equal(0x0D, 入口.子块!.命令[0].指令号);
        Assert.Equal(22, 入口.子块.命令[0].文件内偏移);
    }

    [Fact]
    public void 未知指令会终止导入而不是跳过()
    {
        var 结果 = 新金庸EEX导入器.尝试导入("坏剧本.EEX", 最小剧本(0x7F));

        Assert.False(结果.成功);
        Assert.Single(结果.问题);
        Assert.Equal("EEX-UNKNOWN-COMMAND", 结果.问题[0].代码);
        Assert.Equal("坏剧本.EEX", 结果.问题[0].位置.文件相对路径);
        Assert.Equal(22, 结果.问题[0].位置.文件内偏移);
    }

    [Fact]
    [Trait("类别", "真实模组")]
    public void 当前R00和S00与既有核对结果一致()
    {
        var 模组目录 = Environment.GetEnvironmentVariable("E5_TEST_MOD_DIR");
        if (string.IsNullOrWhiteSpace(模组目录))
        {
            return;
        }

        var R = 新金庸EEX导入器.尝试导入(
            "R_00.EEX",
            File.ReadAllBytes(Path.Combine(模组目录, "R_00.EEX")));
        var S = 新金庸EEX导入器.尝试导入(
            "S_00.EEX",
            File.ReadAllBytes(Path.Combine(模组目录, "S_00.EEX")));

        Assert.True(R.成功, R.问题.Count > 0 ? R.问题[0].说明 : null);
        Assert.True(S.成功, S.问题.Count > 0 ? S.问题[0].说明 : null);
        Assert.Equal(5, R.值!.场景.Count);
        Assert.Equal(1473, R.值.命令总数);
        Assert.Equal(50, R.值.命令种类.Count);
        Assert.Equal(3, S.值!.场景.Count);
        Assert.Equal(233, S.值.命令总数);
        Assert.Equal(50, S.值.命令种类.Count);
        Assert.Equal(
            76,
            R.值.命令种类.Concat(S.值.命令种类).Distinct().Count());
    }

    private static byte[] 最小剧本(ushort 正文指令)
    {
        var 数据 = new byte[22];
        "EEX\0"u8.CopyTo(数据);
        数据[4] = 1;
        数据[5] = 2;
        BinaryPrimitives.WriteInt32LittleEndian(数据.AsSpan(10, 4), 14);
        BinaryPrimitives.WriteUInt16LittleEndian(数据.AsSpan(14, 2), 1);
        BinaryPrimitives.WriteUInt16LittleEndian(数据.AsSpan(16, 2), 6);
        BinaryPrimitives.WriteUInt16LittleEndian(数据.AsSpan(18, 2), 0);
        BinaryPrimitives.WriteUInt16LittleEndian(数据.AsSpan(20, 2), 2);
        Array.Resize(ref 数据, 24);
        BinaryPrimitives.WriteUInt16LittleEndian(数据.AsSpan(22, 2), 正文指令);
        return 数据;
    }
}
