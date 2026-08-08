using 引擎.核心.状态;
using 引擎.战斗;

namespace 引擎.基础测试;

public sealed class 原版四三七E二三路径恢复规则测试
{
    [Fact]
    public void 对称下降平局保留上右下左中的上方路线()
    {
        var 移动图 = 建立移动图(
            3,
            3,
            [
                0, 1, byte.MaxValue,
                1, 2, byte.MaxValue,
                byte.MaxValue, byte.MaxValue, byte.MaxValue,
            ]);

        var 结果 = 恢复(移动图, new 坐标(0, 0), new 坐标(1, 1), 2);

        Assert.True(结果.成功);
        Assert.Equal([new 坐标(0, 0), new 坐标(1, 0), new 坐标(1, 1)], 结果.正向坐标路径);
        Assert.Equal(new byte[] { 1, 2 }, 结果.正向方向);
        Assert.Equal(new byte?[] { 1, 2 }, 结果.原始方向缓冲);
        Assert.Equal(2, 结果.实际步数);
        Assert.Equal(2, 结果.原版报告步数字节);
    }

    [Fact]
    public void 行动位80只绕过四三七D五九阻挡()
    {
        var 移动图 = 建立移动图(3, 1, [0, 1, 2]);
        var 中间格 = new 坐标(1, 0);

        var 普通 = 恢复(
            移动图,
            new 坐标(0, 0),
            new 坐标(2, 0),
            2,
            判断四三七D五九阻挡: 坐标 => 坐标 == 中间格);
        var 位八十 = 恢复(
            移动图,
            new 坐标(0, 0),
            new 坐标(2, 0),
            2,
            行动位80: true,
            判断四三七D五九阻挡: 坐标 => 坐标 == 中间格);

        Assert.False(普通.成功);
        Assert.Empty(普通.正向坐标路径);
        Assert.Empty(普通.正向方向);
        Assert.Equal(new byte?[] { null }, 普通.原始方向缓冲);
        Assert.Equal(0, 普通.实际步数);
        Assert.Equal(1, 普通.原版报告步数字节);
        Assert.True(位八十.成功);
        Assert.Equal(new byte[] { 1, 1 }, 位八十.正向方向);
    }

    [Fact]
    public void 每步按BYTE预算扣费且不足时明确失败()
    {
        var 移动图 = 建立移动图(3, 1, [0, 1, 2]);
        var 不足 = 恢复(
            移动图,
            new 坐标(0, 0),
            new 坐标(2, 0),
            3,
            读取地形费: _ => 2);
        var 足够 = 恢复(
            移动图,
            new 坐标(0, 0),
            new 坐标(2, 0),
            4,
            读取地形费: _ => 2);

        Assert.False(不足.成功);
        Assert.Equal(1, 不足.实际步数);
        Assert.Equal(new 坐标(1, 0), 不足.卡点);
        Assert.Equal(new byte?[] { null, 1 }, 不足.原始方向缓冲);
        Assert.Empty(不足.正向方向);
        Assert.True(足够.成功);
        Assert.Equal(new byte[] { 1, 1 }, 足够.正向方向);
    }

    [Fact]
    public void retry删除死路距离格后可以从左侧路线成功()
    {
        var 移动图 = 建立移动图(
            3,
            2,
            [
                byte.MaxValue, byte.MaxValue, 1,
                0, 2, 3,
            ]);
        var 死路 = new 坐标(2, 0);

        var 结果 = 恢复(
            移动图,
            new 坐标(0, 1),
            new 坐标(2, 1),
            3,
            读取占用记录号: 坐标 => 坐标 == 死路 ? (byte)7 : byte.MaxValue,
            允许重试: true);

        Assert.True(结果.成功);
        Assert.Equal(2, 结果.尝试次数);
        Assert.Equal([死路], 结果.删除过的距离格);
        Assert.Equal(byte.MaxValue, 结果.重试后距离图[2]);
        Assert.Equal([new 坐标(0, 1), new 坐标(1, 1), new 坐标(2, 1)], 结果.正向坐标路径);
        Assert.Equal(new byte[] { 1, 1 }, 结果.正向方向);
        Assert.Null(结果.卡点);
    }

    [Fact]
    public void retry最多尝试五次并且只删除四个卡点()
    {
        var 距离 = Enumerable.Repeat(byte.MaxValue, 25).ToArray();
        距离[0] = 0;
        距离[1 * 5 + 2] = 1;
        距离[2 * 5 + 1] = 1;
        距离[2 * 5 + 2] = 2;
        距离[2 * 5 + 3] = 1;
        距离[3 * 5 + 2] = 1;
        var 终点 = new 坐标(2, 2);
        var 上 = new 坐标(2, 1);
        var 左 = new 坐标(1, 2);
        var 下 = new 坐标(2, 3);
        var 右 = new 坐标(3, 2);

        var 结果 = 恢复(
            建立移动图(5, 5, 距离),
            new 坐标(0, 0),
            终点,
            5,
            读取占用记录号: _ => 7,
            AI方针: 0,
            允许重试: true);

        Assert.False(结果.成功);
        Assert.Equal(5, 结果.尝试次数);
        Assert.Equal([上, 左, 下, 右], 结果.删除过的距离格);
        Assert.Equal(终点, 结果.卡点);
        Assert.Equal(原版四三七E二三导航核.二十, 结果.应写导航核);
        Assert.Equal(终点, 结果.导航核中心);
        Assert.Equal(new byte?[] { 3 }, 结果.原始方向缓冲);
        Assert.Empty(结果.正向方向);
    }

    [Fact]
    public void 空卡点没有可负担下降格时应写十导航核()
    {
        var 终点 = new 坐标(1, 0);
        var 结果 = 恢复(
            建立移动图(2, 1, [0, 0]),
            new 坐标(0, 0),
            终点,
            1,
            读取占用记录号: _ => byte.MaxValue,
            AI方针: 1,
            允许重试: true);

        Assert.False(结果.成功);
        Assert.Equal(原版四三七E二三导航核.十, 结果.应写导航核);
        Assert.Equal(终点, 结果.导航核中心);
        Assert.Empty(结果.删除过的距离格);
    }

    [Fact]
    public void 非零非四方针在有占用卡点写二十导航核()
    {
        var 终点 = new 坐标(1, 0);
        var 结果 = 恢复(
            建立移动图(2, 1, [0, 0]),
            new 坐标(0, 0),
            终点,
            1,
            读取占用记录号: _ => 9,
            AI方针: 2,
            允许重试: true);

        Assert.False(结果.成功);
        Assert.Equal(原版四三七E二三导航核.二十, 结果.应写导航核);
        Assert.Equal(终点, 结果.导航核中心);
        Assert.Empty(结果.删除过的距离格);
    }

    [Fact]
    public void 起点等于终点是零步成功并把原始缓冲首字节写FF()
    {
        var 原点 = new 坐标(0, 0);
        var 结果 = 恢复(建立移动图(1, 1, [0]), 原点, 原点, 0);

        Assert.True(结果.成功);
        Assert.Equal([原点], 结果.正向坐标路径);
        Assert.Empty(结果.正向方向);
        Assert.Equal(new byte?[] { byte.MaxValue }, 结果.原始方向缓冲);
        Assert.Equal(0, 结果.实际步数);
        Assert.Equal(0, 结果.原版报告步数字节);
        Assert.Null(结果.卡点);
        Assert.Null(结果.应写导航核);
    }

    private static 原版四三七E二三路径结果 恢复(
        原版四三八四八四移动图结果 移动图,
        坐标 起点,
        坐标 终点,
        byte 移动预算,
        bool 行动位80 = false,
        Func<坐标, bool>? 判断四三七D五九阻挡 = null,
        Func<坐标, byte>? 读取地形费 = null,
        Func<坐标, byte>? 读取占用记录号 = null,
        byte AI方针 = 0,
        bool 允许重试 = false) =>
        原版四三七E二三路径恢复规则.恢复(
            移动图,
            起点,
            终点,
            移动预算,
            行动位80,
            判断四三七D五九阻挡 ?? (_ => false),
            读取地形费 ?? (_ => 1),
            读取占用记录号 ?? (_ => byte.MaxValue),
            AI方针,
            允许重试);

    private static 原版四三八四八四移动图结果 建立移动图(
        int 宽,
        int 高,
        IReadOnlyList<byte> 距离) =>
        new(
            宽,
            高,
            距离.ToArray(),
            [],
            [],
            byte.MaxValue,
            true);
}
