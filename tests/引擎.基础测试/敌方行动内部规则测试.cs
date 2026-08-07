using 引擎.核心.模组;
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

    [Theory]
    [InlineData(255, 0, 128)]
    [InlineData(256, 1, -1)]
    [Trait("类别", "真实模组")]
    public void 远距离导航的字面二五五预算决定方针是否回退(
        int 累计代价,
        int 期望运行方针,
        int 期望导航目标X)
    {
        var 模组 = 打开真实模组包();
        var 行动者 = 建立单位(
            35,
            3,
            战场阵营.敌军,
            new 坐标(0, 0),
            "原脚本方针3",
            原版阵营分类: 2);
        var 地图 = 建立预算边界地图(模组, 行动者, 累计代价, 2);
        var 目标 = 建立单位(
            0,
            0,
            战场阵营.我军,
            new 坐标(0, 1),
            "原脚本方针1",
            原版阵营分类: 0);
        行动者 = 行动者 with
        {
            AI目标记录号 = null,
            AI目标坐标 = new 坐标(128, 0),
        };
        var 占用表 = 原版战场占用表规则.建立空表();
        foreach (var 单位 in new[] { 目标, 行动者 })
        {
            占用表 = 原版战场占用表规则.写入(
                占用表,
                地图.宽,
                地图.高,
                单位.坐标,
                单位.记录号,
                单位.原版活动类型);
        }
        var 状态 = 新游戏状态工厂.建立(
            模组,
            Guid.Parse("85555555-5555-5555-5555-555555555555"),
            new DateTimeOffset(2026, 8, 8, 16, 0, 0, TimeSpan.Zero));
        状态 = 状态 with
        {
            战场 = 状态.战场 with
            {
                进行中 = true,
                单位 = [目标, 行动者],
                原版地图占用表 = 占用表,
            },
        };

        var 选择 = new 第一阶段敌方行动选择(模组, 地图).选择(状态, 行动者);

        var 诊断 = Assert.IsType<敌方行动诊断>(选择.诊断);
        Assert.Equal(期望运行方针, 诊断.运行方针);
        Assert.Equal(期望导航目标X, 诊断.导航目标?.X ?? -1);
    }

    [Theory]
    [InlineData(255, 128)]
    [InlineData(256, -1)]
    [Trait("类别", "真实模组")]
    public void 主动寻敌的远处首先发现也只扫描二五五代价(
        int 累计代价,
        int 期望导航目标X)
    {
        var 模组 = 打开真实模组包();
        var 行动者 = 建立单位(
            35,
            3,
            战场阵营.敌军,
            new 坐标(0, 0),
            "原脚本方针1",
            原版阵营分类: 2) with
        {
            // 汗血宝马使本用例不受敌方邻格阻断，只检查
            // 0x0043A7C9传给0x00438484的移动预算边界。
            辅助号 = 153,
        };
        var 地图 = 建立预算边界地图(模组, 行动者, 累计代价, 1);
        var 目标 = 建立单位(
            0,
            0,
            战场阵营.我军,
            new 坐标(128, 0),
            "原脚本方针1",
            原版阵营分类: 0);
        var 占用表 = 原版战场占用表规则.建立空表();
        foreach (var 单位 in new[] { 目标, 行动者 })
        {
            占用表 = 原版战场占用表规则.写入(
                占用表,
                地图.宽,
                地图.高,
                单位.坐标,
                单位.记录号,
                单位.原版活动类型);
        }
        var 状态 = 新游戏状态工厂.建立(
            模组,
            Guid.Parse("86666666-6666-6666-6666-666666666666"),
            new DateTimeOffset(2026, 8, 8, 16, 30, 0, TimeSpan.Zero));
        状态 = 状态 with
        {
            战场 = 状态.战场 with
            {
                进行中 = true,
                单位 = [目标, 行动者],
                原版地图占用表 = 占用表,
            },
        };

        var 选择 = new 第一阶段敌方行动选择(模组, 地图).选择(状态, 行动者);

        var 诊断 = Assert.IsType<敌方行动诊断>(选择.诊断);
        Assert.Equal(1, 诊断.运行方针);
        Assert.Equal(期望导航目标X, 诊断.导航目标?.X ?? -1);
    }

    private static 战场单位状态 建立单位(
        int 记录号,
        int 静态人物号,
        战场阵营 阵营,
        坐标 坐标,
        string AI方针,
        byte 原版阵营分类) =>
        new(
            记录号,
            静态人物号,
            阵营,
            坐标,
            0,
            true,
            999,
            0,
            true,
            0,
            1,
            -1,
            -1,
            -1,
            AI方针,
            null,
            null,
            0,
            0,
            0,
            [],
            原版活动类型: 2,
            原版阵营分类: 原版阵营分类);

    private static 第一阶段战场地图 建立预算边界地图(
        只读模组包 模组,
        战场单位状态 行动者,
        int 累计代价,
        int 高)
    {
        const int 宽 = 129;
        var 移动消耗 = new 第一阶段移动规则(模组).取得地形移动消耗(行动者);
        var 一点地形 = Enumerable.Range(0, 移动消耗.Count)
            .First(编号 => 移动消耗[编号] == 1);
        var 两点地形 = Enumerable.Range(0, 移动消耗.Count)
            .First(编号 => 移动消耗[编号] == 2);
        var 地形 = Enumerable.Repeat((byte)两点地形, 宽 * 高).ToArray();
        if (累计代价 == 255)
        {
            for (var y = 0; y < 高; y += 1)
            {
                地形[y * 宽 + 128] = checked((byte)一点地形);
            }
        }
        else
        {
            ArgumentOutOfRangeException.ThrowIfNotEqual(累计代价, 256);
        }

        return new 第一阶段战场地图(宽, 高, 地形);
    }

    private static 只读模组包 打开真实模组包()
    {
        var 路径 = Environment.GetEnvironmentVariable("E5_TEST_PACKAGE_DIR");
        if (string.IsNullOrWhiteSpace(路径))
        {
            throw new InvalidOperationException(
                "未设置E5_TEST_PACKAGE_DIR，真实模组测试没有执行。");
        }

        return 只读模组包.打开(路径);
    }
}
