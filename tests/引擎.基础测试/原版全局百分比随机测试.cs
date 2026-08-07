using 引擎.核心.状态;
using 引擎.战斗;

namespace 引擎.基础测试;

public sealed class 原版全局百分比随机测试
{
    [Fact]
    public void 全局百分比与回合概率表使用不同随机来源()
    {
        var 表 = Enumerable.Repeat(100, 200).ToArray();
        var 初始 = 建立状态() with
        {
            全局随机状态 = 0,
            当前回合概率表 = 表,
            我方表位置 = 7,
            敌方表位置 = 11,
        };

        var 全局随机 = new 兼容随机数(初始);
        Assert.True(全局随机.原版全局百分比判断(1));
        var 全局判断后 = 全局随机.导出();
        Assert.Equal(1, 全局判断后.随机消耗序号);
        Assert.Equal(7, 全局判断后.我方表位置);
        Assert.Equal(11, 全局判断后.敌方表位置);

        var 表随机 = new 兼容随机数(初始);
        Assert.False(表随机.概率判断(1));
        var 表判断后 = 表随机.导出();
        Assert.Equal(0, 表判断后.随机消耗序号);
        Assert.Equal(8, 表判断后.我方表位置);
        Assert.Equal(11, 表判断后.敌方表位置);
    }

    [Fact]
    public void 全局百分比按BYTE截断且每次都消耗一次LCG()
    {
        var 随机 = new 兼容随机数(建立状态() with
        {
            全局随机状态 = 0,
            我方表位置 = 17,
            敌方表位置 = 23,
        });

        Assert.False(随机.原版全局百分比判断(0));
        Assert.False(随机.原版全局百分比判断(256));
        Assert.True(随机.原版全局百分比判断(-1));
        Assert.True(随机.原版全局百分比判断(100));

        var 结果 = 随机.导出();
        Assert.Equal(4, 结果.随机消耗序号);
        Assert.Equal(17, 结果.我方表位置);
        Assert.Equal(23, 结果.敌方表位置);
    }

    private static 随机数状态 建立状态() =>
        new(0, new int[200], 0, 0, 战场阵营.我军, 0, null, 0, null);
}
