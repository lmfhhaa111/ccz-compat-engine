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
}
