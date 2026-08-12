using 引擎.核心.存档;
using 引擎.核心.模组;
using 引擎.核心.状态;
using 引擎.数据.当前版本;
using 引擎.数据.模组包;
using 引擎.战斗;
using System.Runtime.CompilerServices;
using System.Text.Json;

namespace 引擎.基础测试;

public sealed class 第一阶段功勋规则测试
{
    [Fact]
    [Trait("类别", "真实模组")]
    public void 正式普通物理入口在目标降到零HP后执行模式一并在整场资源尾执行模式零()
    {
        var 模组 = 打开真实模组包();
        var (状态, 攻击者, 目标) = 建立正式普通攻击功勋状态(模组);

        var 结果 = new 第一阶段战斗控制器(模组).执行玩家动作(
            状态,
            new 玩家战斗动作(
                攻击者.记录号,
                攻击者.坐标,
                玩家战斗动作类型.普通攻击,
                目标.记录号));

        var 攻击人物 = 结果.队伍与人物.人物.Single(项 => 项.静态人物号 == 攻击者.静态人物号);
        var 目标人物 = 结果.队伍与人物.人物.Single(项 => 项.静态人物号 == 目标.静态人物号);
        Assert.Equal(0, 结果.战场.单位.Single(项 => 项.记录号 == 目标.记录号).HP);
        Assert.Equal(41, 攻击人物.武力);
        Assert.Equal(0, 攻击人物.五维功勋[0]);
        Assert.Equal(41, 目标人物.统帅);
        Assert.Equal(0, 目标人物.五维功勋[1]);
    }

    [Fact]
    [Trait("类别", "真实模组")]
    public void 模式参数只看低BYTE并按零三四和一三顺序扫描且不以HP为门()
    {
        var 模组 = 打开真实模组包();
        var (规则, 人物, 单位) = 建立功勋扫描夹具(
            模组,
            [40, 40, 40, 40, 40],
            [1000, 1000, 1000, 1000, 1000],
            HP: 0);

        var 模式零 = 规则.结算战斗功勋阈值(人物, 单位, 0, 0x100, 1);
        Assert.Equal([0, 3, 4], 模式零.兑换项.Select(项 => 项.能力位置));
        Assert.Equal([41, 40, 40, 41, 41], 读取五维(模式零.人物[0]));
        Assert.Equal([900, 1000, 1000, 900, 900], 模式零.人物[0].五维功勋);
        Assert.Equal(0, 模式零.单位[0].HP);
        Assert.Equal(2, 模式零.单位[0].原版活动类型);

        var 模式一 = 规则.结算战斗功勋阈值(人物, 单位, 0, 0x101, 1);
        Assert.Equal([1, 3], 模式一.兑换项.Select(项 => 项.能力位置));
        Assert.Equal([40, 41, 40, 41, 40], 读取五维(模式一.人物[0]));
        Assert.Equal([1000, 900, 1000, 900, 1000], 模式一.人物[0].五维功勋);
        foreach (var 兑换 in 模式一.兑换项)
        {
            Assert.Equal(
                兑换.新长期能力,
                人物长期能力计算器.读取人物长期值(模式一.人物[0], 兑换.能力位置));
            Assert.Equal(
                兑换.新长期能力,
                模式一.单位[0].临时状态.Single(
                    项 => 项.名称 == $"{人物长期能力计算器.状态名称前缀}{兑换.能力位置}").值);
        }
    }

    [Fact]
    [Trait("类别", "真实模组")]
    public void 职业二五五经正式四二AB三二规则入口兑换且输入保持不可变()
    {
        var 模组 = 打开真实模组包();
        var (规则, 人物, 单位) = 建立功勋扫描夹具(
            模组,
            [39, 55, 55, 55, 55],
            [100, 0, 0, 0, 0],
            职业号: 255,
            等级: 121);
        var 输入人物 = JsonSerializer.SerializeToUtf8Bytes(人物);
        var 输入单位 = JsonSerializer.SerializeToUtf8Bytes(单位);
        原版功勋阈值扫描结果 结果;

        try
        {
            结果 = 规则.结算战斗功勋阈值(人物, 单位, 0, 0, 1);
        }
        catch (InvalidDataException 异常)
        {
            Assert.Equal(输入人物, JsonSerializer.SerializeToUtf8Bytes(人物));
            Assert.Equal(输入单位, JsonSerializer.SerializeToUtf8Bytes(单位));
            throw new Xunit.Sdk.XunitException(
                $"旧实现仍以80条DATA职业表重算职业255：{异常.Message}");
        }

        var 兑换 = Assert.Single(结果.兑换项);
        Assert.Equal((0, 39, 40, 100, 0),
            (兑换.能力位置, 兑换.原能力, 兑换.新能力, 兑换.原功勋, 兑换.新功勋));
        Assert.Equal(40, 结果.人物[0].武力);
        Assert.Equal(0, 结果.人物[0].五维功勋[0]);
        Assert.Equal(
            人物长期能力计算器.读取人物长期值(结果.人物[0], 0),
            结果.单位[0].临时状态.Single(
                项 => 项.名称 == $"{人物长期能力计算器.状态名称前缀}0").值);
        Assert.Equal(输入人物, JsonSerializer.SerializeToUtf8Bytes(人物));
        Assert.Equal(输入单位, JsonSerializer.SerializeToUtf8Bytes(单位));
    }

    [Theory]
    [InlineData(148, 59, 396)]
    [InlineData(148, 60, 402)]
    [InlineData(148, 61, 403)]
    [InlineData(148, 119, 461)]
    [InlineData(148, 120, 462)]
    [InlineData(148, 121, 463)]
    [InlineData(149, 59, 101)]
    [InlineData(149, 60, 102)]
    [InlineData(149, 61, 103)]
    [InlineData(149, 119, 161)]
    [InlineData(149, 120, 462)]
    [InlineData(149, 121, 463)]
    [InlineData(80, 121, 768)]
    [InlineData(127, 121, 768)]
    [InlineData(128, 121, 529)]
    [InlineData(255, 121, 163)]
    [Trait("类别", "真实模组")]
    public void 高职业按冻结运行窗口常量覆盖有符号分界与五十九六十一百一十九一二一边界(
        int 职业号,
        int 等级,
        int 期望长期)
    {
        var 模组 = 打开真实模组包();
        Assert.Equal(
            "c5e7642f2f277f043d0dee40d10367843a71b817424869f3509c690feef2da1f",
            模组.职业兼容窗口.窗口SHA256);
        var (规则, 人物, 单位) = 建立功勋扫描夹具(
            模组,
            [39, 55, 55, 55, 55],
            [100, 0, 0, 0, 0],
            职业号: 职业号,
            等级: 等级);

        var 结果 = 规则.结算战斗功勋阈值(人物, 单位, 0, 0x100, 0x101);

        var 兑换 = Assert.Single(结果.兑换项);
        Assert.Equal(期望长期, 兑换.新长期能力);
        Assert.Equal(期望长期, 人物长期能力计算器.读取人物长期值(结果.人物[0], 0));
        Assert.Equal(
            期望长期,
            结果.单位[0].临时状态.Single(
                项 => 项.名称 == $"{人物长期能力计算器.状态名称前缀}0").值);
        Assert.Equal((40, 0), (结果.人物[0].武力, 结果.人物[0].五维功勋[0]));
    }

    [Fact]
    [Trait("类别", "真实模组")]
    public void 高职业功勋结果正式保存销毁读回且规则入口无随机依赖()
    {
        var 模组 = 打开真实模组包();
        var (快照, 旧对象, 存档文件, 临时目录) = 写出高职业功勋快照(模组);
        GC.Collect();
        GC.WaitForPendingFinalizers();
        GC.Collect();

        游戏状态 回读;
        try
        {
            var 读取 = 新引擎存档读取器.尝试读取(存档文件, 模组);
            Assert.True(读取.成功, 读取.错误?.说明);
            回读 = Assert.IsType<游戏状态>(读取.状态);
        }
        finally
        {
            if (Directory.Exists(临时目录))
            {
                Directory.Delete(临时目录, recursive: true);
            }
        }

        if (旧对象.TryGetTarget(out var 仍存活旧对象))
        {
            Assert.NotSame(仍存活旧对象, 回读);
        }
        Assert.False(
            旧对象.TryGetTarget(out var 弱引用对象)
                && ReferenceEquals(弱引用对象, 回读));
        var 期望 = 模组包Json.反序列化<游戏状态>(快照);
        Assert.True(游戏状态比较器.比较(期望, 回读).完全一致);
    }

    [Fact]
    [Trait("类别", "真实模组")]
    public void 功勋兑换开关只看低BYTE而WORD功勋先截断()
    {
        var 模组 = 打开真实模组包();
        var (规则, 人物, 单位) = 建立功勋扫描夹具(
            模组,
            [40, 55, 55, 55, 55],
            [100, 0, 0, 0, 0]);

        var 低BYTE零 = 规则.结算战斗功勋阈值(人物, 单位, 0, 0, 0x100);
        Assert.Empty(低BYTE零.兑换项);
        Assert.Equal(40, 低BYTE零.人物[0].武力);
        var 开启 = 规则.结算战斗功勋阈值(人物, 单位, 0, 0, 0x101);
        Assert.Single(开启.兑换项);

        var 高位污染人物 = 人物.ToArray();
        高位污染人物[0] = 高位污染人物[0] with { 五维功勋 = [0x10000, 0, 0, 0, 0] };
        var WORD截断 = 规则.结算战斗功勋阈值(高位污染人物, 单位, 0, 0, 1);
        Assert.Empty(WORD截断.兑换项);
        Assert.Equal(40, WORD截断.人物[0].武力);
    }

    [Theory]
    [InlineData(39, 99, 39, 99)]
    [InlineData(39, 100, 40, 0)]
    [InlineData(40, 99, 40, 99)]
    [InlineData(40, 100, 41, 0)]
    [InlineData(41, 139, 41, 139)]
    [InlineData(41, 140, 42, 0)]
    [InlineData(54, 659, 54, 659)]
    [InlineData(54, 660, 55, 0)]
    [InlineData(55, 65535, 55, 65535)]
    [InlineData(40, 1000, 41, 900)]
    [Trait("类别", "真实模组")]
    public void 阈值边界能力五十五门与超阈值单次升级(
        int 原能力,
        int 原功勋,
        int 期望能力,
        int 期望功勋)
    {
        var 模组 = 打开真实模组包();
        var (规则, 人物, 单位) = 建立功勋扫描夹具(
            模组,
            [原能力, 55, 55, 55, 55],
            [原功勋, 0, 0, 0, 0]);

        var 结果 = 规则.结算战斗功勋阈值(人物, 单位, 0, 0, 1);

        Assert.Equal(期望能力, 结果.人物[0].武力);
        Assert.Equal(期望功勋, 结果.人物[0].五维功勋[0]);
        Assert.Equal(原能力 == 期望能力 ? 0 : 1, 结果.兑换项.Count);
    }

    [Fact]
    public void 胜利功勋五项分别检查55门槛并保留WORD回绕()
    {
        var 人物 = 建立人物() with
        {
            武力 = 54,
            统帅 = 55,
            智力 = 1,
            敏捷 = 254,
            士气 = 0,
            五维功勋 = [65530, 9, 100, 200, 300],
        };

        var 结果 = 第一阶段功勋规则.累加五维功勋(
            人物,
            基础功勋: 80,
            额外固定功勋: 3,
            双倍经验生效: true);

        Assert.Equal([157, 9, 263, 200, 463], 结果.五维功勋);
    }

    [Fact]
    public void 剩余回合奖励是固定效果加基数而双倍状态只再加一份基数()
    {
        var 人物 = 建立人物();

        var 普通 = 第一阶段功勋规则.累加五维功勋(
            人物,
            基础功勋: 76,
            额外固定功勋: 5,
            双倍经验生效: false);
        var 双倍 = 第一阶段功勋规则.累加五维功勋(
            人物,
            基础功勋: 76,
            额外固定功勋: 5,
            双倍经验生效: true);

        Assert.Equal(81, 普通.五维功勋[0]);
        Assert.Equal(157, 双倍.五维功勋[0]);
    }

    [Fact]
    [Trait("类别", "真实模组")]
    public void 胜利只给0至34号内活动且已加入的人物结算剩余回合功勋()
    {
        var 路径 = Environment.GetEnvironmentVariable("E5_TEST_PACKAGE_DIR");
        if (string.IsNullOrWhiteSpace(路径))
        {
            throw new InvalidOperationException("未设置E5_TEST_PACKAGE_DIR，真实模组功勋测试没有执行。");
        }

        var 模组 = 只读模组包.打开(路径);
        var 状态 = 新游戏状态工厂.建立(模组, Guid.NewGuid(), DateTimeOffset.UnixEpoch);
        var 人物 = 状态.队伍与人物.人物.ToArray();
        人物[0] = 人物[0] with { 加入状态 = 人物加入状态.已加入 };
        var 单位 = 建立战场单位(人物[0]) with
        {
            临时状态 = [new 命名整数状态("双倍经验倒数", 3)],
            // 原版0x42AB8E对这个状态没有阵营过滤。
            原版阵营分类 = 5,
        };
        状态 = 状态 with
        {
            队伍与人物 = 状态.队伍与人物 with { 人物 = 人物 },
            战场 = 状态.战场 with
            {
                进行中 = true,
                实例ID = Guid.Parse("84111111-1111-1111-1111-111111111111"),
                // 胜利结算时战场回合就是当前显示回合R，不会先推进下一回合。
                回合 = 1,
                结果 = 战斗结果.胜利,
                单位 = [
                    单位,
                    单位 with { 记录号 = 1, 原版活动类型 = 3 },
                    单位 with { 记录号 = 35 },
                ],
                临时全局值 = [new 命名整数状态("最大回合数", 20)],
            },
        };

        Assert.True(第一阶段功勋规则.查找双倍功勋状态(状态, 人物[0].静态人物号));
        var 结果 = new 第一阶段功勋规则(模组).结算胜利剩余回合功勋(状态);

        Assert.Equal([152, 152, 152, 152, 152], 结果.队伍与人物.人物[0].五维功勋);
        var 同一战场再结算 = new 第一阶段功勋规则(模组)
            .结算胜利剩余回合功勋(结果);
        Assert.Equal(结果.队伍与人物.人物[0].五维功勋, 同一战场再结算.队伍与人物.人物[0].五维功勋);

        var 第一条无状态 = 状态 with
        {
            战场 = 状态.战场 with
            {
                单位 = [
                    单位 with { 临时状态 = [] },
                    单位 with { 记录号 = 1 },
                ],
            },
        };
        Assert.False(第一阶段功勋规则.查找双倍功勋状态(
            第一条无状态,
            人物[0].静态人物号));
    }

    [Theory]
    [InlineData(20, 1, 76)]
    [InlineData(20, 20, 0)]
    [InlineData(20, 21, 1020)]
    [InlineData(255, 1, 1016)]
    [Trait("类别", "真实模组")]
    public void 胜利功勋正式入口覆盖显示回合BYTE边界(
        int 最大回合,
        int 回合,
        int 期望基础功勋)
    {
        var 路径 = Environment.GetEnvironmentVariable("E5_TEST_PACKAGE_DIR");
        if (string.IsNullOrWhiteSpace(路径))
        {
            throw new InvalidOperationException("未设置E5_TEST_PACKAGE_DIR，真实模组功勋测试没有执行。");
        }

        var 模组 = 只读模组包.打开(路径);
        var 状态 = 建立功勋边界状态(模组, 最大回合, 回合);
        var 结果 = new 第一阶段功勋规则(模组).结算胜利剩余回合功勋(状态);

        Assert.Equal(
            [期望基础功勋, 期望基础功勋, 期望基础功勋, 期望基础功勋, 期望基础功勋],
            结果.队伍与人物.人物[0].五维功勋);
    }

    private static 人物运行状态 建立人物() =>
        new(
            0,
            人物加入状态.已加入,
            "测试人物",
            1,
            0,
            0,
            0,
            10,
            10,
            10,
            10,
            10,
            100,
            50,
            [],
            new 装备运行状态(null, 0, 0),
            new 装备运行状态(null, 0, 0),
            new 装备运行状态(null, 0, 0),
            []);

    private static 战场单位状态 建立战场单位(人物运行状态 人物) =>
        new(
            0,
            人物.静态人物号,
            战场阵营.我军,
            new 坐标(5, 5),
            0,
            true,
            100,
            30,
            true,
            人物.职业号,
            人物.等级,
            -1,
            -1,
            -1,
            "主动出击",
            null,
            null,
            0,
            0,
            0,
            [],
            原版活动类型: 2,
            原版阵营分类: 0);

    private static 游戏状态 建立功勋边界状态(
        只读模组包 模组,
        int 最大回合,
        int 回合)
    {
        var 状态 = 新游戏状态工厂.建立(
            模组,
            Guid.Parse("84222222-2222-2222-2222-222222222222"),
            DateTimeOffset.UnixEpoch);
        var 人物 = 状态.队伍与人物.人物.ToArray();
        人物[0] = 人物[0] with
        {
            加入状态 = 人物加入状态.已加入,
            五维功勋 = [0, 0, 0, 0, 0],
        };
        var 单位 = 建立战场单位(人物[0]);
        return 状态 with
        {
            队伍与人物 = 状态.队伍与人物 with { 人物 = 人物 },
            战场 = 状态.战场 with
            {
                进行中 = true,
                实例ID = Guid.Parse("84333333-3333-3333-3333-333333333333"),
                回合 = 回合,
                结果 = 战斗结果.胜利,
                单位 = [单位],
                临时全局值 = [new 命名整数状态("最大回合数", 最大回合)],
            },
        };
    }

    private static (游戏状态 状态, 战场单位状态 攻击者, 战场单位状态 目标)
        建立正式普通攻击功勋状态(只读模组包 模组)
    {
        var 状态 = 新游戏状态工厂.建立(
            模组,
            Guid.Parse("84444444-4444-4444-4444-444444444444"),
            DateTimeOffset.UnixEpoch);
        var 人物 = 状态.队伍与人物.人物.ToArray();
        人物[0] = 人物[0] with
        {
            加入状态 = 人物加入状态.已加入,
            武力 = 40,
            统帅 = 55,
            智力 = 55,
            敏捷 = 55,
            士气 = 55,
            五维功勋 = [100, 0, 0, 0, 0],
        };
        人物[1] = 人物[1] with
        {
            加入状态 = 人物加入状态.已加入,
            武力 = 55,
            统帅 = 40,
            智力 = 55,
            敏捷 = 55,
            士气 = 55,
            五维功勋 = [0, 100, 0, 0, 0],
        };
        var 攻击者 = 建立功勋战场单位(
            人物[0],
            0,
            战场阵营.我军,
            new 坐标(5, 5),
            1000,
            true);
        var 目标 = 建立功勋战场单位(
            人物[1],
            35,
            战场阵营.敌军,
            new 坐标(5, 6),
            1,
            false);
        var 地图 = 第一阶段战场地图.读取(模组, 0);
        var 占用表 = 原版战场占用表规则.建立空表();
        foreach (var 单位 in new[] { 攻击者, 目标 })
        {
            占用表 = 原版战场占用表规则.写入(
                占用表,
                地图.宽,
                地图.高,
                单位.坐标,
                单位.记录号,
                单位.原版活动类型);
        }
        var 全局兼容状态 = 状态.全局剧情.全局兼容状态
            .Where(项 => 项.名称 != "整数变量:4074")
            .Append(new 命名整数状态("整数变量:4074", 1))
            .ToArray();
        return (
            状态 with
            {
                队伍与人物 = 状态.队伍与人物 with { 人物 = 人物 },
                全局剧情 = 状态.全局剧情 with { 全局兼容状态 = 全局兼容状态 },
                随机数 = 状态.随机数 with
                {
                    当前回合概率表 = Enumerable.Repeat(0, 200).ToArray(),
                    我方表位置 = 0,
                    敌方表位置 = 0,
                },
                战场 = 状态.战场 with
                {
                    进行中 = true,
                    地图号 = 0,
                    回合 = 1,
                    当前阵营 = 战场阵营.我军,
                    结果 = 战斗结果.未结束,
                    阶段 = "等待玩家行动",
                    单位 = [攻击者, 目标],
                    原版地图占用表 = 占用表,
                },
            },
            攻击者,
            目标);
    }

    private static 战场单位状态 建立功勋战场单位(
        人物运行状态 人物,
        int 记录号,
        战场阵营 阵营,
        坐标 坐标,
        int HP,
        bool 可以行动) =>
        new(
            记录号,
            人物.静态人物号,
            阵营,
            坐标,
            0,
            true,
            HP,
            100,
            可以行动,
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
                .Append(new 命名整数状态("异常状态位", 可以行动 ? 0 : 8))
                .ToArray(),
            原版活动类型: 2,
            原版阵营分类: (byte)(阵营 == 战场阵营.我军 ? 0 : 2));

    private static 只读模组包 打开真实模组包()
    {
        var 路径 = Environment.GetEnvironmentVariable("E5_TEST_PACKAGE_DIR");
        if (string.IsNullOrWhiteSpace(路径))
        {
            throw new InvalidOperationException("未设置E5_TEST_PACKAGE_DIR，真实模组功勋测试没有执行。");
        }

        return 只读模组包.打开(路径);
    }

    private static (第一阶段功勋规则 规则, 人物运行状态[] 人物, 战场单位状态[] 单位)
        建立功勋扫描夹具(
            只读模组包 模组,
            IReadOnlyList<int> 基本五维,
            IReadOnlyList<int> 五维功勋,
            int HP = 100,
            int? 职业号 = null,
            int? 等级 = null)
    {
        var 状态 = 新游戏状态工厂.建立(
            模组,
            Guid.Parse("84555555-5555-5555-5555-555555555555"),
            DateTimeOffset.UnixEpoch);
        var 人物 = 状态.队伍与人物.人物[0] with
        {
            加入状态 = 人物加入状态.已加入,
            武力 = 基本五维[0],
            统帅 = 基本五维[1],
            智力 = 基本五维[2],
            敏捷 = 基本五维[3],
            士气 = 基本五维[4],
            五维功勋 = 五维功勋.ToArray(),
            职业号 = 职业号 ?? 状态.队伍与人物.人物[0].职业号,
            等级 = 等级 ?? 状态.队伍与人物.人物[0].等级,
        };
        var 单位 = 建立功勋战场单位(
            人物,
            0,
            战场阵营.我军,
            new 坐标(5, 5),
            HP,
            false);
        return (new 第一阶段功勋规则(模组), [人物], [单位]);
    }

    private static int[] 读取五维(人物运行状态 人物) =>
        [人物.武力, 人物.统帅, 人物.智力, 人物.敏捷, 人物.士气];

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static (byte[] 快照, WeakReference<游戏状态> 旧对象, string 存档文件, string 临时目录)
        写出高职业功勋快照(只读模组包 模组)
    {
        var (规则, 人物, 单位) = 建立功勋扫描夹具(
            模组,
            [39, 55, 55, 55, 55],
            [100, 0, 0, 0, 0],
            职业号: 255,
            等级: 121);
        var 结果 = 规则.结算战斗功勋阈值(人物, 单位, 0, 0, 1);
        var 状态 = 新游戏状态工厂.建立(
            模组,
            Guid.Parse("84555555-5555-5555-5555-555555555555"),
            DateTimeOffset.UnixEpoch);
        var 全人物 = 状态.队伍与人物.人物.ToArray();
        var 人物位置 = Array.FindIndex(全人物, 项 => 项.静态人物号 == 结果.人物[0].静态人物号);
        if (人物位置 < 0)
        {
            throw new InvalidDataException("高职业功勋结果人物不在正式人物表中。");
        }
        全人物[人物位置] = 结果.人物[0];
        状态 = 状态 with
        {
            队伍与人物 = 状态.队伍与人物 with { 人物 = 全人物 },
            战场 = 状态.战场 with
            {
                进行中 = true,
                实例ID = Guid.Parse("42ab3201-0000-0000-0000-000000000001"),
                单位 = 结果.单位,
                原版地图占用表 = 原版战场占用表规则.建立空表(),
                临时全局值 = 状态.战场.临时全局值
                    .Where(项 => 项.名称 != "天气类别")
                    .Append(new 命名整数状态("天气类别", 0))
                    .ToArray(),
            },
            随机数 = new 随机数状态(
                0x42AB3201,
                Enumerable.Range(0, 200).Select(位置 => (位置 * 13 + 7) % 101).ToArray(),
                17,
                29,
                战场阵营.敌军,
                4213201,
                "高职业功勋规则入口无随机依赖",
                4,
                new 坐标(8, 9),
                7),
        };
        var 天气 = 状态.战场.临时全局值.Where(项 => 项.名称 == "天气类别").ToArray();
        if (天气.Length != 1 || 天气[0].值 != 0 || 状态.战场.原版地图占用表.Count != 1600)
        {
            throw new InvalidDataException("高职业功勋保存夹具缺少唯一合法天气或正式占用表。");
        }
        var 快照 = 模组包Json.序列化(状态);
        var 旧对象 = new WeakReference<游戏状态>(状态);
        var 产物根 = Environment.GetEnvironmentVariable("E5_TEST_ARTIFACT_DIR");
        if (string.IsNullOrWhiteSpace(产物根) || !Path.IsPathFullyQualified(产物根))
        {
            throw new InvalidOperationException("未设置绝对路径E5_TEST_ARTIFACT_DIR，功勋保存测试禁止写系统Temp。");
        }
        var 临时目录 = Path.Combine(
            Path.GetFullPath(产物根),
            $"career-high-merit-rebase-r1-{Guid.NewGuid():N}");
        var 写出 = 新引擎存档写入器.保存(
            状态,
            模组,
            临时目录,
            null,
            "高职业功勋阈值兑换",
            "",
            new DateTimeOffset(2026, 8, 11, 20, 0, 0, TimeSpan.Zero),
            Guid.Parse("42ab3201-0000-0000-0000-000000000002"));
        return (快照, 旧对象, 写出.文件路径, 临时目录);
    }
}
