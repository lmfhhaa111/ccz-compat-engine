using System.Globalization;
using System.Text;
using Xunit.Abstractions;
using 引擎.核心.存档;
using 引擎.核心.模组;
using 引擎.核心.状态;
using 引擎.战斗;
using 引擎.数据.模组包;

namespace 引擎.基础测试;

/// <summary>
/// 只验证正式玩家动作生产者、正式目标消费者和正式敌方选择器在同一
/// 可保存状态上的生命周期隔离。这里不构造第二套“假目标集”，所有集合
/// 都来自第一阶段战斗控制器的公开接口；存档则只写入任务指定的E5根后代。
/// </summary>
public sealed class 状态范围模式跨调用与存档恢复测试
{
    private const string 唯一产物祖先 = "D:/BL/个人工具/曹操_新金庸/TTTTTTTTTT";
    private readonly ITestOutputHelper 输出;

    public 状态范围模式跨调用与存档恢复测试(ITestOutputHelper 输出)
    {
        this.输出 = 输出;
    }

    [Fact]
    [Trait("类别", "真实模组")]
    // A验证的是同一待选生命周期内的正式生产者/消费者连续调用：
    // 实际动作提交会改变战场，故普通攻击的成功确认放在B，交换的
    // 非法失败与合法成功放在D；这里每项都由正式取消回到同一基线，
    // 才能隔离并比较下一模式的目标集合、待选状态和完整随机状态。
    public void A招式物品交换普通攻击到AI连续正式调用不串模式和随机状态()
    {
        var 模组 = 打开真实模组包();
        var (状态, 控制器, 行动者, 敌人) = 建立邻接敌人行动菜单(模组);
        var 初始随机 = 复制随机数(状态.随机数);
        var 初始JSON = 序列化状态(状态);
        var 模式前状态 = 状态;

        var 模式序列 = new[]
        {
            (类型: 玩家战斗动作类型.招式, 编号: 5),
            (类型: 玩家战斗动作类型.物品, 编号: 87),
            (类型: 玩家战斗动作类型.交换, 编号: 1),
            (类型: 玩家战斗动作类型.普通攻击, 编号: (int?)null),
        };
        foreach (var (类型, 编号) in 模式序列)
        {
            var 待选 = 控制器.选择待执行动作(状态, 类型, 编号);
            Assert.Equal(类型.ToString(), 待选.战场.玩家待执行动作);
            Assert.Equal(编号, 待选.战场.玩家待执行编号);
            var 范围 = 控制器.取得当前动作范围格(待选);
            var 目标 = 控制器.取得当前可选目标格(待选);
            Assert.NotEmpty(目标);
            var 干净控制器 = new 第一阶段战斗控制器(模组, 模式前状态.战场.地图号);
            var 干净待选 = 干净控制器.选择待执行动作(模式前状态, 类型, 编号);
            Assert.Equal(
                干净控制器.取得当前动作范围格(干净待选),
                范围);
            Assert.Equal(
                干净控制器.取得当前可选目标格(干净待选),
                目标);
            Assert.Equal(序列化状态(干净待选), 序列化状态(待选));
            输出.WriteLine(
                $"A/{类型}:范围{范围.Count}格，正式目标="
                + string.Join(',', 目标));
            Assert.Equal(行动者.记录号, 待选.战场.当前选择记录号);
            Assert.NotNull(待选.战场.玩家待执行动作);
            断言随机全等(初始随机, 待选.随机数);

            状态 = 控制器.取消选择(待选);
            Assert.Null(状态.战场.玩家待执行动作);
            Assert.Null(状态.战场.玩家待执行编号);
            Assert.Null(状态.战场.当前目标记录号);
            断言随机全等(初始随机, 状态.随机数);
            Assert.Equal(初始JSON, 序列化状态(状态));
        }

        var 选择器 = new 第一阶段敌方行动选择(
            模组,
            第一阶段战场地图.读取(模组, 状态.战场.地图号));
        var 串联后状态 = 状态;
        var 基线AI = 选择器.选择(模式前状态, 敌人);
        var 串联后AI = 选择器.选择(串联后状态, 敌人);
        Assert.Equal(基线AI.动作类型, 串联后AI.动作类型);
        Assert.Equal(基线AI.目标记录号, 串联后AI.目标记录号);
        Assert.Equal(基线AI.招式号, 串联后AI.招式号);
        Assert.Equal(基线AI.落点, 串联后AI.落点);
        Assert.Equal(基线AI.移动路径, 串联后AI.移动路径);
        Assert.Equal(基线AI.评分后随机数 is null, 串联后AI.评分后随机数 is null);
        if (基线AI.评分后随机数 is not null && 串联后AI.评分后随机数 is not null)
        {
            断言随机全等(基线AI.评分后随机数, 串联后AI.评分后随机数);
        }
        输出.WriteLine(
            $"A/AI:动作={串联后AI.动作类型}，目标={(串联后AI.目标记录号 is int AI目标 ? AI目标.ToString(CultureInfo.InvariantCulture) : "空")}，"
            + $"评分后随机={(串联后AI.评分后随机数?.随机消耗序号.ToString(CultureInfo.InvariantCulture) ?? "空")}，"
            + $"正式行动者={行动者.记录号}");
        Assert.Equal(行动者.记录号, 状态.战场.当前选择记录号);
        断言随机全等(初始随机, 状态.随机数);
    }

    [Fact]
    [Trait("类别", "真实模组")]
    public void B非法目标失败取消后重新选择合法目标失败前后随机十字段全等()
    {
        var 模组 = 打开真实模组包();
        var (状态, 控制器, 行动者, 敌人) = 建立邻接敌人行动菜单(模组);
        var 初始随机 = 复制随机数(状态.随机数);
        var 待选 = 控制器.选择待执行动作(状态, 玩家战斗动作类型.普通攻击);
        var 远处敌人 = 状态.战场.单位.First(项 => 项.记录号 == 36);
        Assert.DoesNotContain(
            远处敌人.坐标,
            控制器.取得当前可选目标格(待选));
        var 非法目标状态 = 待选 with
        {
            界面与输入 = 待选.界面与输入 with
            {
                战场光标 = 远处敌人.坐标,
            },
        };
        var 非法结果 = 控制器.确认(非法目标状态);
        Assert.Equal(序列化状态(非法目标状态), 序列化状态(非法结果));
        断言随机全等(初始随机, 非法结果.随机数);
        Assert.Equal(玩家战斗动作类型.普通攻击.ToString(), 非法结果.战场.玩家待执行动作);

        var 取消后 = 控制器.取消选择(非法结果);
        Assert.Null(取消后.战场.玩家待执行动作);
        Assert.Null(取消后.战场.玩家待执行编号);
        Assert.Null(取消后.战场.当前目标记录号);
        断言随机全等(初始随机, 取消后.随机数);

        var 合法待选 = 控制器.选择待执行动作(取消后, 玩家战斗动作类型.普通攻击);
        Assert.Contains(敌人.坐标, 控制器.取得当前可选目标格(合法待选));
        var 合法状态 = 合法待选 with
        {
            界面与输入 = 合法待选.界面与输入 with
            {
                战场光标 = 敌人.坐标,
            },
        };
        var 合法结果 = 控制器.确认(合法状态);
        Assert.NotNull(合法结果.战场.动作收尾);
        Assert.Null(合法结果.战场.玩家待执行动作);
        Assert.Null(合法结果.战场.玩家待执行编号);
        Assert.Null(合法结果.战场.当前目标记录号);
        Assert.Null(合法结果.战场.当前选择记录号);
        输出.WriteLine(
            $"B:行动者={行动者.记录号}，非法目标={远处敌人.记录号}保持待选，"
            + $"取消后合法目标={敌人.记录号}正式提交，提交后随机消耗={合法结果.随机数.随机消耗序号}");
    }

    [Fact]
    [Trait("类别", "真实模组")]
    public void C稳定待选状态正式写出销毁读回后范围和目标集合全等()
    {
        var 模组 = 打开真实模组包();
        var (状态, 控制器, _, _) = 建立邻接敌人行动菜单(模组);
        Assert.Contains(87, 控制器.取得当前可用战斗物品(状态));
        var 待选 = 控制器.选择待执行动作(状态, 玩家战斗动作类型.物品, 87);
        var 写出前范围 = 控制器.取得当前动作范围格(待选).ToArray();
        var 写出前目标 = 控制器.取得当前可选目标格(待选).ToArray();
        var 存档目录 = 建立专属存档目录();
        try
        {
            var 写出 = 新引擎存档写入器.保存(
                待选,
                模组,
                存档目录,
                null,
                "状态范围模式C正式待选恢复",
                "",
                new DateTimeOffset(2026, 8, 12, 12, 0, 0, TimeSpan.Zero),
                Guid.NewGuid());
            var 回读结果 = 新引擎存档读取器.尝试读取(写出.文件路径, 模组);
            Assert.True(回读结果.成功, 回读结果.错误?.说明);
            var 回读 = Assert.IsType<游戏状态>(回读结果.状态);
            Assert.Equal(序列化状态(待选), 序列化状态(回读));
            断言随机全等(待选.随机数, 回读.随机数);

            File.Delete(写出.文件路径);
            Assert.False(File.Exists(写出.文件路径));
            var 回读控制器 = new 第一阶段战斗控制器(模组, 回读.战场.地图号);
            var 读回范围 = 回读控制器.取得当前动作范围格(回读).ToArray();
            var 读回目标 = 回读控制器.取得当前可选目标格(回读).ToArray();
            Assert.Equal(写出前范围, 读回范围);
            Assert.Equal(写出前目标, 读回目标);
            输出.WriteLine(
                $"C:正式物品87待选，范围{写出前范围.Length}格，目标{string.Join(",", 写出前目标.Select(项 => 项.ToString()))}，"
                + "写出→读回→销毁后消费者重算全等");
        }
        finally
        {
            安全删除专属存档目录(存档目录);
        }
    }

    [Fact]
    [Trait("类别", "真实模组")]
    public void D装备交换非法目标失败后随机和上下文不变合法目标成功并清理上下文()
    {
        var 模组 = 打开真实模组包();
        var (状态, 控制器, 行动者, _) = 建立邻接敌人行动菜单(模组);
        var 初始随机 = 复制随机数(状态.随机数);
        var 待选 = 控制器.选择待执行动作(状态, 玩家战斗动作类型.交换, 1);
        var 远处敌人 = 状态.战场.单位.First(项 => 项.记录号 == 36);
        Assert.DoesNotContain(
            远处敌人.坐标,
            控制器.取得当前可选目标格(待选));
        var 非法前JSON = 序列化状态(待选);
        var 非法动作 = new 玩家战斗动作(
            行动者.记录号,
            行动者.坐标,
            玩家战斗动作类型.交换,
            远处敌人.记录号,
            装备槽号: 1);
        var 异常 = Assert.Throws<InvalidOperationException>(
            () => 控制器.执行玩家动作(待选, 非法动作));
        Assert.Contains("交换", 异常.Message, StringComparison.Ordinal);
        Assert.Equal(非法前JSON, 序列化状态(待选));
        断言随机全等(初始随机, 待选.随机数);
        Assert.Equal(玩家战斗动作类型.交换.ToString(), 待选.战场.玩家待执行动作);

        var 取消后 = 控制器.取消选择(待选);
        断言随机全等(初始随机, 取消后.随机数);
        Assert.Null(取消后.战场.玩家待执行动作);
        var 合法待选 = 控制器.选择待执行动作(取消后, 玩家战斗动作类型.交换, 1);
        var 合法目标格 = 控制器.取得当前可选目标格(合法待选);
        var 同伴 = 合法待选.战场.单位.First(项 =>
            项.记录号 != 行动者.记录号
            && 合法目标格.Contains(项.坐标));
        Assert.NotEqual(行动者.防具号, 同伴.防具号);
        var 合法动作 = new 玩家战斗动作(
            行动者.记录号,
            行动者.坐标,
            玩家战斗动作类型.交换,
            同伴.记录号,
            装备槽号: 1);
        var 成功 = 控制器.执行玩家动作(合法待选, 合法动作);
        var 成功行动者 = 成功.战场.单位.Single(项 => 项.记录号 == 行动者.记录号);
        var 成功同伴 = 成功.战场.单位.Single(项 => 项.记录号 == 同伴.记录号);
        Assert.Equal(同伴.防具号, 成功行动者.防具号);
        Assert.Equal(行动者.防具号, 成功同伴.防具号);
        Assert.Null(成功.战场.当前选择记录号);
        Assert.Null(成功.战场.当前目标记录号);
        Assert.Null(成功.战场.玩家待执行动作);
        Assert.Null(成功.战场.玩家待执行编号);
        Assert.Equal(0, 成功.战场.原版攻击前移动格数);
        Assert.NotNull(成功.战场.动作收尾);
        断言随机全等(初始随机, 成功.随机数);
        输出.WriteLine(
            $"D:槽1非法目标{远处敌人.记录号}失败并取消，合法同伴{同伴.记录号}交换成功；"
            + "待执行动作、目标、选择和移动BYTE均已清理");
    }

    private static (游戏状态 状态, 第一阶段战斗控制器 控制器, 战场单位状态 行动者, 战场单位状态 敌人)
        建立邻接敌人行动菜单(只读模组包 模组)
    {
        var 状态 = 第一阶段战斗控制器测试.建立S00首回合状态(模组);
        var 控制器 = new 第一阶段战斗控制器(模组, 状态.战场.地图号);
        var 行动者 = 状态.战场.单位.First(项 => 项.阵营 == 战场阵营.我军 && 项.可以行动);
        var 原敌人 = 状态.战场.单位.First(项 => 项.记录号 == 35);
        var 新坐标 = new 坐标(行动者.坐标.X, 行动者.坐标.Y - 1);
        var 敌人 = 原敌人 with
        {
            坐标 = 新坐标,
            可以行动 = true,
            AI方针 = "原脚本方针1",
            原版行动状态位 = 0,
        };
        var 宽 = 状态.战场.临时全局值.First(项 => 项.名称 == "地图格宽").值;
        var 高 = 状态.战场.临时全局值.First(项 => 项.名称 == "地图格高").值;
        var 占用表 = 原版战场占用表规则.移动(
            状态.战场.原版地图占用表,
            宽,
            高,
            原敌人.坐标,
            新坐标,
            敌人.记录号,
            敌人.原版活动类型);
        状态 = 状态 with
        {
            战场 = 状态.战场 with
            {
                单位 = 状态.战场.单位
                    .Select(项 => 项.记录号 == 敌人.记录号 ? 敌人 : 项)
                    .ToArray(),
                原版地图占用表 = 占用表,
            },
            界面与输入 = 状态.界面与输入 with { 战场光标 = 行动者.坐标 },
        };
        状态 = 控制器.确认(状态);
        状态 = 控制器.确认(状态);
        Assert.Equal(行动者.记录号, 状态.战场.当前选择记录号);
        Assert.Equal(1, 状态.战场.菜单层级);
        Assert.Contains(5, 控制器.取得当前行动者招式(状态));
        Assert.Contains(87, 控制器.取得当前可用战斗物品(状态));
        Assert.Contains(1, 控制器.取得当前可交换装备槽(状态));
        Assert.NotNull(状态.战场.单位.FirstOrDefault(项 =>
            项.记录号 != 行动者.记录号
            && 项.参与战场
            && 项.原版活动类型 == 2
            && 项.原版阵营分类 == 0
            && Math.Max(
                Math.Abs(项.坐标.X - 行动者.坐标.X),
                Math.Abs(项.坐标.Y - 行动者.坐标.Y)) == 1));
        return (状态, 控制器, 行动者, 敌人);
    }

    private static string 序列化状态(游戏状态 状态) =>
        Encoding.UTF8.GetString(模组包Json.序列化(状态));

    private static 随机数状态 复制随机数(随机数状态 状态) =>
        状态 with { 当前回合概率表 = 状态.当前回合概率表.ToArray() };

    private static void 断言随机全等(随机数状态 期望, 随机数状态 实际)
    {
        Assert.Equal(期望.全局随机状态, 实际.全局随机状态);
        Assert.Equal(期望.我方表位置, 实际.我方表位置);
        Assert.Equal(期望.敌方表位置, 实际.敌方表位置);
        Assert.Equal(期望.当前使用方, 实际.当前使用方);
        Assert.Equal(期望.随机消耗序号, 实际.随机消耗序号);
        Assert.Equal(期望.当前动作, 实际.当前动作);
        Assert.Equal(期望.攻击轮次, 实际.攻击轮次);
        Assert.Equal(期望.目标位置, 实际.目标位置);
        Assert.Equal(期望.概率来源阶段, 实际.概率来源阶段);
        Assert.Equal(200, 期望.当前回合概率表.Length);
        Assert.Equal(200, 实际.当前回合概率表.Length);
        Assert.Equal(期望.当前回合概率表, 实际.当前回合概率表);
    }

    private static string 建立专属存档目录()
    {
        var 根 = 取得测试产物根();
        var 目录 = Path.Combine(
            根,
            $"state-range-mode-lifecycle-tests-r1-save-{Guid.NewGuid():N}");
        Directory.CreateDirectory(目录);
        return 目录;
    }

    private static void 安全删除专属存档目录(string 目录)
    {
        var 根 = 取得测试产物根();
        var 完整目录 = Path.GetFullPath(目录);
        var 前缀 = 根 + Path.DirectorySeparatorChar;
        if (Directory.Exists(完整目录)
            && 完整目录.StartsWith(前缀, StringComparison.OrdinalIgnoreCase)
            && Path.GetFileName(完整目录).StartsWith(
                "state-range-mode-lifecycle-tests-r1-save-",
                StringComparison.Ordinal))
        {
            Directory.Delete(完整目录, recursive: true);
        }
    }

    private static string 取得测试产物根()
    {
        var 原始根 = Environment.GetEnvironmentVariable("E5_TEST_ARTIFACT_DIR");
        if (string.IsNullOrWhiteSpace(原始根) || !Path.IsPathFullyQualified(原始根))
        {
            throw new InvalidOperationException(
                "E5_TEST_ARTIFACT_DIR必须是唯一TTTTTTTTTT根后代的绝对路径。");
        }

        var 根 = Path.TrimEndingDirectorySeparator(Path.GetFullPath(原始根));
        var 祖先 = Path.TrimEndingDirectorySeparator(Path.GetFullPath(唯一产物祖先));
        var 前缀 = 祖先 + Path.DirectorySeparatorChar;
        if (!根.StartsWith(前缀, StringComparison.OrdinalIgnoreCase))
        {
            throw new InvalidOperationException(
                "E5_TEST_ARTIFACT_DIR必须严格位于TTTTTTTTTT根后代。");
        }

        Directory.CreateDirectory(根);
        return 根;
    }

    private static 只读模组包 打开真实模组包()
    {
        var 路径 = Environment.GetEnvironmentVariable("E5_TEST_PACKAGE_DIR");
        if (string.IsNullOrWhiteSpace(路径))
        {
            throw new InvalidOperationException("未设置E5_TEST_PACKAGE_DIR。");
        }

        return 只读模组包.打开(路径);
    }
}
