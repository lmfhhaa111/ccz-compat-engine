using 引擎.核心.模组;
using 引擎.核心.状态;
using 引擎.剧本;
using 引擎.战斗;
using 引擎.表现.MonoGame;

namespace 引擎.基础测试;

public sealed class 总循环产品保存边界真实模组测试
{
    [Fact]
    [Trait("类别", "真实模组")]
    public void 无画面单个宿主原子步在Phase2完成读回后只消费天气并停在Phase0阶段S前()
    {
        var 模组 = 打开格式二真实模组包();
        var 正式回读 = 建立正式Phase2完成回读(模组, "T01-A2单步");
        var 步前随机 = 正式回读.随机数;
        Assert.Equal(200, 步前随机.当前回合概率表.Length);

        using var 宿主 = 兼容引擎游戏.建立无画面正式回读宿主(
            模组,
            正式回读,
            out _);
        var 原子步 = 宿主.执行一次无画面宿主原子步();
        var 步后 = Assert.IsType<游戏状态>(原子步.步后可保存规则状态);

        Assert.False(原子步.宿主状态已释放);
        Assert.False(原子步.本次消费表现批次);
        Assert.True(原子步.必须结束当前宿主批次);
        Assert.Equal(剧本推进结果类型.场景结束, 原子步.剧本结果?.类型);
        Assert.Equal(正式回读.战场.回合 + 1, 步后.战场.回合);
        Assert.Equal((byte)0, 步后.战场.原版回合阶段);
        Assert.Equal("等待回合阶段S", 步后.战场.阶段);
        Assert.Null(步后.战场.总循环继续点);
        Assert.Equal(
            战场回合阶段S阶段.待扫描,
            Assert.IsType<战场回合阶段S状态>(步后.战场.战场回合阶段S).阶段);

        Assert天气单次随机诊断(步前随机, 步后.随机数);
    }

    [Fact]
    [Trait("类别", "真实模组")]
    public void 无画面单个宿主批次必须在首次Phase0阶段S边界停止()
    {
        var 模组 = 打开格式二真实模组包();
        var 正式回读 = 建立正式Phase2完成回读(模组, "T01-A2批次");

        using var 宿主 = 兼容引擎游戏.建立无画面正式回读宿主(
            模组,
            正式回读,
            out var 接管结果);
        var 接管后当前状态 = 宿主.取得无画面宿主当前可保存规则状态();
        Assert.True(
            游戏状态比较器.比较(接管后当前状态, 接管结果.状态).完全一致,
            "正式接管后当前游戏可保存状态必须与正式剧本结果状态一致。");
        Assert.True(
            游戏状态比较器.比较(正式回读, 接管结果.状态).完全一致,
            "无FIFO的Phase2完成读回不得在正式接管期间提前推进总循环。");
        var 批次 = 宿主.执行一次无画面自动验收宿主更新();
        Assert.True(批次.首次必须结束标志);
        Assert.Equal(1, 批次.首次必须结束步号);
        var 首次必须结束 = Assert.IsType<无画面宿主原子步结果>(批次.首次必须结束原子步);
        var 天气后 = Assert.IsType<游戏状态>(首次必须结束.步后可保存规则状态);
        Assert.True(首次必须结束.必须结束当前宿主批次);
        Assert天气单次随机诊断(正式回读.随机数, 天气后.随机数);
        Assert.Equal(221, 天气后.随机数.随机消耗序号);
        Assert.Equal((byte)0, 天气后.战场.原版回合阶段);
        Assert.Equal("等待回合阶段S", 天气后.战场.阶段);
        Assert.NotNull(天气后.战场.战场回合阶段S);

        var 最终 = 批次.步后可保存规则状态;
        var 诊断 = 建立批次红门诊断(批次, 天气后, 最终);
        Assert.True(
            批次.实际原子步数 == 1
            && !批次.宿主状态已释放
            && 最终 is not null
            && 游戏状态比较器.比较(天气后, 最终).完全一致,
            诊断);
    }

    [Theory]
    [InlineData("普通FIFO消费")]
    [InlineData("雷具FIFO消费")]
    [InlineData("PhaseS等待")]
    [Trait("类别", "真实模组")]
    public void 无画面宿主批次统一消费正式语义停止标志(string 场景)
    {
        var 模组 = 打开格式二真实模组包();
        var 起点 = 建立正式停止合同起点(模组, 场景);
        var 回读 = 存档回归工具.写出销毁并读回(
            起点,
            模组,
            $"T01-A-FIX-{场景}");
        Assert.True(
            游戏状态比较器.比较(起点, 回读).完全一致,
            $"{场景}正式起点写出销毁读回后必须与写前全状态一致。");
        if (场景 == "普通FIFO消费")
        {
            Assert.NotEmpty(回读.战场.表现事件);
            Assert.Empty(回读.战场.雷具表现事件);
        }
        else if (场景 == "雷具FIFO消费")
        {
            Assert.NotNull(回读.战场.动作收尾);
            Assert.Single(回读.战场.雷具表现事件);
            Assert.Empty(回读.战场.表现事件);
        }

        using var 宿主 = 兼容引擎游戏.建立无画面正式回读宿主(
            模组,
            回读,
            out var 接管结果);
        var 接管后 = 宿主.取得无画面宿主当前可保存规则状态();
        Assert.True(
            游戏状态比较器.比较(接管后, 接管结果.状态).完全一致,
            $"{场景}正式接管输出必须与当前游戏可保存状态一致。");

        if (场景 is "普通FIFO消费" or "雷具FIFO消费")
        {
            Assert.Equal(剧本推进结果类型.场景结束, 接管结果.类型);
            Assert.Empty(接管后.战场.表现事件);
            Assert.Empty(接管后.战场.雷具表现事件);
            return;
        }

        var 批次 = 宿主.执行一次无画面宿主批次();
        Assert.Equal(1, 批次.实际原子步数);
        Assert.True(批次.首次必须结束标志);
        Assert.Equal(1, 批次.首次必须结束步号);
        Assert.False(批次.宿主状态已释放);
        var 首步 = Assert.IsType<无画面宿主原子步结果>(批次.首次必须结束原子步);
        var 步后 = Assert.IsType<游戏状态>(首步.步后可保存规则状态);
        Assert.True(首步.必须结束当前宿主批次);
        Assert.True(
            游戏状态比较器.比较(步后, 批次.步后可保存规则状态!).完全一致,
            $"{场景}批次必须返回触发停止标志的同一步规则状态。");

        switch (场景)
        {
            case "PhaseS等待":
                Assert.NotNull(回读.战场.战场回合阶段S);
                Assert.True(首步.必须结束当前宿主批次);
                break;
            default:
                throw new ArgumentOutOfRangeException(nameof(场景), 场景, null);
        }
    }

    [Theory]
    [InlineData(剧本等待类型.战场)]
    [InlineData(剧本等待类型.R人物移动)]
    [Trait("类别", "真实模组")]
    public void 无画面真实剧情等待快跳登记消费并立即结束宿主更新(剧本等待类型 等待类型)
    {
        var 模组 = 打开格式二真实模组包();
        var 起点 = 建立S12正式等待与表现FIFO(模组, 等待类型);
        Assert.Equal(等待类型, 起点.剧本解释器.等待类型);
        Assert.True(
            起点.战场.雷具表现事件.Count > 0 || 起点.战场.表现事件.Count > 0,
            $"S12正式{等待类型}等待没有携带可消费的表现FIFO。");
        var 回读 = 存档回归工具.写出销毁并读回(
            起点,
            模组,
            $"T01-Reviewer-{等待类型}等待表现消费");
        Assert.True(
            游戏状态比较器.比较(起点, 回读).完全一致,
            $"{等待类型}等待正式状态写出销毁读回后必须全等。");

        using var 宿主 = 兼容引擎游戏.建立无画面正式回读宿主(
            模组,
            回读,
            out var 接管结果);
        var 步后 = 宿主.取得无画面宿主当前可保存规则状态();
        Assert.Equal(剧本推进结果类型.场景结束, 接管结果.类型);
        Assert.Null(接管结果.等待);
        Assert.Empty(步后.战场.表现事件);
        Assert.Empty(步后.战场.雷具表现事件);
        Assert.True(
            游戏状态比较器.比较(步后, 接管结果.状态).完全一致,
            $"{等待类型}等待FIFO必须由正式接管消费一次并返回同一规则状态。");
    }

    [Fact]
    [Trait("类别", "真实模组")]
    public void 正式读档接管普通FIFO无新结果时不得继承旧等待任务()
    {
        var 模组 = 打开格式二真实模组包();
        var 旧等待状态 = 建立S12正式等待与表现FIFO(
            模组,
            剧本等待类型.R人物移动);
        var 旧任务ID = Assert.IsType<Guid>(旧等待状态.剧本解释器.等待任务ID);
        var 旧载荷 = Assert.IsType<剧本等待数据>(旧等待状态.剧本解释器.等待数据);
        var 旧回读 = 存档回归工具.写出销毁并读回(
            旧等待状态,
            模组,
            "T01-Reviewer-读档接管旧等待宿主");

        var 新状态 = 第一阶段战斗控制器测试.建立S00首回合状态(模组);
        Assert.NotEmpty(新状态.战场.表现事件);
        Assert.Empty(新状态.战场.雷具表现事件);
        Assert.Equal(剧本等待类型.无, 新状态.剧本解释器.等待类型);
        Assert.Null(新状态.剧本解释器.等待任务ID);
        Assert.Null(新状态.剧本解释器.等待数据);
        var 新回读 = 存档回归工具.写出销毁并读回(
            新状态,
            模组,
            "T01-Reviewer-读档接管新普通FIFO存档");

        using var 宿主 = 兼容引擎游戏.建立无画面正式回读宿主(
            模组,
            旧回读,
            out _);
        var 接管结果 = 宿主.接管已有状态(新回读);

        Assert.Equal(剧本推进结果类型.场景结束, 接管结果.类型);
        Assert.Null(接管结果.等待);
        Assert.Equal(剧本等待类型.无, 接管结果.状态.剧本解释器.等待类型);
        Assert.Null(接管结果.状态.剧本解释器.等待任务ID);
        Assert.Null(接管结果.状态.剧本解释器.等待数据);
        Assert.NotEqual(旧任务ID, 接管结果.状态.剧本解释器.等待任务ID);
        Assert.NotSame(旧载荷, 接管结果.状态.剧本解释器.等待数据);
        var 预期状态 = 新回读 with
        {
            战场 = 新回读.战场 with { 表现事件 = [] },
        };
        Assert.True(
            游戏状态比较器.比较(预期状态, 接管结果.状态).完全一致,
            "正式接管必须返回新存档普通FIFO消费后的状态，不得混入旧宿主等待结果。");
    }

    private static 游戏状态 建立S12正式等待与表现FIFO(
        只读模组包 模组,
        剧本等待类型 目标等待类型)
    {
        var 解释器 = new 第一阶段EEX解释器(模组);
        var 状态 = 新游戏状态工厂.建立(
            模组,
            Guid.Parse("a6372efd-f908-43a1-a982-4600519b8e5e"),
            DateTimeOffset.Parse(
                "2026-08-10T00:00:00+08:00",
                System.Globalization.CultureInfo.InvariantCulture));
        var 出战人物 = Enumerable.Range(0, 13).ToArray();
        状态 = 状态 with
        {
            队伍与人物 = 状态.队伍与人物 with
            {
                当前队伍人物号 = 出战人物,
                人物 = 状态.队伍与人物.人物
                    .Select(项 => 出战人物.Contains(项.静态人物号)
                        ? 项 with { 加入状态 = 人物加入状态.已加入 }
                        : 项)
                    .ToArray(),
            },
        };
        状态 = 解释器.装入剧本(
            状态,
            new 剧本请求(剧本类别.S战场, 12),
            $"T01 Reviewer生产S12 {目标等待类型}等待");
        var 结果 = 解释器.推进(状态);
        for (var i = 0; i < 1_000; i += 1)
        {
            Assert.NotEqual(剧本推进结果类型.错误, 结果.类型);
            if (结果.类型 == 剧本推进结果类型.等待
                && 结果.等待?.类型 == 目标等待类型
                && (结果.状态.战场.雷具表现事件.Count > 0
                    || 结果.状态.战场.表现事件.Count > 0))
            {
                return 结果.状态;
            }

            var 等待 = Assert.IsType<剧本等待请求>(结果.等待);
            var 输入 = 等待.类型 switch
            {
                剧本等待类型.延时 => new 剧本输入(
                    等待.任务ID,
                    经过兼容时间格: long.MaxValue),
                剧本等待类型.文字 => new 剧本输入(等待.任务ID, 已确认: true),
                剧本等待类型.选择 => new 剧本输入(等待.任务ID, 选择位置: 0),
                剧本等待类型.姓名输入 => new 剧本输入(等待.任务ID, 输入文字: "金权"),
                _ => new 剧本输入(等待.任务ID, 外部任务已完成: true),
            };
            结果 = 解释器.推进(结果.状态, 输入);
        }

        throw new Xunit.Sdk.XunitException(
            $"S12正式链在1000步内没有产生携带表现FIFO的{目标等待类型}等待。"
            + $"最后={结果.类型}/{结果.等待?.类型}/"
            + $"命令{结果.状态.剧本解释器.当前命令全局序号}。");
    }

    private static 游戏状态 建立正式停止合同起点(只读模组包 模组, string 场景)
    {
        if (场景 == "普通FIFO消费")
        {
            return 第一阶段战斗控制器测试.建立S00首回合状态(模组);
        }

        if (场景 == "雷具FIFO消费")
        {
            return 第一阶段战斗控制器测试.建立正式玩家踩雷动作后状态(模组);
        }

        if (场景 == "PhaseS等待")
        {
            var Phase2完成 = 建立正式Phase2完成回读(模组, "T01-A-FIX-PhaseS生产");
            using var 宿主 = 兼容引擎游戏.建立无画面正式回读宿主(
                模组,
                Phase2完成,
                out _);
            var 天气步 = 宿主.执行一次无画面宿主原子步();
            var PhaseS = Assert.IsType<游戏状态>(天气步.步后可保存规则状态);
            Assert.True(天气步.必须结束当前宿主批次);
            Assert.NotNull(PhaseS.战场.战场回合阶段S);
            return PhaseS;
        }

        throw new ArgumentOutOfRangeException(nameof(场景), 场景, null);
    }

    private static 游戏状态 建立正式Phase2完成回读(只读模组包 模组, string 场景名)
    {
        var 战斗 = new 第一阶段战斗控制器(模组);
        var 派发器 = new S战场事件派发器(new 第一阶段EEX解释器(模组));
        var 状态 = 战斗.建立自动区调度(
            第一阶段战斗控制器测试.建立S00Phase2自动边界(模组));
        for (var i = 0;
             i < 256 && 状态.战场.总循环继续点 != 战场总循环继续点.Phase2完成;
             i += 1)
        {
            var 下一步 = 战斗.执行下一名敌方行动(状态);
            状态 = 下一步.战场.动作收尾 is null
                ? 下一步
                : 第一阶段战斗控制器测试.推进动作后事件(派发器, 下一步);
        }

        Assert.Equal(战场总循环继续点.Phase2完成, 状态.战场.总循环继续点);
        Assert.Equal((byte)2, 状态.战场.原版回合阶段);
        Assert.Null(状态.战场.动作收尾);
        Assert.False(状态.战场.敌方行动调度.已生成);

        var 回读 = 存档回归工具.写出销毁并读回(
            状态,
            模组,
            $"{场景名}-天气消费前Phase2完成");
        Assert.True(
            游戏状态比较器.比较(状态, 回读).完全一致,
            $"{场景名}：正式Phase2完成写出销毁读回后必须与写前全状态一致。");
        return 回读;
    }

    private static string 建立批次红门诊断(
        无画面宿主批次结果 批次,
        游戏状态 天气后,
        游戏状态? 最终)
    {
        static string 随机摘要(随机数状态 随机) =>
            $"全局={随机.全局随机状态},序号={随机.随机消耗序号},"
            + $"我方游标={随机.我方表位置},敌方游标={随机.敌方表位置},"
            + $"使用方={随机.当前使用方},动作={随机.当前动作},"
            + $"攻击轮次={随机.攻击轮次},目标={随机.目标位置},"
            + $"来源phase={随机.概率来源阶段},表长={随机.当前回合概率表.Length}";

        var 最终诊断状态 = 最终 ?? 批次.最后可观察可保存规则状态;
        var 最终摘要 = $"随机[{随机摘要(最终诊断状态.随机数)}]，"
            + $"回合={最终诊断状态.战场.回合}，"
            + $"phase={最终诊断状态.战场.原版回合阶段}，"
            + $"阶段={最终诊断状态.战场.阶段}，"
            + $"继续点={最终诊断状态.战场.总循环继续点}，"
            + $"动作尾={最终诊断状态.战场.动作收尾?.阶段}，"
            + $"快照性质={(最终 is null ? "释放前最后可观察" : "批次步后")}";
        return "无画面宿主批次越过首次语义停止点："
            + $"实际原子步数={批次.实际原子步数}，"
            + $"首次必须结束标志={批次.首次必须结束标志}，"
            + $"首次必须结束步号={批次.首次必须结束步号}，"
            + $"天气后随机[{随机摘要(天气后.随机数)}]，"
            + $"最终={最终摘要}，"
            + $"最后剧本结果={批次.最后剧本结果?.类型}，"
            + $"宿主已释放={批次.宿主状态已释放}。";
    }

    private static void Assert天气单次随机诊断(随机数状态 步前, 随机数状态 步后)
    {
        var 差异 = new List<string>();
        void 相等<T>(string 字段, T 预期, T 实际)
        {
            if (!EqualityComparer<T>.Default.Equals(预期, 实际))
            {
                差异.Add($"{字段}: Expected={预期}; Actual={实际}");
            }
        }

        if (步前.全局随机状态 == 步后.全局随机状态)
        {
            差异.Add($"全局随机状态没有推进：{步前.全局随机状态}");
        }
        相等("随机消耗序号", checked(步前.随机消耗序号 + 1), 步后.随机消耗序号);
        相等("我方表位置", 步前.我方表位置, 步后.我方表位置);
        相等("敌方表位置", 步前.敌方表位置, 步后.敌方表位置);
        相等("当前使用方", 步前.当前使用方, 步后.当前使用方);
        相等("当前动作", "下一回合phase0待S", 步后.当前动作);
        相等("攻击轮次", 步前.攻击轮次, 步后.攻击轮次);
        相等("目标位置", 步前.目标位置, 步后.目标位置);
        相等("概率来源阶段", 步前.概率来源阶段, 步后.概率来源阶段);
        相等("概率表长度", 200, 步后.当前回合概率表.Length);
        if (!步前.当前回合概率表.SequenceEqual(步后.当前回合概率表))
        {
            var 首差 = Enumerable.Range(0, Math.Min(
                    步前.当前回合概率表.Length,
                    步后.当前回合概率表.Length))
                .FirstOrDefault(位置 =>
                    步前.当前回合概率表[位置] != 步后.当前回合概率表[位置]);
            差异.Add(
                $"当前回合概率表被提前重建；首差位置{首差}，"
                + $"Expected={步前.当前回合概率表[首差]}; "
                + $"Actual={步后.当前回合概率表[首差]}");
        }

        Assert.True(差异.Count == 0, string.Join(Environment.NewLine, 差异));
    }

    private static 只读模组包 打开格式二真实模组包()
    {
        var 路径 = Environment.GetEnvironmentVariable("E5_TEST_PACKAGE_DIR");
        if (string.IsNullOrWhiteSpace(路径))
        {
            throw new InvalidOperationException("未设置E5_TEST_PACKAGE_DIR，真实模组测试没有执行。");
        }

        var 模组 = 只读模组包.打开(路径);
        Assert.Equal(2, 模组.清单.格式版本);
        return 模组;
    }
}
