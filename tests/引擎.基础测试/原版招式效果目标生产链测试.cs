using 引擎.核心.模组;
using 引擎.核心.状态;
using 引擎.战斗;
using 引擎.数据.模组包;

namespace 引擎.基础测试;

/// <summary>
/// 只通过正式招式预览核对当前真实MOD实际出现的效果模板0/1/2/4/5，并核对
/// 霹雳刀法的正式施放与玩家动作生产链。测试不证明其余效果模板、平行权重、
/// 0x436511或0x45533D，也不得自行调用目标展开辅助规则。
/// </summary>
public sealed class 原版招式效果目标生产链测试
{
    [Theory]
    [InlineData(20, 0)]
    [InlineData(3, 1)]
    [InlineData(26, 2)]
    [InlineData(2, 4)]
    [InlineData(4, 5)]
    [Trait("类别", "真实模组")]
    public void 当前真实模组五类效果模板由正式预览按原版写格顺序生产(int 招式号, int 效果模板)
    {
        var 模组 = 打开真实模组包();
        Assert.Equal(效果模板, 模组.DATA.招式[招式号].效果范围模板号);
        var 地图 = 第一阶段战场地图.读取(模组, 0);
        var 规则 = new 第一阶段招式与物品规则(模组, 地图);
        var 基础 = 第一阶段战斗控制器测试.建立S00首回合状态(模组);
        var 施法者 = 基础.战场.单位.First(项 => 战场阵营关系.属于我方(项.阵营)) with
        {
            坐标 = new 坐标(10, 10),
            HP = 5000,
            MP = 5000,
            等级 = 99,
            在场 = true,
            隐藏 = false,
            原版活动类型 = 2,
            剧情已学招式号 = [招式号],
        };
        var 目标同方 = 规则.招式目标同阵营(招式号);
        var 目标阵营 = 目标同方
            ? 施法者.阵营
            : 基础.战场.单位.First(项 => 战场阵营关系.属于敌方(项.阵营)).阵营;
        var 原始目标 = 基础.战场.单位
            .Where(项 => 项.记录号 != 施法者.记录号)
            .Take(9)
            .ToArray();
        Assert.Equal(9, 原始目标.Length);

        var 目标坐标 = 取得完整目标格(效果模板);
        var 目标 = 目标坐标
            .Select((坐标, 位置) => 原始目标[位置] with
            {
                阵营 = 目标阵营,
                坐标 = 坐标,
                HP = 5000,
                MP = 5000,
                在场 = true,
                隐藏 = false,
                原版活动类型 = 2,
            })
            .ToArray();
        var 单位 = new[] { 施法者 }
            // 故意逆转单位数组，防止按数组顺序冒充原版写格顺序。
            .Concat(目标.Reverse())
            .ToArray();

        var 实际 = 规则.预览招式目标记录号(
            基础,
            单位,
            施法者,
            招式号,
            目标[0]);

        Assert.Equal(目标.Select(项 => 项.记录号), 实际);
    }

    [Fact]
    [Trait("类别", "真实模组")]
    public void 霹雳刀法由正式施放和玩家动作共同消费同一条五格延伸目标链()
    {
        const int 招式号 = 4;
        var 模组 = 打开真实模组包();
        Assert.Equal(5, 模组.DATA.招式[招式号].效果范围模板号);
        var 地图 = 第一阶段战场地图.读取(模组, 0);
        var 规则 = new 第一阶段招式与物品规则(模组, 地图);
        var 控制器 = new 第一阶段战斗控制器(模组);
        var 基础 = 第一阶段战斗控制器测试.建立S00首回合状态(模组);
        var 原单位 = 基础.战场.单位.ToArray();
        var 施法位置 = Array.FindIndex(原单位, 项 => 战场阵营关系.属于我方(项.阵营));
        var 敌方位置 = Enumerable.Range(0, 原单位.Length)
            .Where(位置 => 战场阵营关系.属于敌方(原单位[位置].阵营))
            .Take(8)
            .ToArray();
        Assert.Equal(8, 敌方位置.Length);

        var 单位 = 原单位
            .Select(项 => 项 with { 在场 = false, 原版活动类型 = 0 })
            .ToArray();
        单位[施法位置] = 原单位[施法位置] with
        {
            坐标 = new 坐标(10, 10),
            HP = 5000,
            MP = 5000,
            等级 = 99,
            可以行动 = true,
            在场 = true,
            隐藏 = false,
            原版活动类型 = 2,
            剧情已学招式号 = [招式号],
        };

        var 作用格 = 取得完整目标格(5);
        for (var i = 0; i < 作用格.Count; i += 1)
        {
            var 位置 = 敌方位置[i];
            单位[位置] = 原单位[位置] with
            {
                坐标 = 作用格[i],
                HP = 5000,
                MP = 5000,
                在场 = true,
                隐藏 = false,
                原版活动类型 = 2,
            };
        }

        // 前一格和延伸上限之外各放一名合法敌军，证明正式生产者没有扩错方向或多走一步。
        var 反向位置 = 敌方位置[6];
        var 越界位置 = 敌方位置[7];
        单位[反向位置] = 原单位[反向位置] with
        {
            坐标 = new 坐标(10, 9),
            HP = 5000,
            MP = 5000,
            在场 = true,
            隐藏 = false,
            原版活动类型 = 2,
        };
        单位[越界位置] = 原单位[越界位置] with
        {
            坐标 = new 坐标(10, 2),
            HP = 5000,
            MP = 5000,
            在场 = true,
            隐藏 = false,
            原版活动类型 = 2,
        };

        var 状态 = 基础 with
        {
            战场 = 基础.战场 with
            {
                单位 = 单位,
                当前阵营 = 战场阵营.我军,
                原版地图占用表 = 建立正式占用表(地图, 单位),
                表现事件 = [],
            },
        };
        var 施法者 = 单位[施法位置];
        var 首目标 = 单位[敌方位置[0]];
        var 预期记录号 = 敌方位置.Take(6).Select(位置 => 单位[位置].记录号).ToArray();

        var 直接结算 = 规则.施放(状态, 施法者.记录号, 招式号, 首目标.记录号);
        Assert.Equal(预期记录号.Order(), 直接结算.目标记录号.Order());
        Assert.DoesNotContain(单位[反向位置].记录号, 直接结算.目标记录号);
        Assert.DoesNotContain(单位[越界位置].记录号, 直接结算.目标记录号);

        var 玩家结果 = 控制器.执行玩家动作(
            状态,
            new 玩家战斗动作(
                施法者.记录号,
                施法者.坐标,
                玩家战斗动作类型.招式,
                首目标.记录号,
                招式号));
        var 表现 = Assert.Single(玩家结果.战场.表现事件);
        Assert.Equal(战斗表现事件类型.招式, 表现.类型);
        var 表现记录号 = new[] { 表现.目标.记录号 }
            .Concat((表现.副目标 ?? []).Select(项 => 项.目标.记录号))
            .ToArray();
        Assert.Equal(预期记录号.Order(), 表现记录号.Order());
        Assert.DoesNotContain(单位[反向位置].记录号, 表现记录号);
        Assert.DoesNotContain(单位[越界位置].记录号, 表现记录号);
    }

    private static IReadOnlyList<坐标> 取得完整目标格(int 效果模板) => 效果模板 switch
    {
        0 => [new 坐标(10, 8)],
        1 =>
        [
            new 坐标(10, 8),
            new 坐标(10, 7),
            new 坐标(11, 8),
            new 坐标(10, 9),
            new 坐标(9, 8),
        ],
        2 =>
        [
            new 坐标(10, 8),
            new 坐标(10, 7),
            new 坐标(11, 8),
            new 坐标(10, 9),
            new 坐标(9, 8),
            new 坐标(11, 7),
            new 坐标(11, 9),
            new 坐标(9, 9),
            new 坐标(9, 7),
        ],
        4 => [new 坐标(10, 8), new 坐标(10, 7)],
        5 =>
        [
            new 坐标(10, 8),
            new 坐标(10, 7),
            new 坐标(10, 6),
            new 坐标(10, 5),
            new 坐标(10, 4),
            new 坐标(10, 3),
        ],
        _ => throw new ArgumentOutOfRangeException(nameof(效果模板)),
    };

    private static IReadOnlyList<byte> 建立正式占用表(
        第一阶段战场地图 地图,
        IReadOnlyList<战场单位状态> 单位)
    {
        var 结果 = 原版战场占用表规则.建立空表();
        foreach (var 当前 in 单位.Where(项 => 项.原版活动类型 != 0))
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
