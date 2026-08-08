using 引擎.核心.状态;
using 引擎.数据.当前版本;
using 引擎.战斗;

namespace 引擎.基础测试;

public sealed class 原版雷具结算规则测试
{
    [Fact]
    public void 原始记录按字节模式和小端十六位威力读取()
    {
        var 原始记录 = new byte[25];
        原始记录[0x10] = 2;
        原始记录[0x11] = 87;
        原始记录[0x15] = 44;
        原始记录[0x16] = 1;
        原始记录[0x17] = 8;

        var 定义 = 原版雷具结算规则.读取定义(建立物品(128, 原始记录));

        Assert.Equal(128, 定义.物品号);
        Assert.Equal(2, 定义.模式);
        Assert.Equal(300, 定义.威力);
        Assert.Equal(8, 定义.范围类型);
    }

    [Fact]
    public void 非雷具和未知范围不能被猜测执行()
    {
        var 非雷具 = new byte[25];
        var 未知范围 = new byte[25];
        未知范围[0x11] = 87;
        未知范围[0x17] = 7;

        Assert.Throws<InvalidDataException>(() =>
            原版雷具结算规则.读取定义(建立物品(1, 非雷具)));
        Assert.Throws<InvalidDataException>(() =>
            原版雷具结算规则.读取定义(建立物品(2, 未知范围)));
    }

    [Theory]
    [InlineData(0, "3,3:100")]
    [InlineData(1, "3,3:100|3,2:90|4,3:90|3,4:90|2,3:90")]
    [InlineData(2, "3,3:100|3,2:90|4,3:90|3,4:90|2,3:90|4,2:90|4,4:90|2,4:90|2,2:90")]
    [InlineData(3, "3,3:100|3,2:90|4,3:90|3,4:90|2,3:90|4,2:90|4,4:90|2,4:90|2,2:90|5,3:80|1,3:80|3,1:80|3,5:80")]
    [InlineData(8, "3,3:100|3,2:90|4,3:90|3,4:90|2,3:90|4,2:90|4,4:90|2,4:90|2,2:90|2,1:80|2,5:80|3,1:80|3,5:80|4,1:80|4,5:80|1,2:80|5,2:80|1,3:80|5,3:80|1,4:80|5,4:80")]
    public void 五种范围保留原版坐标和权重顺序(byte 范围类型, string 期望)
    {
        var 定义 = new 原版雷具定义(111, 0, 100, 范围类型);
        var 范围 = 原版雷具结算规则.生成范围(定义, new 坐标(3, 3), 7, 7);

        Assert.Equal(期望, string.Join('|', 范围.Select(格 => $"{格.坐标.X},{格.坐标.Y}:{格.权重}")));
    }

    [Fact]
    public void 地图外坐标跳过但不改变剩余顺序()
    {
        var 定义 = new 原版雷具定义(128, 0, 300, 2);
        var 范围 = 原版雷具结算规则.生成范围(定义, new 坐标(0, 0), 3, 3);

        Assert.Equal(
            [new 坐标(0, 0), new 坐标(1, 0), new 坐标(0, 1), new 坐标(1, 1)],
            范围.Select(项 => 项.坐标));
    }

    [Theory]
    [InlineData(300, 80, 999, 240, 240)]
    [InlineData(300, 90, 100, 270, 100)]
    [InlineData(1, 0, 50, 1, 1)]
    [InlineData(0, 90, 50, 0, 0)]
    public void 伤害先向下取整且最小一再按当前HP封顶(
        ushort 威力,
        byte 权重,
        int 当前HP,
        int 计算伤害,
        int 实际伤害)
    {
        var 结果 = 原版雷具结算规则.计算伤害(威力, 权重, 当前HP);

        Assert.Equal(计算伤害, 结果.计算伤害);
        Assert.Equal(实际伤害, 结果.实际伤害);
    }

    [Fact]
    public void 连锁按广度优先顺序入队并在入队时去重()
    {
        var a = new 原版战场格触发状态(1, new 坐标(1, 1), 111, 0);
        var b = new 原版战场格触发状态(2, new 坐标(1, 0), 112, 0);
        var c = new 原版战场格触发状态(3, new 坐标(2, 1), 113, 2);
        var d = new 原版战场格触发状态(4, new 坐标(2, 0), 114, 1);
        var 雷具表 = new Dictionary<坐标, 原版战场格触发状态>
        {
            [a.坐标] = a,
            [b.坐标] = b,
            [c.坐标] = c,
            [d.坐标] = d,
        };
        var 队列 = new 原版雷具FIFO队列();
        Assert.True(队列.尝试入队(a));
        var 顺序 = new List<int>();

        while (队列.尝试出队(out var 当前))
        {
            Assert.NotNull(当前);
            顺序.Add(当前.雷具物品号);
            雷具表.Remove(当前.坐标);
            var 邻格 = 当前 == a
                ? new[] { a.坐标, b.坐标, c.坐标 }
                : 当前 == b || 当前 == c
                    ? new[] { 当前.坐标, d.坐标 }
                    : [d.坐标];
            队列.扫描范围(
                邻格.Select(坐标 => new 原版雷具范围格(坐标, 100)),
                当前.坐标,
                坐标 => 雷具表.GetValueOrDefault(坐标));
        }

        Assert.Equal([111, 112, 113, 114], 顺序);
        Assert.False(队列.尝试入队(d));
    }

    private static DATA基础物品 建立物品(int 物品号, byte[] 原始记录) => new(
        物品号,
        $"物品{物品号}",
        0,
        0,
        0,
        0,
        0,
        0,
        0,
        0,
        原始记录);
}
