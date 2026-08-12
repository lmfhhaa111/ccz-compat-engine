using 引擎.核心.状态;
using 引擎.核心.模组;
using 引擎.战斗;

namespace 引擎.剧本;

/// <summary>
/// 0x0044EEC5/0x0044ED91/0x0044E825回合总循环的唯一外层编排入口。
/// 战斗层只生产和消费窄状态步骤；所有阶段S、动作收尾等待和自动区切换
/// 都在这里按可保存继续点串联。
/// </summary>
public sealed class 第一阶段战场回合协调器
{
    private readonly 只读模组包 模组;
    private readonly S战场事件派发器 S派发器;

    public 第一阶段战场回合协调器(第一阶段EEX解释器 解释器)
    {
        ArgumentNullException.ThrowIfNull(解释器);
        模组 = 解释器.取得模组包();
        S派发器 = new S战场事件派发器(解释器);
    }

    /// <summary>
    /// 建立或继续整个回合总循环。一次调用最多推进到玩家稳定边界、剧本
    /// 等待、表现屏障或一项自动动作发布，不跨过任何需要外界确认的边界。
    /// </summary>
    public 剧本推进结果 推进(
        游戏状态 状态,
        剧本输入? 输入 = null)
    {
        ArgumentNullException.ThrowIfNull(状态);
        if (!状态.战场.进行中
            || 状态.剧本解释器.类别 != 剧本类别.S战场)
        {
            throw new InvalidOperationException("当前不是S战场回合阶段协调边界。");
        }

        // 存档可以恢复在任意地图的phase1/phase2或动作收尾。整个本次推进
        // 只使用按状态地图号建立的同一控制器，不能回落到构造器默认地图0。
        var 战斗控制器 = new 第一阶段战斗控制器(模组, 状态.战场.地图号);
        if (状态.战场.动作收尾 is null
            && 状态.战场.野球拳续执行状态?.续点 == 野球拳续执行点.单场交锋)
        {
            // 雷具、普通FIFO和Barrier都比规则单步优先。宿主消费并确认这些
            // 表现边界后，下一次公开推进才允许执行这一场4064F1。
            if (状态.战场.雷具表现事件.Count > 0
                || 状态.战场.表现事件.Count > 0
                || 状态.战场.离场表现屏障 is not null)
            {
                return 新建场景结束(状态);
            }
            return 新建场景结束(战斗控制器.消费野球拳单场交锋(状态));
        }
        var 当前 = 状态;
        var 本次输入 = 输入;
        for (var 防护 = 0; 防护 < 128; 防护 += 1)
        {
            // 本次调用的其他逻辑刚生产出的单场交锋必须原样返回，不能被
            // 同一次协调器调用继续消费。
            if (当前.战场.动作收尾 is null
                && 当前.战场.野球拳续执行状态?.续点 == 野球拳续执行点.单场交锋)
            {
                return 新建场景结束(当前);
            }
            if (当前.战场.动作收尾 is not null)
            {
                var 收尾 = S派发器.推进动作收尾(当前, 本次输入).剧本结果;
                本次输入 = null;
                当前 = 收尾.状态;
                if (收尾.类型 is 剧本推进结果类型.等待
                    or 剧本推进结果类型.错误
                    or 剧本推进结果类型.请求切换剧本
                    || 当前.战场.动作收尾 is not null
                    || 当前.战场.结果 != 战斗结果.未结束)
                {
                    return 收尾;
                }
                continue;
            }

            if (当前.战场.结果 != 战斗结果.未结束
                && 当前.战场.战场回合阶段S is null)
            {
                // 最大回合失败等已经完成规则提交的终局没有阶段S或动作尾。
                // 它是稳定边界；重复更新不得再次进入Phase2完成并增加回合。
                return 新建场景结束(当前);
            }

            if (当前.战场.战场回合阶段S?.阶段 == 战场回合阶段S阶段.终局续播)
            {
                return S派发器.继续无动作回合阶段S终局(当前, 本次输入);
            }

            if (当前.战场.总循环继续点 is null)
            {
                if (当前.战场.战场回合阶段S is null)
                {
                    if (本次输入 is not null)
                    {
                        throw new InvalidOperationException("稳定规则边界不能预先消费剧本输入。");
                    }
                    if (是明确战前建立边界(当前))
                    {
                        当前 = 战斗控制器.建立战斗(当前);
                        continue;
                    }
                    if (是稳定Phase0玩家边界(当前))
                    {
                        return 新建场景结束(当前);
                    }
                    throw new InvalidOperationException(
                        "当前没有总循环继续点、阶段S或明确稳定phase0边界。" );
                }

                var Phase0扫描 = S派发器.推进回合阶段S(当前, 本次输入);
                本次输入 = null;
                if (应立即返回(Phase0扫描))
                {
                    return Phase0扫描;
                }
                当前 = Phase0扫描.状态;
                if (当前.战场.结果 != 战斗结果.未结束)
                {
                    return 合并终局(Phase0扫描);
                }
                return Phase0扫描 with
                {
                    状态 = 战斗控制器.完成普通Phase0前置(当前),
                };
            }

            switch (当前.战场.总循环继续点.Value)
            {
                case 战场总循环继续点.Phase1阶段S:
                case 战场总循环继续点.Phase2阶段S:
                {
                    if (当前.战场.战场回合阶段S is null)
                    {
                        if (本次输入 is not null)
                        {
                            throw new InvalidOperationException("尚未发布的自动阶段S不能消费输入。");
                        }
                        当前 = 战斗控制器.发布自动阶段S(当前);
                    }
                    var 扫描 = S派发器.推进回合阶段S(当前, 本次输入);
                    本次输入 = null;
                    if (应立即返回(扫描))
                    {
                        return 扫描;
                    }
                    当前 = 扫描.状态;
                    if (当前.战场.结果 != 战斗结果.未结束)
                    {
                        return 合并终局(扫描);
                    }
                    当前 = 战斗控制器.完成自动阶段S(当前);
                    continue;
                }
                case 战场总循环继续点.Phase1自动调度:
                case 战场总循环继续点.Phase2自动调度:
                    if (本次输入 is not null)
                    {
                        throw new InvalidOperationException("自动调度边界不能消费剧本输入。");
                    }
                    if (!当前.战场.敌方行动调度.已生成)
                    {
                        当前 = 战斗控制器.建立自动区调度(当前);
                    }
                    当前 = 战斗控制器.执行下一名敌方行动(当前);
                    if (当前.战场.动作收尾 is not null)
                    {
                        return 新建场景结束(当前);
                    }
                    continue;
                case 战场总循环继续点.Phase2前置:
                    当前 = 战斗控制器.执行Phase2前置(当前);
                    continue;
                case 战场总循环继续点.Phase2阶段效果:
                    当前 = 战斗控制器.执行Phase2阶段效果(当前);
                    continue;
                case 战场总循环继续点.Phase2完成:
                    当前 = 战斗控制器.完成Phase2并进入下一Phase0(当前);
                    if (当前.战场.结果 != 战斗结果.未结束)
                    {
                        return 新建场景结束(当前);
                    }
                    // 天气rand(8)和回合提交已经完成；下一phase0的S/概率表尚未开始。
                    // 这是可保存语义屏障，不能在同一次公开推进里继续消费200次概率表。
                    return 新建场景结束(当前);
                default:
                    throw new InvalidOperationException(
                        $"未知战场总循环继续点：{当前.战场.总循环继续点}。" );
            }
        }

        throw new InvalidOperationException("回合总循环单次推进超过128个无等待原子步骤。");
    }

    private static bool 应立即返回(剧本推进结果 结果) =>
        结果.类型 is 剧本推进结果类型.等待
            or 剧本推进结果类型.错误
            or 剧本推进结果类型.请求切换剧本
        || 结果.状态.战场.战场回合阶段S is not null;

    private 剧本推进结果 合并终局(剧本推进结果 扫描)
    {
        var 终局 = S派发器.完成无动作回合阶段S终局(扫描.状态);
        return 扫描 with
        {
            状态 = 终局.状态,
            类型 = 终局.类型,
            等待 = 终局.等待,
            跟踪 = 扫描.跟踪.Concat(终局.跟踪).ToArray(),
        };
    }

    private static 剧本推进结果 新建场景结束(游戏状态 状态) =>
        new(状态, 剧本推进结果类型.场景结束, null, []);

    private static bool 是明确战前建立边界(游戏状态 状态) =>
        状态.战场.原版回合阶段 == 0
        && 状态.战场.战场回合阶段S is null
        && 状态.战场.动作收尾 is null
        && !状态.战场.事件扫描中
        && 状态.战场.事件扫描下一段 == 1
        && 状态.战场.回合 == 0
        && 状态.战场.结果 == 战斗结果.未结束
        && string.Equals(状态.战场.阶段, "战场展示完成", StringComparison.Ordinal)
        && 状态.战场.单位.Count > 0;

    private static bool 是稳定Phase0玩家边界(游戏状态 状态) =>
        状态.战场.原版回合阶段 == 0
        && 状态.战场.战场回合阶段S is null
        && 状态.战场.动作收尾 is null
        && !状态.战场.事件扫描中
        && 状态.战场.事件扫描下一段 == 1
        && 状态.战场.回合 >= 1
        && 状态.战场.结果 == 战斗结果.未结束
        && string.Equals(状态.战场.阶段, "等待玩家选择", StringComparison.Ordinal);
}
