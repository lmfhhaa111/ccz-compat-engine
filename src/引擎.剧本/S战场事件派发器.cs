using 引擎.核心.状态;
using 引擎.数据.模组包;
using 引擎.战斗;

namespace 引擎.剧本;

/// <summary>按可保存入口和阶段推进原版动作后S扫描、离场、二次行动与调度。</summary>
public sealed class S战场事件派发器
{
    private readonly 第一阶段EEX解释器 解释器;
    private readonly 第一阶段功勋规则 功勋规则;
    private readonly 战场动作收尾器 动作收尾器;

    public S战场事件派发器(第一阶段EEX解释器 解释器)
    {
        this.解释器 = 解释器 ?? throw new ArgumentNullException(nameof(解释器));
        功勋规则 = new 第一阶段功勋规则(解释器.取得模组包());
        动作收尾器 = new 战场动作收尾器(解释器);
    }

    /// <summary>
    /// 唯一正式推进入口。控制器先把入口和恢复点发布到战场.动作收尾；
    /// 本方法只消费该状态。返回轨迹与计数只描述本次调用实际完成的阶段，
    /// 规则恢复仍以游戏状态为唯一真相。
    /// </summary>
    public 战场动作收尾公开推进结果 推进动作收尾(
        游戏状态 状态,
        剧本输入? 输入 = null)
    {
        ArgumentNullException.ThrowIfNull(状态);
        if (!状态.战场.进行中
            || 状态.剧本解释器.类别 != 剧本类别.S战场
            || 状态.剧本解释器.场景号 is not (1 or 2))
        {
            throw new InvalidOperationException("当前不是S战场动作收尾边界。");
        }
        if (状态.战场.动作收尾 is not { } 初始收尾)
        {
            throw new InvalidOperationException("战斗控制器尚未发布可保存的动作收尾请求。");
        }
        if (初始收尾.入口 == 战场动作收尾入口.特殊包装四零六五D九
            && 初始收尾.阶段 is not (战场动作收尾阶段.首次S事件扫描
                or 战场动作收尾阶段.确认零HP
                or 战场动作收尾阶段.等待离场表现))
        {
            throw new InvalidOperationException(
                $"特殊4065D9不能进入普通动作后缀阶段{初始收尾.阶段}。");
        }

        var 轨迹 = new List<战场动作收尾阶段>();
        var S扫描次数 = 0;
        var 零HP确认次数 = 0;
        var 本次输入 = 输入;
        while (状态.战场.动作收尾 is { } 收尾)
        {
            if (轨迹.Count == 0 || 轨迹[^1] != 收尾.阶段)
            {
                轨迹.Add(收尾.阶段);
            }

            switch (收尾.阶段)
            {
                case 战场动作收尾阶段.首次S事件扫描:
                case 战场动作收尾阶段.第二次S事件扫描:
                {
                    var 开始 = 战场动作收尾器.开始当前S事件扫描(状态);
                    状态 = 开始.状态;
                    if (!开始.已开始扫描)
                    {
                        if (本次输入 is not null)
                        {
                            throw new InvalidOperationException("跳过的S事件扫描不能消费剧本输入。");
                        }
                        continue;
                    }

                    var 扫描结果 = 推进扫描(状态, 本次输入);
                    本次输入 = null;
                    状态 = 扫描结果.状态;
                    if (扫描结果.类型 is 剧本推进结果类型.等待
                        or 剧本推进结果类型.错误
                        or 剧本推进结果类型.请求切换剧本)
                    {
                        return 建立公开结果(
                            扫描结果,
                            轨迹,
                            S扫描次数,
                            零HP确认次数);
                    }

                    S扫描次数 += 1;
                    continue;
                }
                case 战场动作收尾阶段.确认零HP:
                {
                    if (本次输入 is not null)
                    {
                        throw new InvalidOperationException("零HP确认阶段不接受剧本输入。");
                    }
                    var 是野球拳特殊包装 = 收尾.入口
                        == 战场动作收尾入口.特殊包装四零六五D九;
                    var 确认输入 = 状态;
                    战场单位状态? 双亡施术者原值 = null;
                    if (是野球拳特殊包装
                        && 状态.战场.野球拳续执行状态 is
                        {
                            续点: 野球拳续执行点.目标后四零六五D九,
                        } 生产状态)
                    {
                        var 单位 = 状态.战场.单位.ToArray();
                        var 施术位置 = Array.FindIndex(
                            单位,
                            项 => 项.记录号 == 生产状态.施术者记录号);
                        if (施术位置 >= 0 && 单位[施术位置].HP == 0)
                        {
                            双亡施术者原值 = 单位[施术位置];
                            // 只在确认函数的同步调用栈内排除施术者。这个瞬时输入
                            // 从不返回、不保存；确认一返回就恢复原始HP0记录。
                            单位[施术位置] = 单位[施术位置] with { HP = 1 };
                            确认输入 = 状态 with
                            {
                                战场 = 状态.战场 with { 单位 = 单位 },
                            };
                        }
                    }
                    var 确认 = 动作收尾器.确认一次零HP(确认输入);
                    if (双亡施术者原值 is not null)
                    {
                        if (确认.正式离场记录号.Contains(双亡施术者原值.记录号))
                        {
                            throw new InvalidOperationException(
                                "目标后4065D9批量确认错误地消费了双亡施术者。");
                        }
                        var 单位 = 确认.状态.战场.单位.ToArray();
                        var 施术位置 = Array.FindIndex(
                            单位,
                            项 => 项.记录号 == 双亡施术者原值.记录号);
                        if (施术位置 < 0)
                        {
                            throw new InvalidOperationException(
                                "目标后4065D9返回前丢失了双亡施术者记录。");
                        }
                        单位[施术位置] = 双亡施术者原值;
                        确认 = 确认 with
                        {
                            状态 = 确认.状态 with
                            {
                                战场 = 确认.状态.战场 with { 单位 = 单位 },
                            },
                        };
                    }
                    状态 = 确认.状态;
                    零HP确认次数 += 1;
                    if (确认.需要等待离场表现)
                    {
                        return 建立公开结果(
                            new 剧本推进结果(状态, 剧本推进结果类型.场景结束, null, []),
                            轨迹,
                            S扫描次数,
                            零HP确认次数);
                    }
                    if (状态.战场.动作收尾 is null)
                    {
                        if (是野球拳特殊包装)
                        {
                            状态 = 建立当前战场控制器(状态)
                                .继续野球拳特殊包装完成(状态);
                            if (状态.战场.动作收尾 is
                                { 入口: not 战场动作收尾入口.特殊包装四零六五D九 })
                            {
                                return 建立公开结果(
                                    new 剧本推进结果(
                                        状态,
                                        剧本推进结果类型.场景结束,
                                        null,
                                        []),
                                    轨迹,
                                    S扫描次数,
                                    零HP确认次数);
                            }
                            if (状态.战场.动作收尾 is not null)
                            {
                                continue;
                            }
                        }
                        return 建立公开结果(
                            new 剧本推进结果(状态, 剧本推进结果类型.场景结束, null, []),
                            轨迹,
                            S扫描次数,
                            零HP确认次数);
                    }
                    continue;
                }
                case 战场动作收尾阶段.等待离场表现:
                    if (本次输入 is not null)
                    {
                        throw new InvalidOperationException("离场表现阶段不接受剧本输入。");
                    }
                    if (状态.战场.离场表现屏障 is null)
                    {
                        throw new InvalidOperationException("等待离场表现阶段缺少正式BarrierRef和事件切片。");
                    }
                    return 建立公开结果(
                        new 剧本推进结果(状态, 剧本推进结果类型.场景结束, null, []),
                        轨迹,
                        S扫描次数,
                        零HP确认次数);
                case 战场动作收尾阶段.主行动者二次行动:
                {
                    var 二次 = 建立当前战场控制器(状态)
                        .执行动作收尾二次行动(状态, 收尾.主行动者记录号);
                    状态 = 二次.状态;
                    var 当前 = 状态.战场.动作收尾! with
                    {
                        主行动者二次行动已触发 = 二次.已触发,
                    };
                    状态 = 状态 with
                    {
                        战场 = 状态.战场 with
                        {
                            动作收尾 = 当前 with
                            {
                                阶段 = 当前.协同倒序下一位置 >= 0
                                    ? 战场动作收尾阶段.协同参加者二次行动
                                    : 取得二次行动后阶段(状态, 当前),
                            },
                        },
                    };
                    continue;
                }
                case 战场动作收尾阶段.协同参加者二次行动:
                {
                    var 位置 = 收尾.协同倒序下一位置;
                    if (位置 < 0)
                    {
                        状态 = 战场动作收尾器.设置阶段(
                            状态,
                            取得二次行动后阶段(状态, 收尾));
                        continue;
                    }
                    var 记录号 = 收尾.协同参加记录号[位置];
                    状态 = 建立当前战场控制器(状态)
                        .执行动作收尾二次行动(状态, 记录号)
                        .状态;
                    var 当前 = 状态.战场.动作收尾!;
                    var 下一位置 = 位置 - 1;
                    状态 = 状态 with
                    {
                        战场 = 状态.战场 with
                        {
                            动作收尾 = 当前 with
                            {
                                协同倒序下一位置 = 下一位置,
                                阶段 = 下一位置 >= 0
                                    ? 战场动作收尾阶段.协同参加者二次行动
                                    : 取得二次行动后阶段(状态, 当前),
                            },
                        },
                    };
                    continue;
                }
                case 战场动作收尾阶段.消费敌方重排:
                    状态 = 建立当前战场控制器(状态)
                        .消费敌方动作收尾调度(状态);
                    状态 = 战场动作收尾器.设置阶段(
                        状态,
                        战场动作收尾阶段.胜负与奖励);
                    状态 = 状态 with
                    {
                        战场 = 状态.战场 with
                        {
                            动作收尾 = 状态.战场.动作收尾! with
                            {
                                后续调度已完成 = true,
                            },
                        },
                    };
                    continue;
                case 战场动作收尾阶段.胜负与奖励:
                {
                    if (!收尾.后续调度已完成)
                    {
                        if (收尾.入口 == 战场动作收尾入口.玩家动作完成)
                        {
                            状态 = 建立当前战场控制器(状态)
                                .完成玩家动作收尾调度(状态);
                        }
                        状态 = 状态 with
                        {
                            战场 = 状态.战场 with
                            {
                                动作收尾 = 状态.战场.动作收尾! with
                                {
                                    后续调度已完成 = true,
                                },
                            },
                        };
                    }

                    var 胜负结果 = 推进胜负与奖励(状态, 本次输入);
                    本次输入 = null;
                    if (胜负结果.状态.战场.动作收尾 is null
                        || 胜负结果.类型 is 剧本推进结果类型.等待
                            or 剧本推进结果类型.错误
                            or 剧本推进结果类型.请求切换剧本)
                    {
                        return 建立公开结果(
                            胜负结果,
                            轨迹,
                            S扫描次数,
                            零HP确认次数);
                    }

                    return 建立公开结果(
                        胜负结果,
                        轨迹,
                        S扫描次数,
                        零HP确认次数);
                }
                default:
                    throw new InvalidOperationException($"未知动作收尾阶段：{收尾.阶段}。");
            }
        }

        throw new InvalidOperationException("动作收尾在到达胜负与奖励阶段前意外消失。");
    }

    public 剧本推进结果 完成稳定战斗动作(游戏状态 状态) =>
        推进动作收尾(状态).剧本结果;

    /// <summary>
    /// 离场表现的唯一显式消费入口。调用方必须回传持久BarrierRef、明确的
    /// 播放/快跳决定和完整事件身份表；核对全部通过后才原子消费本批事件，
    /// 清除屏障并从其后的动作生命周期阶段推进一次。
    /// </summary>
    public 战场动作收尾公开推进结果 确认离场表现并推进(
        游戏状态 状态,
        战场离场表现屏障引用 BarrierRef,
        离场表现屏障确认方式 确认方式,
        IReadOnlyList<离场表现事件完整身份> 完整事件身份表)
    {
        ArgumentNullException.ThrowIfNull(状态);
        ArgumentNullException.ThrowIfNull(BarrierRef);
        ArgumentNullException.ThrowIfNull(完整事件身份表);
        if (!Enum.IsDefined(确认方式))
        {
            throw new ArgumentOutOfRangeException(nameof(确认方式));
        }

        var 收尾 = 状态.战场.动作收尾
            ?? throw new InvalidOperationException("当前没有等待确认的动作收尾。 ");
        if (收尾.阶段 != 战场动作收尾阶段.等待离场表现)
        {
            throw new InvalidOperationException("当前动作收尾不在离场表现屏障。 ");
        }
        var 屏障 = 状态.战场.离场表现屏障
            ?? throw new InvalidOperationException("当前动作收尾没有可消费的离场表现屏障。 ");
        if (屏障.引用 != BarrierRef)
        {
            throw new InvalidOperationException("离场表现BarrierRef错误或已经陈旧。 ");
        }
        if (屏障.引用.生命周期ID != 收尾.生命周期ID
            || 屏障.引用.阶段 != 战场离场表现屏障阶段.首次S后离场确认
            || 屏障.引用.确认代次 != 1)
        {
            throw new InvalidOperationException("离场表现屏障与当前动作生命周期或固定确认代次不一致。 ");
        }

        var 期望身份 = 屏障.事件切片.Select(项 => new 离场表现事件完整身份(
            屏障.引用.生命周期ID,
            屏障.首次S完成令牌,
            屏障.引用.确认代次,
            项.来源记录号,
            项.本记录内事件序号)).ToArray();
        if (完整事件身份表.Count != 期望身份.Length)
        {
            throw new InvalidOperationException("离场表现事件身份表不完整。 ");
        }
        for (var 索引 = 0; 索引 < 期望身份.Length; 索引 += 1)
        {
            if (完整事件身份表[索引] is null || 完整事件身份表[索引] != 期望身份[索引])
            {
                throw new InvalidOperationException($"离场表现事件身份表第{索引}项不匹配。 ");
            }
        }

        var 待删除位置 = new HashSet<int>();
        foreach (var 切片项 in 屏障.事件切片)
        {
            var 期望载荷 = 模组包Json.序列化(切片项.事件);
            var 匹配位置 = Enumerable.Range(0, 状态.战场.表现事件.Count)
                .Where(索引 => !待删除位置.Contains(索引)
                    && 模组包Json.序列化(状态.战场.表现事件[索引])
                        .AsSpan().SequenceEqual(期望载荷))
                .ToArray();
            if (匹配位置.Length != 1)
            {
                throw new InvalidOperationException(
                    $"来源记录{切片项.来源记录号}的离场表现事件在正式队列中不是唯一一项。 ");
            }
            待删除位置.Add(匹配位置[0]);
        }

        var 已消费屏障 = 状态 with
        {
            战场 = 状态.战场 with
            {
                表现事件 = 状态.战场.表现事件
                    .Where((_, 索引) => !待删除位置.Contains(索引))
                    .ToArray(),
                离场表现屏障 = null,
            },
        };
        var 已推进屏障 = 战场动作收尾器.完成离场表现(已消费屏障);
        if (已推进屏障.战场.动作收尾 is null)
        {
            if (收尾.入口 == 战场动作收尾入口.特殊包装四零六五D九)
            {
                已推进屏障 = 建立当前战场控制器(已推进屏障)
                    .继续野球拳特殊包装完成(已推进屏障);
                if (已推进屏障.战场.动作收尾 is
                    { 入口: not 战场动作收尾入口.特殊包装四零六五D九 })
                {
                    return 建立公开结果(
                        new 剧本推进结果(
                            已推进屏障,
                            剧本推进结果类型.场景结束,
                            null,
                            []),
                        [战场动作收尾阶段.等待离场表现],
                        0,
                        0);
                }
                if (已推进屏障.战场.动作收尾 is not null)
                {
                    return 推进动作收尾(已推进屏障);
                }
            }
            return 建立公开结果(
                new 剧本推进结果(
                    已推进屏障,
                    剧本推进结果类型.场景结束,
                    null,
                    []),
                [战场动作收尾阶段.等待离场表现],
                0,
                0);
        }
        return 推进动作收尾(已推进屏障);
    }

    /// <summary>
    /// 普通首回合的S扫描可能在没有动作收尾的情况下确定胜负。
    /// 扫描游标归一且阶段S标记已经清除后，沿用同一条胜负、功勋、战后
    /// 场景和R请求链，不能让协调器把终局误留在进行中状态。
    /// </summary>
    public 剧本推进结果 完成无动作回合阶段S终局(
        游戏状态 状态,
        剧本输入? 输入 = null)
    {
        ArgumentNullException.ThrowIfNull(状态);
        if (!状态.战场.进行中
            || 状态.战场.战场回合阶段S is not null
            || 状态.战场.动作收尾 is not null
            || 状态.战场.事件扫描中
            || 状态.战场.事件扫描下一段 != 1
            || 状态.战场.结果 == 战斗结果.未结束)
        {
            throw new InvalidOperationException(
                "当前不是已经完成S扫描的无动作终局边界。");
        }

        var 终局续播 = 状态 with
        {
            战场 = 状态.战场 with
            {
                战场回合阶段S = new 战场回合阶段S状态(战场回合阶段S阶段.终局续播),
            },
        };
        return 继续无动作回合阶段S终局(终局续播, 输入);
    }

    /// <summary>
    /// 继续已经进入战后场景的无动作终局。战后文字、选择和延时等待都
    /// 必须保留终局续播标记，直到既有胜负链建立R请求或清理战场。
    /// </summary>
    public 剧本推进结果 继续无动作回合阶段S终局(
        游戏状态 状态,
        剧本输入? 输入 = null)
    {
        ArgumentNullException.ThrowIfNull(状态);
        if (!状态.战场.进行中
            || 状态.战场.战场回合阶段S?.阶段 != 战场回合阶段S阶段.终局续播
            || 状态.战场.动作收尾 is not null
            || 状态.战场.事件扫描中
            || 状态.战场.事件扫描下一段 != 1
            || 状态.战场.结果 == 战斗结果.未结束)
        {
            throw new InvalidOperationException(
                "当前不是正在继续的无动作回合阶段S终局。");
        }

        var 结果 = 推进胜负与奖励(状态, 输入);
        return 结果.类型 == 剧本推进结果类型.请求切换剧本
            || !结果.状态.战场.进行中
            ? 结果 with
            {
                状态 = 结果.状态 with
                {
                    战场 = 结果.状态.战场 with { 战场回合阶段S = null },
                },
            }
            : 结果;
    }

    /// <summary>
    /// 推进普通回合phase0前置的独立S事件扫描。它不创建动作收尾，也不
    /// 伪造动作人物触发快照；阶段进度由战场回合阶段S状态和原有事件游标
    /// 共同保存，等待、错误和剧本切换原样返回给上层协调器。
    /// </summary>
    public 剧本推进结果 推进回合阶段S(
        游戏状态 状态,
        剧本输入? 输入 = null)
    {
        ArgumentNullException.ThrowIfNull(状态);
        if (!状态.战场.进行中
            || 状态.剧本解释器.类别 != 剧本类别.S战场
            || 状态.剧本解释器.场景号 is not (1 or 2))
        {
            throw new InvalidOperationException("当前不是S战场回合阶段S边界。");
        }
        if (状态.战场.动作收尾 is not null)
        {
            throw new InvalidOperationException("回合阶段S不能借用动作收尾状态。");
        }
        if (状态.战场.战场回合阶段S is null)
        {
            throw new InvalidOperationException("当前没有待推进的回合阶段S状态。");
        }

        switch (状态.战场.战场回合阶段S.阶段)
        {
            case 战场回合阶段S阶段.待扫描:
                if (状态.战场.事件扫描中
                    || 状态.战场.事件扫描下一段 != 1)
                {
                    throw new InvalidOperationException(
                        "回合阶段S待扫描状态要求事件扫描关闭且游标为1。");
                }
                if (状态.剧本解释器.正在执行
                    || 状态.剧本解释器.等待类型 != 剧本等待类型.无)
                {
                    throw new InvalidOperationException(
                        "回合阶段S待扫描状态要求EEX未执行且没有等待。");
                }
                if (输入 is not null)
                {
                    throw new InvalidOperationException("尚未开始的回合阶段S不能消费剧本输入。");
                }

                状态 = 状态 with
                {
                    战场 = 状态.战场 with
                    {
                        事件扫描中 = true,
                        事件扫描下一段 = 1,
                        战场回合阶段S = new 战场回合阶段S状态(战场回合阶段S阶段.扫描中),
                    },
                    剧本解释器 = 状态.剧本解释器 with
                    {
                        触发来源 = $"战场回合阶段S/phase{状态.战场.原版回合阶段}",
                    },
                };
                break;

            case 战场回合阶段S阶段.扫描中:
                if (!状态.战场.事件扫描中
                    || 状态.战场.事件扫描下一段 < 1)
                {
                    throw new InvalidOperationException(
                        "回合阶段S扫描中状态要求事件扫描开启且游标至少为1。");
                }
                if (状态.剧本解释器.等待类型 != 剧本等待类型.无
                    && !状态.剧本解释器.正在执行)
                {
                    throw new InvalidOperationException(
                        "回合阶段S的EEX等待必须保留正在执行状态。");
                }
                break;

            case 战场回合阶段S阶段.终局续播:
                throw new InvalidOperationException(
                    "终局续播必须由协调器继续既有胜负与奖励链，不能按事件扫描推进。");

            default:
                throw new InvalidOperationException(
                    $"未知回合阶段S状态：{状态.战场.战场回合阶段S.阶段}。");
        }

        var 结果 = 推进扫描核心(
            状态,
            输入,
            清除回合阶段S状态);
        return 结果.类型 == 剧本推进结果类型.请求切换剧本
            ? 结果 with
            {
                状态 = 清除回合阶段S状态(结果.状态),
            }
            : 结果;
    }

    private static 游戏状态 清除回合阶段S状态(游戏状态 状态)
    {
        var 阶段 = string.Equals(
            状态.战场.阶段,
            "等待回合阶段S",
            StringComparison.Ordinal)
            ? "阶段S扫描完成"
            : 状态.战场.阶段;
        return 状态 with
        {
            战场 = 状态.战场 with
            {
                事件扫描中 = false,
                事件扫描下一段 = 1,
                战场回合阶段S = null,
                阶段 = 阶段,
            },
        };
    }

    /// <summary>
    /// 野球拳目标或施术者零HP后的0x4065D9正式子执行器。它只做一次
    /// 0x44C601扫描和一次0x43BC2A确认，完成后交还既有生产者续点。
    /// </summary>
    public 战场动作收尾公开推进结果 开始特殊包装四零六五D九(游戏状态 状态)
    {
        var 已发布 = 战场动作收尾器.发布特殊包装四零六五D九(状态);
        return 推进动作收尾(已发布);
    }

    /// <summary>
    /// 成功读档已经把候选状态提交为规则真相以后，替旧4065D9调用栈完成
    /// 唯一必要后缀。它不发布动作尾，不进入普通胜负奖励，也不交还旧D19
    /// 生产者；0x08只作为宿主顶层重派标志返回，不写入游戏状态。
    /// </summary>
    public State5四零六五D九特殊后缀结果 执行State5四零六五D九特殊后缀(
        游戏状态 候选状态)
    {
        ArgumentNullException.ThrowIfNull(候选状态);
        var 确认 = 动作收尾器.确认State5交接零HP(候选状态);
        return new State5四零六五D九特殊后缀结果(
            确认.状态,
            确认.正式离场记录号,
            确认.瞬态事件切片,
            0x08);
    }

    private 第一阶段战斗控制器 建立当前战场控制器(游戏状态 状态) =>
        new(解释器.取得模组包(), 状态.战场.地图号);

    /// <summary>
    /// 历史兼容入口也必须停在离场表现屏障；它不能替调用方伪造快跳确认。
    /// </summary>
    public 剧本推进结果 开始动作后扫描(游戏状态 状态)
    {
        return 推进动作收尾(状态).剧本结果;
    }

    /// <summary>
    /// 自动离场表现已经播放或明确跳过以后，从可保存的核心屏障继续。
    /// 调用者不能自行重新开始一轮动作扫描。
    /// </summary>
    public 剧本推进结果 继续自动离场后的动作收尾(游戏状态 状态)
    {
        // 保留旧调用点的二进制/源码兼容，但它与普通推进一样只能停在屏障；
        // 真正确认必须改用带完整身份的显式入口。
        return 推进动作收尾(状态).剧本结果;
    }

    public 剧本推进结果 继续(游戏状态 状态, 剧本输入 输入)
    {
        ArgumentNullException.ThrowIfNull(状态);
        ArgumentNullException.ThrowIfNull(输入);
        if (状态.战场.动作收尾 is null)
        {
            throw new InvalidOperationException("当前没有正在执行的S战场动作收尾。");
        }

        return 推进动作收尾(状态, 输入).剧本结果;
    }

    private 剧本推进结果 推进扫描(游戏状态 初始状态, 剧本输入? 输入)
    {
        var 状态 = 初始状态;
        var 结果 = 推进扫描核心(
            状态,
            输入,
            扫描完成 => 战场动作收尾器.完成一次S事件扫描(扫描完成));
        return 结果;
    }

    private 剧本推进结果 推进扫描核心(
        游戏状态 初始状态,
        剧本输入? 输入,
        Func<游戏状态, 游戏状态> 完成扫描)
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

        状态 = 完成扫描(状态);
        return new 剧本推进结果(
            状态,
            剧本推进结果类型.场景结束,
            null,
            全部跟踪);
    }

    private 剧本推进结果 推进胜负与奖励(
        游戏状态 状态,
        剧本输入? 输入)
    {
        var 全部跟踪 = new List<剧本跟踪项>();
        if (状态.剧本解释器.正在执行)
        {
            var 继续结果 = 解释器.推进(状态, 输入);
            全部跟踪.AddRange(继续结果.跟踪);
            if (继续结果.类型 is 剧本推进结果类型.等待
                or 剧本推进结果类型.错误
                or 剧本推进结果类型.请求切换剧本)
            {
                return 准备返回(继续结果, 全部跟踪);
            }
            状态 = 继续结果.状态;
        }
        else if (输入 is not null)
        {
            throw new InvalidOperationException("胜负与奖励阶段当前没有等待剧本输入。");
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

    private static 战场动作收尾阶段 取得二次行动后阶段(
        游戏状态 状态,
        战场动作收尾状态 收尾)
    {
        if (收尾.入口 == 战场动作收尾入口.玩家动作完成)
        {
            return 状态.战场.结果 == 战斗结果.未结束
                ? 战场动作收尾阶段.第二次S事件扫描
                : 战场动作收尾阶段.胜负与奖励;
        }

        if (收尾.入口 == 战场动作收尾入口.敌方普通动作)
        {
            return 状态.战场.结果 == 战斗结果.未结束
                ? 战场动作收尾阶段.第二次S事件扫描
                : 战场动作收尾阶段.消费敌方重排;
        }

        throw new InvalidOperationException($"入口{收尾.入口}没有二次行动阶段。");
    }

    private static 战场动作收尾公开推进结果 建立公开结果(
        剧本推进结果 结果,
        IReadOnlyList<战场动作收尾阶段> 轨迹,
        int S扫描次数,
        int 零HP确认次数) =>
        new(结果, 轨迹.ToArray(), S扫描次数, 零HP确认次数);

    private 剧本推进结果 准备返回(
        剧本推进结果 结果,
        IReadOnlyList<剧本跟踪项> 跟踪)
    {
        if (结果.状态.战场.动作收尾?.入口
            == 战场动作收尾入口.特殊包装四零六五D九)
        {
            if (结果.类型 == 剧本推进结果类型.请求切换剧本)
            {
                throw new InvalidOperationException(
                    "特殊4065D9的S扫描不得直接建立普通剧本切换或奖励请求。");
            }
            return 结果 with { 跟踪 = 跟踪 };
        }

        // 0x49可以在事件段中部先确定胜利，后续战利品文字又会立即进入等待。
        // 因此不能只在整次扫描完成时结算；任何胜利后返回给玩家的边界
        // 都要先结算，战场实例标记保证后续续播不重复。
        var 还有待正式离场单位 = 原版战场离场规则
            .取得零HP确认记录(结果.状态.战场.单位)
            .Count > 0;
        var 已结算状态 = 结果.状态.战场 is { 进行中: true, 结果: 战斗结果.胜利 }
            && !还有待正式离场单位
            ? 功勋规则.结算胜利剩余回合功勋(结果.状态)
            : 结果.状态;
        var 状态 = 结果.类型 == 剧本推进结果类型.请求切换剧本
            ? 清理总循环(战场动作收尾器.清理(已结算状态, true))
            : 已结算状态;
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
            var 最终状态 = 清理总循环(战场动作收尾器.清理(状态, true));
            return new 剧本推进结果(
                最终状态,
                剧本推进结果类型.场景结束,
                null,
                跟踪);
        }

        var 请求 = new 剧本请求(剧本类别.R剧情, 后续编号.Value);
        var 完成 = 清理总循环(战场动作收尾器.清理(状态, true)) with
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

    private static 游戏状态 清理扫描状态(游戏状态 状态, bool 清理战场)
    {
        var 结果 = 战场动作收尾器.清理(状态, 清理战场);
        return 清理战场 ? 清理总循环(结果) : 结果;
    }

    private static 游戏状态 清理总循环(游戏状态 状态) =>
        状态 with
        {
            战场 = 状态.战场 with
            {
                总循环继续点 = null,
                战场回合阶段S = null,
                敌方行动调度 = 敌方行动调度状态.空,
            },
        };
}

public sealed record 战场动作收尾公开推进结果(
    剧本推进结果 剧本结果,
    IReadOnlyList<战场动作收尾阶段> 阶段轨迹,
    int 本次S事件扫描次数,
    int 本次零HP确认次数)
{
    public 游戏状态 状态 => 剧本结果.状态;
    public 剧本推进结果类型 类型 => 剧本结果.类型;
}

public sealed record State5四零六五D九特殊后缀结果(
    游戏状态 状态,
    IReadOnlyList<int> 正式离场记录号,
    IReadOnlyList<战场离场表现事件切片状态> 瞬态事件切片,
    byte 顶层重派标志);

public enum 离场表现屏障确认方式
{
    已播放,
    明确快跳,
}

/// <summary>一条离场表现事件在生命周期屏障内的完整持久身份。</summary>
public sealed record 离场表现事件完整身份(
    long 生命周期ID,
    long 首次S完成令牌,
    int 确认代次,
    int 来源记录号,
    int 本记录内事件序号);
