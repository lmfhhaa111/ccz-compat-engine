using 引擎.核心.状态;
using 引擎.战斗;

namespace 引擎.基础测试;

public sealed class 原版战斗物品库存规则测试
{
    [Theory]
    [InlineData(86, 255)]
    [InlineData(87, 0)]
    [InlineData(103, 16)]
    [InlineData(255, 168)]
    [InlineData(256, 255)]
    [InlineData(343, 0)]
    [InlineData(-1, 168)]
    public void 槽号换算先截低八位再减87(int 输入, int 期望槽号)
    {
        Assert.Equal((byte)期望槽号, 原版战斗物品库存规则.映射库存槽(输入));
    }

    [Fact]
    public void 无效槽和空槽都不改动背包()
    {
        var 背包 = 建立背包(new 物品数量状态(87, 2));

        var 无效槽 = 原版战斗物品库存规则.扣除一次(背包, 86);
        var 空槽 = 原版战斗物品库存规则.扣除一次(背包, 88);

        Assert.Same(背包, 无效槽.背包和金钱);
        Assert.False(无效槽.已扣除);
        Assert.Equal(byte.MaxValue, 无效槽.槽号);
        Assert.Same(背包, 空槽.背包和金钱);
        Assert.False(空槽.已扣除);
        Assert.Equal(1, 空槽.槽号);
    }

    [Fact]
    public void 非零BYTE只扣一次并在归零后移除稀疏项()
    {
        var 背包 = 建立背包(
            new 物品数量状态(87, 2),
            new 物品数量状态(88, 1),
            new 物品数量状态(103, 255));

        var 两个变一个 = 原版战斗物品库存规则.扣除一次(背包, 87);
        var 一个变零 = 原版战斗物品库存规则.扣除一次(两个变一个.背包和金钱, 88);
        var 二百五十五变二百五十四 = 原版战斗物品库存规则.扣除一次(一个变零.背包和金钱, 103);

        Assert.Equal(2, 两个变一个.原数量);
        Assert.Equal(1, 两个变一个.剩余数量);
        Assert.Equal(1, 两个变一个.背包和金钱.物品.Single(项 => 项.物品号 == 87).数量);
        Assert.DoesNotContain(一个变零.背包和金钱.物品, 项 => 项.物品号 == 88);
        Assert.Equal(254, 二百五十五变二百五十四.背包和金钱.物品.Single(项 => 项.物品号 == 103).数量);
    }

    [Fact]
    public void 非规范输入按低八位找到同一个原版槽()
    {
        var 背包 = 建立背包(
            new 物品数量状态(87, 2),
            new 物品数量状态(255, 3));

        var 三百四十三 = 原版战斗物品库存规则.扣除一次(背包, 343);
        var 负一 = 原版战斗物品库存规则.扣除一次(三百四十三.背包和金钱, -1);

        Assert.Equal(87, 三百四十三.规范物品号);
        Assert.Equal(1, 三百四十三.背包和金钱.物品.Single(项 => 项.物品号 == 87).数量);
        Assert.Equal(255, 负一.规范物品号);
        Assert.Equal(2, 负一.背包和金钱.物品.Single(项 => 项.物品号 == 255).数量);
    }

    [Fact]
    public void 零数量不下溢而非法宽数量立即报错()
    {
        var 零数量 = 建立背包(new 物品数量状态(87, 0));
        var 结果 = 原版战斗物品库存规则.扣除一次(零数量, 87);

        Assert.Same(零数量, 结果.背包和金钱);
        Assert.False(结果.已扣除);
        Assert.Throws<InvalidDataException>(() =>
            原版战斗物品库存规则.扣除一次(
                建立背包(new 物品数量状态(87, 256)),
                87));
    }

    [Fact]
    public void 稀疏背包出现重复物品号时拒绝猜测查找顺序()
    {
        var 重复 = 建立背包(
            new 物品数量状态(87, 2),
            new 物品数量状态(87, 3));

        Assert.Throws<InvalidDataException>(() =>
            原版战斗物品库存规则.扣除一次(重复, 87));
    }

    private static 背包和金钱状态 建立背包(params 物品数量状态[] 物品) =>
        new(金钱: 123, 物品, 装备实例: []);
}
