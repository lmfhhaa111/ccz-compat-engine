using 引擎.核心.状态;
using 引擎.战斗;

namespace 引擎.基础测试;

public sealed class 原版最近可用格规则测试
{
    [Fact]
    public void 目标被占时按上右下左取第一个合法邻格()
    {
        var 地图 = 建立地图();
        IReadOnlyList<byte> 占用表 = 建立占用表(地图, new 坐标(2, 2));

        Assert.Equal(
            new 坐标(2, 1),
            原版最近可用格规则.查找(地图, 占用表, new 坐标(2, 2), 建立移动消耗()));

        占用表 = 原版战场占用表规则.写入(
            占用表, 地图.宽, 地图.高, new 坐标(2, 1), 8, 2);
        Assert.Equal(
            new 坐标(3, 2),
            原版最近可用格规则.查找(地图, 占用表, new 坐标(2, 2), 建立移动消耗()));
    }

    [Fact]
    public void 邻格基础地形不可达时继续检查下一方向()
    {
        var 地形 = Enumerable.Repeat((byte)0, 25).ToArray();
        地形[1 * 5 + 2] = 1;
        var 地图 = new 第一阶段战场地图(5, 5, 地形);
        var 消耗 = 建立移动消耗();
        消耗[1] = byte.MaxValue;

        Assert.Equal(
            new 坐标(3, 2),
            原版最近可用格规则.查找(
                地图,
                建立占用表(地图, new 坐标(2, 2)),
                new 坐标(2, 2),
                消耗));
    }

    [Fact]
    public void 全图回退保留目标右侧X距离误算为零的原版错误()
    {
        var 地图 = 建立地图();
        IReadOnlyList<byte> 占用表 = Enumerable.Repeat(
            (byte)7, 原版战场占用表规则.容量).ToArray();
        占用表 = 原版战场占用表规则.无条件清除(
            占用表, 地图.宽, 地图.高, new 坐标(0, 4));
        占用表 = 原版战场占用表规则.无条件清除(
            占用表, 地图.宽, 地图.高, new 坐标(4, 4));

        Assert.Equal(
            new 坐标(4, 4),
            原版最近可用格规则.查找(
                地图,
                占用表,
                new 坐标(2, 2),
                建立移动消耗()));
    }

    [Fact]
    public void 没有任何合法格时返回双FF哨兵()
    {
        var 地图 = 建立地图();
        var 占用表 = Enumerable.Repeat(
            (byte)7, 原版战场占用表规则.容量).ToArray();

        Assert.Equal(
            new 坐标(byte.MaxValue, byte.MaxValue),
            原版最近可用格规则.查找(
                地图,
                占用表,
                new 坐标(2, 2),
                建立移动消耗()));
    }

    private static 第一阶段战场地图 建立地图() =>
        new(5, 5, Enumerable.Repeat((byte)0, 25).ToArray());

    private static byte[] 建立移动消耗() =>
        Enumerable.Repeat((byte)1, 30).ToArray();

    private static IReadOnlyList<byte> 建立占用表(第一阶段战场地图 地图, 坐标 坐标) =>
        原版战场占用表规则.写入(
            原版战场占用表规则.建立空表(),
            地图.宽,
            地图.高,
            坐标,
            7,
            2);
}
