using 引擎.核心.状态;
using 引擎.战斗;

namespace 引擎.剧本;

/// <summary>
/// 每个稳定战斗动作以后，按战中场景事件段总数执行有界多轮扫描。
/// 每轮都检查全部事件段并执行最后一个条件成立的段；该段完整结束后，
/// 下一轮会立刻重新扫描，所以正文中的撤退等状态变化能在同一动作内
/// 继续触发胜负事件。正文执行位置和下一轮编号都保存在游戏状态里，
/// 因此台词或选择中途保存后能从原段继续。
/// </summary>
public sealed class S战场事件派发器
{
    private readonly 第一阶段EEX解释器 解释器;
    private readonly 第一阶段功勋规则 功勋规则;

    public S战场事件派发器(第一阶段EEX解释器 解释器)
    {
        this.解释器 = 解释器 ?? throw new ArgumentNullException(nameof(解释器));
        功勋规则 = new 第一阶段功勋规则(解释器.取得模组包());
    }

    public 剧本推进结果 开始动作后扫描(游戏状态 状态)
    {
        ArgumentNullException.ThrowIfNull(状态);
        if (!状态.战场.进行中
            || 状态.剧本解释器.类别 != 剧本类别.S战场
            || 状态.剧本解释器.场景号 is not (1 or 2))
        {
            throw new InvalidOperationException("当前不是S战场动作后的事件扫描边界。");
        }

        if (状态.剧本解释器.正在执行 || 状态.战场.事件扫描中)
        {
            throw new InvalidOperationException("上一项战场剧情或事件扫描还没有结束。");
        }

        var 已开始 = 状态 with
        {
            战场 = 状态.战场 with
            {
                事件扫描中 = true,
                事件扫描下一段 = 1,
            },
            剧本解释器 = 状态.剧本解释器 with { 触发来源 = "稳定战斗动作完成" },
        };
        return 推进扫描(已开始, null);
    }

    public 剧本推进结果 继续(游戏状态 状态, 剧本输入 输入)
    {
        ArgumentNullException.ThrowIfNull(状态);
        ArgumentNullException.ThrowIfNull(输入);
        if (!状态.战场.事件扫描中)
        {
            throw new InvalidOperationException("当前没有正在执行的S战场事件扫描。");
        }

        return 推进扫描(状态, 输入);
    }

    private 剧本推进结果 推进扫描(游戏状态 初始状态, 剧本输入? 输入)
    {
        var 状态 = 初始状态;
        var 全部跟踪 = new List<剧本跟踪项>();
        if (状态.剧本解释器.正在执行)
        {
            var 当前段结果 = 解释器.推进(状态, 输入);
            全部跟踪.AddRange(当前段结果.跟踪);
            if (当前段结果.类型 is 剧本推进结果类型.等待
                or 剧本推进结果类型.错误
                or 剧本推进结果类型.请求切换剧本)
            {
                return 准备返回(当前段结果, 全部跟踪);
            }

            状态 = 当前段结果.状态;
        }
        else if (输入 is not null)
        {
            throw new InvalidOperationException("S战场事件当前没有等待输入。");
        }

        var 剧本 = 解释器.取得当前剧本(状态);
        var 战中场景 = 剧本.场景.Single(项 => 项.场景号 == 2);
        while (状态.战场.事件扫描下一段 <= 战中场景.段.Count)
        {
            int? 最后成立段 = null;
            foreach (var 段 in 战中场景.段)
            {
                var 条件 = 解释器.测试段条件(状态, 2, 段.段号);
                状态 = 条件.状态;
                全部跟踪.AddRange(条件.跟踪);
                if (条件.成立)
                {
                    最后成立段 = 段.段号;
                }
            }

            状态 = 状态 with
            {
                战场 = 状态.战场 with
                {
                    事件扫描下一段 = checked(状态.战场.事件扫描下一段 + 1),
                },
            };

            if (最后成立段 is not null)
            {
                状态 = 解释器.开始场景(
                    状态,
                    2,
                    最后成立段.Value,
                    状态.剧本解释器.触发来源);
                var 当前段结果 = 解释器.推进(状态);
                全部跟踪.AddRange(当前段结果.跟踪);
                if (当前段结果.类型 is 剧本推进结果类型.等待
                    or 剧本推进结果类型.错误
                    or 剧本推进结果类型.请求切换剧本)
                {
                    return 准备返回(当前段结果, 全部跟踪);
                }

                状态 = 当前段结果.状态;
            }
        }

        var 自动击倒 = 建立未处理击倒退场(状态);
        if (!ReferenceEquals(自动击倒, 状态))
        {
            // 战中事件拥有优先处理权。例如S00会先让林平之虚弱、说话，再用0x53撤退。
            // 只有完整扫描后仍留在场上的0HP单位，才进入普通死亡表现。
            var 等待死亡表现 = 清理扫描状态(自动击倒, false);
            return new 剧本推进结果(
                等待死亡表现,
                剧本推进结果类型.场景结束,
                null,
                全部跟踪);
        }

        if (状态.战场.结果 == 战斗结果.胜利)
        {
            // 原版0x44EBF9在战场记录仍然存在时发放剩余回合功勋。
            // 结算规则会保存战场实例标记，战后文字等待和读档续播不会重复发放。
            状态 = 功勋规则.结算胜利剩余回合功勋(状态);
            if (状态.剧本解释器.场景号 != 3)
            {
                状态 = 解释器.开始场景(
                    状态,
                    3,
                    1,
                    $"{状态.剧本解释器.剧本文件}胜利后场景");
                var 战后结果 = 解释器.推进(状态);
                全部跟踪.AddRange(战后结果.跟踪);
                if (战后结果.类型 is 剧本推进结果类型.等待
                    or 剧本推进结果类型.错误
                    or 剧本推进结果类型.请求切换剧本)
                {
                    return 准备返回(战后结果, 全部跟踪);
                }

                状态 = 战后结果.状态;
            }

            return 建立胜利后的R请求(状态, 全部跟踪);
        }

        var 完成 = 清理扫描状态(
            状态,
            状态.战场.结果 == 战斗结果.失败);
        return new 剧本推进结果(
            完成,
            剧本推进结果类型.场景结束,
            null,
            全部跟踪);
    }

    private static 剧本推进结果 准备返回(
        剧本推进结果 结果,
        IReadOnlyList<剧本跟踪项> 跟踪)
    {
        var 状态 = 结果.类型 == 剧本推进结果类型.请求切换剧本
            ? 清理扫描状态(结果.状态, true)
            : 结果.状态;
        return 结果 with { 状态 = 状态, 跟踪 = 跟踪 };
    }

    private 剧本推进结果 建立胜利后的R请求(
        游戏状态 状态,
        IReadOnlyList<剧本跟踪项> 跟踪)
    {
        var 文件名 = Path.GetFileNameWithoutExtension(状态.剧本解释器.剧本文件);
        if (!文件名.StartsWith("S_", StringComparison.OrdinalIgnoreCase)
            || !int.TryParse(文件名.AsSpan(2), out var 当前编号))
        {
            throw new InvalidDataException($"无法从战场剧本名换算后续R剧本：{文件名}");
        }

        int? 后续编号 = null;
        for (var 编号 = 当前编号 + 1; 编号 < 100; 编号 += 1)
        {
            if (解释器.包含剧本($"R_{编号:D2}.EEX"))
            {
                后续编号 = 编号;
                break;
            }
        }

        if (后续编号 is null)
        {
            var 最终状态 = 清理扫描状态(状态, true);
            return new 剧本推进结果(
                最终状态,
                剧本推进结果类型.场景结束,
                null,
                跟踪);
        }

        var 请求 = new 剧本请求(剧本类别.R剧情, 后续编号.Value);
        var 完成 = 清理扫描状态(状态, true) with
        {
            全局剧情 = 状态.全局剧情 with { 下一剧本 = 请求 },
            剧本解释器 = 状态.剧本解释器 with
            {
                正在执行 = false,
                下一剧本 = 请求,
            },
        };
        return new 剧本推进结果(
            完成,
            剧本推进结果类型.请求切换剧本,
            null,
            跟踪);
    }

    private static 游戏状态 清理扫描状态(游戏状态 状态, bool 清理战场) =>
        状态 with
        {
            战场 = 状态.战场 with
            {
                进行中 = 清理战场 ? false : 状态.战场.进行中,
                实例ID = 清理战场 ? null : 状态.战场.实例ID,
                单位 = 清理战场 ? [] : 状态.战场.单位,
                事件扫描中 = false,
                事件扫描下一段 = 1,
                阶段 = 清理战场 ? "战后剧本已经稳定完成" : 状态.战场.阶段,
            },
        };

    private 游戏状态 建立未处理击倒退场(游戏状态 状态)
    {
        var 待退场 = 状态.战场.单位
            .Where(项 => 项.显示在战场 && 项.HP <= 0)
            .OrderBy(项 => 项.记录号)
            .ToArray();
        if (待退场.Length == 0)
        {
            return 状态;
        }

        var 单位 = 状态.战场.单位.ToArray();
        var 事件 = 状态.战场.表现事件.ToList();
        foreach (var 前 in 待退场)
        {
            var 位置 = Array.FindIndex(单位, 项 => 项.记录号 == 前.记录号);
            var 后 = 前 with
            {
                在场 = false,
                原版活动类型 = 3,
                可以行动 = false,
                临时状态 = 前.临时状态
                    .Where(项 => 项.名称 != "离场方式")
                    .Append(new 命名整数状态("离场方式", 1))
                    .ToArray(),
            };
            单位[位置] = 后;
            单位 = 当前版本AI目标规则.清理离场目标引用(
                单位,
                后.记录号,
                解释器.取得剧本方针转运行方针());
            事件.Add(
                new 战斗表现事件状态(
                    事件.Count,
                    普通攻击表现类别.主动攻击,
                    0,
                    前,
                    前,
                    后,
                    true,
                    false,
                    0,
                    0,
                    0,
                    后.MP,
                    类型: 战斗表现事件类型.退场,
                    攻击者结算后: 后,
                    是死亡退场: true,
                    使用死亡退场表现: true,
                    战斗台词: 解释器.取得队伍人物撤退台词(状态, 前)));
        }

        return 状态 with
        {
            战场 = 状态.战场 with { 单位 = 单位, 表现事件 = 事件 },
        };
    }
}
