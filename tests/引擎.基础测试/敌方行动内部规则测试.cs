using 引擎.核心.状态;
using 引擎.战斗;

namespace 引擎.基础测试;

public sealed class 敌方行动内部规则测试
{
    [Theory]
    [InlineData(10, 5, 5, 10)]
    [InlineData(10, 5, 6, 9)]
    [InlineData(10, 5, 7, 0)]
    [InlineData(20, 5, 5, 20)]
    [InlineData(20, 5, 6, 10)]
    [InlineData(20, 5, 7, 9)]
    [InlineData(20, 5, 8, 0)]
    public void 指定目标距离核严格使用原版十点与二十点分布(
        int 中心分,
        int 目标X,
        int 落点X,
        int 期望)
    {
        Assert.Equal(
            期望,
            第一阶段敌方行动选择.计算导航偏好(
                new 坐标(落点X, 5),
                new 坐标(目标X, 5),
                中心分));
    }

    [Fact]
    public void 原生移动图同时保留落点顺序和被占格发现顺序()
    {
        var 地图 = new 第一阶段战场地图(3, 1, [0, 0, 0]);
        var 被占格 = new HashSet<坐标> { new(2, 0) };

        var 移动图 = 第一阶段原生移动图.建立(
            地图,
            new 坐标(0, 0),
            2,
            Enumerable.Repeat((byte)1, 30).ToArray(),
            被占格,
            被占格);

        Assert.Equal([new 坐标(0, 0), new 坐标(1, 0)], 移动图.发现顺序);
        Assert.Equal(
            [new 坐标(0, 0), new 坐标(1, 0), new 坐标(2, 0)],
            移动图.全部发现顺序);
        Assert.Contains(new 坐标(2, 0), 移动图.到达代价.Keys);
        Assert.DoesNotContain(new 坐标(2, 0), 移动图.可停留坐标);
    }
}
