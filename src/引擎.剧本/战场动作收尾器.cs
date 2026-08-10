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

    /// <summary>
    /// 为野球拳目标或施术者零HP后的0x4065D9建立唯一子生命周期。
    /// 它只发布直接0x44C601扫描所需的动作尾，不伪造45B5FE触发。
    /// </summary>
    public static 游戏状态 发布特殊包装四零六五D九(游戏状态 状态)
    {
        ArgumentNullException.ThrowIfNull(状态);
        if (!状态.战场.进行中)
        {
            throw new InvalidOperationException("特殊4065D9只能在进行中的战斗内启动。");
        }
        var 生产状态 = 要求合法特殊生产状态(状态);
        if (状态.战场.动作收尾 is not null)
        {
            throw new InvalidOperationException("特殊4065D9不能覆盖已有动作收尾子生命周期。");
        }
        if (状态.战场.离场表现屏障 is not null)
        {
            throw new InvalidOperationException("特殊4065D9不能跨过尚未消费的离场表现屏障。");
        }
        if (状态.战场.事件扫描中 || 状态.战场.事件扫描下一段 != 1)
        {
            throw new InvalidOperationException("特殊4065D9不能覆盖已有S事件扫描游标。");
        }
        if (状态.战场.战场回合阶段S is not null)
        {
            throw new InvalidOperationException("特殊4065D9不能嵌入回合宏观阶段S状态。");
        }

        var 生命周期ID = 状态.战场.下一动作生命周期序号;
        if (生命周期ID < 0 || 生命周期ID >= long.MaxValue - 1)
        {
            throw new InvalidOperationException("战场动作生命周期序号已经耗尽。");
        }
        var 收尾 = new 战场动作收尾状态(
            战场动作收尾入口.特殊包装四零六五D九,
            战场动作收尾阶段.首次S事件扫描,
            生产状态.施术者记录号,
            null,
            Array.AsReadOnly(Array.Empty<int>()),
            -1,
            null,
            false,
            false,
            false)
        {
            生命周期ID = 生命周期ID,
        };
        return 状态 with
        {
            战场 = 状态.战场 with
            {
                下一动作生命周期序号 = checked(生命周期ID + 1),
                动作收尾 = 收尾,
            },
        };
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

        if (收尾.入口 == 战场动作收尾入口.特殊包装四零六五D九)
        {
            要求合法特殊生产状态(状态);
            if (收尾.动作后触发 is not null)
            {
                throw new InvalidOperationException("特殊4065D9不得伪造或复用45B5FE触发快照。");
            }
            if (状态.战场.事件扫描中)
            {
                return new 战场S扫描开始结果(状态, true);
            }
            return new 战场S扫描开始结果(
                状态 with
                {
                    战场 = 状态.战场 with
                    {
                        事件扫描中 = true,
                        事件扫描下一段 = 1,
                        动作收尾 = 收尾,
                    },
                    剧本解释器 = 状态.剧本解释器 with
                    {
                        触发来源 = $"战场动作收尾:{收尾.入口}:{收尾.阶段}",
                    },
                },
                true);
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
        if (收尾.入口 == 战场动作收尾入口.特殊包装四零六五D九
            && 收尾.阶段 != 战场动作收尾阶段.首次S事件扫描)
        {
            throw new InvalidOperationException(
                $"特殊4065D9只允许完成首次S事件扫描，不能完成{收尾.阶段}。");
        }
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
        if (状态.战场.离场表现屏障 is not null)
        {
            throw new InvalidOperationException("零HP确认入口不能覆盖尚未消费的离场表现屏障。");
        }
        if (收尾.入口 == 战场动作收尾入口.特殊包装四零六五D九)
        {
            要求合法特殊生产状态(状态);
            if (收尾.动作后触发 is not null)
            {
                throw new InvalidOperationException("特殊4065D9不得携带45B5FE触发快照进入零HP确认。");
            }
        }

        var 批次 = 建立未处理击倒退场(状态);
        var 有离场 = 批次.正式离场记录号.Count > 0;
        var 是特殊包装 = 收尾.入口 == 战场动作收尾入口.特殊包装四零六五D九;
        var 下一动作收尾 = 有离场
            ? 收尾 with { 阶段 = 战场动作收尾阶段.等待离场表现 }
            : 是特殊包装
                ? null
                : 收尾 with { 阶段 = 取得零HP确认后阶段(收尾.入口) };
        战场离场表现屏障引用? BarrierRef = null;
        战场离场表现屏障状态? 屏障 = null;
        if (有离场)
        {
            BarrierRef = new 战场离场表现屏障引用(
                收尾.生命周期ID,
                战场离场表现屏障阶段.首次S后离场确认,
                1);
            // 每个生命周期只允许完成一次首次S后的确认，因此该生命周期的
            // 单调身份也是它自己的首次S完成令牌；令牌只在本屏障命名空间内使用。
            屏障 = new 战场离场表现屏障状态(
                BarrierRef,
                收尾.生命周期ID,
                批次.新事件切片);
        }

        var 确认后 = 批次.状态 with
        {
            战场 = 批次.状态.战场 with
            {
                事件扫描中 = false,
                事件扫描下一段 = 1,
                动作收尾 = 下一动作收尾,
                离场表现屏障 = 屏障,
            },
        };
        return new 战场零HP确认结果(
            确认后,
            批次.正式离场记录号,
            批次.新事件切片,
            有离场,
            BarrierRef,
            屏障);
    }

    /// <summary>
    /// state5在旧4065D9调用栈返回后的独立0x43BC2A后缀。候选存档已经是
    /// 唯一规则真相；这里只把批量离场规则写回候选单位、占用和队伍，
    /// 新产生的退场事件作为瞬态切片返回，绝不写入候选持久FIFO或Barrier。
    /// 恰好一次门禁和表现身份由宿主私有state5事务负责。
    /// </summary>
    public 战场State5零HP确认结果 确认State5交接零HP(游戏状态 候选状态)
    {
        ArgumentNullException.ThrowIfNull(候选状态);
        var 批次 = 建立未处理击倒退场(候选状态, 写入正式表现队列: false);
        return new 战场State5零HP确认结果(
            批次.状态,
            批次.正式离场记录号,
            批次.新事件切片);
    }

    public static 游戏状态 完成离场表现(游戏状态 状态)
    {
        var 收尾 = 要求收尾(状态);
        if (收尾.阶段 != 战场动作收尾阶段.等待离场表现)
        {
            throw new InvalidOperationException("当前没有等待继续的动作离场表现。");
        }
        if (状态.战场.离场表现屏障 is not null)
        {
            throw new InvalidOperationException("离场表现屏障尚未由显式确认入口消费。 ");
        }
        if (收尾.入口 == 战场动作收尾入口.特殊包装四零六五D九)
        {
            要求合法特殊生产状态(状态);
            if (收尾.动作后触发 is not null)
            {
                throw new InvalidOperationException("特殊4065D9不得携带45B5FE触发快照完成离场表现。");
            }
        }

        var 下一动作收尾 = 收尾.入口 == 战场动作收尾入口.特殊包装四零六五D九
            ? null
            : 收尾 with { 阶段 = 取得零HP确认后阶段(收尾.入口) };

        return 状态 with
        {
            战场 = 状态.战场 with
            {
                事件扫描中 = false,
                事件扫描下一段 = 1,
                动作收尾 = 下一动作收尾,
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
                天气 = 清理战场 ? 0 : 状态.战场.天气,
                天气序列位置 = 清理战场 ? 0 : 状态.战场.天气序列位置,
                原版回合阶段 = 清理战场 ? (byte)0 : 状态.战场.原版回合阶段,
                临时全局值 = 清理战场
                    ? 状态.战场.临时全局值
                        .Where(项 => 项.名称 != "天气类别")
                        .ToArray()
                    : 状态.战场.临时全局值,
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
            _ => throw new InvalidOperationException($"入口{入口}不允许执行零HP确认。"),
        };

    private static 野球拳续执行状态 要求合法特殊生产状态(游戏状态 状态)
    {
        var 生产状态 = 状态.战场.野球拳续执行状态
            ?? throw new InvalidOperationException("特殊4065D9缺少野球拳续执行生产状态。");
        if (生产状态.续点 is not (野球拳续执行点.目标后四零六五D九
            or 野球拳续执行点.施术者后四零六五D九))
        {
            throw new InvalidOperationException($"续点{生产状态.续点}不能启动特殊4065D9。");
        }
        return 生产状态;
    }

    private 战场零HP确认批次 建立未处理击倒退场(
        游戏状态 状态,
        bool 写入正式表现队列 = true)
    {
        var 待退场 = 原版战场离场规则.取得零HP确认记录(状态.战场.单位);
        if (待退场.Count == 0)
        {
            return new 战场零HP确认批次(
                状态,
                Array.AsReadOnly(Array.Empty<int>()),
                Array.AsReadOnly(Array.Empty<战场离场表现事件切片状态>()));
        }

        var 结果 = new 原版战场离场结果(
            状态.队伍与人物,
            状态.战场.单位,
            写入正式表现队列 ? 状态.战场.表现事件 : [],
            状态.战场.原版地图占用表,
            false);
        var 正式离场记录号 = new List<int>(待退场.Count);
        var 新事件切片 = new List<战场离场表现事件切片状态>(待退场.Count);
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
            if (!当前结果.已执行)
            {
                throw new InvalidOperationException($"零HP确认记录{记录号}没有完成正式离场规则写回。");
            }

            var 本记录新事件 = 当前结果.表现事件
                .Where(候选 => !结果.表现事件.Any(旧事件 => ReferenceEquals(旧事件, 候选)))
                .ToArray();
            if (本记录新事件.Length == 0
                || 本记录新事件.Any(事件 => 事件.类型 != 战斗表现事件类型.退场
                    || 事件.目标.记录号 != 记录号
                    || 事件.目标结算后.记录号 != 记录号))
            {
                throw new InvalidOperationException($"零HP确认记录{记录号}没有产生匹配来源的退场事件。");
            }

            正式离场记录号.Add(记录号);
            for (var i = 0; i < 本记录新事件.Length; i += 1)
            {
                新事件切片.Add(new 战场离场表现事件切片状态(
                    记录号,
                    i,
                    本记录新事件[i]));
            }
            结果 = 当前结果 with { 已执行 = 结果.已执行 || 当前结果.已执行 };
        }

        var 确认后 = 状态 with
        {
            队伍与人物 = 结果.队伍与人物,
            战场 = 状态.战场 with
            {
                单位 = 结果.单位,
                表现事件 = 写入正式表现队列
                    ? 结果.表现事件
                    : 状态.战场.表现事件,
                原版地图占用表 = 结果.地图占用表,
            },
        };
        var 冻结正式离场记录号 = Array.AsReadOnly(正式离场记录号.ToArray());
        var 冻结新事件切片 = Array.AsReadOnly(新事件切片.ToArray());
        return new 战场零HP确认批次(
            确认后,
            冻结正式离场记录号,
            冻结新事件切片);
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
    IReadOnlyList<int> 正式离场记录号,
    IReadOnlyList<战场离场表现事件切片状态> 新事件切片,
    bool 需要等待离场表现,
    战场离场表现屏障引用? BarrierRef,
    战场离场表现屏障状态? 屏障);

public sealed record 战场State5零HP确认结果(
    游戏状态 状态,
    IReadOnlyList<int> 正式离场记录号,
    IReadOnlyList<战场离场表现事件切片状态> 瞬态事件切片);

internal sealed record 战场零HP确认批次(
    游戏状态 状态,
    IReadOnlyList<int> 正式离场记录号,
    IReadOnlyList<战场离场表现事件切片状态> 新事件切片);
