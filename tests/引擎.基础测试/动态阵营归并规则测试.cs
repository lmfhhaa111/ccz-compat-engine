using 引擎.核心.状态;

namespace 引擎.基础测试;

public sealed class 动态阵营归并规则测试
{
    [Fact]
    public void 原版开关为零时敌军和援军同组()
    {
        var 敌军 = 战场阵营关系.取得规则阵营(2, 0);
        var 援军 = 战场阵营关系.取得规则阵营(3, 0);

        Assert.Equal(战场阵营.敌军, 敌军);
        Assert.Equal(战场阵营.敌军, 援军);
        Assert.True(战场阵营关系.同一方(敌军, 援军));
    }

    [Fact]
    public void 原版开关非零时敌军和援军分成两组()
    {
        var 敌军 = 战场阵营关系.取得规则阵营(2, 1);
        var 援军 = 战场阵营关系.取得规则阵营(3, byte.MaxValue);

        Assert.Equal(战场阵营.敌军, 敌军);
        Assert.Equal(战场阵营.援军, 援军);
        Assert.False(战场阵营关系.同一方(敌军, 援军));
        Assert.True(战场阵营关系.属于敌方(敌军));
        Assert.True(战场阵营关系.属于敌方(援军));
    }

    [Theory]
    [InlineData(0, 1)]
    [InlineData(1, 1)]
    [InlineData(2, 0)]
    [InlineData(3, 2)]
    [InlineData(4, 0)]
    [InlineData(5, 1)]
    [InlineData(255, 1)]
    public void 动态组保留原版有符号BYTE比较(byte 原版分类, int 期望组)
    {
        Assert.Equal(
            期望组,
            战场阵营关系.取得原版动态阵营组(原版分类, 1));
    }
}
