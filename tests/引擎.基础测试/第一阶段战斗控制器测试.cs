using 引擎.核心.模组;
using 引擎.核心.状态;
using 引擎.剧本;
using 引擎.战斗;

namespace 引擎.基础测试;

public sealed class 第一阶段战斗控制器测试
{
    [Fact]
    [Trait("类别", "真实模组")]
    public void S00真实部署能建立首战地图双方和主将()
    {
        var 模组 = 打开真实模组包();
        if (模组 is null)
        {
            return;
        }

        var 状态 = 建立S00战前完成状态(模组);
        var 战斗 = new 第一阶段战斗控制器(模组);
        var 开局 = 战斗.建立第一场战斗(状态);

        Assert.Equal(0, 开局.战场.地图号);
        Assert.Equal(new 坐标(7, 14), 开局.界面与输入.战场光标);
        Assert.Contains(开局.战场.单位, 项 => 项.阵营 == 战场阵营.我军);
        Assert.Contains(开局.战场.单位, 项 => 项.阵营 == 战场阵营.敌军);
        Assert.Contains(开局.战场.单位, 项 => 项.静态人物号 == 3);
        Assert.Equal("等待玩家选择", 开局.战场.阶段);
        游戏状态核对器.核对(开局, 模组);
    }

    [Fact]
    [Trait("类别", "真实模组")]
    public void 非法空格不会让主角瞬移或消耗行动()
    {
        var 模组 = 打开真实模组包();
        if (模组 is null)
        {
            return;
        }

        var 战斗 = new 第一阶段战斗控制器(模组);
        var 开局 = 战斗.建立第一场战斗(建立S00战前完成状态(模组));
        var 已选 = 战斗.确认(开局);
        var 远处 = 战斗.移动光标(已选, 10, 0);
        var 拒绝 = 战斗.确认(远处);

        var 主角 = 拒绝.战场.单位.Single(项 => 项.静态人物号 == 0);
        Assert.Equal(new 坐标(7, 14), 主角.坐标);
        Assert.True(主角.可以行动);
        Assert.Equal(主角.记录号, 拒绝.战场.当前选择记录号);
    }

    [Fact]
    [Trait("类别", "真实模组")]
    public void 简单自动输入只能验证动作入口能稳定走到结局()
    {
        var 模组 = 打开真实模组包();
        if (模组 is null)
        {
            return;
        }

        var 战斗 = new 第一阶段战斗控制器(模组);
        var 状态 = 战斗.建立第一场战斗(建立S00战前完成状态(模组));
        for (var i = 0; i < 30 && 状态.战场.结果 == 战斗结果.未结束; i += 1)
        {
            状态 = 战斗.自动执行一次我方行动(状态);
            游戏状态核对器.核对(状态, 模组);
        }

        Assert.NotEqual(战斗结果.未结束, 状态.战场.结果);
        Assert.InRange(状态.战场.回合, 1, 21);
    }

    [Fact]
    [Trait("类别", "真实模组")]
    public void 第一战职业招式和两种真实范围能从转换数据得到()
    {
        var 模组 = 打开真实模组包();
        if (模组 is null)
        {
            return;
        }

        var 状态 = new 第一阶段战斗控制器(模组)
            .建立第一场战斗(建立S00战前完成状态(模组));
        var 规则 = new 第一阶段招式与物品规则(
            模组,
            第一阶段战场地图.读取(模组, 0));
        var 主角 = 状态.战场.单位.Single(项 => 项.静态人物号 == 0);
        var 林平之 = 状态.战场.单位.Single(项 => 项.静态人物号 == 3);

        Assert.Contains(5, 规则.取得职业已学招式(主角));
        Assert.Contains(23, 规则.取得职业已学招式(主角));
        Assert.Contains(10, 规则.取得职业已学招式(林平之));
        Assert.True(规则.在招式施法范围(5, new 坐标(5, 5), new 坐标(5, 8)));
        Assert.False(规则.在招式施法范围(5, new 坐标(5, 5), new 坐标(5, 9)));
        Assert.True(规则.在招式施法范围(23, new 坐标(5, 5), new 坐标(5, 9)));
    }

    [Fact]
    [Trait("类别", "真实模组")]
    public void 凝血神爪消耗一次MP并按同一随机状态结算()
    {
        var 模组 = 打开真实模组包();
        if (模组 is null)
        {
            return;
        }

        var 状态 = new 第一阶段战斗控制器(模组)
            .建立第一场战斗(建立S00战前完成状态(模组));
        var 单位 = 状态.战场.单位.ToArray();
        var 主角位置 = Array.FindIndex(单位, 项 => 项.静态人物号 == 0);
        var 目标位置 = Array.FindIndex(单位, 项 => 项.阵营 == 战场阵营.敌军);
        单位[主角位置] = 单位[主角位置] with { 坐标 = new 坐标(5, 5), MP = 30 };
        单位[目标位置] = 单位[目标位置] with { 坐标 = new 坐标(5, 8) };
        状态 = 状态 with { 战场 = 状态.战场 with { 单位 = 单位 } };
        var 规则 = new 第一阶段招式与物品规则(
            模组,
            第一阶段战场地图.读取(模组, 0));

        var 第一次 = 规则.施放(
            状态,
            单位[主角位置].记录号,
            5,
            单位[目标位置].记录号);
        var 第二次 = 规则.施放(
            状态,
            单位[主角位置].记录号,
            5,
            单位[目标位置].记录号);

        Assert.Equal(22, 第一次.单位[主角位置].MP);
        Assert.Equal(第一次.命中目标记录号, 第二次.命中目标记录号);
        Assert.Equal(第一次.未命中目标记录号, 第二次.未命中目标记录号);
        Assert.Equal(第一次.目标伤害, 第二次.目标伤害);
        Assert.Equal(第一次.单位, 第二次.单位);
        Assert.Equal(第一次.随机数.全局随机状态, 第二次.随机数.全局随机状态);
        Assert.Equal(第一次.随机数.我方表位置, 第二次.随机数.我方表位置);
        Assert.Single(第一次.命中目标记录号.Concat(第一次.未命中目标记录号));
        Assert.True(第一次.随机数.随机消耗序号 > 状态.随机数.随机消耗序号);
    }

    [Fact]
    [Trait("类别", "真实模组")]
    public void 玉真散只恢复上限以内并扣除一件()
    {
        var 模组 = 打开真实模组包();
        if (模组 is null)
        {
            return;
        }

        var 状态 = new 第一阶段战斗控制器(模组)
            .建立第一场战斗(建立S00战前完成状态(模组));
        var 单位 = 状态.战场.单位.ToArray();
        var 主角位置 = Array.FindIndex(单位, 项 => 项.静态人物号 == 0);
        单位[主角位置] = 单位[主角位置] with { HP = 1 };
        状态 = 状态 with
        {
            战场 = 状态.战场 with { 单位 = 单位 },
            背包和金钱 = 状态.背包和金钱 with
            {
                物品 = [new 物品数量状态(87, 2)],
            },
        };
        var 规则 = new 第一阶段招式与物品规则(
            模组,
            第一阶段战场地图.读取(模组, 0));

        var 结算 = 规则.使用恢复药(
            状态,
            单位[主角位置].记录号,
            87,
            单位[主角位置].记录号);

        Assert.Equal(80, 结算.实际恢复HP);
        Assert.Equal(81, 结算.单位[主角位置].HP);
        Assert.Equal(1, 结算.背包和金钱.物品.Single(项 => 项.物品号 == 87).数量);
    }

    [Fact]
    [Trait("类别", "真实模组")]
    public void 统一动作入口拒绝越界落点且不改原状态()
    {
        var 模组 = 打开真实模组包();
        if (模组 is null)
        {
            return;
        }

        var 战斗 = new 第一阶段战斗控制器(模组);
        var 状态 = 战斗.建立第一场战斗(建立S00战前完成状态(模组));
        var 主角 = 状态.战场.单位.Single(项 => 项.静态人物号 == 0);

        Assert.Throws<InvalidOperationException>(
            () => 战斗.执行玩家动作(
                状态,
                new 玩家战斗动作(
                    主角.记录号,
                    new 坐标(-1, -1),
                    玩家战斗动作类型.待命)));
        Assert.True(主角.可以行动);
        Assert.Equal(
            主角,
            状态.战场.单位.Single(项 => 项.记录号 == 主角.记录号));
    }

    private static 游戏状态 建立有主角的状态(只读模组包 模组)
    {
        var 状态 = 新游戏状态工厂.建立(
            模组,
            Guid.Parse("81111111-1111-1111-1111-111111111111"),
            new DateTimeOffset(2026, 7, 27, 18, 30, 0, TimeSpan.Zero));
        var 人物 = 状态.队伍与人物.人物.ToArray();
        人物[0] = 人物[0] with { 加入状态 = 人物加入状态.已加入 };
        人物[12] = 人物[12] with { 加入状态 = 人物加入状态.已加入 };
        return 状态 with
        {
            队伍与人物 = new 队伍与人物状态([0, 12], 人物),
        };
    }

    private static 游戏状态 建立S00战前完成状态(只读模组包 模组)
    {
        var 状态 = 建立有主角的状态(模组);
        状态 = 状态 with
        {
            全局剧情 = 状态.全局剧情 with
            {
                全局兼容状态 =
                [
                    new 命名整数状态("整数变量:4094", 1),
                ],
            },
        };
        var 解释器 = new 第一阶段EEX解释器(模组);
        状态 = 解释器.装入剧本(
            状态,
            new 剧本请求(剧本类别.S战场, 0),
            "战斗测试");
        var 结果 = 解释器.推进(状态);
        for (var i = 0; i < 100 && 结果.类型 == 剧本推进结果类型.等待; i += 1)
        {
            var 等待 = 结果.等待!;
            var 输入 = 等待.类型 switch
            {
                剧本等待类型.延时 => new 剧本输入(
                    等待.任务ID,
                    经过兼容时间格: long.MaxValue),
                剧本等待类型.文字 => new 剧本输入(等待.任务ID, 已确认: true),
                _ => new 剧本输入(等待.任务ID, 外部任务已完成: true),
            };
            结果 = 解释器.推进(结果.状态, 输入);
        }

        Assert.Equal(剧本推进结果类型.场景结束, 结果.类型);
        return 结果.状态;
    }

    private static 只读模组包? 打开真实模组包()
    {
        var 路径 = Environment.GetEnvironmentVariable("E5_TEST_PACKAGE_DIR");
        return string.IsNullOrWhiteSpace(路径) ? null : 只读模组包.打开(路径);
    }
}
