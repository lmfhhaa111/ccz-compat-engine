using 引擎.战斗;

namespace 引擎.基础测试;

public sealed class 特殊效果合并规则测试
{
    [Fact]
    public void 双通道四种合并模式保持原版DWORD语义()
    {
        Assert.Equal(30U, 当前版本特殊效果规则.合并原版规则值(10, 20, 0));
        Assert.Equal(20U, 当前版本特殊效果规则.合并原版规则值(10, 20, 1));
        Assert.Equal(0b1111U, 当前版本特殊效果规则.合并原版规则值(0b0101, 0b1010, 3));
        Assert.Equal(99U, 当前版本特殊效果规则.合并原版规则值(8, 99, 2));
        Assert.Equal(7U, 当前版本特殊效果规则.合并原版规则值(7, 99, 2));
        Assert.Equal(3U, 当前版本特殊效果规则.合并原版规则值(8, 3, 2));
        Assert.Equal(0U, 当前版本特殊效果规则.合并原版规则值(uint.MaxValue, 1, 0));
    }

    [Fact]
    public void 装备槽模式一是相加而不是取最大值()
    {
        var 结果 = 当前版本特殊效果规则.合并原版装备槽值(50, 40, 1, 1);
        Assert.Equal(90U, 结果);

        结果 = 当前版本特殊效果规则.合并原版装备槽值(结果, 200, 1, 2);
        Assert.Equal(255U, 结果);
    }

    [Fact]
    public void 装备槽的枚举位并和指定槽模式按原版分派()
    {
        Assert.Equal(7U, 当前版本特殊效果规则.合并原版装备槽值(7, 2, 2, 1));
        Assert.Equal(2U, 当前版本特殊效果规则.合并原版装备槽值(3, 2, 2, 1));
        Assert.Equal(7U, 当前版本特殊效果规则.合并原版装备槽值(5, 2, 3, 1));
        Assert.Equal(9U, 当前版本特殊效果规则.合并原版装备槽值(5, 9, 4, 1));
        Assert.Equal(5U, 当前版本特殊效果规则.合并原版装备槽值(5, 9, 6, 0));
        Assert.Equal(9U, 当前版本特殊效果规则.合并原版装备槽值(5, 9, 6, 1));
    }
}
