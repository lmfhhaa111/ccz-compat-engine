using 引擎.核心.模组;
using 引擎.核心.状态;
using 引擎.剧本;
using 引擎.数据.当前版本;
using 引擎.数据.模组包;
using 引擎.战斗;

namespace 引擎.基础测试;

/// <summary>
/// 冻结规格 BTL-DEATH-REVIVE-441744：只走真实协议6的 EEX 入口。
///
/// 这里不经反射调用私有消费者，也不在测试侧重写复活规则。0x54在当前MOD
/// 没有真实指令样本，野球拳72的正式生产者也尚未接入；两项红测前置条件见
/// 本文件末尾的接口计划。
/// </summary>
public sealed class 原版死亡复活与特殊确认测试
{
    private static readonly Guid 固定本局ID =
        Guid.Parse("44174444-0000-0000-0000-000000000009");
    private static readonly DateTimeOffset 固定时间 =
        new(2026, 8, 8, 0, 0, 0, TimeSpan.Zero);

    [Fact]
    [Trait("类别", "真实模组")]
    public void 协议六真实相对复活将默认方向FFFF归二并清空异常()
    {
        var 模组 = 打开真实模组包();
        Assert.Equal("当前版本战斗常量/6", 当前版本战斗常量表.协议);
        var 入口 = 查找真实命令(
            模组,
            "S_21.EEX",
            命令 => 命令.指令号 == 0x6D
                && 命令.参数.Count == 8
                && 命令.参数[0].数值 == 0
                && 命令.参数[6].数值 == -1
                && 命令.参数[7].数值 != 0);
        var 目标人物号 = 入口.命令.参数[1].数值!.Value;
        var 参照人物号 = 入口.命令.参数[3].数值!.Value;
        var 状态 = 建立待复活状态(
            模组,
            入口,
            目标人物号,
            参照人物号,
            原版行动状态位: 0,
            原朝向: 3);
        var 随机前 = 模组包Json.序列化(状态.随机数);

        var 执行后 = 执行一条正式命令(new 第一阶段EEX解释器(模组), 状态);
        var 复活后 = 执行后.战场.单位.Single(项 => 项.静态人物号 == 目标人物号);
        Assert.Equal(2, 复活后.原版活动类型);
        Assert.True(复活后.在场);
        Assert.Equal(2, 复活后.朝向);
        Assert.Equal(0, 复活后.原版行动状态位);
        Assert.True(复活后.可以行动);
        Assert.Equal(0, 读取异常状态位(复活后));
        Assert.Equal(
            复活后.记录号,
            读取占用(模组, 执行后, 复活后.坐标));
        Assert.Equal(随机前, 模组包Json.序列化(执行后.随机数));

        var 回读 = 存档回归工具.写出销毁并读回(
            执行后,
            模组,
            "DEATH-REVIVE-4591A1-S21相对复活");
        var 回读单位 = 回读.战场.单位.Single(项 => 项.记录号 == 复活后.记录号);
        Assert.Equal(模组包Json.序列化(复活后), 模组包Json.序列化(回读单位));
        Assert.Equal(复活后.记录号, 读取占用(模组, 回读, 复活后.坐标));
        Assert.Equal(随机前, 模组包Json.序列化(回读.随机数));
    }

    [Fact]
    [Trait("类别", "真实模组")]
    public void 协议六真实绝对复活保留原始行动字节并清空异常()
    {
        var 模组 = 打开真实模组包();
        Assert.Equal("当前版本战斗常量/6", 当前版本战斗常量表.协议);
        var 入口 = 查找真实命令(
            模组,
            "S_02.EEX",
            命令 => 命令.指令号 == 0x55
                && 命令.参数.Count == 6);
        var 目标人物号 = 入口.命令.参数[1].数值!.Value;
        var 状态 = 建立待复活状态(
            模组,
            入口,
            目标人物号,
            参照人物号: null,
            原版行动状态位: 0x26,
            原朝向: 3);
        var 随机前 = 模组包Json.序列化(状态.随机数);

        var 执行后 = 执行一条正式命令(new 第一阶段EEX解释器(模组), 状态);
        var 复活后 = Assert.Single(执行后.战场.单位);
        Assert.Equal(2, 复活后.原版活动类型);
        Assert.True(复活后.在场);
        Assert.Equal(unchecked((byte)入口.命令.参数[5].数值!.Value), 复活后.朝向);
        Assert.Equal(0x26, 复活后.原版行动状态位);
        Assert.False(复活后.可以行动);
        Assert.Equal(0, 读取异常状态位(复活后));
        Assert.Equal(
            复活后.记录号,
            读取占用(模组, 执行后, 复活后.坐标));
        Assert.Equal(随机前, 模组包Json.序列化(执行后.随机数));

        var 回读 = 存档回归工具.写出销毁并读回(
            执行后,
            模组,
            "DEATH-REVIVE-4591A1-S02绝对复活");
        Assert.Equal(
            模组包Json.序列化(复活后),
            模组包Json.序列化(Assert.Single(回读.战场.单位)));
        Assert.Equal(复活后.记录号, 读取占用(模组, 回读, 复活后.坐标));
        Assert.Equal(随机前, 模组包Json.序列化(回读.随机数));
    }

    private static 游戏状态 建立待复活状态(
        只读模组包 模组,
        (string 剧本文件, int 场景号, int 段号, EEX命令 命令) 入口,
        int 目标人物号,
        int? 参照人物号,
        byte 原版行动状态位,
        int 原朝向)
    {
        var 解释器 = new 第一阶段EEX解释器(模组);
        var 状态 = 新游戏状态工厂.建立(模组, 固定本局ID, 固定时间);
        状态 = 解释器.装入剧本(
            状态,
            new 剧本请求(剧本类别.S战场, 取得S战场编号(入口.剧本文件)),
            "BTL-DEATH-REVIVE-441744正式复活入口");
        var 目标人物 = 模组.DATA.人物[目标人物号];
        var 目标 = 建立单位(
            记录号: 7,
            人物号: 目标人物号,
            人物: 目标人物,
            坐标: new 坐标(1, 1),
            在场: false,
            原版活动类型: 3,
            原版行动状态位,
            原朝向);
        var 单位 = new List<战场单位状态> { 目标 };
        if (参照人物号 is int 实际参照人物号)
        {
            var 参照人物 = 模组.DATA.人物[实际参照人物号];
            单位.Add(建立单位(
                记录号: 8,
                人物号: 实际参照人物号,
                人物: 参照人物,
                坐标: new 坐标(8, 8),
                在场: true,
                原版活动类型: 2,
                原版行动状态位: 0,
                朝向: 0));
        }

        var (地图宽, 地图高) = 模组.取得战场地图尺寸(状态.战场.地图号);
        IReadOnlyList<byte> 占用表 = 原版战场占用表规则.建立空表();
        foreach (var 当前 in 单位.Where(项 => 项.原版活动类型 != 3))
        {
            占用表 = 原版战场占用表规则.写入(
                占用表,
                地图宽,
                地图高,
                当前.坐标,
                当前.记录号,
                当前.原版活动类型);
        }

        return 状态 with
        {
            战场 = 状态.战场 with
            {
                进行中 = true,
                实例ID = 固定本局ID,
                单位 = 单位,
                原版地图占用表 = 占用表,
                临时全局值 = 状态.战场.临时全局值
                    .Where(项 => 项.名称 != "天气类别")
                    .Append(new 命名整数状态("天气类别", 0))
                    .ToArray(),
            },
            剧本解释器 = 状态.剧本解释器 with
            {
                场景号 = 入口.场景号,
                段号 = 入口.段号,
                事件路径 = [],
                栈 = [],
                当前命令全局序号 = 入口.命令.全局序号,
                当前命令原文件偏移 = 入口.命令.文件内偏移,
                等待类型 = 剧本等待类型.无,
                等待任务ID = null,
                等待数据 = null,
            },
        };
    }

    private static 战场单位状态 建立单位(
        int 记录号,
        int 人物号,
        DATA人物 人物,
        坐标 坐标,
        bool 在场,
        byte 原版活动类型,
        byte 原版行动状态位,
        int 朝向) =>
        new(
            记录号,
            人物号,
            战场阵营.敌军,
            坐标,
            朝向,
            在场,
            HP: 在场 ? 100 : 0,
            MP: 在场 ? 10 : 0,
            可以行动: false,
            人物.职业号,
            Math.Max(1, (int)人物.初始级别),
            -1,
            -1,
            -1,
            "原脚本方针0",
            null,
            null,
            0,
            0,
            0,
            [new 命名整数状态("异常状态位", 0x1E)],
            隐藏: !在场,
            原版活动类型: 原版活动类型,
            原版阵营分类: 2,
            原版行动状态位: 原版行动状态位);

    private static int 读取异常状态位(战场单位状态 单位) =>
        单位.临时状态.LastOrDefault(项 => 项.名称 == "异常状态位")?.值 ?? 0;

    private static int 读取占用(只读模组包 模组, 游戏状态 状态, 坐标 坐标)
    {
        var (地图宽, 地图高) = 模组.取得战场地图尺寸(状态.战场.地图号);
        return 原版战场占用表规则.读取(
            状态.战场.原版地图占用表,
            地图宽,
            地图高,
            坐标);
    }

    private static (string 剧本文件, int 场景号, int 段号, EEX命令 命令) 查找真实命令(
        只读模组包 模组,
        string 剧本文件,
        Func<EEX命令, bool> 条件)
    {
        var 剧本 = 模组.取得剧本(剧本文件);
        foreach (var 场景 in 剧本.场景)
        {
            foreach (var 段 in 场景.段)
            {
                var 命令 = 展平(段.命令).FirstOrDefault(条件);
                if (命令 is not null)
                {
                    return (剧本文件, 场景.场景号, 段.段号, 命令);
                }
            }
        }

        throw new Xunit.Sdk.XunitException($"真实S战场剧本{剧本文件}中没有找到所需复活命令。");
    }

    private static 游戏状态 执行一条正式命令(第一阶段EEX解释器 解释器, 游戏状态 状态)
    {
        var 结果 = 解释器.推进(状态, 最大命令数: 1);
        if (结果.类型 != 剧本推进结果类型.错误)
        {
            return 结果.状态;
        }

        var 最近错误 = 结果.状态.错误与诊断.最近错误说明 ?? "（无最近错误）";
        if (!最近错误.StartsWith("单次推进超过1条命令", StringComparison.Ordinal))
        {
            throw new Xunit.Sdk.XunitException(最近错误);
        }

        // 公开解释器以命令上限表示“本批还有后续命令”；规则写回已在报错前
        // 完成。这里只移除测试人为设置上限产生的诊断，不改任何规则字段。
        return 结果.状态 with { 错误与诊断 = 状态.错误与诊断 };
    }

    private static IEnumerable<EEX命令> 展平(IEnumerable<EEX命令> 命令)
    {
        foreach (var 当前 in 命令)
        {
            yield return 当前;
            if (当前.子块 is not null)
            {
                foreach (var 子命令 in 展平(当前.子块.命令))
                {
                    yield return 子命令;
                }
            }
        }
    }

    private static int 取得S战场编号(string 剧本文件)
    {
        var 文件名 = Path.GetFileNameWithoutExtension(剧本文件);
        if (!文件名.StartsWith("S_", StringComparison.Ordinal)
            || !int.TryParse(文件名.AsSpan(2), out var 编号))
        {
            throw new Xunit.Sdk.XunitException($"不是标准S战场剧本：{剧本文件}");
        }

        return 编号;
    }

    private static 只读模组包 打开真实模组包()
    {
        var 路径 = Environment.GetEnvironmentVariable("E5_TEST_PACKAGE_DIR");
        if (string.IsNullOrWhiteSpace(路径))
        {
            throw new InvalidOperationException("未设置E5_TEST_PACKAGE_DIR，真实模组测试没有执行。");
        }

        return 只读模组包.打开(路径);
    }

    // 红测接口计划（不得用临时状态名称或反射冒充原版字段）：
    // 1. 人物运行状态需要可序列化的原版+0x27、+0x28、+0x29 BYTE字段；
    //    已加入复活时+0x27加一并保留+0x28/+0x29，未加入时三项都清零。
    // 2. 需要一个由招式72正式生产者启动的可保存野球拳轮次入口，暴露每轮
    //    重新选目标、单次S扫描和单次零HP确认的结果，才能验证双亡两次S。
    // 3. 0x54当前MOD无真实脚本样本；需把“仅战斗模式确认”的无参数EEX命令
    //    纳入可加载的协议6夹具后，分别断言战场外空操作、战场内只确认活动2且HP0。
}
