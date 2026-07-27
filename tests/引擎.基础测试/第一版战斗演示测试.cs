using 引擎.核心.模组;
using 引擎.核心.状态;
using 引擎.战斗;

namespace 引擎.基础测试;

public sealed class 第一版战斗演示测试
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

        var 状态 = 建立有主角的状态(模组);
        var 战斗 = new 第一版战斗演示器(模组);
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

        var 战斗 = new 第一版战斗演示器(模组);
        var 开局 = 战斗.建立第一场战斗(建立有主角的状态(模组));
        var 已选 = 战斗.确认(开局);
        var 远处 = 战斗.移动光标(已选, 10, 0);
        var 拒绝 = 战斗.确认(远处);

        var 主角 = 拒绝.战场.单位.Single(项 => 项.阵营 == 战场阵营.我军);
        Assert.Equal(new 坐标(7, 14), 主角.坐标);
        Assert.True(主角.可以行动);
        Assert.Equal(主角.记录号, 拒绝.战场.当前选择记录号);
    }

    [Fact]
    [Trait("类别", "真实模组")]
    public void 自动验收玩家按同一动作入口能把第一战跑到结局()
    {
        var 模组 = 打开真实模组包();
        if (模组 is null)
        {
            return;
        }

        var 战斗 = new 第一版战斗演示器(模组);
        var 状态 = 战斗.建立第一场战斗(建立有主角的状态(模组));
        for (var i = 0; i < 30 && 状态.战场.结果 == 战斗结果.未结束; i += 1)
        {
            状态 = 战斗.自动执行一次我方行动(状态);
            游戏状态核对器.核对(状态, 模组);
        }

        if (状态.战场.结果 != 战斗结果.胜利)
        {
            var 主角 = 状态.战场.单位.Single(项 => 项.静态人物号 == 0);
            throw new Xunit.Sdk.XunitException(
                $"结果={状态.战场.结果} 回合={状态.战场.回合} "
                + $"主角HP={主角.HP}/在场={主角.在场} "
                + $"敌军={状态.战场.单位.Count(项 => 项.在场 && 项.阵营 == 战场阵营.敌军)}");
        }
        Assert.InRange(状态.战场.回合, 1, 21);
    }

    private static 游戏状态 建立有主角的状态(只读模组包 模组)
    {
        var 状态 = 新游戏状态工厂.建立(
            模组,
            Guid.Parse("81111111-1111-1111-1111-111111111111"),
            new DateTimeOffset(2026, 7, 27, 18, 30, 0, TimeSpan.Zero));
        var 人物 = 状态.队伍与人物.人物.ToArray();
        人物[0] = 人物[0] with { 加入状态 = 人物加入状态.已加入 };
        return 状态 with
        {
            队伍与人物 = new 队伍与人物状态([0], 人物),
        };
    }

    private static 只读模组包? 打开真实模组包()
    {
        var 路径 = Environment.GetEnvironmentVariable("E5_TEST_PACKAGE_DIR");
        return string.IsNullOrWhiteSpace(路径) ? null : 只读模组包.打开(路径);
    }
}
