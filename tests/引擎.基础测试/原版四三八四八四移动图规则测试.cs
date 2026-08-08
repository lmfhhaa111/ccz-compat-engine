using 引擎.核心.状态;
using 引擎.战斗;

namespace 引擎.基础测试;

public sealed class 原版四三八四八四移动图规则测试
{
    [Fact]
    public void 按上右下左和行优先代价桶保留全部首次写入顺序()
    {
        var 地形 = Enumerable.Repeat((byte)0, 9).ToArray();
        地形[1] = 1;
        var 消耗 = 建立移动消耗();
        消耗[1] = 2;

        var 结果 = 建立(
            new 第一阶段战场地图(3, 3, 地形),
            new 坐标(1, 1),
            3,
            消耗);

        Assert.Equal(
            [
                new 坐标(1, 1),
                new 坐标(1, 0),
                new 坐标(2, 1),
                new 坐标(1, 2),
                new 坐标(0, 1),
                new 坐标(0, 0),
                new 坐标(0, 2),
                new 坐标(2, 0),
                new 坐标(2, 2),
            ],
            结果.全部首次写入顺序);
        Assert.Equal(
            new byte[]
            {
                2, 2, 2,
                1, 0, 1,
                2, 1, 2,
            },
            结果.距离图);
        Assert.Equal(byte.MaxValue, 结果.返回值);
        Assert.True(结果.原版距离图已初始化);
    }

    [Fact]
    public void 起点等于目标时返回FF并明确没有初始化原版距离图()
    {
        var 起点 = new 坐标(1, 0);
        var 结果 = 建立(建立地图(3, 1), 起点, 2, 目标: 起点);

        Assert.Equal(byte.MaxValue, 结果.返回值);
        Assert.False(结果.原版距离图已初始化);
        Assert.Empty(结果.全部首次写入顺序);
        Assert.All(结果.距离图, 值 => Assert.Equal(byte.MaxValue, 值));
    }

    [Fact]
    public void 起点地形不可达时只写起点并返回FF()
    {
        var 消耗 = 建立移动消耗();
        消耗[0] = byte.MaxValue;

        var 结果 = 建立(建立地图(3, 1), new 坐标(1, 0), 2, 消耗);

        Assert.Equal([new 坐标(1, 0)], 结果.全部首次写入顺序);
        Assert.Equal(0, 结果.读取距离(new 坐标(1, 0)));
        Assert.Equal(byte.MaxValue, 结果.读取距离(new 坐标(0, 0)));
        Assert.Equal(byte.MaxValue, 结果.返回值);
        Assert.True(结果.原版距离图已初始化);
    }

    [Theory]
    [InlineData(原版四三八四八四移动模式.模式0, false, false)]
    [InlineData(原版四三八四八四移动模式.模式0, true, true)]
    [InlineData(原版四三八四八四移动模式.模式1, false, false)]
    [InlineData(原版四三八四八四移动模式.模式1, true, false)]
    [InlineData(原版四三八四八四移动模式.模式2, false, true)]
    [InlineData(原版四三八四八四移动模式.模式2, true, true)]
    public void 敌方占用格按模式和行动位80决定是否写入(
        原版四三八四八四移动模式 模式,
        bool 行动位80,
        bool 预期写入)
    {
        var 敌方坐标 = new 坐标(2, 0);
        var 结果 = 建立(
            建立地图(3, 1),
            new 坐标(1, 0),
            1,
            模式: 模式,
            行动位80: 行动位80,
            读取物理占用者: 坐标 => 坐标 == 敌方坐标
                ? new 原版四三八四八四占用者(9, 2, 0)
                : null);

        Assert.Equal(
            预期写入 ? (byte)1 : byte.MaxValue,
            结果.读取距离(敌方坐标));
    }

    [Fact]
    public void 同归一化阵营组和汗血宝马都能放行占用格()
    {
        var 占用坐标 = new 坐标(2, 0);
        Func<坐标, 原版四三八四八四占用者?> 读取占用 = 坐标 =>
            坐标 == 占用坐标 ? new(9, 1, 0) : null;

        var 同组 = 建立(
            建立地图(3, 1),
            new 坐标(1, 0),
            1,
            模式: 原版四三八四八四移动模式.模式1,
            移动者归一化阵营组: 1,
            读取物理占用者: 读取占用);
        var 骑马 = 建立(
            建立地图(3, 1),
            new 坐标(1, 0),
            1,
            模式: 原版四三八四八四移动模式.模式1,
            汗血宝马: true,
            移动者归一化阵营组: 0,
            读取物理占用者: 读取占用);

        Assert.Equal(1, 同组.读取距离(占用坐标));
        Assert.Equal(1, 骑马.读取距离(占用坐标));
    }

    [Fact]
    public void 模式1会写入B格但不会从B格继续扩展()
    {
        var B格 = new 坐标(1, 0);
        Func<坐标, bool> 判断B = 坐标 => 坐标 == B格;

        var 模式0 = 建立(
            建立地图(3, 1),
            new 坐标(0, 0),
            2,
            模式: 原版四三八四八四移动模式.模式0,
            判断B阻挡: 判断B);
        var 模式1 = 建立(
            建立地图(3, 1),
            new 坐标(0, 0),
            2,
            模式: 原版四三八四八四移动模式.模式1,
            判断B阻挡: 判断B);

        Assert.Equal(2, 模式0.读取距离(new 坐标(2, 0)));
        Assert.Equal(1, 模式1.读取距离(B格));
        Assert.Equal(byte.MaxValue, 模式1.读取距离(new 坐标(2, 0)));
    }

    [Theory]
    [InlineData(false, false, false)]
    [InlineData(true, false, true)]
    [InlineData(false, true, true)]
    public void 模式2的B格是否继续扩展依赖同代价桶生产者(
        bool 有同代价非B格,
        bool 行动位80,
        bool 预期扩展)
    {
        var 地形 = Enumerable.Repeat((byte)0, 6).ToArray();
        地形[4] = 1;
        地形[5] = 1;
        if (!有同代价非B格)
        {
            地形[2] = 1;
        }

        var 消耗 = 建立移动消耗();
        消耗[1] = byte.MaxValue;
        var B格 = new 坐标(0, 0);
        var 结果 = 建立(
            new 第一阶段战场地图(3, 2, 地形),
            new 坐标(1, 0),
            2,
            消耗,
            原版四三八四八四移动模式.模式2,
            行动位80,
            判断B阻挡: 坐标 => 坐标 == B格);

        Assert.Equal(1, 结果.读取距离(B格));
        Assert.Equal(
            预期扩展 ? (byte)2 : byte.MaxValue,
            结果.读取距离(new 坐标(0, 1)));
    }

    [Fact]
    public void flag8先于flag2返回普通攻击目标平面的活动记录号()
    {
        var 目标 = new 坐标(1, 0);
        var 结果 = 建立(
            建立地图(2, 1),
            new 坐标(0, 0),
            1,
            标志: 8 | 2,
            目标: 目标,
            读取普通攻击目标: 坐标 => 坐标 == 目标
                ? new 原版四三八四八四攻击门目标(42, 2)
                : null);

        Assert.Equal(42, 结果.返回值);
        Assert.Equal([new 坐标(0, 0), 目标], 结果.全部首次写入顺序);
    }

    [Fact]
    public void flag8不会把物理占用者误当成普通攻击目标()
    {
        var 占用格 = new 坐标(1, 0);
        var 结果 = 建立(
            建立地图(2, 1),
            new 坐标(0, 0),
            1,
            模式: 原版四三八四八四移动模式.模式2,
            标志: 8,
            读取物理占用者: 坐标 => 坐标 == 占用格
                ? new 原版四三八四八四占用者(42, 1, 2)
                : null);

        Assert.Equal(byte.MaxValue, 结果.返回值);
        Assert.Equal(1, 结果.读取距离(占用格));
    }

    [Fact]
    public void flag8跳过非活动目标后继续执行flag2()
    {
        var 目标 = new 坐标(1, 0);
        var 结果 = 建立(
            建立地图(2, 1),
            new 坐标(0, 0),
            1,
            标志: 8 | 2,
            目标: 目标,
            读取普通攻击目标: 坐标 => 坐标 == 目标
                ? new 原版四三八四八四攻击门目标(42, 1)
                : null);

        Assert.Equal(1, 结果.返回值);
    }

    [Fact]
    public void flag8命中时不会让同格进入flag4评分()
    {
        var 目标 = new 坐标(1, 0);
        var 结果 = 建立(
            建立地图(2, 1),
            new 坐标(0, 0),
            1,
            标志: 8 | 4,
            读取普通攻击目标: 坐标 => 坐标 == 目标
                ? new 原版四三八四八四攻击门目标(42, 2)
                : null);

        Assert.Equal(42, 结果.返回值);
        Assert.Equal([new 坐标(0, 0)], 结果.标志4评分顺序);
    }

    [Fact]
    public void flag2在首次写入目标格时返回1()
    {
        var 目标 = new 坐标(1, 0);
        var 结果 = 建立(
            建立地图(2, 1),
            new 坐标(0, 0),
            1,
            标志: 2,
            目标: 目标);

        Assert.Equal(1, 结果.返回值);
        Assert.Equal(1, 结果.读取距离(目标));
    }

    [Fact]
    public void flag4评分顺序跳过提前返回格并按状态位决定是否包含起点()
    {
        var 目标 = new 坐标(1, 0);
        var 普通 = 建立(
            建立地图(3, 1),
            new 坐标(0, 0),
            2,
            标志: 4 | 2,
            目标: 目标);
        var 强制移动 = 建立(
            建立地图(3, 1),
            new 坐标(0, 0),
            2,
            行动位80: true,
            标志: 4);

        Assert.Equal([new 坐标(0, 0)], 普通.标志4评分顺序);
        Assert.DoesNotContain(目标, 普通.标志4评分顺序);
        Assert.Equal([new 坐标(1, 0), new 坐标(2, 0)], 强制移动.标志4评分顺序);
    }

    private static 原版四三八四八四移动图结果 建立(
        第一阶段战场地图 地图,
        坐标 起点,
        byte 移动预算,
        IReadOnlyList<byte>? 地形移动消耗 = null,
        原版四三八四八四移动模式 模式 = 原版四三八四八四移动模式.模式0,
        bool 行动位80 = false,
        bool 汗血宝马 = false,
        byte 移动者归一化阵营组 = 0,
        Func<坐标, 原版四三八四八四占用者?>? 读取物理占用者 = null,
        Func<坐标, 原版四三八四八四攻击门目标?>? 读取普通攻击目标 = null,
        Func<坐标, bool>? 判断B阻挡 = null,
        byte 标志 = 0,
        坐标? 目标 = null) =>
        原版四三八四八四移动图规则.建立(
            地图,
            起点,
            移动预算,
            地形移动消耗 ?? 建立移动消耗(),
            模式,
            行动位80,
            汗血宝马,
            移动者归一化阵营组,
            读取物理占用者 ?? (_ => null),
            读取普通攻击目标 ?? (_ => null),
            判断B阻挡 ?? (_ => false),
            标志,
            目标 ?? new 坐标(byte.MaxValue, byte.MaxValue));

    private static 第一阶段战场地图 建立地图(int 宽, int 高) =>
        new(宽, 高, Enumerable.Repeat((byte)0, 宽 * 高).ToArray());

    private static byte[] 建立移动消耗() =>
        Enumerable.Repeat((byte)1, 30).ToArray();
}
