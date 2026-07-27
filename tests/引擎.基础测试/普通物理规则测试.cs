using 引擎.核心.状态;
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

    [Theory]
    [InlineData(0, 4, 3, 0)]
    [InlineData(0, 4, 5, 10)]
    [InlineData(0, 5, 4, 5)]
    [InlineData(1, 5, 4, 0)]
    [InlineData(1, 3, 4, 10)]
    [InlineData(2, 4, 5, 0)]
    [InlineData(2, 4, 3, 10)]
    [InlineData(3, 3, 4, 0)]
    [InlineData(3, 5, 4, 10)]
    public void 正面零点侧面五点背面十点(
        int 目标朝向,
        int 攻击X,
        int 攻击Y,
        int 期望) =>
        Assert.Equal(
            期望,
            第一阶段普通物理规则.计算方向加成率(
                new 坐标(攻击X, 攻击Y),
                new 坐标(4, 4),
                目标朝向));
}
