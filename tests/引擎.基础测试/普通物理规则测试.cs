using 引擎.核心.模组;
using 引擎.核心.状态;
using 引擎.战斗;

namespace 引擎.基础测试;

public sealed class 普通物理规则测试
{
    [Theory]
    [InlineData(100, 50, 100)]
    [InlineData(50, 50, 90)]
    [InlineData(40, 50, 78)]
    [InlineData(20, 60, 30)]
    public void 普通攻击基础命中曲线分段取整正确(int 攻击, int 防守, int 期望) =>
        Assert.Equal(期望, 第一阶段普通物理规则.计算基础命中率(攻击, 防守));

    [Theory]
    [InlineData(49, 50, 1)]
    [InlineData(50, 50, 2)]
    [InlineData(75, 50, 11)]
    [InlineData(100, 50, 20)]
    [InlineData(125, 50, 60)]
    [InlineData(150, 50, 100)]
    public void 连续攻击与重击共用的概率曲线逐段正确(int 攻击, int 防守, int 期望) =>
        Assert.Equal(
            期望,
            第一阶段普通物理规则.计算连续或重击概率(攻击, 防守));

    [Theory]
    [InlineData(0, 4, 3, 0)]
    [InlineData(0, 4, 5, 10)]
    [InlineData(0, 5, 4, 5)]
    [InlineData(1, 5, 4, 0)]
    [InlineData(1, 3, 4, 10)]
    [InlineData(2, 4, 5, 0)]
    [InlineData(2, 4, 3, 10)]
    [InlineData(3, 3, 4, 0)]
    [InlineData(3, 5, 4, 10)]
    [InlineData(4, 4, 3, 0)]
    [InlineData(255, 4, 5, 5)]
    [InlineData(255, 5, 4, 10)]
    public void 正面零点侧面五点背面十点(
        int 目标朝向,
        int 攻击X,
        int 攻击Y,
        int 期望) =>
        Assert.Equal(
            期望,
            第一阶段普通物理规则.计算方向加成率(
                new 坐标(攻击X, 攻击Y),
                new 坐标(4, 4),
                目标朝向));

    [Fact]
    [Trait("类别", "真实模组")]
    public void 屠龙刀把五项能力统一取装备后的最高值()
    {
        var 模组 = 打开真实模组包();
        Assert.Equal(0x36, 模组.物品[39].类型参数);
        var 规则 = 建立规则(模组);
        var 单位 = 建立单位(100, 0, new 坐标(2, 2)) with { 武器号 = 39 };

        var 五项 = Enum.GetValues<战斗能力>()
            .Select(能力 => 规则.计算有效能力(单位, 能力))
            .ToArray();

        Assert.Single(五项.Distinct());
    }

    [Fact]
    [Trait("类别", "真实模组")]
    public void 一夫当关先取五项最高再加百分之二十且邻接友军会取消()
    {
        var 模组 = 打开真实模组包();
        var 规则 = 建立规则(模组);
        var 单位 = 建立单位(34, 0, new 坐标(2, 2)) with { 武器号 = 39 };
        var 基础五项 = Enum.GetValues<战斗能力>()
            .Select(能力 => 规则.计算有效能力(单位, 能力))
            .ToArray();
        var 单独五项 = Enum.GetValues<战斗能力>()
            .Select(能力 => 规则.计算有效能力(单位, 能力, [单位]))
            .ToArray();
        var 邻接友军 = 建立单位(100, 1, new 坐标(2, 3));
        var 有邻居五项 = Enum.GetValues<战斗能力>()
            .Select(能力 => 规则.计算有效能力(单位, 能力, [单位, 邻接友军]))
            .ToArray();

        Assert.Single(基础五项.Distinct());
        Assert.All(单独五项, 值 => Assert.Equal(基础五项[0] + 基础五项[0] * 20 / 100, 值));
        Assert.Equal(基础五项, 有邻居五项);
    }

    [Fact]
    [Trait("类别", "真实模组")]
    public void 四三CAF2按行动方真实坐标和AI候选坐标分流()
    {
        var 模组 = 打开真实模组包();
        var 规则 = 建立规则(模组);
        var 目标 = 建立单位(100, 0, new 坐标(2, 2)) with { 原版阵营分类 = 0 };
        var 基础 = 规则.计算有效能力(目标, 战斗能力.外功);
        var 非行动环境 = 原版战场能力环境.非行动();
        var 行动环境 = 原版战场能力环境.行动中(目标);
        var 同方相邻来源 = 建立单位(101, 1, new 坐标(2, 3)) with
        {
            职业号 = 77,
            原版阵营分类 = 0,
        };
        var 敌方对角来源 = 建立单位(101, 114, new 坐标(3, 3), 战场阵营.敌军) with
        {
            职业号 = 77,
            原版阵营分类 = 2,
        };
        var 同方距离二来源 = 同方相邻来源 with { 坐标 = new 坐标(2, 4) };

        Assert.Equal(基础, 规则.计算有效能力(
            目标, 战斗能力.外功, [目标, 敌方对角来源], 非行动环境));
        Assert.Equal(基础, 规则.计算有效能力(
            目标, 战斗能力.外功, [目标, 同方相邻来源], 行动环境));
        Assert.Equal(基础 - 基础 * 5 / 100, 规则.计算有效能力(
            目标, 战斗能力.外功, [目标, 敌方对角来源], 行动环境));
        Assert.Equal(基础, 规则.计算有效能力(
            目标, 战斗能力.外功, [目标, 同方距离二来源], 行动环境));
        Assert.Equal(基础 + 基础 * 5 / 100, 规则.计算有效能力(
            目标,
            战斗能力.外功,
            [目标, 同方距离二来源],
            原版战场能力环境.行动中(目标, AI候选坐标: new 坐标(2, 3))));
        Assert.Equal(基础, 规则.计算有效能力(
            目标,
            战斗能力.外功,
            [目标, 同方距离二来源],
            原版战场能力环境.行动中(目标, AI候选坐标: 同方距离二来源.坐标)));
        Assert.Equal(基础, 规则.计算有效能力(
            目标 with { 原版AI分类 = 7 },
            战斗能力.外功,
            [目标, 敌方对角来源],
            行动环境));
    }

    [Theory]
    [InlineData(255, 4, 4)]
    [InlineData(3, 4, 3)]
    [InlineData(259, 4, 3)]
    public void 成长档参数按BYTE读取且FF表示当前职业档(int 参数, int 当前职业档, int 期望) =>
        Assert.Equal(期望, 第一阶段普通物理规则.解析原版成长档参数(参数, 当前职业档));

    [Theory]
    [InlineData(101, 1, 2, 0, 106)]
    [InlineData(101, 1, 3, 0, 106)]
    [InlineData(101, 1, 3, 1, 101)]
    [InlineData(101, 1, 5, 0, 101)]
    [InlineData(101, 1, 0, 0, 101)]
    [InlineData(101, 2, 2, 0, 101)]
    [InlineData(int.MaxValue, 1, 2, 0, -2126008813)]
    public void 只有物理模式一的动态敌方组获得顺序百分之五修正(
        int 数值,
        int 模式,
        int 分类,
        int 互攻开关,
        int 期望) =>
        Assert.Equal(
            期望,
            第一阶段普通物理规则.应用原版物理模式敌方修正(
                数值,
                模式,
                (byte)分类,
                (byte)互攻开关));

    [Theory]
    [InlineData(100, 10, true, true, false, 115)]
    [InlineData(100, 10, true, true, true, 15)]
    [InlineData(101, 5, true, true, true, 10)]
    [InlineData(101, 10, false, true, true, 5)]
    [InlineData(101, 10, true, false, true, 10)]
    [InlineData(int.MaxValue, 10, true, true, false, -2080911657)]
    public void 四零八DB1末参数可只返回按DWORD回绕的累计增量(
        int 数值,
        int 方向率,
        bool 启用方向,
        bool 启用动态阵营,
        bool 只返回增量,
        int 期望) =>
        Assert.Equal(
            期望,
            第一阶段普通物理规则.应用原版四零八DB1数值修正(
                数值,
                方向率,
                启用方向,
                启用动态阵营,
                只返回增量));

    [Theory]
    [InlineData(2, true, 9, 8)]
    [InlineData(7, true, 2, 3)]
    [InlineData(2, false, 2, 3)]
    public void 活动类型七或FFFF候选使用攻击者实际坐标(
        int 活动类型,
        bool 有候选坐标,
        int 期望X,
        int 期望Y)
    {
        var 攻击者 = 建立单位(100, 0, new 坐标(2, 3)) with
        {
            原版活动类型 = (byte)活动类型,
        };

        var 结果 = 第一阶段普通物理规则.选择原版物理方向参考坐标(
            攻击者,
            有候选坐标 ? new 坐标(9, 8) : null);

        Assert.Equal(new 坐标(期望X, 期望Y), 结果);
    }

    [Fact]
    [Trait("类别", "真实模组")]
    public void 空人物槽直接返回零且完全不消费随机数()
    {
        var 模组 = 打开真实模组包();
        var 规则 = 建立规则(模组);
        var 攻击者 = 建立单位(100, 0, new 坐标(1, 1));
        var 空目标 = 建立单位(byte.MaxValue, 1, new 坐标(1, 2));
        var 随机 = 建立随机数();
        var 之前 = 随机.导出();

        var 结果 = 规则.计算(攻击者, 空目标, 随机);
        var 之后 = 随机.导出();

        Assert.False(结果.命中);
        Assert.Equal(0, 结果.最终伤害);
        Assert.Equal(之前.全局随机状态, 之后.全局随机状态);
        Assert.Equal(之前.我方表位置, 之后.我方表位置);
        Assert.Equal(之前.敌方表位置, 之后.敌方表位置);
        Assert.Equal(之前.随机消耗序号, 之后.随机消耗序号);
    }

    [Fact]
    [Trait("类别", "真实模组")]
    public void 必中装备消费一次命中表和一次伤害波动随机数()
    {
        var 模组 = 打开真实模组包();
        Assert.Equal(0x31, 模组.物品[33].类型参数);
        var 规则 = 建立规则(模组);
        var 攻击者 = 建立单位(100, 0, new 坐标(1, 1)) with { 武器号 = 33 };
        var 目标 = 建立单位(101, 1, new 坐标(1, 2), 战场阵营.敌军);
        var 随机 = 建立随机数(100);

        var 结果 = 规则.计算(攻击者, 目标, 随机);
        var 之后 = 随机.导出();

        Assert.True(结果.命中);
        Assert.Equal(100, 结果.命中率);
        Assert.Equal(1, 之后.我方表位置);
        Assert.Equal(1, 之后.随机消耗序号);
    }

    [Fact]
    [Trait("类别", "真实模组")]
    public void 远程免疫仍消费命中表但不会消费伤害波动随机数()
    {
        var 模组 = 打开真实模组包();
        Assert.Equal(0x40, 模组.物品[69].类型参数);
        var 规则 = 建立规则(模组);
        var 远程攻击者 = 建立单位(100, 0, new 坐标(1, 1)) with { 职业号 = 39 };
        var 免疫目标 = 建立单位(101, 1, new 坐标(1, 2), 战场阵营.敌军) with { 防具号 = 69 };
        var 随机 = 建立随机数(1);

        var 结果 = 规则.计算(远程攻击者, 免疫目标, 随机);
        var 之后 = 随机.导出();

        Assert.False(结果.命中);
        Assert.Equal(0, 结果.命中率);
        Assert.Equal(0, 结果.最终伤害);
        Assert.Equal(1, 之后.我方表位置);
        Assert.Equal(0, 之后.随机消耗序号);
    }

    [Theory]
    [InlineData(7, 12)]
    [InlineData(9, 11)]
    [InlineData(10, 11)]
    [InlineData(13, 12)]
    public void 黑玫瑰对特殊地形使用原版强制发挥值(int 地形号, int 期望)
    {
        var 模组 = 打开真实模组包();
        Assert.Equal(0x2A, 模组.物品[152].类型);
        var 规则 = 建立规则(模组, (byte)地形号);
        var 单位 = 建立单位(100, 0, new 坐标(0, 0)) with { 辅助号 = 152 };

        Assert.Equal(期望, 规则.取得当前地形发挥(单位));
    }

    [Fact]
    [Trait("类别", "真实模组")]
    public void 四三F七C三的越界移动索引为FF时不触发黑玫瑰特殊地形改写()
    {
        var 模组 = 打开真实模组包();
        var 规则 = 建立规则(模组, 7);
        var 单位 = 建立单位(100, 0, new 坐标(0, 0)) with { 辅助号 = 152 };
        var 原始发挥 = 模组.DATA.职业地形[0].三十种地形表现[7];

        // 当前DATA职业系0的记录+30+5是0xFF。原版把参数5当移动消耗
        // 索引读取，因此不会把地形7强制改成12，只执行最后的最低10。
        Assert.Equal(0xFF, 模组.DATA.职业地形[0].原始记录[35]);
        Assert.Equal(
            Math.Max(10, (int)原始发挥),
            规则.取得指定地形发挥(单位, 5));
        Assert.NotEqual(12, 规则.取得指定地形发挥(单位, 5));
    }

    [Fact]
    [Trait("类别", "真实模组")]
    public void 四三F七C三在四零八七非零时直接返回十分发挥()
    {
        var 模组 = 打开真实模组包();
        var 规则 = 建立规则(模组, 7);
        var 单位 = 建立单位(100, 0, new 坐标(0, 0)) with { 辅助号 = 152 };

        Assert.Equal(10, 规则.取得指定地形发挥(单位, 0xA0, 原版规则模式4087: 1));
    }

    [Fact]
    [Trait("类别", "真实模组")]
    public void 攻击增伤三十五号效果只读取武器槽()
    {
        var 模组 = 打开真实模组包();
        Assert.Equal(0x35, 模组.物品[37].类型参数);
        var 规则 = 建立规则(模组);
        var 攻击者 = 建立单位(100, 0, new 坐标(1, 1));
        var 目标 = 建立单位(101, 1, new 坐标(1, 2), 战场阵营.敌军);
        var 基础 = 规则.预览确定性伤害(攻击者, 目标);
        var 放武器槽 = 规则.预览确定性伤害(攻击者 with { 武器号 = 37 }, 目标);
        var 放防具槽 = 规则.预览确定性伤害(攻击者 with { 防具号 = 37 }, 目标);
        var 放辅助槽 = 规则.预览确定性伤害(攻击者 with { 辅助号 = 37 }, 目标);
        var 武器和防具都有 = 规则.预览确定性伤害(
            攻击者 with { 武器号 = 37, 防具号 = 37 },
            目标);

        Assert.True(放武器槽 > 基础);
        Assert.Equal(基础, 放防具槽);
        Assert.Equal(基础, 放辅助槽);
        Assert.Equal(放武器槽, 武器和防具都有);
    }

    [Theory]
    [InlineData(250, 10, 2, 255)]
    [InlineData(250, 10, 258, 255)]
    [InlineData(250, 10, 256, 250)]
    [InlineData(25, 255, 99, 25)]
    public void 装备等级按BYTE读取且能力逐级饱和到二百五十五(
        int 初始,
        int 成长,
        int 等级,
        int 期望) =>
        Assert.Equal(
            期望,
            第一阶段普通物理规则.计算原版装备基础能力(
                初始,
                成长 == byte.MaxValue ? 0 : 成长,
                等级));

    [Fact]
    public void 主目标未命中也必须消费重击概率而绝技直接重击不消费()
    {
        var 未命中后的重击随机 = 建立随机数(100);
        var 重击 = 第一阶段普通物理规则.判定原版主目标重击(
            目标当前HP: 100,
            绝技直接重击: false,
            跳过概率判定: false,
            重击率: 1,
            随机: 未命中后的重击随机);

        Assert.False(重击);
        Assert.Equal(1, 未命中后的重击随机.导出().我方表位置);

        var 百分百随机 = 建立随机数(100);
        Assert.True(第一阶段普通物理规则.判定原版主目标重击(
            目标当前HP: 100,
            绝技直接重击: false,
            跳过概率判定: false,
            重击率: 100,
            随机: 百分百随机));
        Assert.Equal(1, 百分百随机.导出().我方表位置);

        var 强制随机 = 建立随机数(100);
        Assert.True(第一阶段普通物理规则.判定原版主目标重击(
            目标当前HP: 100,
            绝技直接重击: true,
            跳过概率判定: false,
            重击率: 1,
            随机: 强制随机));
        Assert.Equal(0, 强制随机.导出().我方表位置);
    }

    [Fact]
    public void 已倒下目标和明确跳过分支都不消费重击概率()
    {
        var 已倒下随机 = 建立随机数();
        Assert.False(第一阶段普通物理规则.判定原版主目标重击(
            目标当前HP: 0,
            绝技直接重击: false,
            跳过概率判定: false,
            重击率: 100,
            随机: 已倒下随机));
        Assert.Equal(0, 已倒下随机.导出().我方表位置);

        var 跳过随机 = 建立随机数();
        Assert.False(第一阶段普通物理规则.判定原版主目标重击(
            目标当前HP: 100,
            绝技直接重击: false,
            跳过概率判定: true,
            重击率: 100,
            随机: 跳过随机));
        Assert.Equal(0, 跳过随机.导出().我方表位置);
    }

    [Fact]
    [Trait("类别", "真实模组")]
    public void 零参数玄铁剑和无极宝甲按效果存在返回百分百开关()
    {
        var 模组 = 打开真实模组包();
        var 效果 = new 当前版本特殊效果规则(模组);
        var 攻击者 = 建立单位(100, 0, new 坐标(1, 1)) with
        {
            武器号 = 33,
            武器等级 = 1,
        };
        var 目标 = 建立单位(101, 1, new 坐标(1, 2), 战场阵营.敌军) with
        {
            防具号 = 70,
            防具等级 = 1,
        };

        Assert.Equal(0, 效果.取得装备效果值(攻击者, 0x31));
        Assert.Equal(100, 效果.取得装备效果值(攻击者, 0x31, 1, 1));
        Assert.Equal(0, 效果.取得装备效果值(目标, 0x41));
        Assert.Equal(100, 效果.取得装备效果值(目标, 0x41, 1, 1));
    }

    [Fact]
    [Trait("类别", "真实模组")]
    public void 冲锋只读取共享BYTE并忽略人物旧移动字段()
    {
        var 模组 = 打开真实模组包();
        var 规则 = 建立规则(模组);
        var 攻击者 = 建立单位(2, 0, new 坐标(1, 1)) with
        {
            武器号 = 37,
        };
        var 带错误旧字段 = 攻击者 with
        {
            临时状态 = [..攻击者.临时状态, new 命名整数状态("本次移动格数", 9)],
        };
        var 目标 = 建立单位(101, 1, new 坐标(1, 2), 战场阵营.敌军);

        var 无移动 = 规则.预览确定性伤害(
            攻击者,
            目标,
            上下文: 普通物理上下文.预览普通());
        var 旧字段不生效 = 规则.预览确定性伤害(
            带错误旧字段,
            目标,
            上下文: 普通物理上下文.预览普通());
        var 共享三格 = 规则.预览确定性伤害(
            攻击者,
            目标,
            上下文: 普通物理上下文.预览普通(攻击前移动格数: 3));

        Assert.Equal(5, new 当前版本特殊效果规则(模组)
            .取得合并效果值(攻击者, 25, 0x5F));
        Assert.Equal(无移动, 旧字段不生效);
        Assert.True(共享三格 > 无移动);
    }

    private static 第一阶段普通物理规则 建立规则(只读模组包 模组, byte 地形号 = 0) =>
        new(
            模组,
            new 第一阶段战场地图(
                5,
                5,
                Enumerable.Repeat(地形号, 25).ToArray()));

    private static 战场单位状态 建立单位(
        int 静态人物号,
        int 记录号,
        坐标 坐标,
        战场阵营 阵营 = 战场阵营.我军) =>
        new(
            记录号,
            静态人物号,
            阵营,
            坐标,
            朝向: 0,
            在场: true,
            HP: 1000,
            MP: 100,
            可以行动: true,
            职业号: 0,
            等级: 10,
            武器号: -1,
            防具号: -1,
            辅助号: -1,
            AI方针: "1",
            AI目标记录号: null,
            AI目标坐标: null,
            累计受击次数: 0,
            SP: 0,
            经验: 0,
            临时状态:
            [
                new 命名整数状态("长期能力:0", 100),
                new 命名整数状态("长期能力:1", 80),
                new 命名整数状态("长期能力:2", 60),
                new 命名整数状态("长期能力:3", 40),
                new 命名整数状态("长期能力:4", 20),
            ]);

    private static 兼容随机数 建立随机数(int 首项 = 50) =>
        new(new 随机数状态(
            全局随机状态: 1,
            当前回合概率表: Enumerable.Repeat(首项, 200).ToArray(),
            我方表位置: 0,
            敌方表位置: 0,
            当前使用方: 战场阵营.我军,
            随机消耗序号: 0,
            当前动作: null,
            攻击轮次: 0,
            目标位置: null,
            概率来源阶段: 0));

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
