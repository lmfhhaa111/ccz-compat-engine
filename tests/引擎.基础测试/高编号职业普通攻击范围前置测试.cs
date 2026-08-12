using 引擎.核心.模组;
using 引擎.核心.状态;
using 引擎.数据.模组包;
using 引擎.战斗;

namespace 引擎.基础测试;

public sealed class 高编号职业普通攻击范围前置测试
{
    [Theory]
    [InlineData(80)]
    [InlineData(127)]
    [InlineData(128)]
    [Trait("类别", "真实模组")]
    public void 高职业A组整数范围消费者按运行窗口识别Hitarea目标(int 职业号) =>
        断言整数职业范围消费者(职业号);

    [Theory]
    [InlineData(149)]
    [InlineData(255)]
    [Trait("类别", "真实模组")]
    public void 高职业B组整数范围消费者按运行窗口识别Hitarea目标(int 职业号) =>
        断言整数职业范围消费者(职业号);

    [Theory]
    [InlineData(79)]
    [InlineData(148)]
    [Trait("类别", "真实模组")]
    public void 低职业对照与非法模板组整数范围消费者保持既有语义(int 职业号) =>
        断言整数职业范围消费者(职业号);

    private static void 断言整数职业范围消费者(int 职业号)
    {
        var 模组 = 打开真实模组包();
        var 状态 = 第一阶段战斗控制器测试.建立S00首回合状态(模组);
        var 攻击点 = new 坐标(20, 20);
        var 运行模板 = 原版重复职业进阶与装备复核规则
            .读取运行时职业(模组, 职业号).攻击范围模板号;
        var Hitarea = new 第一阶段攻击范围模板(模组);
        var 目标偏移 = 运行模板 == 6
            ? 第一阶段攻击范围模板.取得原生写格偏移(6)[0]
            : Hitarea.取得偏移(运行模板 == 255 ? 6 : 运行模板)
                .Concat(Hitarea.取得偏移(6))
                .Distinct()
                .First(偏移 => 偏移 != new 坐标(0, 0)
                    && (运行模板 == 255
                        || Hitarea.包含(运行模板, 攻击点, new 坐标(
                            攻击点.X + 偏移.X,
                            攻击点.Y + 偏移.Y))
                        != Hitarea.包含(6, 攻击点, new 坐标(
                            攻击点.X + 偏移.X,
                            攻击点.Y + 偏移.Y))));
        var 目标点 = new 坐标(攻击点.X + 目标偏移.X, 攻击点.Y + 目标偏移.Y);
        var 输入Json = 模组包Json.序列化(状态);
        var 随机前 = 状态.随机数;
        var AI = new 第一阶段敌方行动选择(
            模组,
            第一阶段战场地图.读取(模组, 状态.战场.地图号));

        try
        {
            if (运行模板 == 255)
            {
                Assert.Throws<InvalidDataException>(
                    () => AI.在普通攻击范围(职业号, 攻击点, 目标点));
            }
            else
            {
                Assert.Equal(
                    Hitarea.包含(运行模板, 攻击点, 目标点),
                    AI.在普通攻击范围(职业号, 攻击点, 目标点));
            }
        }
        finally
        {
            Assert.Equal(输入Json, 模组包Json.序列化(状态));
            Assert.Equal(随机前.全局随机状态, 状态.随机数.全局随机状态);
            Assert.Equal(随机前.我方表位置, 状态.随机数.我方表位置);
            Assert.Equal(随机前.敌方表位置, 状态.随机数.敌方表位置);
            Assert.Equal(随机前.当前使用方, 状态.随机数.当前使用方);
            Assert.Equal(随机前.随机消耗序号, 状态.随机数.随机消耗序号);
            Assert.Equal(随机前.当前动作, 状态.随机数.当前动作);
            Assert.Equal(随机前.攻击轮次, 状态.随机数.攻击轮次);
            Assert.Equal(随机前.目标位置, 状态.随机数.目标位置);
            Assert.Equal(随机前.概率来源阶段, 状态.随机数.概率来源阶段);
            Assert.Equal(随机前.当前回合概率表, 状态.随机数.当前回合概率表);
        }
    }

    [Fact]
    [Trait("类别", "真实模组")]
    public void 职业二五五无范围装备经正式玩家入口读取运行窗口普通攻击范围()
    {
        var 模组 = 打开真实模组包();
        var 基础 = 第一阶段战斗控制器测试.建立S00首回合状态(模组);
        var 地图 = 第一阶段战场地图.读取(模组, 基础.战场.地图号);
        var 运行职业 = 原版重复职业进阶与装备复核规则.读取运行时职业(模组, 255);
        var 目标偏移 = Assert.Single(
            第一阶段攻击范围模板.取得原生写格偏移(运行职业.攻击范围模板号)
                .Take(1));
        var 攻击点 = new 坐标(地图.宽 / 2, 地图.高 / 2);
        var 目标点 = new 坐标(攻击点.X + 目标偏移.X, 攻击点.Y + 目标偏移.Y);
        var 行动者 = 基础.战场.单位
            .First(项 => 战场阵营关系.属于我方(项.阵营)) with
        {
            职业号 = 255,
            坐标 = 攻击点,
            武器号 = -1,
            防具号 = -1,
            辅助号 = -1,
            可以行动 = true,
            临时状态 = [new 命名整数状态("异常状态位", 0x02)],
        };
        var 目标 = 基础.战场.单位
            .First(项 => 战场阵营关系.属于敌方(项.阵营)) with
        {
            坐标 = 目标点,
            在场 = true,
            HP = Math.Max(1, 基础.战场.单位
                .First(项 => 战场阵营关系.属于敌方(项.阵营)).HP),
        };
        var 单位 = new[] { 行动者, 目标 };
        var 状态 = 基础 with
        {
            战场 = 基础.战场 with
            {
                单位 = 单位,
                当前阵营 = 战场阵营.我军,
                原版地图占用表 = 建立正式占用表(地图, 单位),
                战场回合阶段S = null,
            },
        };
        var 输入Json = 模组包Json.序列化(状态);
        var 随机前 = 状态.随机数;
        var 特殊效果 = new 当前版本特殊效果规则(模组);

        Assert.Equal(35, 运行职业.原始记录.Length);
        Assert.Equal(运行职业.原始记录[1], 运行职业.攻击范围模板号);
        Assert.Equal(0, 运行职业.攻击范围模板号);
        Assert.Equal(0, 特殊效果.取得装备效果值(行动者, 0x32));
        Assert.Equal(0, 特殊效果.取得装备效果值(行动者, 0x6D));
        Assert.Equal(0, 特殊效果.取得装备效果值(行动者, 0x48));

        IReadOnlyList<玩家战斗动作> 动作;
        try
        {
            动作 = new 第一阶段战斗控制器(模组).取得全部合法玩家动作(状态);
        }
        finally
        {
            Assert.Equal(输入Json, 模组包Json.序列化(状态));
            Assert.Equal(随机前.全局随机状态, 状态.随机数.全局随机状态);
            Assert.Equal(随机前.我方表位置, 状态.随机数.我方表位置);
            Assert.Equal(随机前.敌方表位置, 状态.随机数.敌方表位置);
            Assert.Equal(随机前.当前使用方, 状态.随机数.当前使用方);
            Assert.Equal(随机前.随机消耗序号, 状态.随机数.随机消耗序号);
            Assert.Equal(随机前.当前动作, 状态.随机数.当前动作);
            Assert.Equal(随机前.攻击轮次, 状态.随机数.攻击轮次);
            Assert.Equal(随机前.目标位置, 状态.随机数.目标位置);
            Assert.Equal(随机前.概率来源阶段, 状态.随机数.概率来源阶段);
            Assert.Equal(随机前.当前回合概率表, 状态.随机数.当前回合概率表);
        }

        var 普通攻击 = Assert.Single(动作, 项 => 项.类型 == 玩家战斗动作类型.普通攻击);
        Assert.Equal(行动者.记录号, 普通攻击.行动者记录号);
        Assert.Equal(攻击点, 普通攻击.落点);
        Assert.Equal(目标.记录号, 普通攻击.目标记录号);
    }

    private static IReadOnlyList<byte> 建立正式占用表(
        第一阶段战场地图 地图,
        IReadOnlyList<战场单位状态> 单位)
    {
        IReadOnlyList<byte> 结果 = 原版战场占用表规则.建立空表();
        foreach (var 当前 in 单位)
        {
            结果 = 原版战场占用表规则.写入(
                结果,
                地图.宽,
                地图.高,
                当前.坐标,
                当前.记录号,
                当前.原版活动类型);
        }
        return 结果;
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
