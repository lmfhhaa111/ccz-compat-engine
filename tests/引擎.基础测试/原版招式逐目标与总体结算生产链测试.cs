using 引擎.核心.模组;
using 引擎.核心.状态;
using 引擎.数据.模组包;
using 引擎.战斗;
using System.Globalization;

namespace 引擎.基础测试;

public sealed class 原版招式逐目标与总体结算生产链测试
{
    [Fact]
    [Trait("类别", "真实模组")]
    public void 霹雳刀法先按模板顺序绑定随机再按BYTE坐标逐目标写回且总体只提交一次()
    {
        var 模组 = 打开真实模组包();
        var 控制器 = new 第一阶段战斗控制器(模组);
        var 基础 = 第一阶段战斗控制器测试.建立S00首回合状态(模组);
        var 施术者模板 = 基础.战场.单位.First(项 => 战场阵营关系.属于我方(项.阵营));
        var 目标模板 = 基础.战场.单位
            .Where(项 => 项.静态人物号 != 施术者模板.静态人物号)
            .Take(6)
            .ToArray();
        Assert.Equal(6, 目标模板.Length);

        var 施术者 = 施术者模板 with
        {
            坐标 = new 坐标(10, 11),
            等级 = 40,
            HP = 500,
            MP = 200,
            SP = 7,
            经验 = 0,
            可以行动 = true,
            武器号 = 0,
            武器等级 = 1,
            武器经验 = 10,
            辅助号 = -1,
            剧情已学招式号 = [4],
            原版行动状态位 = 0,
            临时状态 = [new 命名整数状态("异常状态位", 0)],
        };
        int[] 异常状态向量 = [1, 2, 4, 16, 1, 2];
        var 模板预结算顺序 = Enumerable.Range(0, 6)
            .Select(位置 => 目标模板[位置] with
            {
                记录号 = 40 + 位置,
                阵营 = 战场阵营.敌军,
                坐标 = new 坐标(10, 10 - 位置),
                等级 = 40,
                职业号 = 0,
                HP = 1,
                MP = 30 + 位置,
                SP = 10 + 位置,
                可以行动 = true,
                防具号 = 60,
                防具等级 = 1,
                防具经验 = 20 + 位置,
                辅助号 = -1,
                原版阵营分类 = 2,
                原版行动状态位 = 0,
                临时状态 = [new 命名整数状态("异常状态位", 异常状态向量[位置])],
            })
            .ToArray();
        // 单位数组顺序、模板0x4224A8顺序、0x425452的BYTE(Y/X)顺序三者故意不同。
        var 单位 = new[]
        {
            模板预结算顺序[2], 施术者, 模板预结算顺序[5],
            模板预结算顺序[0], 模板预结算顺序[3],
            模板预结算顺序[1], 模板预结算顺序[4],
        };
        var 人物 = 基础.队伍与人物.人物.ToArray();
        人物[施术者.静态人物号] = 人物[施术者.静态人物号] with { SP = 7 };
        foreach (var 目标 in 模板预结算顺序)
        {
            人物[目标.静态人物号] = 人物[目标.静态人物号] with { SP = 目标.SP };
        }
        var 概率表 = Enumerable.Range(0, 200).Select(位置 => 位置 % 100 + 1).ToArray();
        int[] 模板顺序概率向量 = [1, 100, 1, 100, 1, 100];
        for (var 位置 = 0; 位置 < 模板顺序概率向量.Length; 位置 += 1)
        {
            概率表[位置] = 模板顺序概率向量[位置];
        }
        var 随机前 = new 随机数状态(
            0x12345678U, 概率表, 0, 17, 战场阵营.我军, 91,
            "霹雳刀法生产链起点", 3, new 坐标(77, 88), 0);
        var 地图 = 第一阶段战场地图.读取(模组, 基础.战场.地图号);
        var 状态 = 基础 with
        {
            队伍与人物 = 基础.队伍与人物 with { 人物 = 人物 },
            战场 = 基础.战场 with
            {
                单位 = 单位,
                当前阵营 = 战场阵营.我军,
                阶段 = "等待玩家行动",
                表现事件 = [],
                原版地图占用表 = 建立正式占用表(地图, 单位),
            },
            随机数 = 随机前,
        };
        var 直接前态 = 深拷贝(状态);
        var 控制器前态 = 深拷贝(状态);
        var 直接结算 = new 第一阶段招式与物品规则(模组, 地图).施放(
            直接前态,
            施术者.记录号,
            4,
            模板预结算顺序[0].记录号);
        Assert.Equal([44, 42, 40], 直接结算.命中目标记录号);
        Assert.Equal([45, 43, 41], 直接结算.未命中目标记录号);
        Assert.Equal(
            [44, 42, 40],
            直接结算.目标伤害.Select(项 => int.Parse(项.名称, CultureInfo.InvariantCulture)));
        Assert.All(直接结算.目标伤害, 项 => Assert.Equal(1, 项.值));
        var 独立预期命中 = new HashSet<int> { 40, 42, 44 };
        var 直接按记录号 = 直接结算.单位.ToDictionary(项 => 项.记录号);
        foreach (var 记录号 in Enumerable.Range(40, 6))
        {
            var 原始位置 = 记录号 - 40;
            var 目标 = 直接按记录号[记录号];
            Assert.Equal(独立预期命中.Contains(记录号) ? 0 : 1, 目标.HP);
            Assert.Equal(30 + 原始位置, 目标.MP);
            Assert.Equal(
                异常状态向量[原始位置],
                目标.临时状态.Single(项 => 项.名称 == "异常状态位").值);
        }
        var 结果 = 控制器.执行玩家动作(
            控制器前态,
            new 玩家战斗动作(
                施术者.记录号,
                施术者.坐标,
                玩家战斗动作类型.招式,
                模板预结算顺序[0].记录号,
                招式号: 4));

        Assert.Equal([40, 41, 42, 43, 44, 45], 模板预结算顺序.Select(项 => 项.记录号));
        Assert.Equal([42, 施术者.记录号, 45, 40, 43, 41, 44], 单位.Select(项 => 项.记录号));
        var BYTE坐标顺序 = 模板预结算顺序
            .OrderBy(项 => unchecked((byte)项.坐标.Y))
            .ThenBy(项 => unchecked((byte)项.坐标.X))
            .Select(项 => 项.记录号)
            .ToArray();
        Assert.Equal(BYTE坐标顺序, 直接结算.目标记录号);

        var 事件顺序 = Assert.Single(结果.战场.表现事件);
        var 目标表现 = new[] { 事件顺序.目标 }.Concat((事件顺序.副目标 ?? []).Select(项 => 项.目标)).ToArray();
        Assert.Equal(直接结算.目标记录号, 目标表现.Select(项 => 项.记录号));
        Assert.Equal([5, 6, 7, 8, 9, 10], 目标表现.Select(项 => 项.坐标.Y));

        var 直接单位 = 直接结算.单位.ToDictionary(项 => 项.记录号);
        var 结算后 = 结果.战场.单位.ToDictionary(项 => 项.记录号);
        foreach (var 记录号 in 直接结算.目标记录号)
        {
            var 预期目标 = 直接单位[记录号];
            var 实际目标 = 结算后[记录号];
            断言完整值相同(预期目标, 实际目标);
            Assert.Equal((预期目标.HP, 预期目标.MP, 预期目标.SP), (实际目标.HP, 实际目标.MP, 实际目标.SP));
            Assert.Equal(预期目标.临时状态, 实际目标.临时状态);
            Assert.Equal((预期目标.防具等级, 预期目标.防具经验), (实际目标.防具等级, 实际目标.防具经验));
            断言完整值相同(
                直接结算.队伍与人物.人物[预期目标.静态人物号],
                结果.队伍与人物.人物[实际目标.静态人物号]);
        }

        var 施术后生产值 = 直接单位[施术者.记录号];
        var 施术后 = 结算后[施术者.记录号];
        var 正式MP消耗 = 模组.DATA.招式[4].MP消耗;
        Assert.Equal(正式MP消耗, 施术者.MP - 施术后生产值.MP);
        Assert.Equal(正式MP消耗 >> 1, 施术后生产值.SP - 施术者.SP);
        Assert.Equal(施术后生产值.MP, 施术后.MP);
        Assert.Equal(施术后生产值.SP, 施术后.SP);
        Assert.Equal((施术后生产值.等级, 施术后生产值.经验), (施术后.等级, 施术后.经验));
        Assert.Equal((施术后生产值.武器等级, 施术后生产值.武器经验), (施术后.武器等级, 施术后.武器经验));
        var 施术后人物 = 结果.队伍与人物.人物[施术者.静态人物号];
        Assert.Equal(施术后.SP, 施术后人物.SP);
        Assert.Equal(施术后.经验, 施术后人物.经验);
        Assert.Equal(施术后.武器经验, 施术后人物.武器.经验);
        Assert.Equal(直接结算.队伍与人物.人物[施术者.静态人物号].SP, 施术后人物.SP);

        断言随机状态十字段相同(直接结算.随机数, 结果.随机数);
        var HP零目标 = 直接结算.单位.Single(项 => 项.记录号 == 44);
        Assert.Equal(0, HP零目标.HP);
        Assert.False(HP零目标.可以行动);
        Assert.False(事件顺序.击倒候选);
        Assert.True((事件顺序.副目标 ?? []).Single(项 => 项.目标.记录号 == 44).击倒候选);
        Assert.Equal(0x06, 结算后[施术者.记录号].原版行动状态位 & 0x06);
        var 动作尾 = Assert.IsType<战场动作收尾状态>(结果.战场.动作收尾);
        Assert.Equal(控制器前态.战场.下一动作生命周期序号, 动作尾.生命周期ID);
    }

    private static 游戏状态 深拷贝(游戏状态 状态) =>
        模组包Json.反序列化<游戏状态>(模组包Json.序列化(状态));

    private static void 断言完整值相同<T>(T 预期, T 实际) =>
        Assert.Equal(模组包Json.序列化(预期), 模组包Json.序列化(实际));

    private static void 断言随机状态十字段相同(随机数状态 预期, 随机数状态 实际)
    {
        Assert.Equal(预期.全局随机状态, 实际.全局随机状态);
        Assert.Equal(200, 实际.当前回合概率表.Length);
        for (var 位置 = 0; 位置 < 200; 位置 += 1) Assert.Equal(预期.当前回合概率表[位置], 实际.当前回合概率表[位置]);
        Assert.Equal(预期.我方表位置, 实际.我方表位置);
        Assert.Equal(预期.敌方表位置, 实际.敌方表位置);
        Assert.Equal(预期.当前使用方, 实际.当前使用方);
        Assert.Equal(预期.随机消耗序号, 实际.随机消耗序号);
        Assert.Equal(预期.当前动作, 实际.当前动作);
        Assert.Equal(预期.攻击轮次, 实际.攻击轮次);
        Assert.Equal(预期.目标位置, 实际.目标位置);
        Assert.Equal(预期.概率来源阶段, 实际.概率来源阶段);
    }

    private static IReadOnlyList<byte> 建立正式占用表(第一阶段战场地图 地图, IReadOnlyList<战场单位状态> 单位)
    {
        var 结果 = 原版战场占用表规则.建立空表();
        foreach (var 当前 in 单位)
        {
            结果 = 原版战场占用表规则.写入(结果, 地图.宽, 地图.高, 当前.坐标, 当前.记录号, 当前.原版活动类型);
        }
        return 结果;
    }

    private static 只读模组包 打开真实模组包()
    {
        var 路径 = Environment.GetEnvironmentVariable("E5_TEST_PACKAGE_DIR");
        if (string.IsNullOrWhiteSpace(路径)) throw new InvalidOperationException("未设置E5_TEST_PACKAGE_DIR，真实模组测试没有执行。");
        return 只读模组包.打开(路径);
    }
}
