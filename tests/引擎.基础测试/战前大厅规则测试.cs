using 引擎.核心.模组;
using 引擎.核心.状态;
using 引擎.剧本;

namespace 引擎.基础测试;

public sealed class 战前大厅规则测试
{
    [Fact]
    [Trait("类别", "真实模组")]
    public void 强制禁止和最低人数共同限制出战阵容()
    {
        var 模组 = 打开真实模组包();
        var 状态 = 新游戏状态工厂.建立(模组, Guid.NewGuid(), DateTimeOffset.UtcNow);
        var 人物 = 状态.队伍与人物.人物
            .Select((项, 位置) => 位置 < 6 ? 项 with { 加入状态 = 人物加入状态.已加入 } : 项)
            .ToArray();
        状态 = 状态 with
        {
            队伍与人物 = 状态.队伍与人物 with
            {
                当前队伍人物号 = [0, 1, 2, 3, 4, 5],
                人物 = 人物,
            },
            战场 = 状态.战场 with
            {
                临时全局值 =
                [
                    new("出场限制:启用", 1),
                    new("出场限制:人数", 5),
                    new("出场限制:强制:0", 1),
                    new("出场限制:强制:1", 4),
                    new("出场限制:强制:2", -1),
                    new("出场限制:禁止:0", 3),
                ],
            },
        };

        var 快照 = 当前版本战前大厅规则.建立出战快照(状态, [0, 1, 3]);

        Assert.Equal(5, 快照.人数上限);
        Assert.Equal(3, 快照.最低确认人数);
        Assert.Contains(快照.人物, 项 => 项.人物号 == 1 && 项.强制出战 && 项.已选择);
        Assert.Contains(快照.人物, 项 => 项.人物号 == 4 && 项.强制出战 && 项.已选择);
        Assert.Contains(快照.人物, 项 => 项.人物号 == 3 && 项.禁止出战 && !项.已选择);
        Assert.False(当前版本战前大厅规则.确认出战(状态, [1, 4]).成功);

        var 结果 = 当前版本战前大厅规则.确认出战(状态, [0, 1, 4]);
        Assert.True(结果.成功, 结果.说明);
        Assert.Equal([1, 4, 0], 结果.状态.队伍与人物.当前队伍人物号);
        Assert.Contains(
            结果.状态.战场.临时全局值,
            项 => 项.名称 == "出战阵容已确认" && 项.值 == 1);
    }

    [Fact]
    [Trait("类别", "真实模组")]
    public void 剧情未开放时不能绕过出战限制()
    {
        var 模组 = 打开真实模组包();
        var 状态 = 新游戏状态工厂.建立(模组, Guid.NewGuid(), DateTimeOffset.UtcNow);
        var 结果 = 当前版本战前大厅规则.确认出战(状态, [0]);
        Assert.False(结果.成功);
        Assert.Same(状态, 结果.状态);
    }

    [Fact]
    [Trait("类别", "真实模组")]
    public void 普通R剧情确认出战后请求同编号战场剧本()
    {
        var 模组 = 打开真实模组包();
        var 解释器 = new 第一阶段EEX解释器(模组);
        var 状态 = 建立可出战R状态(模组, 解释器, 1, [0, 1, 4, 12], 3, [1, 4, 12], []);

        var 结果 = new 战前大厅剧本切换器(解释器).确认出战(状态, [1, 4, 12]);

        Assert.Equal(剧本推进结果类型.请求切换剧本, 结果.类型);
        Assert.Equal(new 剧本请求(剧本类别.S战场, 1), 结果.状态.全局剧情.下一剧本);
        Assert.Equal([1, 4, 12], 结果.状态.队伍与人物.当前队伍人物号);
    }

    [Fact]
    [Trait("类别", "真实模组")]
    public void 第十五章确认出战由真实玩家切换段选择S15或S16()
    {
        var 模组 = 打开真实模组包();
        var 解释器 = new 第一阶段EEX解释器(模组);
        var 加入 = Enumerable.Range(0, 21).ToArray();
        var 状态 = 建立可出战R状态(模组, 解释器, 15, 加入, 8, [2, 10], [9, 18, 19]);
        int[] 选择 = [2, 10, 0, 1, 3, 4, 5, 6];

        var 结果 = new 战前大厅剧本切换器(解释器).确认出战(状态, 选择);

        Assert.Equal(剧本推进结果类型.请求切换剧本, 结果.类型);
        Assert.NotNull(结果.状态.全局剧情.下一剧本);
        Assert.Equal(剧本类别.S战场, 结果.状态.全局剧情.下一剧本!.类别);
        Assert.True(结果.状态.全局剧情.下一剧本.编号 is 15 or 16);
        Assert.Equal(选择, 结果.状态.队伍与人物.当前队伍人物号);
    }

    private static 游戏状态 建立可出战R状态(
        只读模组包 模组,
        第一阶段EEX解释器 解释器,
        int R编号,
        IReadOnlyCollection<int> 加入人物,
        int 上限,
        IReadOnlyList<int> 强制,
        IReadOnlyList<int> 禁止)
    {
        var 初始 = 新游戏状态工厂.建立(模组, Guid.NewGuid(), DateTimeOffset.UtcNow);
        var 状态 = 解释器.装入剧本(
            初始,
            new 剧本请求(剧本类别.R剧情, R编号),
            "测试战前大厅");
        var 人物 = 状态.队伍与人物.人物
            .Select(项 => 加入人物.Contains(项.静态人物号)
                ? 项 with { 加入状态 = 人物加入状态.已加入 }
                : 项)
            .ToArray();
        var 临时 = new List<命名整数状态>
        {
            new("出场限制:启用", 1),
            new("出场限制:人数", 上限),
            new("出战阵容已确认", 0),
        };
        for (var i = 0; i < 5; i += 1)
        {
            临时.Add(new($"出场限制:强制:{i}", i < 强制.Count ? 强制[i] : -1));
            临时.Add(new($"出场限制:禁止:{i}", i < 禁止.Count ? 禁止[i] : -1));
        }
        return 状态 with
        {
            队伍与人物 = 状态.队伍与人物 with
            {
                当前队伍人物号 = 加入人物.ToArray(),
                人物 = 人物,
            },
            R剧情场景 = 状态.R剧情场景 with
            {
                自由R取得控制权 = true,
                自由事件场景号 = 3,
            },
            战场 = 状态.战场 with { 临时全局值 = 临时 },
        };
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
