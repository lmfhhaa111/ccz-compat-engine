using 引擎.核心.模组;
using 引擎.核心.存档;
using 引擎.核心.状态;
using 引擎.剧本;
using 引擎.数据.当前版本;
using 引擎.数据.模组包;
using 引擎.战斗;
using System.Security.Cryptography;
using System.Globalization;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Text.Json;

namespace 引擎.基础测试;

public sealed class 第一阶段EEX解释器测试
{
    private const string 唯一产物祖先 = "D:/BL/个人工具/曹操_新金庸/TTTTTTTTTT";
    [Fact]
    [Trait("类别", "真实模组")]
    public void 战场恢复行动权正式命令只处理零至一一四内活动二并清行动异常补满生命()
    {
        var 模组 = 打开真实模组包()!;
        var 解释器 = new 第一阶段EEX解释器(模组);
        var 剧本 = 模组.取得剧本("S_00.EEX");
        var (场景号, 段号, 命令) = 查找真实命令(剧本, 项 => 项.指令号 == 0x51);
        var 初始 = 新游戏状态工厂.建立(模组, 固定本局ID, 固定时间);
        var 人物 = 初始.队伍与人物.人物.ToArray();
        人物[1] = 人物[1] with { 长期HP = 人物[0].长期HP };
        var 状态 = 解释器.装入剧本(
            初始 with { 队伍与人物 = 初始.队伍与人物 with { 人物 = 人物 } },
            new 剧本请求(剧本类别.S战场, 0),
            "真实0x51完整副作用核对");
        var 特殊效果 = new 当前版本特殊效果规则(模组);
        static 战场单位状态 建立(
            int 记录号,
            int 静态人物号,
            byte 活动类型,
            byte 行动位,
            int HP,
            int 异常位,
            int SP) =>
            new(
                记录号, 静态人物号, 战场阵营.我军, new 坐标(记录号 % 20, 记录号 / 20), 0,
                true, HP, 10, false, 0, 1, -1, -1, -1, "0", null, null,
                0, SP, 0,
                [new 命名整数状态("异常状态位", 异常位), new 命名整数状态("异常倒数:2", 7)],
                原版活动类型: 活动类型, 原版行动状态位: 行动位);
        var 活动二低HP = 建立(0, 0, 2, 0x0E, 1, 0x123F, 人物[0].SP);
        var 活动二高HP = 建立(114, 1, 2, 0x0E, 60_000, 0x123F, 人物[1].SP);
        var 超范围活动二 = 建立(115, 1, 2, 0x0E, 60_000, 0x123F, 人物[1].SP);
        var 活动一 = 建立(1, 2, 1, 0x0E, 77, 0x123F, 人物[2].SP);
        状态 = 定位到命令(状态, 场景号, 段号, 命令) with
        {
            战场 = 状态.战场 with
            {
                进行中 = true,
                实例ID = Guid.Parse("51000000-0000-0000-0000-000000000001"),
                单位 = [活动二低HP, 活动二高HP, 超范围活动二, 活动一],
                原版地图占用表 = 原版战场占用表规则.建立空表(),
                临时全局值 = [new 命名整数状态("天气类别", 0)],
                动作阶段 = "剧本动作中",
            },
        };
        var 低HP最大值 = 特殊效果.计算最大HP(活动二低HP, 人物[0]);
        var 高HP最大值 = 特殊效果.计算最大HP(活动二高HP, 人物[1]);
        Assert.Equal(低HP最大值, 高HP最大值);
        Assert.True(低HP最大值 > 活动二低HP.HP);
        Assert.True(活动二高HP.HP > 高HP最大值);
        var 原随机 = 状态.随机数;

        var 单步 = 解释器.执行当前已装入命令(状态);

        Assert.Null(单步.错误);
        Assert.Equal(0x51, 单步.命令.指令号);
        var 结果 = 单步.状态;
        Assert.Equal("无", 结果.战场.动作阶段);
        var 新低HP = 结果.战场.单位.Single(项 => 项.记录号 == 0);
        var 新高HP = 结果.战场.单位.Single(项 => 项.记录号 == 114);
        Assert.Equal((0x08, 低HP最大值), (新低HP.原版行动状态位, 新低HP.HP));
        Assert.Equal((0x08, 高HP最大值), (新高HP.原版行动状态位, 新高HP.HP));
        Assert.Equal(0x1221, 新低HP.临时状态.Single(项 => 项.名称 == "异常状态位").值);
        Assert.Equal(0x1221, 新高HP.临时状态.Single(项 => 项.名称 == "异常状态位").值);
        Assert.Equal(7, 新低HP.临时状态.Single(项 => 项.名称 == "异常倒数:2").值);
        Assert.Equal(超范围活动二, 结果.战场.单位.Single(项 => 项.记录号 == 115));
        Assert.Equal(活动一, 结果.战场.单位.Single(项 => 项.记录号 == 1));
        断言完整随机相等(原随机, 结果.随机数);

        var 可保存结果 = 结果 with
        {
            战场 = 结果.战场 with
            {
                单位 = 结果.战场.单位.Where(项 => 项.记录号 <= 114).ToArray(),
            },
        };
        var 可保存快照 = 模组包Json.序列化(可保存结果);
        var 保存证据 = 写出EEX51状态并释放旧根(可保存快照, 模组);
        断言旧EEX51状态根已回收(保存证据.旧根);
        游戏状态 回读;
        try
        {
            var 读取 = 新引擎存档读取器.尝试读取(保存证据.存档文件, 模组);
            Assert.True(读取.成功, 读取.错误?.说明);
            回读 = Assert.IsType<游戏状态>(读取.状态);
        }
        finally
        {
            安全删除EEX51存档目录(保存证据.存档目录);
            Assert.False(Directory.Exists(保存证据.存档目录));
        }
        var 独立快照 = 模组包Json.反序列化<游戏状态>(保存证据.独立快照);
        Assert.True(游戏状态比较器.比较(独立快照, 回读).完全一致);
        断言完整随机相等(原随机, 回读.随机数);
        foreach (var 回读单位 in 回读.战场.单位.Where(项 => 项.记录号 is 0 or 114))
        {
            var 回读人物 = 回读.队伍与人物.人物.Single(
                项 => 项.静态人物号 == 回读单位.静态人物号);
            Assert.Equal(
                new 当前版本特殊效果规则(模组).计算最大HP(回读单位, 回读人物),
                回读单位.HP);
        }
    }

    [Fact]
    [Trait("类别", "真实模组")]
    public void 战场恢复行动权人物列表重排仍按静态人物号匹配()
    {
        var 模组 = 打开真实模组包()!;
        var 解释器 = new 第一阶段EEX解释器(模组);
        var 基础 = 新游戏状态工厂.建立(模组, 固定本局ID, 固定时间);
        var 目标人物 = 基础.队伍与人物.人物.Single(项 => 项.静态人物号 == 1) with
        {
            长期HP = 321,
        };
        var 重排人物 = 基础.队伍与人物.人物
            .Select(项 => 项.静态人物号 == 1 ? 目标人物 : 项)
            .Reverse()
            .ToArray();
        var 单位 = new 战场单位状态(
            0, 1, 战场阵营.我军, new 坐标(0, 0), 0, true, 1, 10, false,
            0, 1, -1, -1, -1, "0", null, null, 0, 目标人物.SP, 0,
            [new 命名整数状态("异常状态位", 0x1E)],
            原版活动类型: 2, 原版行动状态位: 0x06);
        var 状态 = 基础 with
        {
            队伍与人物 = 基础.队伍与人物 with { 人物 = 重排人物 },
            战场 = 基础.战场 with { 单位 = [单位], 动作阶段 = "剧本动作中" },
        };
        var 原随机 = 状态.随机数;

        var 结果 = 解释器.应用战场恢复行动权(状态);

        Assert.Equal(321, Assert.Single(结果.战场.单位).HP);
        Assert.Equal(0x00, Assert.Single(结果.战场.单位).原版行动状态位);
        Assert.Equal(0, Assert.Single(结果.战场.单位)
            .临时状态.Single(项 => 项.名称 == "异常状态位").值);
        断言完整随机相等(原随机, 结果.随机数);
    }

    [Fact]
    [Trait("类别", "真实模组")]
    public void 战场恢复行动权人物映射缺失或重复必须正式停止并报告且输入和随机不变()
    {
        var 模组 = 打开真实模组包()!;
        var 解释器 = new 第一阶段EEX解释器(模组);
        var (场景号, 段号, 命令) = 查找真实命令(
            模组.取得剧本("S_00.EEX"),
            项 => 项.指令号 == 0x51);
        var 基础 = 解释器.装入剧本(
            新游戏状态工厂.建立(模组, 固定本局ID, 固定时间),
            new 剧本请求(剧本类别.S战场, 0),
            "真实0x51唯一人物映射失败核对");
        var 单位 = new 战场单位状态(
            0, 0, 战场阵营.我军, new 坐标(0, 0), 0, true, 1, 10, false,
            0, 1, -1, -1, -1, "0", null, null, 0, 基础.队伍与人物.人物[0].SP, 0,
            [new 命名整数状态("异常状态位", 0x1E)],
            原版活动类型: 2, 原版行动状态位: 0x06);
        var 原随机 = 基础.随机数;

        foreach (var 人物 in new[]
        {
            基础.队伍与人物.人物.Select(项 => 项.静态人物号 == 0 ? 项 with { 静态人物号 = 200 } : 项).ToArray(),
            基础.队伍与人物.人物.Concat([基础.队伍与人物.人物[0]]).ToArray(),
        })
        {
            var 状态 = 定位到命令(
                基础 with { 队伍与人物 = 基础.队伍与人物 with { 人物 = 人物 } },
                场景号,
                段号,
                命令) with
            {
                战场 = 基础.战场 with { 单位 = [单位], 动作阶段 = "剧本动作中" },
            };
            var 输入JSON = 模组包Json.序列化(状态);

            var 单步 = 解释器.执行当前已装入命令(状态);

            Assert.Contains("必须唯一匹配", 单步.错误, StringComparison.Ordinal);
            Assert.Equal("数据错误", 单步.跟踪.结果);
            Assert.Equal(输入JSON, 模组包Json.序列化(单步.状态));
            断言完整随机相等(原随机, 单步.状态.随机数);

            var 推进 = 解释器.推进(状态, 最大命令数: 1);
            Assert.Equal(剧本推进结果类型.错误, 推进.类型);
            Assert.False(推进.状态.错误与诊断.可以继续运行);
            Assert.Equal("EEX解释器", 推进.状态.错误与诊断.最近错误系统);
            Assert.Contains("必须唯一匹配", 推进.状态.错误与诊断.最近错误说明, StringComparison.Ordinal);
            断言完整随机相等(原随机, 推进.状态.随机数);
        }
    }

    [Theory]
    [InlineData(3, 2, 0, true)]
    [InlineData(3, 4, 0, false)]
    [InlineData(3, 4, 1, true)]
    [InlineData(3, 3, 1, false)]
    [InlineData(3, 3, 2, true)]
    [InlineData(3, 4, 2, false)]
    [InlineData(3, 3, 3, true)]
    [InlineData(3, 4, 3, false)]
    [InlineData(3, 3, 65535, true)]
    [InlineData(257, 1, 2, true)]
    public void 回合条件仅区分大于等于和小于两个特殊操作码(
        int 对外回合,
        int 期望回合,
        int 操作码,
        bool 期望)
    {
        Assert.Equal(
            期望,
            第一阶段EEX解释器.比较原版回合条件(对外回合, 期望回合, 操作码));
    }

    private static readonly Guid 固定本局ID =
        Guid.Parse("71111111-1111-1111-1111-111111111111");
    private static readonly DateTimeOffset 固定时间 =
        new(2026, 7, 27, 18, 0, 0, TimeSpan.Zero);
    private static readonly int[] S10库一战利品号 = [91, 99, 135];

    [Fact]
    public void 战场实例ID固定向量跨文化稳定且非法输入拒绝()
    {
        var 本局ID = Guid.Parse("71111111-1111-1111-1111-111111111111");
        var 期望 = Guid.Parse("e8796bee-f7ed-8d88-a7e1-7ac440c93a75");
        var 原文化 = CultureInfo.CurrentCulture;
        var 原界面文化 = CultureInfo.CurrentUICulture;
        try
        {
            CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("ar-SA");
            CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo("ar-SA");
            Assert.Equal(期望, 第一阶段EEX解释器.建立战场实例ID(本局ID, 42));

            CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("en-US");
            CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo("en-US");
            Assert.Equal(期望, 第一阶段EEX解释器.建立战场实例ID(本局ID, 42));
        }
        finally
        {
            CultureInfo.CurrentCulture = 原文化;
            CultureInfo.CurrentUICulture = 原界面文化;
        }

        Assert.Equal(
            期望,
            第一阶段EEX解释器.建立战场实例ID(本局ID, 42));
        Assert.NotEqual(
            期望,
            第一阶段EEX解释器.建立战场实例ID(本局ID, 43));
        Assert.NotEqual(Guid.Empty, 期望);
        Assert.Equal('8', 期望.ToString("N")[12]);
        Assert.Contains(期望.ToString("N")[16], "89ab");
        Assert.Throws<ArgumentException>(
            () => 第一阶段EEX解释器.建立战场实例ID(Guid.Empty, 0));
        Assert.Throws<ArgumentOutOfRangeException>(
            () => 第一阶段EEX解释器.建立战场实例ID(本局ID, -1));
    }

    [Fact]
    public void R场景对象ID固定向量跨文化稳定且与战场实例域隔离()
    {
        var 本局ID = Guid.Parse("71111111-1111-1111-1111-111111111111");
        var 期望 = Guid.Parse("69171cfd-4c6d-8728-9021-ca18f6ed96ee");
        var 原文化 = CultureInfo.CurrentCulture;
        var 原界面文化 = CultureInfo.CurrentUICulture;
        try
        {
            CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("ar-SA");
            CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo("ar-SA");
            Assert.Equal(期望, 第一阶段EEX解释器.建立R场景对象ID(本局ID, 42));

            CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("en-US");
            CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo("en-US");
            Assert.Equal(期望, 第一阶段EEX解释器.建立R场景对象ID(本局ID, 42));
        }
        finally
        {
            CultureInfo.CurrentCulture = 原文化;
            CultureInfo.CurrentUICulture = 原界面文化;
        }

        Assert.Equal(期望, 第一阶段EEX解释器.建立R场景对象ID(本局ID, 42));
        Assert.NotEqual(期望, 第一阶段EEX解释器.建立R场景对象ID(本局ID, 43));
        Assert.NotEqual(
            第一阶段EEX解释器.建立战场实例ID(本局ID, 42),
            期望);
        Assert.NotEqual(Guid.Empty, 期望);
        Assert.Equal('8', 期望.ToString("N")[12]);
        Assert.Contains(期望.ToString("N")[16], "89ab");
        Assert.Throws<ArgumentException>(
            () => 第一阶段EEX解释器.建立R场景对象ID(Guid.Empty, 0));
        Assert.Throws<ArgumentOutOfRangeException>(
            () => 第一阶段EEX解释器.建立R场景对象ID(本局ID, -1));
    }

    [Fact]
    [Trait("类别", "真实模组")]
    public void R人物首次显示按命令前代次建立对象ID而重复显示和存档保留身份()
    {
        var 模组 = 打开真实模组包() ?? throw new InvalidOperationException();
        var 解释器 = new 第一阶段EEX解释器(模组);
        var (场景号, 段号, 命令) = 查找真实命令(
            模组.取得剧本("R_00.EEX"),
            项 => 项.指令号 == 0x30);
        var 状态 = 新游戏状态工厂.建立(模组, 固定本局ID, 固定时间);
        状态 = 解释器.装入剧本(
            状态,
            new 剧本请求(剧本类别.R剧情, 0),
            "0x30确定性R对象身份核对");
        状态 = 定位到命令(状态, 场景号, 段号, 命令) with
        {
            身份与版本 = 状态.身份与版本 with { 状态代次 = 42 },
        };
        var 原随机 = 状态.随机数;

        var 首次 = 解释器.执行当前已装入命令(状态);

        Assert.Null(首次.错误);
        var 人物号 = 命令.参数[0].数值!.Value;
        var 首次对象 = Assert.Single(
            首次.状态.R剧情场景.对象,
            项 => 项.静态人物号 == 人物号);
        Assert.Equal(
            第一阶段EEX解释器.建立R场景对象ID(固定本局ID, 42),
            首次对象.对象ID);
        Assert.Equal(43, 首次.状态.身份与版本.状态代次);
        断言完整随机相等(原随机, 首次.状态.随机数);

        var 重复输入 = 定位到命令(首次.状态, 场景号, 段号, 命令);
        var 重复 = 解释器.执行当前已装入命令(重复输入);

        Assert.Null(重复.错误);
        var 重复对象 = Assert.Single(
            重复.状态.R剧情场景.对象,
            项 => 项.静态人物号 == 人物号);
        Assert.Equal(首次对象.对象ID, 重复对象.对象ID);
        Assert.Equal(44, 重复.状态.身份与版本.状态代次);
        断言完整随机相等(原随机, 重复.状态.随机数);

        var 回读 = 写出销毁并读回R人物身份(重复.状态, 模组);
        Assert.Equal(
            重复对象.对象ID,
            Assert.Single(
                回读.R剧情场景.对象,
                项 => 项.静态人物号 == 人物号).对象ID);
        Assert.True(游戏状态比较器.比较(重复.状态, 回读).完全一致);
        断言完整随机相等(原随机, 回读.随机数);

        var 空身份对象 = 重复对象 with { 对象ID = Guid.Empty };
        var 空身份状态 = 重复.状态 with
        {
            R剧情场景 = 重复.状态.R剧情场景 with
            {
                对象 = 重复.状态.R剧情场景.对象
                    .Select(项 => 项.静态人物号 == 人物号 ? 空身份对象 : 项)
                    .ToArray(),
            },
        };
        var 异常 = Assert.Throws<游戏状态核对异常>(
            () => 游戏状态核对器.核对(空身份状态, 模组));
        Assert.Contains("对象ID", 异常.字段路径, StringComparison.Ordinal);
    }

    [Fact]
    [Trait("类别", "真实模组")]
    public void S00战斗初始化用命令前代次建立实例ID且保存和下一次初始化不重号()
    {
        var 模组 = 打开真实模组包() ?? throw new InvalidOperationException();
        var 装入态 = 第一阶段战斗控制器测试.建立S00首次推进前状态(模组);
        var 初始随机 = 模组包Json.序列化(装入态.随机数);
        var 解释器 = new 第一阶段EEX解释器(模组);

        var 首次 = 解释器.推进(装入态);
        Assert.NotEqual(剧本推进结果类型.错误, 首次.类型);
        var 首次初始化位置 = 首次.跟踪.ToList().FindIndex(项 => 项.指令号 == 0x44);
        Assert.True(首次初始化位置 >= 0, "S00首次推进没有执行正式0x44战斗初始化。");
        var 首次命令前代次 = checked(
            装入态.身份与版本.状态代次 + 首次初始化位置);
        var 首次实例ID = Assert.IsType<Guid>(首次.状态.战场.实例ID);
        Assert.Equal(
            第一阶段EEX解释器.建立战场实例ID(
                装入态.身份与版本.本局ID,
                首次命令前代次),
            首次实例ID);
        Assert.Equal(
            checked(装入态.身份与版本.状态代次 + 首次.跟踪.Count),
            首次.状态.身份与版本.状态代次);
        Assert.Equal(初始随机, 模组包Json.序列化(首次.状态.随机数));
        Assert.Equal(
            装入态.随机数.当前回合概率表,
            首次.状态.随机数.当前回合概率表);

        var 回读 = 存档回归工具.写出销毁并读回(
            首次.状态,
            模组,
            "S00确定性战场实例ID");
        Assert.Equal(首次实例ID, 回读.战场.实例ID);
        Assert.True(游戏状态比较器.比较(首次.状态, 回读).完全一致);

        var 再装入态 = 解释器.装入剧本(
            回读,
            new 剧本请求(剧本类别.S战场, 0),
            "验证下一次正式0x44使用不同命令前代次");
        var 再次随机 = 模组包Json.序列化(再装入态.随机数);
        var 再次 = 解释器.推进(再装入态);
        Assert.NotEqual(剧本推进结果类型.错误, 再次.类型);
        var 再次初始化位置 = 再次.跟踪.ToList().FindIndex(项 => 项.指令号 == 0x44);
        Assert.True(再次初始化位置 >= 0, "S00再次推进没有执行正式0x44战斗初始化。");
        var 再次命令前代次 = checked(
            再装入态.身份与版本.状态代次 + 再次初始化位置);
        var 再次实例ID = Assert.IsType<Guid>(再次.状态.战场.实例ID);
        Assert.Equal(
            第一阶段EEX解释器.建立战场实例ID(
                再装入态.身份与版本.本局ID,
                再次命令前代次),
            再次实例ID);
        Assert.NotEqual(首次实例ID, 再次实例ID);
        Assert.Equal(再次随机, 模组包Json.序列化(再次.状态.随机数));
        Assert.Equal(
            再装入态.随机数.当前回合概率表,
            再次.状态.随机数.当前回合概率表);
    }

    [Fact]
    [Trait("类别", "真实模组")]
    public void S19给未部署人物设置装备不会阻断开战()
    {
        var 模组 = 打开真实模组包();
        if (模组 is null)
        {
            return;
        }

        var 解释器 = new 第一阶段EEX解释器(模组);
        var 状态 = 新游戏状态工厂.建立(模组, 固定本局ID, 固定时间);
        var 出战人物 = Enumerable.Range(0, 13).ToArray();
        var 人物 = 状态.队伍与人物.人物
            .Select(项 => 出战人物.Contains(项.静态人物号)
                ? 项 with { 加入状态 = 人物加入状态.已加入 }
                : 项)
            .ToArray();
        状态 = 状态 with
        {
            队伍与人物 = 状态.队伍与人物 with
            {
                当前队伍人物号 = 出战人物,
                人物 = 人物,
            },
        };
        状态 = 解释器.装入剧本(
            状态,
            new 剧本请求(剧本类别.S战场, 19),
            "核对S19缺席人物装备设定");

        var 结果 = 解释器.推进(状态);
        for (var i = 0;
             i < 300
             && 结果.类型 == 剧本推进结果类型.等待
             && 结果.状态.剧本解释器.当前命令全局序号 <= 33;
             i += 1)
        {
            结果 = 解释器.推进(结果.状态, 建立普通测试输入(结果.等待!));
        }

        Assert.NotEqual(剧本推进结果类型.错误, 结果.类型);
        Assert.True(结果.状态.剧本解释器.当前命令全局序号 > 33);
        Assert.DoesNotContain(结果.状态.战场.单位, 项 => 项.静态人物号 == 169);
    }

    [Fact]
    [Trait("类别", "真实模组")]
    public void R10杨过离队的状态255按原程序执行而不是未知值()
    {
        var 模组 = 打开真实模组包();
        if (模组 is null)
        {
            return;
        }

        var 解释器 = new 第一阶段EEX解释器(模组);
        var 状态 = 新游戏状态工厂.建立(模组, 固定本局ID, 固定时间);
        状态 = 解释器.装入剧本(
            状态,
            new 剧本请求(剧本类别.R剧情, 10),
            "核对R10杨过离队");
        var 布尔变量 = 状态.全局剧情.布尔变量.ToArray();
        foreach (var 编号 in Enumerable.Range(208, 7))
        {
            布尔变量[编号] = true;
        }
        var 人物 = 状态.队伍与人物.人物.ToArray();
        人物[5] = 人物[5] with { 加入状态 = 人物加入状态.已加入 };
        状态 = 状态 with
        {
            全局剧情 = 状态.全局剧情 with { 布尔变量 = 布尔变量 },
            队伍与人物 = 状态.队伍与人物 with
            {
                当前队伍人物号 = [5],
                人物 = 人物,
            },
            界面与输入 = 状态.界面与输入 with { 当前目标人物号 = 1000 },
        };
        状态 = 解释器.开始场景(状态, 6, 148, "直接执行R10第148段");

        var 结果 = 跑完当前场景(解释器, 状态);

        Assert.NotEqual(剧本推进结果类型.错误, 结果.类型);
        Assert.True(结果.状态.剧本解释器.当前命令全局序号 > 4204);
        Assert.Equal(人物加入状态.未加入, 结果.状态.队伍与人物.人物[5].加入状态);
        Assert.DoesNotContain(5, 结果.状态.队伍与人物.当前队伍人物号);
        游戏状态核对器.核对(结果.状态, 模组);
    }

    [Fact]
    [Trait("类别", "真实模组")]
    public void S10可选队友缺席时转向和移动演出继续执行()
    {
        var 模组 = 打开真实模组包();
        if (模组 is null)
        {
            return;
        }

        var 解释器 = new 第一阶段EEX解释器(模组);
        var 状态 = 新游戏状态工厂.建立(模组, 固定本局ID, 固定时间);
        var 出战人物 = new[] { 0, 1, 2, 3, 4, 8, 10, 13, 18 };
        var 人物 = 状态.队伍与人物.人物
            .Select(项 => 出战人物.Contains(项.静态人物号)
                ? 项 with { 加入状态 = 人物加入状态.已加入 }
                : 项)
            .ToArray();
        状态 = 状态 with
        {
            队伍与人物 = 状态.队伍与人物 with
            {
                当前队伍人物号 = 出战人物,
                人物 = 人物,
            },
        };
        状态 = 解释器.装入剧本(
            状态,
            new 剧本请求(剧本类别.S战场, 10),
            "核对S10缺席人物转向");

        var 结果 = 解释器.推进(状态);
        for (var i = 0;
             i < 200
             && 结果.类型 == 剧本推进结果类型.等待
             && 结果.状态.剧本解释器.当前命令全局序号 <= 73;
             i += 1)
        {
            结果 = 解释器.推进(结果.状态, 建立普通测试输入(结果.等待!));
        }

        Assert.NotEqual(剧本推进结果类型.错误, 结果.类型);
        Assert.True(结果.状态.剧本解释器.当前命令全局序号 > 73);
        Assert.DoesNotContain(结果.状态.战场.单位, 项 => 项.静态人物号 == 19);
        var 胡青牛 = Assert.Single(结果.状态.战场.单位, 项 => 项.静态人物号 == 18);
        Assert.Equal(new 坐标(9, 18), 胡青牛.坐标);
        Assert.False(胡青牛.在场);
        Assert.Equal((byte)3, 胡青牛.原版活动类型);
        Assert.False(胡青牛.隐藏);
        var 地图 = 第一阶段战场地图.读取(模组, 结果.状态.战场.地图号);
        Assert.Equal(
            原版战场占用表规则.空记录,
            原版战场占用表规则.读取(
                结果.状态.战场.原版地图占用表,
                地图.宽,
                地图.高,
                胡青牛.坐标));

        游戏状态核对器.核对(结果.状态, 模组);
    }

    [Fact]
    [Trait("类别", "真实模组")]
    public void R13从开场经塞外和大都城郊进入绿柳山庄()
    {
        var 模组 = 打开真实模组包();
        if (模组 is null)
        {
            return;
        }

        var 解释器 = new 第一阶段EEX解释器(模组);
        var 状态 = 新游戏状态工厂.建立(模组, 固定本局ID, 固定时间);
        状态 = 解释器.装入剧本(
            状态,
            new 剧本请求(剧本类别.R剧情, 13),
            "核对R13主线路径");
        for (var 场景号 = 1; 场景号 <= 6; 场景号 += 1)
        {
            if (场景号 > 1)
            {
                状态 = 解释器.开始场景(
                    状态,
                    场景号,
                    触发来源: $"核对R13开场场景{场景号}");
            }

            var 完成 = 跑完当前场景(解释器, 状态);
            Assert.Equal(剧本推进结果类型.场景结束, 完成.类型);
            状态 = 完成.状态;
        }

        Assert.True(状态.R剧情场景.自由R取得控制权);

        var 派发器 = new 自由R事件派发器(解释器);
        状态 = 刷新并完成(派发器, 状态);
        Assert.Equal("塞外", 状态.R剧情场景.场所名);
        要求可点击(状态, 924, "塞外的大都城入口");

        状态 = 点击并完成(派发器, 状态, 924).状态;
        状态 = 刷新并完成(派发器, 状态);
        要求可点击(状态, 814, "大都城郊入口");

        状态 = 点击并完成(派发器, 状态, 814).状态;
        状态 = 刷新并完成(派发器, 状态);
        要求可点击(状态, 799, "绿柳山庄入口");

        var 进入山庄 = 点击并完成(派发器, 状态, 799);
        Assert.NotEqual(剧本推进结果类型.错误, 进入山庄.类型);
        Assert.Contains(
            进入山庄.状态.战场.临时全局值,
            项 => 项.名称 == "出场限制:启用" && 项.值 == 1);
    }

    [Fact]
    [Trait("类别", "真实模组")]
    public void R13进入绿柳山庄会当场询问而不读取旧选择()
    {
        var 模组 = 打开真实模组包();
        if (模组 is null)
        {
            return;
        }

        var 解释器 = new 第一阶段EEX解释器(模组);
        var 状态 = 新游戏状态工厂.建立(模组, 固定本局ID, 固定时间);
        状态 = 解释器.装入剧本(
            状态,
            new 剧本请求(剧本类别.R剧情, 13),
            "核对R13绿柳山庄询问");
        状态 = 状态 with
        {
            全局剧情 = 状态.全局剧情 with { 上次选择结果 = 2 },
            剧本解释器 = 状态.剧本解释器 with { 上次选择结果 = 2 },
            界面与输入 = 状态.界面与输入 with { 当前目标人物号 = 9 },
        };
        状态 = 解释器.开始场景(状态, 7, 8, "直接执行R13第8段");

        var 结果 = 解释器.推进(状态);
        for (var i = 0;
             i < 20
             && 结果.类型 == 剧本推进结果类型.等待
             && 结果.等待?.指令号 != 0x04;
             i += 1)
        {
            结果 = 解释器.推进(结果.状态, 建立普通测试输入(结果.等待!));
        }

        Assert.Equal(剧本推进结果类型.等待, 结果.类型);
        Assert.Equal(0x04, 结果.等待?.指令号);
        Assert.Collection(
            结果.等待?.选项 ?? [],
            项 => Assert.Equal("是", 项),
            项 => Assert.Equal("否", 项));

        结果 = 解释器.推进(
            结果.状态,
            new 剧本输入(结果.等待!.任务ID, 选择位置: 0));
        while (结果.类型 == 剧本推进结果类型.等待)
        {
            结果 = 解释器.推进(结果.状态, 建立普通测试输入(结果.等待!));
        }

        Assert.NotEqual(剧本推进结果类型.错误, 结果.类型);
        Assert.Equal(1, 结果.状态.全局剧情.上次选择结果);
        Assert.Contains(
            结果.状态.战场.临时全局值,
            项 => 项.名称 == "出场限制:启用" && 项.值 == 1);
    }

    [Fact]
    [Trait("类别", "真实模组")]
    public void R12无人物的加入测试不读越界内存()
    {
        var 模组 = 打开真实模组包();
        if (模组 is null)
        {
            return;
        }

        var 解释器 = new 第一阶段EEX解释器(模组);
        var 状态 = 新游戏状态工厂.建立(模组, 固定本局ID, 固定时间);
        // 真实流程在R_00序号72至74建立人物0姓名别名；本测试直接跳到R_12，
        // 必须补齐同一前置状态，不能让人工测试入口制造原版流程中不存在的坏状态。
        状态 = 第一阶段EEX解释器.执行变量运算核心(状态, 1, 0, 2, 0, 0x004CEA00);
        状态 = 第一阶段EEX解释器.执行变量运算核心(状态, 1, 0, 2, 1, 0);
        状态 = 第一阶段EEX解释器.执行变量运算核心(状态, 1, 0, 0, 0, 8);
        状态 = 解释器.装入剧本(
            状态,
            new 剧本请求(剧本类别.R剧情, 12),
            "核对R12无人物加入测试");
        状态 = 解释器.开始场景(状态, 1, 1, "直接执行R12开场");

        var 结果 = 解释器.推进(状态);
        var 看到令狐冲台词 = false;
        for (var i = 0;
             i < 500
             && 结果.类型 == 剧本推进结果类型.等待
             && 结果.状态.剧本解释器.当前命令全局序号 <= 168;
             i += 1)
        {
            看到令狐冲台词 |= 结果.等待?.文字?.Contains("当日师父说的大事", StringComparison.Ordinal) == true;
            结果 = 解释器.推进(结果.状态, 建立普通测试输入(结果.等待!));
        }

        Assert.True(
            结果.类型 != 剧本推进结果类型.错误,
            结果.状态.错误与诊断.最近错误说明);
        Assert.True(结果.状态.剧本解释器.当前命令全局序号 > 168);
        Assert.True(看到令狐冲台词);
    }

    [Fact]
    [Trait("类别", "真实模组")]
    public void S12过场换位遇到占用时按原版选择上方空格()
    {
        var 模组 = 打开真实模组包();
        if (模组 is null)
        {
            return;
        }

        var 解释器 = new 第一阶段EEX解释器(模组);
        var 状态 = 新游戏状态工厂.建立(模组, 固定本局ID, 固定时间);
        var 出战人物 = Enumerable.Range(0, 13).ToArray();
        var 人物 = 状态.队伍与人物.人物
            .Select(项 => 出战人物.Contains(项.静态人物号)
                ? 项 with { 加入状态 = 人物加入状态.已加入 }
                : 项)
            .ToArray();
        状态 = 状态 with
        {
            队伍与人物 = 状态.队伍与人物 with
            {
                当前队伍人物号 = 出战人物,
                人物 = 人物,
            },
        };
        状态 = 解释器.装入剧本(
            状态,
            new 剧本请求(剧本类别.S战场, 12),
            "核对S12过场换位");

        var 结果 = 解释器.推进(状态);
        for (var i = 0;
             i < 1000
             && 结果.类型 == 剧本推进结果类型.等待
             && 结果.状态.剧本解释器.当前命令全局序号 < 178;
             i += 1)
        {
            结果 = 解释器.推进(结果.状态, 建立普通测试输入(结果.等待!));
        }

        Assert.NotEqual(剧本推进结果类型.错误, 结果.类型);
        Assert.Equal(178, 结果.状态.剧本解释器.当前命令全局序号);
        Assert.Equal(剧本等待类型.R人物移动, 结果.等待?.类型);
        Assert.True(结果.状态.剧本解释器.等待数据?.路径.Count > 1);
        Assert.NotNull(结果.状态.剧本解释器.等待数据?.战场记录号);
        Assert.Equal(
            结果.状态.剧本解释器.等待数据?.目标,
            结果.状态.剧本解释器.等待数据?.路径[^1]);
        var 尹志平 = 结果.状态.战场.单位.Single(项 => 项.静态人物号 == 591);
        var 赵志敬 = 结果.状态.战场.单位.Single(项 => 项.静态人物号 == 592);
        Assert.Equal(new 坐标(11, 12), 尹志平.坐标);
        Assert.Equal(new 坐标(12, 12), 赵志敬.坐标);

        var 地图 = 第一阶段战场地图.读取(模组, 结果.状态.战场.地图号);
        Assert.Equal(尹志平.记录号, 原版战场占用表规则.读取(
            结果.状态.战场.原版地图占用表,
            地图.宽,
            地图.高,
            尹志平.坐标));
        Assert.Equal(赵志敬.记录号, 原版战场占用表规则.读取(
            结果.状态.战场.原版地图占用表,
            地图.宽,
            地图.高,
            赵志敬.坐标));
        Assert.Equal(原版战场占用表规则.空记录, 原版战场占用表规则.读取(
            结果.状态.战场.原版地图占用表,
            地图.宽,
            地图.高,
            new 坐标(11, 13)));
    }

    [Fact]
    [Trait("类别", "真实模组")]
    public void S12动作负一按原版直接越过且不生成等待或表现()
    {
        var 模组 = 打开真实模组包();
        if (模组 is null)
        {
            return;
        }

        var 解释器 = new 第一阶段EEX解释器(模组);
        var 状态 = 新游戏状态工厂.建立(模组, 固定本局ID, 固定时间);
        var 出战人物 = Enumerable.Range(0, 13).ToArray();
        var 人物 = 状态.队伍与人物.人物
            .Select(项 => 出战人物.Contains(项.静态人物号)
                ? 项 with { 加入状态 = 人物加入状态.已加入 }
                : 项)
            .ToArray();
        状态 = 状态 with
        {
            队伍与人物 = 状态.队伍与人物 with
            {
                当前队伍人物号 = 出战人物,
                人物 = 人物,
            },
        };
        状态 = 解释器.装入剧本(
            状态,
            new 剧本请求(剧本类别.S战场, 12),
            "核对S12动作负一哨兵");

        var 结果 = 解释器.推进(状态);
        for (var i = 0;
             i < 1000
             && 结果.类型 == 剧本推进结果类型.等待
             && 结果.等待?.命令全局序号 != 71;
             i += 1)
        {
            结果 = 解释器.推进(结果.状态, 建立普通测试输入(结果.等待!));
        }

        Assert.Equal(71, 结果.等待?.命令全局序号);
        var 表现数 = 结果.状态.战场.表现事件.Count;
        结果 = 解释器.推进(结果.状态, 建立普通测试输入(结果.等待!));

        // 72号命令是动作-1；原版直接成功返回，所以应当立刻到73号移动等待。
        Assert.Equal(剧本推进结果类型.等待, 结果.类型);
        Assert.Equal(73, 结果.等待?.命令全局序号);
        Assert.Equal(剧本等待类型.R人物移动, 结果.等待?.类型);
        Assert.Equal(表现数, 结果.状态.战场.表现事件.Count);
    }

    [Theory]
    [InlineData(-1, true)]
    [InlineData(0, false)]
    [InlineData(1, true)]
    [InlineData(2, false)]
    [InlineData(65537, true)]
    public void 战场动作延迟先按WORD处理且只有一为真(int 原始值, bool 期望) =>
        Assert.Equal(期望, 第一阶段EEX解释器.解释原版战场动作延迟(原始值));

    [Fact]
    [Trait("类别", "真实模组")]
    public void S12战前移动完成后正式战场没有重叠单位()
    {
        var 模组 = 打开真实模组包();
        if (模组 is null)
        {
            return;
        }

        var 解释器 = new 第一阶段EEX解释器(模组);
        var 初始 = 新游戏状态工厂.建立(模组, 固定本局ID, 固定时间);
        var 出战人物 = Enumerable.Range(0, 13).ToArray();
        var 人物 = 初始.队伍与人物.人物
            .Select(项 => 出战人物.Contains(项.静态人物号)
                ? 项 with { 加入状态 = 人物加入状态.已加入 }
                : 项)
            .ToArray();
        var 状态 = 初始 with
        {
            队伍与人物 = 初始.队伍与人物 with
            {
                当前队伍人物号 = 出战人物,
                人物 = 人物,
            },
        };
        状态 = 解释器.装入剧本(
            状态,
            new 剧本请求(剧本类别.S战场, 12),
            "核对S12正式开战");

        var 结果 = 解释器.推进(状态);
        for (var i = 0;
             i < 2000
             && 结果.类型 == 剧本推进结果类型.等待;
             i += 1)
        {
            结果 = 解释器.推进(结果.状态, 建立普通测试输入(结果.等待!));
        }

        Assert.Equal(剧本推进结果类型.场景结束, 结果.类型);
        Assert.Equal("战场展示完成", 结果.状态.战场.阶段);
        Assert.Equal(0, 结果.状态.战场.回合);

        var 协调器 = new 第一阶段战场回合协调器(解释器);
        结果 = 协调器.推进(结果.状态);
        for (var i = 0;
             i < 2000
             && 结果.类型 == 剧本推进结果类型.等待;
             i += 1)
        {
            结果 = 协调器.推进(结果.状态, 建立普通测试输入(结果.等待!));
        }

        Assert.Equal(剧本推进结果类型.场景结束, 结果.类型);
        Assert.Equal(1, 结果.状态.战场.回合);
        Assert.Equal((byte)0, 结果.状态.战场.原版回合阶段);
        Assert.Equal("等待玩家选择", 结果.状态.战场.阶段);
        Assert.Null(结果.状态.战场.战场回合阶段S);
        Assert.DoesNotContain(
            结果.状态.战场.单位
                .Where(项 => 项.参与战场)
                .GroupBy(项 => 项.坐标),
            组 => 组.Count() > 1);
    }

    [Fact]
    [Trait("类别", "真实模组")]
    public void S01战前允许互斥入队人物缺席时跳过纯表现动作()
    {
        var 模组 = 打开真实模组包();
        if (模组 is null)
        {
            return;
        }

        var 解释器 = new 第一阶段EEX解释器(模组);
        var 初始 = 新游戏状态工厂.建立(模组, 固定本局ID, 固定时间);
        var 人物 = 初始.队伍与人物.人物
            .Select(项 => 项.静态人物号 is 0 or 1 or 4
                ? 项 with { 加入状态 = 人物加入状态.已加入 }
                : 项)
            .ToArray();
        var 状态 = 初始 with
        {
            队伍与人物 = 初始.队伍与人物 with
            {
                当前队伍人物号 = [0, 1, 4],
                人物 = 人物,
            },
        };
        状态 = 解释器.装入剧本(状态, new 剧本请求(剧本类别.S战场, 1), "S01互斥人物回归");
        var 结果 = 解释器.推进(状态);
        for (var i = 0; i < 300 && 结果.类型 == 剧本推进结果类型.等待; i += 1)
        {
            结果 = 解释器.推进(结果.状态, 建立普通测试输入(结果.等待!));
        }

        Assert.NotEqual(剧本推进结果类型.错误, 结果.类型);
        Assert.True(结果.状态.剧本解释器.当前命令全局序号 > 41);
        Assert.DoesNotContain(结果.状态.战场.单位, 项 => 项.静态人物号 == 12);
    }
    [Fact]
    [Trait("类别", "真实模组")]
    public void 命令目录覆盖全部真实剧本指令且自身不重复()
    {
        var 模组 = 打开真实模组包();
        if (模组 is null)
        {
            return;
        }

        var 真实 = 模组.剧本文件
            .SelectMany(文件 => 模组.取得剧本(文件).命令种类)
            .Distinct()
            .Order()
            .ToArray();
        var 目录 = 第一阶段命令目录.全部
            .Select(项 => 项.指令号)
            .Order()
            .ToArray();

        Assert.Equal(100, 目录.Length);
        Assert.All(真实, 指令号 => Assert.Contains(指令号, 目录));
        Assert.Equal(目录.Length, 目录.Distinct().Count());
    }

    [Fact]
    [Trait("类别", "真实模组")]
    public void R00开场真实执行到第一个延时并保存准确位置()
    {
        var 模组 = 打开真实模组包();
        if (模组 is null)
        {
            return;
        }

        var 初始 = 新游戏状态工厂.建立(模组, 固定本局ID, 固定时间);
        var 结果 = new 第一阶段EEX解释器(模组).推进(初始);

        Assert.Equal(剧本推进结果类型.等待, 结果.类型);
        Assert.NotNull(结果.等待);
        Assert.Equal(剧本等待类型.延时, 结果.等待!.类型);
        Assert.Equal(13, 结果.等待.命令全局序号);
        Assert.Equal(10, 结果.状态.剧本解释器.等待数据!.剩余兼容时间格);
        Assert.Equal(50, 结果.状态.全局剧情.红蓝条);
        Assert.Contains(0, 结果.状态.队伍与人物.当前队伍人物号);
        游戏状态核对器.核对(结果.状态, 模组);
    }

    [Fact]
    [Trait("类别", "真实模组")]
    public void 南汉末年开场使用原游戏同一张骑兵背景()
    {
        var 模组 = 打开真实模组包();
        if (模组 is null)
        {
            return;
        }

        var 解释器 = new 第一阶段EEX解释器(模组);
        var 状态 = 新游戏状态工厂.建立(模组, 固定本局ID, 固定时间);
        for (var 场景号 = 1; 场景号 <= 2; 场景号 += 1)
        {
            var 完成 = 跑完当前场景(解释器, 状态);
            Assert.Equal(剧本推进结果类型.场景结束, 完成.类型);
            状态 = 解释器.开始场景(
                完成.状态,
                场景号 + 1,
                触发来源: "核对开场骑兵背景");
        }

        var 结果 = 解释器.推进(状态);
        for (var i = 0; i < 100 && 结果.等待?.文字?.StartsWith("南汉末年", StringComparison.Ordinal) != true; i += 1)
        {
            var 等待 = 结果.等待
                ?? throw new Xunit.Sdk.XunitException($"到达开场文字前意外停止：{结果.类型}");
            结果 = 解释器.推进(结果.状态, 建立普通测试输入(等待));
        }

        Assert.Equal(剧本等待类型.文字, 结果.等待!.类型);
        Assert.StartsWith("南汉末年", 结果.等待.文字, StringComparison.Ordinal);
        Assert.Equal(R背景类别.外场景, 结果.状态.R剧情场景.背景类别);
        Assert.Equal(9, 结果.状态.R剧情场景.背景原编号);
    }

    [Fact]
    [Trait("类别", "真实模组")]
    public void 延时状态回读后与不中断路线停在同一个文字边界()
    {
        var 模组 = 打开真实模组包();
        if (模组 is null)
        {
            return;
        }

        var 解释器 = new 第一阶段EEX解释器(模组);
        var 初始 = 新游戏状态工厂.建立(模组, 固定本局ID, 固定时间);
        var 延时 = 解释器.推进(初始);
        var 直接继续 = 解释器.推进(
            延时.状态,
            new 剧本输入(延时.等待!.任务ID, 经过兼容时间格: 10));

        var 回读 = 存档回归工具.写出销毁并读回(
            延时.状态,
            模组,
            "R00延时等待");
        游戏状态核对器.核对(回读, 模组);
        var 回读继续 = 解释器.推进(
            回读,
            new 剧本输入(回读.剧本解释器.等待任务ID!.Value, 经过兼容时间格: 10));

        Assert.Equal(剧本等待类型.文字, 直接继续.等待!.类型);
        Assert.Equal(14, 直接继续.等待.命令全局序号);
        Assert.True(游戏状态比较器.比较(直接继续.状态, 回读继续.状态).完全一致);
    }

    [Fact]
    [Trait("类别", "真实模组")]
    public void 文字翻页位置进入正式状态并能保存读回()
    {
        var 模组 = 打开真实模组包();
        if (模组 is null)
        {
            return;
        }

        var 解释器 = new 第一阶段EEX解释器(模组);
        var 延时 = 解释器.推进(
            新游戏状态工厂.建立(模组, 固定本局ID, 固定时间));
        var 文字 = 解释器.推进(
            延时.状态,
            new 剧本输入(延时.等待!.任务ID, 经过兼容时间格: long.MaxValue));
        var 分页状态 = 文字.状态 with
        {
            剧本解释器 = 文字.状态.剧本解释器 with
            {
                等待数据 = 文字.状态.剧本解释器.等待数据! with
                {
                    输入文本 = "&甲\n第一页\n&乙\n第二页",
                },
            },
        };

        var 第二页 = 解释器.推进(
            分页状态,
            new 剧本输入(文字.等待!.任务ID, 翻到下一页: true));

        Assert.Equal(剧本推进结果类型.等待, 第二页.类型);
        Assert.Equal(剧本等待类型.文字, 第二页.等待!.类型);
        Assert.Equal(1, 第二页.状态.剧本解释器.等待数据!.当前页);
        var 回读 = 存档回归工具.写出销毁并读回(
            第二页.状态,
            模组,
            "R00文字第二页");
        Assert.Equal(1, 回读.剧本解释器.等待数据!.当前页);
        Assert.True(游戏状态比较器.比较(第二页.状态, 回读).完全一致);
    }

    [Fact]
    [Trait("类别", "真实模组")]
    public void 开场可以按真实命令顺序推进到第一个选择框()
    {
        var 模组 = 打开真实模组包();
        if (模组 is null)
        {
            return;
        }

        var 解释器 = new 第一阶段EEX解释器(模组);
        var 结果 = 解释器.推进(
            新游戏状态工厂.建立(模组, 固定本局ID, 固定时间));
        for (var i = 0; i < 20 && 结果.等待?.类型 != 剧本等待类型.选择; i += 1)
        {
            var 等待 = 结果.等待
                ?? throw new Xunit.Sdk.XunitException($"第{i}步没有等待请求：{结果.类型}");
            var 输入 = 等待.类型 switch
            {
                剧本等待类型.延时 => new 剧本输入(
                    等待.任务ID,
                    经过兼容时间格: long.MaxValue),
                剧本等待类型.文字 => new 剧本输入(等待.任务ID, 已确认: true),
                _ => throw new Xunit.Sdk.XunitException($"提前遇到等待{等待.类型}。"),
            };
            结果 = 解释器.推进(结果.状态, 输入);
        }

        Assert.Equal(剧本等待类型.选择, 结果.等待!.类型);
        Assert.Equal(22, 结果.等待.命令全局序号);
        Assert.Equal(["内力雄厚型", "身体敏捷型", "勇猛好斗型"], 结果.等待.选项);
    }

    [Fact]
    [Trait("类别", "真实模组")]
    public void R00前两个真实场景可以按默认输入完整跑完()
    {
        var 模组 = 打开真实模组包();
        if (模组 is null)
        {
            return;
        }

        var 解释器 = new 第一阶段EEX解释器(模组);
        var 状态 = 新游戏状态工厂.建立(模组, 固定本局ID, 固定时间);
        var 第一场景 = 跑完当前场景(解释器, 状态);
        if (第一场景.类型 != 剧本推进结果类型.场景结束)
        {
            throw new Xunit.Sdk.XunitException(第一场景.状态.错误与诊断.最近错误说明);
        }
        Assert.Contains(
            第一场景.状态.全局剧情.全局兼容状态,
            项 => 项.名称 == "整数变量:4094");

        状态 = 解释器.开始场景(第一场景.状态, 2, 触发来源: "测试进入姓名场景");
        var 第二场景 = 跑完当前场景(解释器, 状态);
        if (第二场景.类型 != 剧本推进结果类型.场景结束)
        {
            throw new Xunit.Sdk.XunitException(第二场景.状态.错误与诊断.最近错误说明);
        }
        Assert.Equal("金权", 第二场景.状态.队伍与人物.人物[0].姓名);

        var 当前 = 第二场景.状态;
        for (var 场景号 = 3; 场景号 <= 4; 场景号 += 1)
        {
            当前 = 解释器.开始场景(当前, 场景号, 触发来源: $"测试进入场景{场景号}");
            var 完成 = 跑完当前场景(解释器, 当前);
            if (完成.类型 != 剧本推进结果类型.场景结束)
            {
                throw new Xunit.Sdk.XunitException(完成.状态.错误与诊断.最近错误说明);
            }

            当前 = 完成.状态;
        }

        当前 = 解释器.开始场景(当前, 5, 1, "测试进入自由R");
        var 自由R入口 = 跑完当前场景(解释器, 当前);
        if (自由R入口.类型 != 剧本推进结果类型.场景结束)
        {
            throw new Xunit.Sdk.XunitException(自由R入口.状态.错误与诊断.最近错误说明);
        }

        Assert.True(自由R入口.状态.R剧情场景.自由R取得控制权);
    }

    [Fact]
    [Trait("类别", "真实模组")]
    public void R00获得物品会先显示原版得到提示再继续剧情()
    {
        var 模组 = 打开真实模组包();
        if (模组 is null)
        {
            return;
        }

        var 解释器 = new 第一阶段EEX解释器(模组);
        var 状态 = 新游戏状态工厂.建立(模组, 固定本局ID, 固定时间);
        for (var 场景号 = 1; 场景号 <= 3; 场景号 += 1)
        {
            var 完成 = 跑完当前场景(解释器, 状态);
            Assert.Equal(剧本推进结果类型.场景结束, 完成.类型);
            状态 = 解释器.开始场景(
                完成.状态,
                场景号 + 1,
                触发来源: "核对获得物品提示");
        }

        var 结果 = 解释器.推进(状态);
        var 经过等待 = new List<string>();
        for (var i = 0; i < 500 && 结果.等待?.用途 != "获得物品"; i += 1)
        {
            var 等待 = 结果.等待
                ?? throw new Xunit.Sdk.XunitException(
                    $"到达获得物品提示前意外停止：{结果.类型}；"
                    + $"当前位置={结果.状态.剧本解释器.场景号}/"
                    + $"{结果.状态.剧本解释器.当前命令全局序号}；"
                    + $"最近等待={string.Join(',', 经过等待.TakeLast(8))}");
            经过等待.Add($"{等待.命令全局序号}:{等待.用途}");
            结果 = 解释器.推进(结果.状态, 建立普通测试输入(等待));
        }

        Assert.Equal(剧本推进结果类型.等待, 结果.类型);
        Assert.Equal(剧本等待类型.文字, 结果.等待?.类型);
        Assert.Equal("获得物品", 结果.等待?.用途);
        Assert.Equal("得到了玉真散！", 结果.等待?.文字);
        Assert.Contains(
            结果.状态.背包和金钱.物品,
            项 => 项.物品号 == 87 && 项.数量 == 1);

        var 确认后 = 解释器.推进(结果.状态, 建立普通测试输入(结果.等待!));
        Assert.Contains(
            确认后.状态.背包和金钱.物品,
            项 => 项.物品号 == 87 && 项.数量 == 1);
    }

    [Fact]
    [Trait("类别", "真实模组")]
    public void 剧本发放物品到255后静默饱和而不打断剧情()
    {
        var 模组 = 打开真实模组包();
        if (模组 is null)
        {
            return;
        }

        var 解释器 = new 第一阶段EEX解释器(模组);
        var (场景号, 段号, 命令) = 查找真实命令(
            模组.取得剧本("R_00.EEX"),
            项 => 项.指令号 == 0x3D && 项.参数[0].数值 == 87);
        var 状态 = 新游戏状态工厂.建立(模组, 固定本局ID, 固定时间);
        状态 = 解释器.装入剧本(
            状态,
            new 剧本请求(剧本类别.R剧情, 0),
            "物品255饱和规则定向核对");
        状态 = 定位到命令(
            状态 with
            {
                背包和金钱 = 状态.背包和金钱 with
                {
                    物品 = [new 物品数量状态(87, 255)],
                },
            },
            场景号,
            段号,
            命令);

        var 结果 = 解释器.推进(状态, 最大命令数: 1);

        Assert.Equal(剧本推进结果类型.等待, 结果.类型);
        Assert.Equal("获得物品", 结果.等待?.用途);
        Assert.Equal(255, 结果.状态.背包和金钱.物品.Single(项 => 项.物品号 == 87).数量);
    }

    [Fact]
    [Trait("类别", "真实模组")]
    public void 自由R刷新会真实执行全部事件段并建立江南地图()
    {
        var 模组 = 打开真实模组包();
        if (模组 is null)
        {
            return;
        }

        var 解释器 = new 第一阶段EEX解释器(模组);
        var 自由R状态 = 跑到自由R(解释器, 模组);
        var 派发器 = new 自由R事件派发器(解释器);
        var 结果 = 跑完自由R扫描(派发器, 派发器.开始刷新(自由R状态));

        Assert.Equal(剧本推进结果类型.场景结束, 结果.类型);
        Assert.False(结果.状态.R剧情场景.事件扫描中);
        Assert.Equal("江南", 结果.状态.R剧情场景.场所名);
        Assert.Equal(41, 结果.状态.R剧情场景.背景原编号);
        Assert.Contains(
            结果.状态.R剧情场景.对象,
            项 => 项.静态人物号 == 1001 && 项.可点击 && 项.可见);
        Assert.Contains(
            结果.状态.R剧情场景.对象,
            项 => 项.静态人物号 == 1002 && 项.可点击 && 项.可见);
        Assert.Contains(
            结果.状态.R剧情场景.对象,
            项 => 项.静态人物号 == 1004 && 项.可点击 && 项.可见);
        游戏状态核对器.核对(结果.状态, 模组);
    }

    [Fact]
    [Trait("类别", "真实模组")]
    public void 自由R真实点击路线由五个剧情条件请求切换S00()
    {
        var 模组 = 打开真实模组包();
        if (模组 is null)
        {
            return;
        }

        var 解释器 = new 第一阶段EEX解释器(模组);
        var 派发器 = new 自由R事件派发器(解释器);
        var 状态 = 跑完自由R扫描(
            派发器,
            派发器.开始刷新(跑到自由R(解释器, 模组))).状态;

        状态 = 点击并完成(派发器, 状态, 1002).状态;
        状态 = 点击并完成(派发器, 状态, 32).状态;
        Assert.True(状态.全局剧情.布尔变量[201]);
        状态 = 点击并完成(派发器, 状态, 1005).状态;
        状态 = 刷新并完成(派发器, 状态);

        状态 = 点击并完成(派发器, 状态, 1004).状态;
        状态 = 刷新并完成(派发器, 状态);
        状态 = 点击并完成(派发器, 状态, 916).状态;
        状态 = 点击并完成(派发器, 状态, 38).状态;
        Assert.True(状态.全局剧情.布尔变量[206]);
        状态 = 点击并完成(派发器, 状态, 914).状态;
        状态 = 刷新并完成(派发器, 状态);

        状态 = 点击并完成(派发器, 状态, 1008).状态;
        Assert.True(状态.全局剧情.布尔变量[204]);
        状态 = 点击并完成(派发器, 状态, 914).状态;
        状态 = 刷新并完成(派发器, 状态);
        状态 = 点击并完成(派发器, 状态, 1005).状态;
        状态 = 刷新并完成(派发器, 状态);

        状态 = 点击并完成(派发器, 状态, 1003).状态;
        状态 = 刷新并完成(派发器, 状态);
        状态 = 点击并完成(派发器, 状态, 4).状态;
        Assert.True(状态.全局剧情.布尔变量[205]);
        状态 = 点击并完成(派发器, 状态, 1005).状态;
        状态 = 刷新并完成(派发器, 状态);

        var 切换 = 点击并完成(派发器, 状态, 1001);
        Assert.Equal(剧本推进结果类型.请求切换剧本, 切换.类型);
        Assert.Equal(new 剧本请求(剧本类别.S战场, 0), 切换.状态.全局剧情.下一剧本);
        Assert.True(切换.状态.全局剧情.布尔变量[19]);
        Assert.False(切换.状态.R剧情场景.事件扫描中);
        Assert.Null(切换.状态.界面与输入.当前目标人物号);
    }

    [Fact]
    [Trait("类别", "真实模组")]
    public void 初始化局部变量只清前256项并保留长期剧情变量()
    {
        var 模组 = 打开真实模组包();
        if (模组 is null)
        {
            return;
        }

        var 解释器 = new 第一阶段EEX解释器(模组);
        var 状态 = 新游戏状态工厂.建立(模组, 固定本局ID, 固定时间);
        var 布尔变量 = 状态.全局剧情.布尔变量.ToArray();
        布尔变量[255] = true;
        布尔变量[301] = true;
        状态 = 状态 with
        {
            全局剧情 = 状态.全局剧情 with { 布尔变量 = 布尔变量 },
        };

        var 第一场景 = 跑完当前场景(解释器, 状态);

        Assert.Equal(剧本推进结果类型.场景结束, 第一场景.类型);
        Assert.False(第一场景.状态.全局剧情.布尔变量[255]);
        Assert.True(第一场景.状态.全局剧情.布尔变量[301]);
        Assert.True(第一场景.状态.全局剧情.布尔变量[451]);
    }

    [Fact]
    [Trait("类别", "真实模组")]
    public void R01田伯光家按长期变量301决定是否建立鸳刀搜寻点()
    {
        var 模组 = 打开真实模组包();
        if (模组 is null)
        {
            return;
        }

        var 解释器 = new 第一阶段EEX解释器(模组);
        var 未取得 = 新游戏状态工厂.建立(模组, 固定本局ID, 固定时间);
        未取得 = 解释器.装入剧本(
            未取得,
            new 剧本请求(剧本类别.R剧情, 1),
            "核对田伯光家鸳刀搜寻点");
        未取得 = 未取得 with
        {
            界面与输入 = 未取得.界面与输入 with { 当前目标人物号 = 1003 },
        };
        未取得 = 解释器.开始场景(未取得, 3, 50, "点击田伯光居");

        var 未取得结果 = 跑完当前场景(解释器, 未取得);

        Assert.NotEqual(剧本推进结果类型.错误, 未取得结果.类型);
        Assert.Contains(
            未取得结果.状态.R剧情场景.对象,
            项 => 项.静态人物号 == 1006 && 项.可见);

        var 已取得 = 新游戏状态工厂.建立(模组, 固定本局ID, 固定时间);
        var 已取得变量 = 已取得.全局剧情.布尔变量.ToArray();
        已取得变量[301] = true;
        已取得 = 已取得 with
        {
            全局剧情 = 已取得.全局剧情 with { 布尔变量 = 已取得变量 },
        };
        已取得 = 解释器.装入剧本(
            已取得,
            new 剧本请求(剧本类别.R剧情, 1),
            "核对已经取得鸳刀");
        已取得 = 已取得 with
        {
            界面与输入 = 已取得.界面与输入 with { 当前目标人物号 = 1003 },
        };
        已取得 = 解释器.开始场景(已取得, 3, 50, "点击田伯光居");

        var 已取得结果 = 跑完当前场景(解释器, 已取得);

        Assert.NotEqual(剧本推进结果类型.错误, 已取得结果.类型);
        Assert.DoesNotContain(
            已取得结果.状态.R剧情场景.对象,
            项 => 项.静态人物号 == 1006 && 项.可见);
    }

    [Fact]
    [Trait("类别", "真实模组")]
    public void R00真实变量和人物属性按剧本操作符写入()
    {
        var 模组 = 打开真实模组包();
        if (模组 is null)
        {
            return;
        }

        var 解释器 = new 第一阶段EEX解释器(模组);
        var 初始 = 新游戏状态工厂.建立(模组, 固定本局ID, 固定时间);
        var R00 = 模组.取得剧本("R_00.EEX");
        var 入队命令 = 查找真实命令(R00, 项 => 项.全局序号 == 7);
        var 基础智力命令 = 查找真实命令(R00, 项 => 项.全局序号 == 25);
        var 长期智力命令 = 查找真实命令(R00, 项 => 项.全局序号 == 26);
        Assert.Equal(0x3B, 入队命令.命令.指令号);
        Assert.Equal([0, 0, 0], 入队命令.命令.参数.Select(项 => 项.数值));
        Assert.Equal(0x38, 基础智力命令.命令.指令号);
        Assert.Equal([0, 12, 1, 5], 基础智力命令.命令.参数.Select(项 => 项.数值));
        Assert.Equal(0x38, 长期智力命令.命令.指令号);
        Assert.Equal([0, 2, 1, 10], 长期智力命令.命令.参数.Select(项 => 项.数值));

        var 入队后 = 解释器.执行当前已装入命令(定位到命令(
            初始,
            入队命令.场景号,
            入队命令.段号,
            入队命令.命令));
        Assert.Null(入队后.错误);
        var 基础智力前 = 定位到命令(
            入队后.状态,
            基础智力命令.场景号,
            基础智力命令.段号,
            基础智力命令.命令);
        var 原智力 = 基础智力前.队伍与人物.人物[0].智力;
        var 基础智力后 = 解释器.执行当前已装入命令(基础智力前);
        Assert.Null(基础智力后.错误);
        Assert.Equal(原智力 + 5, 基础智力后.状态.队伍与人物.人物[0].智力);

        var 长期智力前 = 定位到命令(
            基础智力后.状态,
            长期智力命令.场景号,
            长期智力命令.段号,
            长期智力命令.命令);
        var 原长期智力 = 人物长期能力计算器.读取人物长期值(
            长期智力前.队伍与人物.人物[0],
            2);
        var 长期智力后 = 解释器.执行当前已装入命令(长期智力前);
        Assert.Null(长期智力后.错误);
        Assert.Contains(
            长期智力后.状态.队伍与人物.人物[0].专属剧情状态,
            项 => 项.名称 == "人物属性:2" && 项.值 == 原长期智力 + 10);

        var 第一场景 = 跑完当前场景(解释器, 初始);
        Assert.Equal(剧本推进结果类型.场景结束, 第一场景.类型);
        Assert.True(第一场景.状态.全局剧情.布尔变量[451]);
        foreach (var 编号 in new[] { 4063, 4065, 4066, 4073, 4078, 4079, 4088 })
        {
            Assert.Contains(
                第一场景.状态.全局剧情.全局兼容状态,
                项 => 项.名称 == $"整数变量:{编号}" && 项.值 == 1);
        }

        Assert.Contains(
            第一场景.状态.全局剧情.全局兼容状态,
            项 => 项.名称 == "整数变量:4094" && 项.值 == 1);
    }

    [Fact]
    [Trait("类别", "真实模组")]
    public void S00战前剧本直接建立九名活动敌军和五名隐藏敌军及全局规则()
    {
        var 模组 = 打开真实模组包();
        if (模组 is null)
        {
            return;
        }

        var 解释器 = new 第一阶段EEX解释器(模组);
        var R状态 = 新游戏状态工厂.建立(模组, 固定本局ID, 固定时间);
        R状态 = 写扩展整数(R状态, 4094, 1);
        R状态 = R状态 with
        {
            队伍与人物 = R状态.队伍与人物 with
            {
                当前队伍人物号 = [0],
                人物 = R状态.队伍与人物.人物
                    .Select((人物, 位置) => 位置 == 0
                        ? 人物 with { 加入状态 = 人物加入状态.已加入 }
                        : 人物)
                    .ToArray(),
            },
        };
        var S状态 = 解释器.装入剧本(
            R状态,
            new 剧本请求(剧本类别.S战场, 0),
            "测试真实S00战前");
        var 结果 = 跑完当前场景(解释器, S状态);
        if (结果.类型 != 剧本推进结果类型.场景结束)
        {
            throw new Xunit.Sdk.XunitException(结果.状态.错误与诊断.最近错误说明);
        }

        var 敌军 = 结果.状态.战场.单位
            .Where(项 => 项.阵营 is 战场阵营.敌军 or 战场阵营.援军)
            .ToArray();
        var 活动敌军 = 敌军.Where(项 => 项.原版活动类型 == 2).ToArray();
        var 隐藏敌军 = 敌军.Where(项 => 项.原版活动类型 == 1 && 项.隐藏).ToArray();
        Assert.Equal(14, 敌军.Length);
        Assert.Equal(9, 活动敌军.Length);
        Assert.All(活动敌军, 项 => Assert.False(项.隐藏));
        Assert.Equal(5, 隐藏敌军.Length);
        Assert.Contains(活动敌军, 项 => 项.静态人物号 == 3 && 项.坐标 == new 坐标(7, 3));
        Assert.Contains(活动敌军, 项 => 项.静态人物号 == 209 && 项.坐标 == new 坐标(8, 11));
        Assert.Contains(
            结果.状态.战场.临时全局值,
            项 => 项.名称 == "最大回合数" && 项.值 == 20);
        Assert.Equal("战场展示完成", 结果.状态.战场.阶段);
        游戏状态核对器.核对(结果.状态, 模组);
    }

    [Fact]
    [Trait("类别", "真实模组")]
    public void R00文字姓名自由活动和人物移动都能保存后继续()
    {
        var 模组 = 打开真实模组包();
        if (模组 is null)
        {
            return;
        }

        var 解释器 = new 第一阶段EEX解释器(模组);
        var 当前场景状态 = 新游戏状态工厂.建立(
            模组,
            固定本局ID,
            固定时间);
        var 已核对文字 = false;
        var 已核对姓名 = false;
        for (var 场景号 = 1; 场景号 <= 4 && !已核对姓名; 场景号 += 1)
        {
            if (场景号 > 1)
            {
                当前场景状态 = 解释器.开始场景(
                    当前场景状态,
                    场景号,
                    触发来源: $"存档测试进入场景{场景号}");
            }

            var 结果 = 解释器.推进(当前场景状态);
            for (var i = 0;
                 i < 200 && 结果.类型 == 剧本推进结果类型.等待 && !已核对姓名;
                 i += 1)
            {
                var 等待 = 结果.等待!;
                var 输入 = 建立普通测试输入(等待);
                if ((!已核对文字 && 等待.类型 == 剧本等待类型.文字)
                    || 等待.类型 == 剧本等待类型.姓名输入)
                {
                    var 回读 = 存档回归工具.写出销毁并读回(
                        结果.状态,
                        模组,
                        等待.类型 == 剧本等待类型.文字
                            ? "R00文字等待"
                            : "R00姓名输入等待");
                    var 直接继续 = 解释器.推进(结果.状态, 输入);
                    var 回读继续 = 解释器.推进(回读, 输入);
                    Assert.True(
                        游戏状态比较器.比较(直接继续.状态, 回读继续.状态).完全一致);
                    结果 = 直接继续;
                    已核对文字 |= 等待.类型 == 剧本等待类型.文字;
                    已核对姓名 |= 等待.类型 == 剧本等待类型.姓名输入;
                }
                else
                {
                    结果 = 解释器.推进(结果.状态, 输入);
                }
            }

            当前场景状态 = 结果.状态;
        }

        Assert.True(已核对文字);
        Assert.True(已核对姓名);

        var 自由R = 跑到自由R(解释器, 模组);
        var 当前 = 存档回归工具.写出销毁并读回(
            自由R,
            模组,
            "自由R可操作状态");
        var 派发器 = new 自由R事件派发器(解释器);
        var 已核对移动 = false;
        int?[] 路线 =
        [
            null,
            1002, 32, 1005, null,
            1004, null, 916, 38, 914, null,
            1008, 914, null, 1005, null,
            1003, null, 4, 1005, null,
            1001,
        ];
        foreach (var 目标 in 路线)
        {
            var 开始 = 目标 is null
                ? 派发器.开始刷新(当前)
                : 派发器.开始点击(当前, 目标.Value);
            当前 = 完成并核对R人物移动恢复(
                派发器,
                开始,
                模组,
                ref 已核对移动).状态;
        }

        Assert.True(已核对移动);
    }

    [Fact]
    [Trait("类别", "真实模组")]
    public void EEX零三二按活动类型分别处理坐标朝向和占用历史()
    {
        var 模组 = 打开真实模组包() ?? throw new InvalidOperationException();
        var 解释器 = new 第一阶段EEX解释器(模组);
        var (场景号, 段号, 命令) = 查找真实命令(
            模组.取得剧本("S_02.EEX"),
            项 => 项.指令号 == 0x32);
        // 使用当前地图中可连通的合法格；旧测试的(2,2)只适合验证直接传送近似。
        var 原坐标 = new 坐标(4, 2);
        var 目标坐标 = new 坐标(命令.参数[3].数值!.Value, 命令.参数[4].数值!.Value);

        剧本推进结果 执行(int 活动类型)
        {
            var 状态 = 新游戏状态工厂.建立(模组, 固定本局ID, 固定时间);
            状态 = 解释器.装入剧本(
                状态,
                new 剧本请求(剧本类别.S战场, 2),
                $"0x32活动类型{活动类型}分流核对");
            var 人物 = 模组.DATA.人物[0];
            var 单位 = new 战场单位状态(
                记录号: 0,
                静态人物号: 0,
                阵营: 战场阵营.我军,
                坐标: 原坐标,
                朝向: 3,
                在场: 活动类型 == 2,
                HP: 100,
                MP: 50,
                可以行动: false,
                职业号: 人物.职业号,
                等级: 1,
                武器号: -1,
                防具号: -1,
                辅助号: -1,
                AI方针: "原脚本方针0",
                AI目标记录号: 1,
                AI目标坐标: new 坐标(3, 3),
                累计受击次数: 0,
                SP: 0,
                经验: 0,
                临时状态: [],
                隐藏: 活动类型 != 2,
                原版活动类型: checked((byte)活动类型),
                原版行动状态位: 0x0F);
            var 阻挡单位 = 单位 with
            {
                记录号 = 1,
                静态人物号 = 1,
                坐标 = 目标坐标,
                在场 = true,
                隐藏 = false,
                原版活动类型 = 2,
            };
            var (地图宽, 地图高) = 模组.取得战场地图尺寸(状态.战场.地图号);
            var 占用表 = 原版战场占用表规则.写入(
                原版战场占用表规则.建立空表(),
                地图宽,
                地图高,
                原坐标,
                0,
                2);
            占用表 = 原版战场占用表规则.写入(
                占用表,
                地图宽,
                地图高,
                目标坐标,
                1,
                2);
            状态 = 状态 with
            {
                战场 = 状态.战场 with
                {
                    进行中 = true,
                    实例ID = 固定本局ID,
                    单位 = [单位, 阻挡单位],
                    原版地图占用表 = 占用表,
                },
            };
            状态 = 定位到命令(状态, 场景号, 段号, 命令);
            return 解释器.推进(状态, 最大命令数: 1);
        }

        var 活动一 = 执行(1);
        var 活动一单位 = 活动一.状态.战场.单位.Single(项 => 项.记录号 == 0);
        var (宽一, 高一) = 模组.取得战场地图尺寸(活动一.状态.战场.地图号);
        Assert.Equal(原坐标, 活动一单位.坐标);
        Assert.Equal(命令.参数[5].数值, 活动一单位.朝向);
        Assert.Equal(1, 活动一单位.AI目标记录号);
        Assert.Equal(new 坐标(3, 3), 活动一单位.AI目标坐标);
        Assert.Equal(
            命令.参数[5].数值 == 1 ? 0x0F : 0x07,
            活动一单位.原版行动状态位);
        Assert.Equal(0, 原版战场占用表规则.读取(活动一.状态.战场.原版地图占用表, 宽一, 高一, 原坐标));
        Assert.Equal(1, 原版战场占用表规则.读取(活动一.状态.战场.原版地图占用表, 宽一, 高一, 目标坐标));

        var 活动二 = 执行(2);
        var 活动二单位 = 活动二.状态.战场.单位.Single(项 => 项.记录号 == 0);
        var (宽二, 高二) = 模组.取得战场地图尺寸(活动二.状态.战场.地图号);
        var 地图 = 第一阶段战场地图.读取(模组, 活动一.状态.战场.地图号);
        var 期望替代格 = new 原版最近可用格规则(模组).查找(
            地图,
            活动一.状态.战场.原版地图占用表,
            目标坐标,
            活动二单位);
        Assert.Equal(期望替代格, 活动二单位.坐标);
        Assert.Equal(命令.参数[5].数值, 活动二单位.朝向);
        Assert.Equal(1, 活动二单位.AI目标记录号);
        Assert.Equal(new 坐标(3, 3), 活动二单位.AI目标坐标);
        Assert.Equal(
            命令.参数[5].数值 == 1 ? 0x0F : 0x07,
            活动二单位.原版行动状态位);
        Assert.Equal(原版战场占用表规则.空记录, 原版战场占用表规则.读取(活动二.状态.战场.原版地图占用表, 宽二, 高二, 原坐标));
        Assert.Equal(1, 原版战场占用表规则.读取(活动二.状态.战场.原版地图占用表, 宽二, 高二, 目标坐标));
        Assert.Equal(0, 原版战场占用表规则.读取(活动二.状态.战场.原版地图占用表, 宽二, 高二, 期望替代格));

        var 活动三 = 执行(3);
        var 活动三单位 = 活动三.状态.战场.单位.Single(项 => 项.记录号 == 0);
        var (宽三, 高三) = 模组.取得战场地图尺寸(活动三.状态.战场.地图号);
        Assert.Equal(目标坐标, 活动三单位.坐标);
        Assert.Equal(3, 活动三单位.朝向);
        Assert.Null(活动三单位.AI目标记录号);
        Assert.Equal(目标坐标, 活动三单位.AI目标坐标);
        Assert.Equal(0x0F, 活动三单位.原版行动状态位);
        Assert.Equal(0, 原版战场占用表规则.读取(活动三.状态.战场.原版地图占用表, 宽三, 高三, 原坐标));
        Assert.Equal(原版战场占用表规则.空记录, 原版战场占用表规则.读取(活动三.状态.战场.原版地图占用表, 宽三, 高三, 目标坐标));
    }

    [Fact]
    [Trait("类别", "真实模组")]
    public void EEX强制移动在首个普通雷具格停止并完成伤害结算()
    {
        var 模组 = 打开真实模组包() ?? throw new InvalidOperationException();
        var 解释器 = new 第一阶段EEX解释器(模组);
        var (场景号, 段号, 命令) = 查找真实命令(
            模组.取得剧本("S_02.EEX"),
            项 => 项.指令号 == 0x32);
        var 原坐标 = new 坐标(4, 2);
        var 人物 = 模组.DATA.人物[0];
        var 单位 = new 战场单位状态(
            0, 0, 战场阵营.我军, 原坐标, 3,
            true, 100, 50, false, 人物.职业号, 1,
            -1, -1, -1, "原脚本方针0", null, null, 0, 0, 0, [],
            原版活动类型: 2,
            原版阵营分类: 0);

        游戏状态 建立输入()
        {
            var 状态 = 新游戏状态工厂.建立(模组, 固定本局ID, 固定时间);
            状态 = 解释器.装入剧本(
                状态,
                new 剧本请求(剧本类别.S战场, 2),
                "0x32雷具停止核对");
            var 地图 = 第一阶段战场地图.读取(模组, 状态.战场.地图号);
            var 占用表 = 原版战场占用表规则.写入(
                原版战场占用表规则.建立空表(),
                地图.宽,
                地图.高,
                原坐标,
                0,
                2);
            状态 = 状态 with
            {
                战场 = 状态.战场 with
                {
                    进行中 = true,
                    实例ID = 固定本局ID,
                    单位 = [单位],
                    原版地图占用表 = 占用表,
                },
            };
            return 定位到命令(状态, 场景号, 段号, 命令);
        }

        var 无雷结果 = 解释器.推进(建立输入(), 最大命令数: 1);
        var 完整路径 = 无雷结果.状态.剧本解释器.等待数据?.路径
            ?? throw new InvalidOperationException("强制移动没有保存表现路径。");
        Assert.True(完整路径.Count > 1);
        var 雷具坐标 = 完整路径[1];
        var 有雷输入 = 建立输入();
        var 地图 = 第一阶段战场地图.读取(模组, 有雷输入.战场.地图号);
        有雷输入 = 有雷输入 with
        {
            战场 = 有雷输入.战场 with
            {
                原版战场格触发 = 原版战场格触发规则.写入(
                    [],
                    地图.宽,
                    雷具坐标,
                    111,
                    0),
                动态地图覆盖 = [new 动态地图覆盖状态(雷具坐标, 0, 201, true)],
            },
        };

        var 有雷结果 = 解释器.推进(有雷输入, 最大命令数: 1);
        var 移动后 = Assert.Single(有雷结果.状态.战场.单位);

        Assert.Equal(雷具坐标, 移动后.坐标);
        Assert.Equal(40, 移动后.HP);
        Assert.Equal(雷具坐标, 有雷结果.状态.剧本解释器.等待数据?.路径[^1]);
        Assert.Empty(有雷结果.状态.战场.原版战场格触发);
        Assert.Empty(有雷结果.状态.战场.动态地图覆盖);
    }

    [Fact]
    [Trait("类别", "真实模组")]
    public void EEX零四C只显示活动一人物并按原版搜索合法落点()
    {
        var 模组 = 打开真实模组包() ?? throw new InvalidOperationException();
        var 解释器 = new 第一阶段EEX解释器(模组);
        var (场景号, 段号, 命令) = 查找真实命令(
            模组.取得剧本("S_11.EEX"),
            项 => 项.指令号 == 0x4C && 项.参数[0].数值 == 1);
        var 状态 = 新游戏状态工厂.建立(模组, 固定本局ID, 固定时间);
        状态 = 解释器.装入剧本(
            状态,
            new 剧本请求(剧本类别.S战场, 11),
            "0x4C合法落点核对");
        var 原坐标 = new 坐标(2, 2);
        var 人物 = 模组.DATA.人物[0];
        var 隐藏单位 = new 战场单位状态(
            记录号: 命令.参数[2].数值!.Value,
            静态人物号: 0,
            阵营: 战场阵营.我军,
            坐标: 原坐标,
            朝向: 0,
            在场: false,
            HP: 100,
            MP: 50,
            可以行动: false,
            职业号: 人物.职业号,
            等级: 1,
            武器号: -1,
            防具号: -1,
            辅助号: -1,
            AI方针: "原脚本方针0",
            AI目标记录号: null,
            AI目标坐标: null,
            累计受击次数: 0,
            SP: 0,
            经验: 0,
            临时状态: [],
            隐藏: true,
            原版活动类型: 1);
        var 地图 = 第一阶段战场地图.读取(模组, 状态.战场.地图号);
        var 初始占用表 = 原版战场占用表规则.写入(
            原版战场占用表规则.建立空表(),
            地图.宽,
            地图.高,
            原坐标,
            8,
            2);
        var 正式记录0来源 = new 原版战场部署暂存记录(
            暂存槽号: 0,
            静态人物号: 1,
            原版阵营分类: 0,
            隐藏: true,
            坐标: new 坐标(0, 0),
            朝向: 0,
            等级修正: 0,
            原版兵种级别: 2,
            原版AI活动类型: 1,
            AI目标静态人物号: null,
            AI目标坐标: null);
        var 正式记录1来源 = 正式记录0来源 with
        {
            暂存槽号 = 1,
            静态人物号 = 0,
            坐标 = 原坐标,
        };
        var 期望落点 = new 原版最近可用格规则(模组).查找(
            地图,
            初始占用表,
            原坐标,
            隐藏单位);
        状态 = 状态 with
        {
            战场 = 状态.战场 with
            {
                单位 = [隐藏单位],
                原版地图占用表 = 初始占用表,
                原版部署暂存表 = [正式记录0来源, 正式记录1来源],
            },
        };
        状态 = 定位到命令(状态, 场景号, 段号, 命令);

        var 结果 = 解释器.推进(状态, 最大命令数: 1);
        var 显示后 = Assert.Single(结果.状态.战场.单位);
        Assert.True(显示后.在场);
        Assert.False(显示后.隐藏);
        Assert.Equal(2, 显示后.原版活动类型);
        Assert.Equal(期望落点, 显示后.坐标);
        Assert.Equal(
            8,
            原版战场占用表规则.读取(
                结果.状态.战场.原版地图占用表,
                地图.宽,
                地图.高,
                原坐标));
        Assert.Equal(
            显示后.记录号,
            原版战场占用表规则.读取(
                结果.状态.战场.原版地图占用表,
                地图.宽,
                地图.高,
                期望落点));

        var 重复状态 = 定位到命令(结果.状态, 场景号, 段号, 命令);
        var 重复结果 = 解释器.推进(重复状态, 最大命令数: 1);
        Assert.Equal(显示后, Assert.Single(重复结果.状态.战场.单位));
    }

    [Fact]
    [Trait("类别", "真实模组")]
    public void EEX零六D非复活分支共用原版活动类型移动和占用规则()
    {
        var 模组 = 打开真实模组包() ?? throw new InvalidOperationException();
        var 解释器 = new 第一阶段EEX解释器(模组);
        var (场景号, 段号, 命令) = 查找真实命令(
            模组.取得剧本("S_10.EEX"),
            项 => 项.指令号 == 0x6D && 项.参数[7].数值 == 0);
        var 人物号 = 命令.参数[1].数值!.Value;
        var 参照人物号 = 命令.参数[3].数值!.Value;
        // 强制移动现在会真实寻路，起点必须是当前地图内可连通的合法格。
        var 原坐标 = new 坐标(4, 2);
        var 参照坐标 = new 坐标(4, 4);

        剧本推进结果 执行(int 活动类型)
        {
            var 状态 = 新游戏状态工厂.建立(模组, 固定本局ID, 固定时间);
            状态 = 解释器.装入剧本(
                状态,
                new 剧本请求(剧本类别.S战场, 10),
                $"0x6D活动类型{活动类型}分流核对");
            var 人物 = 模组.DATA.人物[人物号];
            var 参照人物 = 模组.DATA.人物[参照人物号];
            var 移动单位 = new 战场单位状态(
                7, 人物号, 战场阵营.我军, 原坐标, 3,
                活动类型 == 2, 100, 50, false, 人物.职业号, 1,
                -1, -1, -1, "原脚本方针0", null, null, 0, 0, 0, [],
                隐藏: 活动类型 != 2,
                原版活动类型: checked((byte)活动类型));
            var 参照单位 = new 战场单位状态(
                8, 参照人物号, 战场阵营.我军, 参照坐标, 0,
                true, 100, 50, true, 参照人物.职业号, 1,
                -1, -1, -1, "原脚本方针0", null, null, 0, 0, 0, [],
                原版活动类型: 2);
            var 地图 = 第一阶段战场地图.读取(模组, 状态.战场.地图号);
            IReadOnlyList<byte> 占用表 = 原版战场占用表规则.建立空表();
            占用表 = 原版战场占用表规则.写入(
                占用表, 地图.宽, 地图.高, 原坐标, 7, 2);
            占用表 = 原版战场占用表规则.写入(
                占用表, 地图.宽, 地图.高, 参照坐标, 8, 2);
            状态 = 状态 with
            {
                战场 = 状态.战场 with
                {
                    进行中 = true,
                    实例ID = 固定本局ID,
                    单位 = [移动单位, 参照单位],
                    原版地图占用表 = 占用表,
                },
            };
            状态 = 定位到命令(状态, 场景号, 段号, 命令);
            return 解释器.推进(状态, 最大命令数: 1);
        }

        var 活动一 = 执行(1);
        var 活动一单位 = 活动一.状态.战场.单位.Single(项 => 项.记录号 == 7);
        var 地图 = 第一阶段战场地图.读取(模组, 活动一.状态.战场.地图号);
        Assert.Equal(原坐标, 活动一单位.坐标);
        Assert.Equal(7, 原版战场占用表规则.读取(
            活动一.状态.战场.原版地图占用表, 地图.宽, 地图.高, 原坐标));
        Assert.Equal(8, 原版战场占用表规则.读取(
            活动一.状态.战场.原版地图占用表, 地图.宽, 地图.高, 参照坐标));

        var 活动二 = 执行(2);
        var 活动二单位 = 活动二.状态.战场.单位.Single(项 => 项.记录号 == 7);
        var 期望落点 = new 原版最近可用格规则(模组).查找(
            地图,
            活动一.状态.战场.原版地图占用表,
            参照坐标,
            活动二单位);
        Assert.Equal(期望落点, 活动二单位.坐标);
        Assert.Equal(原版战场占用表规则.空记录, 原版战场占用表规则.读取(
            活动二.状态.战场.原版地图占用表, 地图.宽, 地图.高, 原坐标));
        Assert.Equal(8, 原版战场占用表规则.读取(
            活动二.状态.战场.原版地图占用表, 地图.宽, 地图.高, 参照坐标));
        Assert.Equal(7, 原版战场占用表规则.读取(
            活动二.状态.战场.原版地图占用表, 地图.宽, 地图.高, 期望落点));

        var 活动三 = 执行(3);
        var 活动三单位 = 活动三.状态.战场.单位.Single(项 => 项.记录号 == 7);
        Assert.Equal(参照坐标, 活动三单位.坐标);
        Assert.Equal(7, 原版战场占用表规则.读取(
            活动三.状态.战场.原版地图占用表, 地图.宽, 地图.高, 原坐标));
        Assert.Equal(原版战场占用表规则.空记录, 原版战场占用表规则.读取(
            活动三.状态.战场.原版地图占用表, 地图.宽, 地图.高, 参照坐标));
    }

    [Fact]
    [Trait("类别", "真实模组")]
    public void 战场复活会恢复满数值六项能力档和行动资格()
    {
        var 模组 = 打开真实模组包();
        if (模组 is null)
        {
            return;
        }

        var 解释器 = new 第一阶段EEX解释器(模组);
        var (场景号, 段号, 命令) = 查找真实命令(
            模组.取得剧本("S_02.EEX"),
            项 => 项.指令号 == 0x55);
        var 人物号 = 命令.参数[1].数值!.Value;
        var 人物 = 模组.DATA.人物[人物号];
        var 原单位 = new 战场单位状态(
            记录号: 命令.参数[0].数值 == 0 ? 0 : 命令.参数[2].数值!.Value,
            静态人物号: 人物号,
            阵营: 战场阵营.敌军,
            坐标: new 坐标(1, 1),
            朝向: 3,
            在场: false,
            HP: 0,
            MP: 0,
            可以行动: false,
            职业号: 人物.职业号,
            等级: Math.Max(1, (int)人物.初始级别),
            武器号: -1,
            防具号: -1,
            辅助号: -1,
            AI方针: "默认AI",
            AI目标记录号: null,
            AI目标坐标: null,
            累计受击次数: 0,
            SP: 0,
            经验: 0,
            临时状态:
            [
                new 命名整数状态("能力档:0", 6),
                new 命名整数状态("能力档:5", 0),
                new 命名整数状态("异常状态位", 4),
            ],
            隐藏: true,
            原版活动类型: 3,
            原版阵营分类: 0);
        var 状态 = 新游戏状态工厂.建立(模组, 固定本局ID, 固定时间);
        状态 = 解释器.装入剧本(
            状态,
            new 剧本请求(剧本类别.S战场, 2),
            "复活规则定向核对");
        var 请求坐标 = new 坐标(
            unchecked((byte)命令.参数[3].数值!.Value),
            unchecked((byte)命令.参数[4].数值!.Value));
        var 地图 = 第一阶段战场地图.读取(模组, 状态.战场.地图号);
        var 初始占用表 = 原版战场占用表规则.写入(
            原版战场占用表规则.建立空表(),
            地图.宽,
            地图.高,
            请求坐标,
            8,
            2);
        var 期望复活格 = new 原版最近可用格规则(模组).查找(
            地图,
            初始占用表,
            请求坐标,
            原单位);
        状态 = 状态 with
        {
            战场 = 状态.战场 with
            {
                单位 = [原单位],
                原版地图占用表 = 初始占用表,
            },
        };
        状态 = 定位到命令(
            状态,
            场景号,
            段号,
            命令);

        var 结果 = 解释器.推进(状态, 最大命令数: 1);
        var 复活后 = Assert.Single(结果.状态.战场.单位);
        var 特殊效果 = new 当前版本特殊效果规则(模组);
        Assert.True(复活后.在场);
        Assert.False(复活后.隐藏);
        Assert.Equal(战场阵营.我军, 复活后.阵营);
        Assert.Equal(2, 复活后.原版活动类型);
        Assert.True(复活后.可以行动);
        Assert.Equal(特殊效果.计算最大HP(原单位, 结果.状态.队伍与人物.人物[原单位.静态人物号]), 复活后.HP);
        Assert.Equal(特殊效果.计算最大MP(原单位, 结果.状态.队伍与人物.人物[原单位.静态人物号]), 复活后.MP);
        Assert.Equal(期望复活格, 复活后.坐标);
        Assert.Equal(命令.参数[5].数值, 复活后.朝向);
        Assert.Equal(
            8,
            原版战场占用表规则.读取(
                结果.状态.战场.原版地图占用表,
                地图.宽,
                地图.高,
                请求坐标));
        Assert.Equal(
            复活后.记录号,
            原版战场占用表规则.读取(
                结果.状态.战场.原版地图占用表,
                地图.宽,
                地图.高,
                期望复活格));
        Assert.All(
            Enumerable.Range(0, 6),
            位置 => Assert.Equal(
                3,
                复活后.临时状态.Single(项 => 项.名称 == $"能力档:{位置}").值));
        Assert.Equal(0, 复活后.临时状态.Single(项 => 项.名称 == "异常状态位").值);

        var 现役单位 = 复活后 with { HP = 1, MP = 2, 坐标 = new 坐标(3, 3) };
        var 重复状态 = 结果.状态 with
        {
            战场 = 结果.状态.战场 with { 单位 = [现役单位] },
        };
        重复状态 = 定位到命令(重复状态, 场景号, 段号, 命令);
        var 重复结果 = 解释器.推进(重复状态, 最大命令数: 1);
        Assert.Equal(现役单位, Assert.Single(重复结果.状态.战场.单位));

        var (相对场景号, 相对段号, 相对命令) = 查找真实命令(
            模组.取得剧本("S_21.EEX"),
            项 => 项.指令号 == 0x6D && 项.参数[7].数值 != 0);
        var 相对人物号 = 相对命令.参数[1].数值!.Value;
        var 参照人物号 = 相对命令.参数[3].数值!.Value;
        var 相对人物 = 模组.DATA.人物[相对人物号];
        var 相对目标 = 原单位 with
        {
            记录号 = 2,
            静态人物号 = 相对人物号,
            职业号 = 相对人物.职业号,
            等级 = Math.Max(1, (int)相对人物.初始级别),
            HP = 0,
            MP = 0,
            在场 = false,
            隐藏 = true,
            可以行动 = false,
        };
        var 参照 = 原单位 with
        {
            记录号 = 3,
            静态人物号 = 参照人物号,
            坐标 = new 坐标(9, 7),
            HP = 1,
            在场 = true,
            隐藏 = false,
        };
        var 相对状态 = 新游戏状态工厂.建立(模组, 固定本局ID, 固定时间);
        相对状态 = 解释器.装入剧本(
            相对状态,
            new 剧本请求(剧本类别.S战场, 21),
            "相对复活规则定向核对");
        var (相对地图宽, 相对地图高) = 模组.取得战场地图尺寸(相对状态.战场.地图号);
        var 相对占用表 = 原版战场占用表规则.写入(
            原版战场占用表规则.建立空表(),
            相对地图宽,
            相对地图高,
            参照.坐标,
            参照.记录号,
            参照.原版活动类型);
        相对状态 = 相对状态 with
        {
            战场 = 相对状态.战场 with
            {
                单位 = [相对目标, 参照],
                原版地图占用表 = 相对占用表,
            },
        };
        相对状态 = 定位到命令(
            相对状态,
            相对场景号,
            相对段号,
            相对命令);

        var 相对结果 = 解释器.推进(相对状态, 最大命令数: 1);
        var 相对复活后 = 相对结果.状态.战场.单位.Single(项 => 项.记录号 == 2);
        Assert.Equal(特殊效果.计算最大HP(相对目标, 相对结果.状态.队伍与人物.人物[相对目标.静态人物号]), 相对复活后.HP);
        Assert.Equal(特殊效果.计算最大MP(相对目标, 相对结果.状态.队伍与人物.人物[相对目标.静态人物号]), 相对复活后.MP);
        Assert.True(相对复活后.可以行动);
        Assert.Equal(
            new 坐标(
                参照.坐标.X + 相对命令.参数[4].数值!.Value,
                参照.坐标.Y + 相对命令.参数[5].数值!.Value),
            相对复活后.坐标);
    }

    [Theory]
    [Trait("类别", "真实模组")]
    [InlineData(false, 0, 0)]
    [InlineData(true, 0, 0)]
    [InlineData(true, 0x100, 0)]
    [InlineData(true, 1, 173)]
    [InlineData(true, 0x101, 173)]
    public void EEX零五五按整数变量四零九五低BYTE清零或保留人物共享SP并保持RNG(
        bool 写入四零九五,
        int 四零九五值,
        int 期望SP)
    {
        var 模组 = 打开真实模组包()!;
        var 解释器 = new 第一阶段EEX解释器(模组);
        var (场景号, 段号, 命令) = 查找真实命令(
            模组.取得剧本("S_02.EEX"),
            项 => 项.指令号 == 0x55 && 项.参数[0].数值 == 0);
        var (状态, 目标人物号, 其他人物号) = 建立共享SP复活状态(
            模组,
            解释器,
            2,
            场景号,
            段号,
            命令,
            写入四零九五 ? 四零九五值 : null,
            目标活动类型: 3,
            包含目标: true,
            相对复活: false);
        var 保存后 = JsonSerializer.Deserialize<游戏状态>(
            JsonSerializer.SerializeToUtf8Bytes(状态))!;
        var 原随机 = 模组包Json.序列化(保存后.随机数);

        var 结果 = 解释器.推进(保存后, 最大命令数: 1);

        Assert.Equal(
            期望SP,
            人物共享SP规则.读取(结果.状态.队伍与人物, 目标人物号));
        Assert.All(
            结果.状态.战场.单位.Where(项 => 项.静态人物号 == 目标人物号),
            项 => Assert.Equal(期望SP, 项.SP));
        Assert.Equal(
            91,
            人物共享SP规则.读取(结果.状态.队伍与人物, 其他人物号));
        Assert.Equal(原随机, 模组包Json.序列化(结果.状态.随机数));
    }

    [Theory]
    [Trait("类别", "真实模组")]
    [InlineData(0, 0)]
    [InlineData(1, 173)]
    public void EEX零六D复活分支同样消费四零九五并同步同人物双槽(int 四零九五值, int 期望SP)
    {
        var 模组 = 打开真实模组包()!;
        var 解释器 = new 第一阶段EEX解释器(模组);
        var (场景号, 段号, 命令) = 查找真实命令(
            模组.取得剧本("S_21.EEX"),
            项 => 项.指令号 == 0x6D && 项.参数[7].数值 != 0);
        var (状态, 目标人物号, _) = 建立共享SP复活状态(
            模组,
            解释器,
            21,
            场景号,
            段号,
            命令,
            四零九五值,
            目标活动类型: 3,
            包含目标: true,
            相对复活: true);
        var 保存后 = JsonSerializer.Deserialize<游戏状态>(
            JsonSerializer.SerializeToUtf8Bytes(状态))!;
        var 原随机 = 模组包Json.序列化(保存后.随机数);

        var 结果 = 解释器.推进(保存后, 最大命令数: 1);

        Assert.Equal(
            期望SP,
            人物共享SP规则.读取(结果.状态.队伍与人物, 目标人物号));
        Assert.All(
            结果.状态.战场.单位.Where(项 => 项.静态人物号 == 目标人物号),
            项 => Assert.Equal(期望SP, 项.SP));
        Assert.Equal(原随机, 模组包Json.序列化(结果.状态.随机数));
    }

    [Theory]
    [Trait("类别", "真实模组")]
    [InlineData(2, true)]
    [InlineData(3, false)]
    public void EEX零五五在活动类型不为三或找不到记录时不得提前清人物共享SP(
        int 目标活动类型,
        bool 包含目标)
    {
        var 模组 = 打开真实模组包()!;
        var 解释器 = new 第一阶段EEX解释器(模组);
        var (场景号, 段号, 命令) = 查找真实命令(
            模组.取得剧本("S_02.EEX"),
            项 => 项.指令号 == 0x55 && 项.参数[0].数值 == 0);
        var (状态, 目标人物号, _) = 建立共享SP复活状态(
            模组,
            解释器,
            2,
            场景号,
            段号,
            命令,
            0,
            checked((byte)目标活动类型),
            包含目标,
            相对复活: false);
        var 原随机 = 模组包Json.序列化(状态.随机数);

        var 结果 = 解释器.推进(状态, 最大命令数: 1);

        Assert.Equal(
            173,
            人物共享SP规则.读取(结果.状态.队伍与人物, 目标人物号));
        Assert.Equal(原随机, 模组包Json.序列化(结果.状态.随机数));
    }

    [Fact]
    [Trait("类别", "真实模组")]
    public void 战利品按脚本金钱加基础奖和队伍平均等级结算并封顶()
    {
        var 模组 = 打开真实模组包();
        if (模组 is null)
        {
            return;
        }

        var 解释器 = new 第一阶段EEX解释器(模组);
        var (场景号, 段号, 命令) = 查找真实命令(
            模组.取得剧本("S_00.EEX"),
            项 => 项.指令号 == 0x59 && 项.参数[0].数值 == 500);
        var 状态 = 新游戏状态工厂.建立(模组, 固定本局ID, 固定时间);
        状态 = 解释器.装入剧本(
            状态,
            new 剧本请求(剧本类别.S战场, 0),
            "战利品规则定向核对");
        var 人物 = 状态.队伍与人物.人物.ToArray();
        人物[0] = 人物[0] with { 加入状态 = 人物加入状态.已加入, 等级 = 10 };
        人物[1] = 人物[1] with { 加入状态 = 人物加入状态.已加入, 等级 = 20 };
        状态 = 定位到命令(
            状态 with
            {
                队伍与人物 = 状态.队伍与人物 with
                {
                    当前队伍人物号 = [0, 1],
                    人物 = 人物,
                },
                背包和金钱 = 状态.背包和金钱 with { 金钱 = 998_000 },
            },
            场景号,
            段号,
            命令);

        var 结果 = 解释器.推进(状态);
        Assert.Equal(剧本推进结果类型.等待, 结果.类型);
        Assert.Equal("战利品", 结果.等待?.用途);
        Assert.Contains("酬金　2700", 结果.等待?.文字, StringComparison.Ordinal);
        Assert.Equal(当前版本装备与商店规则.金钱上限, 结果.状态.背包和金钱.金钱);
        Assert.Contains(结果.状态.背包和金钱.物品, 项 => 项.物品号 == 90 && 项.数量 == 1);
        Assert.Contains(结果.状态.背包和金钱.物品, 项 => 项.物品号 == 88 && 项.数量 == 1);
        Assert.DoesNotContain(
            结果.状态.全局剧情.全局兼容状态,
            项 => 项.名称 == "大结局提示");
    }

    [Fact]
    [Trait("类别", "真实模组")]
    public void S10真实子块以变量四零八零选择战利品库且等待回读后只发放一次()
    {
        var 模组 = 打开真实模组包() ?? throw new InvalidOperationException();
        var 解释器 = new 第一阶段EEX解释器(模组);
        var 状态 = 新游戏状态工厂.建立(模组, 固定本局ID, 固定时间);
        状态 = 解释器.装入剧本(
            状态,
            new 剧本请求(剧本类别.S战场, 10),
            "S10真实0x77至0x59战利品库红门");
        var 布尔变量 = 状态.全局剧情.布尔变量.ToArray();
        布尔变量[0] = false;
        布尔变量[28] = true;
        布尔变量[33] = true;
        var 人物 = 状态.队伍与人物.人物.ToArray();
        人物[0] = 人物[0] with { 加入状态 = 人物加入状态.已加入, 等级 = 12 };
        状态 = 状态 with
        {
            全局剧情 = 状态.全局剧情 with { 布尔变量 = 布尔变量 },
            队伍与人物 = 状态.队伍与人物 with
            {
                当前队伍人物号 = [0],
                人物 = 人物,
            },
            战场 = 状态.战场 with
            {
                结果 = 战斗结果.未结束,
                单位 = [],
            },
            随机数 = new 随机数状态(
                0x40800001,
                Enumerable.Range(0, 200).Select(值 => (值 * 37 + 11) % 101).ToArray(),
                17,
                29,
                战场阵营.敌军,
                408001,
                "S10战利品库红门",
                4,
                new 坐标(8, 9),
                7),
        };
        var 金钱前 = 状态.背包和金钱.金钱;
        var 随机前 = JsonSerializer.SerializeToUtf8Bytes(状态.随机数);
        int 持有数量(游戏状态 当前, int 物品号) =>
            当前.背包和金钱.物品
                .Where(项 => 项.物品号 == 物品号)
                .Sum(项 => 项.数量)
            + 当前.背包和金钱.装备实例.Count(项 => 项.物品号 == 物品号);
        var 战利品前数量 = Enumerable.Range(0, 模组.物品.Count)
            .Select(物品号 => 持有数量(状态, 物品号))
            .ToArray();

        状态 = 解释器.开始场景(状态, 2, 23, "正式执行S10场景2段23完整子块");
        var 等待 = 解释器.推进(状态);

        Assert.Equal(剧本推进结果类型.等待, 等待.类型);
        Assert.Equal(0x59, 等待.等待?.指令号);
        Assert.Equal("战利品", 等待.等待?.用途);
        Assert.Equal(1, 读取扩展整数(等待.状态, 4080));
        Assert.Equal(金钱前 + 500 + 700 + 1200, 等待.状态.背包和金钱.金钱);
        var 实际新增物品号 = Enumerable.Range(0, 模组.物品.Count)
            .SelectMany(物品号 => Enumerable.Repeat(
                物品号,
                持有数量(等待.状态, 物品号) - 战利品前数量[物品号]))
            .ToArray();
        Assert.Equal(S10库一战利品号, 实际新增物品号);
        Assert.Equal(0, 持有数量(等待.状态, 31) - 持有数量(状态, 31));
        Assert.Equal(1, 持有数量(等待.状态, 91) - 持有数量(状态, 91));
        Assert.Equal(1, 持有数量(等待.状态, 99) - 持有数量(状态, 99));
        Assert.Equal(200, 等待.状态.随机数.当前回合概率表.Length);
        Assert.Equal(随机前, JsonSerializer.SerializeToUtf8Bytes(等待.状态.随机数));

        var 回读 = 存档回归工具.写出销毁并读回(
            等待.状态,
            模组,
            "S10变量4080战利品等待");
        Assert.True(游戏状态比较器.比较(等待.状态, 回读).完全一致);
        var 直接继续 = 解释器.推进(
            等待.状态,
            new 剧本输入(等待.等待!.任务ID, 已确认: true));
        var 回读继续 = 解释器.推进(
            回读,
            new 剧本输入(回读.剧本解释器.等待任务ID!.Value, 已确认: true));

        Assert.Equal(0, 读取扩展整数(直接继续.状态, 4080));
        Assert.Equal(金钱前 + 500 + 700 + 1200, 直接继续.状态.背包和金钱.金钱);
        Assert.Equal(随机前, JsonSerializer.SerializeToUtf8Bytes(直接继续.状态.随机数));
        Assert.True(游戏状态比较器.比较(直接继续.状态, 回读继续.状态).完全一致);
    }

    [Fact]
    public void 战利品库模式只读低BYTE并冻结二十五四十九五十边界()
    {
        Assert.Equal(25, 第一阶段EEX解释器.映射原版战利品库(25, 0x100));
        Assert.Equal(49, 第一阶段EEX解释器.映射原版战利品库(49, 0x100));
        Assert.Equal(50, 第一阶段EEX解释器.映射原版战利品库(50, 0x100));

        Assert.Equal(25, 第一阶段EEX解释器.映射原版战利品库(25, 0x101));
        Assert.Equal(153, 第一阶段EEX解释器.映射原版战利品库(49, 0x101));
        Assert.Equal(50, 第一阶段EEX解释器.映射原版战利品库(50, 0x101));

        Assert.Equal(153, 第一阶段EEX解释器.映射原版战利品库(49, 0x102));
    }

    [Fact]
    [Trait("类别", "真实模组")]
    public void 战利品装备零编码按原版两类成长式自动定级()
    {
        var 模组 = 打开真实模组包();
        if (模组 is null)
        {
            return;
        }

        var 六级成长装备 = 模组.物品.First(项 =>
            当前版本装备与商店规则.取得装备槽位(项) is 装备槽位.武器 or 装备槽位.防具
            && (项.类型 & 1) != 0);
        var 四级分段装备 = 模组.物品.First(项 =>
            当前版本装备与商店规则.取得装备槽位(项) is 装备槽位.武器 or 装备槽位.防具
            && (项.类型 & 1) == 0);
        var 辅助 = 模组.物品.First(项 =>
            当前版本装备与商店规则.取得装备槽位(项) == 装备槽位.辅助);

        Assert.Equal(3, 第一阶段EEX解释器.计算剧本奖励装备等级(六级成长装备, 0, 12));
        Assert.Equal(9, 第一阶段EEX解释器.计算剧本奖励装备等级(六级成长装备, 0, 99));
        Assert.Equal(1, 第一阶段EEX解释器.计算剧本奖励装备等级(四级分段装备, 0, 42));
        Assert.Equal(5, 第一阶段EEX解释器.计算剧本奖励装备等级(四级分段装备, 0, 60));
        Assert.Equal(7, 第一阶段EEX解释器.计算剧本奖励装备等级(四级分段装备, 7, 1));
        Assert.Equal(1, 第一阶段EEX解释器.计算剧本奖励装备等级(辅助, 7, 99));

        var 解释器 = new 第一阶段EEX解释器(模组);
        var (场景号, 段号, 命令) = 查找真实命令(
            模组.取得剧本("S_10.EEX"),
            项 => 项.指令号 == 0x59 && 项.参数[1].数值 == 31);
        var 状态 = 新游戏状态工厂.建立(模组, 固定本局ID, 固定时间);
        状态 = 解释器.装入剧本(
            状态,
            new 剧本请求(剧本类别.S战场, 10),
            "装备战利品规则定向核对");
        var 人物 = 状态.队伍与人物.人物.ToArray();
        人物[0] = 人物[0] with { 加入状态 = 人物加入状态.已加入, 等级 = 12 };
        状态 = 定位到命令(
            状态 with
            {
                队伍与人物 = 状态.队伍与人物 with
                {
                    当前队伍人物号 = [0],
                    人物 = 人物,
                },
            },
            场景号,
            段号,
            命令);

        var 结果 = 解释器.推进(状态);
        var 君子剑 = Assert.Single(结果.状态.背包和金钱.装备实例, 项 => 项.物品号 == 31);
        Assert.Equal(
            第一阶段EEX解释器.计算剧本奖励装备等级(模组.物品[31], 0, 12),
            君子剑.等级);
        if (模组.物品[31].宝物图鉴标记 != 0)
        {
            Assert.True(结果.状态.全局剧情.布尔变量[34]);
        }
    }

    [Fact]
    [Trait("类别", "真实模组")]
    public void 人物属性15按操作符分别写头像和战场交换禁止值()
    {
        var 模组 = 打开真实模组包()!;
        var 解释器 = new 第一阶段EEX解释器(模组);
        var 状态 = 新游戏状态工厂.建立(模组, 固定本局ID, 固定时间);

        状态 = 解释器.应用人物属性15(状态, 12, 0, -1);
        Assert.Contains(状态.队伍与人物.人物[12].专属剧情状态, 项 => 项.名称 == "头像" && 项.值 == ushort.MaxValue);
        状态 = 解释器.应用人物属性15(状态, 12, 2, 123);
        Assert.Contains(状态.队伍与人物.人物[12].专属剧情状态, 项 => 项.名称 == "头像" && 项.值 == 0);

        var 原单位 = new 战场单位状态(
            0,
            12,
            战场阵营.我军,
            new 坐标(10, 10),
            0,
            true,
            100,
            50,
            true,
            模组.DATA.人物[12].职业号,
            1,
            -1,
            -1,
            -1,
            "原脚本方针0",
            null,
            null,
            0,
            0,
            0,
            []);
        战场单位状态[] 属性15单位 =
        [
            原单位 with { 记录号 = 0, 静态人物号 = 12, 原版活动类型 = 0 },
            原单位 with { 记录号 = 1, 静态人物号 = 12, 原版活动类型 = 2 },
            原单位 with { 记录号 = 35, 静态人物号 = 12, 原版活动类型 = 2 },
        ];
        状态 = 状态 with
        {
            战场 = 状态.战场 with
            {
                进行中 = true,
                单位 = 属性15单位,
                原版地图占用表 = 建立占用表(模组, 状态, 属性15单位),
            },
        };

        var 全区模式 = 写扩展整数(状态, 4087, 0);
        var 全区写入 = 解释器.应用人物属性15(全区模式, 12, 1, 0x123);
        Assert.Equal(0x23, 全区写入.战场.单位.Single(项 => 项.记录号 == 1).装备交换禁止值);
        Assert.Equal(0, 全区写入.战场.单位.Single(项 => 项.记录号 == 35).装备交换禁止值);

        // 0x00477ADC用DWORD判断4087，因此0x100也必须跳过记录1至34。
        var 高字节非零 = 写扩展整数(状态, 4087, 0x100);
        var 敌军区写入 = 解释器.应用人物属性15(高字节非零, 12, 1, 0x1FF);
        Assert.Equal(0, 敌军区写入.战场.单位.Single(项 => 项.记录号 == 1).装备交换禁止值);
        Assert.Equal(byte.MaxValue, 敌军区写入.战场.单位.Single(项 => 项.记录号 == 35).装备交换禁止值);

        var 回读 = JsonSerializer.Deserialize<游戏状态>(JsonSerializer.SerializeToUtf8Bytes(敌军区写入))!;
        Assert.Equal(byte.MaxValue, 回读.战场.单位.Single(项 => 项.记录号 == 35).装备交换禁止值);

        var 初始化后 = 第一阶段EEX解释器.初始化局部变量和装备交换禁止值(回读);
        Assert.All(初始化后.战场.单位, 项 => Assert.Equal(0, 项.装备交换禁止值));
    }

    [Fact]
    [Trait("类别", "真实模组")]
    public void EEX零三八属性七八不写战场HPMP()
    {
        var 模组 = 打开真实模组包()!;
        var 解释器 = new 第一阶段EEX解释器(模组);
        var 状态 = 新游戏状态工厂.建立(模组, 固定本局ID, 固定时间);
        var 原单位 = new 战场单位状态(
            0,
            12,
            战场阵营.我军,
            new 坐标(10, 10),
            0,
            true,
            100,
            50,
            true,
            模组.DATA.人物[12].职业号,
            1,
            -1,
            -1,
            -1,
            "原脚本方针0",
            null,
            null,
            0,
            0,
            0,
            []);
        战场单位状态[] 属性78单位 =
        [
            原单位,
            原单位 with
            {
                记录号 = 1,
                在场 = false,
                HP = 0,
                原版活动类型 = 3,
            },
        ];
        状态 = 状态 with
        {
            战场 = 状态.战场 with
            {
                进行中 = true,
                单位 = 属性78单位,
                原版地图占用表 = 建立占用表(模组, 状态, 属性78单位),
            },
        };

        var 写HP = 解释器.写人物属性(状态, 12, 7, 0);
        var 写MP = 解释器.写人物属性(写HP, 12, 8, 0);

        Assert.Equal([100, 0], 写MP.战场.单位.Select(项 => 项.HP));
        Assert.Equal([50, 50], 写MP.战场.单位.Select(项 => 项.MP));
    }

    [Fact]
    [Trait("类别", "真实模组")]
    public void EEX零七八字段三十三原样写最低记录且不改变生命周期()
    {
        var 模组 = 打开真实模组包()!;
        var 解释器 = new 第一阶段EEX解释器(模组);
        var 状态 = 新游戏状态工厂.建立(模组, 固定本局ID, 固定时间);
        var 模板 = new 战场单位状态(
            7,
            13,
            战场阵营.我军,
            new 坐标(11, 10),
            0,
            true,
            50,
            40,
            true,
            模组.DATA.人物[13].职业号,
            1,
            -1,
            -1,
            -1,
            "原脚本方针0",
            null,
            null,
            0,
            0,
            0,
            []);
        战场单位状态[] 字段33单位 =
        [
            模板 with { 记录号 = 9, 静态人物号 = 12, HP = 70 },
            模板 with
            {
                记录号 = 5,
                静态人物号 = 12,
                在场 = false,
                HP = 0,
                原版活动类型 = 3,
            },
            模板,
        ];
        状态 = 状态 with
        {
            战场 = 状态.战场 with
            {
                进行中 = true,
                单位 = 字段33单位,
                原版地图占用表 = 建立占用表(模组, 状态, 字段33单位),
            },
        };

        var 写负数 = 解释器.写人物全字段(状态, 12, 33, -1);
        Assert.Equal(-1, 写负数.战场.单位.Single(项 => 项.记录号 == 5).HP);
        Assert.Equal(70, 写负数.战场.单位.Single(项 => 项.记录号 == 9).HP);
        Assert.False(写负数.战场.单位.Single(项 => 项.记录号 == 5).在场);
        Assert.Equal(3, 写负数.战场.单位.Single(项 => 项.记录号 == 5).原版活动类型);

        var 写零 = 解释器.写人物全字段(写负数, 13, 33, 0);
        var 活动单位 = 写零.战场.单位.Single(项 => 项.记录号 == 7);
        Assert.Equal(0, 活动单位.HP);
        Assert.True(活动单位.在场);
        Assert.Equal(2, 活动单位.原版活动类型);
    }

    [Fact]
    [Trait("类别", "真实模组")]
    public void 三个特殊人物选择器共用当前战场对象且只认第一条非零活动记录()
    {
        var 模组 = 打开真实模组包()!;
        var 状态 = 新游戏状态工厂.建立(模组, 固定本局ID, 固定时间);
        var 模板 = new 战场单位状态(
            5,
            12,
            战场阵营.我军,
            new 坐标(5, 5),
            0,
            false,
            100,
            50,
            false,
            模组.DATA.人物[12].职业号,
            1,
            -1,
            -1,
            -1,
            "原脚本方针0",
            null,
            null,
            0,
            0,
            0,
            [],
            原版活动类型: 1);
        战场单位状态[] 选择器单位 =
        [
            模板,
            模板 with
            {
                记录号 = 9,
                在场 = true,
                可以行动 = true,
                原版活动类型 = 2,
            },
        ];
        var (地图宽, 地图高) = 模组.取得战场地图尺寸(状态.战场.地图号);
        var 占用表 = 原版战场占用表规则.建立空表();
        foreach (var 当前单位 in 选择器单位)
        {
            占用表 = 原版战场占用表规则.写入(
                占用表,
                地图宽,
                地图高,
                当前单位.坐标,
                当前单位.记录号,
                当前单位.原版活动类型);
        }
        状态 = 状态 with
        {
            战场 = 状态.战场 with
            {
                进行中 = true,
                原版当前战场对象人物号 = 12,
                单位 = 选择器单位,
                原版地图占用表 = 占用表,
            },
        };

        foreach (var 选择器 in new[] { 0x400, 0x401, 0x402 })
        {
            Assert.Null(第一阶段EEX解释器.解析当前战场对象人物号(状态, 选择器));
        }

        var 单位 = 状态.战场.单位.ToArray();
        单位[0] = 单位[0] with
        {
            在场 = true,
            可以行动 = true,
            原版活动类型 = 2,
        };
        占用表 = 原版战场占用表规则.写入(
            状态.战场.原版地图占用表,
            地图宽,
            地图高,
            单位[0].坐标,
            单位[0].记录号,
            单位[0].原版活动类型);
        状态 = 状态 with
        {
            战场 = 状态.战场 with
            {
                单位 = 单位,
                原版地图占用表 = 占用表,
            },
        };
        foreach (var 选择器 in new[] { 0x400, 0x401, 0x402 })
        {
            Assert.Equal(12, 第一阶段EEX解释器.解析当前战场对象人物号(状态, 选择器));
        }

        单位[0] = 单位[0] with { HP = 0 };
        状态 = 状态 with { 战场 = 状态.战场 with { 单位 = 单位 } };
        Assert.Null(第一阶段EEX解释器.解析当前战场对象人物号(状态, 0x400));
        单位[0] = 单位[0] with { HP = -1 };
        状态 = 状态 with { 战场 = 状态.战场 with { 单位 = 单位 } };
        Assert.Equal(12, 第一阶段EEX解释器.解析当前战场对象人物号(状态, 0x400));
        Assert.Equal(12, 第一阶段EEX解释器.解析当前战场对象人物号(状态, 12));
        Assert.Equal(0x403, 第一阶段EEX解释器.解析当前战场对象人物号(状态, 0x403));
        Assert.Equal(
            12,
            第一阶段EEX解释器.解析原版type2字参数(
                写扩展整数(状态, 3, 12),
                0xFFFB));
    }

    [Fact]
    [Trait("类别", "真实模组")]
    public void 兵种改变正式单命令保留职业二五五且失败原子()
    {
        var 原模组 = 打开真实模组包()!;
        var (模组, 场景号, 段号, 命令) = 建立受控兵种改变模组(原模组, 0, byte.MaxValue);
        var 解释器 = new 第一阶段EEX解释器(模组);
        var 状态 = 新游戏状态工厂.建立(模组, 固定本局ID, 固定时间);
        状态 = 解释器.装入剧本(
            状态,
            new 剧本请求(剧本类别.R剧情, 0),
            "真实0x52模板上的受控职业255协议边界");
        状态 = 定位到命令(状态, 场景号, 段号, 命令);
        var 输入JSON = 模组包Json.序列化(状态);
        var 输入随机 = 状态.随机数;

        var 结果 = 解释器.执行当前已装入命令(状态);

        if (结果.错误 is not null)
        {
            Assert.Contains("当前MOD只有", 结果.错误, StringComparison.Ordinal);
            Assert.Equal(输入JSON, 模组包Json.序列化(结果.状态));
            Assert.Equal(输入随机, 结果.状态.随机数);
        }
        Assert.Null(结果.错误);
        Assert.Equal(0x52, 结果.命令.指令号);
        Assert.Equal(byte.MaxValue, 结果.状态.队伍与人物.人物[0].职业号);
        Assert.Equal(输入随机, 结果.状态.随机数);
    }

    [Fact]
    [Trait("类别", "真实模组")]
    public void 兵种改变全局四零八一非零经正式单命令重建七项()
    {
        var 原模组 = 打开真实模组包()!;
        var (模组, 场景号, 段号, 命令) = 建立受控兵种改变模组(原模组, 0, byte.MaxValue);
        var 解释器 = new 第一阶段EEX解释器(模组);
        var 状态 = 新游戏状态工厂.建立(模组, 固定本局ID, 固定时间);
        状态 = 写扩展整数(状态, 4081, 1);
        状态 = 解释器.装入剧本(
            状态,
            new 剧本请求(剧本类别.R剧情, 0),
            "真实0x52模板上的4081非零受控可序列化状态");
        状态 = 定位到命令(状态, 场景号, 段号, 命令);
        var 输入JSON = 模组包Json.序列化(状态);
        var 输入随机 = 状态.随机数;

        var 结果 = 解释器.执行当前已装入命令(状态);

        if (结果.错误 is not null)
        {
            Assert.Contains("0x00414E1F", 结果.错误, StringComparison.Ordinal);
            Assert.Equal(输入JSON, 模组包Json.序列化(结果.状态));
            断言完整随机相等(输入随机, 结果.状态.随机数);
        }
        Assert.Null(结果.错误);
        Assert.Equal(byte.MaxValue, 结果.状态.队伍与人物.人物[0].职业号);
        断言完整随机相等(输入随机, 结果.状态.随机数);
    }

    [Fact]
    [Trait("类别", "真实模组")]
    public void 兵种改变全局四零八一为零保持既有长期账本()
    {
        var 原模组 = 打开真实模组包()!;
        var (模组, 场景号, 段号, 命令) = 建立受控兵种改变模组(原模组, 0, byte.MaxValue);
        var 解释器 = new 第一阶段EEX解释器(模组);
        var 状态 = 新游戏状态工厂.建立(模组, 固定本局ID, 固定时间);
        状态 = 写扩展整数(状态, 4081, 0);
        状态 = 解释器.装入剧本(
            状态,
            new 剧本请求(剧本类别.R剧情, 0),
            "真实0x52模板上的4081为零对照");
        状态 = 定位到命令(状态, 场景号, 段号, 命令);
        var 原人物 = 状态.队伍与人物.人物[0];
        var 输入随机 = 状态.随机数;

        var 结果 = 解释器.执行当前已装入命令(状态);

        Assert.Null(结果.错误);
        var 新人物 = 结果.状态.队伍与人物.人物[0];
        Assert.Equal(byte.MaxValue, 新人物.职业号);
        Assert.Equal(原人物.长期HP, 新人物.长期HP);
        Assert.Equal(原人物.长期MP, 新人物.长期MP);
        Assert.Equal(原人物.专属剧情状态, 新人物.专属剧情状态);
        断言完整随机相等(输入随机, 结果.状态.随机数);
    }

    [Fact]
    [Trait("类别", "真实模组")]
    public void 兵种改变四零八一缺项按零读取并保持长期账本()
    {
        var 原模组 = 打开真实模组包()!;
        var (模组, 场景号, 段号, 命令) = 建立受控兵种改变模组(原模组, 0, byte.MaxValue);
        var 解释器 = new 第一阶段EEX解释器(模组);
        var 状态 = 新游戏状态工厂.建立(模组, 固定本局ID, 固定时间);
        Assert.DoesNotContain(状态.全局剧情.全局兼容状态, 项 => 项.名称 == "整数变量:4081");
        状态 = 解释器.装入剧本(状态, new 剧本请求(剧本类别.R剧情, 0), "4081稀疏缺项对照");
        状态 = 定位到命令(状态, 场景号, 段号, 命令);
        var 原人物 = 状态.队伍与人物.人物[0];
        var 原随机 = 状态.随机数;

        var 结果 = 解释器.执行当前已装入命令(状态);

        Assert.Null(结果.错误);
        var 新人物 = 结果.状态.队伍与人物.人物[0];
        Assert.Equal((原人物.长期HP, 原人物.长期MP, 原人物.专属剧情状态),
            (新人物.长期HP, 新人物.长期MP, 新人物.专属剧情状态));
        断言完整随机相等(原随机, 结果.状态.随机数);
    }

    [Fact]
    [Trait("类别", "真实模组")]
    public void 兵种改变四零八一重建先复核三槽再投影并补满()
    {
        var 模组 = 打开真实模组包()!;
        var 解释器 = new 第一阶段EEX解释器(模组);
        var 状态 = 建立四零八一职业一四八活动状态(模组);
        var 原随机 = 状态.随机数;

        var 结果 = 解释器.应用0x52兵种改变(状态, 0, 148);

        var 人物 = 结果.队伍与人物.人物[0];
        var 单位 = Assert.Single(结果.战场.单位);
        Assert.Equal((148, 1, 1, 0, 61, 1, 0, 84, byte.MaxValue, byte.MaxValue),
            (单位.职业号, 单位.武器号, 单位.武器等级, 单位.武器经验,
                单位.防具号, 单位.防具等级, 单位.防具经验,
                单位.辅助号, 单位.辅助等级, 单位.辅助经验));
        Assert.Equal(new 装备运行状态(1, 1, 0), 人物.武器);
        Assert.Equal(new 装备运行状态(61, 1, 0), 人物.防具);
        Assert.Equal(new 装备运行状态(84, byte.MaxValue, byte.MaxValue), 人物.辅助);
        Assert.Equal(Enumerable.Range(0, 5).Select(位置 => 人物长期能力计算器.读取人物长期值(人物, 位置)),
            Enumerable.Range(0, 5).Select(位置 => 单位.临时状态.Last(项 => 项.名称 == $"{人物长期能力计算器.状态名称前缀}{位置}").值));
        var 特殊效果 = new 当前版本特殊效果规则(模组);
        Assert.Equal(特殊效果.计算最大HP(单位, 人物), 单位.HP);
        Assert.Equal(特殊效果.计算最大MP(单位, 人物), 单位.MP);
        断言完整随机相等(原随机, 结果.随机数);
    }

    [Fact]
    [Trait("类别", "真实模组")]
    public void 兵种改变四零八一重建正式写出释放读回与直线全等()
    {
        var 模组 = 打开真实模组包()!;
        var 解释器 = new 第一阶段EEX解释器(模组);
        var 状态 = 建立四零八一职业一四八活动状态(模组);
        var (文件路径, 临时目录, 期望JSON, 旧状态) = 正式四零八一重建并写出(解释器, 状态, 模组);
        强制确认旧兵种改变状态已释放(旧状态);
        try
        {
            var 读取 = 新引擎存档读取器.尝试读取(文件路径, 模组);
            Assert.True(读取.成功, 读取.错误?.说明);
            var 回读 = Assert.IsType<游戏状态>(读取.状态);
            Assert.False(旧状态.TryGetTarget(out var 旧根) && ReferenceEquals(旧根, 回读));
            var 期望 = 模组包Json.反序列化<游戏状态>(期望JSON);
            Assert.NotSame(期望, 回读);
            Assert.True(游戏状态比较器.比较(期望, 回读).完全一致);
            断言完整随机相等(期望.随机数, 回读.随机数);
        }
        finally
        {
            清理兵种改变存档目录(临时目录);
            Assert.False(Directory.Exists(Path.GetFullPath(临时目录)));
        }
    }

    [Theory]
    [InlineData(0, 102, 79, 59, false, false)]
    [InlineData(0x100, 103, 80, 60, false, false)]
    [InlineData(1, 102, 127, 119, true, true)]
    [InlineData(0x101, 103, 128, 120, false, true)]
    [InlineData(1, 102, 255, 255, true, true)]
    [Trait("类别", "真实模组")]
    public void 兵种改变四零八一按低BYTE门和运行人物基础BYTE重建七项(
        int 四零八一,
        int 人物号,
        int 职业号,
        int 等级,
        bool 建立活动单位,
        bool 应重建)
    {
        var 模组 = 打开真实模组包()!;
        var 解释器 = new 第一阶段EEX解释器(模组);
        var 状态 = 新游戏状态工厂.建立(模组, 固定本局ID, 固定时间);
        var 人物 = 状态.队伍与人物.人物.ToArray();
        int[] 运行基础BYTE = [0xFE, 36, 41, 46, 51];
        int[] 修正WORD = [65000, 10000, 20000, 30000, 40000];
        int[] 原长期五维 = [111, 222, 333, 444, 555];
        var 原人物 = 人物[人物号] with
        {
            等级 = 等级,
            武力 = 运行基础BYTE[0],
            统帅 = 运行基础BYTE[1],
            智力 = 运行基础BYTE[2],
            敏捷 = 运行基础BYTE[3],
            士气 = 运行基础BYTE[4],
            长期HP = 70001,
            长期MP = 222,
            武器 = new 装备运行状态(null, 0, 0),
            防具 = new 装备运行状态(null, 0, 0),
            辅助 = new 装备运行状态(null, 0, 0),
            五维剧情修正WORD = 修正WORD,
            专属剧情状态 = 人物[人物号].专属剧情状态
                .Where(项 => !项.名称.StartsWith("人物属性:", StringComparison.Ordinal))
                .Concat(原长期五维.Select((值, 位置) => new 命名整数状态($"人物属性:{位置}", 值)))
                .ToArray(),
        };
        人物[人物号] = 原人物;
        状态 = 写扩展整数(
            状态 with { 队伍与人物 = 状态.队伍与人物 with { 人物 = 人物 } },
            4081,
            四零八一);
        if (建立活动单位)
        {
            var 单位 = new 战场单位状态(
                0, 人物号, 战场阵营.我军, new 坐标(5, 5), 0, true, 1, 1, true,
                原人物.职业号, 等级, -1, -1, -1, "原脚本方针0", null, null, 0,
                原人物.SP, 原人物.经验, [], 原版活动类型: 2);
            状态 = 状态 with
            {
                战场 = 状态.战场 with { 进行中 = true, 单位 = [单位] },
            };
        }
        var 原随机 = 状态.随机数;

        var 结果 = 解释器.应用0x52兵种改变(状态, 人物号, 职业号);

        var 新人物 = 结果.队伍与人物.人物[人物号];
        Assert.Equal(unchecked((byte)职业号), 新人物.职业号);
        if (!应重建)
        {
            Assert.Equal(原长期五维, Enumerable.Range(0, 5)
                .Select(位置 => 人物长期能力计算器.读取人物长期值(新人物, 位置)));
            Assert.Equal((原人物.长期HP, 原人物.长期MP), (新人物.长期HP, 新人物.长期MP));
        }
        else
        {
            var 静态人物 = 模组.DATA.人物.First(项 => 项.人物号 == 人物号);
            var 期望五维 = Enumerable.Range(0, 5)
                .Select(位置 => (int)unchecked((ushort)(
                    运行基础BYTE[位置]
                    + 计算冻结0x414E1F累计成长(模组, 运行基础BYTE, 职业号, 等级, 位置)
                    + (人物号 <= 102 ? 修正WORD[位置] : 0))))
                .ToArray();
            var 职业偏移 = unchecked((byte)职业号) * 35;
            var 期望HP = unchecked((uint)(静态人物.初始HP
                + unchecked((byte)等级) * 模组.职业兼容窗口.窗口字节[职业偏移 + 7]));
            var 期望MP = unchecked((byte)(静态人物.初始MP
                + unchecked((byte)等级) * 模组.职业兼容窗口.窗口字节[职业偏移 + 8]));
            Assert.Equal(期望五维, Enumerable.Range(0, 5)
                .Select(位置 => 人物长期能力计算器.读取人物长期值(新人物, 位置)));
            Assert.Equal((期望HP, (int)期望MP), (新人物.长期HP, 新人物.长期MP));
            if (建立活动单位)
            {
                var 新单位 = Assert.Single(结果.战场.单位);
                Assert.Equal(新人物.职业号, 新单位.职业号);
                Assert.Equal((-1, -1, -1), (新单位.武器号, 新单位.防具号, 新单位.辅助号));
                Assert.Equal(期望五维, Enumerable.Range(0, 5).Select(位置 =>
                    新单位.临时状态.Last(项 => 项.名称 == $"{人物长期能力计算器.状态名称前缀}{位置}").值));
                Assert.Equal(unchecked((ushort)期望HP), 新单位.HP);
                Assert.Equal(期望MP, 新单位.MP);
            }
        }
        断言完整随机相等(原随机, 结果.随机数);
    }

    [Theory]
    [InlineData(80, 80)]
    [InlineData(255, 255)]
    [InlineData(0x0101, 1)]
    [Trait("类别", "真实模组")]
    public void 兵种改变正式单命令按WORD取参和低BYTE写入且不改人物长期账本(
        int 输入职业号,
        int 期望职业号)
    {
        var 原模组 = 打开真实模组包()!;
        var (模组, 场景号, 段号, 命令) = 建立受控兵种改变模组(原模组, 0, 输入职业号);
        var 解释器 = new 第一阶段EEX解释器(模组);
        var 状态 = 新游戏状态工厂.建立(模组, 固定本局ID, 固定时间);
        状态 = 解释器.装入剧本(
            状态,
            new 剧本请求(剧本类别.R剧情, 0),
            "真实0x52模板上的职业BYTE边界");
        状态 = 定位到命令(状态, 场景号, 段号, 命令);
        var 原人物 = 状态.队伍与人物.人物[0];
        var 原队伍 = 状态.队伍与人物.当前队伍人物号.ToArray();
        var 原长期五维 = Enumerable.Range(0, 5)
            .Select(位置 => 人物长期能力计算器.读取人物长期值(原人物, 位置))
            .ToArray();
        var 原随机 = 状态.随机数;

        var 结果 = 解释器.执行当前已装入命令(状态);

        Assert.Null(结果.错误);
        var 新人物 = 结果.状态.队伍与人物.人物[0];
        Assert.Equal(期望职业号, 新人物.职业号);
        Assert.Equal(原人物.等级, 新人物.等级);
        Assert.Equal(原人物.经验, 新人物.经验);
        Assert.Equal(原人物.长期HP, 新人物.长期HP);
        Assert.Equal(原人物.长期MP, 新人物.长期MP);
        Assert.Equal(原人物.加入状态, 新人物.加入状态);
        Assert.Equal(原人物.已学招式, 新人物.已学招式);
        Assert.Equal(原队伍, 结果.状态.队伍与人物.当前队伍人物号);
        Assert.Equal(
            原长期五维,
            Enumerable.Range(0, 5)
                .Select(位置 => 人物长期能力计算器.读取人物长期值(新人物, 位置))
                .ToArray());
        断言完整随机相等(原随机, 结果.状态.随机数);
    }

    [Theory]
    [InlineData(80)]
    [InlineData(148)]
    [InlineData(255)]
    [Trait("类别", "真实模组")]
    public void 高职业兵种改变按运行窗口复核三槽并同步活动单位且可保存(int 职业号)
    {
        var 原模组 = 打开真实模组包()!;
        var (模组, _, _, _) = 建立受控兵种改变模组(原模组, 0, 职业号);
        var 解释器 = new 第一阶段EEX解释器(模组);
        var 状态 = 新游戏状态工厂.建立(模组, 固定本局ID, 固定时间);
        var 运行职业 = 原版重复职业进阶与装备复核规则.读取运行时职业(模组, 职业号);
        var 旧武器物品 = 职业号 == 80
            ? 模组.DATA.基础物品.First(物品 =>
                当前版本装备与商店规则.取得装备槽位(物品) == 装备槽位.武器
                && 当前版本装备与商店规则.可以装备(运行职业, 物品))
            : 模组.DATA.基础物品[43];
        var 旧防具物品 = 职业号 == 80
            ? 模组.DATA.基础物品.First(物品 =>
                当前版本装备与商店规则.取得装备槽位(物品) == 装备槽位.防具
                && 当前版本装备与商店规则.可以装备(运行职业, 物品))
            : 模组.DATA.基础物品[57];
        var 旧辅助物品 = 模组.DATA.基础物品[84];
        Assert.Equal(装备槽位.武器, 当前版本装备与商店规则.取得装备槽位(旧武器物品));
        Assert.Equal(装备槽位.防具, 当前版本装备与商店规则.取得装备槽位(旧防具物品));
        Assert.Equal(装备槽位.辅助, 当前版本装备与商店规则.取得装备槽位(旧辅助物品));
        var 旧武器 = new 装备运行状态(旧武器物品.物品号, 4, 77);
        var 旧防具 = new 装备运行状态(旧防具物品.物品号, 3, 55);
        var 旧辅助 = new 装备运行状态(旧辅助物品.物品号, byte.MaxValue, byte.MaxValue);
        var 人物 = 状态.队伍与人物.人物.ToArray();
        var 原人物 = 人物[0] with
        {
            等级 = 25,
            武器 = 旧武器,
            防具 = 旧防具,
            辅助 = 旧辅助,
            SP = 73,
        };
        人物[0] = 原人物;
        var 单位 = new 战场单位状态(
            0, 0, 战场阵营.我军, new 坐标(5, 5), 0, true, 100, 20, true,
            原人物.职业号, 原人物.等级,
            旧武器物品.物品号, 旧防具物品.物品号, 旧辅助物品.物品号,
            "原脚本方针0", null, null, 0, 原人物.SP, 原人物.经验, [],
            武器等级: 旧武器.等级, 武器经验: 旧武器.经验,
            防具等级: 旧防具.等级, 防具经验: 旧防具.经验,
            辅助等级: 旧辅助.等级, 辅助经验: 旧辅助.经验,
            原版活动类型: 2);
        var (地图宽, 地图高) = 模组.取得战场地图尺寸(状态.战场.地图号);
        var 占用表 = 原版战场占用表规则.写入(
            原版战场占用表规则.建立空表(),
            地图宽,
            地图高,
            单位.坐标,
            单位.记录号,
            单位.原版活动类型);
        状态 = 状态 with
        {
            队伍与人物 = 状态.队伍与人物 with { 人物 = 人物 },
            战场 = 状态.战场 with
            {
                进行中 = true,
                实例ID = Guid.Parse("52520148-0000-0000-0000-000000000001"),
                单位 = [单位],
                原版地图占用表 = 占用表,
                临时全局值 = [new 命名整数状态("天气类别", 0)],
            },
        };
        var 期望武器 = 职业号 == 148 ? new 装备运行状态(1, 1, 0) : 旧武器;
        var 期望防具 = 职业号 == 148 ? new 装备运行状态(61, 1, 0) : 旧防具;
        var 期望辅助 = 旧辅助;
        if (职业号 == 148)
        {
            Assert.False(当前版本装备与商店规则.可以装备(运行职业, 旧武器物品));
            Assert.False(当前版本装备与商店规则.可以装备(运行职业, 旧防具物品));
            Assert.Equal(2, 运行职业.装备许可[0]);
            Assert.Equal(0, 运行职业.装备许可[19]);
            Assert.Equal(0, 运行职业.装备许可[20]);
            Assert.Equal(12, 运行职业.装备许可[23]);
        }
        else if (职业号 == 80)
        {
            Assert.True(当前版本装备与商店规则.可以装备(运行职业, 旧武器物品));
            Assert.True(当前版本装备与商店规则.可以装备(运行职业, 旧防具物品));
        }
        else
        {
            Assert.All(运行职业.装备许可, 值 => Assert.Equal(0, 值));
        }
        Assert.Equal(旧辅助, 期望辅助);
        var 原长期五维 = Enumerable.Range(0, 5)
            .Select(位置 => 人物长期能力计算器.读取人物长期值(原人物, 位置))
            .ToArray();
        var 原随机 = 状态.随机数;

        var 结果 = 解释器.应用0x52兵种改变(状态, 0, 职业号);

        var 新人物 = 结果.队伍与人物.人物[0];
        var 新单位 = Assert.Single(结果.战场.单位);
        Assert.Equal(职业号, 新人物.职业号);
        Assert.Equal(期望武器, 新人物.武器);
        Assert.Equal(期望防具, 新人物.防具);
        Assert.Equal(期望辅助, 新人物.辅助);
        Assert.Equal((职业号, 期望武器.物品号, 期望武器.等级, 期望武器.经验),
            (新单位.职业号, (int?)新单位.武器号, 新单位.武器等级, 新单位.武器经验));
        Assert.Equal((期望防具.物品号, 期望防具.等级, 期望防具.经验),
            ((int?)新单位.防具号, 新单位.防具等级, 新单位.防具经验));
        Assert.Equal((期望辅助.物品号, 期望辅助.等级, 期望辅助.经验),
            ((int?)新单位.辅助号, 新单位.辅助等级, 新单位.辅助经验));
        Assert.Equal((原人物.等级, 原人物.经验, 原人物.长期HP, 原人物.长期MP, 原人物.SP),
            (新人物.等级, 新人物.经验, 新人物.长期HP, 新人物.长期MP, 新人物.SP));
        Assert.Equal(原人物.已学招式, 新人物.已学招式);
        Assert.Equal(原长期五维, Enumerable.Range(0, 5)
            .Select(位置 => 人物长期能力计算器.读取人物长期值(新人物, 位置)).ToArray());
        断言完整随机相等(原随机, 结果.随机数);

        if (职业号 == 148)
        {
            var (文件路径, 临时目录, 期望JSON, 旧状态) =
                正式职业一四八兵种改变并写出(解释器, 状态, 模组);
            强制确认旧兵种改变状态已释放(旧状态);
            try
            {
                var 读取 = 新引擎存档读取器.尝试读取(文件路径, 模组);
                Assert.True(读取.成功, 读取.错误?.说明);
                var 回读 = Assert.IsType<游戏状态>(读取.状态);
                Assert.False(旧状态.TryGetTarget(out var 旧根) && ReferenceEquals(旧根, 回读));
                var 期望 = 模组包Json.反序列化<游戏状态>(期望JSON);
                Assert.NotSame(期望, 回读);
                Assert.True(游戏状态比较器.比较(期望, 回读).完全一致);
                var 回读人物 = 回读.队伍与人物.人物[0];
                var 回读单位 = Assert.Single(回读.战场.单位);
                Assert.Equal(148, 回读人物.职业号);
                Assert.Equal(期望武器, 回读人物.武器);
                Assert.Equal(期望防具, 回读人物.防具);
                Assert.Equal(期望辅助, 回读人物.辅助);
                Assert.Equal((148, 1, 1, 0, 61, 1, 0, 84, byte.MaxValue, byte.MaxValue),
                    (回读单位.职业号, 回读单位.武器号, 回读单位.武器等级, 回读单位.武器经验,
                        回读单位.防具号, 回读单位.防具等级, 回读单位.防具经验,
                        回读单位.辅助号, 回读单位.辅助等级, 回读单位.辅助经验));
                断言完整随机相等(期望.随机数, 回读.随机数);
            }
            finally
            {
                清理兵种改变存档目录(临时目录);
                Assert.False(Directory.Exists(Path.GetFullPath(临时目录)));
            }
        }
    }

    [Fact]
    [Trait("类别", "真实模组")]
    public void 兵种改变三个特殊选择器失败原子而合法活动单位同步职业()
    {
        var 模组 = 打开真实模组包()!;
        var 解释器 = new 第一阶段EEX解释器(模组);
        var 状态 = 新游戏状态工厂.建立(模组, 固定本局ID, 固定时间);
        var 原人物 = 状态.队伍与人物.人物[12];
        var 单位 = new 战场单位状态(
            0,
            12,
            战场阵营.我军,
            new 坐标(5, 5),
            0,
            true,
            100,
            20,
            true,
            原人物.职业号,
            原人物.等级,
            原人物.武器.物品号 ?? -1,
            原人物.防具.物品号 ?? -1,
            原人物.辅助.物品号 ?? -1,
            "原脚本方针0",
            null,
            null,
            0,
            原人物.SP,
            原人物.经验,
            [],
            原版活动类型: 2);
        状态 = 状态 with
        {
            战场 = 状态.战场 with
            {
                进行中 = true,
                原版当前战场对象人物号 = 12,
                单位 = [单位],
            },
        };
        var 原随机 = 状态.随机数;

        foreach (var 选择器 in new[] { 0x400, 0x401, 0x402 })
        {
            var 活动一 = 状态 with
            {
                战场 = 状态.战场 with
                {
                    单位 = [单位 with { 原版活动类型 = 1 }],
                },
            };
            Assert.Same(活动一, 解释器.应用0x52兵种改变(活动一, 选择器, 80));

            var 活动三 = 状态 with
            {
                战场 = 状态.战场 with
                {
                    单位 = [单位 with { 原版活动类型 = 3 }],
                },
            };
            Assert.Same(活动三, 解释器.应用0x52兵种改变(活动三, 选择器, 80));

            var 零HP = 状态 with
            {
                战场 = 状态.战场 with { 单位 = [单位 with { HP = 0 }] },
            };
            Assert.Same(零HP, 解释器.应用0x52兵种改变(零HP, 选择器, 80));

            var 无匹配 = 状态 with
            {
                战场 = 状态.战场 with { 单位 = [单位 with { 静态人物号 = 13 }] },
            };
            Assert.Same(无匹配, 解释器.应用0x52兵种改变(无匹配, 选择器, 80));

            var 首条非法 = 状态 with
            {
                战场 = 状态.战场 with
                {
                    单位 =
                    [
                        单位 with { 原版活动类型 = 1 },
                        单位 with { 记录号 = 1, 原版活动类型 = 2 },
                    ],
                },
            };
            Assert.Same(首条非法, 解释器.应用0x52兵种改变(首条非法, 选择器, 80));

            foreach (var 有效HP in new[] { 1, int.MinValue, -1 })
            {
                var 有效状态 = 状态 with
                {
                    战场 = 状态.战场 with { 单位 = [单位 with { HP = 有效HP }] },
                };
                var 有效结果 = 解释器.应用0x52兵种改变(有效状态, 选择器, 80);
                Assert.Equal(80, 有效结果.队伍与人物.人物[12].职业号);
                Assert.Equal(80, Assert.Single(有效结果.战场.单位).职业号);
                断言完整随机相等(原随机, 有效结果.随机数);
            }

            断言完整随机相等(原随机, 活动一.随机数);
            断言完整随机相等(原随机, 活动三.随机数);
            断言完整随机相等(原随机, 零HP.随机数);
            断言完整随机相等(原随机, 无匹配.随机数);
            断言完整随机相等(原随机, 首条非法.随机数);
        }

        var 合法 = 解释器.应用0x52兵种改变(状态, 0x400, 80);
        Assert.Equal(80, 合法.队伍与人物.人物[12].职业号);
        Assert.Equal(80, Assert.Single(合法.战场.单位).职业号);
        断言完整随机相等(原随机, 合法.随机数);
    }

    [Fact]
    [Trait("类别", "真实模组")]
    public void 兵种改变按BYTE写入复核装备并立即同步战场单位()
    {
        var 模组 = 打开真实模组包()!;
        var 解释器 = new 第一阶段EEX解释器(模组);
        var 状态 = 新游戏状态工厂.建立(模组, 固定本局ID, 固定时间);
        var 旧武器 = 模组.DATA.基础物品.First(项 =>
            当前版本装备与商店规则.取得装备槽位(项) == 装备槽位.武器);
        var 新职业 = 模组.DATA.职业详细.First(项 =>
            !当前版本装备与商店规则.可以装备(模组.DATA, 项.职业号, 旧武器.物品号)
            && 项.装备许可.Take(20).Any(值 => 值 != 0));
        var 人物 = 状态.队伍与人物.人物.ToArray();
        人物[0] = 人物[0] with
        {
            等级 = 25,
            武器 = new 装备运行状态(旧武器.物品号, 4, 77),
        };
        var 单位 = new 战场单位状态(
            0,
            0,
            战场阵营.我军,
            new 坐标(5, 5),
            0,
            true,
            100,
            20,
            true,
            人物[0].职业号,
            人物[0].等级,
            旧武器.物品号,
            人物[0].防具.物品号 ?? -1,
            人物[0].辅助.物品号 ?? -1,
            "原剧本方针0",
            null,
            null,
            0,
            0,
            0,
            [],
            武器等级: 4,
            武器经验: 77,
            原版活动类型: 2,
            原版阵营分类: 0);
        var (地图宽, 地图高) = 模组.取得战场地图尺寸(状态.战场.地图号);
        var 占用表 = 原版战场占用表规则.写入(
            原版战场占用表规则.建立空表(),
            地图宽,
            地图高,
            单位.坐标,
            单位.记录号,
            单位.原版活动类型);
        状态 = 状态 with
        {
            队伍与人物 = 状态.队伍与人物 with { 人物 = 人物 },
            战场 = 状态.战场 with
            {
                进行中 = true,
                单位 = [单位],
                原版地图占用表 = 占用表,
            },
        };
        var 原仓库 = 状态.背包和金钱.装备实例.ToArray();
        var 原随机 = 状态.随机数;

        var 结果 = 解释器.应用0x52兵种改变(状态, 0, 新职业.职业号 + 0x100);

        var 新人物 = 结果.队伍与人物.人物[0];
        var 新单位 = Assert.Single(结果.战场.单位);
        Assert.Equal(新职业.职业号, 新人物.职业号);
        Assert.Equal(新人物.职业号, 新单位.职业号);
        Assert.NotEqual(旧武器.物品号, 新人物.武器.物品号);
        Assert.True(当前版本装备与商店规则.可以装备(
            模组.DATA,
            新职业.职业号,
            新人物.武器.物品号!.Value));
        Assert.Equal(新人物.武器.物品号, 新单位.武器号);
        Assert.Equal(新人物.武器.等级, 新单位.武器等级);
        Assert.Equal(新人物.武器.经验, 新单位.武器经验);
        Assert.Equal(原仓库, 结果.背包和金钱.装备实例);
        Assert.Equal(原随机, 结果.随机数);
    }

    [Fact]
    [Trait("类别", "真实模组")]
    public void 兵种改变特殊选择器失败时不修改而普通人物重建成功()
    {
        var 模组 = 打开真实模组包()!;
        var 解释器 = new 第一阶段EEX解释器(模组);
        var 状态 = 新游戏状态工厂.建立(模组, 固定本局ID, 固定时间);

        var 战中状态 = 状态 with
        {
            战场 = 状态.战场 with
            {
                进行中 = true,
                原版地图占用表 = 原版战场占用表规则.建立空表(),
            },
        };
        var 原JSON = 模组包Json.序列化(战中状态);
        var 原随机 = 战中状态.随机数;
        var 选择失败 = 解释器.应用0x52兵种改变(战中状态, 0x400, 1);
        Assert.Same(战中状态, 选择失败);
        Assert.Equal(原JSON, 模组包Json.序列化(选择失败));
        断言完整随机相等(原随机, 选择失败.随机数);

        var 普通人物 = 解释器.应用0x52兵种改变(写扩展整数(状态, 4081, 1), 0, 1);
        Assert.Equal(1, 普通人物.队伍与人物.人物[0].职业号);
    }

    [Fact]
    [Trait("类别", "真实模组")]
    public void 协议六合成零五四经公开解释器冻结空操作与零HP批量离场()
    {
        const string 期望清单SHA =
            "82d240b25c9adfc31c4b93e4b66b3c7178982f375ec0b362b97ca20feb5f13d3";
        var 路径 = Environment.GetEnvironmentVariable("E5_TEST_EEX54_PACKAGE_DIR");
        Assert.False(string.IsNullOrWhiteSpace(路径));
        var 清单路径 = Path.Combine(路径!, "模组清单.json");
        Assert.Equal(
            期望清单SHA,
            Convert.ToHexStringLower(SHA256.HashData(File.ReadAllBytes(清单路径))));

        var 模组 = 只读模组包.打开(路径!);
        var 剧本 = 模组.取得剧本("S_00.EEX");
        var 场景 = Assert.Single(剧本.场景, 项 => 项.场景号 == 2);
        var 段 = Assert.Single(场景.段, 项 => 项.段号 == 1);
        var 命令 = Assert.Single(段.命令, 项 => 项.全局序号 == 54);
        Assert.Equal(0x54, 命令.指令号);
        Assert.Empty(命令.参数);
        var 解释器 = new 第一阶段EEX解释器(模组);

        游戏状态 装入合成命令(游戏状态 状态) => 解释器.开始场景(
            解释器.装入剧本(
                状态,
                new 剧本请求(剧本类别.S战场, 0),
                "协议6合成0x54正式消费者"),
            2,
            1,
            "协议6合成0x54公开场景入口");

        var 战场外 = 装入合成命令(新游戏状态工厂.建立(模组, 固定本局ID, 固定时间));
        var 战场外规则前 = JsonSerializer.SerializeToUtf8Bytes(战场外.战场);
        var 战场外随机前 = JsonSerializer.SerializeToUtf8Bytes(战场外.随机数);
        var 战场外结果 = 解释器.推进(战场外);
        Assert.True(
            战场外结果.类型 != 剧本推进结果类型.错误,
            战场外结果.状态.错误与诊断.最近错误说明);
        Assert.Null(战场外结果.等待);
        Assert.Equal(战场外规则前, JsonSerializer.SerializeToUtf8Bytes(战场外结果.状态.战场));
        Assert.Equal(战场外随机前, JsonSerializer.SerializeToUtf8Bytes(战场外结果.状态.随机数));

        static 战场单位状态 建立单位(
            只读模组包 模组,
            int 记录号,
            byte 活动类型,
            int HP,
            坐标 坐标)
        {
            var 人物号 = 记录号 % 模组.DATA.人物.Count;
            return new 战场单位状态(
                记录号,
                人物号,
                战场阵营.我军,
                坐标,
                0,
                活动类型 == 2,
                HP,
                37,
                活动类型 == 2,
                模组.DATA.人物[人物号].职业号,
                12,
                -1,
                -1,
                -1,
                "协议6合成0x54",
                null,
                null,
                0,
                0,
                0,
                [new 命名整数状态("异常状态位", 0x1E)],
                隐藏: 活动类型 != 2,
                原版活动类型: 活动类型,
                原版阵营分类: 0);
        }

        战场单位状态[] 单位 =
        [
            建立单位(模组, 90, 2, 0, new 坐标(1, 1)),
            建立单位(模组, 1, 1, 0, new 坐标(2, 1)),
            建立单位(模组, 114, 2, 0, new 坐标(3, 1)),
            建立单位(模组, 9, 2, -1, new 坐标(4, 1)),
            建立单位(模组, 5, 2, 0, new 坐标(5, 1)),
            建立单位(模组, 2, 3, 0, new 坐标(6, 1)),
            建立单位(模组, 3, 2, 1, new 坐标(7, 1)),
        ];
        IReadOnlyList<byte> 占用表 = 原版战场占用表规则.建立空表();
        foreach (var 当前 in 单位)
        {
            占用表 = 原版战场占用表规则.写入(
                占用表,
                18,
                24,
                当前.坐标,
                当前.记录号,
                当前.原版活动类型);
        }

        var 战中 = 新游戏状态工厂.建立(模组, 固定本局ID, 固定时间) with
        {
            战场 = 新游戏状态工厂.建立(模组, 固定本局ID, 固定时间).战场 with
            {
                进行中 = true,
                实例ID = 固定本局ID,
                单位 = 单位,
                原版地图占用表 = 占用表,
                表现事件 = [],
                临时全局值 =
                [
                    new 命名整数状态("天气类别", 0),
                ],
            },
            随机数 = new 随机数状态(
                0xEE540001,
                Enumerable.Range(0, 200).Select(值 => (值 * 7 + 3) % 101).ToArray(),
                17,
                29,
                战场阵营.敌军,
                54001,
                "协议6合成0x54",
                4,
                new 坐标(8, 9),
                7),
        };
        战中 = 装入合成命令(战中);
        var 随机前 = JsonSerializer.SerializeToUtf8Bytes(战中.随机数);
        var 未处理前 = 战中.战场.单位
            .Where(项 => 项.记录号 is 1 or 2 or 3 or 9)
            .ToDictionary(项 => 项.记录号, 项 => JsonSerializer.SerializeToUtf8Bytes(项));

        var 结果 = 解释器.推进(战中, 最大命令数: 1);

        Assert.Equal(剧本推进结果类型.等待, 结果.类型);
        var 等待 = Assert.IsType<剧本等待请求>(结果.等待);
        Assert.Equal(剧本等待类型.战场, 等待.类型);
        Assert.Equal(0x54, 等待.指令号);
        Assert.Equal("战场撤退确认", 等待.用途);
        Assert.Equal(等待.任务ID, 结果.状态.剧本解释器.等待任务ID);
        Assert.Null(结果.状态.战场.离场表现屏障);
        Assert.Equal([5, 90, 114], 结果.状态.战场.表现事件.Select(项 => 项.目标.记录号));
        Assert.Equal([0L, 1L, 2L], 结果.状态.战场.表现事件.Select(项 => 项.序号));
        Assert.All(结果.状态.战场.表现事件, 项 => Assert.Equal(战斗表现事件类型.退场, 项.类型));
        foreach (var 记录号 in new[] { 5, 90, 114 })
        {
            var 已离场 = 结果.状态.战场.单位.Single(项 => 项.记录号 == 记录号);
            Assert.Equal(3, 已离场.原版活动类型);
            Assert.False(已离场.在场);
            Assert.Equal(0, 已离场.HP);
            Assert.Equal(
                原版战场占用表规则.空记录,
                原版战场占用表规则.读取(
                    结果.状态.战场.原版地图占用表,
                    18,
                    24,
                    已离场.坐标));
        }

        foreach (var 记录号 in new[] { 1, 2, 3, 9 })
        {
            var 原单位 = 战中.战场.单位.Single(项 => 项.记录号 == 记录号);
            var 新单位 = 结果.状态.战场.单位.Single(项 => 项.记录号 == 记录号);
            Assert.Equal(
                未处理前[记录号],
                JsonSerializer.SerializeToUtf8Bytes(新单位));
            Assert.Equal(
                原版战场占用表规则.读取(
                    战中.战场.原版地图占用表,
                    18,
                    24,
                    原单位.坐标),
                原版战场占用表规则.读取(
                    结果.状态.战场.原版地图占用表,
                    18,
                    24,
                    新单位.坐标));
        }

        Assert.Equal(200, 结果.状态.随机数.当前回合概率表.Length);
        Assert.Equal(随机前, JsonSerializer.SerializeToUtf8Bytes(结果.状态.随机数));
    }

    [Fact]
    [Trait("类别", "真实模组")]
    public void S02真实零三一单人消失保留HP且等待可保存后不重复离场()
    {
        var 模组 = 打开真实模组包() ?? throw new InvalidOperationException();
        var 解释器 = new 第一阶段EEX解释器(模组);
        var 剧本 = 模组.取得剧本("S_02.EEX");
        var 入口 = 查找真实命令(剧本, 命令 => 命令.全局序号 == 122);
        Assert.Equal(0x31, 入口.命令.指令号);
        Assert.Equal([0, 0, 0, 0, 0, 0, 6], 入口.命令.参数.Select(项 => 项.数值));

        var 状态 = 新游戏状态工厂.建立(模组, 固定本局ID, 固定时间);
        状态 = 解释器.装入剧本(
            状态,
            new 剧本请求(剧本类别.S战场, 2),
            "S02真实0x31单人消失公开解释器测试");
        var 人物 = 状态.队伍与人物.人物.ToArray();
        人物[0] = 人物[0] with { 加入状态 = 人物加入状态.已加入, 撤退数 = 7 };
        var 目标 = 建立脚本离场测试单位(
            模组,
            记录号: 12,
            人物号: 0,
            坐标: new 坐标(4, 5),
            HP: 73,
            阵营分类: 0);
        状态 = 状态 with
        {
            队伍与人物 = 状态.队伍与人物 with { 人物 = 人物 },
            战场 = 状态.战场 with
            {
                进行中 = true,
                实例ID = 固定本局ID,
                单位 = [目标],
                原版地图占用表 = 建立占用表(模组, 状态, [目标]),
                表现事件 = [],
                临时全局值 = [new 命名整数状态("天气类别", 0)],
            },
            随机数 = 建立脚本离场测试随机数("S02真实0x31"),
        };
        状态 = 定位到命令(状态, 入口.场景号, 入口.段号, 入口.命令);
        var 随机前 = JsonSerializer.SerializeToUtf8Bytes(状态.随机数);

        var 结果 = 解释器.推进(状态, 最大命令数: 1);

        Assert.True(
            结果.类型 != 剧本推进结果类型.错误,
            结果.状态.错误与诊断.最近错误说明);
        Assert.Equal(剧本推进结果类型.等待, 结果.类型);
        var 等待 = Assert.IsType<剧本等待请求>(结果.等待);
        Assert.Equal(剧本等待类型.战场, 等待.类型);
        Assert.Equal(0x31, 等待.指令号);
        Assert.Equal("武将消失", 等待.用途);
        Assert.Equal(等待.任务ID, 结果.状态.剧本解释器.等待任务ID);
        Assert.Null(结果.状态.战场.离场表现屏障);
        var 离场后 = Assert.Single(结果.状态.战场.单位);
        Assert.Equal(3, 离场后.原版活动类型);
        Assert.False(离场后.在场);
        Assert.Equal(73, 离场后.HP);
        Assert.Equal(7, 结果.状态.队伍与人物.人物[0].撤退数);
        Assert.Equal(
            原版战场占用表规则.空记录,
            原版战场占用表规则.读取(
                结果.状态.战场.原版地图占用表,
                模组.取得战场地图尺寸(状态.战场.地图号).宽,
                模组.取得战场地图尺寸(状态.战场.地图号).高,
                目标.坐标));
        var 事件 = Assert.Single(结果.状态.战场.表现事件);
        Assert.Equal(12, 事件.目标.记录号);
        Assert.True(事件.使用消失退场表现);
        Assert.Equal(200, 结果.状态.随机数.当前回合概率表.Length);
        Assert.Equal(随机前, JsonSerializer.SerializeToUtf8Bytes(结果.状态.随机数));

        核对脚本离场等待保存恢复不重复(
            解释器,
            模组,
            结果,
            期望事件数: 1,
            期望撤退数: [7]);
    }

    [Fact]
    [Trait("类别", "真实模组")]
    public void S10真实零五三矩形按Y后X离场且等待可保存后不重复撤退()
    {
        var 模组 = 打开真实模组包() ?? throw new InvalidOperationException();
        var 解释器 = new 第一阶段EEX解释器(模组);
        var 剧本 = 模组.取得剧本("S_10.EEX");
        var 入口 = 查找真实命令(剧本, 命令 => 命令.全局序号 == 365);
        Assert.Equal(0x53, 入口.命令.指令号);
        Assert.Equal(
            [1, 1026, 0, 0, 15, 23, 5, 0],
            入口.命令.参数.Select(项 => 项.数值));

        var 状态 = 新游戏状态工厂.建立(模组, 固定本局ID, 固定时间);
        状态 = 解释器.装入剧本(
            状态,
            new 剧本请求(剧本类别.S战场, 10),
            "S10真实0x53矩形撤退公开解释器测试");
        var 人物 = 状态.队伍与人物.人物.ToArray();
        foreach (var 人物号 in Enumerable.Range(0, 6))
        {
            人物[人物号] = 人物[人物号] with
            {
                加入状态 = 人物加入状态.已加入,
                撤退数 = 10 + 人物号,
            };
        }

        战场单位状态[] 单位 =
        [
            建立脚本离场测试单位(模组, 30, 0, new 坐标(4, 2), 71, 2),
            建立脚本离场测试单位(模组, 34, 4, new 坐标(16, 2), 75, 2),
            建立脚本离场测试单位(模组, 31, 1, new 坐标(1, 1), 72, 3),
            建立脚本离场测试单位(模组, 32, 2, new 坐标(0, 2), 73, 2),
            建立脚本离场测试单位(模组, 33, 3, new 坐标(2, 1), 74, 0),
            建立脚本离场测试单位(模组, 35, 5, new 坐标(3, 1), 76, 2, 活动类型: 3),
        ];
        状态 = 状态 with
        {
            队伍与人物 = 状态.队伍与人物 with { 人物 = 人物 },
            战场 = 状态.战场 with
            {
                进行中 = true,
                实例ID = 固定本局ID,
                单位 = 单位,
                原版地图占用表 = 建立占用表(模组, 状态, 单位),
                表现事件 = [],
                临时全局值 = [new 命名整数状态("天气类别", 0)],
            },
            随机数 = 建立脚本离场测试随机数("S10真实0x53"),
        };
        状态 = 定位到命令(状态, 入口.场景号, 入口.段号, 入口.命令);
        var 随机前 = JsonSerializer.SerializeToUtf8Bytes(状态.随机数);

        var 结果 = 解释器.推进(状态, 最大命令数: 1);

        Assert.True(
            结果.类型 != 剧本推进结果类型.错误,
            结果.状态.错误与诊断.最近错误说明);
        Assert.Equal(剧本推进结果类型.等待, 结果.类型);
        var 等待 = Assert.IsType<剧本等待请求>(结果.等待);
        Assert.Equal(剧本等待类型.战场, 等待.类型);
        Assert.Equal(0x53, 等待.指令号);
        Assert.Equal("战场撤退", 等待.用途);
        Assert.Equal(等待.任务ID, 结果.状态.剧本解释器.等待任务ID);
        Assert.Null(结果.状态.战场.离场表现屏障);
        Assert.Equal([31, 32, 30], 结果.状态.战场.表现事件.Select(项 => 项.目标.记录号));
        Assert.All(结果.状态.战场.表现事件, 项 => Assert.Equal(战斗表现事件类型.退场, 项.类型));
        foreach (var 记录号 in new[] { 30, 31, 32 })
        {
            var 原单位 = 状态.战场.单位.Single(项 => 项.记录号 == 记录号);
            var 新单位 = 结果.状态.战场.单位.Single(项 => 项.记录号 == 记录号);
            Assert.Equal(3, 新单位.原版活动类型);
            Assert.False(新单位.在场);
            Assert.Equal(原单位.HP, 新单位.HP);
            Assert.Equal(
                原版战场占用表规则.空记录,
                原版战场占用表规则.读取(
                    结果.状态.战场.原版地图占用表,
                    模组.取得战场地图尺寸(状态.战场.地图号).宽,
                    模组.取得战场地图尺寸(状态.战场.地图号).高,
                    原单位.坐标));
        }

        foreach (var 记录号 in new[] { 33, 34, 35 })
        {
            Assert.Equal(
                JsonSerializer.SerializeToUtf8Bytes(状态.战场.单位.Single(项 => 项.记录号 == 记录号)),
                JsonSerializer.SerializeToUtf8Bytes(结果.状态.战场.单位.Single(项 => 项.记录号 == 记录号)));
        }

        Assert.Equal([11, 12, 13], Enumerable.Range(0, 3).Select(人物号 => 结果.状态.队伍与人物.人物[人物号].撤退数));
        Assert.Equal(13, 结果.状态.队伍与人物.人物[3].撤退数);
        Assert.Equal(14, 结果.状态.队伍与人物.人物[4].撤退数);
        Assert.Equal(15, 结果.状态.队伍与人物.人物[5].撤退数);
        Assert.Equal(200, 结果.状态.随机数.当前回合概率表.Length);
        Assert.Equal(随机前, JsonSerializer.SerializeToUtf8Bytes(结果.状态.随机数));

        核对脚本离场等待保存恢复不重复(
            解释器,
            模组,
            结果,
            期望事件数: 3,
            期望撤退数: [11, 12, 13, 13, 14, 15]);
    }

    private static 战场单位状态 建立脚本离场测试单位(
        只读模组包 模组,
        int 记录号,
        int 人物号,
        坐标 坐标,
        int HP,
        byte 阵营分类,
        byte 活动类型 = 2)
    {
        var 人物 = 模组.DATA.人物[人物号];
        var 阵营 = 阵营分类 switch
        {
            0 => 战场阵营.我军,
            1 => 战场阵营.友军,
            2 => 战场阵营.敌军,
            _ => 战场阵营.援军,
        };
        return new 战场单位状态(
            记录号,
            人物号,
            阵营,
            坐标,
            0,
            活动类型 == 2,
            HP,
            37,
            活动类型 == 2,
            人物.职业号,
            Math.Max(1, (int)人物.初始级别),
            -1,
            -1,
            -1,
            "真实脚本离场测试",
            null,
            null,
            0,
            0,
            0,
            [new 命名整数状态("异常状态位", 0x1E)],
            隐藏: 活动类型 != 2,
            原版活动类型: 活动类型,
            原版阵营分类: 阵营分类);
    }

    private static 随机数状态 建立脚本离场测试随机数(string 动作) =>
        new(
            0x31530001,
            Enumerable.Range(0, 200).Select(值 => (值 * 11 + 5) % 101).ToArray(),
            17,
            29,
            战场阵营.敌军,
            315301,
            动作,
            4,
            new 坐标(8, 9),
            7);

    private static void 核对脚本离场等待保存恢复不重复(
        第一阶段EEX解释器 解释器,
        只读模组包 模组,
        剧本推进结果 等待结果,
        int 期望事件数,
        IReadOnlyList<int> 期望撤退数)
    {
        var 回读 = 存档回归工具.写出销毁并读回(
            等待结果.状态,
            模组,
            $"真实0x{等待结果.等待!.指令号:X2}脚本离场等待");
        Assert.True(游戏状态比较器.比较(等待结果.状态, 回读).完全一致);
        var 输入 = new 剧本输入(等待结果.等待.任务ID, 外部任务已完成: true);
        var 直接继续 = 解释器.推进(等待结果.状态, 输入, 最大命令数: 1);
        var 回读继续 = 解释器.推进(
            回读,
            new 剧本输入(回读.剧本解释器.等待任务ID!.Value, 外部任务已完成: true),
            最大命令数: 1);

        Assert.True(游戏状态比较器.比较(直接继续.状态, 回读继续.状态).完全一致);
        Assert.Equal(期望事件数, 直接继续.状态.战场.表现事件.Count);
        Assert.Equal(
            期望撤退数,
            直接继续.状态.队伍与人物.人物.Take(期望撤退数.Count).Select(人物 => 人物.撤退数));
    }

    private static (游戏状态 状态, int 目标人物号, int 其他人物号) 建立共享SP复活状态(
        只读模组包 模组,
        第一阶段EEX解释器 解释器,
        int S编号,
        int 场景号,
        int 段号,
        EEX命令 命令,
        int? 四零九五值,
        byte 目标活动类型,
        bool 包含目标,
        bool 相对复活)
    {
        var 目标人物号 = 命令.参数[1].数值!.Value;
        var 其他人物号 = 相对复活
            ? 命令.参数[3].数值!.Value
            : 目标人物号 == 0 ? 1 : 0;
        var 状态 = 新游戏状态工厂.建立(模组, 固定本局ID, 固定时间);
        状态 = 解释器.装入剧本(
            状态,
            new 剧本请求(剧本类别.S战场, S编号),
            "0x481107人物共享SP规则红门");
        var 人物 = 状态.队伍与人物.人物.ToArray();
        var 目标人物位置 = Array.FindIndex(人物, 项 => 项.静态人物号 == 目标人物号);
        var 其他人物位置 = Array.FindIndex(人物, 项 => 项.静态人物号 == 其他人物号);
        Assert.True(目标人物位置 >= 0);
        Assert.True(其他人物位置 >= 0);
        人物[目标人物位置] = 人物[目标人物位置] with { SP = 173 };
        人物[其他人物位置] = 人物[其他人物位置] with { SP = 91 };

        var 单位 = new List<战场单位状态>();
        if (包含目标)
        {
            var 目标记录号 = 命令.参数[0].数值 == 0
                ? 7
                : 命令.参数[2].数值!.Value;
            单位.Add(建立共享SP测试单位(
                模组,
                目标记录号,
                目标人物号,
                new 坐标(1, 1),
                目标活动类型,
                173));
            单位.Add(建立共享SP测试单位(
                模组,
                114,
                目标人物号,
                new 坐标(2, 2),
                2,
                173));
        }

        单位.Add(建立共享SP测试单位(
            模组,
            113,
            其他人物号,
            new 坐标(6, 6),
            2,
            91));
        var 地图 = 第一阶段战场地图.读取(模组, 状态.战场.地图号);
        IReadOnlyList<byte> 占用表 = 原版战场占用表规则.建立空表();
        foreach (var 当前 in 单位.Where(项 => 项.原版活动类型 == 2))
        {
            占用表 = 原版战场占用表规则.写入(
                占用表,
                地图.宽,
                地图.高,
                当前.坐标,
                当前.记录号,
                当前.原版活动类型);
        }

        状态 = 状态 with
        {
            队伍与人物 = 状态.队伍与人物 with { 人物 = 人物 },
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
            随机数 = 状态.随机数 with
            {
                全局随机状态 = 0x481107A5,
                当前回合概率表 = Enumerable.Range(0, 200).Select(值 => (值 * 3 + 1) % 101).ToArray(),
                我方表位置 = 17,
                敌方表位置 = 29,
                当前使用方 = 战场阵营.敌军,
                随机消耗序号 = 481107,
                当前动作 = "0x481107红门",
                攻击轮次 = 4,
                目标位置 = new 坐标(8, 9),
                概率来源阶段 = 7,
            },
        };
        if (四零九五值 is int 值)
        {
            状态 = 写扩展整数(状态, 4095, 值);
        }

        return (定位到命令(状态, 场景号, 段号, 命令), 目标人物号, 其他人物号);
    }

    private static 战场单位状态 建立共享SP测试单位(
        只读模组包 模组,
        int 记录号,
        int 人物号,
        坐标 坐标,
        byte 活动类型,
        int SP)
    {
        var 人物 = 模组.DATA.人物[人物号];
        return new 战场单位状态(
            记录号,
            人物号,
            战场阵营.我军,
            坐标,
            0,
            活动类型 == 2,
            活动类型 == 2 ? 100 : 0,
            活动类型 == 2 ? 50 : 0,
            false,
            人物.职业号,
            Math.Max(1, (int)人物.初始级别),
            -1,
            -1,
            -1,
            "原脚本方针0",
            null,
            null,
            0,
            SP,
            0,
            [new 命名整数状态("异常状态位", 0x1E)],
            隐藏: 活动类型 != 2,
            原版活动类型: 活动类型,
            原版阵营分类: 0);
    }

    private static 游戏状态 定位到命令(
        游戏状态 状态,
        int 场景号,
        int 段号,
        EEX命令 命令) =>
        状态 with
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

    private static (int 场景号, int 段号, EEX命令 命令) 查找真实命令(
        EEX剧本 剧本,
        Func<EEX命令, bool> 条件)
    {
        foreach (var 场景 in 剧本.场景)
        {
            foreach (var 段 in 场景.段)
            {
                var 命令 = 展平命令(段.命令).FirstOrDefault(条件);
                if (命令 is not null)
                {
                    return (场景.场景号, 段.段号, 命令);
                }
            }
        }

        throw new Xunit.Sdk.XunitException($"{剧本.文件}没有找到目标命令。");
    }

    private static (只读模组包 模组, int 场景号, int 段号, EEX命令 命令)
        建立受控兵种改变模组(只读模组包 原模组, int 人物号, int 职业号)
    {
        var 原剧本 = 原模组.取得剧本("R_00.EEX");
        var 原位置 = 查找真实命令(原剧本, 命令 => 命令.指令号 == 0x52 && 命令.参数.Count == 2);
        var 原命令 = 原位置.命令;
        var 数值 = new[] { 人物号, 职业号 };
        var 受控命令 = 原命令 with
        {
            参数 = 原命令.参数.Select((参数, 位置) => 参数 with { 数值 = 数值[位置] }).ToArray(),
        };
        var 剧本 = 原剧本 with
        {
            场景 = 原剧本.场景.Select(场景 => 场景 with
            {
                段 = 场景.段.Select(段 => 段 with
                {
                    命令 = 段.命令.Select(命令 => 替换受控命令(命令, 原命令.全局序号, 受控命令)).ToArray(),
                }).ToArray(),
            }).ToArray(),
        };
        var 剧本索引 = 原模组.剧本文件.ToDictionary(
            文件 => 文件,
            原模组.取得剧本,
            StringComparer.OrdinalIgnoreCase);
        剧本索引[剧本.文件] = 剧本;
        var 构造器 = typeof(只读模组包)
            .GetConstructors(BindingFlags.Instance | BindingFlags.NonPublic)
            .Single();
        var 模组 = (只读模组包)构造器.Invoke([
            原模组.根目录,
            原模组.清单,
            原模组.身份,
            原模组.DATA,
            原模组.职业兼容窗口,
            原模组.物品,
            剧本索引,
        ]);
        return (模组, 原位置.场景号, 原位置.段号, 受控命令);
    }

    private static EEX命令 替换受控命令(EEX命令 命令, int 全局序号, EEX命令 受控命令) =>
        命令.全局序号 == 全局序号
            ? 受控命令
            : 命令.子块 is null
                ? 命令
                : 命令 with
                {
                    子块 = 命令.子块 with
                    {
                        命令 = 命令.子块.命令
                            .Select(子命令 => 替换受控命令(子命令, 全局序号, 受控命令))
                            .ToArray(),
                    },
                };

    private static IEnumerable<EEX命令> 展平命令(IEnumerable<EEX命令> 命令)
    {
        foreach (var 当前 in 命令)
        {
            yield return 当前;
            if (当前.子块 is null)
            {
                continue;
            }

            foreach (var 子命令 in 展平命令(当前.子块.命令))
            {
                yield return 子命令;
            }
        }
    }

    private static 剧本推进结果 跑完当前场景(
        第一阶段EEX解释器 解释器,
        游戏状态 初始)
    {
        var 结果 = 解释器.推进(初始);
        for (var i = 0; i < 200 && 结果.类型 == 剧本推进结果类型.等待; i += 1)
        {
            var 等待 = 结果.等待!;
            var 输入 = 等待.类型 switch
            {
                剧本等待类型.延时 => new 剧本输入(
                    等待.任务ID,
                    经过兼容时间格: long.MaxValue),
                剧本等待类型.文字 => new 剧本输入(等待.任务ID, 已确认: true),
                剧本等待类型.选择 => new 剧本输入(等待.任务ID, 选择位置: 0),
                剧本等待类型.姓名输入 => new 剧本输入(
                    等待.任务ID,
                    输入文字: "金权"),
                _ => new 剧本输入(等待.任务ID, 外部任务已完成: true),
            };
            结果 = 解释器.推进(结果.状态, 输入);
        }

        return 结果;
    }

    private static 剧本推进结果 完成并核对R人物移动恢复(
        自由R事件派发器 派发器,
        剧本推进结果 结果,
        只读模组包 模组,
        ref bool 已核对移动)
    {
        for (var i = 0; i < 2000 && 结果.类型 == 剧本推进结果类型.等待; i += 1)
        {
            var 等待 = 结果.等待!;
            if (等待.类型 == 剧本等待类型.单挑
                && 结果.状态.单挑.结果码 is null)
            {
                var 单挑状态 = 结果.状态;
                foreach (var 选择 in new[] { 0, 0, 0, 2, 0, 1 })
                {
                    单挑状态 = 第一阶段单挑系统.提交选择(单挑状态, 选择);
                    if (单挑状态.单挑.结果码 is not null)
                    {
                        break;
                    }
                }

                结果 = 结果 with { 状态 = 单挑状态 };
            }

            var 输入 = 建立普通测试输入(等待);
            if (!已核对移动 && 等待.类型 == 剧本等待类型.R人物移动)
            {
                var 回读 = 存档回归工具.写出销毁并读回(
                    结果.状态,
                    模组,
                    "R人物移动中");
                var 直接继续 = 派发器.继续(结果.状态, 输入);
                var 回读继续 = 派发器.继续(回读, 输入);
                Assert.True(
                    游戏状态比较器.比较(直接继续.状态, 回读继续.状态).完全一致);
                结果 = 直接继续;
                已核对移动 = true;
            }
            else
            {
                结果 = 派发器.继续(结果.状态, 输入);
            }
        }

        return 结果;
    }

    private static 剧本输入 建立普通测试输入(剧本等待请求 等待) =>
        等待.类型 switch
        {
            剧本等待类型.延时 => new 剧本输入(
                等待.任务ID,
                经过兼容时间格: long.MaxValue),
            剧本等待类型.文字 => new 剧本输入(等待.任务ID, 已确认: true),
            剧本等待类型.选择 => new 剧本输入(等待.任务ID, 选择位置: 0),
            剧本等待类型.姓名输入 => new 剧本输入(
                等待.任务ID,
                输入文字: "金权"),
            _ => new 剧本输入(等待.任务ID, 外部任务已完成: true),
        };

    private static 游戏状态 跑到自由R(
        第一阶段EEX解释器 解释器,
        只读模组包 模组)
    {
        var 当前 = 新游戏状态工厂.建立(模组, 固定本局ID, 固定时间);
        for (var 场景号 = 1; 场景号 <= 4; 场景号 += 1)
        {
            if (场景号 > 1)
            {
                当前 = 解释器.开始场景(
                    当前,
                    场景号,
                    触发来源: $"测试进入场景{场景号}");
            }

            var 完成 = 跑完当前场景(解释器, 当前);
            Assert.Equal(剧本推进结果类型.场景结束, 完成.类型);
            当前 = 完成.状态;
        }

        Assert.True(当前.R剧情场景.自由R取得控制权);
        return 当前;
    }

    private static 剧本推进结果 跑完自由R扫描(
        自由R事件派发器 派发器,
        剧本推进结果 结果)
    {
        for (var i = 0; i < 2000 && 结果.类型 == 剧本推进结果类型.等待; i += 1)
        {
            var 等待 = 结果.等待!;
            if (等待.类型 == 剧本等待类型.单挑
                && 结果.状态.单挑.结果码 is null)
            {
                var 已决出胜负 = 结果.状态;
                foreach (var 选择 in new[] { 0, 0, 0, 2, 0, 1 })
                {
                    已决出胜负 = 第一阶段单挑系统.提交选择(已决出胜负, 选择);
                    if (已决出胜负.单挑.结果码 is not null)
                    {
                        break;
                    }
                }

                Assert.Equal(1, 已决出胜负.单挑.结果码);
                结果 = 结果 with
                {
                    状态 = 已决出胜负,
                };
            }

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
            结果 = 派发器.继续(结果.状态, 输入);
        }

        return 结果;
    }

    private static 剧本推进结果 点击并完成(
        自由R事件派发器 派发器,
        游戏状态 状态,
        int 人物号)
    {
        var 结果 = 跑完自由R扫描(派发器, 派发器.开始点击(状态, 人物号));
        if (结果.类型 == 剧本推进结果类型.错误)
        {
            throw new Xunit.Sdk.XunitException(结果.状态.错误与诊断.最近错误说明);
        }

        return 结果;
    }

    private static 游戏状态 刷新并完成(
        自由R事件派发器 派发器,
        游戏状态 状态) =>
        跑完自由R扫描(派发器, 派发器.开始刷新(状态)).状态;

    private static void 要求可点击(游戏状态 状态, int 人物号, string 用途)
    {
        var 实际 = 状态.R剧情场景.对象
            .Where(项 => 项.可见 && 项.可点击)
            .Select(项 => 项.静态人物号)
            .Order()
            .ToArray();
        Assert.True(
            实际.Contains(人物号),
            $"{用途}{人物号}没有出现。当前场所：{状态.R剧情场景.场所名}；可点对象：{string.Join(',', 实际)}");
    }

    private static 游戏状态 建立四零八一职业一四八活动状态(只读模组包 模组)
    {
        var 状态 = 新游戏状态工厂.建立(模组, 固定本局ID, 固定时间);
        var 人物 = 状态.队伍与人物.人物.ToArray();
        var 原人物 = 人物[0] with
        {
            等级 = 25,
            武器 = new 装备运行状态(43, 4, 77),
            防具 = new 装备运行状态(57, 3, 55),
            辅助 = new 装备运行状态(84, byte.MaxValue, byte.MaxValue),
        };
        人物[0] = 原人物;
        var 单位 = new 战场单位状态(
            0, 0, 战场阵营.我军, new 坐标(5, 5), 0, true, 1, 1, true,
            原人物.职业号, 25, 43, 57, 84, "原脚本方针0", null, null, 0,
            原人物.SP, 原人物.经验, [],
            武器等级: 4, 武器经验: 77, 防具等级: 3, 防具经验: 55,
            辅助等级: byte.MaxValue, 辅助经验: byte.MaxValue, 原版活动类型: 2);
        var (地图宽, 地图高) = 模组.取得战场地图尺寸(状态.战场.地图号);
        var 占用表 = 原版战场占用表规则.写入(
            原版战场占用表规则.建立空表(), 地图宽, 地图高, 单位.坐标, 单位.记录号, 单位.原版活动类型);
        return 写扩展整数(
            状态 with
            {
                队伍与人物 = 状态.队伍与人物 with { 人物 = 人物 },
                战场 = 状态.战场 with
                {
                    进行中 = true,
                    实例ID = Guid.Parse("52524081-0000-0000-0000-000000000001"),
                    单位 = [单位],
                    原版地图占用表 = 占用表,
                    临时全局值 = [new 命名整数状态("天气类别", 0)],
                },
            },
            4081,
            1);
    }

    [MethodImpl(MethodImplOptions.NoInlining | MethodImplOptions.NoOptimization)]
    private static (string 文件路径, string 临时目录, byte[] 期望JSON, WeakReference<游戏状态> 旧状态)
        正式四零八一重建并写出(第一阶段EEX解释器 解释器, 游戏状态 状态, 只读模组包 模组)
    {
        var 重建后 = 解释器.应用0x52兵种改变(状态, 0, 148);
        var 期望JSON = 模组包Json.序列化(重建后);
        var 旧状态 = new WeakReference<游戏状态>(重建后);
        var 临时目录 = 建立测试产物目录("career-high-eex-52-r1-");
        var 写出 = 新引擎存档写入器.保存(
            重建后, 模组, 临时目录, null, "0x52 4081重建账本", "", 固定时间,
            Guid.Parse("52524081-0000-0000-0000-000000000052"));
        return (写出.文件路径, 临时目录, 期望JSON, 旧状态);
    }

    [MethodImpl(MethodImplOptions.NoInlining | MethodImplOptions.NoOptimization)]
    private static (string 文件路径, string 临时目录, byte[] 期望JSON, WeakReference<游戏状态> 旧状态)
        正式职业一四八兵种改变并写出(
            第一阶段EEX解释器 解释器,
            游戏状态 状态,
            只读模组包 模组)
    {
        var 兵种改变后 = 解释器.应用0x52兵种改变(状态, 0, 148);
        var 期望JSON = 模组包Json.序列化(兵种改变后);
        var 旧状态 = new WeakReference<游戏状态>(兵种改变后);
        var 临时目录 = 建立测试产物目录("career-high-eex-52-r1-");
        var 写出 = 新引擎存档写入器.保存(
            兵种改变后,
            模组,
            临时目录,
            null,
            "0x52职业148三槽账本",
            "",
            固定时间,
            Guid.Parse("52520148-0000-0000-0000-000000000052"));
        return (写出.文件路径, 临时目录, 期望JSON, 旧状态);
    }

    private static void 强制确认旧兵种改变状态已释放(WeakReference<游戏状态> 旧状态)
    {
        GC.Collect(2, GCCollectionMode.Forced, blocking: true, compacting: true);
        GC.WaitForPendingFinalizers();
        GC.Collect(2, GCCollectionMode.Forced, blocking: true, compacting: true);
        Assert.False(旧状态.TryGetTarget(out _));
    }

    private static void 清理兵种改变存档目录(string 临时目录)
    {
        var 完整目录 = Path.GetFullPath(临时目录);
        var 临时根 = 取得测试产物根();
        var 父目录 = Path.GetDirectoryName(完整目录);
        var 目录名 = Path.GetFileName(完整目录);
        if (Directory.Exists(完整目录)
            && string.Equals(父目录, 临时根, StringComparison.OrdinalIgnoreCase)
            && 目录名.StartsWith("career-high-eex-52-r1-", StringComparison.Ordinal))
        {
            Directory.Delete(完整目录, recursive: true);
        }
    }

    private static string 建立测试产物目录(string 前缀) =>
        Path.Combine(取得测试产物根(), $"{前缀}{Guid.NewGuid():N}");

    private const string EEX51存档目录前缀 = "eex-51-full-side-effect-r1-";

    [MethodImpl(MethodImplOptions.NoInlining | MethodImplOptions.NoOptimization)]
    private static (byte[] 独立快照, string 存档文件, string 存档目录, WeakReference<游戏状态> 旧根)
        写出EEX51状态并释放旧根(
            byte[] 独立快照,
            只读模组包 模组)
    {
        var 状态 = 模组包Json.反序列化<游戏状态>(独立快照);
        var 旧根 = new WeakReference<游戏状态>(状态);
        var 目录 = 建立测试产物目录(EEX51存档目录前缀);
        var 写出 = 新引擎存档写入器.保存(
            状态,
            模组,
            目录,
            null,
            "EEX51完整副作用",
            "",
            固定时间,
            Guid.Parse("51000000-0000-0000-0000-000000000051"));
        return (独立快照, 写出.文件路径, 目录, 旧根);
    }

    private static void 断言旧EEX51状态根已回收(WeakReference<游戏状态> 旧根)
    {
        for (var 次数 = 0; 次数 < 5 && EEX51旧根仍存活(旧根); 次数 += 1)
        {
            GC.Collect(GC.MaxGeneration, GCCollectionMode.Forced, blocking: true, compacting: true);
            GC.WaitForPendingFinalizers();
            GC.Collect(GC.MaxGeneration, GCCollectionMode.Forced, blocking: true, compacting: true);
        }
        Assert.False(EEX51旧根仍存活(旧根), "正式读取前必须已经回收EEX51旧游戏状态根对象。");
    }

    [MethodImpl(MethodImplOptions.NoInlining | MethodImplOptions.NoOptimization)]
    private static bool EEX51旧根仍存活(WeakReference<游戏状态> 旧根) =>
        旧根.TryGetTarget(out _);

    private static void 安全删除EEX51存档目录(string 目录)
    {
        var 完整目录 = Path.GetFullPath(目录);
        var 产物根 = 取得测试产物根();
        if (Directory.Exists(完整目录)
            && string.Equals(Path.GetDirectoryName(完整目录), 产物根, StringComparison.OrdinalIgnoreCase)
            && Path.GetFileName(完整目录).StartsWith(EEX51存档目录前缀, StringComparison.Ordinal))
        {
            Directory.Delete(完整目录, recursive: true);
        }
    }

    private static 游戏状态 写出销毁并读回R人物身份(
        游戏状态 状态,
        只读模组包 模组)
    {
        const string 前缀 = "postbattle-r-object-id-r1-";
        var 产物根 = 取得测试产物根();
        var 目录 = Path.Combine(产物根, $"{前缀}{Guid.NewGuid():N}");
        try
        {
            var 写出 = 新引擎存档写入器.保存(
                状态,
                模组,
                目录,
                null,
                "0x30既有R对象身份保留",
                "",
                固定时间,
                Guid.NewGuid());
            var 回读 = 新引擎存档读取器.尝试读取(写出.文件路径, 模组);
            Assert.True(回读.成功, 回读.错误?.说明);
            Assert.NotNull(回读.状态);
            Assert.True(游戏状态比较器.比较(状态, 回读.状态!).完全一致);
            return 回读.状态!;
        }
        finally
        {
            var 完整目录 = Path.GetFullPath(目录);
            var 父目录 = Path.GetDirectoryName(完整目录);
            var 目录名 = Path.GetFileName(完整目录);
            if (Directory.Exists(完整目录)
                && string.Equals(父目录, 产物根, StringComparison.OrdinalIgnoreCase)
                && 目录名.StartsWith(前缀, StringComparison.Ordinal))
            {
                Directory.Delete(完整目录, recursive: true);
            }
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

    private static IReadOnlyList<byte> 建立占用表(
        只读模组包 模组,
        游戏状态 状态,
        IReadOnlyList<战场单位状态> 单位)
    {
        var (地图宽, 地图高) = 模组.取得战场地图尺寸(状态.战场.地图号);
        var 占用表 = 原版战场占用表规则.建立空表();
        foreach (var 当前单位 in 单位)
        {
            占用表 = 原版战场占用表规则.写入(
                占用表,
                地图宽,
                地图高,
                当前单位.坐标,
                当前单位.记录号,
                当前单位.原版活动类型);
        }

        return 占用表;
    }

    private static 只读模组包? 打开真实模组包()
    {
        var 路径 = Environment.GetEnvironmentVariable("E5_TEST_PACKAGE_DIR");
        if (string.IsNullOrWhiteSpace(路径))
        {
            throw new InvalidOperationException(
                "未设置E5_TEST_PACKAGE_DIR，真实模组测试没有执行。");
        }

        return 只读模组包.打开(路径);
    }

    private static int 计算冻结0x414E1F累计成长(
        只读模组包 模组,
        int[] 运行基础BYTE,
        int 职业号,
        int 等级,
        int 位置)
    {
        var 原版职业 = unchecked((byte)职业号);
        var 原版等级 = unchecked((byte)等级);
        int 每级(byte 分段职业)
        {
            var 基础有符号BYTE = unchecked((sbyte)(byte)运行基础BYTE[位置]);
            var 资质档 = 基础有符号BYTE switch
            {
                < 35 => 1,
                < 40 => 2,
                < 45 => 3,
                < 50 => 4,
                _ => 5,
            };
            var 职业成长BYTE = 模组.职业兼容窗口.窗口字节[分段职业 * 35 + 2 + 位置];
            return unchecked((byte)(职业成长BYTE + 资质档)) >> 1;
        }

        if (unchecked((sbyte)原版职业) > 0 || 原版职业 % 3 == 0)
        {
            return 原版等级 * 每级(原版职业);
        }
        if (原版职业 % 3 == 1)
        {
            var 前段 = Math.Min((int)原版等级, 60);
            return 前段 * 每级(unchecked((byte)(原版职业 - 1)))
                + Math.Max(0, 原版等级 - 60) * 每级(原版职业);
        }
        if (原版等级 < 60)
        {
            return 原版等级 * 每级(原版职业);
        }
        if (原版等级 < 120)
        {
            return 60 * 每级(unchecked((byte)(原版职业 - 1)))
                + (原版等级 - 60) * 每级(原版职业);
        }
        return 60 * 每级(unchecked((byte)(原版职业 - 1)))
            + 60 * 每级(unchecked((byte)(原版职业 - 2)))
            + (原版等级 - 120) * 每级(原版职业);
    }

    private static 游戏状态 写扩展整数(游戏状态 状态, int 编号, int 值)
    {
        if (编号 < 状态.全局剧情.整数变量.Length)
        {
            var 整数变量 = (int[])状态.全局剧情.整数变量.Clone();
            整数变量[编号] = 值;
            return 状态 with
            {
                全局剧情 = 状态.全局剧情 with { 整数变量 = 整数变量 },
            };
        }

        var 名称 = $"整数变量:{编号}";
        return 状态 with
        {
            全局剧情 = 状态.全局剧情 with
            {
                全局兼容状态 = 状态.全局剧情.全局兼容状态
                    .Where(项 => 项.名称 != 名称)
                    .Append(new 命名整数状态(名称, 值))
                    .ToArray(),
            },
        };
    }

    private static int 读取扩展整数(游戏状态 状态, int 编号) =>
        编号 < 状态.全局剧情.整数变量.Length
            ? 状态.全局剧情.整数变量[编号]
            : 状态.全局剧情.全局兼容状态
                .LastOrDefault(项 => 项.名称 == $"整数变量:{编号}")?.值 ?? 0;

    private static void 断言完整随机相等(随机数状态 期望, 随机数状态 实际)
    {
        Assert.Equal(期望.全局随机状态, 实际.全局随机状态);
        Assert.Equal(期望.当前回合概率表, 实际.当前回合概率表);
        Assert.Equal(200, 实际.当前回合概率表.Length);
        Assert.Equal(期望.我方表位置, 实际.我方表位置);
        Assert.Equal(期望.敌方表位置, 实际.敌方表位置);
        Assert.Equal(期望.当前使用方, 实际.当前使用方);
        Assert.Equal(期望.随机消耗序号, 实际.随机消耗序号);
        Assert.Equal(期望.当前动作, 实际.当前动作);
        Assert.Equal(期望.攻击轮次, 实际.攻击轮次);
        Assert.Equal(期望.目标位置, 实际.目标位置);
        Assert.Equal(期望.概率来源阶段, 实际.概率来源阶段);
    }
}
