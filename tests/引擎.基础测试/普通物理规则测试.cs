using 引擎.战斗;

namespace 引擎.基础测试;

public sealed class 普通物理规则测试
{
    [Theory]
    [InlineData(100, 50, 100)]
    [InlineData(50, 50, 90)]
    [InlineData(40, 50, 78)]
    [InlineData(20, 60, 30)]
    public void 普通攻击基础命中曲线分段取整正确(int 攻击, int 防守, int 期望) =>
        Assert.Equal(期望, 第一阶段普通物理规则.计算基础命中率(攻击, 防守));

    [Theory]
    [InlineData(49, 50, 1)]
    [InlineData(50, 50, 2)]
    [InlineData(75, 50, 11)]
    [InlineData(100, 50, 20)]
    [InlineData(125, 50, 60)]
    [InlineData(150, 50, 100)]
    public void 连续攻击与重击共用的概率曲线逐段正确(int 攻击, int 防守, int 期望) =>
        Assert.Equal(
            期望,
            第一阶段普通物理规则.计算连续或重击概率(攻击, 防守));
}
