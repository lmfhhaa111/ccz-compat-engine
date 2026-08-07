using 引擎.核心.模组;
using 引擎.核心.状态;
using 引擎.战斗;

namespace 引擎.基础测试;

public sealed class 装备与商店规则测试
{
    [Theory]
    [InlineData(-1, 40)]
    [InlineData(0, 0)]
    [InlineData(59, 19)]
    [InlineData(60, 20)]
    [InlineData(79, 39)]
    [InlineData(80, 40)]
    [InlineData(255, 40)]
    [InlineData(256, 0)]
    public void 详细职业号按原版低字节归并(int 输入, int 期望)
    {
        Assert.Equal(期望, 当前版本装备与商店规则.详细职业转兵种系(输入));
        Assert.Equal(期望, 第一阶段普通物理规则.职业转兵种系(输入));
    }

    [Fact]
    [Trait("类别", "真实模组")]
    public void 仓库换装保留新旧装备等级经验且不改变仓库格数()
    {
        var 模组 = 打开真实模组包();
        var 状态 = 新游戏状态工厂.建立(
            模组,
            Guid.Parse("61f1545b-5b70-4ac4-b7db-25389fd53dcb"),
            new DateTimeOffset(2026, 8, 4, 10, 0, 0, TimeSpan.Zero));
        var 人物 = 状态.队伍与人物.人物.ToArray();
        人物[0] = 人物[0] with { 武器 = new 装备运行状态(0, 3, 11) };
        状态 = 状态 with
        {
            队伍与人物 = 状态.队伍与人物 with { 人物 = 人物 },
        };
        var 主角 = 人物[0];
        var 新物品 = 模组.DATA.基础物品
            .First(项 => 当前版本装备与商店规则.取得装备槽位(项) == 装备槽位.武器
                && 项.物品号 != 0
                && 当前版本装备与商店规则.可以装备(模组.DATA, 主角.职业号, 项.物品号));
        var 实例ID = Guid.Parse("f2300411-f635-4a91-b4a8-2ccf3a49d6fa");
        var 原物品号 = 主角.武器.物品号;
        状态 = 状态 with
        {
            背包和金钱 = 状态.背包和金钱 with
            {
                装备实例 = [new 装备实例状态(实例ID, 新物品.物品号, 4, 27, [])],
            },
        };

        var 结果 = 当前版本装备与商店规则.装备仓库物品(
            状态,
            模组.DATA,
            主角.静态人物号,
            实例ID);

        Assert.True(结果.成功, 结果.说明);
        var 新主角 = 结果.状态.队伍与人物.人物[0];
        Assert.Equal(新物品.物品号, 新主角.武器.物品号);
        Assert.Equal(4, 新主角.武器.等级);
        Assert.Equal(27, 新主角.武器.经验);
        Assert.Single(结果.状态.背包和金钱.装备实例);
        Assert.Equal(原物品号, 结果.状态.背包和金钱.装备实例[0].物品号);
        Assert.Equal(3, 结果.状态.背包和金钱.装备实例[0].等级);
        Assert.Equal(11, 结果.状态.背包和金钱.装备实例[0].经验);
    }

    [Fact]
    [Trait("类别", "真实模组")]
    public void 不兼容装备不能靠直接提交物品号强行穿上()
    {
        var 模组 = 打开真实模组包();
        var 状态 = 新游戏状态工厂.建立(
            模组,
            Guid.NewGuid(),
            new DateTimeOffset(2026, 8, 4, 10, 0, 0, TimeSpan.Zero));
        var 主角 = 状态.队伍与人物.人物[0];
        var 不兼容 = 模组.DATA.基础物品.First(
            项 => 当前版本装备与商店规则.取得装备槽位(项) is not null
                && !当前版本装备与商店规则.可以装备(
                    模组.DATA,
                    主角.职业号,
                    项.物品号));
        var 实例ID = Guid.NewGuid();
        状态 = 状态 with
        {
            背包和金钱 = 状态.背包和金钱 with
            {
                装备实例 = [new 装备实例状态(实例ID, 不兼容.物品号, 1, 0, [])],
            },
        };

        var 结果 = 当前版本装备与商店规则.装备仓库物品(
            状态,
            模组.DATA,
            主角.静态人物号,
            实例ID);

        Assert.False(结果.成功);
        Assert.Same(状态, 结果.状态);
    }

    [Fact]
    [Trait("类别", "真实模组")]
    public void 商店只卖货架内物品并按原价扣钱()
    {
        var 模组 = 打开真实模组包();
        var 状态 = 新游戏状态工厂.建立(
            模组,
            Guid.NewGuid(),
            new DateTimeOffset(2026, 8, 4, 10, 0, 0, TimeSpan.Zero));
        var 商店 = 模组.DATA.商店.First(项 => 项.当前程序启动时装入
            && 项.可售消耗物品号.Any(编号 => 编号 != byte.MaxValue));
        var 物品号 = 商店.可售消耗物品号.First(编号 => 编号 != byte.MaxValue);
        var 物品 = 模组.DATA.基础物品[物品号];
        状态 = 状态 with
        {
            背包和金钱 = 状态.背包和金钱 with { 金钱 = 999_999 },
        };

        var 结果 = 当前版本装备与商店规则.买入(
            状态,
            模组.DATA,
            商店.商店号,
            物品号,
            2);

        Assert.True(结果.成功, 结果.说明);
        Assert.Equal(
            999_999 - 当前版本装备与商店规则.计算买价(物品) * 2,
            结果.状态.背包和金钱.金钱);
        Assert.Contains(
            结果.状态.背包和金钱.物品,
            项 => 项.物品号 == 物品号 && 项.数量 == 2);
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
