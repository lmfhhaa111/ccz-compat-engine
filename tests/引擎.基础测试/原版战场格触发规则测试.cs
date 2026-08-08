using 引擎.核心.状态;
using 引擎.战斗;

namespace 引擎.基础测试;

public sealed class 原版战场格触发规则测试
{
    [Theory]
    [InlineData(0, 0, true)]
    [InlineData(0, 1, false)]
    [InlineData(0, 2, false)]
    [InlineData(1, 0, true)]
    [InlineData(2, 0, false)]
    [InlineData(3, 0, true)]
    public void 规划阻挡只按原版模式和原始阵营分类判定(
        byte 模式,
        byte 阵营分类,
        bool 期望)
    {
        var 格 = new 原版战场格触发状态(0, new 坐标(0, 0), 111, 模式);

        Assert.Equal(期望, 原版战场格触发规则.判断规划阻挡(格, 0, 阵营分类));
        Assert.False(原版战场格触发规则.判断规划阻挡(格, 1, 阵营分类));
    }

    [Theory]
    [InlineData(0, 0, true)]
    [InlineData(0, 1, false)]
    [InlineData(0, 2, true)]
    [InlineData(1, 0, true)]
    [InlineData(1, 1, false)]
    [InlineData(1, 2, false)]
    [InlineData(2, 0, true)]
    [InlineData(2, 1, true)]
    [InlineData(2, 2, false)]
    [InlineData(255, 1, true)]
    public void 逐格触发保留三段阵营判断(byte 模式, byte 阵营分类, bool 期望)
    {
        var 格 = new 原版战场格触发状态(0, new 坐标(0, 0), 111, 模式);

        Assert.Equal(期望, 原版战场格触发规则.判断逐格触发(格, 0, 阵营分类));
        Assert.False(原版战场格触发规则.判断逐格触发(格, 2, 阵营分类));
    }

    [Fact]
    public void EEX特殊障碍按低字节减四十并写两字节触发格()
    {
        var 结果 = 原版战场格触发规则.写入EEX特殊障碍(
            [],
            20,
            42,
            3,
            5,
            1);

        var 格 = Assert.Single(结果);
        Assert.Equal(new 坐标(2, 3), 格.坐标);
        Assert.Equal(2 + 3 * 19, 格.原版线性格索引);
        Assert.Equal(116, 格.雷具物品号);
        Assert.Equal(2, 格.触发阵营模式);
    }

    [Fact]
    public void 普通障碍不能擅自清除已有触发格()
    {
        IReadOnlyList<原版战场格触发状态> 原表 =
        [new(2, new 坐标(2, 0), 111, 0)];

        var 普通 = 原版战场格触发规则.写入EEX特殊障碍(
            原表,
            20,
            2,
            0,
            9,
            0);

        Assert.Same(原表, 普通);
        Assert.Equal(原表, 普通);
    }

    [Fact]
    public void 原版宽减一索引别名必须按同一个格覆盖()
    {
        var 原表 = 原版战场格触发规则.写入(
            [],
            4,
            new 坐标(3, 0),
            111,
            0);
        var 新表 = 原版战场格触发规则.写入(
            原表,
            4,
            new 坐标(0, 1),
            112,
            2);

        var 格 = Assert.Single(新表);
        Assert.Equal(3, 格.原版线性格索引);
        Assert.Equal(new 坐标(0, 1), 格.坐标);
        Assert.Equal(112, 格.雷具物品号);
    }

    [Fact]
    public void 移除也按原版线性索引清除别名格()
    {
        IReadOnlyList<原版战场格触发状态> 原表 =
        [
            new(3, new 坐标(3, 0), 111, 0),
            new(4, new 坐标(1, 1), 112, 0),
        ];

        var 新表 = 原版战场格触发规则.移除(原表, 4, new 坐标(0, 1));

        var 剩余 = Assert.Single(新表);
        Assert.Equal(4, 剩余.原版线性格索引);
    }

    [Fact]
    public void 规划阻挡按地图逐格读取并保留宽减一索引别名()
    {
        IReadOnlyList<原版战场格触发状态> 表 =
        [new(3, new 坐标(3, 0), 111, 0)];

        var 阻挡 = 原版战场格触发规则.建立规划阻挡格(
            表,
            4,
            2,
            0,
            _ => 0);

        Assert.Contains(new 坐标(3, 0), 阻挡);
        Assert.Contains(new 坐标(0, 1), 阻挡);
    }

    [Fact]
    public void 逐格触发不检查起点并把路径截在首个命中格()
    {
        var 路径 = new[]
        {
            new 坐标(0, 0),
            new 坐标(1, 0),
            new 坐标(2, 0),
            new 坐标(3, 0),
        };
        IReadOnlyList<原版战场格触发状态> 表 =
        [
            new(0, new 坐标(0, 0), 111, 2),
            new(2, new 坐标(2, 0), 112, 2),
            new(3, new 坐标(3, 0), 113, 2),
        ];

        var 结果 = 原版战场格触发规则.截断到首个逐格触发(
            路径,
            表,
            5,
            0,
            _ => 0);

        Assert.Equal(new 坐标(2, 0), 结果.雷具命中格);
        Assert.Equal(路径[..3], 结果.实际路径);
    }
}
