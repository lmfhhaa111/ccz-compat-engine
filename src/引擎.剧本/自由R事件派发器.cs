using 引擎.核心.状态;

namespace 引擎.剧本;

/// <summary>
/// 把一次自由R输入交给当前R剧本的全部事件段做条件检查，
/// 然后只执行最后一个成立的段。正文位置属于游戏状态，
/// 因此对话、选择或移动中途保存后可以从原处继续。
/// </summary>
public sealed class 自由R事件派发器
{
    private readonly 第一阶段EEX解释器 解释器;

    public 自由R事件派发器(第一阶段EEX解释器 解释器)
    {
        this.解释器 = 解释器 ?? throw new ArgumentNullException(nameof(解释器));
    }

    public 剧本推进结果 开始刷新(游戏状态 状态) =>
        开始扫描(状态, null, "自由R状态刷新");

    public 剧本推进结果 开始点击(游戏状态 状态, int 人物号)
    {
        var 对象 = 状态.R剧情场景.对象.FirstOrDefault(
            项 => 项.静态人物号 == 人物号 && 项.可见 && 项.可点击);
        if (对象 is null)
        {
            var 可点击 = string.Join(
                ",",
                状态.R剧情场景.对象
                    .Where(项 => 项.可见 && 项.可点击)
                    .Select(项 => 项.静态人物号)
                    .Order());
            throw new InvalidOperationException(
                $"当前场景“{状态.R剧情场景.场所名}”没有可点击的人物或地点{人物号}。"
                + $"当前可点击对象：{可点击}。");
        }

        return 开始扫描(状态, 人物号, $"自由R点击人物或地点{人物号}");
    }

    public 剧本推进结果 继续(游戏状态 状态, 剧本输入 输入)
    {
        ArgumentNullException.ThrowIfNull(状态);
        ArgumentNullException.ThrowIfNull(输入);
        if (!状态.R剧情场景.事件扫描中)
        {
            throw new InvalidOperationException("当前没有正在执行的自由R事件扫描。");
        }

        return 推进扫描(状态, 输入);
    }

    private 剧本推进结果 开始扫描(
        游戏状态 状态,
        int? 点击人物号,
        string 触发来源)
    {
        ArgumentNullException.ThrowIfNull(状态);
        if (状态.剧本解释器.类别 != 剧本类别.R剧情
            || !状态.R剧情场景.自由R取得控制权)
        {
            throw new InvalidOperationException("当前不是自由活动状态，不能派发R事件。");
        }

        if (状态.剧本解释器.正在执行 || 状态.R剧情场景.事件扫描中)
        {
            throw new InvalidOperationException("上一项剧情或自由R事件还没有执行完。");
        }

        var 已开始 = 状态 with
        {
            R剧情场景 = 状态.R剧情场景 with
            {
                事件扫描中 = true,
                事件扫描下一段 = 1,
            },
            界面与输入 = 状态.界面与输入 with
            {
                当前目标人物号 = 点击人物号,
                输入代次 = checked(状态.界面与输入.输入代次 + 1),
            },
            剧本解释器 = 状态.剧本解释器 with { 触发来源 = 触发来源 },
        };
        return 推进扫描(已开始, null);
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
                or 剧本推进结果类型.错误)
            {
                return 当前段结果 with { 跟踪 = 全部跟踪 };
            }

            if (当前段结果.类型 == 剧本推进结果类型.请求切换剧本)
            {
                return 结束扫描(当前段结果, 全部跟踪);
            }

            状态 = 当前段结果.状态;
        }
        else if (输入 is not null)
        {
            throw new InvalidOperationException("自由R事件当前没有等待输入。");
        }

        if (状态.R剧情场景.事件扫描下一段 == 1)
        {
            var R剧本 = 解释器.取得当前剧本(状态);
            var 事件场景号 = 状态.R剧情场景.自由事件场景号;
            if (事件场景号 <= 0)
            {
                throw new InvalidDataException("自由R已经取得控制权，但没有记录对应的事件场景。");
            }
            var 自由R场景 = R剧本.场景.Single(
                项 => 项.场景号 == 事件场景号);
            int? 最后成立段 = null;
            foreach (var 段 in 自由R场景.段)
            {
                var 条件 = 解释器.测试段条件(状态, 事件场景号, 段.段号);
                状态 = 条件.状态;
                全部跟踪.AddRange(条件.跟踪);
                if (条件.成立)
                {
                    最后成立段 = 段.段号;
                }
            }

            状态 = 状态 with
            {
                R剧情场景 = 状态.R剧情场景 with
                {
                    事件扫描下一段 = checked(自由R场景.段.Count + 1),
                },
            };

            if (最后成立段 is not null)
            {
                状态 = 解释器.开始场景(
                    状态,
                    事件场景号,
                    最后成立段.Value,
                    状态.剧本解释器.触发来源);
                var 当前段结果 = 解释器.推进(状态);
                全部跟踪.AddRange(当前段结果.跟踪);
                if (当前段结果.类型 is 剧本推进结果类型.等待
                    or 剧本推进结果类型.错误)
                {
                    return 当前段结果 with { 跟踪 = 全部跟踪 };
                }

                if (当前段结果.类型 == 剧本推进结果类型.请求切换剧本)
                {
                    return 结束扫描(当前段结果, 全部跟踪);
                }

                状态 = 当前段结果.状态;
            }
        }

        var 完成状态 = 清理扫描状态(状态);
        return new(
            完成状态,
            剧本推进结果类型.场景结束,
            null,
            全部跟踪);
    }

    private 剧本推进结果 结束扫描(
        剧本推进结果 结果,
        IReadOnlyList<剧本跟踪项> 跟踪) =>
        结果 with
        {
            状态 = 清理扫描状态(结果.状态),
            跟踪 = 跟踪,
        };

    private 游戏状态 清理扫描状态(游戏状态 状态)
    {
        var 已清理 = 状态 with
        {
            R剧情场景 = 状态.R剧情场景 with
            {
                事件扫描中 = false,
                事件扫描下一段 = 1,
            },
            界面与输入 = 状态.界面与输入 with { 当前目标人物号 = null },
        };
        return 解释器.刷新R人物对话状态(已清理);
    }
}
