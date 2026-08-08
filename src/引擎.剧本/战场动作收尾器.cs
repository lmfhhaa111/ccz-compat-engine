using 引擎.核心.状态;
using 引擎.战斗;

namespace 引擎.剧本;

/// <summary>
/// 原版0x45B5FE外层动作收尾的可保存阶段转换。扫描、零HP确认、二次行动
/// 和敌方重排各自只有一个显式入口；第二次扫描绝不回到零HP确认。
/// </summary>
public sealed class 战场动作收尾器
{
    private readonly 第一阶段EEX解释器 解释器;

    public 战场动作收尾器(第一阶段EEX解释器 解释器)
    {
        this.解释器 = 解释器 ?? throw new ArgumentNullException(nameof(解释器));
    }

    public static 战场S扫描开始结果 开始当前S事件扫描(游戏状态 状态)
    {
        ArgumentNullException.ThrowIfNull(状态);
        var 收尾 = 要求收尾(状态);
        if (收尾.阶段 is not (战场动作收尾阶段.首次S事件扫描
            or 战场动作收尾阶段.第二次S事件扫描))
        {
            throw new InvalidOperationException($"当前阶段{收尾.阶段}不是S事件扫描入口。");
        }

        if (状态.战场.事件扫描中)
        {
            return new 战场S扫描开始结果(状态, true);
        }

        if (!尝试取得当前扫描触发(状态, 收尾, out var 扫描触发))
        {
            return new 战场S扫描开始结果(跳过当前S事件扫描(状态), false);
        }

        return new 战场S扫描开始结果(
            状态 with
            {
                战场 = 状态.战场 with
                {
                    事件扫描中 = true,
                    事件扫描下一段 = 1,
                    动作收尾 = 收尾 with { 动作后触发 = 扫描触发 },
                },
                剧本解释器 = 状态.剧本解释器 with
                {
                    触发来源 = $"战场动作收尾:{收尾.入口}:{收尾.阶段}",
                },
            },
            true);
    }

    public static 游戏状态 完成一次S事件扫描(游戏状态 状态)
    {
        var 收尾 = 要求收尾(状态);
        var 下一阶段 = 收尾.阶段 switch
        {
            战场动作收尾阶段.首次S事件扫描 => 收尾.入口 switch
            {
                战场动作收尾入口.玩家最外层取消 => 战场动作收尾阶段.胜负与奖励,
                _ => 战场动作收尾阶段.确认零HP,
            },
            战场动作收尾阶段.第二次S事件扫描 => 收尾.入口 switch
            {
                战场动作收尾入口.敌方普通动作 => 战场动作收尾阶段.消费敌方重排,
                _ => 战场动作收尾阶段.胜负与奖励,
            },
            _ => throw new InvalidOperationException($"当前阶段{收尾.阶段}不能完成S事件扫描。"),
        };
        return 设置阶段并停止扫描(状态, 收尾, 下一阶段);
    }

    /// <summary>严格执行一次0x43BC2A等价扫描；本调用内不回头重扫。</summary>
    public 战场零HP确认结果 确认一次零HP(游戏状态 状态)
    {
        var 收尾 = 要求收尾(状态);
        if (收尾.阶段 != 战场动作收尾阶段.确认零HP)
        {
            throw new InvalidOperationException($"当前阶段{收尾.阶段}不能确认零HP。");
        }

        var 确认后 = 建立未处理击倒退场(状态);
        var 有离场 = !ReferenceEquals(确认后, 状态);
        var 下一阶段 = 有离场
            ? 战场动作收尾阶段.等待离场表现
            : 取得零HP确认后阶段(收尾.入口);
        return new 战场零HP确认结果(
            确认后 with
            {
                战场 = 确认后.战场 with
                {
                    事件扫描中 = false,
                    事件扫描下一段 = 1,
                    动作收尾 = 收尾 with { 阶段 = 下一阶段 },
                },
            },
            有离场);
    }

    public static 游戏状态 完成离场表现(游戏状态 状态)
    {
        var 收尾 = 要求收尾(状态);
        if (收尾.阶段 != 战场动作收尾阶段.等待离场表现)
        {
            throw new InvalidOperationException("当前没有等待继续的动作离场表现。");
        }

        return 状态 with
        {
            战场 = 状态.战场 with
            {
                事件扫描中 = false,
                事件扫描下一段 = 1,
                动作收尾 = 收尾 with { 阶段 = 取得零HP确认后阶段(收尾.入口) },
            },
        };
    }

    public static 游戏状态 设置阶段(游戏状态 状态, 战场动作收尾阶段 阶段)
    {
        var 收尾 = 要求收尾(状态);
        return 状态 with
        {
            战场 = 状态.战场 with
            {
                事件扫描中 = false,
                事件扫描下一段 = 1,
                动作收尾 = 收尾 with { 阶段 = 阶段 },
            },
        };
    }

    public static 游戏状态 清理(游戏状态 状态, bool 清理战场) =>
        状态 with
        {
            战场 = 状态.战场 with
            {
                进行中 = 清理战场 ? false : 状态.战场.进行中,
                实例ID = 清理战场 ? null : 状态.战场.实例ID,
                单位 = 清理战场 ? [] : 状态.战场.单位,
                原版地图占用表 = 清理战场 ? [] : 状态.战场.原版地图占用表,
                原版当前战场对象人物号 = 清理战场
                    ? null
                    : 状态.战场.原版当前战场对象人物号,
                事件扫描中 = false,
                事件扫描下一段 = 1,
                动作收尾 = null,
                旧版动作后触发 = null,
                阶段 = 清理战场 ? "战后剧本已经稳定完成" : 状态.战场.阶段,
            },
        };

    private static bool 尝试取得当前扫描触发(
        游戏状态 状态,
        战场动作收尾状态 收尾,
        out 战场动作后触发状态? 触发)
    {
        var 当前行动者 = 状态.战场.单位.FirstOrDefault(
            项 => 项.记录号 == unchecked((byte)收尾.主行动者记录号));
        if (当前行动者 is null || 当前行动者.原版活动类型 != 2)
        {
            触发 = null;
            return false;
        }

        if (收尾.入口 == 战场动作收尾入口.敌方普通动作
            && (当前行动者.原版行动状态位 & 0x02) == 0)
        {
            触发 = null;
            return false;
        }

        触发 = new 战场动作后触发状态(
            当前行动者.记录号,
            当前行动者.静态人物号,
            当前行动者.阵营,
            当前行动者.坐标);
        return true;
    }

    private static 游戏状态 跳过当前S事件扫描(游戏状态 状态)
    {
        var 收尾 = 要求收尾(状态);
        return 完成一次S事件扫描(状态 with
        {
            战场 = 状态.战场 with
            {
                事件扫描中 = false,
                事件扫描下一段 = 1,
                动作收尾 = 收尾,
            },
        });
    }

    private static 游戏状态 设置阶段并停止扫描(
        游戏状态 状态,
        战场动作收尾状态 收尾,
        战场动作收尾阶段 阶段) =>
        状态 with
        {
            战场 = 状态.战场 with
            {
                事件扫描中 = false,
                事件扫描下一段 = 1,
                动作收尾 = 收尾 with { 阶段 = 阶段 },
            },
        };

    private static 战场动作收尾阶段 取得零HP确认后阶段(战场动作收尾入口 入口) =>
        入口 switch
        {
            战场动作收尾入口.玩家动作完成 or 战场动作收尾入口.敌方普通动作
                => 战场动作收尾阶段.主行动者二次行动,
            战场动作收尾入口.特殊包装四零六五D九
                => 战场动作收尾阶段.胜负与奖励,
            _ => throw new InvalidOperationException($"入口{入口}不允许执行零HP确认。"),
        };

    private 游戏状态 建立未处理击倒退场(游戏状态 状态)
    {
        var 待退场 = 原版战场离场规则.取得零HP确认记录(状态.战场.单位);
        if (待退场.Count == 0)
        {
            return 状态;
        }

        var 结果 = new 原版战场离场结果(
            状态.队伍与人物,
            状态.战场.单位,
            状态.战场.表现事件,
            状态.战场.原版地图占用表,
            false);
        var (地图宽, 地图高) = 解释器.取得模组包()
            .取得战场地图尺寸(状态.战场.地图号);
        foreach (var 记录号 in 待退场)
        {
            var 前 = 结果.单位.First(项 => 项.记录号 == 记录号);
            var 当前结果 = 原版战场离场规则.执行(
                结果.队伍与人物,
                结果.单位,
                结果.表现事件,
                结果.地图占用表,
                地图宽,
                地图高,
                记录号,
                0,
                0,
                解释器.取得剧本方针转运行方针(),
                解释器.取得队伍人物撤退台词(状态, 前));
            结果 = 当前结果 with { 已执行 = 结果.已执行 || 当前结果.已执行 };
        }

        return 状态 with
        {
            队伍与人物 = 结果.队伍与人物,
            战场 = 状态.战场 with
            {
                单位 = 结果.单位,
                表现事件 = 结果.表现事件,
                原版地图占用表 = 结果.地图占用表,
            },
        };
    }

    private static 战场动作收尾状态 要求收尾(游戏状态 状态) =>
        状态.战场.动作收尾
        ?? throw new InvalidOperationException("当前没有待推进的战场动作收尾。");
}

public sealed record 战场S扫描开始结果(
    游戏状态 状态,
    bool 已开始扫描);

public sealed record 战场零HP确认结果(
    游戏状态 状态,
    bool 需要等待离场表现);
