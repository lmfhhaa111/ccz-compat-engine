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

    [Fact]
    [Trait("类别", "真实模组")]
    public void 永久成长先形成完整结算再返回人物和剩余物品()
    {
        var 模组 = 打开真实模组包();
        var 物品 = 模组.物品.First(项 => 项.类型 == 78);
        var 能力位置 = 物品.类型 - 78;
        var 原长期值 = 9998;
        var 预期长期值 = 第一阶段招式与物品规则.计算永久成长物品长期值(
            原长期值,
            物品.初始能力);
        var 状态 = 新游戏状态工厂.建立(
            模组,
            Guid.Parse("81999999-9999-9999-9999-999999999999"),
            new DateTimeOffset(2026, 8, 7, 12, 0, 0, TimeSpan.Zero));
        var 人物 = 状态.队伍与人物.人物[0];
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
            HP: 人物.长期HP,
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
        状态 = 状态 with
        {
            队伍与人物 = 状态.队伍与人物 with { 人物 = 人物列表 },
            战场 = 状态.战场 with { 单位 = [单位] },
            背包和金钱 = 状态.背包和金钱 with
            {
                物品 = [new 物品数量状态(物品.物品号, 2)],
            },
        };
        var 规则 = new 第一阶段招式与物品规则(
            模组,
            第一阶段战场地图.读取(模组, 0));

        var 结算 = 规则.使用物品(状态, 单位.记录号, 物品.物品号, 单位.记录号);

        var 结算单位 = Assert.Single(结算.单位);
        Assert.Equal(
            预期长期值,
            结算单位.临时状态.Single(
                项 => 项.名称 == $"{人物长期能力计算器.状态名称前缀}{能力位置}").值);
        Assert.Contains(
            结算.队伍与人物.人物[0].专属剧情状态,
            项 => 项.名称 == $"人物属性:{能力位置}" && 项.值 == 预期长期值);
        Assert.Equal(1, Assert.Single(结算.背包和金钱.物品).数量);

        Assert.Equal(2, Assert.Single(状态.背包和金钱.物品).数量);
        Assert.Contains(
            状态.队伍与人物.人物[0].专属剧情状态,
            项 => 项.名称 == $"人物属性:{能力位置}" && 项.值 == 原长期值);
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
}
