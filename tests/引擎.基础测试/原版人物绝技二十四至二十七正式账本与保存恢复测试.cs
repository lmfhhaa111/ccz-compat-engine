using System.Runtime.CompilerServices;
using 引擎.核心.模组;
using 引擎.核心.存档;
using 引擎.核心.状态;
using 引擎.数据.当前版本;
using 引擎.数据.模组包;
using 引擎.剧本;
using 引擎.战斗;

namespace 引擎.基础测试;

/// <summary>
/// 人物绝技24至27的正式玩家生产链总账与保存恢复边界。
/// 夹具只从当前格式2模组的正式人物绝技分配选择自然人物，消费者只走玩家控制器入口。
/// </summary>
public sealed class 原版人物绝技二十四至二十七正式账本与保存恢复测试
{
    private const string 唯一产物祖先 = "D:/BL/个人工具/曹操_新金庸/TTTTTTTTTT";
    private sealed record 防具账本项(int 攻击轮次, int 目标序号, int 目标记录号, int 防具经验);

    private sealed record 玩家绝技账本期望(
        int 攻击轮数,
        int[] 每轮目标记录号,
        防具账本项[] 防具账本,
        int 人物经验增量,
        int 武器经验增量,
        随机数状态 随机终态);

    public static TheoryData<int> 当前模组玩家自然绝技 => new()
    {
        24,
        25,
        26,
        27,
    };

    // 原版0x4060C3第二轮尾ctx+0x608=1，并保留本次交锋的主目标上下文。
    private static 玩家绝技账本期望 取得期望(int 绝技号) => 绝技号 switch
    {
        24 => new(
            2,
            [35, 36, 37],
            [
                new(0, 0, 35, 4), new(0, 1, 36, 4), new(0, 2, 37, 4),
                new(1, 0, 35, 8), new(1, 1, 36, 8), new(1, 2, 37, 8),
            ],
            100,
            20,
            new(551188310, Enumerable.Repeat(1, 200).ToArray(), 14, 0, 战场阵营.我军, 10,
                "人物绝技24第2轮后连续判定", 1, new 坐标(11, 10), 0)),
        25 => new(
            2,
            [35, 36],
            [
                new(0, 0, 35, 4), new(0, 1, 36, 4),
                new(1, 0, 35, 8), new(1, 1, 36, 8),
            ],
            100,
            14,
            new(3256818826, Enumerable.Repeat(1, 200).ToArray(), 5, 0, 战场阵营.我军, 6,
                "人物绝技25第2轮后连续判定", 1, new 坐标(11, 10), 0)),
        26 => new(
            2,
            [35, 36],
            [
                new(0, 0, 35, 4), new(0, 1, 36, 4),
                new(1, 0, 35, 8), new(1, 1, 36, 8),
            ],
            100,
            14,
            new(3256818826, Enumerable.Repeat(1, 200).ToArray(), 6, 0, 战场阵营.我军, 6,
                "人物绝技26第2轮后连续判定", 1, new 坐标(11, 10), 0)),
        27 => new(
            2,
            [35, 36, 37],
            [
                new(0, 0, 35, 4), new(0, 1, 36, 4), new(0, 2, 37, 4),
                new(1, 0, 35, 8), new(1, 1, 36, 8), new(1, 2, 37, 8),
            ],
            100,
            20,
            new(1157490780, Enumerable.Repeat(1, 200).ToArray(), 8, 0, 战场阵营.我军, 20,
                "人物绝技27第2轮后连续判定", 1, new 坐标(11, 10), 0)),
        _ => throw new ArgumentOutOfRangeException(nameof(绝技号)),
    };

    [Theory]
    [MemberData(nameof(当前模组玩家自然绝技))]
    [Trait("类别", "真实模组")]
    public void 玩家正式入口从当前模组自然人物生产人物绝技(int 绝技号)
    {
        var 模组 = 打开真实模组包();
        var 分配 = 模组
            .读取已核对Json<当前版本战斗常量>("数据/当前版本战斗常量.json")
            .第一阶段人物绝技
            .Where(项 => 项.绝技号 == 绝技号)
            .OrderBy(项 => 项.人物号)
            .First();
        var (冻结前态, _, _) = 建立玩家入口(模组, 分配.人物号);
        var 直线前态 = 正式深复制(冻结前态);
        var 重复前态 = 正式深复制(冻结前态);
        断言状态引用隔离(冻结前态, 直线前态, 重复前态);
        var 直线行动者 = 直线前态.战场.单位.Single(项 => 项.记录号 == 0);
        var 直线主目标 = 直线前态.战场.单位.Single(项 => 项.记录号 == 35);
        var 重复行动者 = 重复前态.战场.单位.Single(项 => 项.记录号 == 0);
        var 重复主目标 = 重复前态.战场.单位.Single(项 => 项.记录号 == 35);

        var 第一份 = 执行玩家(模组, 直线前态, 直线行动者, 直线主目标, 绝技号);
        var 第二份 = 执行玩家(模组, 重复前态, 重复行动者, 重复主目标, 绝技号);
        var 结果 = 第一份.状态;
        断言随机完全相等(第一份.状态.随机数, 第二份.状态.随机数);
        var 期望 = 取得期望(绝技号);
        断言随机完全相等(期望.随机终态, 第一份.状态.随机数);

        var 绝技事件 = 结果.战场.表现事件
            .Where(项 => 项.绝技号 == 绝技号 && !项.是职业绝技)
            .ToArray();
        Assert.Equal(期望.攻击轮数, 绝技事件.Length);
        for (var 轮次 = 0; 轮次 < 期望.攻击轮数; 轮次 += 1)
        {
            var 事件 = 绝技事件[轮次];
            Assert.Equal(轮次, 事件.攻击轮次);
            Assert.Equal(直线行动者.记录号, 事件.攻击者.记录号);
            Assert.Equal(期望.每轮目标记录号[0], 事件.目标.记录号);
            Assert.Equal(
                期望.每轮目标记录号.Skip(1),
                (事件.副目标 ?? []).Select(副目标 => 副目标.目标.记录号));
            Assert.Equal(100, 事件.攻击者.SP);
        }
        var 防具提交 = 第一份.观察.Where(项 => 项.阶段 == "防具经验").ToArray();
        Assert.Equal(
            期望.防具账本,
            防具提交.Select(项 => new 防具账本项(
                项.攻击轮次,
                项.目标序号,
                项.目标记录号,
                项.目标.防具经验)).ToArray());
        Assert.Equal(100, 直线行动者.SP);
        var 结果行动者 = 结果.战场.单位.Single(项 => 项.记录号 == 直线行动者.记录号);
        Assert.Equal(0, 结果行动者.SP);
        Assert.False(结果行动者.可以行动);
        Assert.Equal(
            期望.人物经验增量,
            checked((结果行动者.等级 - 直线行动者.等级) * 150
                + 结果行动者.经验 - 直线行动者.经验));
        Assert.Equal(期望.武器经验增量, 结果行动者.武器经验 - 直线行动者.武器经验);
        Assert.Equal(战场动作收尾入口.玩家动作完成, 结果.战场.动作收尾?.入口);
        Assert.Equal(200, 结果.随机数.当前回合概率表.Length);
    }

    [Fact]
    [Trait("类别", "真实模组")]
    public void 保存恢复绝技二十四() =>
        断言玩家动作尾正式写出销毁读回后与直线继续全等(24);

    [Fact]
    [Trait("类别", "真实模组")]
    public void 保存恢复绝技二十五() =>
        断言玩家动作尾正式写出销毁读回后与直线继续全等(25);

    [Fact]
    [Trait("类别", "真实模组")]
    public void 保存恢复绝技二十六() =>
        断言玩家动作尾正式写出销毁读回后与直线继续全等(26);

    [Fact]
    [Trait("类别", "真实模组")]
    public void 保存恢复绝技二十七() =>
        断言玩家动作尾正式写出销毁读回后与直线继续全等(27);

    private static void 断言玩家动作尾正式写出销毁读回后与直线继续全等(int 绝技号)
    {
        var 模组 = 打开真实模组包();
        var 分配 = 模组
            .读取已核对Json<当前版本战斗常量>("数据/当前版本战斗常量.json")
            .第一阶段人物绝技
            .Where(项 => 项.绝技号 == 绝技号)
            .OrderBy(项 => 项.人物号)
            .First();
        var (冻结前态, _, _) = 建立玩家入口(模组, 分配.人物号);
        var 直线前态 = 正式深复制(冻结前态);
        var 重复前态 = 正式深复制(冻结前态);
        断言状态引用隔离(冻结前态, 直线前态, 重复前态);
        var 期望 = 取得期望(绝技号);

        var 直线生产 = 执行玩家(
            模组,
            直线前态,
            直线前态.战场.单位.Single(项 => 项.记录号 == 0),
            直线前态.战场.单位.Single(项 => 项.记录号 == 35),
            绝技号);
        var 重复生产 = 执行玩家(
            模组,
            重复前态,
            重复前态.战场.单位.Single(项 => 项.记录号 == 0),
            重复前态.战场.单位.Single(项 => 项.记录号 == 35),
            绝技号);
        断言动作尾账本(直线前态, 直线生产, 期望, 绝技号);
        断言动作尾账本(重复前态, 重复生产, 期望, 绝技号);
        断言状态引用隔离(直线生产.状态, 重复生产.状态);
        Assert.True(游戏状态比较器.比较(直线生产.状态, 重复生产.状态).完全一致);

        var 保存证据 = 写出玩家绝技动作尾存档(模组, 冻结前态, 期望, 绝技号);
        断言旧根已回收(保存证据.旧根);

        游戏状态 恢复动作尾;
        try
        {
            var 读取 = 新引擎存档读取器.尝试读取(保存证据.存档文件, 模组);
            Assert.True(读取.成功, 读取.错误?.说明);
            恢复动作尾 = Assert.IsType<游戏状态>(读取.状态);
        }
        finally
        {
            var 临时目录 = Path.GetDirectoryName(保存证据.存档文件);
            if (!string.IsNullOrWhiteSpace(临时目录))
            {
                清理测试产物目录(临时目录, "phy-ult24-27-ledger-save-r1-");
            }
        }
        var 保存动作尾快照 = 模组包Json.反序列化<游戏状态>(保存证据.独立快照);
        Assert.True(游戏状态比较器.比较(保存动作尾快照, 恢复动作尾).完全一致);
        断言状态引用隔离(保存动作尾快照, 恢复动作尾);

        // 三轨各自新建解释器和正式派发器；恢复轨不复用其他轨服务或状态引用。
        var 直线 = new S战场事件派发器(new 第一阶段EEX解释器(模组))
            .推进动作收尾(直线生产.状态);
        var 恢复 = new S战场事件派发器(new 第一阶段EEX解释器(模组))
            .推进动作收尾(恢复动作尾);
        var 重复 = new S战场事件派发器(new 第一阶段EEX解释器(模组))
            .推进动作收尾(重复生产.状态);

        Assert.Equal(直线.类型, 恢复.类型);
        Assert.Equal(直线.类型, 重复.类型);
        Assert.Equal(直线.剧本结果.等待, 恢复.剧本结果.等待);
        Assert.Equal(直线.剧本结果.等待, 重复.剧本结果.等待);
        Assert.Equal(直线.阶段轨迹, 恢复.阶段轨迹);
        Assert.Equal(直线.阶段轨迹, 重复.阶段轨迹);
        Assert.Equal(直线.本次S事件扫描次数, 恢复.本次S事件扫描次数);
        Assert.Equal(直线.本次S事件扫描次数, 重复.本次S事件扫描次数);
        Assert.Equal(直线.本次零HP确认次数, 恢复.本次零HP确认次数);
        Assert.Equal(直线.本次零HP确认次数, 重复.本次零HP确认次数);
        Assert.True(游戏状态比较器.比较(直线.状态, 恢复.状态).完全一致);
        Assert.True(游戏状态比较器.比较(直线.状态, 重复.状态).完全一致);
        Assert.Equal(
            模组包Json.序列化(直线.状态.战场.动作收尾),
            模组包Json.序列化(恢复.状态.战场.动作收尾));
        Assert.Equal(直线.状态.战场.敌方行动调度, 恢复.状态.战场.敌方行动调度);
        Assert.Equal(直线.状态.战场.总循环继续点, 恢复.状态.战场.总循环继续点);
        断言随机完全相等(直线.状态.随机数, 恢复.状态.随机数);
        断言随机完全相等(直线.状态.随机数, 重复.状态.随机数);

        var 直线单位 = 直线.状态.战场.单位.Single(项 => 项.记录号 == 0);
        var 恢复单位 = 恢复.状态.战场.单位.Single(项 => 项.记录号 == 0);
        Assert.Equal(模组包Json.序列化(直线单位), 模组包Json.序列化(恢复单位));
        var 直线人物 = 直线.状态.队伍与人物.人物.Single(项 => 项.静态人物号 == 分配.人物号);
        var 恢复人物 = 恢复.状态.队伍与人物.人物.Single(项 => 项.静态人物号 == 分配.人物号);
        Assert.Equal(模组包Json.序列化(直线人物), 模组包Json.序列化(恢复人物));
        Assert.Equal(0, 直线单位.SP);
        Assert.Equal(0, 恢复单位.SP);
    }

    [MethodImpl(MethodImplOptions.NoInlining | MethodImplOptions.NoOptimization)]
    private static (byte[] 独立快照, string 存档文件, WeakReference<游戏状态> 旧根)
        写出玩家绝技动作尾存档(
            只读模组包 模组,
            游戏状态 冻结前态,
            玩家绝技账本期望 期望,
            int 绝技号)
    {
        var 保存前态 = 正式深复制(冻结前态);
        var 保存生产 = 执行玩家(
            模组,
            保存前态,
            保存前态.战场.单位.Single(项 => 项.记录号 == 0),
            保存前态.战场.单位.Single(项 => 项.记录号 == 35),
            绝技号);
        断言动作尾账本(保存前态, 保存生产, 期望, 绝技号);
        var 独立快照 = 模组包Json.序列化(保存生产.状态);
        var 旧根 = new WeakReference<游戏状态>(保存生产.状态);
        var 临时目录 = 建立测试产物目录($"phy-ult24-27-ledger-save-r1-{绝技号}-");
        var 写出 = 新引擎存档写入器.保存(
            保存生产.状态,
            模组,
            临时目录,
            null,
            $"人物绝技{绝技号}玩家动作尾",
            "",
            new DateTimeOffset(2026, 8, 12, 12, 0, 0, TimeSpan.Zero),
            Guid.NewGuid());
        return (独立快照, 写出.文件路径, 旧根);
    }

    private static void 断言旧根已回收(WeakReference<游戏状态> 旧根)
    {
        for (var 次数 = 0; 次数 < 5 && 弱引用仍存活(旧根); 次数 += 1)
        {
            GC.Collect(GC.MaxGeneration, GCCollectionMode.Forced, blocking: true, compacting: true);
            GC.WaitForPendingFinalizers();
            GC.Collect(GC.MaxGeneration, GCCollectionMode.Forced, blocking: true, compacting: true);
        }
        Assert.False(弱引用仍存活(旧根), "正式读取前必须已经销毁且回收旧游戏状态根对象。");
    }

    [MethodImpl(MethodImplOptions.NoInlining | MethodImplOptions.NoOptimization)]
    private static bool 弱引用仍存活(WeakReference<游戏状态> 旧根) =>
        旧根.TryGetTarget(out _);

    private static string 建立测试产物目录(string 前缀) =>
        Path.Combine(取得测试产物根(), $"{前缀}{Guid.NewGuid():N}");

    private static void 清理测试产物目录(string 目录, string 前缀)
    {
        var 完整目录 = Path.GetFullPath(目录);
        var 产物根 = 取得测试产物根();
        if (Directory.Exists(完整目录)
            && string.Equals(Path.GetDirectoryName(完整目录), 产物根, StringComparison.OrdinalIgnoreCase)
            && Path.GetFileName(完整目录).StartsWith(前缀, StringComparison.Ordinal))
        {
            Directory.Delete(完整目录, recursive: true);
        }
    }

    private static string 取得测试产物根()
    {
        var 原始根 = Environment.GetEnvironmentVariable("E5_TEST_ARTIFACT_DIR");
        if (string.IsNullOrWhiteSpace(原始根) || !Path.IsPathFullyQualified(原始根))
        {
            throw new InvalidOperationException("E5_TEST_ARTIFACT_DIR必须是唯一产物根内的绝对路径。");
        }

        var 完整根 = Path.TrimEndingDirectorySeparator(Path.GetFullPath(原始根));
        var 祖先 = Path.TrimEndingDirectorySeparator(Path.GetFullPath(唯一产物祖先));
        var 祖先前缀 = 祖先 + Path.DirectorySeparatorChar;
        if (!string.Equals(完整根, 祖先, StringComparison.OrdinalIgnoreCase)
            && !完整根.StartsWith(祖先前缀, StringComparison.OrdinalIgnoreCase))
        {
            throw new InvalidOperationException("E5_TEST_ARTIFACT_DIR越出唯一产物根。");
        }

        Directory.CreateDirectory(完整根);
        return 完整根;
    }

    private static void 断言动作尾账本(
        游戏状态 前态,
        (游戏状态 状态, IReadOnlyList<普通物理提交观察快照> 观察) 生产,
        玩家绝技账本期望 期望,
        int 绝技号)
    {
        var 前行动者 = 前态.战场.单位.Single(项 => 项.记录号 == 0);
        var 后行动者 = 生产.状态.战场.单位.Single(项 => 项.记录号 == 0);
        var 事件 = 生产.状态.战场.表现事件
            .Where(项 => 项.绝技号 == 绝技号 && !项.是职业绝技)
            .ToArray();
        Assert.Equal(期望.攻击轮数, 事件.Length);
        for (var 轮次 = 0; 轮次 < 期望.攻击轮数; 轮次 += 1)
        {
            Assert.Equal(轮次, 事件[轮次].攻击轮次);
            Assert.Equal(期望.每轮目标记录号[0], 事件[轮次].目标.记录号);
            Assert.Equal(
                期望.每轮目标记录号.Skip(1),
                (事件[轮次].副目标 ?? []).Select(项 => 项.目标.记录号));
        }
        Assert.Equal(
            期望.防具账本,
            生产.观察.Where(项 => 项.阶段 == "防具经验")
                .Select(项 => new 防具账本项(
                    项.攻击轮次,
                    项.目标序号,
                    项.目标记录号,
                    项.目标.防具经验))
                .ToArray());
        Assert.Equal(
            期望.人物经验增量,
            checked((后行动者.等级 - 前行动者.等级) * 150
                + 后行动者.经验 - 前行动者.经验));
        Assert.Equal(期望.武器经验增量, 后行动者.武器经验 - 前行动者.武器经验);
        Assert.Equal((100, 0), (前行动者.SP, 后行动者.SP));
        Assert.False(后行动者.可以行动);
        Assert.Equal(战场动作收尾入口.玩家动作完成, 生产.状态.战场.动作收尾?.入口);
        断言随机完全相等(期望.随机终态, 生产.状态.随机数);
    }

    private static (游戏状态 状态, IReadOnlyList<普通物理提交观察快照> 观察) 执行玩家(
        只读模组包 模组,
        游戏状态 入口,
        战场单位状态 行动者,
        战场单位状态 主目标,
        int 绝技号)
    {
        var 观察 = new List<普通物理提交观察快照>();
        var 控制器 = new 第一阶段战斗控制器(模组)
        {
            普通物理提交观察器 = 观察.Add,
        };
        var 状态 = 控制器.执行玩家动作(
            入口,
            new 玩家战斗动作(
                行动者.记录号,
                行动者.坐标,
                玩家战斗动作类型.绝技,
                主目标.记录号,
                绝技号: 绝技号));
        return (状态, 观察);
    }

    private static (游戏状态 状态, 战场单位状态 行动者, 战场单位状态 主目标) 建立玩家入口(
        只读模组包 模组,
        int 人物号)
    {
        var 基础 = 第一阶段战斗控制器测试.建立S00首回合状态(模组);
        var 原行动者 = 基础.战场.单位.First(项 => 项.阵营 == 战场阵营.我军);
        var 原目标 = 基础.战场.单位
            .Where(项 => 战场阵营关系.属于敌方(项.阵营))
            .Take(3)
            .ToArray();
        Assert.Equal(3, 原目标.Length);

        var 行动者 = 原行动者 with
        {
            记录号 = 0,
            静态人物号 = 人物号,
            坐标 = new 坐标(10, 10),
            在场 = true,
            HP = 999,
            MP = 999,
            SP = 100,
            可以行动 = true,
            职业号 = 0,
            等级 = 30,
            经验 = 0,
            武器号 = 取得最小合法非宝物装备(模组, 0, 装备槽位.武器),
            武器等级 = 1,
            武器经验 = 0,
            防具号 = -1,
            辅助号 = -1,
            临时状态 = [],
            原版活动类型 = 2,
            原版阵营分类 = 0,
            原版行动序号 = byte.MaxValue,
            原版行动状态位 = 0,
        };
        var 目标格 = new[]
        {
            new 坐标(11, 10),
            new 坐标(12, 10),
            new 坐标(13, 10),
        };
        var 防具号 = 取得最小合法非宝物装备(模组, 0, 装备槽位.防具);
        var 目标 = 原目标.Select((项, i) => 项 with
        {
            记录号 = 35 + i,
            静态人物号 = 100 + i,
            坐标 = 目标格[i],
            在场 = true,
            HP = 5000,
            MP = 999,
            可以行动 = false,
            职业号 = 0,
            等级 = 99,
            武器号 = -1,
            防具号 = 防具号,
            防具等级 = 1,
            防具经验 = 0,
            辅助号 = -1,
            临时状态 = [],
            原版活动类型 = 2,
            原版阵营分类 = 2,
            原版行动序号 = byte.MaxValue,
            原版行动状态位 = 0x06,
        }).ToArray();
        var 状态 = 写入公共战场(
            模组,
            基础,
            目标.Append(行动者).ToArray()) with
        {
            随机数 = 基础.随机数 with
            {
                全局随机状态 = 0,
                当前回合概率表 = Enumerable.Repeat(1, 200).ToArray(),
                我方表位置 = 0,
                敌方表位置 = 0,
                当前使用方 = 战场阵营.我军,
                随机消耗序号 = 0,
                当前动作 = null,
                攻击轮次 = 0,
                目标位置 = null,
                概率来源阶段 = 0,
            },
        };
        var SP同步 = 人物共享SP规则.写入(
            状态.队伍与人物,
            状态.战场.单位,
            人物号,
            100);
        状态 = 状态 with
        {
            队伍与人物 = SP同步.队伍与人物,
            战场 = 状态.战场 with { 单位 = SP同步.单位 },
        };
        return (
            状态,
            状态.战场.单位.Single(项 => 项.记录号 == 0),
            状态.战场.单位.Single(项 => 项.记录号 == 35));
    }

    private static 游戏状态 写入公共战场(
        只读模组包 模组,
        游戏状态 基础,
        战场单位状态[] 单位)
    {
        var (宽, 高) = 模组.取得战场地图尺寸(基础.战场.地图号);
        IReadOnlyList<byte> 占用表 = 原版战场占用表规则.建立空表();
        foreach (var 当前 in 单位)
        {
            占用表 = 原版战场占用表规则.写入(
                占用表,
                宽,
                高,
                当前.坐标,
                当前.记录号,
                当前.原版活动类型);
        }
        return 基础 with
        {
            战场 = 基础.战场 with
            {
                进行中 = true,
                结果 = 战斗结果.未结束,
                当前阵营 = 战场阵营.我军,
                单位 = 单位,
                原版地图占用表 = 占用表,
                动作收尾 = null,
                战场回合阶段S = null,
                表现事件 = [],
                当前选择记录号 = null,
                当前移动路径 = [],
                玩家待执行动作 = null,
                玩家待执行编号 = null,
            },
        };
    }

    private static int 取得最小合法非宝物装备(
        只读模组包 模组,
        int 职业号,
        装备槽位 槽位)
    {
        var 装备 = 模组.DATA.基础物品
            .OrderBy(项 => 项.物品号)
            .First(项 => 当前版本装备与商店规则.取得装备槽位(项) == 槽位
                && 项.宝物图鉴标记 == 0
                && 当前版本装备与商店规则.可以装备(模组.DATA, 职业号, 项.物品号));
        Assert.Equal(槽位, 当前版本装备与商店规则.取得装备槽位(装备));
        Assert.Equal(0, 装备.宝物图鉴标记);
        Assert.True(当前版本装备与商店规则.可以装备(模组.DATA, 职业号, 装备.物品号));
        return 装备.物品号;
    }

    private static void 断言随机完全相等(随机数状态 期望, 随机数状态 实际)
    {
        Assert.Equal(期望.全局随机状态, 实际.全局随机状态);
        Assert.Equal(期望.当前回合概率表, 实际.当前回合概率表);
        Assert.Equal(期望.我方表位置, 实际.我方表位置);
        Assert.Equal(期望.敌方表位置, 实际.敌方表位置);
        Assert.Equal(期望.当前使用方, 实际.当前使用方);
        Assert.Equal(期望.随机消耗序号, 实际.随机消耗序号);
        Assert.Equal(期望.当前动作, 实际.当前动作);
        Assert.Equal(期望.攻击轮次, 实际.攻击轮次);
        Assert.Equal(期望.目标位置, 实际.目标位置);
        Assert.Equal(期望.概率来源阶段, 实际.概率来源阶段);
        Assert.Equal(200, 实际.当前回合概率表.Length);
    }

    private static 游戏状态 正式深复制(游戏状态 冻结前态)
    {
        var 复制 = 模组包Json.反序列化<游戏状态>(模组包Json.序列化(冻结前态));
        Assert.True(
            游戏状态比较器.比较(冻结前态, 复制).完全一致,
            "正式模组包JSON往返必须保持完整游戏状态语义。" );
        return 复制;
    }

    private static void 断言状态引用隔离(params 游戏状态[] 状态)
    {
        for (var 左 = 0; 左 < 状态.Length; 左 += 1)
        {
            for (var 右 = 左 + 1; 右 < 状态.Length; 右 += 1)
            {
                var 左状态 = 状态[左];
                var 右状态 = 状态[右];
                Assert.NotSame(左状态, 右状态);
                Assert.NotSame(左状态.战场, 右状态.战场);
                Assert.NotSame(左状态.战场.单位, 右状态.战场.单位);
                Assert.NotSame(左状态.战场.原版地图占用表, 右状态.战场.原版地图占用表);
                Assert.NotSame(左状态.随机数, 右状态.随机数);
                Assert.NotSame(左状态.随机数.当前回合概率表, 右状态.随机数.当前回合概率表);
                Assert.NotSame(左状态.队伍与人物, 右状态.队伍与人物);
                Assert.NotSame(左状态.队伍与人物.当前队伍人物号, 右状态.队伍与人物.当前队伍人物号);
                Assert.NotSame(左状态.队伍与人物.人物, 右状态.队伍与人物.人物);

                var 左单位 = 左状态.战场.单位.Single(项 => 项.记录号 == 0);
                var 右单位 = 右状态.战场.单位.Single(项 => 项.记录号 == 0);
                Assert.NotSame(左单位, 右单位);
                Assert.NotSame(左单位.临时状态, 右单位.临时状态);

                var 左人物 = 左状态.队伍与人物.人物.Single(项 => 项.静态人物号 == 左单位.静态人物号);
                var 右人物 = 右状态.队伍与人物.人物.Single(项 => 项.静态人物号 == 右单位.静态人物号);
                Assert.NotSame(左人物, 右人物);
                Assert.NotSame(左人物.已学招式, 右人物.已学招式);
                Assert.NotSame(左人物.专属剧情状态, 右人物.专属剧情状态);
                Assert.NotSame(左人物.五维功勋, 右人物.五维功勋);
                Assert.NotSame(左人物.五维剧情修正WORD, 右人物.五维剧情修正WORD);
                Assert.NotSame(左人物.武器, 右人物.武器);
                Assert.NotSame(左人物.防具, 右人物.防具);
                Assert.NotSame(左人物.辅助, 右人物.辅助);
            }
        }
    }

    private static 只读模组包 打开真实模组包()
    {
        var 路径 = Environment.GetEnvironmentVariable("E5_TEST_PACKAGE_DIR");
        if (string.IsNullOrWhiteSpace(路径))
        {
            throw new InvalidOperationException("未设置E5_TEST_PACKAGE_DIR，人物绝技24至27账本测试没有执行。");
        }
        return 只读模组包.打开(路径);
    }
}
