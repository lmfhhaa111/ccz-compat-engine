using 引擎.核心.状态;

namespace 引擎.剧本;

/// <summary>
/// 每个稳定战斗动作以后，先检查当前S剧本战中场景的全部事件段，
/// 再执行最后一个条件成立的段。正文执行位置保存在游戏状态里，
/// 因此台词或选择中途保存后能从原段继续。
/// </summary>
public sealed class S战场事件派发器
{
    private readonly 第一阶段EEX解释器 解释器;

    public S战场事件派发器(第一阶段EEX解释器 解释器)
    {
        this.解释器 = 解释器 ?? throw new ArgumentNullException(nameof(解释器));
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

        if (状态.战场.事件扫描下一段 == 1)
        {
            var 剧本 = 解释器.取得当前剧本(状态);
            var 战中场景 = 剧本.场景.Single(项 => 项.场景号 == 2);
            int? 最后成立段 = null;
            foreach (var 段 in 战中场景.段)
            {
                var 条件 = 解释器.测试段条件(状态, 2, 段.段号);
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
                    事件扫描下一段 = checked(战中场景.段.Count + 1),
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

        if (状态.战场.结果 == 战斗结果.胜利)
        {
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
}
