using 引擎.核心.状态;
using 引擎.战斗;

namespace 引擎.基础测试;

public sealed class 兼容随机数测试
{
    [Fact]
    public void 种子零的前十个原始值与原引擎一致()
    {
        var 随机 = new 兼容随机数(建立状态());
        var 结果 = Enumerable.Range(0, 10).Select(_ => 随机.下一个十五位()).ToArray();

        Assert.Equal(
            [0, 21468, 9988, 22117, 3498, 16927, 16045, 19741, 12122, 8410],
            结果);
        Assert.Equal(10, 随机.导出().随机消耗序号);
    }

    [Fact]
    public void 上界零和一都不消耗状态()
    {
        var 随机 = new 兼容随机数(建立状态() with { 全局随机状态 = 123U });

        Assert.Equal(0, 随机.小于(0));
        Assert.Equal(0, 随机.小于(1));

        Assert.Equal(123U, 随机.导出().全局随机状态);
        Assert.Equal(0, 随机.导出().随机消耗序号);
    }

    [Fact]
    public void 回合表分成双方各一百项并独立循环()
    {
        var 表 = Enumerable.Range(1, 200).Select(项 => (项 - 1) % 100 + 1).ToArray();
        var 随机 = new 兼容随机数(建立状态() with { 当前回合概率表 = 表 });

        Assert.True(随机.概率判断(1));
        var 我方后 = 随机.导出();
        Assert.Equal(1, 我方后.我方表位置);
        Assert.Equal(0, 我方后.敌方表位置);

        随机 = new 兼容随机数(我方后 with { 当前使用方 = 战场阵营.敌军 });
        Assert.True(随机.概率判断(1));
        Assert.Equal(1, 随机.导出().我方表位置);
        Assert.Equal(1, 随机.导出().敌方表位置);
    }

    [Fact]
    public void 生成回合表恰好消耗两百次并重置读表位置()
    {
        var 随机 = new 兼容随机数(
            建立状态() with { 我方表位置 = 9, 敌方表位置 = 13 });

        随机.生成回合概率表();

        var 状态 = 随机.导出();
        Assert.Equal(200, 状态.随机消耗序号);
        Assert.Equal(0, 状态.我方表位置);
        Assert.Equal(0, 状态.敌方表位置);
        Assert.All(状态.当前回合概率表, 值 => Assert.InRange(值, 1, 100));
    }

    private static 随机数状态 建立状态() =>
        new(0, new int[200], 0, 0, 战场阵营.我军, 0, null, 0, null);
}
