using 引擎.核心.模组;
using 引擎.核心.状态;
using 引擎.数据.模组包;
using 引擎.战斗;

namespace 引擎.基础测试;

public sealed class 原版雷具连锁结算器测试
{
    [Fact]
    [Trait("类别", "真实模组")]
    public void 单雷按固定伤害增加共享SP且不消费随机数()
    {
        var 模组 = 打开真实模组包();
        var 坐标 = new 坐标(2, 2);
        var 单位 = 建立单位(模组, 0, 0, 坐标, 100, 0) with
        {
            原版行动状态位 = 0x20,
        };
        var 状态 = 建立状态(模组, [单位], [(坐标, 111)]);
        var 原随机 = 状态.随机数;

        var 结果 = new 原版雷具连锁结算器(模组).结算(状态, 坐标);
        var 结算后 = Assert.Single(结果.状态.战场.单位);

        Assert.Equal(40, 结算后.HP);
        Assert.Equal(15, 结算后.SP);
        Assert.Equal(15, 人物共享SP规则.读取(结果.状态, 结算后));
        Assert.Equal(0, 结算后.原版行动状态位 & 0x20);
        Assert.Equal(原随机, 结果.状态.随机数);
        Assert.Empty(结果.状态.战场.原版战场格触发);
        Assert.Empty(结果.状态.战场.动态地图覆盖);
        var 表现 = Assert.Single(结果.状态.战场.雷具表现事件);
        Assert.Equal(111, 表现.物品号);
        Assert.Equal(坐标, 表现.中心);
        Assert.Single(表现.目标);
        Assert.NotNull(表现.爆炸前地图覆盖);
        var 存档文本 = 模组包Json.序列化(结果.状态);
        var 回读 = 模组包Json.反序列化<游戏状态>(存档文本);
        var 回读表现 = Assert.Single(回读.战场.雷具表现事件);
        Assert.Equal(表现.序号, 回读表现.序号);
        Assert.Equal(表现.物品号, 回读表现.物品号);
        Assert.Equal(表现.中心, 回读表现.中心);
        Assert.Equal(表现.有序爆炸格, 回读表现.有序爆炸格);
        var 回读目标 = Assert.Single(回读表现.目标);
        Assert.Equal(表现.目标[0].坐标, 回读目标.坐标);
        Assert.Equal(表现.目标[0].计算伤害, 回读目标.计算伤害);
        Assert.Equal(表现.目标[0].实际伤害, 回读目标.实际伤害);
        Assert.Equal(表现.目标[0].结算前.HP, 回读目标.结算前.HP);
        Assert.Equal(表现.目标[0].结算后.HP, 回读目标.结算后.HP);
        Assert.Equal(表现.目标[0].结算后.SP, 回读目标.结算后.SP);
        Assert.Equal(表现.原版效果等待格数, 回读表现.原版效果等待格数);
        Assert.Equal(表现.爆炸前地图覆盖, 回读表现.爆炸前地图覆盖);
        Assert.Equal(存档文本, 模组包Json.序列化(回读));
    }

    [Fact]
    [Trait("类别", "真实模组")]
    public void 空格雷具仍按FIFO连锁并各自先删除()
    {
        var 模组 = 打开真实模组包();
        var a = new 坐标(3, 3);
        var b = new 坐标(3, 2);
        var c = new 坐标(4, 3);
        // 石雷范围1按上、右、下、左扫描，因此B必须先于C入队。
        var 状态 = 建立状态(模组, [], [(a, 112), (b, 111), (c, 111)]);

        var 结果 = new 原版雷具连锁结算器(模组).结算(状态, a);

        Assert.Equal([112, 111, 111], 结果.雷具.Select(项 => 项.物品号));
        Assert.Equal([a, b, c], 结果.雷具.Select(项 => 项.中心));
        Assert.All(结果.雷具, 项 => Assert.Empty(项.目标));
        Assert.Empty(结果.状态.战场.原版战场格触发);
        Assert.Empty(结果.状态.战场.动态地图覆盖);
        Assert.Equal([112, 111, 111], 结果.状态.战场.雷具表现事件.Select(项 => 项.物品号));
        Assert.All(结果.状态.战场.雷具表现事件, 项 => Assert.NotNull(项.爆炸前地图覆盖));
    }

    [Theory]
    [InlineData(59, 24)]
    [InlineData(60, 0)]
    [Trait("类别", "真实模组")]
    public void 只有计算伤害严格大于HP才给记录零至十五的我军经验(
        int 敌军HP,
        int 期望经验增量)
    {
        var 模组 = 打开真实模组包();
        var 雷坐标 = new 坐标(2, 2);
        var 我军 = 建立单位(模组, 0, 0, new 坐标(0, 0), 100, 0);
        var 敌军 = 建立单位(模组, 20, 1, 雷坐标, 敌军HP, 2) with
        {
            阵营 = 战场阵营.敌军,
        };
        var 状态 = 建立状态(模组, [我军, 敌军], [(雷坐标, 111)]);
        var 原经验 = 我军.经验;

        var 结果 = new 原版雷具连锁结算器(模组).结算(状态, 雷坐标);
        var 结算后我军 = 结果.状态.战场.单位.Single(项 => 项.记录号 == 0);

        Assert.Equal(期望经验增量, Assert.Single(结果.雷具).我军共享经验分数);
        Assert.Equal(原经验 + 期望经验增量, 结算后我军.经验);
        Assert.Equal(
            结算后我军.经验,
            结果.状态.队伍与人物.人物.Single(项 => 项.静态人物号 == 0).经验);
    }

    [Fact]
    [Trait("类别", "真实模组")]
    public void 雷伤后存活才会消耗玉真散并恢复八十点()
    {
        var 模组 = 打开真实模组包();
        var 坐标 = new 坐标(2, 2);
        var 单位 = 建立单位(模组, 0, 0, 坐标, 100, 0) with
        {
            辅助号 = 138,
        };
        var 状态 = 建立状态(模组, [单位], [(坐标, 111)]);
        var 人物 = 状态.队伍与人物.人物.ToArray();
        var 人物位置 = Array.FindIndex(人物, 项 => 项.静态人物号 == 0);
        人物[人物位置] = 人物[人物位置] with { 长期HP = 500 };
        状态 = 状态 with
        {
            队伍与人物 = 状态.队伍与人物 with { 人物 = 人物 },
            背包和金钱 = 状态.背包和金钱 with
            {
                物品 = [new 物品数量状态(87, 1)],
            },
        };

        var 结果 = new 原版雷具连锁结算器(模组).结算(状态, 坐标);

        Assert.Equal(120, Assert.Single(结果.状态.战场.单位).HP);
        Assert.DoesNotContain(结果.状态.背包和金钱.物品, 项 => 项.物品号 == 87);
    }

    private static 游戏状态 建立状态(
        只读模组包 模组,
        IReadOnlyList<战场单位状态> 单位,
        IReadOnlyList<(坐标 坐标, byte 物品号)> 雷具)
    {
        var 状态 = 新游戏状态工厂.建立(
            模组,
            Guid.Parse("4c8140b2-1ea1-45ca-b340-a36599c0fcb7"),
            new DateTimeOffset(2026, 8, 8, 0, 0, 0, TimeSpan.FromHours(8)));
        var 地图 = 第一阶段战场地图.读取(模组, 状态.战场.地图号);
        IReadOnlyList<byte> 占用表 = 原版战场占用表规则.建立空表();
        foreach (var 当前 in 单位)
        {
            占用表 = 原版战场占用表规则.写入(
                占用表,
                地图.宽,
                地图.高,
                当前.坐标,
                当前.记录号,
                当前.原版活动类型);
        }

        IReadOnlyList<原版战场格触发状态> 触发表 = [];
        foreach (var 当前 in 雷具)
        {
            触发表 = 原版战场格触发规则.写入(
                触发表,
                地图.宽,
                当前.坐标,
                当前.物品号,
                0);
        }

        return 状态 with
        {
            战场 = 状态.战场 with
            {
                进行中 = true,
                单位 = 单位,
                原版地图占用表 = 占用表,
                原版战场格触发 = 触发表,
                动态地图覆盖 = 雷具
                    .Select(项 => new 动态地图覆盖状态(项.坐标, 0, 201, true))
                    .ToArray(),
            },
        };
    }

    private static 战场单位状态 建立单位(
        只读模组包 模组,
        int 记录号,
        int 人物号,
        坐标 坐标,
        int HP,
        byte 原版阵营分类)
    {
        var 人物 = 模组.DATA.人物[人物号];
        return new 战场单位状态(
            记录号,
            人物号,
            原版阵营分类 >= 2 ? 战场阵营.敌军 : 战场阵营.我军,
            坐标,
            0,
            true,
            HP,
            50,
            true,
            人物.职业号,
            1,
            -1,
            -1,
            -1,
            "原版方针0",
            null,
            null,
            0,
            0,
            0,
            [],
            原版活动类型: 2,
            原版阵营分类: 原版阵营分类);
    }

    private static 只读模组包 打开真实模组包()
    {
        var 路径 = Environment.GetEnvironmentVariable("E5_TEST_PACKAGE_DIR");
        if (string.IsNullOrWhiteSpace(路径))
        {
            throw new InvalidOperationException("未设置E5_TEST_PACKAGE_DIR，真实模组测试没有执行。");
        }

        return 只读模组包.打开(路径);
    }
}
