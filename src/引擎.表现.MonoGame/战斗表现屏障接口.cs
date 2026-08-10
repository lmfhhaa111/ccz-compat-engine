using 引擎.核心.状态;
using 引擎.剧本;

namespace 引擎.表现.MonoGame;

internal enum 战斗表现消费队列类型
{
    雷具,
    普通,
}

internal enum 战斗表现屏障完成状态
{
    已完成,
    仍等待,
}

internal enum 战斗表现批次提交方式
{
    已播放,
    明确快跳,
}

/// <summary>
/// 宿主诊断接缝的三种模式。该值不进入存档，也不参与战斗规则。
/// </summary>
internal enum 战斗表现宿主模式
{
    完整,
    快速,
    无画面,
}

/// <summary>
/// 完整、快速和无画面宿主共用的非序列化原子步诊断。
/// 步前/步后状态始终是可保存规则真相，不是播放中显示投影。
/// </summary>
internal sealed record 战斗表现宿主原子步结果(
    战斗表现宿主模式 模式,
    游戏状态 步前可保存规则状态,
    游戏状态? 步后可保存规则状态,
    剧本推进结果? 剧本结果,
    bool 本次消费任意表现批次,
    战斗表现消费轨迹项? 本次P1轨迹,
    bool 必须结束当前宿主原子步,
    bool 宿主状态已释放,
    bool 是正式读档接管帧);

/// <summary>
/// 一次表现批次的非序列化诊断。它只描述已经由正式消费者提交的批次，
/// 不进入<see cref="游戏状态"/>，也不能代替BarrierRef或FIFO成为规则真相。
/// </summary>
internal sealed record 战斗表现消费轨迹项(
    战斗表现消费队列类型 队列,
    战斗表现批次类型? 普通批次类型,
    战斗表现批次提交方式 提交方式,
    IReadOnlyList<离场表现事件完整身份> Barrier身份,
    IReadOnlyList<long> 事件序号,
    int 消费前雷具事件数,
    int 消费前普通事件数,
    int 消费后雷具事件数,
    int 消费后普通事件数);

/// <summary>
/// 完整、快速和无画面宿主共用的单步表现结果。一次调用最多提交一个雷具
/// 或普通批次；只要提交过批次，宿主就必须结束当前原子步。
/// </summary>
internal sealed record 战斗表现屏障步骤结果(
    游戏状态 可保存规则状态,
    战斗表现屏障完成状态 完成状态,
    战斗表现消费队列类型? 当前等待队列,
    战斗表现消费轨迹项? 本次消费批次,
    bool 必须结束当前宿主原子步,
    bool 允许上层继续规则,
    剧本推进结果? 剧本结果);

/// <summary>
/// MonoGame表现宿主的统一完成/快跳接口。它只消费表现批次或把正式
/// Barrier回执交给S派发器，不调用回合协调器或战斗控制器。
/// </summary>
internal static class 战斗表现屏障接口
{
    public static 游戏状态 取得可保存规则状态(
        游戏状态 当前状态,
        游戏状态? 战斗表现规则真相,
        游戏状态? 雷具表现规则真相) =>
        离场表现屏障消费器.取得可保存规则状态(
            当前状态,
            战斗表现规则真相,
            雷具表现规则真相);

    public static 战斗表现屏障步骤结果 观察(游戏状态 状态)
    {
        ArgumentNullException.ThrowIfNull(状态);
        return 建立结果(状态, null, null);
    }

    public static 战斗表现屏障步骤结果 明确快跳一步(
        S战场事件派发器 派发器,
        游戏状态 状态)
    {
        ArgumentNullException.ThrowIfNull(派发器);
        ArgumentNullException.ThrowIfNull(状态);
        if (状态.战场.雷具表现事件.Count > 0)
        {
            var 已消费 = 状态 with
            {
                战场 = 状态.战场 with { 雷具表现事件 = [] },
            };
            return 建立结果(
                已消费,
                new 战斗表现消费轨迹项(
                    战斗表现消费队列类型.雷具,
                    null,
                    战斗表现批次提交方式.明确快跳,
                    [],
                    状态.战场.雷具表现事件.Select(项 => 项?.序号 ?? -1).ToArray(),
                    状态.战场.雷具表现事件.Count,
                    状态.战场.表现事件.Count,
                    已消费.战场.雷具表现事件.Count,
                    已消费.战场.表现事件.Count),
                null);
        }

        if (状态.战场.表现事件.Count == 0)
        {
            return 建立结果(状态, null, null);
        }

        var 快跳 = 战斗表现批次状态机.快跳一步(派发器, 状态);
        var 已消费普通事件数 = 快跳.类型 == 战斗表现批次类型.Barrier切片
            ? 状态.战场.离场表现屏障?.事件切片.Count ?? 0
            : 状态.战场.表现事件.Count - 快跳.状态.战场.表现事件.Count;
        return 建立结果(
            快跳.状态,
            new 战斗表现消费轨迹项(
                战斗表现消费队列类型.普通,
                快跳.类型,
                战斗表现批次提交方式.明确快跳,
                快跳.类型 == 战斗表现批次类型.Barrier切片
                    ? 建立Barrier身份表(状态)
                    : [],
                状态.战场.表现事件
                    .Take(Math.Max(0, 已消费普通事件数))
                    .Select(项 => 项.序号)
                    .ToArray(),
                状态.战场.雷具表现事件.Count,
                状态.战场.表现事件.Count,
                快跳.状态.战场.雷具表现事件.Count,
                快跳.状态.战场.表现事件.Count),
            快跳.剧本结果);
    }

    public static 战斗表现屏障步骤结果 完成已播放雷具批次(游戏状态 状态)
    {
        ArgumentNullException.ThrowIfNull(状态);
        if (状态.战场.雷具表现事件.Count == 0)
        {
            throw new InvalidOperationException("当前没有正在等待完成的雷具表现FIFO。 ");
        }

        var 已消费 = 状态 with
        {
            战场 = 状态.战场 with { 雷具表现事件 = [] },
        };
        return 建立结果(
            已消费,
            new 战斗表现消费轨迹项(
                战斗表现消费队列类型.雷具,
                null,
                战斗表现批次提交方式.已播放,
                [],
                状态.战场.雷具表现事件.Select(项 => 项?.序号 ?? -1).ToArray(),
                状态.战场.雷具表现事件.Count,
                状态.战场.表现事件.Count,
                已消费.战场.雷具表现事件.Count,
                已消费.战场.表现事件.Count),
            null);
    }

    public static 战斗表现屏障步骤结果 完成已播放普通批次(
        S战场事件派发器 派发器,
        战斗表现批次状态机 状态机,
        游戏状态 状态)
    {
        ArgumentNullException.ThrowIfNull(派发器);
        ArgumentNullException.ThrowIfNull(状态机);
        ArgumentNullException.ThrowIfNull(状态);
        var 完成 = 状态机.完成(派发器, 状态);
        var 已消费普通事件数 = 完成.类型 == 战斗表现批次类型.Barrier切片
            ? 状态.战场.离场表现屏障?.事件切片.Count ?? 0
            : 状态.战场.表现事件.Count - 完成.状态.战场.表现事件.Count;
        return 建立结果(
            完成.状态,
            new 战斗表现消费轨迹项(
                战斗表现消费队列类型.普通,
                完成.类型,
                战斗表现批次提交方式.已播放,
                完成.类型 == 战斗表现批次类型.Barrier切片
                    ? 建立Barrier身份表(状态)
                    : [],
                状态.战场.表现事件
                    .Take(Math.Max(0, 已消费普通事件数))
                    .Select(项 => 项.序号)
                    .ToArray(),
                状态.战场.雷具表现事件.Count,
                状态.战场.表现事件.Count,
                完成.状态.战场.雷具表现事件.Count,
                完成.状态.战场.表现事件.Count),
            完成.剧本结果);
    }

    private static 战斗表现屏障步骤结果 建立结果(
        游戏状态 状态,
        战斗表现消费轨迹项? 本次消费,
        剧本推进结果? 剧本结果)
    {
        var 当前等待 = 取得当前等待队列(状态);
        var 仍等待 = 当前等待 is not null || 状态.战场.离场表现屏障 is not null;
        return new 战斗表现屏障步骤结果(
            状态,
            仍等待 ? 战斗表现屏障完成状态.仍等待 : 战斗表现屏障完成状态.已完成,
            当前等待,
            本次消费,
            本次消费 is not null,
            !仍等待 && 剧本结果 is null,
            剧本结果);
    }

    private static 战斗表现消费队列类型? 取得当前等待队列(游戏状态 状态)
    {
        if (状态.战场.雷具表现事件.Count > 0)
        {
            return 战斗表现消费队列类型.雷具;
        }
        if (状态.战场.表现事件.Count > 0 || 状态.战场.离场表现屏障 is not null)
        {
            return 战斗表现消费队列类型.普通;
        }
        return null;
    }

    private static 离场表现事件完整身份[] 建立Barrier身份表(游戏状态 状态)
    {
        var 屏障 = 状态.战场.离场表现屏障
            ?? throw new InvalidOperationException("Barrier批次缺少持久屏障身份。 ");
        return 屏障.事件切片.Select(项 => new 离场表现事件完整身份(
            屏障.引用.生命周期ID,
            屏障.首次S完成令牌,
            屏障.引用.确认代次,
            项.来源记录号,
            项.本记录内事件序号)).ToArray();
    }
}
