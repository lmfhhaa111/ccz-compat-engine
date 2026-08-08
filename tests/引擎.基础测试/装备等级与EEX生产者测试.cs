using 引擎.核心.模组;
using 引擎.核心.状态;
using 引擎.剧本;
using 引擎.战斗;

namespace 引擎.基础测试;

public sealed class 装备等级与EEX生产者测试
{
    [Theory]
    [InlineData(0, false, false, true)]
    [InlineData(256, false, false, true)]
    [InlineData(1, false, false, false)]
    [InlineData(1, true, false, true)]
    [InlineData(1, false, true, true)]
    public void 四三A二三按规则模式低字节和两个特殊上下文控制攻击装备经验(
        int 规则模式,
        bool 当前版本开关,
        bool 特殊战斗,
        bool 期望) =>
        Assert.Equal(
            期望,
            原版四三A二三装备经验门规则.允许攻击装备经验(
                规则模式,
                当前版本开关,
                特殊战斗));

    [Fact]
    [Trait("类别", "真实模组")]
    public void 新游戏和DATA入队不再生产非空零级装备()
    {
        var 模组 = 打开真实模组包();
        var 状态 = 新游戏状态工厂.建立(
            模组,
            Guid.Parse("82000000-0000-0000-0000-000000000001"),
            new DateTimeOffset(2026, 8, 7, 18, 0, 0, TimeSpan.Zero));
        Assert.All(
            状态.队伍与人物.人物.SelectMany(人物 => new[] { 人物.武器, 人物.防具 })
                .Where(装备 => 装备.物品号 is not null),
            装备 => Assert.True(装备.等级 >= 1));

        var 入队人物 = new 第一阶段EEX解释器(模组).按DATA建立入队人物(状态, 0, 0);
        Assert.Equal(new 装备运行状态(9, 1, 0), 入队人物.武器);
        Assert.Equal(new 装备运行状态(57, 1, 0), 入队人物.防具);
    }

    [Fact]
    [Trait("类别", "真实模组")]
    public void 通用setter使用1基等级并保留宝物显式十级()
    {
        var 模组 = 打开真实模组包();
        var 普通武器 = 模组.DATA.基础物品[0];
        var 宝物武器 = 模组.DATA.基础物品[30];
        var 辅助 = 模组.DATA.基础物品[84];

        Assert.Equal(
            new 装备运行状态(0, 1, 0),
            当前版本装备生成规则.建立指定装备(普通武器, 1, 0));
        Assert.Equal(
            new 装备运行状态(0, 5, 255),
            当前版本装备生成规则.建立指定装备(普通武器, 60, 0));
        Assert.Equal(
            new 装备运行状态(30, 9, 255),
            当前版本装备生成规则.建立指定装备(宝物武器, 99, 0));
        Assert.Equal(
            new 装备运行状态(30, 10, 255),
            当前版本装备生成规则.建立指定装备(宝物武器, 1, 99));
        Assert.Equal(
            new 装备运行状态(84, 255, 255),
            当前版本装备生成规则.建立指定装备(辅助, 1, 0));
    }

    [Fact]
    [Trait("类别", "真实模组")]
    public void 长期人物0x3E换算相对编号但代码零不改()
    {
        var 解释器 = new 第一阶段EEX解释器(打开真实模组包());
        var 原槽位 = new 装备运行状态(30, 7, 23);

        Assert.Same(原槽位, 解释器.应用0x3E槽位(
            原槽位, 1, 装备槽位.武器, 0, 0, 0));
        Assert.Equal(
            new 装备运行状态(9, 1, 0),
            解释器.应用0x3E槽位(原槽位, 1, 装备槽位.武器, 11, 0, 11));
        Assert.Equal(
            new 装备运行状态(57, 1, 0),
            解释器.应用0x3E槽位(原槽位, 1, 装备槽位.防具, 2, 0, 11));
    }

    [Fact]
    [Trait("类别", "真实模组")]
    public void 长期人物0x3E保留原版卸下分支特性()
    {
        var 解释器 = new 第一阶段EEX解释器(打开真实模组包());
        var 原防具 = new 装备运行状态(57, 3, 10);

        Assert.Same(原防具, 解释器.应用0x3E槽位(
            原防具, 20, 装备槽位.防具, 1, 0, 0));
        Assert.Equal(
            当前版本装备生成规则.空槽(),
            解释器.应用0x3E槽位(原防具, 20, 装备槽位.防具, 2, 0, 1));
    }

    [Fact]
    [Trait("类别", "真实模组")]
    public void 战场0x48同时更新物品等级和经验()
    {
        var 模组 = 打开真实模组包();
        var 解释器 = new 第一阶段EEX解释器(模组);
        var 单位 = 建立单位(模组.DATA.人物[0].职业号, 1) with
        {
            武器号 = 30,
            武器等级 = 7,
            武器经验 = 23,
        };

        var 默认武器 = 解释器.应用0x48槽位(单位, 装备槽位.武器, 0, 0);
        Assert.NotEqual(30, 默认武器.物品号);
        Assert.Equal(1, 默认武器.等级);
        Assert.Equal(0, 默认武器.经验);
        Assert.Equal(
            当前版本装备生成规则.空槽(),
            解释器.应用0x48槽位(单位, 装备槽位.武器, 1, 0));
        Assert.Equal(
            new 装备运行状态(30, 10, 255),
            解释器.应用0x48槽位(单位, 装备槽位.武器, 32, 99));
        Assert.Equal(
            new 装备运行状态(84, 255, 255),
            解释器.应用0x48槽位(单位, 装备槽位.辅助, 2, 0));
        Assert.Equal(
            new 装备运行状态(144, 255, 255),
            解释器.应用0x48槽位(单位, 装备槽位.辅助, 19, 0));
        Assert.Equal("溪山行旅图", 模组.物品[144].名称);
    }

    [Fact]
    [Trait("类别", "真实模组")]
    public void 长期人物0x3E可以设置Star扩展装备()
    {
        var 模组 = 打开真实模组包();
        var 解释器 = new 第一阶段EEX解释器(模组);

        var 结果 = 解释器.应用0x3E槽位(
            当前版本装备生成规则.空槽(),
            1,
            装备槽位.辅助,
            19,
            0,
            0);

        Assert.Equal(new 装备运行状态(144, 255, 255), 结果);
        Assert.Equal("溪山行旅图", 模组.物品[结果.物品号!.Value].名称);
    }

    [Fact]
    public void 战斗自然升级上限是普通五级和宝物九级()
    {
        var 单位 = 建立单位(0, 1);

        var 普通 = 第一阶段行动效果规则.增加装备经验(
            单位 with { 武器号 = 0, 武器等级 = 4, 武器经验 = 90 },
            0,
            20,
            false);
        var 宝物 = 第一阶段行动效果规则.增加装备经验(
            单位 with { 武器号 = 30, 武器等级 = 8, 武器经验 = 190 },
            0,
            20,
            true);

        Assert.Equal((5, 255), (普通.武器等级, 普通.武器经验));
        Assert.Equal((9, 255), (宝物.武器等级, 宝物.武器经验));

        var 异常零级 = 第一阶段行动效果规则.增加装备经验(
            单位 with { 武器号 = 0, 武器等级 = 0, 武器经验 = 98 },
            0,
            3,
            false);
        Assert.Equal((1, 1), (异常零级.武器等级, 异常零级.武器经验));
    }

    [Fact]
    public void 寒阴箭空武器按零级而不是伪造一级()
    {
        var 单位 = 建立单位(0, 1);

        Assert.Equal(
            0,
            第一阶段战斗控制器.取得寒阴箭武器等级(
                单位 with { 武器号 = -1, 武器等级 = 9 }));
        Assert.Equal(
            255,
            第一阶段战斗控制器.取得寒阴箭武器等级(
                单位 with { 武器号 = 30, 武器等级 = 511 }));
    }

    [Fact]
    public void 寒阴箭四异常固定消费四次全局随机且不推进回合概率表()
    {
        var 初始 = new 随机数状态(
            86,
            Enumerable.Range(1, 200).ToArray(),
            7,
            9,
            战场阵营.我军,
            0,
            null,
            0,
            null);
        var 随机 = new 兼容随机数(初始);

        var 结果 = 第一阶段战斗控制器.应用寒阴箭四异常(
            建立单位(0, 1),
            10,
            随机);

        Assert.Equal(
            0x1E,
            结果.临时状态.Single(项 => 项.名称 == "异常状态位").值 & 0x1E);
        var 最终 = 随机.导出();
        Assert.Equal(4, 最终.随机消耗序号);
        Assert.Equal(7, 最终.我方表位置);
        Assert.Equal(9, 最终.敌方表位置);
        Assert.Equal(初始.当前回合概率表, 最终.当前回合概率表);
    }

    private static 战场单位状态 建立单位(int 职业号, int 等级) =>
        new(
            0,
            0,
            战场阵营.我军,
            new 坐标(1, 1),
            0,
            true,
            100,
            30,
            true,
            职业号,
            等级,
            -1,
            -1,
            -1,
            "无",
            null,
            null,
            0,
            0,
            0,
            []);

    private static 只读模组包 打开真实模组包()
    {
        var 路径 = Environment.GetEnvironmentVariable("E5_TEST_PACKAGE_DIR");
        if (string.IsNullOrWhiteSpace(路径))
        {
            throw new InvalidOperationException("未设置E5_TEST_PACKAGE_DIR，真实模组测试没有执行。");
        }
        return 只读模组包.打开(路径);
    }
}
