using 引擎.战斗;

namespace 引擎.基础测试;

public sealed class 职业系40边界规则测试
{
    [Theory]
    [InlineData(0, 40, 100)]
    [InlineData(1, 40, 100)]
    [InlineData(38, 40, 100)]
    [InlineData(39, 40, 2)]
    [InlineData(40, 0, 2)]
    [InlineData(40, 17, 0)]
    [InlineData(40, 28, 3)]
    [InlineData(40, 39, 2)]
    [InlineData(40, 40, 1)]
    public void 普通物理矩阵按原版线性地址跨入相邻表(
        int 攻击系,
        int 防守系,
        int 期望)
    {
        var 原版当前矩阵 = Enumerable.Repeat((byte)100, 40 * 40).ToArray();

        Assert.Equal(
            期望,
            当前版本职业系40边界规则.读取普通物理相克倍率(
                原版当前矩阵,
                攻击系,
                防守系));
    }

    [Fact]
    public void 哨兵职业系的各静态消费者不再误当合法四十项表索引()
    {
        Assert.Equal(byte.MaxValue, 当前版本职业系40边界规则.读取哨兵移动消耗());
        Assert.Equal(0, 当前版本职业系40边界规则.读取哨兵地形发挥());
        Assert.Equal(
            Enumerable.Repeat(byte.MaxValue, 30),
            当前版本职业系40边界规则.建立哨兵地形移动消耗());
        Assert.Equal(0x55, 当前版本职业系40边界规则.读取哨兵职业绝技原始号());
        Assert.Equal(0x55, 当前版本职业系40边界规则.读取哨兵AI模式2分组());
        Assert.Equal(40, 当前版本职业系40边界规则.读取哨兵AI攻击类型());
        Assert.Equal(0, 当前版本职业系40边界规则.读取哨兵AI远程标志());
        Assert.False(当前版本职业系40边界规则.哨兵AI移动显示速度为零());
    }

    [Fact]
    public void 招式承伤对正常系查表而对哨兵系保留原值()
    {
        var 倍率 = Enumerable.Repeat((byte)130, 40).ToArray();

        Assert.Equal(130, 当前版本职业系40边界规则.应用招式兵种承伤倍率(100, 倍率, 0));
        Assert.Equal(100, 当前版本职业系40边界规则.应用招式兵种承伤倍率(100, 倍率, 40));
    }

    [Fact]
    public void 敌方排序第六轮只读取移动显示速度表()
    {
        var 全部非零 = Enumerable.Repeat((byte)1, 40).ToArray();
        var 首项为零 = 全部非零.ToArray();
        首项为零[0] = 0;

        Assert.False(第一阶段战斗控制器.符合敌方排序第六轮(
            40,
            首项为零));
        Assert.False(第一阶段战斗控制器.符合敌方排序第六轮(
            0,
            全部非零));
        Assert.True(第一阶段战斗控制器.符合敌方排序第六轮(
            0,
            首项为零));
    }

    [Fact]
    public void 哨兵职业系在敌方评分中保留原函数返回值四十()
    {
        Assert.Equal(2, 第一阶段敌方行动选择.取得职业攻击类型(0));
        Assert.Equal(1, 第一阶段敌方行动选择.取得职业攻击类型(30));
        Assert.Equal(0, 第一阶段敌方行动选择.取得职业攻击类型(6));
        Assert.Equal(40, 第一阶段敌方行动选择.取得职业攻击类型(80));
    }

    [Fact]
    public void 哨兵职业系读取绝技越界字节并进入原版非法号随机回退()
    {
        var 原始号 = 当前版本绝技基础规则.取得职业绝技原始号(
            40,
            new byte[40]);
        var 随机 = new 兼容随机数(new(
            0x12345678,
            new int[200],
            0,
            0,
            引擎.核心.状态.战场阵营.我军,
            0,
            null,
            0,
            null));

        var 执行号 = 当前版本绝技基础规则.解析职业绝技执行号(
            原始号 ?? throw new InvalidOperationException("哨兵职业系必须读到非零越界字节。"),
            随机);

        Assert.Equal(0x55, 原始号);
        Assert.InRange(执行号 ?? 0, 1, 8);
        Assert.Equal(1, 随机.导出().随机消耗序号);
    }
}
