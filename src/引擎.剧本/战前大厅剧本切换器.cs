using 引擎.核心.状态;

namespace 引擎.剧本;

public sealed class 战前大厅剧本切换器
{
    private readonly 第一阶段EEX解释器 解释器;

    public 战前大厅剧本切换器(第一阶段EEX解释器 解释器)
    {
        this.解释器 = 解释器 ?? throw new ArgumentNullException(nameof(解释器));
    }

    public 剧本推进结果 确认出战(
        游戏状态 状态,
        IReadOnlyCollection<int> 玩家选择)
    {
        var 确认 = 当前版本战前大厅规则.确认出战(状态, 玩家选择);
        if (!确认.成功)
        {
            throw new InvalidOperationException(确认.说明);
        }

        var R编号 = 取得当前R编号(确认.状态);
        var 玩家切换场景 = 确认.状态.R剧情场景.自由事件场景号;
        if (玩家切换场景 <= 0)
        {
            throw new InvalidDataException("当前R剧情没有记录自由事件场景，不能执行玩家切换段。");
        }

        var 切换状态 = 解释器.开始场景(
            确认.状态,
            玩家切换场景,
            1,
            "玩家在战前大厅确认出战");
        var 结果 = 解释器.推进(切换状态);
        if (结果.类型 == 剧本推进结果类型.请求切换剧本)
        {
            return 结果;
        }
        if (结果.类型 == 剧本推进结果类型.错误)
        {
            return 结果;
        }
        if (结果.类型 != 剧本推进结果类型.场景结束)
        {
            throw new InvalidDataException($"玩家切换段没有稳定结束：{结果.类型}");
        }

        var 请求 = new 剧本请求(剧本类别.S战场, R编号);
        var 请求状态 = 结果.状态 with
        {
            全局剧情 = 结果.状态.全局剧情 with { 下一剧本 = 请求 },
            剧本解释器 = 结果.状态.剧本解释器 with
            {
                正在执行 = false,
                下一剧本 = 请求,
            },
        };
        return new 剧本推进结果(
            请求状态,
            剧本推进结果类型.请求切换剧本,
            null,
            结果.跟踪);
    }

    private static int 取得当前R编号(游戏状态 状态)
    {
        var 文件 = Path.GetFileNameWithoutExtension(状态.剧本解释器.剧本文件);
        if (!文件.StartsWith("R_", StringComparison.OrdinalIgnoreCase)
            || !int.TryParse(文件.AsSpan(2), out var 编号))
        {
            throw new InvalidOperationException($"当前不是R剧情，不能确认出战：{文件}");
        }
        return 编号;
    }
}
