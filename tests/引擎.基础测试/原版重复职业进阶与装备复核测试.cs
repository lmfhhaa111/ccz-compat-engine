using 引擎.核心.存档;
using 引擎.核心.模组;
using 引擎.核心.状态;
using 引擎.数据.模组包;
using 引擎.战斗;

namespace 引擎.基础测试;

/// <summary>
/// 0x00408950 -> 0x00465EFE -> 0x004D02F0的正式type83效果入口。
/// 同时核对职业255经完整控制器进入41DC40/type83的正式生产链。
/// </summary>
public sealed class 原版重复职业进阶与装备复核测试
{
    private const string 唯一产物祖先 = "D:/BL/个人工具/曹操_新金庸/TTTTTTTTTT";
    [Fact]
    [Trait("类别", "真实模组")]
    public void 职业二五五无升级物品动作经正式同步和保存恢复保持长期账本()
    {
        var 模组 = 打开真实模组包();
        var 状态 = 建立职业二五五无升级物品状态(模组, 87);
        var 输入JSON = 模组包Json.序列化(状态);
        var 原单位 = Assert.Single(状态.战场.单位);
        var 原人物 = 状态.队伍与人物.人物[0];
        var 原随机 = 捕获随机快照(状态.随机数);
        游戏状态? 完成状态;

        try
        {
            完成状态 = new 第一阶段战斗控制器(模组).执行玩家动作(
                状态,
                new 玩家战斗动作(
                    原单位.记录号,
                    原单位.坐标,
                    玩家战斗动作类型.物品,
                    目标记录号: 原单位.记录号,
                    物品号: 87));
        }
        catch (ArgumentOutOfRangeException 异常)
        {
            Assert.Equal(输入JSON, 模组包Json.序列化(状态));
            断言随机完整不变(原随机, 状态.随机数);
            throw new Xunit.Sdk.XunitException(
                $"旧实现仍在同步人物成长的80条职业表索引处拒绝职业255：{异常.Message}");
        }

        var 新单位 = Assert.Single(完成状态.战场.单位);
        var 新人物 = 完成状态.队伍与人物.人物[0];
        Assert.Equal(81, 新单位.HP);
        Assert.Equal(原单位.MP, 新单位.MP);
        Assert.Equal((255, 39, 0), (新单位.职业号, 新单位.等级, 新单位.经验));
        Assert.Equal((255, 39, 0), (新人物.职业号, 新人物.等级, 新人物.经验));
        Assert.Equal((原人物.长期HP, 原人物.长期MP), (新人物.长期HP, 新人物.长期MP));
        Assert.Equal(原人物.五维功勋, 新人物.五维功勋);
        Assert.Equal(原人物.五维剧情修正WORD, 新人物.五维剧情修正WORD);
        Assert.Equal(原人物.专属剧情状态, 新人物.专属剧情状态);
        Assert.Equal((原人物.武器, 原人物.防具, 原人物.辅助), (新人物.武器, 新人物.防具, 新人物.辅助));
        Assert.Equal(1, Assert.Single(完成状态.背包和金钱.物品).数量);
        var 动作收尾 = Assert.IsType<战场动作收尾状态>(完成状态.战场.动作收尾);
        Assert.Equal(战场动作收尾入口.玩家动作完成, 动作收尾.入口);
        Assert.Equal(战场动作收尾阶段.首次S事件扫描, 动作收尾.阶段);
        Assert.Equal(0, 动作收尾.主行动者记录号);
        Assert.Single(完成状态.战场.表现事件);
        断言随机完整不变(原随机, 完成状态.随机数);

        var 期望快照 = 模组包Json.序列化(完成状态);
        var 写出前对象 = new WeakReference<游戏状态>(完成状态);
        var (存档文件, 临时目录) = 正式写出(
            完成状态,
            模组,
            "职业255无升级物品动作同步");
        完成状态 = null;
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
        var 期望回读 = 模组包Json.反序列化<游戏状态>(期望快照);
        Assert.True(游戏状态比较器.比较(期望回读, 回读).完全一致);
        断言随机完整不变(原随机, 回读.随机数);
    }

    [Fact]
    [Trait("类别", "真实模组")]
    public void 职业零至七十九同步成长仍与DATA正式记录逐项相等()
    {
        var 模组 = 打开真实模组包();
        var 基态 = 建立职业二五五无升级物品状态(模组, 87);
        var 原人物 = 基态.队伍与人物.人物[0];
        var 原单位 = Assert.Single(基态.战场.单位);

        for (var 职业号 = 0; 职业号 < 80; 职业号++)
        {
            var 人物 = 原人物 with { 职业号 = 职业号, 等级 = 39, 经验 = 0 };
            var 单位 = 原单位 with { 职业号 = 职业号, 等级 = 40, 经验 = 0 };
            var 职业 = 模组.DATA.职业详细[职业号];
            var 同步后 = 第一阶段行动效果规则.同步人物成长(模组, 人物, 单位);

            Assert.Equal(unchecked((uint)(人物.长期HP + 职业.HP成长)), 同步后.长期HP);
            Assert.Equal(unchecked((byte)(人物.长期MP + 职业.MP成长)), 同步后.长期MP);
            Assert.Equal((职业号, 40, 0), (同步后.职业号, 同步后.等级, 同步后.经验));
        }
    }

    [Theory]
    [InlineData(80, 9, 10)]
    [InlineData(127, 2, 2)]
    [InlineData(128, 10, 10)]
    [InlineData(148, 255, 2)]
    [InlineData(149, 0, 0)]
    [InlineData(255, 0, 0)]
    [Trait("类别", "真实模组")]
    public void 高职业同步边界只冻结运行窗口原始HPMP成长BYTE(
        int 职业号,
        int 预期HP成长,
        int 预期MP成长)
    {
        var 模组 = 打开真实模组包();
        var 职业 = 原版重复职业进阶与装备复核规则.读取运行时职业(模组, 职业号);

        Assert.Equal(预期HP成长, 职业.HP成长);
        Assert.Equal(预期MP成长, 职业.MP成长);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    [Trait("类别", "真实模组")]
    public void 职业二五五经完整玩家控制器同格使用天王保命丹进入正式重复进阶链(int 整数四零八一)
    {
        var 模组 = 打开真实模组包();
        var 状态 = 建立职业二五五跨两级状态(模组, 103, 整数四零八一);
        var 输入JSON = 模组包Json.序列化(状态);
        var 行动者 = Assert.Single(状态.战场.单位);
        游戏状态? 结果;

        try
        {
            结果 = new 第一阶段战斗控制器(模组).执行玩家动作(
                状态,
                new 玩家战斗动作(
                    行动者.记录号,
                    行动者.坐标,
                    玩家战斗动作类型.物品,
                    目标记录号: 行动者.记录号,
                    物品号: 103));
        }
        catch (ArgumentOutOfRangeException 异常)
        {
            Assert.Equal(输入JSON, 模组包Json.序列化(状态));
            throw new Xunit.Sdk.XunitException(
                $"旧实现仍在完整控制器的80条移动力职业表索引处拒绝职业255：{异常.Message}");
        }

        游戏状态? 完成状态 = Assert.IsType<游戏状态>(结果);
        var 新单位 = Assert.Single(完成状态.战场.单位);
        var 新人物 = 完成状态.队伍与人物.人物[0];
        Assert.Equal((1, 41, 0), (新单位.职业号, 新单位.等级, 新单位.经验));
        Assert.Equal((1, 41, 0), (新人物.职业号, 新人物.等级, 新人物.经验));
        Assert.Equal(1, Assert.Single(完成状态.背包和金钱.物品).数量);
        var 动作收尾 = Assert.IsType<战场动作收尾状态>(完成状态.战场.动作收尾);
        Assert.Equal(战场动作收尾入口.玩家动作完成, 动作收尾.入口);
        Assert.Equal(战场动作收尾阶段.首次S事件扫描, 动作收尾.阶段);
        Assert.Equal(0, 动作收尾.主行动者记录号);
        Assert.Equal(10, 新单位.武器号);
        Assert.Equal((5, byte.MaxValue), (新单位.武器等级, 新单位.武器经验));
        Assert.Equal(58, 新单位.防具号);
        Assert.Equal((5, byte.MaxValue), (新单位.防具等级, 新单位.防具经验));
        Assert.Equal(60, 新单位.辅助号);
        Assert.Equal((2, 17), (新单位.辅助等级, 新单位.辅助经验));
        断言随机完整不变(状态.随机数, 完成状态.随机数);

        var 期望快照 = 模组包Json.序列化(完成状态);
        var 写出前对象 = new WeakReference<游戏状态>(完成状态);
        var (存档文件, 临时目录) = 正式写出(
            完成状态,
            模组,
            $"职业255完整物品入口4081={整数四零八一}");
        结果 = null;
        完成状态 = null;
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
        var 期望回读 = 模组包Json.反序列化<游戏状态>(期望快照);
        Assert.True(游戏状态比较器.比较(期望回读, 回读).完全一致);
    }

    [Fact]
    [Trait("类别", "真实模组")]
    public void 职业零至七十九基础移动力与DATA正式八十条逐项相等()
    {
        var 模组 = 打开真实模组包();
        var 原单位 = Assert.Single(建立职业二五五跨两级状态(模组, 103, 0).战场.单位);
        var 规则 = new 第一阶段移动规则(模组);

        for (var 职业号 = 0; 职业号 < 80; 职业号++)
        {
            var 单位 = 原单位 with
            {
                职业号 = 职业号,
                武器号 = -1,
                防具号 = -1,
                辅助号 = -1,
                临时状态 = 原单位.临时状态
                    .Where(项 => 项.名称 != "异常状态位" && 项.名称 != "能力档:5")
                    .Append(new 命名整数状态("能力档:5", 3))
                    .ToArray(),
            };
            Assert.Equal(模组.DATA.职业详细[职业号].移动力, 规则.取得最终移动力(单位));
        }
    }

    [Theory]
    [InlineData(80, 10)]
    [InlineData(127, 10)]
    [InlineData(128, 10)]
    [InlineData(148, 2)]
    [InlineData(149, 0)]
    [InlineData(255, 0)]
    [Trait("类别", "真实模组")]
    public void 高职业基础移动力逐BYTE读取当前正式运行窗口(int 职业号, int 预期移动力)
    {
        var 模组 = 打开真实模组包();
        var 原单位 = Assert.Single(建立职业二五五跨两级状态(模组, 103, 0).战场.单位);
        var 单位 = 原单位 with
        {
            职业号 = 职业号,
            武器号 = -1,
            防具号 = -1,
            辅助号 = -1,
            临时状态 = 原单位.临时状态
                .Where(项 => 项.名称 != "异常状态位" && 项.名称 != "能力档:5")
                .Append(new 命名整数状态("能力档:5", 3))
                .ToArray(),
        };

        Assert.Equal(预期移动力, new 第一阶段移动规则(模组).取得最终移动力(单位));
    }

    [Fact]
    [Trait("类别", "真实模组")]
    public void 移动力仍按麻痹优先装备加成后能力档正负二的顺序结算()
    {
        var 模组 = 打开真实模组包();
        var 原单位 = Assert.Single(建立职业二五五跨两级状态(模组, 103, 0).战场.单位)
            with { 职业号 = 0 };
        var 基础 = 原版重复职业进阶与装备复核规则.读取运行时职业(模组, 0).移动力;
        var 装备加成 = new 当前版本特殊效果规则(模组).取得装备效果值(原单位, 0x28);
        var 规则 = new 第一阶段移动规则(模组);

        战场单位状态 写状态(int 档, int 异常位 = 0) => 原单位 with
        {
            临时状态 = 原单位.临时状态
                .Where(项 => 项.名称 != "异常状态位" && 项.名称 != "能力档:5")
                .Append(new 命名整数状态("能力档:5", 档))
                .Append(new 命名整数状态("异常状态位", 异常位))
                .ToArray(),
        };

        Assert.Equal(Math.Max(0, 基础 + 装备加成 - 2), 规则.取得最终移动力(写状态(2)));
        Assert.Equal(Math.Min(byte.MaxValue, 基础 + 装备加成 + 2), 规则.取得最终移动力(写状态(4)));
        Assert.Equal(0, 规则.取得最终移动力(写状态(4, 0x02)));
    }

    [Theory]
    [InlineData(0, 1021, 104, 104, 104, 104, 105, 103)]
    [InlineData(1, 407, 112, 163, 163, 163, 163, 122)]
    [Trait("类别", "真实模组")]
    public void 天王保命丹从职业二五五三十九级跨两级时逐级进阶复核装备并最终按四零八一重建(
        int 整数四零八一,
        int 预期长期HP,
        int 预期长期MP,
        int 预期武力,
        int 预期统帅,
        int 预期智力,
        int 预期敏捷,
        int 预期士气)
    {
        var 模组 = 打开真实模组包();
        Assert.Equal(83, 模组.物品[103].类型);
        var 状态 = 建立职业二五五跨两级状态(模组, 103, 整数四零八一);
        var 原随机 = 捕获随机快照(状态.随机数);
        var 原仓库 = 状态.背包和金钱.装备实例.ToArray();
        var 规则 = new 第一阶段招式与物品规则(
            模组,
            new 第一阶段战场地图(1, 1, [0]));

        var 结算 = 规则.使用物品(状态, 0, 103, 0);

        var 单位 = Assert.Single(结算.单位);
        var 人物 = 结算.队伍与人物.人物[0];
        Assert.Equal(41, 单位.等级);
        Assert.Equal(0, 单位.经验);
        Assert.Equal(1, 单位.职业号);
        Assert.Equal(41, 人物.等级);
        Assert.Equal(0, 人物.经验);
        Assert.Equal(1, 人物.职业号);

        Assert.Equal(10, 单位.武器号);
        Assert.Equal(5, 单位.武器等级);
        Assert.Equal(byte.MaxValue, 单位.武器经验);
        Assert.Equal(58, 单位.防具号);
        Assert.Equal(5, 单位.防具等级);
        Assert.Equal(byte.MaxValue, 单位.防具经验);
        Assert.Equal(60, 单位.辅助号);
        Assert.Equal(2, 单位.辅助等级);
        Assert.Equal(17, 单位.辅助经验);
        Assert.Equal(new 装备运行状态(10, 5, byte.MaxValue), 人物.武器);
        Assert.Equal(new 装备运行状态(58, 5, byte.MaxValue), 人物.防具);
        Assert.Equal(new 装备运行状态(60, 2, 17), 人物.辅助);

        Assert.Equal((long)预期长期HP, 人物.长期HP);
        Assert.Equal(预期长期MP, 人物.长期MP);
        Assert.Equal(预期武力, 读取长期五维(人物, 0));
        Assert.Equal(预期统帅, 读取长期五维(人物, 1));
        Assert.Equal(预期智力, 读取长期五维(人物, 2));
        Assert.Equal(预期敏捷, 读取长期五维(人物, 3));
        Assert.Equal(预期士气, 读取长期五维(人物, 4));

        Assert.Equal(原仓库, 结算.背包和金钱.装备实例);
        Assert.Equal(1, Assert.Single(结算.背包和金钱.物品).数量);
        断言随机完整不变(原随机, 状态.随机数);
    }

    [Fact]
    [Trait("类别", "真实模组")]
    public void 九转还魂丹类型八十四不进入重复职业进阶与装备复核()
    {
        var 模组 = 打开真实模组包();
        Assert.Equal(84, 模组.物品[97].类型);
        var 状态 = 建立职业二五五跨两级状态(模组, 97, 0);
        var 人物 = 状态.队伍与人物.人物.ToArray();
        人物[0] = 人物[0] with { 职业号 = 0, 等级 = 60, 经验 = 0 };
        var 单位 = 状态.战场.单位.ToArray();
        单位[0] = 单位[0] with { 职业号 = 0, 等级 = 60, 经验 = 0 };
        状态 = 状态 with
        {
            队伍与人物 = 状态.队伍与人物 with { 人物 = 人物 },
            战场 = 状态.战场 with { 单位 = 单位 },
        };
        var 规则 = new 第一阶段招式与物品规则(
            模组,
            new 第一阶段战场地图(1, 1, [0]));

        var 结算 = 规则.使用物品(状态, 0, 97, 0);
        var 新单位 = Assert.Single(结算.单位);

        Assert.Equal(1, 新单位.职业号);
        Assert.Equal(0, 新单位.武器号);
        Assert.Equal(60, 新单位.防具号);
        Assert.Equal(60, 新单位.辅助号);
        Assert.Equal(3, 新单位.武器等级);
        Assert.Equal(4, 新单位.防具等级);
        Assert.Equal(2, 新单位.辅助等级);
    }

    [Fact]
    [Trait("类别", "真实模组")]
    public void 正式职业二五五无许可和辅助槽复核都返回原对象而不写槽位()
    {
        var 模组 = 打开真实模组包();
        var 职业二五五 = 原版重复职业进阶与装备复核规则.读取运行时职业(模组, 255);
        Assert.Equal(35, 职业二五五.原始记录.Length);
        Assert.All(职业二五五.装备许可, 值 => Assert.Equal(0, 值));

        var 武器 = new 装备运行状态(0, 4, 19);
        var 无许可结果 = 原版重复职业进阶与装备复核规则.复核单槽(
            模组,
            255,
            40,
            装备槽位.武器,
            武器);
        Assert.Same(武器, 无许可结果);

        var 辅助 = new 装备运行状态(999, 2, 17);
        var 辅助结果 = 原版重复职业进阶与装备复核规则.复核单槽(
            模组,
            1,
            40,
            装备槽位.辅助,
            辅助);
        Assert.Same(辅助, 辅助结果);
    }

    [Theory]
    [InlineData(127, 19, 0)]
    [InlineData(127, 20, 0)]
    [InlineData(128, 39, 0)]
    [InlineData(128, 40, 0)]
    [InlineData(255, 19, 0)]
    [InlineData(255, 20, 1)]
    [InlineData(255, 39, 1)]
    [InlineData(255, 40, 2)]
    public void 职业有符号BYTE和目标阶在一九二零三九四十级边界(int 职业号, int 等级, int 预期次数)
    {
        Assert.Equal(
            预期次数,
            原版重复职业进阶与装备复核规则.计算职业进阶次数(职业号, 等级));
    }

    [Theory]
    [InlineData(1, 20, 0, 9, 57)]
    [InlineData(2, 40, 1, 10, 58)]
    [Trait("类别", "真实模组")]
    public void 独立四D零二F零次数一和二逐次写职业并生成精确默认装备(
        int 次数,
        int 等级,
        int 预期职业,
        int 预期武器,
        int 预期防具)
    {
        var 模组 = 打开真实模组包();
        var 状态 = 建立职业二五五跨两级状态(模组, 103, 0);
        var 人物 = 状态.队伍与人物.人物[0] with { 等级 = 等级 };
        var 单位 = 状态.战场.单位[0] with { 等级 = 等级 };

        var 结算 = 原版重复职业进阶与装备复核规则.执行独立四D零二F零(
            模组,
            人物,
            单位,
            次数,
            最终重建: false);

        Assert.Equal(预期职业, 结算.单位.职业号);
        Assert.Equal(预期武器, 结算.单位.武器号);
        Assert.Equal(预期防具, 结算.单位.防具号);
        Assert.Equal(5, 结算.单位.武器等级);
        Assert.Equal(byte.MaxValue, 结算.单位.武器经验);
        Assert.Equal(5, 结算.单位.防具等级);
        Assert.Equal(byte.MaxValue, 结算.单位.防具经验);
        Assert.Equal(60, 结算.单位.辅助号);
    }

    [Fact]
    [Trait("类别", "真实模组")]
    public void 独立四D零二F零次数零仍按四零八一最终重建并刷新但不复核装备()
    {
        var 模组 = 打开真实模组包();
        var 状态 = 建立职业二五五跨两级状态(模组, 103, 1);
        var 人物 = 状态.队伍与人物.人物[0] with { 职业号 = 1, 等级 = 20 };
        var 单位 = 状态.战场.单位[0] with { 职业号 = 1, 等级 = 20 };

        var 结算 = 原版重复职业进阶与装备复核规则.执行独立四D零二F零(
            模组,
            人物,
            单位,
            进阶次数: 0,
            最终重建: true);

        Assert.Equal(1, 结算.单位.职业号);
        Assert.Equal(0, 结算.单位.武器号);
        Assert.Equal(60, 结算.单位.防具号);
        Assert.Equal(60, 结算.单位.辅助号);
        Assert.Equal(260, 结算.人物.长期HP);
        Assert.Equal(70, 结算.人物.长期MP);
        Assert.Equal([100, 100, 100, 100, 80], Enumerable.Range(0, 5)
            .Select(位置 => 读取长期五维(结算.人物, 位置)));
        Assert.True(结算.单位.HP > 1);
        Assert.True(结算.单位.MP > 1);
    }

    [Fact]
    [Trait("类别", "真实模组")]
    public void 职业一三零重建按职业一二九前六十级分段而非最终职业乘总等级()
    {
        var 模组 = 打开真实模组包();
        var 静态人物 = 模组.DATA.人物[0];

        Assert.Equal(40, 原版重复职业进阶与装备复核规则.计算重建累计成长(
            模组, 静态人物, 130, 20, 0));
        Assert.Equal(180, 原版重复职业进阶与装备复核规则.计算重建累计成长(
            模组, 静态人物, 130, 70, 0));
        Assert.Equal(20, 原版重复职业进阶与装备复核规则.计算重建累计成长(
            模组, 静态人物, 130, 20, 4));
        Assert.Equal(120, 原版重复职业进阶与装备复核规则.计算重建累计成长(
            模组, 静态人物, 130, 70, 4));
    }

    [Theory]
    [InlineData(59, 59)]
    [InlineData(60, 360)]
    [InlineData(119, 419)]
    [InlineData(120, 480)]
    [InlineData(130, 490)]
    [Trait("类别", "真实模组")]
    public void 职业一三一在六十和一百二十级切换前两职业分段(int 等级, int 预期累计)
    {
        var 模组 = 打开真实模组包();
        Assert.Equal(
            预期累计,
            原版重复职业进阶与装备复核规则.计算重建累计成长(
                模组,
                模组.DATA.人物[0],
                131,
                等级,
                0));
    }

    [Fact]
    [Trait("类别", "真实模组")]
    public void 正式物品生产者找不到活动目标时在任何写入前失败()
    {
        var 模组 = 打开真实模组包();
        var 状态 = 建立职业二五五跨两级状态(模组, 103, 0);
        var 原单位 = Assert.Single(状态.战场.单位);
        var 原人物 = 状态.队伍与人物.人物[0];
        var 原物品 = Assert.Single(状态.背包和金钱.物品);
        var 原仓库 = 状态.背包和金钱.装备实例.ToArray();
        var 规则 = new 第一阶段招式与物品规则(
            模组,
            new 第一阶段战场地图(1, 1, [0]));

        Assert.Throws<InvalidOperationException>(() => 规则.使用物品(状态, 0, 103, 1));

        Assert.Equal(原单位, Assert.Single(状态.战场.单位));
        Assert.Equal(原人物, 状态.队伍与人物.人物[0]);
        Assert.Equal(原物品, Assert.Single(状态.背包和金钱.物品));
        Assert.Equal(原仓库, 状态.背包和金钱.装备实例);
    }

    private static 游戏状态 建立职业二五五跨两级状态(
        只读模组包 模组,
        int 物品号,
        int 整数四零八一)
    {
        var 状态 = 新游戏状态工厂.建立(
            模组,
            Guid.Parse("4d02f000-0000-0000-0000-000000000001"),
            DateTimeOffset.UnixEpoch);
        var 原人物 = 状态.队伍与人物.人物[0] with
        {
            职业号 = 255,
            等级 = 39,
            经验 = 150,
            长期HP = 1000,
            长期MP = 100,
            武器 = new 装备运行状态(0, 3, 11),
            防具 = new 装备运行状态(60, 4, 13),
            辅助 = new 装备运行状态(60, 2, 17),
            五维剧情修正WORD = [0, 0, 0, 0, 0],
            专属剧情状态 = Enumerable.Range(0, 5)
                .Select(位置 => new 命名整数状态($"人物属性:{位置}", 100))
                .ToArray(),
        };
        var 人物 = 状态.队伍与人物.人物.ToArray();
        人物[0] = 原人物;
        var 单位 = new 战场单位状态(
            记录号: 0,
            静态人物号: 0,
            阵营: 战场阵营.我军,
            坐标: new 坐标(0, 0),
            朝向: 0,
            在场: true,
            HP: 1,
            MP: 1,
            可以行动: true,
            职业号: 255,
            等级: 39,
            武器号: 0,
            防具号: 60,
            辅助号: 60,
            AI方针: "无",
            AI目标记录号: null,
            AI目标坐标: null,
            累计受击次数: 0,
            SP: 0,
            经验: 150,
            临时状态: Enumerable.Range(0, 5)
                .SelectMany(位置 => new[]
                {
                    new 命名整数状态($"{人物长期能力计算器.状态名称前缀}{位置}", 100),
                    new 命名整数状态($"{人物长期能力计算器.成长状态名称前缀}{位置}", 3),
                })
                .ToArray(),
            武器等级: 3,
            武器经验: 11,
            防具等级: 4,
            防具经验: 13,
            辅助等级: 2,
            辅助经验: 17);
        状态 = 状态 with
        {
            队伍与人物 = 状态.队伍与人物 with { 人物 = 人物 },
            战场 = 状态.战场 with
            {
                进行中 = true,
                实例ID = Guid.Parse("4d02f000-0000-0000-0000-000000000003"),
                单位 = [单位],
                原版地图占用表 = 原版战场占用表规则.写入(
                    原版战场占用表规则.建立空表(),
                    1,
                    1,
                    单位.坐标,
                    单位.记录号,
                    单位.原版活动类型),
                临时全局值 = 状态.战场.临时全局值
                    .Where(项 => 项.名称 != "天气类别")
                    .Append(new 命名整数状态("天气类别", 0))
                    .ToArray(),
            },
            背包和金钱 = 状态.背包和金钱 with
            {
                物品 = [new 物品数量状态(物品号, 2)],
                装备实例 =
                [
                    new 装备实例状态(
                        Guid.Parse("4d02f000-0000-0000-0000-000000000002"),
                        27,
                        2,
                        9,
                        []),
                ],
            },
            随机数 = 状态.随机数 with
            {
                全局随机状态 = 0x4d02f0,
                当前回合概率表 = Enumerable.Range(0, 200)
                    .Select(位置 => 位置 % 6 switch
                    {
                        0 or 4 => 2,
                        1 => 7,
                        2 => 1,
                        _ => 8,
                    })
                    .ToArray(),
                我方表位置 = 3,
                敌方表位置 = 5,
                当前使用方 = 战场阵营.敌军,
                随机消耗序号 = 408950,
                当前动作 = "4D02F0红门",
                攻击轮次 = 4,
                目标位置 = new 坐标(1, 1),
                概率来源阶段 = 6,
            },
        };
        return 写整数变量(状态, 4081, 整数四零八一);
    }

    private static 游戏状态 建立职业二五五无升级物品状态(只读模组包 模组, int 物品号)
    {
        var 状态 = 建立职业二五五跨两级状态(模组, 物品号, 0);
        var 人物 = 状态.队伍与人物.人物.ToArray();
        人物[0] = 人物[0] with
        {
            经验 = 0,
            加入状态 = 人物加入状态.已加入,
        };
        var 单位 = 状态.战场.单位.ToArray();
        单位[0] = 单位[0] with { 经验 = 0 };
        return 状态 with
        {
            队伍与人物 = 状态.队伍与人物 with
            {
                人物 = 人物,
                当前队伍人物号 = [0],
            },
            战场 = 状态.战场 with { 单位 = 单位 },
        };
    }

    private static 游戏状态 写整数变量(游戏状态 状态, int 编号, int 值) =>
        状态 with
        {
            全局剧情 = 状态.全局剧情 with
            {
                全局兼容状态 = 状态.全局剧情.全局兼容状态
                    .Where(项 => 项.名称 != $"整数变量:{编号}")
                    .Append(new 命名整数状态($"整数变量:{编号}", 值))
                    .ToArray(),
            },
        };

    private static int 读取长期五维(人物运行状态 人物, int 位置) =>
        人物.专属剧情状态.Single(项 => 项.名称 == $"人物属性:{位置}").值;

    private static 随机数状态 捕获随机快照(随机数状态 状态) =>
        状态 with { 当前回合概率表 = 状态.当前回合概率表.ToArray() };

    private static void 断言随机完整不变(随机数状态 预期, 随机数状态 实际)
    {
        Assert.Equal(预期.全局随机状态, 实际.全局随机状态);
        Assert.Equal(预期.当前回合概率表, 实际.当前回合概率表);
        Assert.Equal(预期.我方表位置, 实际.我方表位置);
        Assert.Equal(预期.敌方表位置, 实际.敌方表位置);
        Assert.Equal(预期.当前使用方, 实际.当前使用方);
        Assert.Equal(预期.随机消耗序号, 实际.随机消耗序号);
        Assert.Equal(预期.当前动作, 实际.当前动作);
        Assert.Equal(预期.攻击轮次, 实际.攻击轮次);
        Assert.Equal(预期.目标位置, 实际.目标位置);
        Assert.Equal(预期.概率来源阶段, 实际.概率来源阶段);
    }

    private static (string 文件路径, string 临时目录) 正式写出(
        游戏状态 状态,
        只读模组包 模组,
        string 保存原因)
    {
        var 目录 = 建立测试产物目录("career255-movement-window-r1-");
        var 写出 = 新引擎存档写入器.保存(
            状态,
            模组,
            目录,
            null,
            保存原因,
            "",
            new DateTimeOffset(2026, 8, 11, 18, 0, 0, TimeSpan.Zero),
            Guid.Parse("4d02f000-0000-0000-0000-000000000004"));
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
        var 临时根 = 取得测试产物根();
        if (Directory.Exists(完整目录)
            && string.Equals(Path.GetDirectoryName(完整目录), 临时根, StringComparison.OrdinalIgnoreCase)
            && Path.GetFileName(完整目录).StartsWith(
                "career255-movement-window-r1-",
                StringComparison.Ordinal))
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

    private static 只读模组包 打开真实模组包()
    {
        var 路径 = Environment.GetEnvironmentVariable("E5_TEST_PACKAGE_DIR");
        if (string.IsNullOrWhiteSpace(路径))
        {
            throw new InvalidOperationException("未设置E5_TEST_PACKAGE_DIR，4D02F0正式消费者测试没有执行。");
        }
        return 只读模组包.打开(路径);
    }
}
