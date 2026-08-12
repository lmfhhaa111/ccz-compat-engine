using System.Runtime.CompilerServices;
using System.Reflection;
using 引擎.剧本;
using 引擎.核心.存档;
using 引擎.核心.模组;
using 引擎.核心.状态;
using 引擎.数据.当前版本;
using 引擎.数据.模组包;
using 引擎.战斗;

namespace 引擎.基础测试;

public sealed class 原版EEX人物升级规则测试
{
    private const string 唯一产物祖先 = "D:/BL/个人工具/曹操_新金庸/TTTTTTTTTT";
    private static readonly Guid 本局ID = Guid.Parse("7bdb0be5-77e1-4c2c-b6d0-6b39d7933f48");
    private static readonly DateTimeOffset 建立时间 = new(2026, 8, 8, 12, 0, 0, TimeSpan.Zero);

    public static TheoryData<int, int> 运行职业边界 => new()
    {
        { 79, 59 },
        { 80, 59 },
        { 127, 59 },
        { 128, 119 },
        { 255, 119 },
    };

    public static TheoryData<int, int> 零三八职业分段边界 => new()
    {
        { 79, 59 }, { 79, 60 }, { 79, 119 }, { 79, 120 },
        { 80, 59 }, { 80, 60 }, { 80, 119 }, { 80, 120 },
        { 127, 59 }, { 127, 60 }, { 127, 119 }, { 127, 120 },
        { 128, 59 }, { 128, 60 }, { 128, 119 }, { 128, 120 },
        { 255, 59 }, { 255, 60 }, { 255, 119 }, { 255, 120 },
    };

    public static TheoryData<int, 人物加入状态, int> 零三八人物状态操作边界 => new()
    {
        { 102, 人物加入状态.已加入, 0 }, { 102, 人物加入状态.已加入, 1 }, { 102, 人物加入状态.已加入, 2 },
        { 102, 人物加入状态.暂时离队, 0 }, { 102, 人物加入状态.暂时离队, 1 }, { 102, 人物加入状态.暂时离队, 2 },
        { 102, 人物加入状态.未加入, 0 }, { 102, 人物加入状态.未加入, 1 }, { 102, 人物加入状态.未加入, 2 },
        { 103, 人物加入状态.已加入, 0 }, { 103, 人物加入状态.已加入, 1 }, { 103, 人物加入状态.已加入, 2 },
        { 103, 人物加入状态.暂时离队, 0 }, { 103, 人物加入状态.暂时离队, 1 }, { 103, 人物加入状态.暂时离队, 2 },
        { 103, 人物加入状态.未加入, 0 }, { 103, 人物加入状态.未加入, 1 }, { 103, 人物加入状态.未加入, 2 },
    };

    [Theory]
    [MemberData(nameof(运行职业边界))]
    [Trait("类别", "真实模组")]
    public void 正式EEX零三九公开入口支持完整BYTE职业窗口且失败不部分提交(int 职业号, int 原等级)
    {
        var 模组 = 打开真实模组包();
        var 状态 = 新游戏状态工厂.建立(模组, 本局ID, 建立时间);
        var 人物 = 状态.队伍与人物.人物.ToArray();
        var 原人物 = 人物[0] with
        {
            职业号 = 职业号,
            等级 = 原等级,
            经验 = 17,
        };
        人物[0] = 原人物;
        var 原单位 = 建立单位(35, 原人物, 100, 30);
        状态 = 状态 with
        {
            队伍与人物 = 状态.队伍与人物 with { 人物 = 人物 },
            战场 = 状态.战场 with
            {
                进行中 = true,
                单位 = [原单位],
                原版地图占用表 = 原版战场占用表规则.建立空表(),
            },
        };
        var 输入JSON = 模组包Json.序列化(状态);
        var 原随机 = 状态.随机数;
        游戏状态? 结果 = null;

        // 这是第一阶段EEX解释器0x39唯一调用的公开正式规则入口；当前真实
        // MOD没有自然0x39样本，因此只受控生产高职业状态，不伪造剧情命令。
        var 异常 = Record.Exception(() => 结果 = 原版EEX人物升级规则.执行(
            状态,
            模组,
            0,
            1,
            1,
            0));

        if (异常 is not null)
        {
            Assert.IsType<ArgumentOutOfRangeException>(异常);
            Assert.Equal(输入JSON, 模组包Json.序列化(状态));
            断言完整随机相等(原随机, 状态.随机数);
            Assert.Null(结果);
        }
        Assert.Null(异常);
        var 新状态 = Assert.IsType<游戏状态>(结果);
        var 新人物 = 新状态.队伍与人物.人物[0];
        var 新单位 = Assert.Single(新状态.战场.单位);
        var 运行职业 = 原版重复职业进阶与装备复核规则.读取运行时职业(模组, 职业号);
        Assert.Equal(原等级 + 1, 新人物.等级);
        Assert.Equal(职业号, 新人物.职业号);
        Assert.Equal(Math.Min(ushort.MaxValue, 原人物.长期HP + 运行职业.HP成长), 新人物.长期HP);
        Assert.Equal(Math.Min(byte.MaxValue, 原人物.长期MP + 运行职业.MP成长), 新人物.长期MP);
        for (var 位置 = 0; 位置 < 5; 位置 += 1)
        {
            var 预期长期值 = Math.Min(
                9999,
                人物长期能力计算器.读取人物长期值(原人物, 位置)
                    + 计算零三九每级成长(原人物, 运行职业, 位置));
            Assert.Equal(预期长期值, 人物长期能力计算器.读取人物长期值(新人物, 位置));
            Assert.Equal(
                预期长期值,
                新单位.临时状态.Single(项 => 项.名称 == $"{人物长期能力计算器.状态名称前缀}{位置}").值);
        }
        Assert.Equal(新人物.等级, 新单位.等级);
        Assert.Equal(新人物.职业号, 新单位.职业号);
        断言完整随机相等(原随机, 新状态.随机数);
    }

    [Fact]
    [Trait("类别", "真实模组")]
    public void 职业二五五升级终态经正式写出销毁读回与直线全等()
    {
        var 模组 = 打开真实模组包();
        var (文件路径, 临时目录, 期望JSON, 旧状态) = 正式升级并写出(模组);
        强制确认旧状态已释放(旧状态);
        try
        {
            var 读取 = 新引擎存档读取器.尝试读取(文件路径, 模组);
            Assert.True(读取.成功, 读取.错误?.说明);
            var 回读 = Assert.IsType<游戏状态>(读取.状态);
            Assert.False(
                旧状态.TryGetTarget(out var 弱引用目标)
                    && ReferenceEquals(弱引用目标, 回读));
            var 期望 = 模组包Json.反序列化<游戏状态>(期望JSON);

            Assert.NotSame(期望, 回读);
            Assert.True(游戏状态比较器.比较(期望, 回读).完全一致);
            Assert.Equal(120, 回读.队伍与人物.人物[0].等级);
            Assert.Equal(byte.MaxValue, 回读.队伍与人物.人物[0].职业号);
            断言完整随机相等(期望.随机数, 回读.随机数);
        }
        finally
        {
            清理正式存档临时目录(临时目录);
            Assert.False(Directory.Exists(Path.GetFullPath(临时目录)));
        }
    }

    [Fact]
    [Trait("类别", "真实模组")]
    public void 低编号人物钳制255而高编号人物保留BYTE回绕()
    {
        var 模组 = 打开真实模组包();
        var 低编号原人物 = 新游戏状态工厂.建立(模组, 本局ID, 建立时间).队伍与人物.人物[12] with
        {
            等级 = 254,
            经验 = 17,
        };
        var 低编号旧HP = 低编号原人物.长期HP;
        var 低编号 = 原版EEX人物升级规则.执行长期成长(
            低编号原人物,
            模组.DATA.人物[12],
            模组.DATA.职业详细[低编号原人物.职业号],
            3,
            false);
        Assert.Equal(255, 低编号.等级);
        Assert.Equal(byte.MaxValue, 低编号.经验);
        Assert.Equal(低编号旧HP + 模组.DATA.职业详细[低编号.职业号].HP成长, 低编号.长期HP);

        const int 高编号人物号 = 591;
        var 高编号原人物 = 新游戏状态工厂.建立(模组, 本局ID, 建立时间).队伍与人物.人物[高编号人物号] with
        {
            等级 = 254,
            经验 = 9,
        };
        var 高编号旧HP = 高编号原人物.长期HP;
        var 高编号职业 = 模组.DATA.职业详细[高编号原人物.职业号];
        var 高编号 = 原版EEX人物升级规则.执行长期成长(
            高编号原人物,
            模组.DATA.人物[高编号人物号],
            高编号职业,
            3,
            false);
        Assert.Equal(1, 高编号.等级);
        Assert.Equal(9, 高编号.经验);
        Assert.Equal(高编号旧HP + 3 * 高编号职业.HP成长, 高编号.长期HP);
    }

    [Fact]
    [Trait("类别", "真实模组")]
    public void FF对零级人物只改等级不增加任何成长()
    {
        var 模组 = 打开真实模组包();
        var 原人物 = 新游戏状态工厂.建立(模组, 本局ID, 建立时间).队伍与人物.人物[12] with
        {
            等级 = 0,
            经验 = 8,
        };
        var 结果 = 原版EEX人物升级规则.执行长期成长(
            原人物,
            模组.DATA.人物[12],
            模组.DATA.职业详细[原人物.职业号],
            byte.MaxValue,
            false);
        Assert.Equal(255, 结果.等级);
        Assert.Equal(byte.MaxValue, 结果.经验);
        Assert.Equal(原人物.长期HP, 结果.长期HP);
        Assert.Equal(原人物.长期MP, 结果.长期MP);
        Assert.Equal(
            Enumerable.Range(0, 5).Select(位置 => 人物长期能力计算器.读取人物长期值(原人物, 位置)),
            Enumerable.Range(0, 5).Select(位置 => 人物长期能力计算器.读取人物长期值(结果, 位置)));
    }

    [Fact]
    [Trait("类别", "真实模组")]
    public void 重建使用独立剧情修正而不保留成长药直接加值()
    {
        var 模组 = 打开真实模组包();
        var 原人物 = 新游戏状态工厂.建立(模组, 本局ID, 建立时间).队伍与人物.人物[0];
        var 专属 = 原人物.专属剧情状态.ToArray();
        var 外功位置 = Array.FindIndex(专属, 项 => 项.名称 == "人物属性:0");
        专属[外功位置] = 专属[外功位置] with { 值 = 专属[外功位置].值 + 1 };
        var 吃过成长药 = 原人物 with { 专属剧情状态 = 专属 };
        var 职业 = 模组.DATA.职业详细[原人物.职业号];
        var 结果 = 原版EEX人物升级规则.执行长期成长(
            吃过成长药,
            模组.DATA.人物[0],
            职业,
            1,
            true);
        var 每级成长 = 人物长期能力计算器.计算每级成长(模组.DATA.人物[0], 职业, 0);
        var 预期 = unchecked((ushort)(
            原人物.武力
            + (原人物.等级 + 1) * 每级成长
            + 原人物.五维剧情修正WORD[0]));
        Assert.Equal(Math.Min(9999, (int)预期), 人物长期能力计算器.读取人物长期值(结果, 0));
        Assert.NotEqual(专属[外功位置].值 + 每级成长, 人物长期能力计算器.读取人物长期值(结果, 0));
    }

    [Fact]
    [Trait("类别", "真实模组")]
    public void 战斗模式跳过记录1至34且只在原HP满时同时补满HPMP()
    {
        var 模组 = 打开真实模组包();
        var 状态 = 新游戏状态工厂.建立(模组, 本局ID, 建立时间);
        const int 人物号 = 12;
        var 人物 = 状态.队伍与人物.人物[人物号];
        var 旧最大HP = new 当前版本特殊效果规则(模组).计算最大HP(建立单位(35, 人物, 1, 1), 人物);
        var 记录1 = 建立单位(1, 人物, 旧最大HP - 1, 7);
        var 记录35 = 建立单位(35, 人物, 旧最大HP, 3) with { 原版活动类型 = 1 };
        var 记录50 = 建立单位(50, 人物, 1, 1) with { 原版活动类型 = 0 };
        状态 = 状态 with
        {
            战场 = 状态.战场 with
            {
                进行中 = true,
                单位 = [记录1, 记录35, 记录50],
                原版地图占用表 = 原版战场占用表规则.建立空表(),
            },
        };
        var 原随机 = 状态.随机数;
        var 结果 = 原版EEX人物升级规则.执行(状态, 模组, 人物号, 1, 1, 0);
        var 新人物 = 结果.队伍与人物.人物[人物号];
        var 新记录1 = 结果.战场.单位.Single(项 => 项.记录号 == 1);
        var 新记录35 = 结果.战场.单位.Single(项 => 项.记录号 == 35);
        var 新记录50 = 结果.战场.单位.Single(项 => 项.记录号 == 50);
        var 特殊效果 = new 当前版本特殊效果规则(模组);
        Assert.Equal(记录1.HP, 新记录1.HP);
        Assert.Equal(记录1.MP, 新记录1.MP);
        Assert.Equal(特殊效果.计算最大HP(新记录35, 新人物), 新记录35.HP);
        Assert.Equal(特殊效果.计算最大MP(新记录35, 新人物), 新记录35.MP);
        Assert.Equal(新人物.等级, 新记录1.等级);
        Assert.Equal(新人物.等级, 新记录35.等级);
        Assert.Equal(新人物.等级, 新记录50.等级);
        Assert.Equal(
            人物长期能力计算器.读取人物长期值(新人物, 0),
            新记录50.临时状态.Single(项 => 项.名称 == $"{人物长期能力计算器.状态名称前缀}0").值);
        Assert.Same(原随机, 结果.随机数);
    }

    [Fact]
    [Trait("类别", "真实模组")]
    public void 剧情直接改五维会同步0x508000而普通升级不改它()
    {
        var 模组 = 打开真实模组包();
        var 状态 = 新游戏状态工厂.建立(模组, 本局ID, 建立时间);
        var 人物 = 状态.队伍与人物.人物.ToArray();
        人物[0] = 人物[0] with { 加入状态 = 人物加入状态.已加入 };
        状态 = 状态 with
        {
            队伍与人物 = new 队伍与人物状态([0], 人物),
        };
        var 解释器 = new 第一阶段EEX解释器(模组);
        var 原修正 = 状态.队伍与人物.人物[0].五维剧情修正WORD[0];
        var 加十 = 解释器.应用0x38人物属性变化(状态, 0, 0, 1, 10);
        Assert.Equal(unchecked((ushort)(原修正 + 10)), 加十.队伍与人物.人物[0].五维剧情修正WORD[0]);

        var 升级 = 原版EEX人物升级规则.执行(加十, 模组, 0, 1, 0, 0);
        Assert.Equal(加十.队伍与人物.人物[0].五维剧情修正WORD, 升级.队伍与人物.人物[0].五维剧情修正WORD);
    }

    [Fact]
    [Trait("类别", "真实模组")]
    public void 人物五维设置加减按原版封顶保底且未加入不写修正()
    {
        var 模组 = 打开真实模组包();
        var 状态 = 新游戏状态工厂.建立(模组, 本局ID, 建立时间);
        var 解释器 = new 第一阶段EEX解释器(模组);
        var 未加入修正 = 状态.队伍与人物.人物[0].五维剧情修正WORD.ToArray();

        var 未加入加十 = 解释器.应用0x38人物属性变化(状态, 0, 0, 1, 10);
        Assert.Equal(未加入修正, 未加入加十.队伍与人物.人物[0].五维剧情修正WORD);

        var 人物 = 未加入加十.队伍与人物.人物.ToArray();
        人物[0] = 人物[0] with { 加入状态 = 人物加入状态.已加入 };
        var 已加入 = 未加入加十 with
        {
            队伍与人物 = new 队伍与人物状态([0], 人物),
        };
        已加入 = 解释器.应用0x38人物属性变化(已加入, 0, 0, 0, 9995);
        var 加后 = 解释器.应用0x38人物属性变化(已加入, 0, 0, 1, 10);
        Assert.Equal(9999, 人物长期能力计算器.读取人物长期值(加后.队伍与人物.人物[0], 0));

        var 设置9999 = 解释器.应用0x38人物属性变化(已加入, 0, 0, 0, 9999);
        var 设置10000 = 解释器.应用0x38人物属性变化(已加入, 0, 0, 0, 10000);
        Assert.Equal(9999, 人物长期能力计算器.读取人物长期值(设置10000.队伍与人物.人物[0], 0));
        Assert.Equal(
            unchecked((ushort)(设置9999.队伍与人物.人物[0].五维剧情修正WORD[0] + 1)),
            设置10000.队伍与人物.人物[0].五维剧情修正WORD[0]);

        var 三点 = 解释器.应用0x38人物属性变化(已加入, 0, 0, 0, 3);
        var 减后 = 解释器.应用0x38人物属性变化(三点, 0, 0, 2, 10);
        Assert.Equal(0, 人物长期能力计算器.读取人物长期值(减后.队伍与人物.人物[0], 0));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(3)]
    [InlineData(4)]
    [Trait("类别", "真实模组")]
    public void 真实零三八模板的受控高职业设置经正式单命令成功且失败原子(int 属性)
    {
        var 原模组 = 打开真实模组包();
        var (模组, 场景号, 段号, 命令) = 建立受控零三八夹具模组(原模组, 属性, 700 + 属性);
        var 解释器 = new 第一阶段EEX解释器(模组);
        var 状态 = 新游戏状态工厂.建立(模组, 本局ID, 建立时间);
        var 人物 = 状态.队伍与人物.人物.ToArray();
        人物[0] = 人物[0] with
        {
            职业号 = byte.MaxValue,
            等级 = 119,
            加入状态 = 人物加入状态.已加入,
        };
        状态 = 状态 with
        {
            队伍与人物 = new 队伍与人物状态([0], 人物),
        };
        状态 = 解释器.装入剧本(
            状态,
            new 剧本请求(剧本类别.R剧情, 0),
            "真实0x38模板上的受控高职业运行状态");
        状态 = 状态 with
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
        var 输入JSON = 模组包Json.序列化(状态);
        var 输入人物 = 模组包Json.序列化(状态.队伍与人物.人物[0]);
        var 输入单位 = 模组包Json.序列化(状态.战场.单位);
        var 输入随机 = 状态.随机数;

        // 当前MOD没有自然“高职业+设置五维”的0x38脚本。本例只复用真实
        // 0x38命令模板及正式单命令派发，并受控替换四个typed参数。
        var 结果 = 解释器.执行当前已装入命令(状态);
        if (结果.错误 is not null)
        {
            Assert.Contains("Index", 结果.错误, StringComparison.OrdinalIgnoreCase);
            Assert.Equal(输入JSON, 模组包Json.序列化(结果.状态));
            Assert.Equal(输入人物, 模组包Json.序列化(结果.状态.队伍与人物.人物[0]));
            Assert.Equal(输入单位, 模组包Json.序列化(结果.状态.战场.单位));
            断言完整随机相等(输入随机, 结果.状态.随机数);
        }

        Assert.Null(结果.错误);
        Assert.Equal(0x38, 结果.命令.指令号);
        Assert.Equal(700 + 属性, 人物长期能力计算器.读取人物长期值(结果.状态.队伍与人物.人物[0], 属性));
        断言完整随机相等(输入随机, 结果.状态.随机数);
    }

    [Theory]
    [MemberData(nameof(零三八职业分段边界))]
    [Trait("类别", "真实模组")]
    public void 零三八理论长期值按运行基础BYTE和原版职业分段计算(int 职业号, int 等级)
    {
        const int 运行基础BYTE = 201;
        const int 设置值 = 700;
        var 原模组 = 打开真实模组包();
        var (模组, 场景号, 段号, 命令) = 建立受控零三八夹具模组(原模组, 0, 设置值);
        var 解释器 = new 第一阶段EEX解释器(模组);
        var 状态 = 新游戏状态工厂.建立(模组, 本局ID, 建立时间);
        var 人物 = 状态.队伍与人物.人物.ToArray();
        人物[0] = 人物[0] with
        {
            职业号 = 职业号,
            等级 = 等级,
            武力 = 运行基础BYTE,
            加入状态 = 人物加入状态.已加入,
        };
        状态 = 状态 with { 队伍与人物 = new 队伍与人物状态([0], 人物) };
        状态 = 解释器.装入剧本(状态, new 剧本请求(剧本类别.R剧情, 0), "0x38职业分段矩阵");
        状态 = 状态 with
        {
            剧本解释器 = 状态.剧本解释器 with
            {
                场景号 = 场景号,
                段号 = 段号,
                当前命令全局序号 = 命令.全局序号,
                当前命令原文件偏移 = 命令.文件内偏移,
            },
        };
        var 原单位 = 模组包Json.序列化(状态.战场.单位);
        var 原随机 = 状态.随机数;

        var 结果 = 解释器.执行当前已装入命令(状态);

        Assert.Null(结果.错误);
        var 新人物 = 结果.状态.队伍与人物.人物[0];
        Assert.Equal(设置值, 人物长期能力计算器.读取人物长期值(新人物, 0));
        var 理论值 = 运行基础BYTE + 计算零三八累计成长(模组, 运行基础BYTE, 职业号, 等级, 0);
        Assert.Equal(unchecked((ushort)(设置值 - 理论值)), 新人物.五维剧情修正WORD[0]);
        Assert.Equal(原单位, 模组包Json.序列化(结果.状态.战场.单位));
        断言完整随机相等(原随机, 结果.状态.随机数);
    }

    [Theory]
    [MemberData(nameof(零三八人物状态操作边界))]
    [Trait("类别", "真实模组")]
    public void 零三八人物边界按加入状态更新修正且不改战场投影(
        int 人物号,
        人物加入状态 加入状态,
        int 操作)
    {
        const int 原长期 = 500;
        const int 操作数 = 7;
        const int 修正哨兵 = 321;
        var 模组 = 打开真实模组包();
        var 解释器 = new 第一阶段EEX解释器(模组);
        var 状态 = 新游戏状态工厂.建立(模组, 本局ID, 建立时间);
        var 人物 = 状态.队伍与人物.人物.ToArray();
        var 当前 = 人物[人物号] with
        {
            职业号 = byte.MaxValue,
            等级 = 119,
            加入状态 = 加入状态,
            五维剧情修正WORD = [修正哨兵, 0, 0, 0, 0],
        };
        人物[人物号] = 当前;
        状态 = 状态 with
        {
            队伍与人物 = 状态.队伍与人物 with { 人物 = 人物 },
        };
        状态 = 解释器.写人物属性(状态, 人物号, 0, 原长期);
        var 单位 = 建立单位(35, 状态.队伍与人物.人物[人物号], 77, 33);
        状态 = 状态 with { 战场 = 状态.战场 with { 单位 = [单位] } };
        var 原单位JSON = 模组包Json.序列化(状态.战场.单位);
        var 原随机 = 状态.随机数;

        var 结果 = 解释器.应用0x38人物属性变化(状态, 人物号, 0, 操作, 操作数);

        var 新人物 = 结果.队伍与人物.人物[人物号];
        var 预期长期 = 操作 switch { 0 => 操作数, 1 => 原长期 + 操作数, 2 => 原长期 - 操作数, _ => -1 };
        Assert.Equal(预期长期, 人物长期能力计算器.读取人物长期值(新人物, 0));
        var 应更新修正 = 人物号 <= 102 && 加入状态 != 人物加入状态.未加入;
        var 预期修正 = !应更新修正
            ? 修正哨兵
            : 操作 switch
            {
                0 => unchecked((ushort)(操作数 - (当前.武力 + 计算零三八累计成长(模组, 当前.武力, 当前.职业号, 当前.等级, 0)))),
                1 when 加入状态 == 人物加入状态.已加入 => 修正哨兵 + 操作数,
                1 => 操作数,
                2 when 加入状态 == 人物加入状态.已加入 => unchecked((ushort)(修正哨兵 - 操作数)),
                2 => unchecked((ushort)-操作数),
                _ => throw new InvalidOperationException(),
            };
        Assert.Equal(预期修正, 新人物.五维剧情修正WORD[0]);
        // 原版0x38没有另一轮战场镜像；这里只锁当前C#正式投影合同为单位不变。
        Assert.Equal(原单位JSON, 模组包Json.序列化(结果.战场.单位));
        断言完整随机相等(原随机, 结果.随机数);
    }

    [Fact]
    [Trait("类别", "真实模组")]
    public void 职业二五五零三八设置终态经正式写出释放读回与直线全等()
    {
        var (模组, 文件路径, 临时目录, 期望JSON, 旧状态) = 正式零三八设置并写出(打开真实模组包());
        强制确认旧状态已释放(旧状态);
        try
        {
            var 读取 = 新引擎存档读取器.尝试读取(文件路径, 模组);
            Assert.True(读取.成功, 读取.错误?.说明);
            var 回读 = Assert.IsType<游戏状态>(读取.状态);
            Assert.False(旧状态.TryGetTarget(out var 旧目标) && ReferenceEquals(旧目标, 回读));
            var 期望 = 模组包Json.反序列化<游戏状态>(期望JSON);
            Assert.NotSame(期望, 回读);
            Assert.True(游戏状态比较器.比较(期望, 回读).完全一致);
            Assert.Equal(byte.MaxValue, 回读.队伍与人物.人物[0].职业号);
            Assert.Equal(700, 人物长期能力计算器.读取人物长期值(回读.队伍与人物.人物[0], 0));
            断言完整随机相等(期望.随机数, 回读.随机数);
        }
        finally
        {
            清理正式存档临时目录(临时目录);
            Assert.False(Directory.Exists(Path.GetFullPath(临时目录)));
        }
    }

    private static (只读模组包 模组, int 场景号, int 段号, EEX命令 命令)
        建立受控零三八夹具模组(只读模组包 原模组, int 属性, int 值, int 人物号 = 0)
    {
        var 原剧本 = 原模组.取得剧本("R_00.EEX");
        var 原位置 = 原剧本.场景
            .SelectMany(场景 => 场景.段.Select(段 => (场景.场景号, 段.段号, 命令: 展平命令(段.命令)
                .FirstOrDefault(命令 => 命令.指令号 == 0x38 && 命令.参数.Count == 4))))
            .First(位置 => 位置.命令 is not null);
        var 原命令 = 原位置.命令!;
        var 数值 = new[] { 人物号, 属性, 0, 值 };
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
                    命令 = 段.命令.Select(命令 => 替换命令(命令, 原命令.全局序号, 受控命令)).ToArray(),
                }).ToArray(),
            }).ToArray(),
        };
        var 剧本索引 = 原模组.剧本文件.ToDictionary(
            文件 => 文件,
            原模组.取得剧本,
            StringComparer.OrdinalIgnoreCase);
        剧本索引[剧本.文件] = 剧本;
        var 构造器 = typeof(只读模组包).GetConstructors(BindingFlags.Instance | BindingFlags.NonPublic).Single();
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

    private static EEX命令 替换命令(EEX命令 命令, int 全局序号, EEX命令 受控命令) =>
        命令.全局序号 == 全局序号
            ? 受控命令
            : 命令.子块 is null
                ? 命令
                : 命令 with
                {
                    子块 = 命令.子块 with
                    {
                        命令 = 命令.子块.命令.Select(子命令 => 替换命令(子命令, 全局序号, 受控命令)).ToArray(),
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

    private static 战场单位状态 建立单位(int 记录号, 人物运行状态 人物, int HP, int MP) => new(
        记录号,
        人物.静态人物号,
        战场阵营.我军,
        new 坐标(记录号, 1),
        0,
        true,
        HP,
        MP,
        true,
        人物.职业号,
        人物.等级,
        -1,
        -1,
        -1,
        "原脚本方针0",
        null,
        null,
        0,
        人物.SP,
        人物.经验,
        Enumerable.Range(0, 5)
            .Select(位置 => new 命名整数状态(
                $"{人物长期能力计算器.状态名称前缀}{位置}",
                人物长期能力计算器.读取人物长期值(人物, 位置)))
            .ToArray(),
        原版活动类型: 2);

    private static 只读模组包 打开真实模组包()
    {
        var 路径 = Environment.GetEnvironmentVariable("E5_TEST_PACKAGE_DIR");
        if (string.IsNullOrWhiteSpace(路径))
        {
            throw new InvalidOperationException("未设置E5_TEST_PACKAGE_DIR，真实模组测试没有执行。");
        }

        return 只读模组包.打开(路径);
    }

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

    private static int 计算零三九每级成长(人物运行状态 人物, DATA职业详细 职业, int 位置)
    {
        var 基础BYTE = 位置 switch
        {
            0 => 人物.武力,
            1 => 人物.统帅,
            2 => 人物.智力,
            3 => 人物.敏捷,
            4 => 人物.士气,
            _ => throw new ArgumentOutOfRangeException(nameof(位置)),
        };
        var 资质档 = unchecked((sbyte)(byte)基础BYTE) switch
        {
            < 35 => 1,
            < 40 => 2,
            < 45 => 3,
            < 50 => 4,
            _ => 5,
        };
        return unchecked((byte)(职业.五项能力成长等级[位置] + 资质档)) >> 1;
    }

    private static int 计算零三八累计成长(
        只读模组包 模组,
        int 运行基础BYTE,
        int 职业号,
        int 等级,
        int 位置)
    {
        var 原职业 = unchecked((byte)职业号);
        var 原等级 = unchecked((byte)等级);
        int 每级(int 当前职业)
        {
            var 资质值 = unchecked((sbyte)(byte)运行基础BYTE);
            var 资质档 = 资质值 switch { < 35 => 1, < 40 => 2, < 45 => 3, < 50 => 4, _ => 5 };
            var 职业 = 原版重复职业进阶与装备复核规则.读取运行时职业(模组, 当前职业);
            return unchecked((byte)(职业.五项能力成长等级[位置] + 资质档)) >> 1;
        }
        if (unchecked((sbyte)原职业) > 0 || 原职业 % 3 == 0)
        {
            return 原等级 * 每级(原职业);
        }
        if (原职业 % 3 == 1)
        {
            return Math.Min((int)原等级, 60) * 每级(unchecked((byte)(原职业 - 1)))
                + Math.Max(0, 原等级 - 60) * 每级(原职业);
        }
        if (原等级 < 60)
        {
            return 原等级 * 每级(原职业);
        }
        if (原等级 < 120)
        {
            return 60 * 每级(unchecked((byte)(原职业 - 1)))
                + (原等级 - 60) * 每级(原职业);
        }
        return 60 * 每级(unchecked((byte)(原职业 - 1)))
            + 60 * 每级(unchecked((byte)(原职业 - 2)))
            + (原等级 - 120) * 每级(原职业);
    }

    [MethodImpl(MethodImplOptions.NoInlining | MethodImplOptions.NoOptimization)]
    private static (string 文件路径, string 临时目录, byte[] 期望JSON, WeakReference<游戏状态> 旧状态)
        正式升级并写出(只读模组包 模组)
    {
        var 状态 = 新游戏状态工厂.建立(模组, 本局ID, 建立时间);
        var 人物 = 状态.队伍与人物.人物.ToArray();
        人物[0] = 人物[0] with { 职业号 = byte.MaxValue, 等级 = 119, 经验 = 17 };
        状态 = 状态 with
        {
            队伍与人物 = 状态.队伍与人物 with { 人物 = 人物 },
        };
        var 升级后 = 原版EEX人物升级规则.执行(状态, 模组, 0, 1, 0, 0);
        var 期望JSON = 模组包Json.序列化(升级后);
        var 旧状态 = new WeakReference<游戏状态>(升级后);
        var 临时目录 = 建立测试产物目录("career-high-eex-upgrade-r1-");
        var 写出 = 新引擎存档写入器.保存(
            升级后,
            模组,
            临时目录,
            null,
            "EEX 0x39职业255升级终态",
            "",
            建立时间,
            Guid.Parse("e0392550-0000-0000-0000-000000000001"));
        return (写出.文件路径, 临时目录, 期望JSON, 旧状态);
    }

    [MethodImpl(MethodImplOptions.NoInlining | MethodImplOptions.NoOptimization)]
    private static (只读模组包 模组, string 文件路径, string 临时目录, byte[] 期望JSON, WeakReference<游戏状态> 旧状态)
        正式零三八设置并写出(只读模组包 原模组)
    {
        var (模组, 场景号, 段号, 命令) = 建立受控零三八夹具模组(原模组, 0, 700);
        var 解释器 = new 第一阶段EEX解释器(模组);
        var 状态 = 新游戏状态工厂.建立(模组, 本局ID, 建立时间);
        var 人物 = 状态.队伍与人物.人物.ToArray();
        人物[0] = 人物[0] with
        {
            职业号 = byte.MaxValue,
            等级 = 119,
            加入状态 = 人物加入状态.已加入,
        };
        状态 = 状态 with { 队伍与人物 = new 队伍与人物状态([0], 人物) };
        状态 = 解释器.装入剧本(状态, new 剧本请求(剧本类别.R剧情, 0), "0x38职业255保存边界");
        状态 = 状态 with
        {
            剧本解释器 = 状态.剧本解释器 with
            {
                场景号 = 场景号,
                段号 = 段号,
                当前命令全局序号 = 命令.全局序号,
                当前命令原文件偏移 = 命令.文件内偏移,
            },
        };
        var 结果 = 解释器.执行当前已装入命令(状态);
        Assert.Null(结果.错误);
        var 期望JSON = 模组包Json.序列化(结果.状态);
        var 旧状态 = new WeakReference<游戏状态>(结果.状态);
        var 临时目录 = 建立测试产物目录("career-high-eex-38-r1-");
        var 写出 = 新引擎存档写入器.保存(
            结果.状态,
            模组,
            临时目录,
            null,
            "EEX 0x38职业255设置终态",
            "",
            建立时间,
            Guid.Parse("e0382550-0000-0000-0000-000000000001"));
        return (模组, 写出.文件路径, 临时目录, 期望JSON, 旧状态);
    }

    private static void 强制确认旧状态已释放(WeakReference<游戏状态> 旧状态)
    {
        GC.Collect(2, GCCollectionMode.Forced, blocking: true, compacting: true);
        GC.WaitForPendingFinalizers();
        GC.Collect(2, GCCollectionMode.Forced, blocking: true, compacting: true);
        Assert.False(旧状态.TryGetTarget(out _));
    }

    private static void 清理正式存档临时目录(string 临时目录)
    {
        var 完整目录 = Path.GetFullPath(临时目录);
        var 临时根 = 取得测试产物根();
        var 父目录 = Path.GetDirectoryName(完整目录);
        var 目录名 = Path.GetFileName(完整目录);
        var 是本测试目录 = 目录名.StartsWith(
                "career-high-eex-upgrade-r1-",
                StringComparison.Ordinal)
            || 目录名.StartsWith(
                "career-high-eex-38-r1-",
                StringComparison.Ordinal);
        if (Directory.Exists(完整目录)
            && string.Equals(父目录, 临时根, StringComparison.OrdinalIgnoreCase)
            && 是本测试目录)
        {
            Directory.Delete(完整目录, recursive: true);
        }
    }

    private static string 建立测试产物目录(string 前缀) =>
        Path.Combine(取得测试产物根(), $"{前缀}{Guid.NewGuid():N}");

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
}
