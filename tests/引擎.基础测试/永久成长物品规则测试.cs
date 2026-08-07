using 引擎.核心.模组;
using 引擎.核心.状态;
using 引擎.战斗;

namespace 引擎.基础测试;

public sealed class 永久成长物品规则测试
{
    [Theory]
    [InlineData(100, 4, 102)]
    [InlineData(100, 5, 102)]
    [InlineData(100, 255, 227)]
    [InlineData(9998, 5, 9999)]
    [InlineData(9999, 255, 9999)]
    [InlineData(65535, 2, 0)]
    public void 永久成长保留原版除二截断WORD加法和9999上限(
        int 原值,
        byte 原始效果值,
        int 预期)
    {
        Assert.Equal(
            预期,
            第一阶段招式与物品规则.计算永久成长物品长期值(原值, 原始效果值));
    }

    [Theory]
    [InlineData(78, 0, 49)]
    [InlineData(79, 0, 49)]
    [InlineData(80, 0, 49)]
    [InlineData(81, 0, 49)]
    [InlineData(82, 0, 49)]
    [InlineData(79, 1, 60)]
    [Trait("类别", "真实模组")]
    public void 合成战场不推进R00就连通长期值当前BYTE能力档和扣物(
        int 物品类型,
        int 功勋兑换开关,
        int 原当前值)
    {
        var 模组 = 打开真实模组包();
        var 物品 = 模组.物品.First(项 => 项.类型 == 物品类型);
        var 能力位置 = 第一阶段招式与物品规则.取得永久成长物品能力位置(物品.类型);
        var 原长期值 = 9998;
        var 预期长期值 = 第一阶段招式与物品规则.计算永久成长物品长期值(
            原长期值,
            物品.初始能力);
        var 状态 = 新游戏状态工厂.建立(
            模组,
            Guid.Parse("81999999-9999-9999-9999-999999999999"),
            new DateTimeOffset(2026, 8, 7, 12, 0, 0, TimeSpan.Zero));
        var 人物 = 写当前五维(状态.队伍与人物.人物[0], 能力位置, 原当前值);
        var 人物专属 = 写值(人物.专属剧情状态, $"人物属性:{能力位置}", 原长期值);
        var 人物列表 = 状态.队伍与人物.人物.ToArray();
        人物列表[0] = 人物 with { 专属剧情状态 = 人物专属 };
        var 单位临时状态 = Enumerable.Range(0, 5)
            .Select(位置 => new 命名整数状态(
                $"{人物长期能力计算器.状态名称前缀}{位置}",
                位置 == 能力位置
                    ? 原长期值
                    : 人物长期能力计算器.读取人物长期值(人物, 位置)))
            .ToArray();
        var 单位 = new 战场单位状态(
            记录号: 0,
            静态人物号: 0,
            阵营: 战场阵营.我军,
            坐标: new 坐标(1, 1),
            朝向: 0,
            在场: true,
            HP: (int)unchecked((ushort)人物.长期HP),
            MP: 人物.长期MP,
            可以行动: true,
            职业号: 人物.职业号,
            等级: 人物.等级,
            武器号: 人物.武器.物品号 ?? -1,
            防具号: 人物.防具.物品号 ?? -1,
            辅助号: 人物.辅助.物品号 ?? -1,
            AI方针: "无",
            AI目标记录号: null,
            AI目标坐标: null,
            累计受击次数: 0,
            SP: 0,
            经验: 人物.经验,
            临时状态: 单位临时状态);
        var 敌方单位 = 单位 with
        {
            记录号 = 35,
            阵营 = 战场阵营.敌军,
            坐标 = new 坐标(5, 5),
            可以行动 = false,
            原版阵营分类 = 2,
        };
        var 原版占用表 = Enumerable.Repeat(byte.MaxValue, 40 * 40).ToArray();
        原版占用表[1 * 40 + 1] = unchecked((byte)单位.记录号);
        原版占用表[5 * 40 + 5] = unchecked((byte)敌方单位.记录号);
        状态 = 状态 with
        {
            全局剧情 = 状态.全局剧情 with
            {
                全局兼容状态 = 功勋兑换开关 == 0
                    ? 状态.全局剧情.全局兼容状态
                    : [new 命名整数状态("整数变量:4074", 功勋兑换开关)],
            },
            队伍与人物 = 状态.队伍与人物 with { 人物 = 人物列表 },
            战场 = 状态.战场 with
            {
                进行中 = true,
                实例ID = Guid.Parse("82999999-9999-9999-9999-999999999999"),
                当前阵营 = 战场阵营.我军,
                结果 = 战斗结果.未结束,
                单位 = [单位, 敌方单位],
                原版地图占用表 = 原版占用表,
            },
            背包和金钱 = 状态.背包和金钱 with
            {
                物品 = [new 物品数量状态(物品.物品号, 2)],
            },
        };
        var 控制器 = new 第一阶段战斗控制器(模组);
        var 结算 = 控制器.执行玩家动作(
            状态,
            new 玩家战斗动作(
                单位.记录号,
                单位.坐标,
                玩家战斗动作类型.物品,
                目标记录号: 单位.记录号,
                物品号: 物品.物品号));

        var 结算单位 = 结算.战场.单位.Single(项 => 项.记录号 == 单位.记录号);
        Assert.Equal(
            预期长期值,
            结算单位.临时状态.Single(
                项 => 项.名称 == $"{人物长期能力计算器.状态名称前缀}{能力位置}").值);
        Assert.Contains(
            结算.队伍与人物.人物[0].专属剧情状态,
            项 => 项.名称 == $"人物属性:{能力位置}" && 项.值 == 预期长期值);
        Assert.Equal(
            第一阶段招式与物品规则.计算永久成长物品当前五维值(
                原当前值,
                物品.初始能力,
                功勋兑换开关 != 0),
            读当前五维(结算.队伍与人物.人物[0], 能力位置));
        Assert.Contains(结算单位.临时状态, 项 => 项.名称 == $"能力档:{能力位置}" && 项.值 == 6);
        Assert.DoesNotContain(结算单位.临时状态, 项 => 项.名称 == $"能力倒数:{能力位置}");
        Assert.Equal(1, Assert.Single(结算.背包和金钱.物品).数量);
        Assert.Contains(结算.战场.表现事件, 项 => 项.类型 == 战斗表现事件类型.物品);

        Assert.Equal(2, Assert.Single(状态.背包和金钱.物品).数量);
        Assert.Equal(原当前值, 读当前五维(状态.队伍与人物.人物[0], 能力位置));
        Assert.Contains(
            状态.队伍与人物.人物[0].专属剧情状态,
            项 => 项.名称 == $"人物属性:{能力位置}" && 项.值 == 原长期值);

        游戏状态核对器.核对可保存边界(结算);
    }

    [Theory]
    [InlineData(83, 10, 149, 1, 0)]
    [InlineData(84, 60, 0, 2, 1)]
    [Trait("类别", "真实模组")]
    public void 经验丹和转职丹先写长期成长再用装备计算一次战场上限(
        int 物品类型,
        int 原等级,
        int 原经验,
        int 成长级数,
        int 职业增量)
    {
        var 模组 = 打开真实模组包();
        var 物品 = 模组.物品.Single(项 => 项.类型 == 物品类型);
        var HP装备 = 模组.物品.Single(项 => 项.物品号 == 73);
        var MP装备 = 模组.物品.Single(项 => 项.物品号 == 47);
        Assert.Equal(0x25, HP装备.类型参数);
        Assert.Equal(0x26, MP装备.类型参数);
        var 状态 = 新游戏状态工厂.建立(
            模组,
            Guid.Parse("83999999-9999-9999-9999-999999999999"),
            new DateTimeOffset(2026, 8, 8, 12, 0, 0, TimeSpan.Zero));
        var 原人物 = 状态.队伍与人物.人物[0] with
        {
            等级 = 原等级,
            经验 = 原经验,
            职业号 = 0,
            长期HP = 1000,
            长期MP = 100,
            武器 = new 装备运行状态(HP装备.物品号, 1, 0),
            防具 = new 装备运行状态(MP装备.物品号, 1, 0),
            辅助 = new 装备运行状态(null, 1, 0),
        };
        var 人物 = 状态.队伍与人物.人物.ToArray();
        人物[0] = 原人物;
        var 单位 = new 战场单位状态(
            记录号: 0,
            静态人物号: 0,
            阵营: 战场阵营.我军,
            坐标: new 坐标(0, 0),
            朝向: 0,
            在场: true,
            HP: 1,
            MP: 1,
            可以行动: true,
            职业号: 原人物.职业号,
            等级: 原人物.等级,
            武器号: HP装备.物品号,
            防具号: MP装备.物品号,
            辅助号: -1,
            AI方针: "无",
            AI目标记录号: null,
            AI目标坐标: null,
            累计受击次数: 0,
            SP: 0,
            经验: 原人物.经验,
            临时状态: []);
        状态 = 状态 with
        {
            队伍与人物 = 状态.队伍与人物 with { 人物 = 人物 },
            战场 = 状态.战场 with
            {
                进行中 = true,
                实例ID = Guid.Parse("84999999-9999-9999-9999-999999999999"),
                单位 = [单位],
            },
            背包和金钱 = 状态.背包和金钱 with
            {
                物品 = [new 物品数量状态(物品.物品号, 1)],
            },
        };
        var 规则 = new 第一阶段招式与物品规则(
            模组,
            new 第一阶段战场地图(1, 1, [0]));

        var 结算 = 规则.使用物品(状态, 单位.记录号, 物品.物品号, 单位.记录号);

        var 新人物 = 结算.队伍与人物.人物[0];
        var 新单位 = Assert.Single(结算.单位);
        var 旧职业 = 模组.DATA.职业详细[原人物.职业号];
        Assert.Equal(原人物.等级 + (物品类型 == 83 ? 1 : 0), 新人物.等级);
        Assert.Equal(原人物.职业号 + 职业增量, 新人物.职业号);
        Assert.Equal(
            unchecked((uint)(原人物.长期HP + 成长级数 * 旧职业.HP成长)),
            unchecked((uint)新人物.长期HP));
        Assert.Equal(
            unchecked((byte)(原人物.长期MP + 成长级数 * 旧职业.MP成长)),
            unchecked((byte)新人物.长期MP));
        var 特殊效果 = new 当前版本特殊效果规则(模组);
        Assert.Equal(特殊效果.计算最大HP(新单位, 新人物), 新单位.HP);
        Assert.Equal(特殊效果.计算最大MP(新单位, 新人物), 新单位.MP);
        Assert.True(新单位.HP > unchecked((ushort)新人物.长期HP));
        Assert.True(新单位.MP > unchecked((byte)新人物.长期MP));

        var 再同步 = 第一阶段行动效果规则.同步人物成长(模组, 新人物, 新单位);
        Assert.Equal(新人物.长期HP, 再同步.长期HP);
        Assert.Equal(新人物.长期MP, 再同步.长期MP);
    }

    [Theory]
    [InlineData(78, 0)]
    [InlineData(79, 2)]
    [InlineData(80, 1)]
    [InlineData(81, 3)]
    [InlineData(82, 4)]
    public void 五种药按原版长期字段和能力档顺序映射(int 物品类型, int 能力位置)
    {
        Assert.Equal(能力位置, 第一阶段招式与物品规则.取得永久成长物品能力位置(物品类型));
    }

    [Theory]
    [InlineData(49, 4, false, 50)]
    [InlineData(250, 255, false, 50)]
    [InlineData(300, 4, false, 46)]
    [InlineData(40, 255, true, 40)]
    [InlineData(60, 2, true, 55)]
    [InlineData(511, 2, true, 55)]
    public void 当前五维只在读时截BYTE并按开关选择50或55上限(
        int 原值,
        byte 原始效果值,
        bool 功勋兑换开启,
        byte 预期)
    {
        Assert.Equal(
            预期,
            第一阶段招式与物品规则.计算永久成长物品当前五维值(
                原值,
                原始效果值,
                功勋兑换开启));
    }

    [Fact]
    public void 通用临时招式仍生产能力倒数而永久药专用路径不会()
    {
        var 单位 = 建立最小单位();

        var 结果 = 第一阶段招式与物品规则.改变单项能力档(单位, 2, true);

        Assert.Contains(结果.临时状态, 项 => 项.名称 == "能力档:2" && 项.值 == 6);
        Assert.Contains(结果.临时状态, 项 => 项.名称 == "能力倒数:2" && 项.值 == 3);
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

    private static List<命名整数状态> 写值(
        IReadOnlyList<命名整数状态> 原值,
        string 名称,
        int 值)
    {
        var 结果 = 原值.ToList();
        var 位置 = 结果.FindIndex(项 => 项.名称 == 名称);
        if (位置 < 0)
        {
            结果.Add(new 命名整数状态(名称, 值));
        }
        else
        {
            结果[位置] = 结果[位置] with { 值 = 值 };
        }
        return 结果;
    }

    private static int 读当前五维(人物运行状态 人物, int 位置) =>
        位置 switch
        {
            0 => 人物.武力,
            1 => 人物.统帅,
            2 => 人物.智力,
            3 => 人物.敏捷,
            4 => 人物.士气,
            _ => throw new ArgumentOutOfRangeException(nameof(位置)),
        };

    private static 人物运行状态 写当前五维(人物运行状态 人物, int 位置, int 值) =>
        位置 switch
        {
            0 => 人物 with { 武力 = 值 },
            1 => 人物 with { 统帅 = 值 },
            2 => 人物 with { 智力 = 值 },
            3 => 人物 with { 敏捷 = 值 },
            4 => 人物 with { 士气 = 值 },
            _ => throw new ArgumentOutOfRangeException(nameof(位置)),
        };

    private static 战场单位状态 建立最小单位() =>
        new(
            记录号: 0,
            静态人物号: 0,
            阵营: 战场阵营.我军,
            坐标: new 坐标(1, 1),
            朝向: 0,
            在场: true,
            HP: 100,
            MP: 100,
            可以行动: true,
            职业号: 0,
            等级: 1,
            武器号: -1,
            防具号: -1,
            辅助号: -1,
            AI方针: "无",
            AI目标记录号: null,
            AI目标坐标: null,
            累计受击次数: 0,
            SP: 0,
            经验: 0,
            临时状态: []);
}
