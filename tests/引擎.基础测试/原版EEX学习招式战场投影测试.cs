using System.Runtime.CompilerServices;
using 引擎.核心.模组;
using 引擎.核心.存档;
using 引擎.核心.状态;
using 引擎.剧本;
using 引擎.数据.当前版本;
using 引擎.数据.模组包;
using 引擎.战斗;

namespace 引擎.基础测试;

public sealed class 原版EEX学习招式战场投影测试
{
    private const string 唯一产物祖先 = "D:/BL/个人工具/曹操_新金庸/TTTTTTTTTT";
    private const string 存档目录前缀 = "eex-72-f15-spell-projection-r1-";
    private static readonly Guid 固定本局ID = Guid.Parse("72150000-0000-0000-0000-000000000001");
    private static readonly DateTimeOffset 固定时间 = new(2026, 8, 12, 20, 0, 0, TimeSpan.FromHours(8));

    [Fact]
    [Trait("类别", "真实模组")]
    public void S03绘图后学习招式立即投影活动战场单位并保存后继续菜单消费()
    {
        var 模组 = 打开真实模组包();
        var 剧本 = 模组.取得剧本("S_03.EEX");
        var (场景号, 段号, 命令) = 查找命令(剧本, 33);
        Assert.Equal(0x72, 命令.指令号);
        Assert.Equal(6045, 命令.文件内偏移);
        Assert.Equal(15, 命令.参数[0].数值);
        Assert.Equal("苗人凤 学会 胡家刀法", 命令.参数[1].文本);
        Assert.Contains(展平(剧本.场景.SelectMany(项 => 项.段).SelectMany(项 => 项.命令)),
            项 => 项.全局序号 == 29 && 项.指令号 == 0x1C && 项.文件内偏移 == 6004);

        var 人物号 = 模组.DATA.人物.Single(项 => 项.姓名 == "苗人凤").人物号;
        var 招式号 = 模组.DATA.招式.Single(项 => 项.名称 == "胡家刀法").招式号;
        var 解释器 = new 第一阶段EEX解释器(模组);
        var 状态 = 建立已部署未学习状态(模组, 解释器, 人物号, 招式号, 场景号, 段号, 命令);
        var 原随机 = 模组包Json.序列化(状态.随机数);

        var 单步 = 解释器.执行当前已装入命令(状态);

        Assert.Null(单步.错误);
        Assert.Equal(0x72, 单步.命令.指令号);
        var 结果 = 单步.状态;
        var 新人物 = 结果.队伍与人物.人物.Single(项 => 项.静态人物号 == 人物号);
        Assert.Equal(1, 新人物.已学招式.Count(项 => 项.招式号 == 招式号));
        var 同人物记录 = 结果.战场.单位.Where(项 => 项.静态人物号 == 人物号).ToArray();
        Assert.Equal(3, 同人物记录.Length);
        Assert.All(
            同人物记录.Where(项 => 项.原版活动类型 != 0),
            项 => Assert.Equal(1, (项.剧情已学招式号 ?? []).Count(值 => 值 == 招式号)));
        Assert.DoesNotContain(招式号, 同人物记录.Single(项 => 项.原版活动类型 == 0).剧情已学招式号 ?? []);
        Assert.Equal(原随机, 模组包Json.序列化(结果.随机数));

        var 控制器 = new 第一阶段战斗控制器(模组, 结果.战场.地图号);
        Assert.Contains(招式号, 控制器.取得当前行动者招式(结果));

        var 保存快照 = 模组包Json.序列化(结果);
        var 保存证据 = 写出并释放旧根(保存快照, 模组);
        断言旧根已回收(保存证据.旧根);
        游戏状态 回读;
        try
        {
            var 读取 = 新引擎存档读取器.尝试读取(保存证据.存档文件, 模组);
            Assert.True(读取.成功, 读取.错误?.说明);
            回读 = Assert.IsType<游戏状态>(读取.状态);
        }
        finally
        {
            安全删除存档目录(保存证据.存档目录);
            Assert.False(Directory.Exists(保存证据.存档目录));
        }

        Assert.True(游戏状态比较器.比较(
            模组包Json.反序列化<游戏状态>(保存快照),
            回读).完全一致);
        Assert.Equal(原随机, 模组包Json.序列化(回读.随机数));
        Assert.Contains(
            招式号,
            new 第一阶段战斗控制器(模组, 回读.战场.地图号).取得当前行动者招式(回读));
    }

    private static 游戏状态 建立已部署未学习状态(
        只读模组包 模组,
        第一阶段EEX解释器 解释器,
        int 人物号,
        int 招式号,
        int 场景号,
        int 段号,
        EEX命令 命令)
    {
        var 初始 = 新游戏状态工厂.建立(模组, 固定本局ID, 固定时间);
        var 人物 = 初始.队伍与人物.人物
            .Select(项 => 项.静态人物号 == 人物号
                ? 项 with { 已学招式 = 项.已学招式.Where(招式 => 招式.招式号 != 招式号).ToArray() }
                : 项)
            .Reverse()
            .ToArray();
        var 运行人物 = 人物.Single(项 => 项.静态人物号 == 人物号);
        战场单位状态 建立单位(int 记录号, byte 活动类型, 坐标 坐标) => new(
            记录号,
            人物号,
            战场阵营.我军,
            坐标,
            0,
            活动类型 != 0,
            Math.Max(1, (int)unchecked((ushort)运行人物.长期HP)),
            byte.MaxValue,
            活动类型 == 2,
            运行人物.职业号,
            Math.Max(1, 运行人物.等级),
            运行人物.武器.物品号 ?? -1,
            运行人物.防具.物品号 ?? -1,
            运行人物.辅助.物品号 ?? -1,
            "功能15投影测试",
            null,
            null,
            0,
            运行人物.SP,
            运行人物.经验,
            [],
            隐藏: 活动类型 != 2,
            剧情已学招式号: [],
            原版活动类型: 活动类型,
            原版阵营分类: 0);
        var 活动二 = 建立单位(7, 2, new 坐标(5, 5));
        var 活动一 = 建立单位(8, 1, new 坐标(6, 5));
        var 非活动 = 建立单位(9, 0, new 坐标(7, 5));
        var 单位 = new[] { 非活动, 活动一, 活动二 };
        var (宽, 高) = 模组.取得战场地图尺寸(初始.战场.地图号);
        var 占用表 = 原版战场占用表规则.写入(
            原版战场占用表规则.建立空表(),
            宽,
            高,
            活动二.坐标,
            活动二.记录号,
            活动二.原版活动类型);
        var 状态 = 解释器.装入剧本(
            初始 with
            {
                队伍与人物 = 初始.队伍与人物 with { 人物 = 人物 },
                战场 = 初始.战场 with
                {
                    进行中 = true,
                    实例ID = 固定本局ID,
                    单位 = 单位,
                    原版地图占用表 = 占用表,
                    当前选择记录号 = 活动二.记录号,
                    临时全局值 = [new 命名整数状态("天气类别", 0)],
                },
            },
            new 剧本请求(剧本类别.S战场, 3),
            "S03功能15战场投影");
        return 状态 with
        {
            剧本解释器 = 状态.剧本解释器 with
            {
                场景号 = 场景号,
                段号 = 段号,
                事件路径 = [],
                栈 = [],
                当前命令全局序号 = 命令.全局序号,
                当前命令原文件偏移 = 命令.文件内偏移,
                等待类型 = 剧本等待类型.无,
                等待任务ID = null,
                等待数据 = null,
            },
        };
    }

    private static (int 场景号, int 段号, EEX命令 命令) 查找命令(EEX剧本 剧本, int 全局序号)
    {
        foreach (var 场景 in 剧本.场景)
        {
            foreach (var 段 in 场景.段)
            {
                var 命令 = 展平(段.命令).SingleOrDefault(项 => 项.全局序号 == 全局序号);
                if (命令 is not null)
                {
                    return (场景.场景号, 段.段号, 命令);
                }
            }
        }
        throw new Xunit.Sdk.XunitException($"{剧本.文件}没有全局序号{全局序号}。");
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

    private static 只读模组包 打开真实模组包()
    {
        var 路径 = Environment.GetEnvironmentVariable("E5_TEST_PACKAGE_DIR");
        if (string.IsNullOrWhiteSpace(路径))
        {
            throw new InvalidOperationException("未设置E5_TEST_PACKAGE_DIR，真实S03功能15测试没有执行。");
        }
        return 只读模组包.打开(路径);
    }

    [MethodImpl(MethodImplOptions.NoInlining | MethodImplOptions.NoOptimization)]
    private static (string 存档文件, string 存档目录, WeakReference<游戏状态> 旧根) 写出并释放旧根(
        byte[] 独立快照,
        只读模组包 模组)
    {
        var 状态 = 模组包Json.反序列化<游戏状态>(独立快照);
        var 旧根 = new WeakReference<游戏状态>(状态);
        var 目录 = Path.Combine(取得测试产物根(), $"{存档目录前缀}{Guid.NewGuid():N}");
        var 写出 = 新引擎存档写入器.保存(
            状态,
            模组,
            目录,
            null,
            "EEX72功能15战场招式投影",
            "",
            固定时间,
            Guid.Parse("72150000-0000-0000-0000-000000000015"));
        return (写出.文件路径, 目录, 旧根);
    }

    private static void 断言旧根已回收(WeakReference<游戏状态> 旧根)
    {
        for (var 次数 = 0; 次数 < 5 && 旧根仍存活(旧根); 次数 += 1)
        {
            GC.Collect(GC.MaxGeneration, GCCollectionMode.Forced, blocking: true, compacting: true);
            GC.WaitForPendingFinalizers();
            GC.Collect(GC.MaxGeneration, GCCollectionMode.Forced, blocking: true, compacting: true);
        }
        Assert.False(旧根仍存活(旧根), "正式读回前必须回收EEX72功能15旧游戏状态根。");
    }

    [MethodImpl(MethodImplOptions.NoInlining | MethodImplOptions.NoOptimization)]
    private static bool 旧根仍存活(WeakReference<游戏状态> 旧根) => 旧根.TryGetTarget(out _);

    private static string 取得测试产物根()
    {
        var 原始 = Environment.GetEnvironmentVariable("E5_TEST_ARTIFACT_DIR");
        if (string.IsNullOrWhiteSpace(原始) || !Path.IsPathFullyQualified(原始))
        {
            throw new InvalidOperationException("E5_TEST_ARTIFACT_DIR必须是唯一产物根内的绝对路径。");
        }
        var 根 = Path.GetFullPath(原始);
        var 祖先 = Path.GetFullPath(唯一产物祖先).TrimEnd(Path.DirectorySeparatorChar) + Path.DirectorySeparatorChar;
        if (!根.StartsWith(祖先, StringComparison.OrdinalIgnoreCase))
        {
            throw new InvalidOperationException("E5_TEST_ARTIFACT_DIR越出唯一产物根。");
        }
        Directory.CreateDirectory(根);
        return 根;
    }

    private static void 安全删除存档目录(string 目录)
    {
        var 完整目录 = Path.GetFullPath(目录);
        var 产物根 = 取得测试产物根();
        if (Directory.Exists(完整目录)
            && string.Equals(Path.GetDirectoryName(完整目录), 产物根, StringComparison.OrdinalIgnoreCase)
            && Path.GetFileName(完整目录).StartsWith(存档目录前缀, StringComparison.Ordinal))
        {
            Directory.Delete(完整目录, recursive: true);
        }
    }
}
