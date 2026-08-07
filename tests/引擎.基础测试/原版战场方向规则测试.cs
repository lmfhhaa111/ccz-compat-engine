using 引擎.核心.状态;
using 引擎.战斗;

namespace 引擎.基础测试;

public sealed class 原版战场方向规则测试
{
    [Theory]
    [InlineData(0, 0, -1, -2, 0)]
    [InlineData(0, 0, -2, -1, 3)]
    [InlineData(0, 0, -2, -2, 3)]
    [InlineData(0, 0, 1, -2, 0)]
    [InlineData(0, 0, 2, -1, 1)]
    [InlineData(0, 0, 2, -2, 1)]
    [InlineData(0, 0, -1, 2, 2)]
    [InlineData(0, 0, -2, 1, 3)]
    [InlineData(0, 0, -2, 2, 3)]
    [InlineData(0, 0, 1, 2, 2)]
    [InlineData(0, 0, 2, 1, 1)]
    [InlineData(0, 0, 2, 2, 1)]
    [InlineData(0, 0, 0, 0, 3)]
    public void 四象限和斜线相等边界按原版选择(
        int 起点X,
        int 起点Y,
        int 目标X,
        int 目标Y,
        int 期望)
    {
        Assert.Equal(
            期望,
            原版战场方向规则.计算朝向(
                new 坐标(起点X, 起点Y),
                new 坐标(目标X, 目标Y)));
    }

    [Fact]
    public void 坐标先按有符号WORD截断()
    {
        Assert.Equal(
            1,
            原版战场方向规则.计算朝向(
                new 坐标(65_536, 65_536),
                new 坐标(65_538, 65_537)));
    }
}
