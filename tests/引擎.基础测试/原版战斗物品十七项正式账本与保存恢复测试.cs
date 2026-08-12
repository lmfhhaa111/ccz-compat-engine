using 引擎.核心.存档;
using 引擎.核心.模组;
using 引擎.核心.状态;
using 引擎.数据.模组包;
using 引擎.剧本;
using 引擎.战斗;

namespace 引擎.基础测试;

/// <summary>
/// 当前格式2模组物品87至103的正式玩家动作生产链账本。
/// DATA期望来自当前MOD静态记录；效果期望来自已冻结的71至84类物品规则。
/// </summary>
public sealed class 原版战斗物品十七项正式账本与保存恢复测试
{
    public static TheoryData<int, int> 九转还魂丹原版非法资格边界 => new()
    {
        { 255, 60 },
        { 0, 59 },
        { 59, 99 },
        { 58, 99 },
    };

    public static TheoryData<int, string, int, int> 当前模组十七项物品 => new()
    {
        { 87, "玉真散", 71, 80 },
        { 88, "玉灵散", 71, 200 },
        { 89, "玉蜂浆", 71, 255 },
        { 90, "六阳正气丹", 72, 40 },
        { 91, "九花玉露丸", 72, 80 },
        { 92, "九转熊蛇丸", 74, 0 },
        { 93, "通犀地龙丸", 73, 0 },
        { 94, "黑玉断续膏", 75, 0 },
        { 95, "天香断续胶", 76, 0 },
        { 96, "七心海棠", 77, 0 },
        { 97, "九转还魂丹", 84, 0 },
        { 98, "玄冰碧火酒", 78, 2 },
        { 99, "天山冰雪莲", 79, 2 },
        { 100, "茯苓首乌丸", 80, 2 },
        { 101, "五彩梨花酒", 81, 2 },
        { 102, "生生造化丹", 82, 2 },
        { 103, "天王保命丹", 83, 150 },
    };

    [Theory]
    [MemberData(nameof(当前模组十七项物品))]
    [Trait("类别", "真实模组")]
    public void 正式玩家入口逐件生产精确账本(int 物品号, string 名称, int 类型, int 初始能力)
    {
        var 模组 = 打开真实模组包();
        var 静态物品 = 模组.物品[物品号];
        Assert.Equal(物品号, 静态物品.物品号);
        Assert.Equal(名称, 静态物品.名称);
        Assert.Equal(类型, 静态物品.类型);
        Assert.Equal(初始能力, 静态物品.初始能力);
        if (物品号 is 97 or 103)
        {
            Assert.Equal(7, 模组.DATA.职业详细[0].HP成长);
            Assert.Equal(1, 模组.DATA.职业详细[0].MP成长);
        }

        var 前态 = 建立正式物品前态(模组, 物品号);
        var 前单位 = 取得行动者(前态);
        var 前人物 = 前态.队伍与人物.人物[0];
        var 前随机 = 冻结随机(前态.随机数);
        var 结果 = new 第一阶段战斗控制器(模组, 0).执行玩家动作(
            前态,
            new 玩家战斗动作(
                前单位.记录号,
                前单位.坐标,
                玩家战斗动作类型.物品,
                前单位.记录号,
                物品号: 物品号));
        var 后单位 = 取得行动者(结果);
        var 后人物 = 结果.队伍与人物.人物[0];

        断言物品效果(物品号, 前单位, 后单位, 前人物, 后人物);
        断言库存行动尾与表现(前态, 结果, 物品号);
        断言随机完整不变(前随机, 前态.随机数);
        断言随机完整不变(前随机, 结果.随机数);
    }

    [Theory]
    [MemberData(nameof(九转还魂丹原版非法资格边界))]
    [Trait("类别", "真实模组")]
    public void 九转还魂丹非法职业等级在正式玩家入口效果前拒绝且输入完整不变(int 职业号, int 等级)
    {
        var 模组 = 打开真实模组包();
        var 前态 = 改写九转还魂丹人物(建立正式物品前态(模组, 97), 职业号, 等级);
        var 前态Json = 模组包Json.序列化(前态);
        var 前随机 = 冻结随机(前态.随机数);
        var 前库存 = Assert.Single(前态.背包和金钱.物品);
        var 行动者 = 取得行动者(前态);

        var 异常 = Assert.Throws<InvalidOperationException>(() =>
            new 第一阶段战斗控制器(模组, 0).执行玩家动作(
                前态,
                new 玩家战斗动作(
                    行动者.记录号,
                    行动者.坐标,
                    玩家战斗动作类型.物品,
                    行动者.记录号,
                    物品号: 97)));

        Assert.Contains("不能使用九转还魂丹", 异常.Message, StringComparison.Ordinal);
        Assert.Equal(前态Json, 模组包Json.序列化(前态));
        Assert.Equal((97, 2), (前库存.物品号, 前库存.数量));
        Assert.Null(前态.战场.动作收尾);
        Assert.Empty(前态.战场.表现事件);
        断言随机完整不变(前随机, 前态.随机数);
    }

    [Theory]
    [MemberData(nameof(当前模组十七项物品))]
    [Trait("类别", "真实模组")]
    public void 物品动作尾正式写出销毁读回后与直线续跑全等(
        int 物品号,
        string 名称,
        int 类型,
        int 初始能力)
    {
        var 模组 = 打开真实模组包();
        Assert.Equal(类型, 模组.物品[物品号].类型);
        Assert.Equal(初始能力, 模组.物品[物品号].初始能力);
        var 直线前态 = 建立正式物品前态(模组, 物品号);
        var 保存前态 = 建立正式物品前态(模组, 物品号);
        断言正式出战映射(直线前态);
        断言正式出战映射(保存前态);
        断言完整状态全等(直线前态, 保存前态);

        var 直线动作后 = 执行正式物品动作(模组, 直线前态, 物品号);
        游戏状态? 保存动作后 = 执行正式物品动作(模组, 保存前态, 物品号);
        断言库存行动尾与表现(直线前态, 直线动作后, 物品号);
        断言库存行动尾与表现(保存前态, 保存动作后, 物品号);
        断言完整状态全等(直线动作后, 保存动作后);
        Assert.Equal(
            战场动作收尾阶段.首次S事件扫描,
            Assert.IsType<战场动作收尾状态>(保存动作后.战场.动作收尾).阶段);

        var 写出前对象 = new WeakReference<游戏状态>(保存动作后);
        var (存档文件, 临时目录) = 正式写出(
            保存动作后,
            模组,
            $"物品{物品号}-{名称}-动作尾");
        保存动作后 = null;
        游戏状态 回读;
        try
        {
            回读 = 正式读取(存档文件, 模组);
        }
        finally
        {
            清理正式存档临时目录(临时目录);
        }
        if (写出前对象.TryGetTarget(out var 写出前状态))
        {
            Assert.NotSame(写出前状态, 回读);
        }
        Assert.False(
            写出前对象.TryGetTarget(out var 弱引用目标)
                && ReferenceEquals(弱引用目标, 回读));
        断言完整状态全等(直线动作后, 回读);

        var 直线推进 = new S战场事件派发器(new 第一阶段EEX解释器(模组))
            .推进动作收尾(直线动作后);
        var 恢复推进 = new S战场事件派发器(new 第一阶段EEX解释器(模组))
            .推进动作收尾(回读);
        Assert.NotEmpty(直线推进.阶段轨迹);
        Assert.Equal(战场动作收尾阶段.首次S事件扫描, 直线推进.阶段轨迹[0]);
        Assert.Equal(直线推进.阶段轨迹, 恢复推进.阶段轨迹);
        Assert.Equal(直线推进.本次S事件扫描次数, 恢复推进.本次S事件扫描次数);
        Assert.Equal(直线推进.本次零HP确认次数, 恢复推进.本次零HP确认次数);
        断言物品效果没有重复提交(直线动作后, 直线推进.状态, 物品号);
        断言物品效果没有重复提交(回读, 恢复推进.状态, 物品号);
        断言完整状态全等(直线推进.状态, 恢复推进.状态);
        Assert.Equal(
            直线推进.状态.战场.下一动作生命周期序号,
            恢复推进.状态.战场.下一动作生命周期序号);
        断言可空子树全等(
            直线推进.状态.战场.总循环继续点,
            恢复推进.状态.战场.总循环继续点);
        断言随机完整不变(直线推进.状态.随机数, 恢复推进.状态.随机数);
    }

    private static void 断言物品效果(
        int 物品号,
        战场单位状态 前单位,
        战场单位状态 后单位,
        人物运行状态 前人物,
        人物运行状态 后人物)
    {
        var (期望HP, 期望MP, 期望恢复HP, 期望恢复MP) = 物品号 switch
        {
            87 => (180, 20, 80, 0),
            88 => (300, 20, 200, 0),
            89 => (1000, 20, 900, 0),
            90 => (100, 60, 0, 40),
            91 => (100, 100, 0, 80),
            97 => (1014, 102, 914, 82),
            103 => (1007, 101, 907, 81),
            _ => (100, 20, 0, 0),
        };
        Assert.Equal(期望HP, 后单位.HP);
        Assert.Equal(期望MP, 后单位.MP);
        Assert.Equal(期望恢复HP, Math.Max(0, 后单位.HP - 前单位.HP));
        Assert.Equal(期望恢复MP, Math.Max(0, 后单位.MP - 前单位.MP));

        if (物品号 is >= 92 and <= 96)
        {
            var 期望异常位 = 物品号 switch
            {
                92 => 0x2E,
                93 => 0x36,
                94 => 0x3C,
                95 => 0x3A,
                _ => 0x20,
            };
            Assert.Equal(期望异常位, 读命名值(后单位.临时状态, "异常状态位"));
            Assert.Contains(后单位.临时状态, 项 => 项.名称 == "无关状态" && 项.值 == 77);
            foreach (var 位 in new[] { 0x02, 0x04, 0x08, 0x10 })
            {
                var 应保留倒数 = 物品号 != 96 && (期望异常位 & 位) != 0;
                Assert.Equal(
                    应保留倒数,
                    后单位.临时状态.Any(项 => 项.名称 == $"异常倒数:{位}" && 项.值 == 3));
            }
        }

        var 前长期五维 = Enumerable.Range(0, 5).Select(位置 => 读取长期五维(前单位, 位置)).ToArray();
        var 后长期五维 = Enumerable.Range(0, 5).Select(位置 => 读取长期五维(后单位, 位置)).ToArray();
        var 期望长期五维 = 前长期五维.ToArray();
        if (物品号 is >= 98 and <= 102)
        {
            var 位置 = 物品号 switch { 98 => 0, 99 => 2, 100 => 1, 101 => 3, _ => 4 };
            期望长期五维[位置] = 101;
            Assert.Equal(41, 读取人物当前五维(后人物, 位置));
        }
        else if (物品号 == 103)
        {
            期望长期五维 = [103, 103, 103, 103, 103];
            Assert.Equal([40, 40, 40, 40, 40], Enumerable.Range(0, 5).Select(位置 => 读取人物当前五维(后人物, 位置)));
        }
        Assert.Equal(期望长期五维, 后长期五维);
        for (var 位置 = 0; 位置 < 5; 位置 += 1)
        {
            Assert.Equal(
                后长期五维[位置],
                读命名值(后人物.专属剧情状态, $"人物属性:{位置}"));
        }

        var 期望职业 = 物品号 == 97 ? 1 : 0;
        var 期望等级 = 物品号 == 97 ? 60 : 物品号 == 103 ? 11 : 10;
        var 期望经验 = 物品号 == 97 ? 0 : 10;
        Assert.Equal(期望职业, 后单位.职业号);
        Assert.Equal(期望职业, 后人物.职业号);
        Assert.Equal(期望等级, 后单位.等级);
        Assert.Equal(期望等级, 后人物.等级);
        Assert.Equal(期望经验, 后单位.经验);
        Assert.Equal(期望经验, 后人物.经验);
        Assert.Equal(物品号 == 97 ? 1014 : 物品号 == 103 ? 1007 : 1000, 后人物.长期HP);
        Assert.Equal(物品号 == 97 ? 102 : 物品号 == 103 ? 101 : 100, 后人物.长期MP);
        断言三槽装备为空且未漂移(后单位, 后人物);
    }

    private static void 断言库存行动尾与表现(游戏状态 前态, 游戏状态 结果, int 物品号)
    {
        Assert.Equal(2, Assert.Single(前态.背包和金钱.物品).数量);
        var 剩余 = Assert.Single(结果.背包和金钱.物品);
        Assert.Equal(物品号, 剩余.物品号);
        Assert.Equal(1, 剩余.数量);
        Assert.True(取得行动者(前态).可以行动);
        Assert.Equal(0, 取得行动者(前态).原版行动状态位);
        Assert.False(取得行动者(结果).可以行动);
        Assert.Equal(0x06, 取得行动者(结果).原版行动状态位);

        var 收尾 = Assert.IsType<战场动作收尾状态>(结果.战场.动作收尾);
        Assert.Equal(战场动作收尾入口.玩家动作完成, 收尾.入口);
        Assert.Equal(战场动作收尾阶段.首次S事件扫描, 收尾.阶段);
        Assert.Equal(0, 收尾.主行动者记录号);
        Assert.Equal(new 战场动作后触发状态(0, 0, 战场阵营.我军, new 坐标(7, 14)), 收尾.动作后触发);
        Assert.Empty(收尾.协同参加记录号);
        Assert.Equal(-1, 收尾.协同倒序下一位置);
        Assert.Null(收尾.敌方本次行动序号);
        Assert.False(收尾.请求敌方重排);
        Assert.False(收尾.主行动者二次行动已触发);
        Assert.False(收尾.后续调度已完成);

        var 表现 = Assert.Single(结果.战场.表现事件);
        Assert.Equal(战斗表现事件类型.物品, 表现.类型);
        Assert.Equal(物品号, 表现.物品号);
        Assert.Equal(0, 表现.攻击者.记录号);
        Assert.Equal(0, 表现.目标.记录号);
        Assert.Equal(取得行动者(前态).HP, 表现.目标.HP);
        Assert.Equal(取得行动者(结果).HP, 表现.目标结算后.HP);
        Assert.Equal(取得行动者(结果).MP, 表现.目标结算后.MP);
    }

    private static 游戏状态 建立正式物品前态(只读模组包 模组, int 物品号)
    {
        var 状态 = 新游戏状态工厂.建立(
            模组,
            Guid.Parse("17ed9e87-0067-4dd4-b2ad-571103000001"),
            new DateTimeOffset(2026, 8, 11, 12, 0, 0, TimeSpan.Zero));
        状态 = new 第一阶段EEX解释器(模组).装入剧本(
            状态,
            new 剧本请求(剧本类别.S战场, 0),
            "物品十七项正式动作尾测试");
        var 人物 = 状态.队伍与人物.人物.ToArray();
        var 是九转 = 物品号 == 97;
        人物[0] = 人物[0] with
        {
            加入状态 = 人物加入状态.已加入,
            等级 = 是九转 ? 60 : 10,
            经验 = 是九转 ? 0 : 10,
            职业号 = 0,
            武力 = 40,
            统帅 = 40,
            智力 = 40,
            敏捷 = 40,
            士气 = 40,
            长期HP = 1000,
            长期MP = 100,
            武器 = new 装备运行状态(null, 1, 0),
            防具 = new 装备运行状态(null, 1, 0),
            辅助 = new 装备运行状态(null, 1, 0),
            专属剧情状态 = Enumerable.Range(0, 5)
                .Select(位置 => new 命名整数状态($"人物属性:{位置}", 100))
                .ToArray(),
        };
        var 临时 = Enumerable.Range(0, 5)
            .Select(位置 => new 命名整数状态($"{人物长期能力计算器.状态名称前缀}{位置}", 100))
            .Concat(new[]
            {
                new 命名整数状态("异常状态位", 0x3E),
                new 命名整数状态("异常倒数:2", 3),
                new 命名整数状态("异常倒数:4", 3),
                new 命名整数状态("异常倒数:8", 3),
                new 命名整数状态("异常倒数:16", 3),
                new 命名整数状态("无关状态", 77),
            })
            .ToArray();
        var 行动者 = new 战场单位状态(
            0, 0, 战场阵营.我军, new 坐标(7, 14), 0, true,
            100, 20, true, 0, 是九转 ? 60 : 10,
            -1, -1, -1, "无", null, null, 0, 0, 是九转 ? 0 : 10, 临时,
            原版活动类型: 2,
            原版阵营分类: 0,
            原版行动序号: 0,
            原版行动状态位: 0);
        var 敌人 = 行动者 with
        {
            记录号 = 35,
            静态人物号 = 35,
            阵营 = 战场阵营.敌军,
            坐标 = new 坐标(7, 3),
            原版阵营分类 = 2,
            原版行动序号 = byte.MaxValue,
            可以行动 = false,
        };
        var 单位 = new[] { 行动者, 敌人 };
        var 占用表 = 原版战场占用表规则.建立空表();
        var (宽, 高) = 模组.取得战场地图尺寸(0);
        foreach (var 当前单位 in 单位)
        {
            占用表 = 原版战场占用表规则.写入(
                占用表, 宽, 高, 当前单位.坐标, 当前单位.记录号, 当前单位.原版活动类型);
        }
        return 状态 with
        {
            队伍与人物 = 状态.队伍与人物 with
            {
                当前队伍人物号 = [0],
                人物 = 人物,
            },
            战场 = 状态.战场 with
            {
                进行中 = true,
                实例ID = Guid.Parse("17ed9e87-0067-4dd4-b2ad-571103000002"),
                地图号 = 0,
                回合 = 1,
                当前阵营 = 战场阵营.我军,
                阶段 = "物品十七项正式账本前态",
                结果 = 战斗结果.未结束,
                单位 = 单位,
                当前选择记录号 = null,
                当前目标记录号 = null,
                当前移动路径 = [],
                菜单层级 = 0,
                玩家待执行动作 = null,
                玩家待执行编号 = null,
                事件扫描中 = false,
                事件扫描下一段 = 1,
                动作收尾 = null,
                表现事件 = [],
                原版地图占用表 = 占用表,
                临时全局值 =
                [
                    new 命名整数状态("绝技SP费用", 100),
                    new 命名整数状态("天气类别", 0),
                    new 命名整数状态("最大回合数", 20),
                    new 命名整数状态("敌方主将人物号", 35),
                    new 命名整数状态("敌方主将条件有效", 0),
                    new 命名整数状态("我方主将人物号", 0),
                    new 命名整数状态("我方主将条件有效", 1),
                ],
            },
            背包和金钱 = 状态.背包和金钱 with
            {
                物品 = [new 物品数量状态(物品号, 2)],
            },
            随机数 = 状态.随机数 with
            {
                全局随机状态 = 0x17_87_01_03,
                当前回合概率表 = Enumerable.Range(0, 200).Select(位置 => (位置 * 37 + 11) % 101).ToArray(),
                我方表位置 = 17,
                敌方表位置 = 31,
                当前使用方 = 战场阵营.敌军,
                随机消耗序号 = 170103,
                当前动作 = "物品十七项账本前",
                攻击轮次 = 9,
                目标位置 = new 坐标(6, 6),
                概率来源阶段 = 7,
            },
            界面与输入 = 状态.界面与输入 with { 战场光标 = 行动者.坐标 },
        };
    }

    private static 游戏状态 改写九转还魂丹人物(游戏状态 状态, int 职业号, int 等级)
    {
        var 人物 = 状态.队伍与人物.人物.ToArray();
        人物[0] = 人物[0] with
        {
            职业号 = 职业号,
            等级 = 等级,
            经验 = 0,
        };
        var 单位 = 状态.战场.单位.ToArray();
        var 位置 = Array.FindIndex(单位, 项 => 项.记录号 == 0);
        Assert.True(位置 >= 0);
        单位[位置] = 单位[位置] with
        {
            职业号 = 职业号,
            等级 = 等级,
            经验 = 0,
        };
        return 状态 with
        {
            队伍与人物 = 状态.队伍与人物 with { 人物 = 人物 },
            战场 = 状态.战场 with { 单位 = 单位 },
        };
    }

    private static 游戏状态 执行正式物品动作(只读模组包 模组, 游戏状态 状态, int 物品号)
    {
        var 行动者 = 取得行动者(状态);
        return new 第一阶段战斗控制器(模组, 0).执行玩家动作(
            状态,
            new 玩家战斗动作(
                行动者.记录号,
                行动者.坐标,
                玩家战斗动作类型.物品,
                行动者.记录号,
                物品号: 物品号));
    }

    private static (string 文件路径, string 临时目录) 正式写出(
        游戏状态 状态,
        只读模组包 模组,
        string 保存原因)
    {
        var 目录 = Path.Combine(
            取得测试产物根(),
            $"item-17-ledger-save-r1-{Guid.NewGuid():N}");
        var 写出 = 新引擎存档写入器.保存(
            状态,
            模组,
            目录,
            null,
            保存原因,
            "",
            new DateTimeOffset(2026, 8, 11, 12, 30, 0, TimeSpan.Zero),
            Guid.Parse("17ed9e87-0067-4dd4-b2ad-571103000003"));
        return (写出.文件路径, 目录);
    }

    private static 游戏状态 正式读取(string 文件路径, 只读模组包 模组)
    {
        var 读取 = 新引擎存档读取器.尝试读取(文件路径, 模组);
        Assert.True(读取.成功, 读取.错误?.说明);
        return Assert.IsType<游戏状态>(读取.状态);
    }

    private static void 清理正式存档临时目录(string 目录)
    {
        var 完整目录 = Path.GetFullPath(目录);
        var 产物根 = $"{Path.GetFullPath(取得测试产物根())
            .TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar)}"
            + Path.DirectorySeparatorChar;
        if (Directory.Exists(完整目录)
            && 完整目录.StartsWith(产物根, StringComparison.OrdinalIgnoreCase)
            && Path.GetFileName(完整目录).StartsWith(
                "item-17-ledger-save-r1-",
                StringComparison.Ordinal))
        {
            Directory.Delete(完整目录, recursive: true);
        }
    }

    private static string 取得测试产物根()
    {
        var 根 = Environment.GetEnvironmentVariable("E5_TEST_ARTIFACT_DIR");
        Assert.False(string.IsNullOrWhiteSpace(根));
        Assert.True(Path.IsPathFullyQualified(根));
        var 完整根 = Path.GetFullPath(根!);
        Assert.True(是唯一产物根内路径(完整根));
        Directory.CreateDirectory(完整根);
        return 完整根;
    }

    private static bool 是唯一产物根内路径(string 路径)
    {
        for (DirectoryInfo? 当前 = new(路径); 当前 is not null; 当前 = 当前.Parent)
        {
            if (string.Equals(当前.Name, "TTTTTTTTTT", StringComparison.Ordinal))
            {
                return true;
            }
        }

        return false;
    }

    private static void 断言完整状态全等(游戏状态 期望, 游戏状态 实际)
    {
        Assert.True(游戏状态比较器.比较(期望, 实际).完全一致);
        Assert.Equal(
            模组包Json.序列化(期望.背包和金钱),
            模组包Json.序列化(实际.背包和金钱));
        Assert.Equal(
            模组包Json.序列化(期望.队伍与人物),
            模组包Json.序列化(实际.队伍与人物));
        Assert.Equal(
            模组包Json.序列化(期望.战场.单位),
            模组包Json.序列化(实际.战场.单位));
        断言可空子树全等(期望.战场.动作收尾, 实际.战场.动作收尾);
        Assert.Equal(
            模组包Json.序列化(期望.战场.表现事件),
            模组包Json.序列化(实际.战场.表现事件));
        断言随机完整不变(期望.随机数, 实际.随机数);
    }

    private static void 断言可空子树全等<T>(T? 期望, T? 实际)
    {
        Assert.Equal(期望 is null, 实际 is null);
        if (期望 is null)
        {
            return;
        }
        Assert.NotNull(实际);
        Assert.Equal(模组包Json.序列化(期望), 模组包Json.序列化(实际!));
    }

    private static void 断言物品效果没有重复提交(游戏状态 动作后, 游戏状态 推进后, int 物品号)
    {
        var 动作后库存 = Assert.Single(动作后.背包和金钱.物品);
        var 推进后库存 = Assert.Single(推进后.背包和金钱.物品);
        Assert.Equal((物品号, 1), (动作后库存.物品号, 动作后库存.数量));
        Assert.Equal(动作后库存, 推进后库存);
        var 动作后人物 = 动作后.队伍与人物.人物[0];
        var 推进后人物 = 推进后.队伍与人物.人物[0];
        Assert.Equal(
            模组包Json.序列化(动作后人物),
            模组包Json.序列化(推进后人物));
    }

    private static void 断言三槽装备为空且未漂移(战场单位状态 单位, 人物运行状态 人物)
    {
        Assert.Equal(-1, 单位.武器号);
        Assert.Equal(-1, 单位.防具号);
        Assert.Equal(-1, 单位.辅助号);
        Assert.Equal((1, 0), (单位.武器等级, 单位.武器经验));
        Assert.Equal((1, 0), (单位.防具等级, 单位.防具经验));
        Assert.Equal((1, 0), (单位.辅助等级, 单位.辅助经验));
        Assert.Equal(new 装备运行状态(null, 1, 0), 人物.武器);
        Assert.Equal(new 装备运行状态(null, 1, 0), 人物.防具);
        Assert.Equal(new 装备运行状态(null, 1, 0), 人物.辅助);
    }

    private static 随机数状态 冻结随机(随机数状态 状态) =>
        状态 with { 当前回合概率表 = 状态.当前回合概率表.ToArray() };

    private static void 断言随机完整不变(随机数状态 期望, 随机数状态 实际)
    {
        Assert.Equal(期望.全局随机状态, 实际.全局随机状态);
        Assert.Equal(200, 期望.当前回合概率表.Length);
        Assert.Equal(200, 实际.当前回合概率表.Length);
        Assert.True(期望.当前回合概率表.SequenceEqual(实际.当前回合概率表));
        Assert.Equal(期望.我方表位置, 实际.我方表位置);
        Assert.Equal(期望.敌方表位置, 实际.敌方表位置);
        Assert.Equal(期望.当前使用方, 实际.当前使用方);
        Assert.Equal(期望.随机消耗序号, 实际.随机消耗序号);
        Assert.Equal(期望.当前动作, 实际.当前动作);
        Assert.Equal(期望.攻击轮次, 实际.攻击轮次);
        Assert.Equal(期望.目标位置, 实际.目标位置);
        Assert.Equal(期望.概率来源阶段, 实际.概率来源阶段);
    }

    private static int 读取长期五维(战场单位状态 单位, int 位置) =>
        读命名值(单位.临时状态, $"{人物长期能力计算器.状态名称前缀}{位置}");

    private static int 读取人物当前五维(人物运行状态 人物, int 位置) => 位置 switch
    {
        0 => 人物.武力,
        1 => 人物.统帅,
        2 => 人物.智力,
        3 => 人物.敏捷,
        4 => 人物.士气,
        _ => throw new ArgumentOutOfRangeException(nameof(位置)),
    };

    private static int 读命名值(IReadOnlyList<命名整数状态> 状态, string 名称) =>
        状态.Last(项 => 项.名称 == 名称).值;

    private static 战场单位状态 取得行动者(游戏状态 状态) =>
        状态.战场.单位.Single(项 => 项.记录号 == 0);

    private static void 断言正式出战映射(游戏状态 状态)
    {
        var 人物0 = Assert.Single(状态.队伍与人物.人物, 人物 => 人物.静态人物号 == 0);
        var 行动者 = 取得行动者(状态);
        Assert.Equal(人物加入状态.已加入, 人物0.加入状态);
        Assert.Contains(0, 状态.队伍与人物.当前队伍人物号);
        Assert.Equal(0, 行动者.记录号);
        Assert.Equal(0, 行动者.静态人物号);
        Assert.Equal(状态.队伍与人物.当前队伍人物号[0], 行动者.静态人物号);
    }

    private static 只读模组包 打开真实模组包()
    {
        var 路径 = Environment.GetEnvironmentVariable("E5_TEST_PACKAGE_DIR");
        if (string.IsNullOrWhiteSpace(路径))
        {
            throw new InvalidOperationException("未设置E5_TEST_PACKAGE_DIR，物品十七项正式账本没有执行。");
        }
        return 只读模组包.打开(路径);
    }
}
