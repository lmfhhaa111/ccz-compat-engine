using 引擎.核心.模组;
using 引擎.核心.状态;
using 引擎.战斗;

namespace 引擎.基础测试;

public sealed class 第一阶段普通物理规则测试
{
    private const string 窗口SHA256 = "c5e7642f2f277f043d0dee40d10367843a71b817424869f3509c690feef2da1f";

    [Fact]
    [Trait("类别", "真实模组")]
    [Trait("边界", "真实高职业")]
    public void A职业八十优先读取运行人物长期值且孤立兼容随机对象不变()
    {
        var 模组 = 打开真实模组包();
        Assert.Equal(窗口SHA256, 模组.职业兼容窗口.窗口SHA256);
        断言职业五维字节(模组, 80, [10, 10, 10, 10, 10]);
        var 单位 = 建立单位(职业号: 80, 等级: 37) with
        {
            临时状态 = [new 命名整数状态("长期能力:0", 456)],
        };
        var 人物 = 建立运行人物(模组, 单位.静态人物号, 位置: 0, 长期值: 321);
        var 随机 = 建立随机数();
        var 随机前 = 随机.导出();

        var 实际 = 建立规则(模组).计算有效能力(
            单位,
            战斗能力.外功,
            战场环境: 原版战场能力环境.非行动(人物运行: [人物]));

        Assert.Equal(321, 实际);
        断言随机状态(随机前, 随机.导出());
    }

    [Fact]
    [Trait("类别", "真实模组")]
    [Trait("边界", "真实高职业")]
    public void B职业二百五十五优先读取单位长期缓存且孤立兼容随机对象不变()
    {
        var 模组 = 打开真实模组包();
        Assert.Equal(窗口SHA256, 模组.职业兼容窗口.窗口SHA256);
        断言职业五维字节(模组, 255, [0, 0, 0, 1, 0]);
        var 单位 = 建立单位(职业号: 255, 等级: 93) with
        {
            临时状态 = [new 命名整数状态("长期能力:0", 456)],
        };
        var 随机 = 建立随机数();
        var 随机前 = 随机.导出();

        var 实际 = 建立规则(模组).计算有效能力(单位, 战斗能力.外功);

        Assert.Equal(456, 实际);
        断言随机状态(随机前, 随机.导出());
    }

    [Theory]
    [InlineData(80, 80, 战斗能力.外功, 10, "真实高职业")]
    [InlineData(127, 127, 战斗能力.外功, 10, "真实高职业旧窗口上界")]
    [InlineData(128, 128, 战斗能力.外功, 11, "真实高职业新窗口下界")]
    [InlineData(148, 148, 战斗能力.外功, 255, "真实高职业BYTE回绕")]
    [InlineData(149, 149, 战斗能力.外功, 0, "真实高职业零成长")]
    [InlineData(255, 255, 战斗能力.灵巧, 1, "真实高职业上界")]
    [InlineData(404, 148, 战斗能力.外功, 255, "合成协议职业号BYTE回绕")]
    [Trait("类别", "真实模组")]
    [Trait("边界", "真实高职业与合成协议")]
    public void C缺少长期缓存时读取正式运行职业并按BYTE相加后右移一位(
        int 输入职业号,
        int 原版职业号,
        战斗能力 能力,
        int 成长字节,
        string 边界说明)
    {
        _ = 边界说明;
        var 模组 = 打开真实模组包();
        Assert.Equal(窗口SHA256, 模组.职业兼容窗口.窗口SHA256);
        Assert.Equal(unchecked((byte)输入职业号), 原版职业号);
        var 位置 = (int)能力;
        var 期望五维 = 原版职业号 switch
        {
            80 => new byte[] { 10, 10, 10, 10, 10 },
            127 => [10, 10, 10, 1, 1],
            128 => [11, 11, 11, 10, 10],
            148 => [255, 2, 255, 255, 1],
            149 => [0, 0, 0, 0, 0],
            255 => [0, 0, 0, 1, 0],
            _ => throw new InvalidOperationException($"未冻结职业{原版职业号}的真实五维字节。"),
        };
        断言职业五维字节(模组, 原版职业号, 期望五维);
        Assert.Equal(成长字节, 期望五维[位置]);
        var 单位 = 建立单位(输入职业号, 等级: 7) with { 临时状态 = [] };
        var 静态人物 = 模组.DATA.人物[单位.静态人物号];
        var 基本值 = 读取静态基本值(静态人物, 能力);
        var 资质档 = 计算资质档(unchecked((byte)基本值));
        var 每级成长 = unchecked((byte)(资质档 + 成长字节)) >> 1;
        var 期望 = Math.Max(1, unchecked((byte)基本值) + 单位.等级 * 每级成长);
        var 随机 = 建立随机数();
        var 随机前 = 随机.导出();

        var 实际 = 建立规则(模组).计算有效能力(单位, 能力);

        Assert.Equal(期望, 实际);
        断言随机状态(随机前, 随机.导出());
    }

    private static 第一阶段普通物理规则 建立规则(只读模组包 模组) =>
        new(
            模组,
            new 第一阶段战场地图(5, 5, Enumerable.Repeat((byte)0, 25).ToArray()));

    private static 战场单位状态 建立单位(int 职业号, int 等级) =>
        new(
            记录号: 0,
            静态人物号: 0,
            阵营: 战场阵营.我军,
            坐标: new 坐标(2, 2),
            朝向: 0,
            在场: true,
            HP: 1000,
            MP: 100,
            可以行动: true,
            职业号: 职业号,
            等级: 等级,
            武器号: -1,
            防具号: -1,
            辅助号: -1,
            AI方针: "原脚本方针0",
            AI目标记录号: null,
            AI目标坐标: null,
            累计受击次数: 0,
            SP: 0,
            经验: 0,
            临时状态: []);

    private static 人物运行状态 建立运行人物(
        只读模组包 模组,
        int 静态人物号,
        int 位置,
        int 长期值)
    {
        var 人物 = 新游戏状态工厂.建立(
            模组,
            Guid.Parse("ba61cf5b-1f0d-4c67-a4c4-85458bca2fd0"),
            DateTimeOffset.UnixEpoch).队伍与人物.人物[静态人物号];
        Assert.Contains(人物.专属剧情状态, 项 => 项.名称 == $"人物属性:{位置}");
        return 人物 with
        {
            专属剧情状态 = 人物.专属剧情状态
                .Select(项 => 项.名称 == $"人物属性:{位置}" ? 项 with { 值 = 长期值 } : 项)
                .ToArray(),
        };
    }

    private static void 断言职业五维字节(
        只读模组包 模组,
        int 职业号,
        IReadOnlyList<byte> 期望)
    {
        var 偏移 = checked(职业号 * 35 + 2);
        Assert.Equal(期望, 模组.职业兼容窗口.窗口字节.Skip(偏移).Take(5).ToArray());
    }

    private static int 读取静态基本值(引擎.数据.当前版本.DATA人物 人物, 战斗能力 能力) =>
        能力 switch
        {
            战斗能力.外功 => 人物.武力,
            战斗能力.防御 => 人物.统帅,
            战斗能力.内功 => 人物.智力,
            战斗能力.灵巧 => 人物.敏捷,
            战斗能力.重击 => 人物.士气,
            _ => throw new ArgumentOutOfRangeException(nameof(能力)),
        };

    private static int 计算资质档(int 基本值) =>
        基本值 switch
        {
            < 35 => 1,
            < 40 => 2,
            < 45 => 3,
            < 50 => 4,
            _ => 5,
        };

    private static 兼容随机数 建立随机数()
    {
        var 表 = Enumerable.Range(0, 200).Select(索引 => (索引 * 37 + 11) % 101).ToArray();
        return new 兼容随机数(new 随机数状态(
            全局随机状态: 0x89ABCDEFU,
            当前回合概率表: 表,
            我方表位置: 17,
            敌方表位置: 43,
            当前使用方: 战场阵营.敌军,
            随机消耗序号: 271,
            当前动作: "高职业能力前",
            攻击轮次: 6,
            目标位置: new 坐标(30, 31),
            概率来源阶段: 2));
    }

    private static void 断言随机状态(随机数状态 期望, 随机数状态 实际)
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
}
