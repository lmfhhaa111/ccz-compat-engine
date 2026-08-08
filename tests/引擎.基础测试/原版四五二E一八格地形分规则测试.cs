using 引擎.战斗;

namespace 引擎.基础测试;

public sealed class 原版四五二E一八格地形分规则测试
{
    [Theory]
    [InlineData(101u, 20u)]
    [InlineData(uint.MaxValue, 42_949_672u)]
    [InlineData(0x80000000u, 0u)]
    public void 百分之二十先按UINT32低位回绕再做无符号除法(
        uint 最大HP,
        uint 期望阈值) =>
        Assert.Equal(
            期望阈值,
            原版四五二E一八格地形分规则.计算百分之二十阈值(最大HP));

    [Fact]
    public void 非据点把真实地形号作为移动消耗索引参数且没有据点分()
    {
        byte 收到参数 = byte.MaxValue;
        var 结果 = 原版四五二E一八格地形分规则.计算(
            0x11,
            19,
            101,
            0,
            参数 =>
            {
                收到参数 = 参数;
                return 14;
            });

        Assert.Equal(0x11, 收到参数);
        Assert.Equal(0, 结果.据点分);
        Assert.Equal(0x11, 结果.移动消耗索引参数);
        Assert.Equal(14, 结果.地形发挥);
        Assert.Equal(4, 结果.附加分);
    }

    [Theory]
    [InlineData(19u, 8, 0)]
    [InlineData(20u, 1, 20)]
    public void 据点按取整后的百分之二十阈值决定分数和地形发挥参数(
        uint 当前HP,
        byte 期望据点分,
        byte 期望地形参数)
    {
        byte 收到参数 = byte.MaxValue;
        var 结果 = 原版四五二E一八格地形分规则.计算(
            0x12,
            当前HP,
            101,
            0,
            参数 =>
            {
                收到参数 = 参数;
                return 10;
            });

        Assert.Equal(20u, 结果.百分之二十阈值);
        Assert.Equal(期望据点分, 结果.据点分);
        Assert.Equal(期望地形参数, 收到参数);
        Assert.Equal(期望地形参数, 结果.移动消耗索引参数);
        Assert.Equal(期望据点分, 结果.附加分);
    }

    [Fact]
    public void 零阈值虽然通过无符号比较但返回零所以仍按低血加八分()
    {
        var 结果 = 原版四五二E一八格地形分规则.计算(
            0x16,
            1,
            4,
            0,
            参数 =>
            {
                Assert.Equal(0, 参数);
                return 10;
            });

        Assert.Equal(0u, 结果.百分之二十阈值);
        Assert.Equal(8, 结果.据点分);
        Assert.Equal(8, 结果.附加分);
    }

    [Fact]
    public void 决斗内部模式二在据点固定加一并把A0交给地形发挥()
    {
        byte 收到参数 = 0;
        var 结果 = 原版四五二E一八格地形分规则.计算(
            0x14,
            0,
            0,
            2,
            参数 =>
            {
                收到参数 = 参数;
                return 12;
            });

        Assert.Equal(0xA0, 收到参数);
        Assert.Equal(1, 结果.据点分);
        Assert.Equal(0xA0, 结果.移动消耗索引参数);
        Assert.Equal(3, 结果.附加分);
    }

    [Fact]
    public void 方针四调用者也能消费据点和地形附加分()
    {
        const byte 方针四原有落点分 = 250;
        var 结果 = 原版四五二E一八格地形分规则.计算(
            0x15,
            20,
            101,
            0,
            _ => 14);

        var 方针四最终分 = Math.Min(255, 方针四原有落点分 + 结果.附加分);

        Assert.Equal(5, 结果.附加分);
        Assert.Equal(255, 方针四最终分);
    }
}
