using 引擎.战斗;

namespace 引擎.基础测试;

public sealed class 原版战场能力档规则测试
{
    [Theory]
    [InlineData(100, 0, 70)]
    [InlineData(100, 2, 70)]
    [InlineData(100, 3, 100)]
    [InlineData(100, 4, 120)]
    [InlineData(100, 255, 120)]
    [InlineData(100, 259, 100)]
    [InlineData(9999, 4, 11998)]
    public void 档位按低BYTE换算且上升后不再次封顶(
        int 基础能力,
        int 能力档,
        int 期望) =>
        Assert.Equal(
            期望,
            第一阶段普通物理规则.应用原版战场能力档(基础能力, 能力档));

    [Theory]
    [InlineData(int.MaxValue, 2, 214748364)]
    [InlineData(int.MaxValue, 4, 429496728)]
    public void 乘法先按UINT32回绕再做无符号除法(
        int 基础能力,
        int 能力档,
        int 期望) =>
        Assert.Equal(
            期望,
            第一阶段普通物理规则.应用原版战场能力档(基础能力, 能力档));
}
