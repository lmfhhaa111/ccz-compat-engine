using 引擎.核心.状态;
using 引擎.核心.模组;
using 引擎.数据.模组包;
using 引擎.剧本;
using 引擎.战斗;

namespace 引擎.基础测试;

/// <summary>
/// 冻结0x0044F053、0x0044EEC5、0x0044ED91、0x0044E825之间的回合总循环。
///
/// 阶段0依次为：S前只按0x06清行动状态位、完整S、记录0至34的
/// 阶段效果、玩家行动；阶段1为：完整S、记录0至34的自动行动；阶段2依次为：
/// S前只按0x06清行动状态位、完整S、记录35至114的阶段效果、自动行动。0x44DA7A的参数范围
/// 固定为arg1=0..34、arg0=35..114，不能按数组位置或阵营推断。
///
/// 胜利时先提交回合BYTE，再以4 * (byte)(最大回合-可见回合)结算；最大回合20且
/// 首胜为76。0x49后仍须完成完整S；只有原始EEX结果2或4形成屏障后，才能结算
/// 功勋。结果5既不提交回合，也不走普通奖励。首次从存档恢复时跳过天气和阶段0
/// 前半段，但仍要完成玩家、阶段1和阶段2。
///
/// 回合总循环由<see cref="第一阶段战场回合协调器"/>统一编排；测试只通过
/// 公开的可保存状态和该协调器入口使用它，不再反射扫描控制器或要求测试旁路。
/// </summary>
public sealed class 原版战斗回合总循环测试
{
    [Fact]
    [Trait("类别", "真实模组")]
    public void State5特殊后缀不提交回合天气概率功勋奖励或总循环调度()
    {
        var 路径 = Environment.GetEnvironmentVariable("E5_TEST_PACKAGE_DIR");
        if (string.IsNullOrWhiteSpace(路径))
        {
            throw new InvalidOperationException("未设置E5_TEST_PACKAGE_DIR。");
        }
        var 模组 = 只读模组包.打开(路径);
        var 候选 = 第一阶段战斗控制器测试.建立S00首回合状态(模组);
        var 零HP记录号 = 候选.战场.单位
            .Where(项 => 项.原版活动类型 == 2 && 项.原版阵营分类 is 2 or 3)
            .OrderBy(项 => 项.记录号)
            .First().记录号;
        候选 = 候选 with
        {
            战场 = 候选.战场 with
            {
                单位 = 候选.战场.单位.Select(项 => 项.记录号 == 零HP记录号
                    ? 项 with { HP = 0, 可以行动 = false }
                    : 项).ToArray(),
            },
        };
        var 回合 = 候选.战场.回合;
        var 原版阶段 = 候选.战场.原版回合阶段;
        var 阶段S = 候选.战场.战场回合阶段S;
        var 总循环 = 候选.战场.总循环继续点;
        var 天气 = 候选.战场.临时全局值.SingleOrDefault(项 => 项.名称 == "天气类别");
        var 随机 = 模组包Json.序列化(候选.随机数);
        var 功勋 = 候选.队伍与人物.人物.Select(项 => 项.五维功勋.ToArray()).ToArray();
        var 下一R = 候选.全局剧情.下一剧本;
        var 下一EEX = 候选.剧本解释器.下一剧本;

        var 结果 = new S战场事件派发器(new 第一阶段EEX解释器(模组))
            .执行State5四零六五D九特殊后缀(候选);

        Assert.Equal(0x08, 结果.顶层重派标志);
        Assert.Equal(回合, 结果.状态.战场.回合);
        Assert.Equal(原版阶段, 结果.状态.战场.原版回合阶段);
        Assert.Equal(阶段S, 结果.状态.战场.战场回合阶段S);
        Assert.Equal(总循环, 结果.状态.战场.总循环继续点);
        Assert.Equal(天气, 结果.状态.战场.临时全局值.SingleOrDefault(项 => 项.名称 == "天气类别"));
        Assert.Equal(随机, 模组包Json.序列化(结果.状态.随机数));
        Assert.Equal(下一R, 结果.状态.全局剧情.下一剧本);
        Assert.Equal(下一EEX, 结果.状态.剧本解释器.下一剧本);
        Assert.Equal(战斗结果.未结束, 结果.状态.战场.结果);
        Assert.False(结果.状态.战场.胜利事件已发布);
        Assert.False(结果.状态.战场.失败事件已发布);
        for (var i = 0; i < 功勋.Length; i += 1)
        {
            Assert.Equal(功勋[i], 结果.状态.队伍与人物.人物[i].五维功勋);
        }
    }

    [Fact]
    [Trait("类别", "回合总循环红测")]
    public void 战场状态必须公开保存Byte回合阶段()
    {
        var 状态 = new 战场状态(
            false,
            null,
            0,
            "S_00.EEX",
            0,
            战场阵营.我军,
            "",
            0,
            0,
            "",
            战斗结果.未结束,
            false,
            false,
            [],
            [],
            null,
            [],
            null,
            0,
            null,
            null,
            0,
            false,
            1,
            "无",
            0,
            [])
        {
            原版回合阶段 = 2,
        };

        Assert.Equal((byte)2, 状态.原版回合阶段);
        var 写回 = 状态 with { 原版回合阶段 = 1 };
        Assert.Equal((byte)1, 写回.原版回合阶段);
    }

    [Fact]
    [Trait("类别", "回合总循环红测")]
    public void 正式协调器必须公开提供以游戏状态为唯一输入输出的回合总循环入口()
    {
        // 编译期契约：入口只能是正式协调器的状态进出方法，不能退回
        // 控制器反射发现或测试专用参数。可选剧本输入覆盖等待边界。
        Func<第一阶段战场回合协调器, 游戏状态, 剧本输入?, 剧本推进结果> 入口 =
            static (协调器, 状态, 输入) => 协调器.推进(状态, 输入);

        Assert.NotNull(入口);
    }
}
