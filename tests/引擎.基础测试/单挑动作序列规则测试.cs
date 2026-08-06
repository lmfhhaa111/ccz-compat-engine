using 引擎.核心.状态;
using 引擎.战斗;

namespace 引擎.基础测试;

public sealed class 单挑动作序列规则测试
{
    [Theory]
    [InlineData(39, 3)]
    [InlineData(40, 4)]
    [InlineData(44, 4)]
    [InlineData(45, 5)]
    [InlineData(255, 5)]
    public void 动作数量按原版智力阈值分成三四五项(byte 智力, int 期望数量)
    {
        var 随机 = new 兼容随机数(建立随机状态());

        var 动作 = 第一阶段单挑系统.生成原版预演动作(智力, 随机);

        Assert.Equal(期望数量, 动作.Count);
        Assert.All(动作, 项 => Assert.InRange(项, 0, 13));
    }

    [Fact]
    public void 同组九至十三只接受第一次并保留每次重抽的随机消费()
    {
        var 随机 = new 兼容随机数(建立随机状态());

        var 第一组 = 第一阶段单挑系统.生成原版预演动作(45, 随机);
        var 第二组 = 第一阶段单挑系统.生成原版预演动作(45, 随机);

        Assert.Equal([0, 6, 6, 11, 1], 第一组);
        Assert.Equal([1, 1, 12, 4, 3], 第二组);
        Assert.Equal(13, 随机.导出().随机消耗序号);
        Assert.Single(第一组, 项 => 项 >= 9);
        Assert.Single(第二组, 项 => 项 >= 9);
    }

    private static 随机数状态 建立随机状态() =>
        new(0, new int[200], 0, 0, 战场阵营.我军, 0, null, 0, null);
}
