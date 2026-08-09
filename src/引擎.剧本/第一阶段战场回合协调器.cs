using 引擎.核心.状态;
using 引擎.战斗;

namespace 引擎.剧本;

/// <summary>
/// 普通首回合phase0的唯一编排入口：先由战斗层发布待S状态，再由
/// 剧本层推进S；S完成且战场仍未终局时才调用战斗层窄消费者。
/// </summary>
public sealed class 第一阶段战场回合协调器
{
    private readonly 第一阶段战斗控制器 战斗控制器;
    private readonly S战场事件派发器 S派发器;

    public 第一阶段战场回合协调器(第一阶段EEX解释器 解释器)
    {
        ArgumentNullException.ThrowIfNull(解释器);
        战斗控制器 = new 第一阶段战斗控制器(解释器.取得模组包());
        S派发器 = new S战场事件派发器(解释器);
    }

    /// <summary>
    /// 建立或继续phase0的S扫描。剧本等待、错误和切换结果不在协调器内
    /// 改写；只有扫描完成且没有终局时才进入阶段效果消费者。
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

        var 当前 = 状态;
        if (当前.战场.战场回合阶段S?.阶段 == 战场回合阶段S阶段.终局续播)
        {
            return S派发器.继续无动作回合阶段S终局(当前, 输入);
        }

        if (当前.战场.战场回合阶段S is null)
        {
            if (输入 is not null)
            {
                throw new InvalidOperationException("建立phase0时不能预先消费剧本输入。");
            }

            if (是明确战前建立边界(当前))
            {
                当前 = 战斗控制器.建立战斗(当前);
            }
            else if (是稳定Phase0玩家边界(当前))
            {
                // 阶段S已经消费完并进入玩家边界。协调器是首回合入口，
                // 连续调用只能返回现状，不能再次生产者重置概率表/游标。
                return new 剧本推进结果(
                    当前,
                    剧本推进结果类型.场景结束,
                    null,
                    []);
            }
            else
            {
                throw new InvalidOperationException(
                    "当前没有待扫描阶段S，也不是明确的战前建立边界；拒绝重复建立战斗。");
            }
        }

        var 扫描结果 = S派发器.推进回合阶段S(当前, 输入);
        if (扫描结果.类型 is 剧本推进结果类型.等待
            or 剧本推进结果类型.错误
            or 剧本推进结果类型.请求切换剧本)
        {
            return 扫描结果;
        }

        var 扫描后 = 扫描结果.状态;
        if (扫描后.战场.战场回合阶段S is not null)
        {
            return 扫描结果;
        }

        if (扫描后.战场.结果 != 战斗结果.未结束)
        {
            var 终局 = S派发器.完成无动作回合阶段S终局(扫描后);
            return 扫描结果 with
            {
                状态 = 终局.状态,
                类型 = 终局.类型,
                等待 = 终局.等待,
                跟踪 = 扫描结果.跟踪.Concat(终局.跟踪).ToArray(),
            };
        }

        var 完成 = 战斗控制器.完成普通Phase0前置(扫描后);
        return 扫描结果 with { 状态 = 完成 };
    }

    private static bool 是明确战前建立边界(游戏状态 状态) =>
        状态.战场.原版回合阶段 == 0
        && 状态.战场.战场回合阶段S is null
        && 状态.战场.动作收尾 is null
        && !状态.战场.事件扫描中
        && 状态.战场.事件扫描下一段 == 1
        && 状态.战场.回合 == 0
        && string.Equals(状态.战场.阶段, "战前剧本", StringComparison.Ordinal)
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
