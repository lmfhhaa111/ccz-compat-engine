using 引擎.战斗;
using 引擎.数据.当前版本;

namespace 引擎.基础测试;

public sealed class 装备效果等级缩放测试
{
    private static readonly IReadOnlyList<byte> 覆盖表 =
        当前版本战斗常量表.装备效果满10级覆盖表;

    [Fact]
    public void 满10级覆盖表逐字节保留当前原程序数据()
    {
        Assert.Equal(73, 覆盖表.Count);
        Assert.Equal(0xFE, 覆盖表[0x34 - 0x1A]);
        Assert.Equal(0x02, 覆盖表[0x33 - 0x1A]);
        Assert.Equal(0x3F, 覆盖表[0x66 - 0x2C]);
        Assert.Equal(0xFF, 覆盖表[0x6C - 0x2C]);
    }

    [Theory]
    [InlineData(0x34, 10, 6, 10)]
    [InlineData(0x34, 10, 7, 15)]
    [InlineData(0x34, 10, 10, 15)] // 表值0xFE：保留七级分支的计算值
    [InlineData(0x33, 4, 6, 4)]
    [InlineData(0x33, 4, 7, 7)]
    [InlineData(0x33, 4, 10, 2)]
    [InlineData(0x32, 5, 7, 10)]
    [InlineData(0x36, 5, 7, 6)]
    [InlineData(0x1F, 4, 1, 8)]
    [InlineData(0x1F, 4, 7, 32)]
    [InlineData(0x1F, 4, 10, 255)]
    [InlineData(0x66, 8, 7, 8)]
    [InlineData(0x66, 8, 10, 63)]
    [InlineData(0x6C, 8, 7, 8)]
    [InlineData(0x6C, 8, 10, 255)]
    public void 等级分支与满级表严格翻译0420119(
        int 效果号,
        int 原值,
        int 等级,
        int 预期)
    {
        var 实际 = 当前版本特殊效果规则.按原版装备等级缩放(
            效果号,
            原值,
            等级,
            覆盖表);

        Assert.Equal(预期, 实际);
    }
}
