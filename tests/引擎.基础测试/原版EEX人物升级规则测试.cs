using 引擎.剧本;
using 引擎.核心.模组;
using 引擎.核心.状态;
using 引擎.战斗;

namespace 引擎.基础测试;

public sealed class 原版EEX人物升级规则测试
{
    private static readonly Guid 本局ID = Guid.Parse("7bdb0be5-77e1-4c2c-b6d0-6b39d7933f48");
    private static readonly DateTimeOffset 建立时间 = new(2026, 8, 8, 12, 0, 0, TimeSpan.Zero);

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
}
