using 引擎.核心.模组;
using 引擎.核心.存档;
using 引擎.核心.状态;
using 引擎.剧本;
using 引擎.战斗;
using 引擎.表现.MonoGame;
using 引擎.数据.当前版本;
using 引擎.数据.模组包;

namespace 引擎.基础测试;

public sealed class 第一阶段战斗控制器测试
{
    private const string 唯一产物祖先 = "D:/BL/个人工具/曹操_新金庸/TTTTTTTTTT";
    [Fact]
    [Trait("类别", "真实模组")]
    public void 四三B一七二控制器直接消费FF预算权威路径到X四()
    {
        var 模组 = 打开真实模组包() ?? throw new InvalidOperationException();
        var 基础 = 建立S00首回合状态(模组);
        var 原行动者 = 基础.战场.单位.First(项 => 战场阵营关系.属于敌方(项.阵营));
        var 行动者 = 原行动者 with
        {
            坐标 = new 坐标(0, 0),
            职业号 = 3,
            武器号 = -1,
            防具号 = -1,
            辅助号 = -1,
            HP = 999,
            MP = 0,
            SP = 0,
            可以行动 = true,
            AI方针 = "原脚本方针3",
            AI目标记录号 = null,
            AI目标坐标 = new 坐标(4, 0),
            原版行动状态位 = 0x80,
            原版行动序号 = 0,
            原版阵营分类 = 2,
            临时状态 = [new 命名整数状态("能力档:5", 2)],
        };
        var 移动规则 = new 第一阶段移动规则(模组);
        Assert.Equal(2, 移动规则.取得最终移动力(行动者));
        var 一点地形 = Enumerable.Range(0, 移动规则.取得地形移动消耗(行动者).Count)
            .First(编号 => 移动规则.取得地形移动消耗(行动者)[编号] == 1);
        var 地图 = new 第一阶段战场地图(5, 1, Enumerable.Repeat((byte)一点地形, 5).ToArray());
        var 占用表 = 原版战场占用表规则.写入(
            原版战场占用表规则.建立空表(),
            地图.宽,
            地图.高,
            行动者.坐标,
            行动者.记录号,
            行动者.原版活动类型);
        var 初始随机 = 基础.随机数 with
        {
            当前使用方 = 战场阵营.敌军,
            概率来源阶段 = 1,
            当前回合概率表 = Enumerable.Range(0, 200).Select(项 => 项 % 101).ToArray(),
            敌方表位置 = 7,
            随机消耗序号 = 19,
            当前动作 = "B172端到端红门",
            攻击轮次 = 3,
            目标位置 = new 坐标(9, 0),
        };
        var 状态 = 基础 with
        {
            战场 = 基础.战场 with
            {
                单位 = [行动者],
                原版地图占用表 = 占用表,
                原版战场格触发 = [],
                当前阵营 = 战场阵营.敌军,
                阶段 = "等待敌军逐人行动",
                原版回合阶段 = 2,
                总循环继续点 = 战场总循环继续点.Phase2自动调度,
                敌方行动调度 = new 敌方行动调度状态(
                    true,
                    0,
                    false,
                    0,
                    原版自动记录区规则.普通敌方自动区参数),
                当前移动路径 = [],
            },
            随机数 = 初始随机,
        };
        var 普通选择器 = new 第一阶段敌方行动选择(模组, 地图);
        var 普通图 = 普通选择器.取得当前移动图(状态, 行动者);
        Assert.Equal(3, 普通图.到达代价.Count);
        Assert.False(普通图.到达代价.ContainsKey(new 坐标(3, 0)));
        Assert.False(普通图.到达代价.ContainsKey(new 坐标(4, 0)));
        var 普通恢复 = 普通选择器.恢复实际移动路径(状态, 行动者, new 坐标(4, 0));
        Assert.False(
            普通恢复.成功,
            $"成功={普通恢复.成功}，卡点={普通恢复.卡点}，"
            + $"正向路径={string.Join("->", 普通恢复.正向坐标路径)}，"
            + $"原版报告步数字节={普通恢复.原版报告步数字节}。");
        var 战斗 = new 第一阶段战斗控制器(模组);
        typeof(第一阶段战斗控制器)
            .GetField("当前地图", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)!
            .SetValue(战斗, 地图);
        typeof(第一阶段战斗控制器)
            .GetField("敌方行动选择", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)!
            .SetValue(战斗, 普通选择器);
        var 初始生命周期序号 = 状态.战场.下一动作生命周期序号;

        var 结果 = 战斗.执行下一名敌方行动(状态);

        var 行动后 = Assert.Single(结果.战场.单位);
        Assert.Equal(new 坐标(4, 0), 行动后.坐标);
        Assert.Equal(999, 行动后.HP);
        Assert.Equal((byte)4, 结果.战场.原版攻击前移动格数);
        Assert.Empty(结果.战场.表现事件);
        Assert.Equal(原版战场占用表规则.空记录, 原版战场占用表规则.读取(
            结果.战场.原版地图占用表, 5, 1, new 坐标(0, 0)));
        Assert.Equal(行动者.记录号, 原版战场占用表规则.读取(
            结果.战场.原版地图占用表, 5, 1, new 坐标(4, 0)));
        Assert.NotNull(结果.战场.动作收尾);
        Assert.Equal(初始生命周期序号, 结果.战场.动作收尾!.生命周期ID);
        Assert.Equal(初始生命周期序号 + 1, 结果.战场.下一动作生命周期序号);
        Assert.Equal(初始随机.全局随机状态, 结果.随机数.全局随机状态);
        Assert.Equal(初始随机.我方表位置, 结果.随机数.我方表位置);
        Assert.Equal(初始随机.敌方表位置, 结果.随机数.敌方表位置);
        Assert.Equal(初始随机.当前使用方, 结果.随机数.当前使用方);
        Assert.Equal(初始随机.随机消耗序号, 结果.随机数.随机消耗序号);
        Assert.Equal(初始随机.当前动作, 结果.随机数.当前动作);
        Assert.Equal(初始随机.攻击轮次, 结果.随机数.攻击轮次);
        Assert.Equal(初始随机.目标位置, 结果.随机数.目标位置);
        Assert.Equal(初始随机.概率来源阶段, 结果.随机数.概率来源阶段);
        Assert.True(初始随机.当前回合概率表.SequenceEqual(结果.随机数.当前回合概率表));
    }

    [Fact]
    [Trait("类别", "真实模组")]
    public void 四三B一七二控制器消费权威恢复失败时不回普通图且原地待命()
    {
        var 模组 = 打开真实模组包() ?? throw new InvalidOperationException();
        var 当前 = new 坐标(0, 0);
        var 目标 = new 坐标(2, 0);
        var 失败选择 = new 敌方行动选择(
            目标, [当前], 玩家战斗动作类型.待命, null, null, 0, "权威恢复失败")
        {
            移动路径权威来源 = 敌方移动路径权威来源.四三B一七二模式零最后距离图,
            四三B一七二路径恢复成功 = false,
            规划期攻击前移动格数写回 = 1,
        };
        var 失败消费 = 第一阶段战斗控制器.解析四三B一七二权威路径(失败选择, 当前);
        Assert.False(失败消费.恢复成功);
        Assert.Equal([当前], 失败消费.路径);

        var 同格成功选择 = 失败选择 with
        {
            落点 = 当前,
            原因 = "权威同格恢复成功",
            移动路径权威来源 = 敌方移动路径权威来源.四三B一七二模式零最后距离图,
            四三B一七二路径恢复成功 = true,
            规划期攻击前移动格数写回 = 0,
        };
        var 同格成功消费 = 第一阶段战斗控制器.解析四三B一七二权威路径(同格成功选择, 当前);
        Assert.True(同格成功消费.恢复成功);
        Assert.Equal([当前], 同格成功消费.路径);

        var 基础 = 建立S00首回合状态(模组);
        var 原行动者 = 基础.战场.单位.First(项 => 战场阵营关系.属于敌方(项.阵营));
        var 行动者 = 原行动者 with
        {
            坐标 = 当前,
            职业号 = 3,
            武器号 = -1,
            防具号 = -1,
            辅助号 = -1,
            HP = 999,
            MP = 0,
            SP = 0,
            可以行动 = true,
            AI方针 = "原脚本方针3",
            AI目标记录号 = null,
            AI目标坐标 = 目标,
            原版行动状态位 = 0x80,
            原版行动序号 = 0,
            原版阵营分类 = 2,
        };
        var 移动规则 = new 第一阶段移动规则(模组);
        var 地形费 = 移动规则.取得地形移动消耗(行动者);
        var 可通行地形 = Enumerable.Range(0, 地形费.Count).First(项 => 地形费[项] == 1);
        var 不可通行地形 = Enumerable.Range(0, 地形费.Count).First(项 => 地形费[项] == byte.MaxValue);
        var 地图 = new 第一阶段战场地图(
            3,
            1,
            [(byte)可通行地形, (byte)不可通行地形, (byte)可通行地形]);
        var 占用表 = 原版战场占用表规则.写入(
            原版战场占用表规则.建立空表(),
            地图.宽,
            地图.高,
            当前,
            行动者.记录号,
            行动者.原版活动类型);
        var 初始随机 = 基础.随机数 with
        {
            当前使用方 = 战场阵营.敌军,
            概率来源阶段 = 1,
            当前回合概率表 = Enumerable.Range(0, 200).Select(项 => 项 % 101).ToArray(),
        };
        var 状态 = 基础 with
        {
            战场 = 基础.战场 with
            {
                单位 = [行动者],
                原版地图占用表 = 占用表,
                原版战场格触发 = [],
                当前阵营 = 战场阵营.敌军,
                阶段 = "等待敌军逐人行动",
                原版回合阶段 = 2,
                总循环继续点 = 战场总循环继续点.Phase2自动调度,
                敌方行动调度 = new 敌方行动调度状态(
                    true,
                    0,
                    false,
                    0,
                    原版自动记录区规则.普通敌方自动区参数),
                原版攻击前移动格数 = 9,
                当前移动路径 = [],
            },
            随机数 = 初始随机,
        };
        var 选择器 = new 第一阶段敌方行动选择(模组, 地图);
        var 战斗 = new 第一阶段战斗控制器(模组);
        typeof(第一阶段战斗控制器)
            .GetField("当前地图", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)!
            .SetValue(战斗, 地图);
        typeof(第一阶段战斗控制器)
            .GetField("敌方行动选择", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)!
            .SetValue(战斗, 选择器);

        var 结果 = 战斗.执行下一名敌方行动(状态);

        var 行动后 = Assert.Single(结果.战场.单位);
        Assert.Equal(当前, 行动后.坐标);
        Assert.Equal(999, 行动后.HP);
        Assert.Equal((byte)1, 结果.战场.原版攻击前移动格数);
        Assert.Empty(结果.战场.表现事件);
        Assert.Equal(行动者.记录号, 原版战场占用表规则.读取(
            结果.战场.原版地图占用表, 3, 1, 当前));
        Assert.Equal(原版战场占用表规则.空记录, 原版战场占用表规则.读取(
            结果.战场.原版地图占用表, 3, 1, 目标));
        Assert.NotNull(结果.战场.动作收尾);
        Assert.Equal(初始随机.全局随机状态, 结果.随机数.全局随机状态);
        Assert.Equal(初始随机.敌方表位置, 结果.随机数.敌方表位置);
        Assert.True(初始随机.当前回合概率表.SequenceEqual(结果.随机数.当前回合概率表));
    }

    [Fact]
    [Trait("类别", "真实模组")]
    public void 五类六段天气经正式JSON核对后只由三十字节表投影()
    {
        var 模组 = 打开真实模组包() ?? throw new InvalidOperationException();
        var 基础 = 建立S00首回合状态(模组);
        var 常量 = 模组.读取已核对Json<当前版本战斗常量>("数据/当前版本战斗常量.json");
        for (var 类别 = 0; 类别 < 5; 类别 += 1)
        {
            for (var 序号 = 0; 序号 < 6; 序号 += 1)
            {
                var 状态 = 基础 with
                {
                    战场 = 基础.战场 with
                    {
                        天气 = 序号,
                        天气序列位置 = 0,
                        临时全局值 = 基础.战场.临时全局值
                            .Where(项 => 项.名称 != "天气类别")
                            .Append(new 命名整数状态("天气类别", 类别))
                            .ToArray(),
                    },
                };
                var JSON = 模组包Json.序列化(状态);
                Assert.DoesNotContain("实际天气", System.Text.Encoding.UTF8.GetString(JSON), StringComparison.Ordinal);
                var 回读 = 模组包Json.反序列化<游戏状态>(JSON);
                游戏状态核对器.核对(回读, 模组);
                Assert.Equal(
                    常量.五类六段实际天气[类别 * 6 + 序号],
                    第一阶段招式与物品规则.取得实际天气(回读, 常量));
            }
        }
    }

    [Fact]
    [Trait("类别", "真实模组")]
    public void S00正式EEX生产天气类别和起始序号后经JSON交正式消费者()
    {
        var 模组 = 打开真实模组包() ?? throw new InvalidOperationException();
        var 状态 = 建立S00首回合状态(模组);
        var 类别 = 状态.战场.临时全局值
            .Where(项 => 项.名称 == "天气类别")
            .ToArray();
        Assert.Single(类别);
        Assert.InRange(类别[0].值, 0, 4);
        Assert.InRange(状态.战场.天气, 0, 5);

        var JSON = 模组包Json.序列化(状态);
        var 回读 = 模组包Json.反序列化<游戏状态>(JSON);
        游戏状态核对器.核对(回读, 模组);
        var 常量 = 模组.读取已核对Json<当前版本战斗常量>("数据/当前版本战斗常量.json");

        Assert.Equal(
            常量.五类六段实际天气[类别[0].值 * 6 + 状态.战场.天气],
            第一阶段招式与物品规则.取得实际天气(回读, 常量));
    }

    [Fact]
    [Trait("类别", "真实模组")]
    public void 固定天气招式消费前读回仍只抽一次且消费后读回不再抽取()
    {
        var 模组 = 打开真实模组包() ?? throw new InvalidOperationException();
        var 状态 = 建立S00首回合状态(模组);
        var 单位 = 状态.战场.单位.ToArray();
        var 主角位置 = Array.FindIndex(单位, 项 => 项.静态人物号 == 0);
        单位[主角位置] = 单位[主角位置] with
        {
            MP = 100,
            剧情已学招式号 = [58],
        };
        状态 = 状态 with
        {
            战场 = 状态.战场 with
            {
                单位 = 单位,
                临时全局值 = 状态.战场.临时全局值
                    .Where(项 => 项.名称 != "天气类别")
                    .Append(new 命名整数状态("天气类别", 0))
                    .ToArray(),
            },
        };
        var 消费前 = 存档回归工具.写出销毁并读回(状态, 模组, "固定天气消费前");
        var 规则 = new 第一阶段招式与物品规则(
            模组,
            第一阶段战场地图.读取(模组, 状态.战场.地图号));
        var 直接 = 规则.施放(
            状态,
            单位[主角位置].记录号,
            58,
            单位[主角位置].记录号);
        var 回读后 = 规则.施放(
            消费前,
            单位[主角位置].记录号,
            58,
            单位[主角位置].记录号);

        Assert.Equal(状态.随机数.随机消耗序号 + 1, 直接.随机数.随机消耗序号);
        Assert.Equal(直接.新天气序号, 回读后.新天气序号);
        Assert.Equal(直接.随机数.全局随机状态, 回读后.随机数.全局随机状态);
        Assert.Equal(直接.随机数.随机消耗序号, 回读后.随机数.随机消耗序号);
        Assert.Equal(直接.随机数.我方表位置, 回读后.随机数.我方表位置);
        Assert.Equal(直接.随机数.敌方表位置, 回读后.随机数.敌方表位置);
        Assert.Equal(直接.随机数.当前回合概率表, 回读后.随机数.当前回合概率表);
        var 已消费状态 = 状态 with
        {
            战场 = 状态.战场 with { 天气 = 直接.新天气序号!.Value },
            随机数 = 直接.随机数,
        };
        var 消费后 = 存档回归工具.写出销毁并读回(
            已消费状态,
            模组,
            "固定天气消费后");
        Assert.Equal(直接.新天气序号, 消费后.战场.天气);
        Assert.Equal(直接.随机数.随机消耗序号, 消费后.随机数.随机消耗序号);
        Assert.Equal(直接.随机数.全局随机状态, 消费后.随机数.全局随机状态);
    }

    [Fact]
    [Trait("类别", "真实模组")]
    public void 活动战天气缺失重复越界和僵尸非零都拒绝()
    {
        var 模组 = 打开真实模组包() ?? throw new InvalidOperationException();
        var 基础 = 建立S00首回合状态(模组);
        游戏状态 坏(int 天气, int 僵尸, params int[] 类别) => 基础 with
        {
            战场 = 基础.战场 with
            {
                天气 = 天气,
                天气序列位置 = 僵尸,
                临时全局值 = 基础.战场.临时全局值
                    .Where(项 => 项.名称 != "天气类别")
                    .Concat(类别.Select(值 => new 命名整数状态("天气类别", 值)))
                    .ToArray(),
            },
        };
        foreach (var 状态 in new[]
                 {
                     坏(0, 0), 坏(0, 0, 0, 1), 坏(0, 0, -1), 坏(0, 0, 5),
                     坏(-1, 0, 0), 坏(6, 0, 0), 坏(0, 2, 0),
                 })
        {
            Assert.Throws<游戏状态核对异常>(() => 游戏状态核对器.核对(状态, 模组));
        }
    }

    [Fact]
    public void 当前版本天气切换按六段序号相邻移动且固定命令也消费随机()
    {
        for (var 当前序号 = 0; 当前序号 < 6; 当前序号 += 1)
        {
            for (uint 种子 = 0; 种子 < 256; 种子 += 1)
            {
                var 初始 = new 随机数状态(
                    种子,
                    new int[200],
                    0,
                    0,
                    战场阵营.我军,
                    0,
                    null,
                    0,
                    null);
                var 取样随机 = new 兼容随机数(初始);
                var 随机目标 = 取样随机.小于(8);
                var 预期序号 = 随机目标 < 当前序号 + 1
                    ? (当前序号 + 5) % 6
                    : 随机目标 == 当前序号 + 1
                        ? 当前序号
                        : (当前序号 + 1) % 6;
                var 实际随机 = new 兼容随机数(初始);

                var 实际序号 = 当前版本天气切换规则.切换六段序号(
                    当前序号,
                    byte.MaxValue,
                    实际随机);

                Assert.Equal(预期序号, 实际序号);
                Assert.Equal(取样随机.导出().全局随机状态, 实际随机.导出().全局随机状态);
                Assert.Equal(1, 实际随机.导出().随机消耗序号);
            }
        }

        for (byte 固定序号 = 0; 固定序号 < 6; 固定序号 += 1)
        {
            var 初始 = new 随机数状态(
                0x87654321,
                new int[200],
                0,
                0,
                战场阵营.我军,
                0,
                null,
                0,
                null);
            var 随机 = new 兼容随机数(初始);

            Assert.Equal(
                固定序号,
                当前版本天气切换规则.切换六段序号(3, 固定序号, 随机));
            Assert.Equal(1, 随机.导出().随机消耗序号);
        }
    }

    [Fact]
    [Trait("类别", "真实模组")]
    public void MCP快速模式只消费表现队列不改规则状态()
    {
        var 模组 = 打开真实模组包()!;
        var 控制器 = new 第一阶段战斗控制器(模组);
        var 状态 = 建立S00首回合状态(模组);
        var 攻击者 = 状态.战场.单位.First(项 => 战场阵营关系.属于我方(项.阵营));
        var 目标 = 状态.战场.单位.First(项 => 战场阵营关系.属于敌方(项.阵营));
        var 表现 = new 战斗表现事件状态(
            0,
            普通攻击表现类别.主动攻击,
            0,
            攻击者,
            目标,
            目标,
            true,
            false,
            0,
            0,
            目标.HP,
            目标.MP);
        状态 = 状态 with
        {
            战场 = 状态.战场 with
            {
                表现事件 = [表现],
                雷具表现事件 =
                [
                    new 雷具爆炸表现状态(
                        1,
                        111,
                        目标.坐标,
                        [目标.坐标],
                        [new 雷具目标表现状态(目标.坐标, 目标, 目标, 0, 0)],
                        10,
                        null),
                ],
            },
        };

        var 完整 = 战斗表现模式规则.消费表现队列(状态, 战斗表现模式.完整);
        var 快速 = 战斗表现模式规则.消费表现队列(状态, 战斗表现模式.快速);

        Assert.Same(状态, 完整);
        Assert.Single(完整.战场.表现事件);
        Assert.Single(完整.战场.雷具表现事件);
        Assert.Empty(快速.战场.表现事件);
        Assert.Empty(快速.战场.雷具表现事件);
        Assert.Equal(
            状态 with
            {
                战场 = 状态.战场 with
                {
                    表现事件 = [],
                    雷具表现事件 = [],
                },
            },
            快速);
    }

    [Theory]
    [InlineData(true, false)]
    [InlineData(false, true)]
    [InlineData(true, true)]
    [Trait("类别", "真实模组")]
    public void 正式总循环边界等待任一表现FIFO全空后才把同一状态推进一次(
        bool 放入普通表现,
        bool 放入雷具表现)
    {
        var 模组 = 打开真实模组包()!;
        var 状态 = 进入S00Phase1玩家边界(模组);
        var 攻击者 = 状态.战场.单位.First(项 => 战场阵营关系.属于我方(项.阵营));
        var 目标 = 状态.战场.单位.First(项 => 战场阵营关系.属于敌方(项.阵营));
        var 普通表现 = new 战斗表现事件状态(
            0,
            普通攻击表现类别.主动攻击,
            0,
            攻击者,
            目标,
            目标,
            true,
            false,
            0,
            0,
            目标.HP,
            目标.MP);
        var 雷具表现 = new 雷具爆炸表现状态(
            1,
            111,
            目标.坐标,
            [目标.坐标],
            [new 雷具目标表现状态(目标.坐标, 目标, 目标, 0, 0)],
            10,
            null);
        var 排队状态 = 状态 with
        {
            战场 = 状态.战场 with
            {
                表现事件 = 放入普通表现 ? [普通表现] : [],
                雷具表现事件 = 放入雷具表现 ? [雷具表现] : [],
            },
        };
        Assert.Null(排队状态.战场.动作收尾);
        Assert.NotNull(排队状态.战场.总循环继续点);
        var 阻止前JSON = 模组包Json.序列化(排队状态);

        var 调用次数 = 0;
        var 已推进 = 兼容引擎游戏.尝试推进无表现总循环(
            排队状态,
            当前 =>
            {
                调用次数 += 1;
                return new 剧本推进结果(
                    当前,
                    剧本推进结果类型.场景结束,
                    null,
                    []);
            },
            out var 阻止结果);

        Assert.False(已推进);
        Assert.Null(阻止结果);
        Assert.Equal(0, 调用次数);
        Assert.Equal(阻止前JSON, 模组包Json.序列化(排队状态));

        var 已消费状态 = 战斗表现模式规则.消费表现队列(
            排队状态,
            战斗表现模式.快速);
        Assert.Empty(已消费状态.战场.表现事件);
        Assert.Empty(已消费状态.战场.雷具表现事件);
        游戏状态? 委托收到状态 = null;
        已推进 = 兼容引擎游戏.尝试推进无表现总循环(
            已消费状态,
            当前 =>
            {
                调用次数 += 1;
                委托收到状态 = 当前;
                return new 剧本推进结果(
                    当前,
                    剧本推进结果类型.场景结束,
                    null,
                    []);
            },
            out var 推进结果);

        Assert.True(已推进);
        Assert.Equal(1, 调用次数);
        Assert.Same(已消费状态, 委托收到状态);
        Assert.Same(已消费状态, 推进结果!.状态);
        Assert.Equal(已消费状态, 推进结果.状态);
    }

    [Fact]
    [Trait("类别", "真实模组")]
    public void 正式最后一名玩家普通攻击产生的表现FIFO阻止宿主推进直到显式消费()
    {
        var 模组 = 打开真实模组包()!;
        var 战斗 = new 第一阶段战斗控制器(模组);
        var 派发器 = new S战场事件派发器(new 第一阶段EEX解释器(模组));
        var 状态 = 建立S00首回合状态(模组);
        var 攻击者 = 状态.战场.单位
            .First(项 => 战场阵营关系.属于我方(项.阵营)) with
        {
            坐标 = new 坐标(10, 10),
            可以行动 = true,
        };
        var 目标 = 状态.战场.单位
            .First(项 => 战场阵营关系.属于敌方(项.阵营)) with
        {
            坐标 = new 坐标(10, 9),
            HP = 500,
            可以行动 = false,
        };
        var (地图宽, 地图高) = 模组.取得战场地图尺寸(状态.战场.地图号);
        var 占用表 = 原版战场占用表规则.建立空表();
        foreach (var 单位 in new[] { 攻击者, 目标 })
        {
            占用表 = 原版战场占用表规则.写入(
                占用表,
                地图宽,
                地图高,
                单位.坐标,
                单位.记录号,
                单位.原版活动类型);
        }

        状态 = 状态 with
        {
            全局剧情 = 状态.全局剧情 with
            {
                布尔变量 = 状态.全局剧情.布尔变量
                    .Select((值, 位置) => 位置 is 20 or 21 or 22 or 23 or 30 or 31 or 32 or 33
                        ? true
                        : 值)
                    .ToArray(),
            },
            战场 = 状态.战场 with
            {
                单位 = [攻击者, 目标],
                原版地图占用表 = 占用表,
            },
            随机数 = 状态.随机数 with
            {
                当前回合概率表 = Enumerable.Repeat(1, 200).ToArray(),
                当前使用方 = 战场阵营.我军,
            },
        };
        var 动作后 = 战斗.执行玩家动作(
            状态,
            new 玩家战斗动作(
                攻击者.记录号,
                攻击者.坐标,
                玩家战斗动作类型.普通攻击,
                目标.记录号));
        Assert.NotNull(动作后.战场.动作收尾);
        Assert.NotEmpty(动作后.战场.表现事件);

        var 正式边界 = 推进动作后事件(派发器, 动作后);
        Assert.Null(正式边界.战场.动作收尾);
        Assert.NotNull(正式边界.战场.总循环继续点);
        Assert.NotEmpty(正式边界.战场.表现事件);
        var 阻止前JSON = 模组包Json.序列化(正式边界);
        var 调用次数 = 0;

        var 已推进 = 兼容引擎游戏.尝试推进无表现总循环(
            正式边界,
            当前 =>
            {
                调用次数 += 1;
                return new 剧本推进结果(
                    当前,
                    剧本推进结果类型.场景结束,
                    null,
                    []);
            },
            out var 阻止结果);

        Assert.False(已推进);
        Assert.Null(阻止结果);
        Assert.Equal(0, 调用次数);
        Assert.Equal(阻止前JSON, 模组包Json.序列化(正式边界));

        var 已消费状态 = 战斗表现模式规则.消费表现队列(
            正式边界,
            战斗表现模式.快速);
        游戏状态? 委托收到状态 = null;
        已推进 = 兼容引擎游戏.尝试推进无表现总循环(
            已消费状态,
            当前 =>
            {
                调用次数 += 1;
                委托收到状态 = 当前;
                return new 剧本推进结果(
                    当前,
                    剧本推进结果类型.场景结束,
                    null,
                    []);
            },
            out var 推进结果);

        Assert.True(已推进);
        Assert.Equal(1, 调用次数);
        Assert.Same(已消费状态, 委托收到状态);
        Assert.Same(已消费状态, 推进结果!.状态);
    }

    [Fact]
    [Trait("类别", "真实模组")]
    public void 玩家普通移动踩雷后结算雷具并直接结束本次动作()
    {
        var 模组 = 打开真实模组包() ?? throw new InvalidOperationException();
        var 控制器 = new 第一阶段战斗控制器(模组);
        var 状态 = 建立S00首回合状态(模组);
        var 动作 = 控制器.取得全部合法玩家动作(状态)
            .First(项 => 项.类型 == 玩家战斗动作类型.待命
                && 项.落点 != 状态.战场.单位
                    .First(单位 => 单位.记录号 == 项.行动者记录号).坐标);
        var 单位 = 状态.战场.单位.ToArray();
        var 行动位置 = Array.FindIndex(单位, 项 => 项.记录号 == 动作.行动者记录号);
        var 行动者 = 单位[行动位置];
        单位[行动位置] = 行动者 with { HP = 500, 可以行动 = true };
        状态 = 状态 with
        {
            战场 = 状态.战场 with
            {
                单位 = 单位,
                原版战场格触发 = 原版战场格触发规则.写入(
                    状态.战场.原版战场格触发,
                    状态.战场.临时全局值.First(项 => 项.名称 == "地图格宽").值,
                    动作.落点,
                    111,
                    2),
                动态地图覆盖 = 状态.战场.动态地图覆盖
                    .Append(new 动态地图覆盖状态(动作.落点, 0, 201, true))
                    .ToArray(),
            },
        };

        var 结果 = 控制器.执行玩家动作(状态, 动作);
        var 移动后 = 结果.战场.单位.First(项 => 项.记录号 == 动作.行动者记录号);

        Assert.Equal(动作.落点, 移动后.坐标);
        Assert.True(移动后.HP < 500);
        Assert.Equal(0x06, 移动后.原版行动状态位 & 0x06);
        Assert.Empty(结果.战场.原版战场格触发);
        Assert.Single(结果.战场.雷具表现事件);
        Assert.Empty(结果.战场.表现事件);
        Assert.Null(结果.战场.当前选择记录号);
    }

    [Fact]
    [Trait("类别", "真实模组")]
    public void 快速宿主更新对合法Phase0待S本次只消费雷具FIFO并保留协调器边界()
    {
        var 模组 = 打开真实模组包() ?? throw new InvalidOperationException();
        var 雷具动作后 = 建立正式玩家踩雷动作后状态(模组);
        var phase0待S = new 第一阶段战斗控制器(模组)
            .建立第一场战斗(建立S00战前完成状态(模组));
        phase0待S = phase0待S with
        {
            战场 = phase0待S.战场 with
            {
                雷具表现事件 = 雷具动作后.战场.雷具表现事件,
                表现事件 = [],
            },
        };
        Assert.Equal((byte)0, phase0待S.战场.原版回合阶段);
        Assert.Equal("等待回合阶段S", phase0待S.战场.阶段);
        Assert.NotNull(phase0待S.战场.战场回合阶段S);
        Assert.Single(phase0待S.战场.雷具表现事件);

        var 期望 = 战斗表现屏障接口.明确快跳一步(
            new S战场事件派发器(new 第一阶段EEX解释器(模组)),
            phase0待S).可保存规则状态;

        var 实际 = 执行快速宿主更新一次(phase0待S, 模组);

        断言状态一致(期望, 实际);
        Assert.Empty(实际.战场.雷具表现事件);
        Assert.Empty(实际.战场.表现事件);
    }

    [Fact]
    [Trait("类别", "真实模组")]
    public void 快速宿主更新消费正式玩家踩雷FIFO后保留原动作尾给下一宿主步()
    {
        var 模组 = 打开真实模组包() ?? throw new InvalidOperationException();
        var 动作后 = 建立正式玩家踩雷动作后状态(模组);
        Assert.NotNull(动作后.战场.动作收尾);
        Assert.Single(动作后.战场.雷具表现事件);
        Assert.Empty(动作后.战场.表现事件);
        var 期望 = 战斗表现屏障接口.明确快跳一步(
            new S战场事件派发器(new 第一阶段EEX解释器(模组)),
            动作后).可保存规则状态;

        var 实际 = 执行快速宿主更新一次(动作后, 模组);

        断言状态一致(期望, 实际);
        Assert.Empty(实际.战场.雷具表现事件);
        Assert.Empty(实际.战场.表现事件);
    }

    [Fact]
    [Trait("类别", "真实模组")]
    public void 无画面宿主更新消费正式玩家踩雷FIFO后保留原动作尾给下一宿主步()
    {
        var 模组 = 打开真实模组包() ?? throw new InvalidOperationException();
        var 动作后 = 建立正式玩家踩雷动作后状态(模组);
        var 期望 = 战斗表现屏障接口.明确快跳一步(
            new S战场事件派发器(new 第一阶段EEX解释器(模组)),
            动作后).可保存规则状态;

        var 实际 = 执行快速宿主更新一次(动作后, 模组, 无画面: true);

        断言状态一致(期望, 实际);
        Assert.Empty(实际.战场.雷具表现事件);
        Assert.Empty(实际.战场.表现事件);
    }

    [Fact]
    [Trait("类别", "真实模组")]
    public void 快速宿主更新在Phase1继续点本次只消费雷具FIFO且不误入玩家动作选择()
    {
        var 模组 = 打开真实模组包() ?? throw new InvalidOperationException();
        var 雷具动作后 = 建立正式玩家踩雷动作后状态(模组);
        var phase1 = 进入S00Phase1玩家边界(模组);
        phase1 = phase1 with
        {
            战场 = phase1.战场 with
            {
                雷具表现事件 = 雷具动作后.战场.雷具表现事件,
                表现事件 = [],
            },
        };
        Assert.Equal(战场总循环继续点.Phase1阶段S, phase1.战场.总循环继续点);
        Assert.Null(phase1.战场.动作收尾);
        var 期望 = 战斗表现屏障接口.明确快跳一步(
            new S战场事件派发器(new 第一阶段EEX解释器(模组)),
            phase1).可保存规则状态;

        var 实际 = 执行快速宿主更新一次(phase1, 模组);

        断言状态一致(期望, 实际);
        Assert.Empty(实际.战场.雷具表现事件);
        Assert.Empty(实际.战场.表现事件);
    }

    [Fact]
    [Trait("类别", "真实模组")]
    public void 敌方普通移动踩雷后按实际路径停步并保留完整结算状态()
    {
        var 模组 = 打开真实模组包() ?? throw new InvalidOperationException();
        var 控制器 = new 第一阶段战斗控制器(模组);
        var 基础 = 建立S00Phase2自动边界(模组);
        var 地图 = 第一阶段战场地图.读取(模组, 基础.战场.地图号);
        var 选择器 = new 第一阶段敌方行动选择(模组, 地图);
        var 移动规则 = new 第一阶段移动规则(模组);
        var 原敌人 = 基础.战场.单位
            .Where(项 => 战场阵营关系.属于敌方(项.阵营))
            .OrderByDescending(移动规则.取得最终移动力)
            .First();
        var 原我方 = 基础.战场.单位.First(项 => 战场阵营关系.属于我方(项.阵营));
        var 地形消耗 = 移动规则.取得地形移动消耗(原敌人);
        var 可通行格 = Enumerable.Range(0, 地图.高)
            .SelectMany(y => Enumerable.Range(0, 地图.宽).Select(x => new 坐标(x, y)))
            .Where(坐标 => 地形消耗[地图.取得地形(坐标)] != byte.MaxValue)
            .ToArray();
        var 敌人坐标 = 可通行格[0];
        var 原敌人移动力 = 移动规则.取得最终移动力(原敌人);
        var 无阻挡移动图 = 第一阶段原生移动图.建立(
            地图,
            敌人坐标,
            原敌人移动力,
            地形消耗,
            new HashSet<坐标>());
        var 我方坐标 = 无阻挡移动图.发现顺序
            .OrderByDescending(坐标 => 无阻挡移动图.取得路径(敌人坐标, 坐标).Count)
            .First();
        var 待执行敌人 = 原敌人 with
        {
            坐标 = 敌人坐标,
            HP = 500,
            可以行动 = true,
            AI方针 = "原脚本方针5",
            AI目标记录号 = null,
            AI目标坐标 = 我方坐标,
            原版行动序号 = 0,
            原版行动状态位 = 0,
            临时状态 = 原敌人.临时状态
                .Where(项 => 项.名称 is not ("异常状态位" or "能力档:5"))
                .Append(new 命名整数状态("异常状态位", 0))
                .Append(new 命名整数状态("能力档:5", 3))
                .ToArray(),
        };
        Assert.True(移动规则.取得最终移动力(待执行敌人) > 1);
        var 我方 = 原我方 with
        {
            坐标 = 我方坐标,
            HP = Math.Max(100, 原我方.HP),
            可以行动 = false,
        };
        IReadOnlyList<byte> 占用表 = 原版战场占用表规则.建立空表();
        foreach (var 当前 in new[] { 我方, 待执行敌人 })
        {
            占用表 = 原版战场占用表规则.写入(
                占用表,
                地图.宽,
                地图.高,
                当前.坐标,
                当前.记录号,
                当前.原版活动类型);
        }
        var 待执行状态 = 基础 with
        {
            战场 = 基础.战场 with
            {
                当前阵营 = 战场阵营.敌军,
                单位 = [我方, 待执行敌人],
                原版地图占用表 = 占用表,
            },
            随机数 = 基础.随机数 with { 概率来源阶段 = 1 },
        };
        var 预选 = 选择器.选择(待执行状态, 待执行敌人);
        Assert.True(预选.移动路径.Count > 1);
        var 雷具坐标 = 预选.移动路径[1];
        var 触发阵营模式 = 待执行敌人.原版阵营分类 >= 2 ? (byte)0 : (byte)2;
        var 状态 = 待执行状态 with
        {
            战场 = 待执行状态.战场 with
            {
                原版战场格触发 = 原版战场格触发规则.写入(
                    待执行状态.战场.原版战场格触发,
                    地图.宽,
                    雷具坐标,
                    111,
                    触发阵营模式),
                动态地图覆盖 = 待执行状态.战场.动态地图覆盖
                    .Append(new 动态地图覆盖状态(雷具坐标, 0, 201, true))
                    .ToArray(),
            },
        };
        状态 = 控制器.建立自动区调度(状态);
        Assert.Equal((byte)2, 状态.战场.原版回合阶段);
        Assert.Equal(战场阵营.敌军, 状态.战场.当前阵营);
        Assert.Equal(
            战场总循环继续点.Phase2自动调度,
            状态.战场.总循环继续点);
        Assert.True(状态.战场.敌方行动调度.已生成);
        Assert.Equal(
            原版自动记录区规则.普通敌方自动区参数,
            状态.战场.敌方行动调度.原版自动记录区参数);

        var 结果 = 控制器.执行下一名敌方行动(状态);
        var 移动后 = 结果.战场.单位.First(项 => 项.记录号 == 待执行敌人.记录号);

        Assert.Equal(雷具坐标, 移动后.坐标);
        Assert.True(移动后.HP < 500);
        Assert.Empty(结果.战场.原版战场格触发);
        Assert.DoesNotContain(结果.战场.动态地图覆盖, 项 => 项.坐标 == 雷具坐标);
        Assert.Single(结果.战场.雷具表现事件);
    }

    [Theory]
    [InlineData(3, 4)]
    [InlineData(21, 24)]
    [InlineData(8, 3)]
    [InlineData(38, 104)]
    public void 当前版本招式动画值与原程序表一致(int 招式号, int 动画值)
    {
        Assert.Equal(74, 当前版本招式动画表.数量);
        Assert.Equal(动画值, 当前版本招式动画表.取得(招式号));
    }

    [Fact]
    [Trait("类别", "真实模组")]
    public void 玩家施放狂风刀法会留下可保存的Meff表现事件()
    {
        var 模组 = 打开真实模组包() ?? throw new InvalidOperationException();
        var 控制器 = new 第一阶段战斗控制器(模组);
        var 状态 = 建立S00首回合状态(模组);
        var 地图 = 第一阶段战场地图.读取(模组, 状态.战场.地图号);
        var 目标坐标 = new 坐标(8, 7);
        Assert.Equal(16, 地图.取得地形(目标坐标));
        var 单位 = 状态.战场.单位.ToArray();
        var 施法位置 = Array.FindIndex(单位, 项 => 项.静态人物号 == 0);
        var 目标位置 = Array.FindIndex(单位, 项 => 战场阵营关系.属于敌方(项.阵营));
        for (var i = 0; i < 单位.Length; i += 1)
        {
            单位[i] = 单位[i] with { 在场 = i == 施法位置 || i == 目标位置 };
        }

        单位[施法位置] = 单位[施法位置] with
        {
            坐标 = new 坐标(8, 8),
            等级 = 99,
            MP = 200,
            可以行动 = true,
            剧情已学招式号 = [3],
        };
        单位[目标位置] = 单位[目标位置] with
        {
            坐标 = 目标坐标,
            HP = Math.Max(100, 单位[目标位置].HP),
        };
        状态 = 状态 with
        {
            战场 = 状态.战场 with
            {
                单位 = 单位,
                当前阵营 = 战场阵营.我军,
                原版地图占用表 = 建立正式占用表(地图, 单位),
            },
        };

        var 结果 = 控制器.执行玩家动作(
            状态,
            new 玩家战斗动作(
                单位[施法位置].记录号,
                单位[施法位置].坐标,
                玩家战斗动作类型.招式,
                单位[目标位置].记录号,
                招式号: 3));

        var 表现 = Assert.Single(结果.战场.表现事件);
        Assert.Equal(战斗表现事件类型.招式, 表现.类型);
        Assert.Equal(4, 表现.招式动画值);
        Assert.Equal(单位[施法位置].记录号, 表现.攻击者.记录号);
        Assert.Equal(单位[目标位置].记录号, 表现.目标.记录号);
        Assert.NotNull(表现.攻击者结算后);
        Assert.True(表现.攻击者结算后!.MP < 表现.攻击者.MP);
    }

    [Fact]
    [Trait("类别", "真实模组")]
    public void 玩家使用玉真散会留下可保存的逐步资料表现事件()
    {
        var 模组 = 打开真实模组包() ?? throw new InvalidOperationException();
        var 控制器 = new 第一阶段战斗控制器(模组);
        var 状态 = 建立S00首回合状态(模组);
        var 单位 = 状态.战场.单位.ToArray();
        var 主角位置 = Array.FindIndex(单位, 项 => 项.静态人物号 == 0);
        单位[主角位置] = 单位[主角位置] with { HP = 1, 可以行动 = true };
        状态 = 状态 with
        {
            战场 = 状态.战场 with { 单位 = 单位, 当前阵营 = 战场阵营.我军 },
            背包和金钱 = 状态.背包和金钱 with { 物品 = [new 物品数量状态(87, 2)] },
        };

        var 结果 = 控制器.执行玩家动作(
            状态,
            new 玩家战斗动作(
                单位[主角位置].记录号,
                单位[主角位置].坐标,
                玩家战斗动作类型.物品,
                单位[主角位置].记录号,
                物品号: 87));

        var 表现 = Assert.Single(结果.战场.表现事件);
        Assert.Equal(战斗表现事件类型.物品, 表现.类型);
        Assert.Equal(87, 表现.物品号);
        Assert.Equal(1, 表现.目标.HP);
        Assert.Equal(81, 表现.目标结算后.HP);
        Assert.Equal(0, 表现.目标结算后.SP);
        Assert.Equal(0, 结果.队伍与人物.人物[单位[主角位置].静态人物号].SP);
        Assert.NotNull(表现.攻击者结算后);
    }

    [Fact]
    [Trait("类别", "真实模组")]
    public void 移动后不能把自己留在旧位置当作治疗术目标()
    {
        var 模组 = 打开真实模组包() ?? throw new InvalidOperationException();
        if (模组 is null)
        {
            return;
        }

        var 控制器 = new 第一阶段战斗控制器(模组);
        var 状态 = 建立S00首回合状态(模组);
        var 单位 = 状态.战场.单位.ToArray();
        var 行动位置 = Array.FindIndex(单位, 项 => 项.阵营 == 战场阵营.我军);
        var 行动者 = 单位[行动位置];
        单位[行动位置] = 行动者 with
        {
            静态人物号 = 8,
            职业号 = 31,
            等级 = 99,
            MP = 200,
            可以行动 = true,
        };
        状态 = 状态 with
        {
            战场 = 状态.战场 with
            {
                单位 = 单位,
                当前阵营 = 战场阵营.我军,
            },
        };

        var 合法动作 = 控制器.取得全部合法玩家动作(状态);

        Assert.DoesNotContain(
            合法动作,
            项 => 项.行动者记录号 == 行动者.记录号
                && 项.类型 == 玩家战斗动作类型.招式
                && 项.招式号 == 39
                && 项.目标记录号 == 行动者.记录号);
    }

    [Fact]
    [Trait("类别", "真实模组")]
    public void 同一格临时叠有多个单位时优先选中还能行动的我军()
    {
        var 模组 = 打开真实模组包() ?? throw new InvalidOperationException();
        if (模组 is null)
        {
            return;
        }

        var 控制器 = new 第一阶段战斗控制器(模组);
        var 状态 = 建立S00首回合状态(模组);
        var 主角 = 状态.战场.单位.Single(项 => 项.静态人物号 == 0);
        var 遮挡者 = 状态.战场.单位.First(项 => 战场阵营关系.属于敌方(项.阵营)) with
        {
            坐标 = 主角.坐标,
            可以行动 = false,
        };
        var 单位 = 状态.战场.单位
            .Where(项 => 项.记录号 != 遮挡者.记录号)
            .Prepend(遮挡者)
            .ToArray();
        状态 = 状态 with
        {
            战场 = 状态.战场 with { 单位 = 单位 },
            界面与输入 = 状态.界面与输入 with { 战场光标 = 主角.坐标 },
        };

        状态 = 控制器.确认(状态);

        Assert.Equal(主角.记录号, 状态.战场.当前选择记录号);
        Assert.Equal("选择移动位置", 状态.战场.阶段);
    }

    [Fact]
    [Trait("类别", "真实模组")]
    public void 玩家移动后取消会回到移动前位置且不消耗行动权()
    {
        var 模组 = 打开真实模组包() ?? throw new InvalidOperationException();
        if (模组 is null)
        {
            return;
        }

        var 控制器 = new 第一阶段战斗控制器(模组);
        var 状态 = 建立S00首回合状态(模组);
        var 主角 = 状态.战场.单位.Single(项 => 项.静态人物号 == 0);
        状态 = 控制器.确认(状态);
        var 可移动格 = 控制器.取得当前行动者可移动格(状态);
        Assert.Contains(主角.坐标, 可移动格);
        Assert.Contains(new 坐标(主角.坐标.X, 主角.坐标.Y - 1), 可移动格);
        状态 = 控制器.移动光标(状态, 0, -1);
        状态 = 控制器.确认(状态);
        Assert.Equal(new 坐标(主角.坐标.X, 主角.坐标.Y - 1), 状态.战场.单位.Single(项 => 项.记录号 == 主角.记录号).坐标);

        状态 = 控制器.取消选择(状态);

        var 取消后 = 状态.战场.单位.Single(项 => 项.记录号 == 主角.记录号);
        Assert.Equal(主角.坐标, 取消后.坐标);
        Assert.True(取消后.可以行动);
        Assert.Equal(主角.记录号, 状态.战场.当前选择记录号);
        Assert.Equal(0, 状态.战场.菜单层级);
        Assert.Equal("选择移动位置", 状态.战场.阶段);
        Assert.Empty(状态.战场.当前移动路径);

        状态 = 控制器.取消选择(状态);
        Assert.Null(状态.战场.当前选择记录号);
    }

    [Fact]
    [Trait("类别", "真实模组")]
    public void 选择攻击以后只把真实攻击范围内的敌人标成目标()
    {
        var 模组 = 打开真实模组包();
        if (模组 is null)
        {
            return;
        }

        var 控制器 = new 第一阶段战斗控制器(模组);
        var 状态 = 建立S00首回合状态(模组);
        var 单位 = 状态.战场.单位.ToArray();
        var 主角位置 = Array.FindIndex(单位, 项 => 项.静态人物号 == 0);
        var 敌人位置 = Array.FindIndex(单位, 项 => 战场阵营关系.属于敌方(项.阵营));
        var 主角坐标 = 单位[主角位置].坐标;
        var 目标坐标 = new 坐标(主角坐标.X, 主角坐标.Y - 1);
        单位[敌人位置] = 单位[敌人位置] with { 坐标 = 目标坐标 };
        状态 = 状态 with
        {
            战场 = 状态.战场 with { 单位 = 单位 },
            界面与输入 = 状态.界面与输入 with { 战场光标 = 主角坐标 },
        };

        状态 = 控制器.确认(状态);
        状态 = 控制器.确认(状态);
        状态 = 控制器.选择待执行动作(状态, 玩家战斗动作类型.普通攻击);

        Assert.Contains(目标坐标, 控制器.取得当前可选目标格(状态));
        Assert.Contains(目标坐标, 控制器.取得当前动作范围格(状态));
        Assert.True(控制器.取得当前动作范围格(状态).Count > 控制器.取得当前可选目标格(状态).Count);

        状态 = 控制器.取消选择(状态);
        Assert.Equal(1, 状态.战场.菜单层级);
        Assert.Null(状态.战场.玩家待执行动作);
        Assert.Equal(主角坐标, 状态.战场.单位.Single(项 => 项.静态人物号 == 0).坐标);
    }

    [Fact]
    [Trait("类别", "真实模组")]
    public void 原版顺序行动菜单会显示在选中人物旁边并能逐项点击()
    {
        var 模组 = 打开真实模组包();
        if (模组 is null)
        {
            return;
        }

        var 控制器 = new 第一阶段战斗控制器(模组);
        var 状态 = 建立S00首回合状态(模组);
        状态 = 控制器.确认(状态);
        状态 = 控制器.确认(状态);
        var 显示项 = new[]
        {
            new 战场菜单显示项("攻击", "攻", false),
            new 战场菜单显示项("招式", "招", false),
            new 战场菜单显示项("道具", "具", false),
            new 战场菜单显示项("交换", "换", false),
            new 战场菜单显示项("围攻", "围", false),
            new 战场菜单显示项("绝技", "绝", false),
            new 战场菜单显示项("待命", "待", true),
            new 战场菜单显示项("取消", "返", true),
        };
        var 菜单 = new 战场菜单显示状态(战场菜单页面.主菜单, 显示项, 0, 11, 11);
        var 视口 = 战场视口布局.原尺寸完整显示(18, 24);
        var 区域 = 战场界面画面工厂.取得菜单区域(状态, 视口, 菜单);
        var 行动者 = 状态.战场.单位.Single(项 => 项.记录号 == 状态.战场.当前选择记录号);
        var 人物区域 = 视口.地图格转画布矩形(行动者.坐标);

        Assert.True(区域.Left >= 人物区域.X + 人物区域.宽 || 区域.Right <= 人物区域.X);
        Assert.Equal(0, 战场界面画面工厂.命中菜单(区域.X + 20, 区域.Y + 15, 状态, 视口, 菜单));
        Assert.Equal(7, 战场界面画面工厂.命中菜单(区域.X + 20, 区域.Y + 15 + 7 * 29, 状态, 视口, 菜单));

        var 资源 = new 模组表现资源库(Environment.GetEnvironmentVariable("E5_TEST_PACKAGE_DIR")!);
        var 画面 = 战场界面画面工厂.建立(状态, 视口, 资源, 菜单);
        Assert.Equal((864, 1220), (画面.宽, 画面.高));
    }

    [Fact]
    public void 原生移动图保留第一次发现格子的真实顺序()
    {
        var 地图 = new 第一阶段战场地图(
            5,
            5,
            Enumerable.Repeat((byte)0, 25).ToArray());
        var 移动图 = 第一阶段原生移动图.建立(
            地图,
            new 坐标(2, 2),
            2,
            [1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1,
             1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1],
            new HashSet<坐标>());

        Assert.Equal(
            [
                new 坐标(2, 2),
                new 坐标(2, 1),
                new 坐标(3, 2),
                new 坐标(2, 3),
                new 坐标(1, 2),
                new 坐标(2, 0),
                new 坐标(3, 1),
                new 坐标(1, 1),
                new 坐标(1, 3),
                new 坐标(0, 2),
                new 坐标(4, 2),
                new 坐标(3, 3),
                new 坐标(2, 4),
            ],
            移动图.发现顺序);
    }

    [Fact]
    public void 同方单位可以穿过但不能作为移动落点()
    {
        var 地图 = new 第一阶段战场地图(
            3,
            1,
            Enumerable.Repeat((byte)0, 3).ToArray());
        byte[] 消耗 =
        [
            1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1,
            1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1,
        ];
        var 中间格 = new 坐标(1, 0);
        var 终点 = new 坐标(2, 0);

        var 同方挡在中间 = 第一阶段原生移动图.建立(
            地图,
            new 坐标(0, 0),
            2,
            消耗,
            new HashSet<坐标> { 中间格 },
            new HashSet<坐标>());

        Assert.Contains(中间格, 同方挡在中间.到达代价.Keys);
        Assert.DoesNotContain(中间格, 同方挡在中间.可停留坐标);
        Assert.Contains(终点, 同方挡在中间.可停留坐标);
        Assert.Equal(
            [new 坐标(0, 0), 中间格, 终点],
            同方挡在中间.取得路径(new 坐标(0, 0), 终点));

        var 对方挡在中间 = 第一阶段原生移动图.建立(
            地图,
            new 坐标(0, 0),
            2,
            消耗,
            new HashSet<坐标> { 中间格 },
            new HashSet<坐标> { 中间格 });
        Assert.DoesNotContain(终点, 对方挡在中间.到达代价.Keys);
    }

    [Fact]
    public void SP按阵营折算正输入且封顶255()
    {
        var 我方 = 建立SP测试单位(战场阵营.我军) with { 原版阵营分类 = 0 };
        var 友军 = 建立SP测试单位(战场阵营.友军) with { 原版阵营分类 = 1 };
        var 敌军 = 建立SP测试单位(战场阵营.敌军) with { 原版阵营分类 = 2 };
        var 援军 = 建立SP测试单位(战场阵营.援军) with { 原版阵营分类 = 3 };

        Assert.Equal(3, 第一阶段行动效果规则.增加SP(我方, 14).SP);
        Assert.Equal(3, 第一阶段行动效果规则.增加SP(友军, 14).SP);
        Assert.Equal(17, 第一阶段行动效果规则.增加SP(敌军, 34).SP);
        Assert.Equal(17, 第一阶段行动效果规则.增加SP(援军, 34).SP);
        Assert.Equal(1, 第一阶段行动效果规则.增加SP(我方, 1).SP);
        Assert.Equal(
            255,
            第一阶段行动效果规则.增加SP(敌军 with { SP = 250 }, 100).SP);
    }

    [Fact]
    public void SP增长门禁只读取4087和4059的低字节且规则不同()
    {
        var 受击目标 = 建立SP测试单位(战场阵营.敌军) with
        {
            原版阵营分类 = 2,
            SP = 10,
        };

        Assert.Equal(
            10,
            第一阶段行动效果规则.增加SP(
                受击目标,
                20,
                原版规则模式4087: 1).SP);
        Assert.Equal(
            20,
            第一阶段行动效果规则.增加SP(
                受击目标,
                20,
                原版规则模式4087: 256).SP);
        Assert.Equal(
            10,
            第一阶段行动效果规则.增加SP(
                受击目标,
                20,
                禁用绝技变量4059: 1).SP);
        Assert.Equal(
            20,
            第一阶段行动效果规则.增加SP(
                受击目标,
                20,
                禁用绝技变量4059: 2).SP);
    }

    [Fact]
    public void 普通伤害目标增加SP时共同服从两个门禁()
    {
        var 目标 = 建立SP测试单位(战场阵营.敌军) with
        {
            原版阵营分类 = 2,
            SP = 0,
        };

        Assert.Equal(6, 第一阶段行动效果规则.增加SP(目标, 12).SP);
        Assert.Equal(
            0,
            第一阶段行动效果规则.增加SP(
                目标,
                12,
                原版规则模式4087: 1).SP);
        Assert.Equal(
            0,
            第一阶段行动效果规则.增加SP(
                目标,
                12,
                禁用绝技变量4059: 1).SP);
    }

    [Fact]
    public void 北冥吸收先抵消招式耗蓝再计算施术者SP输入()
    {
        Assert.Equal(
            100,
            第一阶段招式与物品规则.计算原版扣费后吸收MP(
                施放前MP: 90,
                MP上限: 100,
                实际消耗: 20,
                吸收候选: 50));
        Assert.Equal(
            16,
            第一阶段招式与物品规则.计算原版扣费后吸收MP(
                施放前MP: 20,
                MP上限: 100,
                实际消耗: 8,
                吸收候选: 4));
        Assert.Equal(
            8,
            第一阶段招式与物品规则.计算招式净MP下降SP输入(
                施放前MP: 20,
                施放后MP: 16));
        Assert.Equal(
            0,
            第一阶段招式与物品规则.计算招式净MP下降SP输入(
                施放前MP: 20,
                施放后MP: 20));
        Assert.Equal(
            0,
            第一阶段招式与物品规则.计算招式净MP下降SP输入(
                施放前MP: 20,
                施放后MP: 24));
    }

    [Fact]
    [Trait("类别", "真实模组")]
    public void 北冥实际结算先扣八点再用吸收量填满施法者MP()
    {
        var 模组 = 打开真实模组包()!;
        var 状态 = 建立S00首回合状态(模组);
        var 单位 = 状态.战场.单位.ToArray();
        var 施法位置 = Array.FindIndex(单位, 项 => 战场阵营关系.属于我方(项.阵营));
        var 目标位置 = Array.FindIndex(单位, 项 => 战场阵营关系.属于敌方(项.阵营));
        var 特效 = new 当前版本特殊效果规则(模组);
        var MP上限 = 特效.计算最大MP(
            单位[施法位置],
            状态.队伍与人物.人物[单位[施法位置].静态人物号]);
        Assert.True(MP上限 > 8);
        单位[施法位置] = 单位[施法位置] with
        {
            坐标 = new 坐标(10, 10),
            等级 = 99,
            MP = MP上限 - 1,
            SP = 0,
            武器号 = -1,
            防具号 = -1,
            辅助号 = -1,
            剧情已学招式号 = [22],
        };
        单位[目标位置] = 单位[目标位置] with
        {
            坐标 = new 坐标(10, 9),
            HP = 999,
            MP = 999,
            临时状态 = 单位[目标位置].临时状态
                .Where(项 => 项.名称 != "异常状态位")
                .Append(new 命名整数状态("异常状态位", 0x08))
                .ToArray(),
        };
        状态 = 状态 with { 战场 = 状态.战场 with { 单位 = 单位 } };
        var 规则 = new 第一阶段招式与物品规则(
            模组,
            第一阶段战场地图.读取(模组, 0));

        var 结算 = 规则.施放(
            状态,
            单位[施法位置].记录号,
            22,
            单位[目标位置].记录号);
        var 施放后 = 结算.单位.Single(项 => 项.记录号 == 单位[施法位置].记录号);

        Assert.Equal(MP上限, 施放后.MP);
        Assert.Equal(0, 施放后.SP);
    }

    [Fact]
    public void 人物经验按等级差击倒奖励和150门槛升级()
    {
        var 行动者 = 建立SP测试单位(战场阵营.我军) with
        {
            等级 = 5,
            经验 = 140,
        };
        var 同级目标 = 建立SP测试单位(战场阵营.敌军) with { 等级 = 5 };
        var 高两级目标 = 同级目标 with { 等级 = 7 };

        Assert.Equal(
            6,
            第一阶段行动效果规则.计算人物经验候选(
                行动者,
                同级目标,
                false));
        Assert.Equal(
            38,
            第一阶段行动效果规则.计算人物经验候选(
                行动者,
                同级目标,
                true));
        Assert.Equal(
            42,
            第一阶段行动效果规则.计算人物经验候选(
                行动者,
                高两级目标,
                true));

        var 升级 = 第一阶段行动效果规则.增加人物经验(行动者, 38);
        Assert.Equal(6, 升级.等级);
        Assert.Equal(28, 升级.经验);
        var 带成长 = 行动者 with
        {
            临时状态 = Enumerable.Range(0, 5)
                .Select(位置 => new 命名整数状态(
                    $"{人物长期能力计算器.状态名称前缀}{位置}",
                    40 + 位置))
                .Concat(Enumerable.Range(0, 5).Select(位置 =>
                    new 命名整数状态(
                        $"{人物长期能力计算器.成长状态名称前缀}{位置}",
                        位置 + 1)))
                .ToArray(),
        };
        var 长期能力升级 = 第一阶段行动效果规则.增加人物经验(带成长, 38);
        Assert.Equal(6, 长期能力升级.等级);
        Assert.Equal(
            [41, 43, 45, 47, 49],
            Enumerable.Range(0, 5)
                .Select(位置 => 长期能力升级.临时状态.Single(
                    项 => 项.名称 == $"{人物长期能力计算器.状态名称前缀}{位置}").值)
                .ToArray());
        var 满级 = 第一阶段行动效果规则.增加人物经验(
            行动者 with { 等级 = 98, 经验 = 149 },
            1);
        Assert.Equal(99, 满级.等级);
        Assert.Equal(255, 满级.经验);
        var 已满级 = 第一阶段行动效果规则.增加人物经验(
            行动者 with { 等级 = 99, 经验 = 17 },
            100);
        Assert.Equal(17, 已满级.经验);
    }

    [Fact]
    [Trait("类别", "真实模组")]
    public void 职业二五五普通物理跨两个经验阈值逐级进阶并只提交一次长期账本()
    {
        var 模组 = 打开真实模组包() ?? throw new InvalidOperationException();
        var 战斗 = new 第一阶段战斗控制器(模组);
        var 状态 = 建立S00首回合状态(模组);
        var 原我方 = 状态.战场.单位.First(项 => 战场阵营关系.属于我方(项.阵营));
        var 原同人物 = 状态.战场.单位
            .Where(项 => 战场阵营关系.属于我方(项.阵营))
            .Skip(1)
            .First();
        var 原敌方 = 状态.战场.单位.First(项 => 战场阵营关系.属于敌方(项.阵营));
        var 长期缓存 = Enumerable.Range(0, 5)
            .SelectMany(位置 => new[]
            {
                new 命名整数状态($"{人物长期能力计算器.状态名称前缀}{位置}", 100),
                new 命名整数状态($"{人物长期能力计算器.成长状态名称前缀}{位置}", 3),
            })
            .Append(new 命名整数状态("双倍经验倒数", 3))
            .ToArray();
        var 攻击者 = 原我方 with
        {
            记录号 = 0,
            静态人物号 = 0,
            阵营 = 战场阵营.我军,
            坐标 = new 坐标(10, 10),
            HP = 1000,
            MP = 100,
            可以行动 = true,
            职业号 = 255,
            等级 = 39,
            经验 = 149,
            武器号 = 0,
            武器等级 = 3,
            武器经验 = 11,
            防具号 = 60,
            防具等级 = 4,
            防具经验 = 13,
            辅助号 = 60,
            辅助等级 = 2,
            辅助经验 = 17,
            原版活动类型 = 2,
            原版阵营分类 = 0,
            临时状态 = 长期缓存,
        };
        var 同人物单位 = 攻击者 with
        {
            记录号 = 原同人物.记录号,
            坐标 = 原同人物.坐标,
            阵营 = 战场阵营.友军,
            可以行动 = false,
            临时状态 = 长期缓存
                .Append(new 命名整数状态("同人物记录局部哨兵", 31415))
                .ToArray(),
        };
        var 目标 = 原敌方 with
        {
            记录号 = 35,
            静态人物号 = 1,
            坐标 = new 坐标(10, 9),
            HP = 1,
            MP = 0,
            可以行动 = false,
            职业号 = 0,
            等级 = 99,
            武器号 = -1,
            防具号 = -1,
            辅助号 = -1,
            原版活动类型 = 2,
            原版阵营分类 = 2,
        };
        var 人物 = 状态.队伍与人物.人物.ToArray();
        人物[0] = 人物[0] with
        {
            加入状态 = 人物加入状态.已加入,
            职业号 = 255,
            等级 = 39,
            经验 = 149,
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
        var 地图 = 第一阶段战场地图.读取(模组, 状态.战场.地图号);
        var 单位 = new[] { 攻击者, 同人物单位, 目标 };
        状态 = 状态 with
        {
            队伍与人物 = new 队伍与人物状态([0], 人物),
            战场 = 状态.战场 with
            {
                当前阵营 = 战场阵营.我军,
                阶段 = "等待玩家行动",
                单位 = 单位,
                原版地图占用表 = 建立正式占用表(地图, 单位),
                临时全局值 = 状态.战场.临时全局值
                    .Where(项 => 项.名称 != "敌方主将人物号")
                    .Append(new 命名整数状态("敌方主将人物号", 目标.静态人物号))
                    .ToArray(),
            },
            随机数 = 状态.随机数 with
            {
                当前回合概率表 = Enumerable.Repeat(1, 200).ToArray(),
                我方表位置 = 0,
                敌方表位置 = 0,
                当前使用方 = 战场阵营.我军,
            },
        };
        var 输入JSON = 模组包Json.序列化(状态);
        var 动作 = new 玩家战斗动作(
            攻击者.记录号,
            攻击者.坐标,
            玩家战斗动作类型.普通攻击,
            目标.记录号);

        var 结果 = 战斗.执行玩家动作(状态, 动作);
        var 重复结果 = new 第一阶段战斗控制器(模组).执行玩家动作(
            模组包Json.反序列化<游戏状态>(输入JSON),
            动作);
        var 同人物结果 = 结果.战场.单位
            .Where(项 => 项.静态人物号 == 攻击者.静态人物号)
            .OrderBy(项 => 项.记录号)
            .ToArray();
        var 新人物 = 结果.队伍与人物.人物[0];
        var 新同人物单位 = 同人物结果.Single(项 => 项.记录号 == 同人物单位.记录号);

        Assert.Equal(2, 同人物结果.Length);
        foreach (var 新单位 in 同人物结果)
        {
            Assert.Equal((1, 41, 145), (新单位.职业号, 新单位.等级, 新单位.经验));
            Assert.Equal((10, 5, byte.MaxValue), (新单位.武器号, 新单位.武器等级, 新单位.武器经验));
            Assert.Equal((58, 5, byte.MaxValue), (新单位.防具号, 新单位.防具等级, 新单位.防具经验));
            Assert.Equal((60, 2, 17), (新单位.辅助号, 新单位.辅助等级, 新单位.辅助经验));
            Assert.Equal(
                [104, 104, 104, 105, 103],
                Enumerable.Range(0, 5)
                    .Select(位置 => 新单位.临时状态.Single(
                        项 => 项.名称 == $"{人物长期能力计算器.状态名称前缀}{位置}").值)
                .ToArray());
        }
        Assert.Equal(同人物单位.记录号, 新同人物单位.记录号);
        Assert.Equal(同人物单位.坐标, 新同人物单位.坐标);
        Assert.Equal(同人物单位.可以行动, 新同人物单位.可以行动);
        Assert.Equal(同人物单位.阵营, 新同人物单位.阵营);
        Assert.Equal(
            31415,
            新同人物单位.临时状态.Single(项 => 项.名称 == "同人物记录局部哨兵").值);
        Assert.DoesNotContain(攻击者.临时状态, 项 => 项.名称 == "同人物记录局部哨兵");
        Assert.Equal(
            同人物单位.记录号,
            原版战场占用表规则.读取(
                结果.战场.原版地图占用表,
                地图.宽,
                地图.高,
                同人物单位.坐标));
        Assert.Equal((1, 41, 145), (新人物.职业号, 新人物.等级, 新人物.经验));
        Assert.Equal((10, 5, byte.MaxValue), (新人物.武器.物品号, 新人物.武器.等级, 新人物.武器.经验));
        Assert.Equal((58, 5, byte.MaxValue), (新人物.防具.物品号, 新人物.防具.等级, 新人物.防具.经验));
        Assert.Equal((60, 2, 17), (新人物.辅助.物品号, 新人物.辅助.等级, 新人物.辅助.经验));
        Assert.Equal((1021U, (byte)104), (新人物.长期HP, 新人物.长期MP));
        Assert.Equal(
            [104, 104, 104, 105, 103],
            Enumerable.Range(0, 5)
                .Select(位置 => 人物长期能力计算器.读取人物长期值(新人物, 位置))
                .ToArray());
        var 收尾 = Assert.IsType<战场动作收尾状态>(结果.战场.动作收尾);
        Assert.Equal(战场动作收尾入口.玩家动作完成, 收尾.入口);
        Assert.Equal(战场动作收尾阶段.首次S事件扫描, 收尾.阶段);
        Assert.Equal(攻击者.记录号, 收尾.主行动者记录号);
        Assert.Equal(1948242665U, 结果.随机数.全局随机状态);
        Assert.Equal(Enumerable.Repeat(1, 200), 结果.随机数.当前回合概率表);
        Assert.Equal(2, 结果.随机数.我方表位置);
        Assert.Equal(0, 结果.随机数.敌方表位置);
        Assert.Equal(战场阵营.我军, 结果.随机数.当前使用方);
        Assert.Equal(209, 结果.随机数.随机消耗序号);
        Assert.Equal("主动第二轮后连续判定", 结果.随机数.当前动作);
        Assert.Equal(1, 结果.随机数.攻击轮次);
        Assert.Equal(new 坐标(10, 9), 结果.随机数.目标位置);
        Assert.Equal(0, 结果.随机数.概率来源阶段);
        Assert.Equal(结果.随机数.全局随机状态, 重复结果.随机数.全局随机状态);
        Assert.Equal(结果.随机数.当前回合概率表, 重复结果.随机数.当前回合概率表);
        Assert.Equal(结果.随机数.我方表位置, 重复结果.随机数.我方表位置);
        Assert.Equal(结果.随机数.敌方表位置, 重复结果.随机数.敌方表位置);
        Assert.Equal(结果.随机数.当前使用方, 重复结果.随机数.当前使用方);
        Assert.Equal(结果.随机数.随机消耗序号, 重复结果.随机数.随机消耗序号);
        Assert.Equal(结果.随机数.当前动作, 重复结果.随机数.当前动作);
        Assert.Equal(结果.随机数.攻击轮次, 重复结果.随机数.攻击轮次);
        Assert.Equal(结果.随机数.目标位置, 重复结果.随机数.目标位置);
        Assert.Equal(结果.随机数.概率来源阶段, 重复结果.随机数.概率来源阶段);
    }

    [Fact]
    [Trait("类别", "真实模组")]
    public void 职业二五五六十级复核后才把本场武器经验写入新默认武器()
    {
        var 模组 = 打开真实模组包() ?? throw new InvalidOperationException();
        var 战斗 = new 第一阶段战斗控制器(模组);
        var 状态 = 建立S00首回合状态(模组);
        var 原我方 = 状态.战场.单位.First(项 => 战场阵营关系.属于我方(项.阵营));
        var 原敌方 = 状态.战场.单位.First(项 => 战场阵营关系.属于敌方(项.阵营));
        var 长期缓存 = Enumerable.Range(0, 5)
            .SelectMany(位置 => new[]
            {
                new 命名整数状态($"{人物长期能力计算器.状态名称前缀}{位置}", 100),
                new 命名整数状态($"{人物长期能力计算器.成长状态名称前缀}{位置}", 3),
            })
            .ToArray();
        var 攻击者 = 原我方 with
        {
            记录号 = 0,
            静态人物号 = 0,
            阵营 = 战场阵营.我军,
            坐标 = new 坐标(10, 10),
            HP = 1000,
            MP = 100,
            可以行动 = true,
            职业号 = 255,
            等级 = 59,
            经验 = 149,
            武器号 = 0,
            武器等级 = 3,
            武器经验 = 11,
            防具号 = 60,
            防具等级 = 4,
            防具经验 = 13,
            辅助号 = 60,
            辅助等级 = 2,
            辅助经验 = 17,
            原版活动类型 = 2,
            原版阵营分类 = 0,
            临时状态 = 长期缓存,
        };
        var 目标 = 原敌方 with
        {
            记录号 = 35,
            静态人物号 = 1,
            坐标 = new 坐标(10, 9),
            HP = 1,
            MP = 0,
            可以行动 = false,
            职业号 = 0,
            等级 = 99,
            武器号 = -1,
            防具号 = -1,
            辅助号 = -1,
            原版活动类型 = 2,
            原版阵营分类 = 2,
        };
        var 人物 = 状态.队伍与人物.人物.ToArray();
        人物[0] = 人物[0] with
        {
            加入状态 = 人物加入状态.已加入,
            职业号 = 255,
            等级 = 59,
            经验 = 149,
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
        var 地图 = 第一阶段战场地图.读取(模组, 状态.战场.地图号);
        var 单位 = new[] { 攻击者, 目标 };
        状态 = 状态 with
        {
            队伍与人物 = new 队伍与人物状态([0], 人物),
            战场 = 状态.战场 with
            {
                当前阵营 = 战场阵营.我军,
                阶段 = "等待玩家行动",
                单位 = 单位,
                原版地图占用表 = 建立正式占用表(地图, 单位),
                临时全局值 = 状态.战场.临时全局值
                    .Where(项 => 项.名称 != "敌方主将人物号")
                    .Append(new 命名整数状态("敌方主将人物号", 目标.静态人物号))
                    .ToArray(),
            },
            随机数 = 状态.随机数 with
            {
                当前回合概率表 = Enumerable.Repeat(1, 200).ToArray(),
                我方表位置 = 0,
                敌方表位置 = 0,
                当前使用方 = 战场阵营.我军,
            },
        };

        var 结果 = 战斗.执行玩家动作(
            状态,
            new 玩家战斗动作(
                攻击者.记录号,
                攻击者.坐标,
                玩家战斗动作类型.普通攻击,
                目标.记录号));
        var 新单位 = 结果.战场.单位.Single(项 => 项.记录号 == 攻击者.记录号);
        var 新人物 = 结果.队伍与人物.人物[0];

        // 59级对99级主将：2×40+6+48=134，149+134跨一次阈值后余133。
        Assert.Equal((1, 60, 133), (新单位.职业号, 新单位.等级, 新单位.经验));
        Assert.Equal((1, 60, 133), (新人物.职业号, 新人物.等级, 新人物.经验));
        Assert.Equal((11, 4, 5), (新单位.武器号, 新单位.武器等级, 新单位.武器经验));
        Assert.Equal((11, 4, 5), (新人物.武器.物品号, 新人物.武器.等级, 新人物.武器.经验));
        var 收尾 = Assert.IsType<战场动作收尾状态>(结果.战场.动作收尾);
        Assert.Equal(战场动作收尾入口.玩家动作完成, 收尾.入口);
        Assert.Equal(战场动作收尾阶段.首次S事件扫描, 收尾.阶段);
        Assert.Equal(攻击者.记录号, 收尾.主行动者记录号);
        Assert.Equal(1948242665U, 结果.随机数.全局随机状态);
        Assert.Equal(Enumerable.Repeat(1, 200), 结果.随机数.当前回合概率表);
        Assert.Equal(2, 结果.随机数.我方表位置);
        Assert.Equal(0, 结果.随机数.敌方表位置);
        Assert.Equal(战场阵营.我军, 结果.随机数.当前使用方);
        Assert.Equal(209, 结果.随机数.随机消耗序号);
        Assert.Equal("主动第二轮后连续判定", 结果.随机数.当前动作);
        Assert.Equal(1, 结果.随机数.攻击轮次);
        Assert.Equal(new 坐标(10, 9), 结果.随机数.目标位置);
        Assert.Equal(0, 结果.随机数.概率来源阶段);
    }

    [Theory]
    [InlineData(10, 20, 50, 3)]
    [InlineData(10, 40, 100, 3)]
    [InlineData(20, 20, 10, 3)]
    [InlineData(21, 20, 10, 2)]
    [InlineData(22, 20, 9, 2)]
    [InlineData(30, 20, 5, 2)]
    public void 职业绝技人物和武器经验基础按内部招式67的分类1公式(
        int 施术等级,
        int 目标等级,
        int 人物经验,
        int 武器经验)
    {
        Assert.Equal(
            人物经验,
            第一阶段战斗控制器.计算职业绝技人物经验基础(施术等级, 目标等级));
        Assert.Equal(
            武器经验,
            第一阶段战斗控制器.计算职业绝技武器经验基础(施术等级, 目标等级));
    }

    [Fact]
    public void 先天功生效期内人物经验翻倍()
    {
        var 单位 = 建立SP测试单位(战场阵营.我军) with
        {
            经验 = 10,
            临时状态 = [new 命名整数状态("双倍经验倒数", 3)],
        };

        var 结果 = 第一阶段行动效果规则.增加人物经验(单位, 20);

        Assert.Equal(50, 结果.经验);

        var 非我军分类 = 第一阶段行动效果规则.增加人物经验(
            单位 with { 原版阵营分类 = 5 },
            20);
        Assert.Equal(30, 非我军分类.经验);
    }

    [Fact]
    public void 经验宝物加成和先天功会按顺序共同生效()
    {
        var 单位 = 建立SP测试单位(战场阵营.我军) with
        {
            经验 = 10,
            临时状态 = [new 命名整数状态("双倍经验倒数", 3)],
        };

        var 结果 = 第一阶段行动效果规则.增加人物经验(单位, 20, 50);

        Assert.Equal(70, 结果.经验);
        Assert.Equal(7, 第一阶段行动效果规则.增加SP(单位 with { SP = 0 }, 14, true).SP);
    }

    [Fact]
    public void 每回合人物经验不会被先天功加倍()
    {
        var 单位 = 建立SP测试单位(战场阵营.我军) with
        {
            经验 = 10,
            临时状态 = [new 命名整数状态("双倍经验倒数", 3)],
        };

        var 结果 = 第一阶段行动效果规则.增加人物经验(
            单位,
            3,
            50,
            允许先天功加倍: false);

        Assert.Equal(14, 结果.经验);
    }

    [Fact]
    public void 每回合两项HP百分比各自取整后再相加()
    {
        Assert.Equal(33, 第一阶段行动效果规则.计算分项百分比恢复(99, 10, 25));
        Assert.Equal(35, 第一阶段行动效果规则.计算分项百分比恢复(100, 10, 25));
    }

    [Fact]
    public void 自动能力只在回落到正常或更低时重新上升()
    {
        var 单项 = Enumerable.Range(0, 6)
            .Select(位置 => new 命名整数状态($"能力档:{位置}", 位置 == 0 ? 4 : 3))
            .ToArray();
        var 单项结果 = 第一阶段行动效果规则.应用自动能力上升(单项, 1);
        Assert.Equal(4, 单项结果.Single(项 => 项.名称 == "能力档:0").值);

        var 全高 = Enumerable.Range(0, 6)
            .Select(位置 => new 命名整数状态($"能力档:{位置}", 位置 % 3 + 4))
            .ToArray();
        var 全高结果 = 第一阶段行动效果规则.应用自动能力上升(全高, 63);
        Assert.Equal([4, 5, 6, 4, 5, 6], 全高结果.Select(项 => 项.值));

        var 一项正常 = 全高
            .Select((项, 位置) => 位置 == 3 ? 项 with { 值 = 3 } : 项)
            .ToArray();
        var 整体触发结果 = 第一阶段行动效果规则.应用自动能力上升(一项正常, 63);
        Assert.All(整体触发结果, 项 => Assert.Equal(6, 项.值));
    }

    [Fact]
    [Trait("类别", "真实模组")]
    public void 每回合装备经验会真正升级且空槽不积累经验()
    {
        var 模组 = 打开真实模组包()!;
        var 普通物品号 = Enumerable.Range(0, 模组.物品.Count)
            .First(编号 => 模组.物品[编号].宝物图鉴标记 == 0);
        var 宝物号 = Enumerable.Range(0, 模组.物品.Count)
            .First(编号 => 模组.物品[编号].宝物图鉴标记 != 0);
        var 单位 = 建立SP测试单位(战场阵营.我军) with
        {
            武器号 = 普通物品号,
            武器等级 = 4,
            武器经验 = 99,
            防具号 = 宝物号,
            防具等级 = 8,
            防具经验 = 199,
        };

        var 结果 = 第一阶段行动效果规则.增加每回合装备经验(模组, 单位, 1, 1);
        Assert.Equal((5, 255), (结果.武器等级, 结果.武器经验));
        Assert.Equal((9, 255), (结果.防具等级, 结果.防具经验));

        var 空槽 = 第一阶段行动效果规则.增加每回合装备经验(
            模组,
            单位 with { 武器号 = -1, 武器经验 = 77 },
            30,
            0);
        Assert.Equal(77, 空槽.武器经验);
    }

    [Fact]
    [Trait("类别", "真实模组")]
    public void 人物词条五十不会凭空增加每回合MP恢复()
    {
        var 模组 = 打开真实模组包()!;
        var 人物运行 = 新游戏状态工厂.建立(模组, Guid.NewGuid(), DateTimeOffset.UnixEpoch)
            .队伍与人物.人物;
        var 基础 = 建立SP测试单位(战场阵营.我军) with
        {
            记录号 = 0,
            静态人物号 = 0,
            原版活动类型 = 2,
            原版阵营分类 = 0,
            MP = 0,
            武器号 = -1,
            防具号 = -1,
            辅助号 = -1,
        };
        var 普通结果 = 第一阶段行动效果规则.处理阵营阶段后半段(
            模组,
            null,
            [基础 with { 职业号 = 0 }],
            处理我方: true,
            人物运行: 人物运行);
        var 词条五十结果 = 第一阶段行动效果规则.处理阵营阶段后半段(
            模组,
            null,
            [基础 with { 职业号 = 38 }],
            处理我方: true,
            人物运行: 人物运行);

        Assert.Equal(普通结果[0].MP, 词条五十结果[0].MP);
    }

    [Fact]
    [Trait("类别", "真实模组")]
    public void 侠客神功按记录区间递减且结束时固定恢复敌军内部分类()
    {
        var 模组 = 打开真实模组包();
        if (模组 is null)
        {
            return;
        }

        var 随机数 = new 随机数状态(
            0,
            Enumerable.Repeat(50, 200).ToArray(),
            0,
            0,
            战场阵营.我军,
            0,
            null,
            0,
            null);
        var 人物运行 = 新游戏状态工厂.建立(模组, Guid.NewGuid(), DateTimeOffset.UnixEpoch)
            .队伍与人物.人物;
        var 受控 = 建立SP测试单位(战场阵营.我军) with
        {
            记录号 = 65,
            阵营 = 战场阵营.我军,
            原版活动类型 = 2,
            原版阵营分类 = 5,
            原版AI分类 = 3,
            临时状态 =
            [
                new 命名整数状态("受控倒数", 2),
            ],
        };

        var 错误阶段 = 第一阶段行动效果规则.处理阵营阶段开始(
            模组,
            [受控],
            随机数,
            处理我方: true,
            人物运行: 人物运行);
        Assert.Equal(2, 错误阶段.单位[0].临时状态.Single(项 => 项.名称 == "受控倒数").值);

        var 第一次 = 第一阶段行动效果规则.处理阵营阶段开始(
            模组,
            错误阶段.单位,
            错误阶段.随机数 with { 当前使用方 = 战场阵营.敌军, 概率来源阶段 = 1 },
            处理我方: false,
            人物运行: 人物运行);
        var 第一次单位 = 第一次.单位[0];
        Assert.Equal(战场阵营.我军, 第一次单位.阵营);
        Assert.Equal(1, 第一次单位.临时状态.Single(项 => 项.名称 == "受控倒数").值);
        Assert.Equal(3, 第一次单位.原版AI分类);
        Assert.Equal(随机数.敌方表位置, 第一次.随机数.敌方表位置);

        var 第二次 = 第一阶段行动效果规则.处理阵营阶段开始(
            模组,
            第一次.单位,
            第一次.随机数,
            处理我方: false,
            人物运行: 人物运行);
        var 第二次单位 = 第二次.单位[0];
        Assert.Equal(战场阵营.敌军, 第二次单位.阵营);
        Assert.DoesNotContain(第二次单位.临时状态, 项 => 项.名称 == "受控倒数");
        Assert.Equal(2, 第二次单位.原版阵营分类);
        Assert.Equal(1, 第二次单位.原版AI分类);
        Assert.Equal((随机数.敌方表位置 + 1) % 100, 第二次.随机数.敌方表位置);
    }

    [Fact]
    [Trait("类别", "真实模组")]
    public void 先天功倒数一才按反向边界抽签且非活动单位不处理()
    {
        var 模组 = 打开真实模组包()!;
        var 单位 = 建立SP测试单位(战场阵营.我军) with
        {
            记录号 = 1,
            原版活动类型 = 2,
            原版阵营分类 = 0,
            临时状态 = [new 命名整数状态("双倍经验倒数", 1)],
        };
        var 结束率 = 模组.DATA.人物[单位.静态人物号].士气 > 50
            ? 10
            : 60 - 模组.DATA.人物[单位.静态人物号].士气;
        var 成功下界 = 100 - 结束率;
        var 概率表 = Enumerable.Repeat(50, 200).ToArray();
        概率表[0] = Math.Max(1, 成功下界 - 1);
        概率表[1] = 成功下界;
        var 随机数 = new 随机数状态(
            0,
            概率表,
            0,
            0,
            战场阵营.我军,
            0,
            null,
            0,
            null);

        var 人物运行 = 新游戏状态工厂.建立(模组, Guid.NewGuid(), DateTimeOffset.UnixEpoch)
            .队伍与人物.人物;
        var 失败 = 第一阶段行动效果规则.处理阵营阶段开始(
            模组,
            [单位],
            随机数,
            处理我方: true,
            人物运行: 人物运行);
        Assert.Equal(1, 失败.单位[0].临时状态.Single(项 => 项.名称 == "双倍经验倒数").值);
        Assert.Equal(1, 失败.随机数.我方表位置);

        var 成功 = 第一阶段行动效果规则.处理阵营阶段开始(
            模组,
            失败.单位,
            失败.随机数,
            处理我方: true,
            人物运行: 人物运行);
        Assert.DoesNotContain(成功.单位[0].临时状态, 项 => 项.名称 == "双倍经验倒数");
        Assert.Equal(2, 成功.随机数.我方表位置);

        var 隐藏 = 单位 with { 原版活动类型 = 1 };
        var 跳过 = 第一阶段行动效果规则.处理阵营阶段开始(
            模组,
            [隐藏],
            随机数,
            处理我方: true,
            人物运行: 人物运行);
        Assert.Equal(1, 跳过.单位[0].临时状态.Single(项 => 项.名称 == "双倍经验倒数").值);
        Assert.Equal(0, 跳过.随机数.我方表位置);
    }

    [Fact]
    [Trait("类别", "真实模组")]
    public void 阶段概率读取人物运行士气而不是DATA初始值()
    {
        var 模组 = 打开真实模组包()!;
        var 单位 = 建立SP测试单位(战场阵营.我军) with
        {
            记录号 = 1,
            静态人物号 = 0,
            原版活动类型 = 2,
            原版阵营分类 = 0,
            临时状态 =
            [
                new 命名整数状态("异常状态位", 0x02),
                new 命名整数状态("能力档:0", 0),
            ],
        };
        Assert.NotEqual(100, 模组.DATA.人物[单位.静态人物号].士气);

        var 初始人物 = 新游戏状态工厂.建立(
            模组,
            Guid.Parse("82222222-2222-2222-2222-222222222222"),
            new DateTimeOffset(2026, 8, 7, 12, 0, 0, TimeSpan.Zero))
            .队伍与人物.人物;
        var 运行人物 = 初始人物
            .Select(项 => 项.静态人物号 == 单位.静态人物号
                ? 项 with { 士气 = 100 }
                : 项)
            .ToArray();
        var 概率表 = Enumerable.Repeat(99, 200).ToArray();
        var 随机数 = new 随机数状态(
            0,
            概率表,
            0,
            0,
            战场阵营.我军,
            0,
            null,
            0,
            null);

        var 结果 = 第一阶段行动效果规则.处理阵营阶段前半段(
            模组,
            [单位],
            随机数,
            处理我方: true,
            运行人物);

        Assert.Equal(0, 结果.单位[0].临时状态.Single(项 => 项.名称 == "异常状态位").值);
        Assert.Equal(3, 结果.单位[0].临时状态.Single(项 => 项.名称 == "能力档:0").值);
        Assert.Equal(1, 结果.随机数.我方表位置);
    }

    [Fact]
    [Trait("类别", "真实模组")]
    public void 千年冰蚕会清除异常并按原版逐级恢复下降能力()
    {
        var 模组 = 打开真实模组包();
        if (模组 is null)
        {
            return;
        }

        var 主角 = 建立SP测试单位(战场阵营.我军) with
        {
            记录号 = 1,
            原版活动类型 = 2,
            原版阵营分类 = 0,
            辅助号 = 151,
            临时状态 =
            [
                new 命名整数状态("异常状态位", 0x1E),
                new 命名整数状态("能力档:0", 0),
                new 命名整数状态("能力档:1", 2),
            ],
        };
        var 随机数 = new 随机数状态(
            0,
            Enumerable.Repeat(50, 200).ToArray(),
            0,
            0,
            战场阵营.我军,
            0,
            null,
            0,
            null);

        var 结果 = 第一阶段行动效果规则.处理阵营阶段开始(
            模组,
            [主角],
            随机数,
            处理我方: true,
            人物运行: 新游戏状态工厂.建立(模组, Guid.NewGuid(), DateTimeOffset.UnixEpoch)
                .队伍与人物.人物);
        主角 = 结果.单位[0];

        Assert.Equal(0, 主角.临时状态.Single(项 => 项.名称 == "异常状态位").值);
        Assert.Equal(3, 主角.临时状态.Single(项 => 项.名称 == "能力档:0").值);
        Assert.Equal(3, 主角.临时状态.Single(项 => 项.名称 == "能力档:1").值);
        Assert.Equal((随机数.我方表位置 + 3) % 100, 结果.随机数.我方表位置);
        Assert.Equal(随机数.敌方表位置, 结果.随机数.敌方表位置);
    }

    [Fact]
    [Trait("类别", "真实模组")]
    public void 阶段中毒至少留一血并清零对方累计受击次数()
    {
        var 模组 = 打开真实模组包()!;
        var 我方 = 建立SP测试单位(战场阵营.我军) with
        {
            记录号 = 1,
            HP = 3,
            原版活动类型 = 1,
            原版阵营分类 = 0,
            累计受击次数 = 4,
            临时状态 = [new 命名整数状态("异常状态位", 0x10)],
        };
        var 敌方 = 建立SP测试单位(战场阵营.敌军) with
        {
            记录号 = 65,
            原版阵营分类 = 2,
            累计受击次数 = 7,
        };

        var 清零后 = 第一阶段行动效果规则.清零对方累计受击次数([我方, 敌方], 处理我方: true);
        Assert.Equal(4, 清零后[0].累计受击次数);
        Assert.Equal(0, 清零后[1].累计受击次数);

        var 结算后 = 第一阶段行动效果规则.处理阵营阶段后半段(
            模组,
            null,
            清零后,
            处理我方: true,
            人物运行: 新游戏状态工厂.建立(模组, Guid.NewGuid(), DateTimeOffset.UnixEpoch)
                .队伍与人物.人物);
        Assert.Equal(1, 结算后[0].HP);
    }

    [Fact]
    [Trait("类别", "真实模组")]
    public void 阶段特殊职业按相邻友军恢复HPMP并写能力档()
    {
        var 模组 = 打开真实模组包()!;
        var 随机数 = new 随机数状态(
            0,
            Enumerable.Repeat(50, 200).ToArray(),
            0,
            0,
            战场阵营.我军,
            0,
            null,
            0,
            null);
        var 目标 = 建立SP测试单位(战场阵营.我军) with
        {
            记录号 = 0,
            坐标 = new 坐标(4, 4),
            HP = 1,
            MP = 0,
            原版活动类型 = 2,
            原版阵营分类 = 0,
        };
        var 施术者 = 建立SP测试单位(战场阵营.我军) with
        {
            记录号 = 1,
            坐标 = new 坐标(5, 4),
            职业号 = 32,
            等级 = 20,
            原版活动类型 = 2,
            原版阵营分类 = 0,
        };
        var 特殊效果 = new 当前版本特殊效果规则(模组);
        var 人物运行 = 新游戏状态工厂.建立(模组, Guid.NewGuid(), DateTimeOffset.UnixEpoch)
            .队伍与人物.人物;
        var HP结果 = 第一阶段行动效果规则.处理阵营阶段前半段(
            模组,
            [目标, 施术者],
            随机数,
            处理我方: true,
            人物运行: 人物运行);
        Assert.Equal(
            Math.Min(
                特殊效果.计算最大HP(目标, 人物运行[目标.静态人物号]),
                目标.HP + 特殊效果.计算最大HP(目标, 人物运行[目标.静态人物号]) * 10 / 100),
            HP结果.单位[0].HP);

        var 能力结果 = 第一阶段行动效果规则.处理阵营阶段前半段(
            模组,
            [目标, 施术者 with { 职业号 = 53 }],
            随机数,
            处理我方: true,
            人物运行: 人物运行);
        Assert.Equal(6, 能力结果.单位[0].临时状态.Single(项 => 项.名称 == "能力档:4").值);

        var 内力职业 = Enumerable.Range(0, 模组.DATA.职业详细.Count)
            .First(编号 => 第一阶段普通物理规则.职业转兵种系(编号) == 22);
        var MP结果 = 第一阶段行动效果规则.处理阵营阶段前半段(
            模组,
            [目标, 施术者 with { 职业号 = 内力职业 }],
            随机数,
            处理我方: true,
            人物运行: 人物运行);
        Assert.Equal(
            Math.Min(特殊效果.计算最大MP(目标, 人物运行[目标.静态人物号]), (施术者.等级 + 10) / 10),
            MP结果.单位[0].MP);
    }

    [Fact]
    [Trait("类别", "真实模组")]
    public void 阶段特殊职业按动态阵营组筛选相邻目标()
    {
        var 模组 = 打开真实模组包()!;
        var 随机数 = new 随机数状态(
            0,
            Enumerable.Repeat(50, 200).ToArray(),
            0,
            0,
            战场阵营.敌军,
            0,
            null,
            0,
            null);
        var 施术者 = 建立SP测试单位(战场阵营.敌军) with
        {
            记录号 = 36,
            坐标 = new 坐标(5, 4),
            职业号 = 32,
            原版活动类型 = 2,
            原版阵营分类 = 2,
        };
        var 原目标 = 建立SP测试单位(战场阵营.敌军) with
        {
            记录号 = 35,
            坐标 = new 坐标(4, 4),
            HP = 1,
            原版活动类型 = 2,
            原版阵营分类 = 3,
        };
        var 人物运行 = 新游戏状态工厂.建立(模组, Guid.NewGuid(), DateTimeOffset.UnixEpoch)
            .队伍与人物.人物;

        var 同组结果 = 第一阶段行动效果规则.处理阵营阶段前半段(
            模组,
            [原目标, 施术者],
            随机数,
            处理我方: false,
            人物运行: 人物运行);
        Assert.True(同组结果.单位[0].HP > 原目标.HP);

        var 拆组目标 = 原目标 with { 阵营 = 战场阵营.援军 };
        var 拆组结果 = 第一阶段行动效果规则.处理阵营阶段前半段(
            模组,
            [拆组目标, 施术者],
            随机数,
            处理我方: false,
            人物运行: 人物运行);
        Assert.Equal(拆组目标.HP, 拆组结果.单位[0].HP);
    }

    [Fact]
    [Trait("类别", "真实模组")]
    public void 千年冰蚕解除混乱时不消费概率表()
    {
        var 模组 = 打开真实模组包();
        if (模组 is null)
        {
            return;
        }

        var 控制器 = new 第一阶段战斗控制器(模组);
        var 状态 = 建立S00首回合状态(模组);
        var 单位 = 状态.战场.单位.First(项 => 战场阵营关系.属于我方(项.阵营)) with
        {
            辅助号 = 151,
            临时状态 = [new 命名整数状态("异常状态位", 0x08)],
        };

        var 结果 = 第一阶段行动效果规则.处理阵营阶段开始(
            模组,
            [单位],
            状态.随机数,
            处理我方: true,
            人物运行: 状态.队伍与人物.人物);

        Assert.Equal(0, 结果.单位[0].临时状态.Single(项 => 项.名称 == "异常状态位").值 & 0x08);
        Assert.Equal(状态.随机数.我方表位置, 结果.随机数.我方表位置);
        Assert.Equal(状态.随机数.敌方表位置, 结果.随机数.敌方表位置);
    }

    [Fact]
    [Trait("类别", "真实模组")]
    public void 神仙姐姐邻接净化会整组清除异常且零随机消费()
    {
        var 模组 = 打开真实模组包()!;
        var 控制器 = new 第一阶段战斗控制器(模组);
        var 状态 = 建立S00首回合状态(模组);
        var 我方 = 状态.战场.单位.Where(项 => 战场阵营关系.属于我方(项.阵营)).Take(2).ToArray();
        var 神仙姐姐职业 = Enumerable.Range(0, 模组.DATA.职业详细.Count)
            .First(编号 => 第一阶段普通物理规则.职业转兵种系(编号) == 37);
        var 目标 = 我方[0] with
        {
            坐标 = new 坐标(8, 8),
            辅助号 = -1,
            临时状态 = [new 命名整数状态("异常状态位", 0x1E)],
        };
        var 邻居 = 我方[1] with
        {
            坐标 = new 坐标(9, 8),
            职业号 = 神仙姐姐职业,
            辅助号 = -1,
            临时状态 = [],
        };

        var 结果 = 第一阶段行动效果规则.处理阵营阶段开始(
            模组,
            [目标, 邻居],
            状态.随机数,
            处理我方: true,
            人物运行: 状态.队伍与人物.人物);

        Assert.Equal(0, 结果.单位[0].临时状态.Single(项 => 项.名称 == "异常状态位").值 & 0x1E);
        Assert.Equal(状态.随机数.我方表位置, 结果.随机数.我方表位置);
        Assert.Equal(状态.随机数.敌方表位置, 结果.随机数.敌方表位置);
    }

    [Fact]
    [Trait("类别", "真实模组")]
    public void 能力上升档四按原版反向概率模式解除()
    {
        var 模组 = 打开真实模组包()!;
        var 控制器 = new 第一阶段战斗控制器(模组);
        var 状态 = 建立S00首回合状态(模组);
        var 人物号 = Enumerable.Range(0, 模组.DATA.人物.Count)
            .First(编号 => 模组.DATA.人物[编号].士气 > 50);
        var 单位 = 状态.战场.单位.First(项 => 战场阵营关系.属于我方(项.阵营)) with
        {
            静态人物号 = 人物号,
            辅助号 = -1,
            临时状态 = [new 命名整数状态("能力档:0", 4)],
        };
        var 概率表 = 状态.随机数.当前回合概率表.ToArray();
        概率表[0] = 5;
        var 随机数 = 状态.随机数 with
        {
            当前回合概率表 = 概率表,
            我方表位置 = 0,
            当前使用方 = 战场阵营.我军,
        };

        var 结果 = 第一阶段行动效果规则.处理阵营阶段开始(
            模组,
            [单位],
            随机数,
            处理我方: true,
            人物运行: 状态.队伍与人物.人物);

        Assert.Equal(4, 结果.单位[0].临时状态.Single(项 => 项.名称 == "能力档:0").值);
        Assert.Equal(1, 结果.随机数.我方表位置);
    }

    [Fact]
    [Trait("类别", "真实模组")]
    public void 凌波微步先选十一点预算落点成功后才扣MP并结束行动()
    {
        var 模组 = 打开真实模组包();
        if (模组 is null)
        {
            return;
        }

        var 控制器 = new 第一阶段战斗控制器(模组);
        var 状态 = 建立S00首回合状态(模组);
        var 单位 = 状态.战场.单位.ToArray();
        var 主角位置 = Array.FindIndex(单位, 项 => 项.静态人物号 == 0);
        var 主角 = 单位[主角位置] with
        {
            MP = 30,
            SP = 0,
            剧情已学招式号 = [69],
        };
        单位[主角位置] = 主角;
        状态 = 状态 with
        {
            战场 = 状态.战场 with { 单位 = 单位 },
            界面与输入 = 状态.界面与输入 with { 战场光标 = 主角.坐标 },
        };

        状态 = 控制器.确认(状态);
        var 合法移动落点 = 控制器.取得当前行动者可移动格(状态)
            .First(坐标 => 坐标 != 主角.坐标);
        状态 = 控制器.移动光标(
            状态,
            合法移动落点.X - 主角.坐标.X,
            合法移动落点.Y - 主角.坐标.Y);
        状态 = 控制器.确认(状态);
        状态 = 控制器.选择待执行动作(状态, 玩家战斗动作类型.招式, 69);
        状态 = 控制器.确认(状态);

        var 待移动主角 = 状态.战场.单位.Single(项 => 项.记录号 == 主角.记录号);
        Assert.Equal("凌波微步额外移动", 状态.战场.玩家待执行动作);
        Assert.Equal(30, 待移动主角.MP);
        Assert.Equal(0, 待移动主角.SP);
        Assert.True(待移动主角.可以行动);

        var 自动完成 = 控制器.自动执行一次我方行动(状态);
        var 自动完成主角 = 自动完成.战场.单位.Single(项 => 项.记录号 == 主角.记录号);
        Assert.Null(自动完成.战场.玩家待执行动作);
        Assert.Equal(20, 自动完成主角.MP);
        Assert.False(自动完成主角.可以行动);
        Assert.Equal(0x06, 自动完成主角.原版行动状态位 & 0x06);
        var 自动表现 = Assert.Single(自动完成.战场.表现事件);
        Assert.Equal(战斗表现事件类型.招式, 自动表现.类型);
        Assert.Equal(当前版本招式动画表.取得(69), 自动表现.招式动画值);

        var 取消后 = 控制器.取消选择(状态);
        var 取消后主角 = 取消后.战场.单位.Single(项 => 项.记录号 == 主角.记录号);
        Assert.Null(取消后.战场.玩家待执行动作);
        Assert.Equal(30, 取消后主角.MP);
        Assert.True(取消后主角.可以行动);

        状态 = 控制器.选择待执行动作(取消后, 玩家战斗动作类型.招式, 69);
        状态 = 控制器.确认(状态);
        var 额外移动起点 = 状态.战场.单位.Single(项 => 项.记录号 == 主角.记录号).坐标;
        var 落点 = 控制器.取得当前可选目标格(状态)
            .First(项 => 项 != 额外移动起点);
        状态 = 控制器.移动光标(
            状态,
            落点.X - 状态.界面与输入.战场光标.X,
            落点.Y - 状态.界面与输入.战场光标.Y);
        状态 = 控制器.确认(状态);

        var 完成后 = 状态.战场.单位.Single(项 => 项.记录号 == 主角.记录号);
        Assert.Equal(落点, 完成后.坐标);
        Assert.Equal(20, 完成后.MP);
        Assert.Single(状态.战场.表现事件);
        Assert.Equal(5, 完成后.SP);
        Assert.False(完成后.可以行动);
        Assert.Equal(0x06, 完成后.原版行动状态位 & 0x06);
        Assert.Null(状态.战场.玩家待执行动作);
    }

    [Fact]
    [Trait("类别", "真实模组")]
    public void 恢复行动招式清除原版零六并保留零八()
    {
        var 模组 = 打开真实模组包()!;
        var 控制器 = new 第一阶段战斗控制器(模组);
        var 状态 = 建立S00首回合状态(模组);
        var 单位 = 状态.战场.单位.ToList();
        var 位置 = 单位.FindIndex(项 => 战场阵营关系.属于我方(项.阵营));
        单位[位置] = 单位[位置] with
        {
            MP = 200,
            剧情已学招式号 = [57],
        };
        var 目标记录号 = Enumerable.Range(0, 35)
            .First(记录号 => 单位.All(项 => 项.记录号 != 记录号));
        var 目标坐标 = new[]
            {
                new 坐标(单位[位置].坐标.X + 1, 单位[位置].坐标.Y),
                new 坐标(单位[位置].坐标.X - 1, 单位[位置].坐标.Y),
                new 坐标(单位[位置].坐标.X, 单位[位置].坐标.Y + 1),
                new 坐标(单位[位置].坐标.X, 单位[位置].坐标.Y - 1),
            }
            .First(坐标 => 单位.All(项 => !项.参与战场 || 项.坐标 != 坐标));
        var 目标 = 单位[位置] with
        {
            记录号 = 目标记录号,
            静态人物号 = 12,
            坐标 = 目标坐标,
            原版行动状态位 = 0x0E,
            可以行动 = false,
            剧情已学招式号 = [],
        };
        单位.Add(目标);
        状态 = 状态 with
        {
            战场 = 状态.战场 with { 单位 = 单位.ToArray() },
            随机数 = 状态.随机数 with
            {
                当前回合概率表 = Enumerable.Repeat(1, 200).ToArray(),
            },
        };
        var 规则 = new 第一阶段招式与物品规则(
            模组,
            第一阶段战场地图.读取(模组, 状态.战场.地图号));

        var 结算 = 规则.施放(
            状态,
            单位[位置].记录号,
            57,
            目标记录号);
        var 结算目标 = 结算.单位.Single(项 => 项.记录号 == 目标记录号);

        Assert.Contains(目标记录号, 结算.目标记录号);
        Assert.Contains(目标记录号, 结算.命中目标记录号);
        Assert.Equal(0x08, 结算目标.原版行动状态位);
        Assert.False(结算目标.可以行动);
    }

    [Fact]
    [Trait("类别", "真实模组")]
    public void 战斗升级同步五项长期能力并能保存读回()
    {
        var 模组 = 打开真实模组包();
        if (模组 is null)
        {
            return;
        }

        var 战斗 = new 第一阶段战斗控制器(模组);
        var 状态 = 建立S00首回合状态(模组);
        var 单位 = 状态.战场.单位.ToArray();
        var 主角位置 = Array.FindIndex(单位, 项 => 项.静态人物号 == 0);
        var 目标位置 = Array.FindIndex(单位, 项 => 项.静态人物号 == 208);
        单位[主角位置] = 单位[主角位置] with
        {
            坐标 = new 坐标(7, 12),
            经验 = 149,
        };
        单位[目标位置] = 单位[目标位置] with { HP = 1 };
        状态 = 状态 with
        {
            战场 = 状态.战场 with { 单位 = 单位 },
            随机数 = 状态.随机数 with
            {
                当前回合概率表 = Enumerable.Repeat(1, 200).ToArray(),
                我方表位置 = 0,
                当前使用方 = 战场阵营.我军,
            },
        };
        var 结果 = 战斗.执行玩家动作(
            状态,
            new 玩家战斗动作(
                单位[主角位置].记录号,
                单位[主角位置].坐标,
                玩家战斗动作类型.普通攻击,
                单位[目标位置].记录号));

        var 战场主角 = 结果.战场.单位.Single(项 => 项.静态人物号 == 0);
        var 长期主角 = 结果.队伍与人物.人物[0];
        Assert.Equal(2, 战场主角.等级);
        Assert.Equal(战场主角.等级, 长期主角.等级);
        for (var 位置 = 0; 位置 < 5; 位置 += 1)
        {
            Assert.Equal(
                战场主角.临时状态.Single(
                    项 => 项.名称 == $"{人物长期能力计算器.状态名称前缀}{位置}").值,
                人物长期能力计算器.读取人物长期值(长期主角, 位置));
        }

        var 回读 = 存档回归工具.写出销毁并读回(
            结果,
            模组,
            "战斗升级五项长期能力");
        Assert.True(游戏状态比较器.比较(结果, 回读).完全一致);
    }

    [Fact]
    [Trait("类别", "真实模组")]
    public void S00真实部署能建立首战地图双方和主将()
    {
        var 模组 = 打开真实模组包();
        if (模组 is null)
        {
            return;
        }

        var 状态 = 建立S00战前完成状态(模组);
        var 战斗 = new 第一阶段战斗控制器(模组);
        var 开局 = 战斗.建立第一场战斗(状态);

        Assert.Equal(0, 开局.战场.地图号);
        Assert.Equal(new 坐标(7, 14), 开局.界面与输入.战场光标);
        Assert.Contains(开局.战场.单位, 项 => 项.阵营 == 战场阵营.我军);
        Assert.Contains(开局.战场.单位, 项 => 项.阵营 == 战场阵营.敌军);
        Assert.Contains(开局.战场.单位, 项 => 项.静态人物号 == 3);
        Assert.Equal(3, 开局.战场.单位.Single(项 => 项.静态人物号 == 3).等级);
        Assert.Equal(2, 开局.战场.单位.Single(项 => 项.静态人物号 == 202).等级);
        Assert.All(
            开局.战场.单位.Where(项 => 项.静态人物号 is >= 204 and <= 209),
            项 => Assert.Equal(1, 项.等级));
        Assert.Equal(原版战场占用表规则.容量, 开局.战场.原版地图占用表.Count);
        var (地图宽, 地图高) = 模组.取得战场地图尺寸(开局.战场.地图号);
        foreach (var 同格 in 开局.战场.单位
                     .Where(项 => 项.记录号 is >= 0 and <= 114 && 项.原版活动类型 == 2)
                     .GroupBy(项 => 项.坐标))
        {
            Assert.Equal(
                同格.Last().记录号,
                原版战场占用表规则.读取(
                    开局.战场.原版地图占用表,
                    地图宽,
                    地图高,
                    同格.Key));
        }
        Assert.Equal(0, 开局.战场.原版回合阶段);
        Assert.Equal("等待回合阶段S", 开局.战场.阶段);
        Assert.Equal(战场回合阶段S阶段.待扫描, 开局.战场.战场回合阶段S?.阶段);
        Assert.Equal(状态.随机数.随机消耗序号, 开局.随机数.随机消耗序号);
        游戏状态核对器.核对(开局, 模组);
    }

    [Fact]
    [Trait("类别", "真实模组")]
    public void T1首战生产者只发布阶段S并装载静态概率表()
    {
        var 模组 = 打开真实模组包();
        if (模组 is null)
        {
            return;
        }

        var 战前 = 建立S00战前完成状态(模组);
        var 原随机 = 战前.随机数;
        var 开局 = new 第一阶段战斗控制器(模组).建立第一场战斗(战前);

        Assert.Equal((byte)0, 开局.战场.原版回合阶段);
        Assert.Equal(
            战场回合阶段S阶段.待扫描,
            开局.战场.战场回合阶段S?.阶段);
        Assert.Equal("等待回合阶段S", 开局.战场.阶段);
        Assert.Equal(原随机.全局随机状态, 开局.随机数.全局随机状态);
        Assert.Equal(原随机.随机消耗序号, 开局.随机数.随机消耗序号);
        Assert.Equal(0, 开局.随机数.我方表位置);
        Assert.Equal(0, 开局.随机数.敌方表位置);
        Assert.Equal(
            兼容随机数.读取当前版本内置概率表(),
            开局.随机数.当前回合概率表);
        Assert.Equal((byte)0, 开局.随机数.概率来源阶段);
        游戏状态核对器.核对(开局, 模组);
    }

    [Fact]
    [Trait("类别", "真实模组")]
    public void T1协调器完成S后只消费动态两百次随机并开放我方行动()
    {
        var 模组 = 打开真实模组包();
        if (模组 is null)
        {
            return;
        }

        var 开局 = new 第一阶段战斗控制器(模组)
            .建立第一场战斗(建立S00战前完成状态(模组));
        var 初始随机 = 开局.随机数;
        var 完成 = 完成S00Phase0(开局, 模组);

        Assert.Equal(200, 完成.随机数.随机消耗序号 - 初始随机.随机消耗序号);
        Assert.Equal((byte)0, 完成.随机数.概率来源阶段);
        Assert.Equal("等待玩家选择", 完成.战场.阶段);
        Assert.Null(完成.战场.战场回合阶段S);
        var 我方参战 = 完成.战场.单位
            .Where(项 => 项.参与战场 && 战场阵营关系.属于我方(项.阵营))
            .ToArray();
        Assert.NotEmpty(我方参战);
        Assert.All(我方参战, 项 => Assert.True(项.可以行动));
        游戏状态核对器.核对(完成, 模组);
    }

    [Fact]
    [Trait("类别", "真实模组")]
    public void T1S00首回合总循环由协调器贯通Phase1到下一Phase0()
    {
        var 模组 = 打开真实模组包();
        if (模组 is null)
        {
            return;
        }

        var 解释器 = new 第一阶段EEX解释器(模组);
        var 协调器 = new 第一阶段战场回合协调器(解释器);
        var 派发器 = new S战场事件派发器(解释器);
        var 战斗 = new 第一阶段战斗控制器(模组);
        var 状态 = 进入S00Phase1玩家边界(模组);
        var phase1阶段S随机序号 = 状态.随机数.随机消耗序号;
        var phase1阶段S = 战斗.发布自动阶段S(状态);
        Assert.Equal(phase1阶段S随机序号, phase1阶段S.随机数.随机消耗序号);
        Assert.Equal((0, 35), 原版自动记录区规则.取得范围(0));
        Assert.Equal((35, 115), 原版自动记录区规则.取得范围(1));
        Assert.Null(phase1阶段S.战场.动作收尾);
        Assert.False(phase1阶段S.战场.敌方行动调度.已生成);

        var phase2动作数 = 0;
        游戏状态? phase2完成状态 = null;
        var 结果 = 协调器.推进(phase1阶段S);
        for (var i = 0; i < 768; i += 1)
        {
            if (结果.类型 == 剧本推进结果类型.等待)
            {
                if (结果.等待?.类型 == 剧本等待类型.单挑
                    && 结果.状态.单挑.结果码 is null)
                {
                    var 单挑状态 = 结果.状态;
                    foreach (var 选择 in new[] { 0, 0, 0, 2, 0, 1 })
                    {
                        单挑状态 = 第一阶段单挑系统.提交选择(单挑状态, 选择);
                        if (单挑状态.单挑.结果码 is not null)
                        {
                            break;
                        }
                    }

                    结果 = 结果 with { 状态 = 单挑状态 };
                    continue;
                }

                结果 = 协调器.推进(
                    结果.状态,
                    建立战场扫描测试输入(结果.等待!));
                continue;
            }

            状态 = 结果.状态;
            if (状态.战场.战场回合阶段S is not null)
            {
                Assert.Null(状态.战场.动作收尾);
                Assert.False(状态.战场.敌方行动调度.已生成);
            }

            if (状态.战场.动作收尾 is not null)
            {
                Assert.Null(状态.战场.战场回合阶段S);
                var 收尾 = 状态.战场.动作收尾;
                if (收尾!.入口 == 战场动作收尾入口.敌方普通动作
                    && 状态.战场.敌方行动调度.原版自动记录区参数
                        == 原版自动记录区规则.敌军自动区索引)
                {
                    phase2动作数 += 1;
                    Assert.InRange(收尾.主行动者记录号, 35, 114);
                }

                状态 = 推进动作后事件(派发器, 状态);
            }

            if (状态.战场.总循环继续点 == 战场总循环继续点.Phase2完成
                && 状态.战场.动作收尾 is null
                && 状态.战场.战场回合阶段S is null
                && !状态.战场.敌方行动调度.已生成)
            {
                phase2完成状态 = 状态;
                break;
            }

            if (!状态.战场.进行中)
            {
                break;
            }

            结果 = 协调器.推进(状态);
        }

        Assert.NotNull(phase2完成状态);
        Assert.InRange(phase2动作数, 0, 18);
        var phase2完成随机序号 = phase2完成状态!.随机数.随机消耗序号;
        var 下一Phase0S = 战斗.完成Phase2并进入下一Phase0(phase2完成状态);
        Assert.Equal((byte)0, 下一Phase0S.战场.原版回合阶段);
        Assert.Equal(
            战场回合阶段S阶段.待扫描,
            下一Phase0S.战场.战场回合阶段S?.阶段);
        Assert.Equal(
            phase2完成随机序号 + 1,
            下一Phase0S.随机数.随机消耗序号);
        Assert.Null(下一Phase0S.战场.动作收尾);
        Assert.False(下一Phase0S.战场.敌方行动调度.已生成);

        var 下一Phase0结果 = 协调器.推进(下一Phase0S);
        for (var i = 0; i < 64 && 下一Phase0结果.类型 == 剧本推进结果类型.等待; i += 1)
        {
            if (下一Phase0结果.等待?.类型 == 剧本等待类型.单挑
                && 下一Phase0结果.状态.单挑.结果码 is null)
            {
                var 单挑状态 = 下一Phase0结果.状态;
                foreach (var 选择 in new[] { 0, 0, 0, 2, 0, 1 })
                {
                    单挑状态 = 第一阶段单挑系统.提交选择(单挑状态, 选择);
                    if (单挑状态.单挑.结果码 is not null)
                    {
                        break;
                    }
                }

                下一Phase0结果 = 下一Phase0结果 with { 状态 = 单挑状态 };
                continue;
            }

            下一Phase0结果 = 协调器.推进(
                下一Phase0结果.状态,
                建立战场扫描测试输入(下一Phase0结果.等待!));
        }

        Assert.Equal(剧本推进结果类型.场景结束, 下一Phase0结果.类型);
        Assert.Equal((byte)0, 下一Phase0结果.状态.战场.原版回合阶段);
        Assert.Equal("等待玩家选择", 下一Phase0结果.状态.战场.阶段);
        Assert.Null(下一Phase0结果.状态.战场.战场回合阶段S);
        Assert.Null(下一Phase0结果.状态.战场.动作收尾);
        Assert.False(下一Phase0结果.状态.战场.敌方行动调度.已生成);
        Assert.Equal(
            下一Phase0S.随机数.随机消耗序号 + 200,
            下一Phase0结果.状态.随机数.随机消耗序号);
    }

    [Fact]
    [Trait("类别", "真实模组")]
    public void T1阶段S待扫描和扫描中表现路由都进入剧情协调器()
    {
        var 模组 = 打开真实模组包();
        if (模组 is null)
        {
            return;
        }

        var 开局 = new 第一阶段战斗控制器(模组)
            .建立第一场战斗(建立S00战前完成状态(模组));
        Assert.False(兼容引擎游戏.应进入更新战斗(开局));

        var 扫描中 = 开局 with
        {
            战场 = 开局.战场 with
            {
                战场回合阶段S = new 战场回合阶段S状态(战场回合阶段S阶段.扫描中),
                事件扫描中 = true,
                事件扫描下一段 = 9,
                阶段 = "战斗结果已经成立，正在执行战利品和战后剧本",
            },
        };
        Assert.False(兼容引擎游戏.应进入更新战斗(扫描中));

        var 完成 = 完成S00Phase0(开局, 模组);
        Assert.True(兼容引擎游戏.应进入更新战斗(完成));

        var 普通战中EEX等待 = 完成 with
        {
            剧本解释器 = 完成.剧本解释器 with
            {
                正在执行 = true,
                等待类型 = 剧本等待类型.文字,
            },
        };
        Assert.True(兼容引擎游戏.应进入更新战斗(普通战中EEX等待));

        var 终局战后EEX等待 = 普通战中EEX等待 with
        {
            战场 = 普通战中EEX等待.战场 with
            {
                结果 = 战斗结果.胜利,
                阶段 = "战斗结果已经成立，正在执行战利品和战后剧本",
            },
        };
        Assert.False(兼容引擎游戏.应进入更新战斗(终局战后EEX等待));
    }

    [Fact]
    [Trait("类别", "真实模组")]
    public void T1未知战场展示完成阶段不能建立协调或进入普通战斗更新()
    {
        var 模组 = 打开真实模组包();
        if (模组 is null)
        {
            return;
        }

        var 真实完成态 = 建立S00战前完成状态(模组);
        var 未知阶段 = 真实完成态 with
        {
            战场 = 真实完成态.战场 with { 阶段 = "战场展示完城" },
        };
        var 战斗 = new 第一阶段战斗控制器(模组);
        var 协调器 = new 第一阶段战场回合协调器(new 第一阶段EEX解释器(模组));

        Assert.Throws<InvalidOperationException>(() => 战斗.建立战斗(未知阶段));
        Assert.Throws<InvalidOperationException>(() => 协调器.推进(未知阶段));
        Assert.False(兼容引擎游戏.应进入更新战斗(未知阶段));
    }

    [Fact]
    [Trait("类别", "真实模组")]
    public void T1稳定玩家边界不能重复建立战斗或消费Phase0()
    {
        var 模组 = 打开真实模组包();
        if (模组 is null)
        {
            return;
        }

        var 开局 = 完成S00Phase0(
            new 第一阶段战斗控制器(模组)
                .建立第一场战斗(建立S00战前完成状态(模组)),
            模组);
        var 战斗 = new 第一阶段战斗控制器(模组);
        Assert.Throws<InvalidOperationException>(() => 战斗.建立战斗(开局));
        Assert.Throws<InvalidOperationException>(() => 战斗.完成普通Phase0前置(开局));
    }

    [Fact]
    [Trait("类别", "真实模组")]
    public void T1待扫描状态JSON回读后由协调器继续且不重放阶段S()
    {
        var 模组 = 打开真实模组包();
        if (模组 is null)
        {
            return;
        }

        var 开局 = new 第一阶段战斗控制器(模组)
            .建立第一场战斗(建立S00战前完成状态(模组));
        var 回读 = 模组包Json.反序列化<游戏状态>(模组包Json.序列化(开局));
        Assert.Equal(
            战场回合阶段S阶段.待扫描,
            回读.战场.战场回合阶段S?.阶段);
        Assert.Equal(
            开局.随机数.随机消耗序号,
            回读.随机数.随机消耗序号);

        var 正式存档回读 = 存档回归工具.写出销毁并读回(
            开局,
            模组,
            "T1阶段S待扫描存档回读");
        Assert.Equal(
            战场回合阶段S阶段.待扫描,
            正式存档回读.战场.战场回合阶段S?.阶段);
        Assert.Equal(
            开局.随机数.随机消耗序号,
            正式存档回读.随机数.随机消耗序号);

        var 直线协调器 = new 第一阶段战场回合协调器(
            new 第一阶段EEX解释器(模组));
        var 直线 = 直线协调器.推进(开局);
        var 回读协调器 = new 第一阶段战场回合协调器(
            new 第一阶段EEX解释器(模组));
        var 继续 = 回读协调器.推进(回读);
        var 正式存档协调器 = new 第一阶段战场回合协调器(
            new 第一阶段EEX解释器(模组));
        var 正式存档继续 = 正式存档协调器.推进(正式存档回读);

        Assert.Equal(直线.类型, 继续.类型);
        Assert.True(游戏状态比较器.比较(直线.状态, 继续.状态).完全一致);
        Assert.Equal(直线.类型, 正式存档继续.类型);
        Assert.True(游戏状态比较器.比较(直线.状态, 正式存档继续.状态).完全一致);
        Assert.Null(继续.状态.战场.战场回合阶段S);
        Assert.Equal(
            开局.随机数.随机消耗序号 + 200,
            继续.状态.随机数.随机消耗序号);
        Assert.Equal((byte)0, 继续.状态.随机数.概率来源阶段);
        游戏状态核对器.核对(继续.状态, 模组);

        var 再次 = 回读协调器.推进(继续.状态);
        Assert.Equal(剧本推进结果类型.场景结束, 再次.类型);
        Assert.True(游戏状态比较器.比较(继续.状态, 再次.状态).完全一致);
    }

    [Fact]
    [Trait("类别", "真实模组")]
    public void T1阶段S扫描中文字等待存档回读后终局链不消费动态随机()
    {
        var 模组 = 打开真实模组包();
        if (模组 is null)
        {
            return;
        }

        var (首次扫描, 初始随机序号) =
            建立S00段9战利品等待状态(模组);
        Assert.Equal(剧本等待类型.文字, 首次扫描.等待?.类型);
        Assert.Equal(0x59, 首次扫描.等待?.指令号);
        Assert.Equal(战斗结果.胜利, 首次扫描.状态.战场.结果);
        Assert.Equal(
            "战斗结果已经成立，正在执行战利品和战后剧本",
            首次扫描.状态.战场.阶段);
        Assert.Equal(
            战场回合阶段S阶段.扫描中,
            首次扫描.状态.战场.战场回合阶段S?.阶段);
        游戏状态核对器.核对(首次扫描.状态, 模组);
        var 回读 = 存档回归工具.写出销毁并读回(
            首次扫描.状态,
            模组,
            "T1阶段S扫描中文字等待回读");
        游戏状态核对器.核对(回读, 模组);

        var 结果 = new 第一阶段战场回合协调器(
            new 第一阶段EEX解释器(模组)).推进(
                回读,
                new 剧本输入(
                    回读.剧本解释器.等待任务ID!.Value,
                    已确认: true));
        for (var i = 0;
             i < 2000
                 && 结果.类型 == 剧本推进结果类型.等待
                 && 结果.状态.战场.战场回合阶段S?.阶段
                     != 战场回合阶段S阶段.终局续播;
             i += 1)
        {
            结果 = new 第一阶段战场回合协调器(
                new 第一阶段EEX解释器(模组)).推进(
                    结果.状态,
                    建立战场扫描测试输入(结果.等待!));
        }

        if (结果.类型 == 剧本推进结果类型.等待)
        {
            Assert.Equal(
                战场回合阶段S阶段.终局续播,
                结果.状态.战场.战场回合阶段S?.阶段);
            Assert.False(兼容引擎游戏.应进入更新战斗(结果.状态));
            for (var i = 0;
                 i < 2000 && 结果.状态.战场.战场回合阶段S is not null;
                 i += 1)
            {
                Assert.Equal(剧本推进结果类型.等待, 结果.类型);
                结果 = new 第一阶段战场回合协调器(
                    new 第一阶段EEX解释器(模组)).推进(
                        结果.状态,
                        建立战场扫描测试输入(结果.等待!));
            }
        }

        Assert.Null(结果.状态.战场.战场回合阶段S);
        Assert.Equal(战斗结果.胜利, 结果.状态.战场.结果);
        Assert.Equal(初始随机序号, 结果.状态.随机数.随机消耗序号);
        Assert.Equal(
            4,
            结果.状态.战场.临时全局值.Count(
                项 => 项.名称.StartsWith(
                    "胜利剩余回合功勋已结算实例:",
                    StringComparison.Ordinal)));
        Assert.True(
            结果.类型 == 剧本推进结果类型.请求切换剧本
            || !结果.状态.战场.进行中,
            "S终局战后链必须到达R请求或完成战场清理。");
        Assert.False(结果.状态.战场.进行中);
    }

    [Fact]
    [Trait("类别", "真实模组")]
    public void S00正式终局保存销毁读回后精确请求R01且与直线路线全等()
    {
        var 模组 = 打开真实模组包() ?? throw new InvalidOperationException();
        var (首次等待, 初始随机序号) = 建立S00段9战利品等待状态(模组);
        var 回读 = 存档回归工具.写出销毁并读回(
            首次等待.状态,
            模组,
            "S00正式终局交接R01");
        Assert.True(游戏状态比较器.比较(首次等待.状态, 回读).完全一致);

        var 直线 = 推进S00胜利终局到剧本请求(模组, 首次等待);
        var 恢复 = 推进S00胜利终局到剧本请求(
            模组,
            首次等待 with { 状态 = 回读 });
        var 期望请求 = new 剧本请求(剧本类别.R剧情, 1);

        Assert.Equal(剧本推进结果类型.请求切换剧本, 直线.类型);
        Assert.Equal(期望请求, 直线.状态.全局剧情.下一剧本);
        Assert.Equal(期望请求, 直线.状态.剧本解释器.下一剧本);
        Assert.Equal(期望请求, 恢复.状态.全局剧情.下一剧本);
        Assert.Equal(期望请求, 恢复.状态.剧本解释器.下一剧本);
        Assert.True(游戏状态比较器.比较(直线.状态, 恢复.状态).完全一致);
        Assert.Equal(初始随机序号, 直线.状态.随机数.随机消耗序号);
    }

    [Fact]
    [Trait("类别", "真实模组")]
    public void S00正式终局缺失精确R01时不得跳到仍存在的R02()
    {
        var 原模组 = 打开真实模组包() ?? throw new InvalidOperationException();
        var 临时模组目录 = 建立测试产物目录("曹操传兼容引擎E5精确R交接测试-");
        try
        {
            复制目录(原模组.根目录, 临时模组目录);
            var 模组 = 删除精确R01并更新清单(临时模组目录);
            Assert.False(模组.包含剧本("R_01.EEX"));
            Assert.True(模组.包含剧本("R_02.EEX"));
            var (首次等待, _) = 建立S00段9战利品等待状态(模组);
            var 回读 = 存档回归工具.写出销毁并读回(
                首次等待.状态,
                模组,
                "S00缺失精确R01终局交接");
            Assert.True(游戏状态比较器.比较(首次等待.状态, 回读).完全一致);

            var 回读摘要 = 模组包Json.序列化(回读);
            var 异常 = Assert.Throws<InvalidDataException>(() =>
                推进S00胜利终局到剧本请求(
                    模组,
                    首次等待 with { 状态 = 回读 }));

            Assert.Contains("R_01.EEX", 异常.Message, StringComparison.Ordinal);
            Assert.Contains("不能跳过", 异常.Message, StringComparison.Ordinal);
            Assert.Equal(回读摘要, 模组包Json.序列化(回读));
            Assert.True(回读.战场.进行中);
            Assert.Null(回读.全局剧情.下一剧本);
            Assert.Null(回读.剧本解释器.下一剧本);
        }
        finally
        {
            安全删除复制模组目录(临时模组目录);
        }
    }

    [Fact]
    [Trait("类别", "真实模组")]
    public void T1阶段S完成边界正式建立可保存终局续播并由协调器清场()
    {
        var 模组 = 打开真实模组包();
        if (模组 is null)
        {
            return;
        }

        var (首次扫描, 初始随机序号) =
            建立S00段9战利品等待状态(模组);
        var 已完成边界 = 首次扫描.状态 with
        {
            战场 = 首次扫描.状态.战场 with
            {
                战场回合阶段S = null,
                事件扫描中 = false,
                事件扫描下一段 = 1,
            },
        };
        游戏状态核对器.核对(已完成边界, 模组);

        var 首次终局 = new S战场事件派发器(
            new 第一阶段EEX解释器(模组)).完成无动作回合阶段S终局(已完成边界);
        Assert.Equal(剧本推进结果类型.等待, 首次终局.类型);
        Assert.Equal(
            战场回合阶段S阶段.终局续播,
            首次终局.状态.战场.战场回合阶段S?.阶段);
        Assert.False(兼容引擎游戏.应进入更新战斗(首次终局.状态));
        Assert.Equal(初始随机序号, 首次终局.状态.随机数.随机消耗序号);
        游戏状态核对器.核对(首次终局.状态, 模组);

        var 回读 = 存档回归工具.写出销毁并读回(
            首次终局.状态,
            模组,
            "T1阶段S终局续播等待回读");
        游戏状态核对器.核对(回读, 模组);
        Assert.Equal(
            战场回合阶段S阶段.终局续播,
            回读.战场.战场回合阶段S?.阶段);
        Assert.False(兼容引擎游戏.应进入更新战斗(回读));

        var 结果 = new 第一阶段战场回合协调器(
            new 第一阶段EEX解释器(模组)).推进(
                回读,
                new 剧本输入(
                    回读.剧本解释器.等待任务ID!.Value,
                    已确认: true));
        for (var i = 0;
             i < 2000 && 结果.类型 == 剧本推进结果类型.等待;
             i += 1)
        {
            if (结果.状态.战场.战场回合阶段S?.阶段
                == 战场回合阶段S阶段.终局续播)
            {
                Assert.False(兼容引擎游戏.应进入更新战斗(结果.状态));
            }

            结果 = new 第一阶段战场回合协调器(
                new 第一阶段EEX解释器(模组)).推进(
                    结果.状态,
                    建立战场扫描测试输入(结果.等待!));
        }

        Assert.True(
            结果.类型 == 剧本推进结果类型.请求切换剧本
            || !结果.状态.战场.进行中,
            "终局续播必须到达R请求或完成战场清理。");
        Assert.Null(结果.状态.战场.战场回合阶段S);
        Assert.False(结果.状态.战场.进行中);
        Assert.Equal(战斗结果.胜利, 结果.状态.战场.结果);
        Assert.Equal(初始随机序号, 结果.状态.随机数.随机消耗序号);
        Assert.Equal(
            4,
            结果.状态.战场.临时全局值.Count(
                项 => 项.名称.StartsWith(
                    "胜利剩余回合功勋已结算实例:",
                    StringComparison.Ordinal)));
    }

    [Fact]
    [Trait("类别", "真实模组")]
    public void T1阶段S标记与事件游标不一致时派发入口拒绝()
    {
        var 模组 = 打开真实模组包();
        if (模组 is null)
        {
            return;
        }

        var 开局 = new 第一阶段战斗控制器(模组)
            .建立第一场战斗(建立S00战前完成状态(模组));
        var 解释器 = new 第一阶段EEX解释器(模组);
        var 派发器 = new S战场事件派发器(解释器);
        var 待扫描但已启动 = 开局 with
        {
            战场 = 开局.战场 with { 事件扫描中 = true },
        };
        Assert.Throws<InvalidOperationException>(
            () => 派发器.推进回合阶段S(待扫描但已启动));

        var 扫描中但未启动 = 开局 with
        {
            战场 = 开局.战场 with
            {
                战场回合阶段S = new 战场回合阶段S状态(战场回合阶段S阶段.扫描中),
            },
        };
        Assert.Throws<InvalidOperationException>(
            () => 派发器.推进回合阶段S(扫描中但未启动));
    }

    [Fact]
    [Trait("类别", "真实模组")]
    public void T1等待阶段文字缺少阶段S标记时核对拒绝()
    {
        var 模组 = 打开真实模组包();
        if (模组 is null)
        {
            return;
        }

        var 开局 = new 第一阶段战斗控制器(模组)
            .建立第一场战斗(建立S00战前完成状态(模组));
        var 缺少标记 = 开局 with
        {
            战场 = 开局.战场 with
            {
                战场回合阶段S = null,
            },
        };
        Assert.Throws<游戏状态核对异常>(
            () => 游戏状态核对器.核对(缺少标记, 模组));
    }

    [Fact]
    [Trait("类别", "真实模组")]
    public void P09P10首战九名敌人的初始数值与原版只读快照一致()
    {
        var 模组 = 打开真实模组包();
        if (模组 is null)
        {
            return;
        }

        var 开局 = 建立S00首回合状态(模组);
        var 物理 = new 第一阶段普通物理规则(
            模组,
            第一阶段战场地图.读取(模组, 0));
        var 移动 = new 第一阶段移动规则(模组);
        var 原版 = new[]
        {
            new { 人物 = 3, 坐标 = new 坐标(7, 3), 等级 = 3, HP = 133, MP = 28,
                武器 = 0, 防具 = 60, 辅助 = 144, 能力 = new[] { 59, 55, 44, 50, 44 }, 移动力 = 7 },
            new { 人物 = 202, 坐标 = new 坐标(6, 4), 等级 = 2, HP = 134, MP = 12,
                武器 = 3, 防具 = 57, 辅助 = -1, 能力 = new[] { 61, 56, 39, 39, 46 }, 移动力 = 5 },
            new { 人物 = 203, 坐标 = new 坐标(8, 4), 等级 = 2, HP = 134, MP = 12,
                武器 = 3, 防具 = 57, 辅助 = -1, 能力 = new[] { 61, 56, 39, 39, 46 }, 移动力 = 5 },
            new { 人物 = 204, 坐标 = new 坐标(6, 10), 等级 = 1, HP = 127, MP = 11,
                武器 = 3, 防具 = 57, 辅助 = -1, 能力 = new[] { 58, 47, 37, 37, 37 }, 移动力 = 5 },
            new { 人物 = 205, 坐标 = new 坐标(7, 10), 等级 = 1, HP = 127, MP = 11,
                武器 = 3, 防具 = 57, 辅助 = -1, 能力 = new[] { 58, 47, 37, 37, 37 }, 移动力 = 5 },
            new { 人物 = 206, 坐标 = new 坐标(8, 10), 等级 = 1, HP = 127, MP = 11,
                武器 = 3, 防具 = 57, 辅助 = -1, 能力 = new[] { 58, 47, 37, 37, 37 }, 移动力 = 5 },
            new { 人物 = 207, 坐标 = new 坐标(6, 11), 等级 = 1, HP = 127, MP = 11,
                武器 = 3, 防具 = 57, 辅助 = -1, 能力 = new[] { 58, 47, 37, 37, 37 }, 移动力 = 5 },
            new { 人物 = 208, 坐标 = new 坐标(7, 11), 等级 = 1, HP = 127, MP = 11,
                武器 = 3, 防具 = 57, 辅助 = -1, 能力 = new[] { 58, 47, 37, 37, 37 }, 移动力 = 5 },
            new { 人物 = 209, 坐标 = new 坐标(8, 11), 等级 = 1, HP = 127, MP = 11,
                武器 = 3, 防具 = 57, 辅助 = -1, 能力 = new[] { 58, 47, 37, 37, 37 }, 移动力 = 5 },
        };

        foreach (var 期望 in 原版)
        {
            var 实际 = 开局.战场.单位.Single(项 => 项.静态人物号 == 期望.人物);
            Assert.Equal(期望.坐标, 实际.坐标);
            Assert.Equal(期望.等级, 实际.等级);
            Assert.Equal(期望.HP, 实际.HP);
            Assert.Equal(期望.MP, 实际.MP);
            Assert.Equal((期望.武器, 期望.防具, 期望.辅助), (实际.武器号, 实际.防具号, 实际.辅助号));
            Assert.Equal(
                期望.能力,
                Enum.GetValues<战斗能力>()
                    .Select(能力 => 物理.计算有效能力(实际, 能力))
                    .ToArray());
            Assert.Equal(期望.移动力, 移动.取得最终移动力(实际));
        }
    }

    [Fact]
    [Trait("类别", "真实模组")]
    public void G02令狐冲背击镖师的三十六点伤害逐层一致()
    {
        var 模组 = 打开真实模组包();
        if (模组 is null)
        {
            return;
        }

        var 状态 = 建立S00首回合状态(模组);
        var 令狐冲 = 状态.战场.单位.First(项 => 项.阵营 == 战场阵营.我军) with
        {
            静态人物号 = 12,
            职业号 = 模组.DATA.人物[12].职业号,
            等级 = 1,
            武器号 = 0,
            防具号 = 60,
            辅助号 = -1,
            坐标 = new 坐标(6, 6),
            临时状态 =
            [
                new 命名整数状态("长期能力:0", 54),
                new 命名整数状态("长期能力:1", 41),
                new 命名整数状态("长期能力:2", 42),
                new 命名整数状态("长期能力:3", 47),
                new 命名整数状态("长期能力:4", 41),
            ],
        };
        var 镖师 = 状态.战场.单位.Single(项 => 项.静态人物号 == 202) with
        {
            坐标 = new 坐标(5, 5),
            朝向 = 0,
            武器号 = 3,
            防具号 = 57,
            辅助号 = -1,
        };
        var 随机 = new 兼容随机数(
            状态.随机数 with
            {
                全局随机状态 = 4,
                当前回合概率表 = Enumerable.Repeat(1, 200).ToArray(),
                当前使用方 = 战场阵营.我军,
                我方表位置 = 0,
                敌方表位置 = 0,
                随机消耗序号 = 0,
            });
        var 过程 = new 第一阶段普通物理规则(
                模组,
                第一阶段战场地图.读取(模组, 0))
            .计算(令狐冲, 镖师, 随机);

        Assert.True(过程.命中);
        Assert.Equal(66, 过程.攻击外功);
        Assert.Equal(56, 过程.防守防御);
        Assert.Equal(10, 过程.攻击地形发挥);
        Assert.Equal(10, 过程.防守地形发挥);
        Assert.Equal(66, 过程.地形后攻击);
        Assert.Equal(56, 过程.地形后防御);
        Assert.Equal(100, 过程.兵种相克倍率);
        Assert.Equal(10, 过程.方向加成率);
        Assert.Equal(2, 过程.随机波动);
        Assert.Equal(36, 过程.最终伤害);
        Assert.Equal(1, 随机.导出().我方表位置);
        Assert.Equal(1, 随机.导出().随机消耗序号);
    }

    [Fact]
    [Trait("类别", "真实模组")]
    public void 招式环境增伤按刀指剑拳四类分别处理()
    {
        var 模组 = 打开真实模组包() ?? throw new InvalidOperationException();
        var 地图 = 第一阶段战场地图.读取(模组, 0);
        var 规则 = new 第一阶段招式与物品规则(模组, 地图);
        var 状态 = 建立S00首回合状态(模组);
        var 目标坐标 = Enumerable.Range(1, 地图.宽 - 2)
            .SelectMany(x => Enumerable.Range(1, 地图.高 - 2).Select(y => new 坐标(x, y)))
            .First(坐标 => 地图.取得地形(坐标) is not (2 or 23));
        var 施法者 = 状态.战场.单位.First(项 => 战场阵营关系.属于我方(项.阵营)) with
        {
            坐标 = new 坐标(目标坐标.X, 目标坐标.Y + 1),
        };
        var 目标 = 状态.战场.单位.First(项 => 战场阵营关系.属于敌方(项.阵营)) with
        {
            坐标 = 目标坐标,
            HP = 1000,
        };
        var 单位 = new[] { 施法者, 目标 };
        var 晴天 = 状态 with
        {
            战场 = 状态.战场 with
            {
                单位 = 单位,
                天气 = 0,
                临时全局值 = 状态.战场.临时全局值
                    .Where(项 => 项.名称 != "天气类别")
                    .Append(new 命名整数状态("天气类别", 0))
                    .ToArray(),
            },
        };
        var 雨雪 = 晴天 with { 战场 = 晴天.战场 with { 天气 = 5 } };

        // 刀类只看目标地形，晴雨不会改变伤害。
        Assert.Equal(
            规则.预览确定性招式伤害(晴天, 施法者, 2, 目标),
            规则.预览确定性招式伤害(雨雪, 施法者, 2, 目标));
        // 指、剑类看实际天气。
        Assert.True(
            规则.预览确定性招式伤害(雨雪, 施法者, 5, 目标)
            > 规则.预览确定性招式伤害(晴天, 施法者, 5, 目标));
        // 拳类不是“无伤害招式”，而且不看天气。
        var 晴天拳伤 = 规则.预览确定性招式伤害(晴天, 施法者, 15, 目标);
        Assert.True(晴天拳伤 > 0);
        Assert.Equal(
            晴天拳伤,
            规则.预览确定性招式伤害(雨雪, 施法者, 15, 目标));
    }

    [Fact]
    [Trait("类别", "真实模组")]
    public void 普通攻击和招式命中按原版分段顺序与自身倍率计算()
    {
        var 模组 = 打开真实模组包() ?? throw new InvalidOperationException();
        var 状态 = 建立S00首回合状态(模组);
        var 敌人 = 状态.战场.单位
            .Where(项 => 战场阵营关系.属于敌方(项.阵营))
            .Take(2)
            .ToArray();
        var 共同能力 = new[]
        {
            new 命名整数状态("长期能力:2", 100),
            new 命名整数状态("长期能力:3", 100),
            new 命名整数状态("长期能力:4", 100),
            new 命名整数状态("能力档:2", 3),
            new 命名整数状态("能力档:3", 3),
            new 命名整数状态("能力档:4", 3),
        };
        var 攻击者 = 敌人[0] with
        {
            // 该用例只验证命中曲线，不应夹带第一关具体敌人的战场环境词条。
            静态人物号 = 100,
            坐标 = new 坐标(10, 11),
            等级 = 1,
            职业号 = 0,
            武器号 = -1,
            防具号 = -1,
            辅助号 = -1,
            临时状态 = 共同能力,
        };
        var 目标 = 敌人[1] with
        {
            静态人物号 = 101,
            坐标 = new 坐标(10, 10),
            朝向 = 0,
            等级 = 1,
            职业号 = 0,
            武器号 = -1,
            防具号 = -1,
            辅助号 = -1,
            临时状态 = 共同能力,
        };
        状态 = 状态 with { 战场 = 状态.战场 with { 单位 = [攻击者, 目标] } };
        var 普通 = new 第一阶段普通物理规则(
            模组,
            第一阶段战场地图.读取(模组, 0));
        var 招式 = new 第一阶段招式与物品规则(
            模组,
            第一阶段战场地图.读取(模组, 0));

        var 无方向普通 = 普通.预览命中率(攻击者, 目标, [攻击者, 目标], 启用命中方向: false);
        var 背击普通 = 普通.预览命中率(攻击者, 目标, [攻击者, 目标], 启用命中方向: true);
        Assert.Equal(94, 无方向普通); // 基础90，再按普通物理敌方上下文顺序加5%。
        Assert.Equal(100, 背击普通);  // 先背击+10%，再加5%，最后封顶。

        var 凝血 = 招式.预览招式命中率(状态, 攻击者, 5, 目标, [攻击者, 目标]);
        var 狂风 = 招式.预览招式命中率(状态, 攻击者, 3, 目标, [攻击者, 目标]);
        Assert.Equal(99, 凝血);
        Assert.Equal(凝血 * 80 / 100, 狂风);

        var 混乱目标 = 目标 with
        {
            临时状态 = 共同能力.Append(new 命名整数状态("异常状态位", 0x08)).ToArray(),
        };
        Assert.Equal(100, 招式.预览招式命中率(状态, 攻击者, 5, 混乱目标));
        Assert.True(招式.预览招式命中率(状态, 攻击者, 9, 混乱目标) < 100);

        var 主将状态 = 状态 with
        {
            战场 = 状态.战场 with
            {
                临时全局值 = 状态.战场.临时全局值
                    .Where(项 => 项.名称 != "敌方主将人物号")
                    .Append(new 命名整数状态("敌方主将人物号", 目标.静态人物号))
                    .ToArray(),
            },
        };
        Assert.Equal(
            凝血 * 50 / 100,
            招式.预览招式命中率(主将状态, 攻击者, 21, 目标, [攻击者, 目标]));
        Assert.Equal(
            0,
            招式.预览招式命中率(
                主将状态,
                攻击者,
                21,
                目标 with { 静态人物号 = 攻击者.静态人物号 },
                [攻击者, 目标]));
        Assert.Equal(
            0,
            招式.预览招式命中率(
                主将状态,
                攻击者,
                21,
                目标 with { 记录号 = 0 },
                [攻击者, 目标]));
        Assert.Equal(
            100,
            招式.预览招式命中率(
                主将状态,
                攻击者 with { 职业号 = 74 },
                21,
                目标 with { 静态人物号 = 攻击者.静态人物号 },
                [攻击者, 目标]));

        var 高内功攻击者 = 攻击者 with
        {
            临时状态 = 共同能力
                .Select(项 => 项.名称 == "长期能力:2" ? 项 with { 值 = 500 } : 项)
                .ToArray(),
        };
        var 低血高内目标 = 目标 with { HP = 1, MP = 100 };
        var 北冥状态 = 状态 with
        {
            战场 = 状态.战场 with { 单位 = [高内功攻击者, 低血高内目标] },
        };
        var 北冥预计扣MP = 招式.预览确定性招式伤害(
            北冥状态,
            高内功攻击者,
            22,
            低血高内目标);
        Assert.InRange(北冥预计扣MP, 2, 低血高内目标.MP);
    }

    [Fact]
    [Trait("类别", "真实模组")]
    public void 多目标招式按原版写格顺序结算而不是按单位数组顺序()
    {
        var 模组 = 打开真实模组包() ?? throw new InvalidOperationException();
        var 状态 = 建立S00首回合状态(模组);
        var 规则 = new 第一阶段招式与物品规则(
            模组,
            new 第一阶段战场地图(
                20,
                20,
                Enumerable.Repeat((byte)0, 20 * 20).ToArray()));
        var 施法者 = 状态.战场.单位.First(项 => 战场阵营关系.属于我方(项.阵营)) with
        {
            坐标 = new 坐标(10, 12),
        };
        var 敌人 = 状态.战场.单位
            .Where(项 => 战场阵营关系.属于敌方(项.阵营))
            .Take(5)
            .Select(项 => 项 with { 在场 = true, HP = Math.Max(1, 项.HP) })
            .ToArray();
        var 中心 = 敌人[0] with { 坐标 = new 坐标(10, 10) };
        var 上 = 敌人[1] with { 坐标 = new 坐标(10, 9) };
        var 右 = 敌人[2] with { 坐标 = new 坐标(11, 10) };
        var 下 = 敌人[3] with { 坐标 = new 坐标(10, 11) };
        var 左 = 敌人[4] with { 坐标 = new 坐标(9, 10) };
        // 故意把单位数组排成左、下、右、上、中心，防止测试只验证数组顺序。
        var 单位 = new[] { 施法者, 左, 下, 右, 上, 中心 };

        var 记录号 = 规则.预览招式目标记录号(状态, 单位, 施法者, 3, 中心);

        Assert.Equal(
            new[] { 中心.记录号, 上.记录号, 右.记录号, 下.记录号, 左.记录号 },
            记录号);
    }

    [Fact]
    [Trait("类别", "真实模组")]
    public void 攻击招式按原版三十字节表筛选首目标和范围副目标()
    {
        var 模组 = 打开真实模组包() ?? throw new InvalidOperationException();
        var 状态 = 建立S00首回合状态(模组);
        var 地形 = Enumerable.Repeat((byte)0, 20 * 20).ToArray();
        地形[10 * 20 + 11] = 5;
        var 规则 = new 第一阶段招式与物品规则(
            模组,
            new 第一阶段战场地图(20, 20, 地形));
        var 施法者 = 状态.战场.单位.First(项 => 战场阵营关系.属于我方(项.阵营)) with
        {
            坐标 = new 坐标(10, 12),
        };
        var 敌人 = 状态.战场.单位
            .Where(项 => 战场阵营关系.属于敌方(项.阵营))
            .Take(3)
            .Select(项 => 项 with { 在场 = true, HP = Math.Max(1, 项.HP) })
            .ToArray();
        var 首目标 = 敌人[0] with { 坐标 = new 坐标(10, 10) };
        var 禁用地形副目标 = 敌人[1] with { 坐标 = new 坐标(11, 10) };
        var 允许地形副目标 = 敌人[2] with { 坐标 = new 坐标(9, 10) };
        var 单位 = new[] { 施法者, 首目标, 禁用地形副目标, 允许地形副目标 };

        Assert.True(规则.首目标效果资格成立(状态, 施法者, 3, 首目标));
        Assert.False(规则.首目标效果资格成立(状态, 施法者, 3, 禁用地形副目标));
        Assert.Equal(
            new[] { 首目标.记录号, 允许地形副目标.记录号 },
            规则.预览招式目标记录号(状态, 单位, 施法者, 3, 首目标));
    }

    [Fact]
    [Trait("类别", "真实模组")]
    public void 凝碧剑固定伤害在命中和通常物理主干之前直接返回()
    {
        var 模组 = 打开真实模组包() ?? throw new InvalidOperationException();
        var 状态 = 建立S00首回合状态(模组);
        var 攻击者 = 状态.战场.单位.First(项 => 战场阵营关系.属于我方(项.阵营)) with
        {
            武器号 = 35,
            武器等级 = 7,
        };
        var 目标 = 状态.战场.单位.First(项 => 战场阵营关系.属于敌方(项.阵营));
        var 地图 = 第一阶段战场地图.读取(模组, 0);
        var 规则 = new 第一阶段普通物理规则(模组, 地图);
        var 随机 = new 兼容随机数(状态.随机数 with
        {
            当前回合概率表 = Enumerable.Repeat(100, 200).ToArray(),
            我方表位置 = 0,
            随机消耗序号 = 0,
        });
        var 目标人物 = 状态.队伍与人物.人物[目标.静态人物号];
        var 目标最大HP = new 当前版本特殊效果规则(模组).计算最大HP(目标, 目标人物);

        var 过程 = 规则.计算(攻击者, 目标, 随机, 目标人物: 目标人物);

        Assert.True(过程.命中);
        Assert.Equal(100, 过程.命中率);
        Assert.Equal(0, 过程.攻击外功);
        Assert.Equal(0, 过程.防守防御);
        Assert.Equal(Math.Min(目标.HP, 目标最大HP * 28 / 100), 过程.最终伤害);
        Assert.Equal(0, 随机.导出().我方表位置);
        Assert.Equal(0, 随机.导出().随机消耗序号);
        Assert.Equal(过程.最终伤害, 规则.预览确定性伤害(攻击者, 目标, 目标人物: 目标人物));
        Assert.Equal(
            Math.Min(目标.HP, 28),
            规则.预览确定性伤害(
                攻击者,
                目标,
                上下文: 普通物理上下文.预览围攻(),
                目标人物: 目标人物));
    }

    [Fact]
    [Trait("类别", "真实模组")]
    public void 化功大法正负差值都会交换生命并受双方上限约束()
    {
        var 模组 = 打开真实模组包() ?? throw new InvalidOperationException();
        var 状态 = 建立S00首回合状态(模组);
        var 施法者 = 状态.战场.单位.First(项 => 战场阵营关系.属于我方(项.阵营)) with
        {
            坐标 = new 坐标(10, 10),
            MP = 100,
            剧情已学招式号 = [70],
            武器号 = -1,
            防具号 = -1,
            辅助号 = -1,
        };
        var 目标 = 状态.战场.单位.First(项 => 战场阵营关系.属于敌方(项.阵营)) with
        {
            坐标 = new 坐标(10, 11),
            武器号 = -1,
            防具号 = -1,
            辅助号 = -1,
        };
        var 特效 = new 当前版本特殊效果规则(模组);
        var 施法者上限 = 特效.计算最大HP(施法者, 状态.队伍与人物.人物[施法者.静态人物号]);
        var 目标上限 = 特效.计算最大HP(目标, 状态.队伍与人物.人物[目标.静态人物号]);
        var 规则 = new 第一阶段招式与物品规则(
            模组,
            第一阶段战场地图.读取(模组, 0));

        var 高施法者HP = Math.Max(2, Math.Min(施法者上限, 目标上限 + 20));
        const int 低目标HP = 1;
        var 负差状态 = 状态 with
        {
            战场 = 状态.战场 with
            {
                单位 = [施法者 with { HP = 高施法者HP }, 目标 with { HP = 低目标HP }],
            },
            随机数 = 状态.随机数 with
            {
                当前回合概率表 = Enumerable.Repeat(1, 200).ToArray(),
                我方表位置 = 0,
                当前使用方 = 战场阵营.我军,
            },
        };
        var 负差 = 规则.施放(负差状态, 施法者.记录号, 70, 目标.记录号);
        Assert.Equal(
            低目标HP - 高施法者HP,
            规则.预览确定性招式伤害(
                负差状态,
                施法者 with { HP = 高施法者HP },
                70,
                目标 with { HP = 低目标HP }));
        Assert.Equal(
            Math.Min(目标上限, 高施法者HP),
            负差.单位.Single(项 => 项.记录号 == 目标.记录号).HP);
        Assert.Equal(
            低目标HP,
            负差.单位.Single(项 => 项.记录号 == 施法者.记录号).HP);

        const int 低施法者HP = 1;
        var 高目标HP = Math.Max(2, Math.Min(目标上限, 施法者上限 + 20));
        var 正差状态 = 状态 with
        {
            战场 = 状态.战场 with
            {
                单位 = [施法者 with { HP = 低施法者HP }, 目标 with { HP = 高目标HP }],
            },
            随机数 = 状态.随机数 with
            {
                当前回合概率表 = Enumerable.Repeat(1, 200).ToArray(),
                我方表位置 = 0,
                当前使用方 = 战场阵营.我军,
            },
        };
        var 正差 = 规则.施放(正差状态, 施法者.记录号, 70, 目标.记录号);
        Assert.Equal(
            高目标HP - 低施法者HP,
            规则.预览确定性招式伤害(
                正差状态,
                施法者 with { HP = 低施法者HP },
                70,
                目标 with { HP = 高目标HP }));
        Assert.Equal(
            低施法者HP,
            正差.单位.Single(项 => 项.记录号 == 目标.记录号).HP);
        Assert.Equal(
            Math.Min(施法者上限, 高目标HP),
            正差.单位.Single(项 => 项.记录号 == 施法者.记录号).HP);

        var 未命中状态 = 正差状态 with
        {
            随机数 = 正差状态.随机数 with
            {
                当前回合概率表 = Enumerable.Repeat(100, 200).ToArray(),
                我方表位置 = 0,
                当前使用方 = 战场阵营.我军,
                随机消耗序号 = 0,
            },
        };
        var 未命中 = 规则.施放(未命中状态, 施法者.记录号, 70, 目标.记录号);
        Assert.Equal(低施法者HP, 未命中.单位[0].HP);
        Assert.Equal(高目标HP, 未命中.单位[1].HP);
        Assert.Empty(未命中.命中目标记录号);
        Assert.Equal([目标.记录号], 未命中.未命中目标记录号);
        Assert.Equal(1, 未命中.随机数.我方表位置);
        Assert.Equal(0, 未命中.随机数.随机消耗序号);
    }

    [Fact]
    [Trait("类别", "真实模组")]
    public void 玩家招式伤害预览保留原版随机副作用而纯估值不污染随机()
    {
        var 模组 = 打开真实模组包() ?? throw new InvalidOperationException();
        var 状态 = 建立S00首回合状态(模组);
        var 施法者 = 状态.战场.单位.First(项 => 战场阵营关系.属于我方(项.阵营));
        var 目标 = 状态.战场.单位.First(项 => 战场阵营关系.属于敌方(项.阵营));
        var 规则 = new 第一阶段招式与物品规则(
            模组,
            第一阶段战场地图.读取(模组, 0));

        var 纯估值 = 规则.预览确定性招式伤害(状态, 施法者, 23, 目标);
        var 玩家预览 = 规则.预览原版玩家招式伤害(状态, 施法者, 23, 目标);
        Assert.Equal(纯估值, 玩家预览.伤害);
        Assert.True(玩家预览.伤害 > 0);
        Assert.Equal(状态.随机数.随机消耗序号 + 1, 玩家预览.随机数.随机消耗序号);

        var 状态类招式 = 规则.预览原版玩家招式伤害(状态, 施法者, 37, 目标);
        Assert.Equal(0, 状态类招式.伤害);
        Assert.Equal(状态.随机数.随机消耗序号, 状态类招式.随机数.随机消耗序号);

        var 生命交换 = 规则.预览原版玩家招式伤害(状态, 施法者, 70, 目标);
        Assert.Equal(目标.HP - 施法者.HP, 生命交换.伤害);
        Assert.Equal(状态.随机数.随机消耗序号, 生命交换.随机数.随机消耗序号);
    }

    [Fact]
    public void 原版内部招式伤害链分类表保持73字节边界()
    {
        var 表 = 当前版本战斗常量表.内部招式伤害链分类表0x00449BC3;
        Assert.Equal(73, 表.Count);
        Assert.All(Enumerable.Range(23, 10), 编号 => Assert.Equal(5, 表[编号]));
        Assert.All(Enumerable.Range(33, 4), 编号 => Assert.Equal(1, 表[编号]));
        Assert.Equal(4, 表[37]);
        Assert.Equal(2, 表[38]);
        Assert.Equal(3, 表[64]);
        Assert.Equal(3, 表[65]);
        Assert.Equal(0, 表[72]);
    }

    [Fact]
    [Trait("类别", "真实模组")]
    public void G03连续两击以后只发生一轮普通反击()
    {
        var 模组 = 打开真实模组包();
        if (模组 is null)
        {
            return;
        }

        var 战斗 = new 第一阶段战斗控制器(模组);
        var 状态 = 建立S00首回合状态(模组);
        var 单位 = 状态.战场.单位
            .Select(项 => 项 with { 在场 = false, 可以行动 = false })
            .ToArray();
        var 主角位置 = Array.FindIndex(单位, 项 => 项.静态人物号 == 0);
        var 镖师位置 = Array.FindIndex(单位, 项 => 项.静态人物号 == 202);
        单位[主角位置] = 单位[主角位置] with
        {
            在场 = true,
            可以行动 = true,
            HP = 500,
            坐标 = new 坐标(7, 14),
            朝向 = 0,
        };
        单位[镖师位置] = 单位[镖师位置] with
        {
            在场 = true,
            HP = 500,
            坐标 = new 坐标(7, 13),
            朝向 = 2,
        };
        var 概率表 = Enumerable.Repeat(100, 200).ToArray();
        概率表[0] = 1;
        概率表[1] = 1;
        概率表[2] = 1;
        概率表[3] = 1;
        概率表[6] = 1;
        状态 = 状态 with
        {
            战场 = 状态.战场 with { 单位 = 单位 },
            随机数 = 状态.随机数 with
            {
                全局随机状态 = 0,
                当前回合概率表 = 概率表,
                我方表位置 = 0,
                当前使用方 = 战场阵营.我军,
                随机消耗序号 = 0,
            },
        };

        var 结果 = 战斗.执行玩家动作(
            状态,
            new 玩家战斗动作(
                单位[主角位置].记录号,
                单位[主角位置].坐标,
                玩家战斗动作类型.普通攻击,
                单位[镖师位置].记录号));

        var 结果主角 = 结果.战场.单位[主角位置];
        var 结果镖师 = 结果.战场.单位[镖师位置];
        var 普通物理事件 = 结果.战场.表现事件
            .Where(项 => 项.类型 == 战斗表现事件类型.普通物理)
            .ToArray();
        Assert.Collection(
            普通物理事件,
            第一轮 =>
            {
                Assert.Equal(普通攻击表现类别.主动攻击, 第一轮.类别);
                Assert.Equal(0, 第一轮.攻击轮次);
                Assert.True(第一轮.命中);
                Assert.True(第一轮.重击);
                Assert.Equal(45, 第一轮.HP伤害);
                Assert.Equal(500, 第一轮.目标.HP);
                Assert.Equal(455, 第一轮.目标结算后.HP);
            },
            第二轮 =>
            {
                Assert.Equal(普通攻击表现类别.主动攻击, 第二轮.类别);
                Assert.Equal(1, 第二轮.攻击轮次);
                Assert.True(第二轮.命中);
                Assert.False(第二轮.重击);
                Assert.Equal(25, 第二轮.HP伤害);
                Assert.Equal(455, 第二轮.目标.HP);
                Assert.Equal(430, 第二轮.目标结算后.HP);
            },
            反击 =>
            {
                Assert.Equal(普通攻击表现类别.反击, 反击.类别);
                Assert.Equal(0, 反击.攻击轮次);
                Assert.True(反击.命中);
                Assert.False(反击.重击);
                Assert.Equal(23, 反击.HP伤害);
                Assert.Equal(500, 反击.目标.HP);
                Assert.Equal(477, 反击.目标结算后.HP);
            });
        Assert.DoesNotContain(
            普通物理事件,
            项 => 项.类别 == 普通攻击表现类别.反击 && 项.攻击轮次 == 1);
        Assert.DoesNotContain(
            普通物理事件,
            项 => 项.类别 == 普通攻击表现类别.反击后反击);
        Assert.Equal(477, 结果主角.HP);
        Assert.Equal(430, 结果镖师.HP);
        Assert.Equal(3596950572u, 结果.随机数.全局随机状态);
        Assert.Equal(概率表, 结果.随机数.当前回合概率表);
        Assert.Equal(8, 结果.随机数.我方表位置);
        Assert.Equal(0, 结果.随机数.敌方表位置);
        Assert.Equal(战场阵营.我军, 结果.随机数.当前使用方);
        Assert.Equal(4, 结果.随机数.随机消耗序号);
        Assert.Equal("反击第一轮后连续判定", 结果.随机数.当前动作);
        Assert.Equal(0, 结果.随机数.攻击轮次);
        Assert.Null(结果.随机数.目标位置);
        Assert.Equal((byte)0, 结果.随机数.概率来源阶段);
        Assert.Equal(0, 结果主角.朝向);
        Assert.Equal(2, 结果镖师.朝向);
    }

    [Fact]
    [Trait("类别", "真实模组")]
    public void 非法空格不会让主角瞬移或消耗行动()
    {
        var 模组 = 打开真实模组包();
        if (模组 is null)
        {
            return;
        }

        var 战斗 = new 第一阶段战斗控制器(模组);
        var 开局 = 建立S00首回合状态(模组);
        var 已选 = 战斗.确认(开局);
        var 远处 = 战斗.移动光标(已选, 10, 0);
        var 拒绝 = 战斗.确认(远处);

        var 主角 = 拒绝.战场.单位.Single(项 => 项.静态人物号 == 0);
        Assert.Equal(new 坐标(7, 14), 主角.坐标);
        Assert.True(主角.可以行动);
        Assert.Equal(主角.记录号, 拒绝.战场.当前选择记录号);
    }

    [Fact]
    [Trait("类别", "真实模组")]
    public void 自动推进无安全攻击且待命不能拉开时仍选择风险最低攻击()
    {
        var 模组 = 打开真实模组包();
        if (模组 is null)
        {
            return;
        }

        var 战斗 = new 第一阶段战斗控制器(模组);
        var 状态 = 建立S00首回合状态(模组);
        var 我方 = 状态.战场.单位.First(项 => 战场阵营关系.属于我方(项.阵营)) with
        {
            坐标 = new 坐标(10, 10),
            HP = 1,
            MP = 0,
            可以行动 = true,
            在场 = true,
            隐藏 = false,
            原版活动类型 = 2,
        };
        var 包围坐标 = new[]
        {
            new 坐标(10, 9),
            new 坐标(11, 10),
            new 坐标(10, 11),
            new 坐标(9, 10),
        };
        var 敌方 = 状态.战场.单位
            .Where(项 => 战场阵营关系.属于敌方(项.阵营))
            .OrderBy(项 => 项.记录号)
            .Take(包围坐标.Length)
            .Select((项, 位置) => 项 with
            {
                坐标 = 包围坐标[位置],
                HP = 5000,
                等级 = 99,
                可以行动 = true,
                在场 = true,
                隐藏 = false,
                原版活动类型 = 2,
            })
            .ToArray();
        Assert.Equal(包围坐标.Length, 敌方.Length);
        状态 = 状态 with
        {
            背包和金钱 = 状态.背包和金钱 with { 物品 = [] },
            战场 = 状态.战场 with
            {
                单位 = [我方, .. 敌方],
                当前阵营 = 战场阵营.我军,
                阶段 = "等待玩家选择",
            },
        };

        var 动作 = 战斗.选择一次自动我方动作(状态);

        Assert.NotNull(动作);
        Assert.Equal(玩家战斗动作类型.普通攻击, 动作!.类型);
        Assert.NotNull(动作.目标记录号);
    }

    [Fact]
    [Trait("类别", "真实模组")]
    public void 简单自动输入只能验证动作入口能稳定走到结局()
    {
        var 模组 = 打开真实模组包();
        if (模组 is null)
        {
            return;
        }

        var 战斗 = new 第一阶段战斗控制器(模组);
        var 状态 = 建立S00首回合状态(模组);
        for (var i = 0; i < 300 && 状态.战场.结果 == 战斗结果.未结束; i += 1)
        {
            状态 = 战斗.自动执行一次我方行动(状态);
            游戏状态核对器.核对(状态, 模组);
        }

        // 这项只验证内置推进工具不会卡在未结束状态。它不是攻略AI，
        // 战斗规则越来越接近原版以后，这套简单策略可能胜利也可能失败。
        Assert.NotEqual(战斗结果.未结束, 状态.战场.结果);
        Assert.InRange(状态.战场.回合, 1, 21);
    }

    [Fact]
    [Trait("类别", "真实模组")]
    public void 普通玩家和敌方动作经过战中事件可以稳定走到首战结局()
    {
        var 模组 = 打开真实模组包();
        if (模组 is null)
        {
            return;
        }

        var 战斗 = new 第一阶段战斗控制器(模组);
        var 解释器 = new 第一阶段EEX解释器(模组);
        var 派发器 = new S战场事件派发器(解释器);
        var 状态 = 建立S00首回合状态(模组);
        var 行动记录 = new List<string>();
        for (var i = 0; i < 300 && 状态.战场.结果 == 战斗结果.未结束; i += 1)
        {
            if (状态.战场.当前阵营 == 战场阵营.我军)
            {
                var 动作 = 战斗.选择一次自动我方动作(状态);
                Assert.NotNull(动作);
                行动记录.Add(
                    $"回合{状态.战场.回合}我方{动作!.行动者记录号}"
                    + $"{动作.类型}@{动作.落点.X},{动作.落点.Y}"
                    + $"->{动作.目标记录号?.ToString(System.Globalization.CultureInfo.InvariantCulture) ?? "-"}");
                状态 = 战斗.执行玩家动作(状态, 动作!);
            }
            else
            {
                行动记录.Add($"回合{状态.战场.回合}敌方扫描{状态.战场.敌方扫描位置}");
                状态 = 战斗.执行下一名敌方行动(状态);
            }

            状态 = 推进动作后事件(派发器, 状态);
            行动记录.Add(战斗终局摘要(状态));
        }

        Assert.NotEqual(
            战斗结果.未结束,
            状态.战场.结果);
        Assert.NotEmpty(行动记录);
    }

    [Fact]
    [Trait("类别", "真实模组")]
    public void 第一战职业招式和两种真实范围能从转换数据得到()
    {
        var 模组 = 打开真实模组包();
        if (模组 is null)
        {
            return;
        }

        var 状态 = 建立S00首回合状态(模组);
        var 规则 = new 第一阶段招式与物品规则(
            模组,
            第一阶段战场地图.读取(模组, 0));
        var 主角 = 状态.战场.单位.Single(项 => 项.静态人物号 == 0);
        var 林平之 = 状态.战场.单位.Single(项 => 项.静态人物号 == 3);

        Assert.Contains(5, 规则.取得职业已学招式(主角));
        Assert.Contains(23, 规则.取得职业已学招式(主角));
        Assert.Contains(10, 规则.取得职业已学招式(林平之));
        Assert.True(规则.在招式施法范围(5, new 坐标(5, 5), new 坐标(5, 8)));
        Assert.False(规则.在招式施法范围(5, new 坐标(5, 5), new 坐标(5, 9)));
        Assert.True(规则.在招式施法范围(23, new 坐标(5, 5), new 坐标(5, 9)));
    }

    [Fact]
    [Trait("类别", "真实模组")]
    public void 普通招式在随机波动前追加动态敌方组百分之五()
    {
        var 模组 = 打开真实模组包()!;
        var 基础状态 = 建立S00首回合状态(模组);
        var 施法者 = 基础状态.战场.单位.First(项 => 战场阵营关系.属于我方(项.阵营)) with
        {
            坐标 = new 坐标(10, 12),
        };
        var 目标 = 基础状态.战场.单位.First(项 => 战场阵营关系.属于敌方(项.阵营)) with
        {
            坐标 = new 坐标(10, 10),
            HP = 9999,
            原版阵营分类 = 3,
        };
        var 单位 = 基础状态.战场.单位
            .Select(项 => 项.记录号 == 施法者.记录号
                ? 施法者
                : 项.记录号 == 目标.记录号 ? 目标 : 项)
            .ToArray();
        var 规则 = new 第一阶段招式与物品规则(
            模组,
            第一阶段战场地图.读取(模组, 0));
        var 同组状态 = 基础状态 with
        {
            战场 = 基础状态.战场 with { 单位 = 单位 },
            全局剧情 = 基础状态.全局剧情 with { 敌军援军互相攻击值 = 0 },
        };
        var 分组状态 = 同组状态 with
        {
            全局剧情 = 同组状态.全局剧情 with { 敌军援军互相攻击值 = 1 },
        };

        var 同组伤害 = 规则.预览确定性招式伤害(同组状态, 施法者, 7, 目标);
        var 分组伤害 = 规则.预览确定性招式伤害(分组状态, 施法者, 7, 目标);

        Assert.Equal(
            unchecked((int)((uint)分组伤害
                + unchecked((uint)分组伤害 * 5u) / 100u)),
            同组伤害);
        var 同组命中率 = 规则.预览招式命中率(同组状态, 施法者, 7, 目标, 单位);
        var 分组命中率 = 规则.预览招式命中率(分组状态, 施法者, 7, 目标, 单位);
        Assert.True(
            同组命中率 > 分组命中率,
            $"动态阵营修正没有进入招式命中链：{同组命中率} <= {分组命中率}");
    }

    [Fact]
    [Trait("类别", "真实模组")]
    public void 群体招式绑定结果后按坐标稳定写回()
    {
        var 模组 = 打开真实模组包()!;
        var 基础状态 = 建立S00首回合状态(模组);
        var 单位 = 基础状态.战场.单位
            .Select(项 => 项 with { 在场 = false })
            .ToArray();
        var 施法位置 = Array.FindIndex(单位, 项 => 项.静态人物号 == 0);
        var 目标位置 = Enumerable.Range(0, 单位.Length)
            .Where(位置 => 位置 != 施法位置)
            .Take(5)
            .ToArray();
        var 目标坐标 = new[]
        {
            new 坐标(10, 10),
            new 坐标(10, 9),
            new 坐标(11, 10),
            new 坐标(10, 11),
            new 坐标(9, 10),
        };
        单位[施法位置] = 单位[施法位置] with
        {
            在场 = true,
            隐藏 = false,
            坐标 = new 坐标(8, 10),
            HP = 200,
            MP = byte.MaxValue,
            剧情已学招式号 = [7],
        };
        for (var 序号 = 0; 序号 < 目标位置.Length; 序号 += 1)
        {
            var 位置 = 目标位置[序号];
            单位[位置] = 单位[位置] with
            {
                在场 = true,
                隐藏 = false,
                阵营 = 战场阵营.敌军,
                原版阵营分类 = 2,
                坐标 = 目标坐标[序号],
                HP = 500,
                MP = 100,
            };
        }
        var 状态 = 基础状态 with
        {
            战场 = 基础状态.战场 with { 单位 = 单位 },
        };
        var 规则 = new 第一阶段招式与物品规则(
            模组,
            第一阶段战场地图.读取(模组, 0));

        var 结算 = 规则.施放(
            状态,
            单位[施法位置].记录号,
            7,
            单位[目标位置[0]].记录号);

        Assert.Equal(
            [
                单位[目标位置[1]].记录号,
                单位[目标位置[4]].记录号,
                单位[目标位置[0]].记录号,
                单位[目标位置[2]].记录号,
                单位[目标位置[3]].记录号,
            ],
            结算.目标记录号);
    }

    [Fact]
    [Trait("类别", "真实模组")]
    public void 当前七十二项招式都能按各自阵营范围天气和分派完整结算()
    {
        var 模组 = 打开真实模组包()!;
        var 基础状态 = 建立S00首回合状态(模组);
        var 规则 = new 第一阶段招式与物品规则(
            模组,
            第一阶段战场地图.读取(模组, 0));

        foreach (var 招式号 in Enumerable.Range(2, 72))
        {
            var 单位 = 基础状态.战场.单位.ToArray();
            var 施法位置 = Array.FindIndex(单位, 项 => 项.静态人物号 == 0);
            var 友军位置 = Array.FindIndex(
                单位,
                项 => 项.记录号 != 单位[施法位置].记录号
                    && 战场阵营关系.同一方(项.阵营, 单位[施法位置].阵营));
            var 敌军位置 = Array.FindIndex(单位, 项 => 战场阵营关系.属于敌方(项.阵营));
            var 施法坐标 = new 坐标(8, 8);
            var 目标同方 = 规则.招式目标同阵营(招式号);
            var 目标位置 = 规则.招式直接作用自己(招式号)
                ? 施法位置
                : 目标同方 ? 友军位置 : 敌军位置;
            var 目标坐标 = 规则.招式直接作用自己(招式号)
                ? 施法坐标
                : Enumerable.Range(-4, 9)
                    .SelectMany(dx => Enumerable.Range(-4, 9).Select(dy => new 坐标(
                        施法坐标.X + dx,
                        施法坐标.Y + dy)))
                    .First(坐标 => 规则.在招式施法范围(招式号, 施法坐标, 坐标));

            for (var i = 0; i < 单位.Length; i += 1)
            {
                单位[i] = 单位[i] with { 在场 = i is var 位置 && (位置 == 施法位置 || 位置 == 目标位置) };
            }

            单位[施法位置] = 单位[施法位置] with
            {
                坐标 = 施法坐标,
                MP = byte.MaxValue,
                剧情已学招式号 = [招式号],
            };
            单位[目标位置] = 单位[目标位置] with
            {
                坐标 = 目标坐标,
                HP = Math.Max(1, 单位[目标位置].HP),
                MP = Math.Max(1, 单位[目标位置].MP),
            };
            var 状态 = 基础状态 with
            {
                战场 = 基础状态.战场 with { 单位 = 单位 },
            };

            if (!规则.招式天气允许(状态, 招式号))
            {
                状态 = Enumerable.Range(0, 5)
                    .SelectMany(天气类别 => Enumerable.Range(0, 6)
                        .Select(天气 => 状态 with
                        {
                            战场 = 状态.战场 with
                            {
                                天气 = 天气,
                                临时全局值 = 状态.战场.临时全局值
                                    .Where(项 => 项.名称 != "天气类别")
                                    .Append(new 命名整数状态("天气类别", 天气类别))
                                    .ToArray(),
                            },
                        }))
                    .First(候选 => 规则.招式天气允许(候选, 招式号));
            }

            try
            {
                var 结算 = 规则.施放(
                    状态,
                    单位[施法位置].记录号,
                    招式号,
                    单位[目标位置].记录号,
                    延后额外移动结算: 规则.招式进入额外移动(招式号));
                Assert.Equal(招式号, 结算.招式号);
                Assert.Equal(单位.Length, 结算.单位.Length);
            }
            catch (Exception 异常)
            {
                Assert.Fail($"招式{招式号}（{模组.DATA.招式[招式号].名称}）没有完成结算：{异常.Message}");
            }
        }
    }

    [Fact]
    [Trait("类别", "真实模组")]
    public void 剧情额外教会的招式进入战场后不会丢失()
    {
        var 模组 = 打开真实模组包();
        if (模组 is null)
        {
            return;
        }

        var 状态 = 建立S00首回合状态(模组);
        var 规则 = new 第一阶段招式与物品规则(
            模组,
            第一阶段战场地图.读取(模组, 0));
        var 主角 = 状态.战场.单位.Single(项 => 项.静态人物号 == 0) with
        {
            剧情已学招式号 = [73],
        };

        Assert.Contains(73, 规则.取得职业已学招式(主角));
    }

    [Theory]
    [InlineData(58, 0, 5)]
    [InlineData(59, 4, 0)]
    [InlineData(60, 0, 3)]
    [InlineData(60, 1, 4)]
    [InlineData(60, 2, 1)]
    [InlineData(60, 3, 2)]
    [InlineData(60, 4, 1)]
    [Trait("类别", "真实模组")]
    public void 三种主动天气招式写入当前天气类别的准确序号(int 招式号, int 天气类别, int 预期序号)
    {
        var 模组 = 打开真实模组包();
        if (模组 is null)
        {
            return;
        }

        var 状态 = 建立S00首回合状态(模组);
        var 单位 = 状态.战场.单位.ToArray();
        var 主角位置 = Array.FindIndex(单位, 项 => 项.静态人物号 == 0);
        单位[主角位置] = 单位[主角位置] with
        {
            MP = 100,
            剧情已学招式号 = [招式号],
        };
        var 临时 = 状态.战场.临时全局值
            .Where(项 => 项.名称 != "天气类别")
            .Append(new 命名整数状态("天气类别", 天气类别))
            .ToArray();
        状态 = 状态 with { 战场 = 状态.战场 with { 单位 = 单位, 临时全局值 = 临时 } };
        var 规则 = new 第一阶段招式与物品规则(模组, 第一阶段战场地图.读取(模组, 0));
        var 预期随机 = new 兼容随机数(状态.随机数);
        _ = 预期随机.小于(8);

        var 结算 = 规则.施放(
            状态,
            单位[主角位置].记录号,
            招式号,
            单位[主角位置].记录号);

        Assert.Equal(预期序号, 结算.新天气序号);
        Assert.Equal(预期随机.导出().全局随机状态, 结算.随机数.全局随机状态);
        Assert.Equal(状态.随机数.随机消耗序号 + 1, 结算.随机数.随机消耗序号);
        Assert.Equal(状态.随机数.当前回合概率表, 结算.随机数.当前回合概率表);
        Assert.Equal(状态.随机数.我方表位置, 结算.随机数.我方表位置);
        Assert.Equal(状态.随机数.敌方表位置, 结算.随机数.敌方表位置);
    }

    [Fact]
    [Trait("类别", "真实模组")]
    public void 自动天气先消费一次随机再生成下一回合概率表()
    {
        var 模组 = 打开真实模组包() ?? throw new InvalidOperationException();
        var 战斗 = new 第一阶段战斗控制器(模组);
        var 派发器 = new S战场事件派发器(new 第一阶段EEX解释器(模组));
        var 协调器 = new 第一阶段战场回合协调器(new 第一阶段EEX解释器(模组));
        var 状态 = 战斗.建立自动区调度(建立S00Phase2自动边界(模组));
        for (var i = 0; i < 256 && 状态.战场.总循环继续点 != 战场总循环继续点.Phase2完成; i += 1)
        {
            var 下一步 = 战斗.执行下一名敌方行动(状态);
            状态 = 下一步.战场.动作收尾 is null ? 下一步 : 推进动作后事件(派发器, 下一步);
        }
        Assert.Equal(战场总循环继续点.Phase2完成, 状态.战场.总循环继续点);
        var 消费前 = 存档回归工具.写出销毁并读回(状态, 模组, "自动天气消费前");
        var 消费前随机 = 消费前.随机数.随机消耗序号;
        var 首次推进 = 协调器.推进(消费前);
        Assert.Equal(2, 首次推进.状态.战场.回合);
        Assert.Equal(消费前随机 + 1, 首次推进.状态.随机数.随机消耗序号);
        Assert.Equal((byte)0, 首次推进.状态.战场.原版回合阶段);
        Assert.NotNull(首次推进.状态.战场.战场回合阶段S);

        var 已消费回读 = 存档回归工具.写出销毁并读回(首次推进.状态, 模组, "自动天气消费后");
        Assert.Equal(首次推进.状态.随机数.随机消耗序号, 已消费回读.随机数.随机消耗序号);
        var 结果 = 协调器.推进(已消费回读);
        while (结果.类型 == 剧本推进结果类型.等待)
        {
            结果 = 协调器.推进(结果.状态, 建立战场扫描测试输入(结果.等待!));
        }
        Assert.Equal(消费前随机 + 201, 结果.状态.随机数.随机消耗序号);
    }

    [Fact]
    [Trait("类别", "真实模组")]
    public void 七继续点都由正式生产者建立且读回后交正式协调器得到同一结果()
    {
        var 模组 = 打开真实模组包() ?? throw new InvalidOperationException();
        var 战斗 = new 第一阶段战斗控制器(模组);
        var 派发器 = new S战场事件派发器(new 第一阶段EEX解释器(模组));
        static 游戏状态 消费表现(游戏状态 当前) =>
            战斗表现模式规则.消费表现队列(当前, 战斗表现模式.快速);

        var 检查点 = new List<(战场总循环继续点 继续点, 游戏状态 状态)>();
        var 状态 = 消费表现(进入S00Phase1玩家边界(模组));
        检查点.Add((战场总循环继续点.Phase1阶段S, 状态));

        状态 = 消费表现(推进自动阶段S到结束(战斗, 派发器, 状态));
        检查点.Add((战场总循环继续点.Phase1自动调度, 状态));

        状态 = 战斗.建立自动区调度(状态);
        for (var i = 0;
             i < 256 && 状态.战场.总循环继续点 != 战场总循环继续点.Phase2前置;
             i += 1)
        {
            var 下一步 = 战斗.执行下一名敌方行动(状态);
            状态 = 下一步.战场.动作收尾 is null
                ? 下一步
                : 推进动作后事件(派发器, 下一步);
            状态 = 消费表现(状态);
        }
        Assert.Equal(战场总循环继续点.Phase2前置, 状态.战场.总循环继续点);
        检查点.Add((战场总循环继续点.Phase2前置, 状态));

        状态 = 消费表现(战斗.执行Phase2前置(状态));
        检查点.Add((战场总循环继续点.Phase2阶段S, 状态));

        状态 = 消费表现(推进自动阶段S到结束(战斗, 派发器, 状态));
        检查点.Add((战场总循环继续点.Phase2阶段效果, 状态));

        状态 = 消费表现(战斗.执行Phase2阶段效果(状态));
        检查点.Add((战场总循环继续点.Phase2自动调度, 状态));

        状态 = 战斗.建立自动区调度(状态);
        for (var i = 0;
             i < 256 && 状态.战场.总循环继续点 != 战场总循环继续点.Phase2完成;
             i += 1)
        {
            var 下一步 = 战斗.执行下一名敌方行动(状态);
            状态 = 下一步.战场.动作收尾 is null
                ? 下一步
                : 推进动作后事件(派发器, 下一步);
            状态 = 消费表现(状态);
        }
        Assert.Equal(战场总循环继续点.Phase2完成, 状态.战场.总循环继续点);
        检查点.Add((战场总循环继续点.Phase2完成, 状态));

        Assert.Equal(Enum.GetValues<战场总循环继续点>().Length, 检查点.Count);
        foreach (var (继续点, 直接状态) in 检查点)
        {
            Assert.Equal(继续点, 直接状态.战场.总循环继续点);
            Assert.Null(直接状态.战场.动作收尾);
            Assert.Empty(直接状态.战场.表现事件);
            Assert.Empty(直接状态.战场.雷具表现事件);
            var 回读状态 = 存档回归工具.写出销毁并读回(
                直接状态,
                模组,
                $"七继续点-{继续点}");
            var 直接结果 = new 第一阶段战场回合协调器(
                new 第一阶段EEX解释器(模组)).推进(直接状态);
            var 回读结果 = new 第一阶段战场回合协调器(
                new 第一阶段EEX解释器(模组)).推进(回读状态);

            Assert.Equal(直接结果.类型, 回读结果.类型);
            Assert.Equal(直接结果.等待, 回读结果.等待);
            Assert.True(
                游戏状态比较器.比较(直接结果.状态, 回读结果.状态).完全一致,
                继续点.ToString());
            Assert.Equal(
                直接结果.状态.随机数.随机消耗序号,
                回读结果.状态.随机数.随机消耗序号);
            Assert.Equal(
                直接结果.状态.随机数.我方表位置,
                回读结果.状态.随机数.我方表位置);
            Assert.Equal(
                直接结果.状态.随机数.敌方表位置,
                回读结果.状态.随机数.敌方表位置);
            Assert.Equal(
                直接结果.状态.战场.敌方行动调度,
                回读结果.状态.战场.敌方行动调度);
            Assert.Equal(
                直接结果.状态.战场.战场回合阶段S,
                回读结果.状态.战场.战场回合阶段S);
            Assert.Equal(
                直接结果.状态.战场.事件扫描下一段,
                回读结果.状态.战场.事件扫描下一段);
        }
    }

    [Fact]
    [Trait("类别", "真实模组")]
    public void G04凝血神爪固定输入的命中伤害MP和随机消耗一致()
    {
        var 模组 = 打开真实模组包();
        if (模组 is null)
        {
            return;
        }

        var 状态 = 建立S00首回合状态(模组);
        var 单位 = 状态.战场.单位.ToArray();
        var 主角位置 = Array.FindIndex(单位, 项 => 项.静态人物号 == 0);
        var 目标位置 = Array.FindIndex(单位, 项 => 项.阵营 == 战场阵营.敌军);
        单位[主角位置] = 单位[主角位置] with { 坐标 = new 坐标(5, 5), MP = 30 };
        单位[目标位置] = 单位[目标位置] with
        {
            坐标 = new 坐标(5, 8),
            朝向 = 0,
        };
        状态 = 状态 with
        {
            战场 = 状态.战场 with { 单位 = 单位 },
            随机数 = 状态.随机数 with
            {
                全局随机状态 = 2,
                当前回合概率表 = Enumerable.Repeat(1, 200).ToArray(),
                我方表位置 = 0,
                当前使用方 = 战场阵营.我军,
                随机消耗序号 = 0,
            },
        };
        var 规则 = new 第一阶段招式与物品规则(
            模组,
            第一阶段战场地图.读取(模组, 0));

        var 第一次 = 规则.施放(
            状态,
            单位[主角位置].记录号,
            5,
            单位[目标位置].记录号);
        var 第二次 = 规则.施放(
            状态,
            单位[主角位置].记录号,
            5,
            单位[目标位置].记录号);

        Assert.Equal(22, 第一次.单位[主角位置].MP);
        Assert.Equal(4, 第一次.单位[主角位置].SP);
        Assert.Equal(2, 第一次.单位[主角位置].朝向);
        Assert.Equal([单位[目标位置].记录号], 第一次.命中目标记录号);
        Assert.Empty(第一次.未命中目标记录号);
        Assert.Equal(31, 第一次.目标伤害.Single().值);
        Assert.Equal(102, 第一次.单位[目标位置].HP);
        Assert.Equal(15, 第一次.单位[目标位置].SP);
        Assert.Equal(1, 第一次.随机数.我方表位置);
        Assert.Equal(1, 第一次.随机数.随机消耗序号);
        Assert.Equal(第一次.命中目标记录号, 第二次.命中目标记录号);
        Assert.Equal(第一次.未命中目标记录号, 第二次.未命中目标记录号);
        Assert.Equal(第一次.目标伤害, 第二次.目标伤害);
        Assert.Equal(第一次.单位, 第二次.单位);
        Assert.Equal(第一次.随机数.全局随机状态, 第二次.随机数.全局随机状态);
        Assert.Equal(第一次.随机数.我方表位置, 第二次.随机数.我方表位置);
        Assert.Single(第一次.命中目标记录号.Concat(第一次.未命中目标记录号));
        if (第一次.命中目标记录号.Count == 1)
        {
            var 目标伤害 = 第一次.目标伤害.Single().值;
            Assert.Equal(
                Math.Max(1, 目标伤害 / 2),
                第一次.单位[目标位置].SP);
        }
        Assert.True(第一次.随机数.随机消耗序号 > 状态.随机数.随机消耗序号);
    }

    [Fact]
    [Trait("类别", "真实模组")]
    public void G05擒拿手按原版分别判定状态和HP伤害()
    {
        var 模组 = 打开真实模组包();
        if (模组 is null)
        {
            return;
        }

        var 状态 = 建立S00首回合状态(模组);
        var 单位 = 状态.战场.单位.ToArray();
        var 主角位置 = Array.FindIndex(单位, 项 => 项.静态人物号 == 0);
        var 第一目标位置 = Array.FindIndex(单位, 项 => 项.静态人物号 == 202);
        var 第二目标位置 = Array.FindIndex(单位, 项 => 项.静态人物号 == 203);
        单位[主角位置] = 单位[主角位置] with { 坐标 = new 坐标(5, 5), MP = 30 };
        单位[第一目标位置] = 单位[第一目标位置] with { 坐标 = new 坐标(5, 8) };
        单位[第二目标位置] = 单位[第二目标位置] with { 坐标 = new 坐标(5, 9) };
        状态 = 状态 with
        {
            战场 = 状态.战场 with { 单位 = 单位 },
            随机数 = 状态.随机数 with
            {
                当前回合概率表 = Enumerable.Repeat(1, 200).ToArray(),
                我方表位置 = 0,
                当前使用方 = 战场阵营.我军,
                随机消耗序号 = 0,
            },
        };
        var 规则 = new 第一阶段招式与物品规则(
            模组,
            第一阶段战场地图.读取(模组, 0));

        var 结算 = 规则.施放(
            状态,
            单位[主角位置].记录号,
            23,
            单位[第一目标位置].记录号);

        Assert.Equal(
            [单位[第一目标位置].记录号, 单位[第二目标位置].记录号],
            结算.命中目标记录号);
        Assert.Empty(结算.未命中目标记录号);
        Assert.Equal(2, 结算.目标伤害.Count);
        Assert.Equal(22, 结算.单位[主角位置].MP);
        Assert.Equal(4, 结算.单位[主角位置].SP);
        Assert.True(结算.单位[第一目标位置].HP < 单位[第一目标位置].HP);
        Assert.True(结算.单位[第二目标位置].HP < 单位[第二目标位置].HP);
        Assert.Equal(
            0,
            结算.单位[第一目标位置].临时状态
                .Single(项 => 项.名称 == "能力档:3").值);
        Assert.Equal(
            0,
            结算.单位[第二目标位置].临时状态
                .Single(项 => 项.名称 == "能力档:3").值);
        Assert.Equal(4, 结算.随机数.我方表位置);
        Assert.Equal(2, 结算.随机数.随机消耗序号);
    }

    [Fact]
    [Trait("类别", "真实模组")]
    public void 擒拿手状态命中与伤害命中互相独立()
    {
        var 模组 = 打开真实模组包() ?? throw new InvalidOperationException();
        var 基础 = 建立S00首回合状态(模组);
        var 施法者 = 基础.战场.单位.First(项 => 战场阵营关系.属于我方(项.阵营)) with
        {
            坐标 = new 坐标(5, 5),
            MP = 100,
            剧情已学招式号 = [23],
        };
        var 目标 = 基础.战场.单位.First(项 => 战场阵营关系.属于敌方(项.阵营)) with
        {
            坐标 = new 坐标(5, 8),
            HP = 500,
            临时状态 = 基础.战场.单位.First(项 => 战场阵营关系.属于敌方(项.阵营))
                .临时状态
                .Where(项 => 项.名称 != "能力档:3")
                .Append(new 命名整数状态("能力档:3", 3))
                .ToArray(),
        };
        var 规则 = new 第一阶段招式与物品规则(
            模组,
            第一阶段战场地图.读取(模组, 0));
        var 命中率 = 规则.预览招式命中率(基础, 施法者, 23, 目标, [施法者, 目标]);
        var 失败抽签数 = 命中率 >= 85 ? 2 : 1;

        var 状态中伤害失概率 = Enumerable.Repeat(100, 200).ToArray();
        状态中伤害失概率[0] = 1;
        var 状态中伤害失状态 = 基础 with
        {
            战场 = 基础.战场 with { 单位 = [施法者, 目标] },
            随机数 = 基础.随机数 with
            {
                当前回合概率表 = 状态中伤害失概率,
                我方表位置 = 0,
                当前使用方 = 战场阵营.我军,
                随机消耗序号 = 0,
            },
        };
        var 状态中伤害失 = 规则.施放(
            状态中伤害失状态,
            施法者.记录号,
            23,
            目标.记录号);
        Assert.Equal(0, 状态中伤害失.单位[1].临时状态.Single(项 => 项.名称 == "能力档:3").值);
        Assert.Equal(目标.HP, 状态中伤害失.单位[1].HP);
        Assert.Empty(状态中伤害失.目标伤害);
        Assert.Equal(1 + 失败抽签数, 状态中伤害失.随机数.我方表位置);
        Assert.Equal(0, 状态中伤害失.随机数.随机消耗序号);

        var 状态失伤害中概率 = Enumerable.Repeat(100, 200).ToArray();
        状态失伤害中概率[失败抽签数] = 1;
        var 状态失伤害中状态 = 基础 with
        {
            战场 = 基础.战场 with { 单位 = [施法者, 目标] },
            随机数 = 基础.随机数 with
            {
                当前回合概率表 = 状态失伤害中概率,
                我方表位置 = 0,
                当前使用方 = 战场阵营.我军,
                随机消耗序号 = 0,
            },
        };
        var 状态失伤害中 = 规则.施放(
            状态失伤害中状态,
            施法者.记录号,
            23,
            目标.记录号);
        Assert.Equal(3, 状态失伤害中.单位[1].临时状态.Single(项 => 项.名称 == "能力档:3").值);
        Assert.True(状态失伤害中.单位[1].HP < 目标.HP);
        Assert.Single(状态失伤害中.目标伤害);
        Assert.Equal(失败抽签数 + 1, 状态失伤害中.随机数.我方表位置);
        Assert.Equal(1, 状态失伤害中.随机数.随机消耗序号);
    }

    [Fact]
    [Trait("类别", "真实模组")]
    public void AI首目标资格会排除重复中毒且不消费随机数()
    {
        var 模组 = 打开真实模组包()!;
        var 状态 = 建立S00首回合状态(模组);
        var 施法者 = 状态.战场.单位.First(项 => 战场阵营关系.属于敌方(项.阵营)) with
        {
            坐标 = new 坐标(5, 5),
            MP = 100,
            原版AI分类 = 1,
            剧情已学招式号 = [33],
        };
        var 原目标 = 状态.战场.单位.First(项 => 战场阵营关系.属于我方(项.阵营));
        var 目标 = 原目标 with
        {
            坐标 = new 坐标(5, 8),
            临时状态 = 原目标.临时状态
                .Where(项 => 项.名称 != "异常状态位")
                .Append(new 命名整数状态("异常状态位", 0x10))
                .ToArray(),
        };
        状态 = 状态 with { 战场 = 状态.战场 with { 单位 = [施法者, 目标] } };
        var 地图 = 第一阶段战场地图.读取(模组, 0);
        var 规则 = new 第一阶段招式与物品规则(模组, 地图);
        var AI = new 第一阶段敌方行动选择(模组, 地图);
        var 随机 = new 兼容随机数(状态.随机数 with { 随机消耗序号 = 0 });

        Assert.False(规则.首目标效果资格成立(状态, 施法者, 33, 目标));
        Assert.True(规则.首目标效果资格成立(
            状态,
            施法者 with { 原版AI分类 = 7 },
            33,
            目标));
        Assert.Equal(
            0,
            AI.计算招式目标分(
                状态,
                [施法者, 目标],
                施法者,
                1,
                33,
                目标,
                null,
                0,
                随机));
        Assert.Equal(0, 随机.导出().随机消耗序号);
    }

    [Fact]
    [Trait("类别", "真实模组")]
    public void 首目标十八类资格保留能力档方针七和固定机械边界()
    {
        var 模组 = 打开真实模组包()!;
        var 状态 = 建立S00首回合状态(模组);
        var 规则 = new 第一阶段招式与物品规则(
            模组,
            第一阶段战场地图.读取(模组, 0));
        var 施法者 = 状态.战场.单位.First(项 => 战场阵营关系.属于敌方(项.阵营)) with
        {
            原版AI分类 = 1,
        };
        var 原目标 = 状态.战场.单位.First(项 => 战场阵营关系.属于我方(项.阵营));
        战场单位状态 写能力档(战场单位状态 单位, int 位置, int 值) => 单位 with
        {
            临时状态 = 单位.临时状态
                .Where(项 => 项.名称 != $"能力档:{位置}")
                .Append(new 命名整数状态($"能力档:{位置}", 值))
                .ToArray(),
        };

        Assert.False(规则.首目标效果资格成立(状态, 施法者, 23, 写能力档(原目标, 3, 2)));
        Assert.True(规则.首目标效果资格成立(状态, 施法者, 23, 写能力档(原目标, 3, 1)));
        Assert.False(规则.首目标效果资格成立(状态, 施法者, 49, 写能力档(原目标, 3, 4)));
        Assert.True(规则.首目标效果资格成立(
            状态,
            施法者 with { 原版AI分类 = 7 },
            49,
            写能力档(原目标, 3, 4)));
        Assert.False(规则.首目标效果资格成立(
            状态,
            施法者,
            57,
            原目标 with { 记录号 = 施法者.记录号 + 256 }));
        Assert.False(规则.首目标效果资格成立(
            状态,
            施法者,
            61,
            原目标 with { 原版行动状态位 = 0x04, 原版阵营分类 = 0 }));
        Assert.True(规则.首目标效果资格成立(
            状态,
            施法者,
            61,
            原目标 with { 原版行动状态位 = 0x04, 原版阵营分类 = 1 }));
        Assert.True(规则.首目标效果资格成立(状态, 施法者, 62, 原目标));
    }

    [Fact]
    [Trait("类别", "真实模组")]
    public void 六脉伤害分支先随机选效果再独立判命中()
    {
        var 模组 = 打开真实模组包() ?? throw new InvalidOperationException();
        var 基础 = 建立S00首回合状态(模组);
        var 施法者 = 基础.战场.单位.First(项 => 战场阵营关系.属于我方(项.阵营)) with
        {
            坐标 = new 坐标(5, 5),
            MP = 100,
            剧情已学招式号 = [38],
        };
        var 目标 = 基础.战场.单位.First(项 => 战场阵营关系.属于敌方(项.阵营)) with
        {
            坐标 = new 坐标(5, 8),
            HP = 500,
            临时状态 = 基础.战场.单位.First(项 => 战场阵营关系.属于敌方(项.阵营))
                .临时状态.Where(项 => 项.名称 != "异常状态位").ToArray(),
        };
        var 规则 = new 第一阶段招式与物品规则(
            模组,
            第一阶段战场地图.读取(模组, 0));
        var 命中状态 = 基础 with
        {
            战场 = 基础.战场 with { 单位 = [施法者, 目标] },
            随机数 = 基础.随机数 with
            {
                全局随机状态 = 0,
                当前回合概率表 = Enumerable.Repeat(1, 200).ToArray(),
                我方表位置 = 0,
                当前使用方 = 战场阵营.我军,
                随机消耗序号 = 0,
            },
        };

        var 伤害分支 = 规则.施放(命中状态, 施法者.记录号, 38, 目标.记录号);
        Assert.True(伤害分支.单位[1].HP < 目标.HP);
        Assert.Single(伤害分支.目标伤害);
        Assert.Equal(1, 伤害分支.随机数.我方表位置);
        Assert.Equal(2, 伤害分支.随机数.随机消耗序号);

        var 五毒命中率 = 规则.预览招式命中率(基础, 施法者, 33, 目标, [施法者, 目标]);
        var 五毒失败抽签数 = 五毒命中率 >= 85 ? 2 : 1;
        var 伤害失状态 = 命中状态 with
        {
            随机数 = 命中状态.随机数 with
            {
                全局随机状态 = 2,
                当前回合概率表 = Enumerable.Repeat(100, 200).ToArray(),
                我方表位置 = 0,
                随机消耗序号 = 0,
            },
        };
        var 伤害失但中毒 = 规则.施放(伤害失状态, 施法者.记录号, 38, 目标.记录号);
        Assert.Equal(目标.HP, 伤害失但中毒.单位[1].HP);
        Assert.Empty(伤害失但中毒.目标伤害);
        Assert.NotEqual(
            0,
            伤害失但中毒.单位[1].临时状态.Single(项 => 项.名称 == "异常状态位").值 & 0x10);
        Assert.Equal(五毒失败抽签数, 伤害失但中毒.随机数.我方表位置);
        Assert.Equal(1, 伤害失但中毒.随机数.随机消耗序号);
    }

    [Fact]
    [Trait("类别", "真实模组")]
    public void 青龙掌法五击每击都独立判命中和伤害波动()
    {
        var 模组 = 打开真实模组包() ?? throw new InvalidOperationException();
        var 基础 = 建立S00首回合状态(模组);
        var 施法者 = 基础.战场.单位.First(项 => 战场阵营关系.属于我方(项.阵营)) with
        {
            坐标 = new 坐标(5, 5),
            MP = 100,
            剧情已学招式号 = [64],
        };
        var 目标 = 基础.战场.单位.First(项 => 战场阵营关系.属于敌方(项.阵营)) with
        {
            坐标 = new 坐标(5, 7),
            HP = 5000,
        };
        var 状态 = 基础 with
        {
            战场 = 基础.战场 with { 单位 = [施法者, 目标] },
            随机数 = 基础.随机数 with
            {
                全局随机状态 = 0,
                当前回合概率表 = Enumerable.Repeat(1, 200).ToArray(),
                我方表位置 = 0,
                当前使用方 = 战场阵营.我军,
                随机消耗序号 = 0,
            },
        };
        var 规则 = new 第一阶段招式与物品规则(
            模组,
            第一阶段战场地图.读取(模组, 0));

        var 结算 = 规则.施放(状态, 施法者.记录号, 64, 目标.记录号);

        Assert.Equal(5, 结算.目标记录号.Count);
        Assert.Equal(5, 结算.命中目标记录号.Count);
        Assert.Equal(5, 结算.目标伤害.Count);
        Assert.Equal(5, 结算.随机数.我方表位置);
        Assert.Equal(5, 结算.随机数.随机消耗序号);
    }

    [Fact]
    [Trait("类别", "真实模组")]
    public void G06玉真散只恢复上限以内并扣除一件()
    {
        var 模组 = 打开真实模组包();
        if (模组 is null)
        {
            return;
        }

        var 状态 = 建立S00首回合状态(模组);
        var 单位 = 状态.战场.单位.ToArray();
        var 主角位置 = Array.FindIndex(单位, 项 => 项.静态人物号 == 0);
        单位[主角位置] = 单位[主角位置] with { HP = 1, SP = 7 };
        var SP同步 = 人物共享SP规则.写入(
            状态.队伍与人物,
            单位,
            单位[主角位置].静态人物号,
            7);
        单位 = SP同步.单位.ToArray();
        状态 = 状态 with
        {
            队伍与人物 = SP同步.队伍与人物,
            战场 = 状态.战场 with { 单位 = 单位 },
            背包和金钱 = 状态.背包和金钱 with
            {
                物品 = [new 物品数量状态(87, 2)],
            },
        };
        var 执行前SP = 人物共享SP规则.读取(状态, 单位[主角位置]);
        var 规则 = new 第一阶段招式与物品规则(
            模组,
            第一阶段战场地图.读取(模组, 0));

        var 结算 = 规则.使用恢复药(
            状态,
            单位[主角位置].记录号,
            87,
            单位[主角位置].记录号);

        Assert.Equal(80, 结算.实际恢复HP);
        Assert.Equal(81, 结算.单位[主角位置].HP);
        Assert.Equal(执行前SP, 结算.单位[主角位置].SP);
        Assert.Equal(执行前SP, 人物共享SP规则.读取(结算.队伍与人物, 单位[主角位置].静态人物号));
        Assert.Equal(1, 结算.背包和金钱.物品.Single(项 => 项.物品号 == 87).数量);
    }

    [Fact]
    [Trait("类别", "真实模组")]
    public void 正式物品入口按低BYTE查定义且只在成功后扣一次()
    {
        var 模组 = 打开真实模组包();
        if (模组 is null)
        {
            return;
        }

        // 直接合成一名战场单位，不推进R00，也不依赖第一关剧情。
        var 基础 = 新游戏状态工厂.建立(模组, Guid.NewGuid(), DateTimeOffset.UnixEpoch);
        var 主角 = 基础.队伍与人物.人物[0];
        var 单位 = new[]
        {
            new 战场单位状态(
                记录号: 0,
                静态人物号: 主角.静态人物号,
                阵营: 战场阵营.我军,
                坐标: new 坐标(5, 5),
                朝向: 0,
                在场: true,
                HP: 1,
                MP: 0,
                可以行动: true,
                职业号: 主角.职业号,
                等级: 主角.等级,
                武器号: -1,
                防具号: -1,
                辅助号: -1,
                AI方针: "主动出击",
                AI目标记录号: null,
                AI目标坐标: null,
                累计受击次数: 0,
                SP: 0,
                经验: 0,
                临时状态: []),
        };
        const int 主角位置 = 0;
        var 状态 = 基础 with
        {
            战场 = 基础.战场 with { 进行中 = true, 单位 = 单位 },
            背包和金钱 = 基础.背包和金钱 with
            {
                物品 = [new 物品数量状态(87, 2)],
            },
        };
        var 规则 = new 第一阶段招式与物品规则(
            模组,
            第一阶段战场地图.读取(模组, 0));

        // 343的低八位是87。原版0x41DC40把定义查找和库存扣除都当BYTE。
        Assert.True(规则.可以使用战斗物品(
            状态,
            单位[主角位置],
            343,
            单位[主角位置]));
        var 成功 = 规则.使用物品(
            状态,
            单位[主角位置].记录号,
            343,
            单位[主角位置].记录号);

        Assert.Equal(87, 成功.物品号);
        Assert.Equal(1, 成功.背包和金钱.物品.Single(项 => 项.物品号 == 87).数量);

        var 等级药 = 模组.物品.Single(项 => 项.类型 == 83).物品号;
        单位[主角位置] = 单位[主角位置] with { 等级 = 99 };
        var 失败状态 = 基础 with
        {
            战场 = 基础.战场 with { 单位 = 单位 },
            背包和金钱 = 基础.背包和金钱 with
            {
                物品 = [new 物品数量状态(等级药, 2)],
            },
        };

        Assert.False(规则.可以使用战斗物品(
            失败状态,
            单位[主角位置],
            等级药,
            单位[主角位置]));
        Assert.Throws<InvalidOperationException>(() => 规则.使用物品(
            失败状态,
            单位[主角位置].记录号,
            等级药,
            单位[主角位置].记录号));
        Assert.Equal(2, 失败状态.背包和金钱.物品.Single().数量);
    }

    [Fact]
    [Trait("类别", "真实模组")]
    public void 十七种药品都会出现在战斗菜单并能选择合法目标()
    {
        var 模组 = 打开真实模组包()!;
        var 控制器 = new 第一阶段战斗控制器(模组);
        var 状态 = 建立S00首回合状态(模组);
        var 单位 = 状态.战场.单位.ToArray();
        var 主角位置 = Array.FindIndex(单位, 项 => 项.静态人物号 == 0);
        单位[主角位置] = 单位[主角位置] with
        {
            等级 = 60,
            职业号 = 0,
            HP = 1,
            MP = 0,
            临时状态 = 单位[主角位置].临时状态
                .Where(项 => 项.名称 != "异常状态位")
                .Append(new 命名整数状态("异常状态位", 0x1E))
                .ToArray(),
        };
        状态 = 状态 with
        {
            战场 = 状态.战场 with { 单位 = 单位 },
            背包和金钱 = 状态.背包和金钱 with
            {
                物品 = Enumerable.Range(87, 17).Select(编号 => new 物品数量状态(编号, 1)).ToArray(),
            },
            界面与输入 = 状态.界面与输入 with { 战场光标 = 单位[主角位置].坐标 },
        };
        状态 = 控制器.确认(状态);
        状态 = 控制器.确认(状态);

        Assert.Equal(Enumerable.Range(87, 17), 控制器.取得当前可用战斗物品(状态));
        foreach (var 物品号 in Enumerable.Range(87, 17))
        {
            var 选择后 = 控制器.选择待执行动作(状态, 玩家战斗动作类型.物品, 物品号);
            Assert.Contains(单位[主角位置].坐标, 控制器.取得当前可选目标格(选择后));
        }
    }

    [Fact]
    [Trait("类别", "真实模组")]
    public void 十四类药品效果都会改写战场和可保存人物状态()
    {
        var 模组 = 打开真实模组包()!;
        var 控制器 = new 第一阶段战斗控制器(模组);
        var 基础 = 建立S00首回合状态(模组);
        var 规则 = new 第一阶段招式与物品规则(模组, 第一阶段战场地图.读取(模组, 0));
        foreach (var 物品号 in Enumerable.Range(87, 17))
        {
            var 状态 = 基础;
            var 单位 = 状态.战场.单位.ToArray();
            var 位置 = Array.FindIndex(单位, 项 => 项.静态人物号 == 0);
            var 类型 = 模组.物品[物品号].类型;
            var 临时 = 单位[位置].临时状态
                .Where(项 => 项.名称 != "异常状态位")
                .Append(new 命名整数状态("异常状态位", 0x1E))
                .ToArray();
            单位[位置] = 单位[位置] with
            {
                等级 = 类型 == 84 ? 60 : 1,
                经验 = 0,
                职业号 = 类型 == 84 ? 0 : 单位[位置].职业号,
                HP = 1,
                MP = 0,
                临时状态 = 临时,
            };
            状态 = 状态 with
            {
                战场 = 状态.战场 with { 单位 = 单位 },
                背包和金钱 = 状态.背包和金钱 with
                {
                    物品 = [new 物品数量状态(物品号, 1)],
                },
            };
            var 原长期 = Enumerable.Range(0, 5)
                .Select(能力 => 单位[位置].临时状态.Single(
                    项 => 项.名称 == $"{人物长期能力计算器.状态名称前缀}{能力}").值)
                .ToArray();

            var 结算 = 规则.使用物品(
                状态,
                单位[位置].记录号,
                物品号,
                单位[位置].记录号);
            var 目标 = 结算.单位[位置];
            Assert.DoesNotContain(结算.背包和金钱.物品, 项 => 项.物品号 == 物品号);
            if (类型 == 71) Assert.True(目标.HP > 1);
            if (类型 == 72) Assert.True(目标.MP > 0);
            if (类型 is >= 73 and <= 77)
            {
                var 清除位 = 类型 switch { 73 => 0x08, 74 => 0x10, 75 => 0x02, 76 => 0x04, _ => 0x1E };
                Assert.Equal(0, 目标.临时状态.Single(项 => 项.名称 == "异常状态位").值 & 清除位);
            }
            if (类型 is >= 78 and <= 82)
            {
                var 能力 = 第一阶段招式与物品规则.取得永久成长物品能力位置(类型);
                Assert.Equal(
                    原长期[能力] + 1,
                    目标.临时状态.Single(
                        项 => 项.名称 == $"{人物长期能力计算器.状态名称前缀}{能力}").值);
                Assert.Contains(
                    结算.队伍与人物.人物[目标.静态人物号].专属剧情状态,
                    项 => 项.名称 == $"人物属性:{能力}" && 项.值 == 原长期[能力] + 1);
            }
            if (类型 == 83)
            {
                Assert.Equal(2, 目标.等级);
                Assert.True(目标.HP > 1 && 目标.MP > 0);
            }
            if (类型 == 84)
            {
                Assert.Equal(1, 目标.职业号);
                Assert.Equal(1, 结算.队伍与人物.人物[目标.静态人物号].职业号);
            }
        }
    }

    [Fact]
    [Trait("类别", "真实模组")]
    public void 十七种药品正式战斗入口都会生成可保存表现事件()
    {
        var 模组 = 打开真实模组包()!;
        var 控制器 = new 第一阶段战斗控制器(模组);
        var 基础 = 建立S00首回合状态(模组);
        foreach (var 物品号 in Enumerable.Range(87, 17))
        {
            var 单位 = 基础.战场.单位.ToArray();
            var 位置 = Array.FindIndex(单位, 项 => 项.静态人物号 == 0);
            var 类型 = 模组.物品[物品号].类型;
            单位[位置] = 单位[位置] with
            {
                可以行动 = true,
                等级 = 类型 == 84 ? 60 : 1,
                经验 = 0,
                职业号 = 类型 == 84 ? 0 : 单位[位置].职业号,
                HP = 1,
                MP = 0,
                临时状态 = 单位[位置].临时状态
                    .Where(项 => 项.名称 != "异常状态位")
                    .Append(new 命名整数状态("异常状态位", 0x1E))
                    .ToArray(),
            };
            var 状态 = 基础 with
            {
                战场 = 基础.战场 with
                {
                    单位 = 单位,
                    当前阵营 = 战场阵营.我军,
                    表现事件 = [],
                },
                背包和金钱 = 基础.背包和金钱 with
                {
                    物品 = [new 物品数量状态(物品号, 1)],
                },
            };

            var 结果 = 控制器.执行玩家动作(
                状态,
                new 玩家战斗动作(
                    单位[位置].记录号,
                    单位[位置].坐标,
                    玩家战斗动作类型.物品,
                    单位[位置].记录号,
                    物品号: 物品号));

            var 表现 = Assert.Single(结果.战场.表现事件);
            Assert.Equal(战斗表现事件类型.物品, 表现.类型);
            Assert.Equal(物品号, 表现.物品号);
            Assert.Equal(单位[位置].记录号, 表现.目标.记录号);
            Assert.NotEqual(表现.目标, 表现.目标结算后);
        }
    }

    [Fact]
    [Trait("类别", "真实模组")]
    public void 统一动作入口拒绝越界落点且不改原状态()
    {
        var 模组 = 打开真实模组包();
        if (模组 is null)
        {
            return;
        }

        var 战斗 = new 第一阶段战斗控制器(模组);
        var 状态 = 建立S00首回合状态(模组);
        var 主角 = 状态.战场.单位.Single(项 => 项.静态人物号 == 0);

        Assert.Throws<InvalidOperationException>(
            () => 战斗.执行玩家动作(
                状态,
                new 玩家战斗动作(
                    主角.记录号,
                    new 坐标(-1, -1),
                    玩家战斗动作类型.待命)));
        Assert.True(主角.可以行动);
        Assert.Equal(
            主角,
            状态.战场.单位.Single(项 => 项.记录号 == 主角.记录号));
    }

    [Fact]
    [Trait("类别", "真实模组")]
    public void 林平之会把松风剑法作为正式AI候选()
    {
        var 模组 = 打开真实模组包();
        if (模组 is null)
        {
            return;
        }

        var 战斗 = new 第一阶段战斗控制器(模组);
        var 状态 = 建立S00首回合状态(模组);
        var 主角 = 状态.战场.单位.Single(项 => 项.静态人物号 == 0) with
        {
            坐标 = new 坐标(7, 7),
            临时状态 =
            [
                new 命名整数状态("能力档:1", 4),
                new 命名整数状态("能力档:2", 0),
            ],
        };
        var 林平之 = 状态.战场.单位.Single(项 => 项.静态人物号 == 3) with
        {
            坐标 = new 坐标(7, 4),
            AI方针 = "原脚本方针2",
            MP = 30,
        };
        状态 = 状态 with
        {
            战场 = 状态.战场 with { 单位 = [主角, 林平之] },
        };
        var AI = new 第一阶段敌方行动选择(
            模组,
            第一阶段战场地图.读取(模组, 0));

        var 选择 = AI.选择(状态, 林平之);

        Assert.Equal(玩家战斗动作类型.招式, 选择.动作类型);
        Assert.Equal(10, 选择.招式号);
        Assert.Equal(主角.记录号, 选择.目标记录号);
    }

    [Fact]
    [Trait("类别", "真实模组")]
    public void 敌军会用治疗术救同阵营低血量单位()
    {
        var 模组 = 打开真实模组包();
        if (模组 is null) return;

        var 战斗 = new 第一阶段战斗控制器(模组);
        var 状态 = 建立S00首回合状态(模组);
        var 主角 = 状态.战场.单位.First(项 => 项.阵营 == 战场阵营.我军) with
        {
            坐标 = new 坐标(1, 1),
        };
        var 敌人 = 状态.战场.单位.Where(项 => 项.阵营 == 战场阵营.敌军).Take(2).ToArray();
        var 医者 = 敌人[0] with
        {
            坐标 = new 坐标(7, 7),
            AI方针 = "原脚本方针2",
            MP = 6,
            剧情已学招式号 = [39],
        };
        var 伤员 = 敌人[1] with
        {
            坐标 = new 坐标(7, 8),
            HP = 1,
        };
        状态 = 状态 with
        {
            战场 = 状态.战场 with { 单位 = [主角, 医者, 伤员] },
        };

        var AI = new 第一阶段敌方行动选择(模组, 第一阶段战场地图.读取(模组, 0));
        var 选择 = AI.选择(状态, 医者);

        Assert.Equal(玩家战斗动作类型.招式, 选择.动作类型);
        Assert.Equal(39, 选择.招式号);
        Assert.Equal(伤员.记录号, 选择.目标记录号);
    }

    [Fact]
    [Trait("类别", "真实模组")]
    public void 特殊组招式评分会把推进后的真实随机种子交回战斗状态()
    {
        var 模组 = 打开真实模组包();
        if (模组 is null) return;

        var 战斗 = new 第一阶段战斗控制器(模组);
        var 状态 = 建立S00首回合状态(模组);
        var 主角 = 状态.战场.单位.First(项 => 项.阵营 == 战场阵营.我军) with
        {
            坐标 = new 坐标(7, 8),
            职业号 = 6,
        };
        var 敌人 = 状态.战场.单位.First(项 => 项.阵营 == 战场阵营.敌军) with
        {
            坐标 = new 坐标(7, 7),
            AI方针 = "原脚本方针1",
            MP = 100,
            剧情已学招式号 = [9],
        };
        状态 = 状态 with
        {
            战场 = 状态.战场 with { 单位 = [主角, 敌人] },
            随机数 = 状态.随机数 with { 全局随机状态 = 123, 随机消耗序号 = 0 },
        };

        var AI = new 第一阶段敌方行动选择(模组, 第一阶段战场地图.读取(模组, 0));
        var 选择 = AI.选择(状态, 敌人);

        Assert.NotNull(选择.评分后随机数);
        Assert.True(选择.评分后随机数!.随机消耗序号 > 0);
        Assert.NotEqual(状态.随机数.全局随机状态, 选择.评分后随机数.全局随机状态);
    }

    [Fact]
    [Trait("类别", "真实模组")]
    public void 十四组招式评分都有固定代表输入()
    {
        var 模组 = 打开真实模组包() ?? throw new InvalidOperationException();
        var 战斗 = new 第一阶段战斗控制器(模组);
        var 状态 = 建立S00首回合状态(模组);
        var AI = new 第一阶段敌方行动选择(模组, 第一阶段战场地图.读取(模组, 0));
        var 原施法者 = 状态.战场.单位.First(项 => 战场阵营关系.属于敌方(项.阵营)) with
        {
            坐标 = new 坐标(10, 10), 等级 = 99, HP = 500, MP = 200,
        };
        var 原对手 = 状态.战场.单位.First(项 => 战场阵营关系.属于我方(项.阵营)) with
        {
            坐标 = new 坐标(10, 9), 等级 = 1, HP = 100, MP = 100,
        };
        var 原友军 = 原施法者 with
        {
            记录号 = 原施法者.记录号 + 1000,
            坐标 = new 坐标(12, 10), HP = 1, MP = 0,
        };
        var 副友军 = 原施法者 with
        {
            记录号 = 原施法者.记录号 + 1001,
            坐标 = new 坐标(11, 10), HP = 1, MP = 0,
        };
        var 正式招式规则 = new 第一阶段招式与物品规则(
            模组,
            第一阶段战场地图.读取(模组, 0));
        var 招式41范围记录号 = 正式招式规则.预览招式目标记录号(
            状态,
            [原施法者, 原友军, 副友军],
            原施法者,
            41,
            原友军);
        Assert.Contains(原友军.记录号, 招式41范围记录号);
        Assert.Contains(副友军.记录号, 招式41范围记录号);
        var 异常友军 = 原友军 with
        {
            临时状态 = [new 命名整数状态("异常状态位", 0x08)],
        };
        var 招式46范围记录号 = 正式招式规则.预览招式目标记录号(
            状态,
            [原施法者, 异常友军, 副友军],
            原施法者,
            46,
            异常友军);
        Assert.Equal([异常友军.记录号], 招式46范围记录号);
        var 随机 = new 兼容随机数(状态.随机数 with
        {
            全局随机状态 = 123,
            当前回合概率表 = Enumerable.Repeat(50, 200).ToArray(),
        });

        int[] 代表招式 = [2, 72, 14, 22, 31, 33, 37, 39, 41, 43, 44, 46, 9, 48];
        Assert.Equal(
            Enumerable.Range(0, 14),
            代表招式.Select(第一阶段敌方行动选择.取得招式评分组));

        int 评分(int 招式号, 战场单位状态 施法者, 战场单位状态 目标, params 战场单位状态[] 其他) =>
            AI.计算招式目标分(
                状态,
                [施法者, 目标, .. 其他],
                施法者,
                1,
                招式号,
                目标,
                null,
                12,
                随机);

        Assert.True(评分(2, 原施法者, 原对手) > 0);
        Assert.Contains(
            Enumerable.Range(0, 模组.DATA.职业详细.Count),
            职业号 => 评分(72, 原施法者 with { 职业号 = 职业号 }, 原对手) == 112);
        Assert.True(评分(14, 原施法者, 原对手) > 0);
        Assert.Equal(20, 评分(22, 原施法者 with { MP = 0 }, 原对手 with { MP = 30 }));
        Assert.Equal(26, 评分(31, 原施法者, 原对手));
        Assert.True(评分(33, 原施法者, 原对手) > 0);
        Assert.Contains(
            Enumerable.Range(0, 模组.DATA.职业详细.Count),
            职业号 => 评分(37, 原施法者, 原对手 with { 职业号 = 职业号 }) > 0);
        Assert.Equal(55, 评分(40, 原施法者, 原友军));
        Assert.Equal(55, 评分(41, 原施法者, 原友军, 副友军));
        Assert.Equal(60, 评分(43, 原施法者, 原友军));
        Assert.Contains(
            Enumerable.Range(0, 模组.DATA.职业详细.Count),
            职业号 => 评分(44, 原施法者, 原友军 with { 职业号 = 职业号 }) > 0);
        Assert.Equal(40, 评分(46, 原施法者, 异常友军, 副友军));
        Assert.Contains(
            Enumerable.Range(0, 模组.DATA.职业详细.Count),
            职业号 => 评分(9, 原施法者, 原对手 with { 职业号 = 职业号 }) == 15);
        Assert.Equal(0, 评分(48, 原施法者, 原对手));
    }

    [Fact]
    [Trait("类别", "真实模组")]
    public void 清除异常评分按目标方针攻击类型且不重复计算首目标()
    {
        var 模组 = 打开真实模组包() ?? throw new InvalidOperationException();
        var 状态 = 新游戏状态工厂.建立(
            模组,
            Guid.Parse("96666666-6666-6666-6666-666666666666"),
            new DateTimeOffset(2026, 8, 7, 15, 0, 0, TimeSpan.Zero));
        var AI = new 第一阶段敌方行动选择(
            模组,
            第一阶段战场地图.读取(模组, 0));
        var 施法者 = 建立SP测试单位(战场阵营.敌军) with
        {
            记录号 = 35,
            静态人物号 = 1,
            坐标 = new 坐标(10, 10),
            MP = 200,
        };
        var 原目标 = 建立SP测试单位(战场阵营.敌军) with
        {
            记录号 = 36,
            静态人物号 = 2,
            坐标 = new 坐标(10, 9),
        };

        int 评分(战场单位状态 目标)
        {
            var 随机 = new 兼容随机数(状态.随机数 with
            {
                当前回合概率表 = Enumerable.Repeat(50, 200).ToArray(),
            });
            return AI.计算招式目标分(
                状态,
                [施法者, 目标],
                施法者,
                1,
                46,
                目标,
                null,
                0,
                随机);
        }

        var 混乱且防守方针 = 原目标 with
        {
            AI方针 = "原脚本方针2",
            临时状态 = [new 命名整数状态("异常状态位", 0x02)],
        };
        var 混乱且普通方针 = 混乱且防守方针 with { AI方针 = "原脚本方针3" };
        Assert.Equal(5, 评分(混乱且防守方针));
        Assert.Equal(30, 评分(混乱且普通方针));

        var 混合型中毒 = 原目标 with
        {
            职业号 = 0,
            临时状态 = [new 命名整数状态("异常状态位", 0x04)],
        };
        var 外功型中毒 = 混合型中毒 with { 职业号 = 6 };
        Assert.Equal(5, 评分(混合型中毒));
        Assert.Equal(35, 评分(外功型中毒));
    }

    [Fact]
    [Trait("类别", "真实模组")]
    public void 人物绝技模板七按直线顺序权重并统一两阶段结算()
    {
        var 模组 = 打开真实模组包() ?? throw new InvalidOperationException();
        var 控制器 = new 第一阶段战斗控制器(模组);
        var 状态 = 新游戏状态工厂.建立(
            模组,
            Guid.Parse("97777777-7777-7777-7777-777777777777"),
            new DateTimeOffset(2026, 8, 7, 15, 30, 0, TimeSpan.Zero));
        var 攻击者 = 建立SP测试单位(战场阵营.我军) with
        {
            记录号 = 0,
            静态人物号 = 11,
            等级 = 99,
            坐标 = new 坐标(10, 10),
            HP = 999,
            SP = 100,
            可以行动 = true,
            原版阵营分类 = 0,
        };
        var 主目标 = 建立SP测试单位(战场阵营.敌军) with
        {
            记录号 = 35,
            静态人物号 = 1,
            坐标 = new 坐标(10, 9),
            朝向 = 0,
            HP = 999,
            可以行动 = false,
            原版阵营分类 = 2,
        };
        var 后一格 = 主目标 with
        {
            记录号 = 37,
            静态人物号 = 2,
            坐标 = new 坐标(10, 8),
        };
        var 后二格 = 主目标 with
        {
            记录号 = 36,
            静态人物号 = 3,
            坐标 = new 坐标(10, 7),
        };
        var 旁边单位 = 主目标 with
        {
            记录号 = 38,
            静态人物号 = 4,
            坐标 = new 坐标(11, 9),
        };
        var 备用我方 = 攻击者 with
        {
            记录号 = 1,
            静态人物号 = 0,
            坐标 = new 坐标(2, 2),
            SP = 0,
        };
        var 地图 = 第一阶段战场地图.读取(模组, 0);
        var 测试单位 = new[] { 攻击者, 备用我方, 主目标, 后一格, 后二格, 旁边单位 };
        var SP同步 = 人物共享SP规则.写入(
            状态.队伍与人物,
            测试单位,
            攻击者.静态人物号,
            100);
        测试单位 = SP同步.单位.ToArray();
        状态 = 状态 with
        {
            队伍与人物 = SP同步.队伍与人物,
            战场 = 状态.战场 with
            {
                进行中 = true,
                地图号 = 0,
                回合 = 1,
                当前阵营 = 战场阵营.我军,
                阶段 = "等待玩家行动",
                单位 = 测试单位,
                原版地图占用表 = 建立正式占用表(地图, 测试单位),
                临时全局值 = [new 命名整数状态("绝技SP费用", 100)],
            },
            随机数 = 状态.随机数 with
            {
                当前回合概率表 = Enumerable.Repeat(100, 200).ToArray(),
                我方表位置 = 0,
                概率来源阶段 = 0,
            },
        };

        var 结果 = 控制器.执行玩家动作(
            状态,
            new 玩家战斗动作(
                攻击者.记录号,
                攻击者.坐标,
                玩家战斗动作类型.绝技,
                主目标.记录号,
                绝技号: 24));
        var 绝技事件 = 结果.战场.表现事件.Where(项 => 项.绝技号 == 24).ToArray();
        Assert.NotEmpty(绝技事件);
        var 事件 = 绝技事件[0];
        var 副目标表现 = Assert.IsAssignableFrom<IReadOnlyList<战斗副目标表现状态>>(事件.副目标);
        Assert.Equal([37, 36], 副目标表现.Select(项 => 项.目标.记录号));
        Assert.True(事件.HP伤害 > 副目标表现[0].HP伤害);
        Assert.True(副目标表现[0].HP伤害 > 副目标表现[1].HP伤害);
        Assert.DoesNotContain(
            绝技事件.SelectMany(项 => 项.副目标 ?? []),
            项 => 项.目标.记录号 == 38);
        Assert.Equal(0, 事件.目标.朝向);
        Assert.Equal(7, 结果.随机数.我方表位置);
        Assert.Equal(0, 结果.战场.单位.Single(项 => 项.记录号 == 0).SP);
    }

    [Fact]
    [Trait("类别", "真实模组")]
    public void 人物固定每回合恢复和自动能力提升会在阶段开始真正结算()
    {
        var 模组 = 打开真实模组包();
        if (模组 is null) return;

        var 战斗 = new 第一阶段战斗控制器(模组);
        var 状态 = 建立S00首回合状态(模组);
        var 原单位 = 状态.战场.单位.First(项 => 项.阵营 == 战场阵营.我军);
        var 恢复人物 = 原单位 with
        {
            静态人物号 = 18,
            职业号 = 模组.DATA.人物[18].职业号,
            HP = 1,
        };
        var 提升人物 = 原单位 with
        {
            记录号 = (原单位.记录号 + 1) % 35,
            静态人物号 = 35,
            职业号 = 模组.DATA.人物[35].职业号,
            临时状态 = [new 命名整数状态("能力档:0", 0)],
        };

        var 结果 = 第一阶段行动效果规则.处理阵营阶段开始(
            模组,
            [恢复人物, 提升人物],
            状态.随机数,
            处理我方: true,
            人物运行: 状态.队伍与人物.人物);

        Assert.True(结果.单位[0].HP > 1);
        Assert.Equal(6, 结果.单位[1].临时状态.Single(项 => 项.名称 == "能力档:0").值);
    }

    [Fact]
    [Trait("类别", "真实模组")]
    public void 手改战场等级不能伪造人物升级和长期HPMP成长()
    {
        var 模组 = 打开真实模组包()!;
        var 控制器 = new 第一阶段战斗控制器(模组);
        var 原状态 = 建立S00战前完成状态(模组);
        var 原单位 = 原状态.战场.单位.First(项 => 项.阵营 == 战场阵营.我军);
        var 原人物 = 原状态.队伍与人物.人物[原单位.静态人物号];
        var 单位 = 原状态.战场.单位
            .Select(项 => 项.记录号 == 原单位.记录号
                ? 项 with { 等级 = 原人物.等级 + 1 }
                : 项)
            .ToArray();
        原状态 = 原状态 with
        {
            战场 = 原状态.战场 with { 单位 = 单位 },
        };

        var 结果 = 完成S00Phase0(
            控制器.建立第一场战斗(原状态),
            模组);
        var 新人物 = 结果.队伍与人物.人物[原单位.静态人物号];

        Assert.Equal(原人物.等级, 新人物.等级);
        Assert.Equal(原人物.长期HP, 新人物.长期HP);
        Assert.Equal(原人物.长期MP, 新人物.长期MP);
    }

    [Fact]
    [Trait("类别", "真实模组")]
    public void 固定每回合经验升级会在同一阶段写回人物长期成长()
    {
        var 模组 = 打开真实模组包()!;
        var 状态 = 建立S00战前完成状态(模组);
        var 人物 = 状态.队伍与人物.人物.ToArray();
        var 原人物 = 人物[21];
        var 职业号 = 模组.DATA.人物[21].职业号;
        var 职业 = 模组.DATA.职业详细[职业号];
        var 单位 = 状态.战场.单位.First(项 => 项.阵营 == 战场阵营.我军) with
        {
            记录号 = 0,
            静态人物号 = 21,
            职业号 = 职业号,
            等级 = 原人物.等级,
            经验 = 149,
            HP = 1,
            MP = 1,
            原版活动类型 = 2,
            原版阵营分类 = 0,
            武器号 = -1,
            防具号 = -1,
            辅助号 = -1,
        };

        var 第一次 = 第一阶段行动效果规则.处理阵营阶段后半段并同步人物(
            模组,
            null,
            [单位],
            处理我方: true,
            人物);
        var 升级单位 = 第一次.单位[0];
        var 升级人物 = 第一次.人物[21];

        Assert.Equal(原人物.等级 + 1, 升级单位.等级);
        Assert.Equal(升级单位.等级, 升级人物.等级);
        Assert.Equal(
            unchecked((uint)(原人物.长期HP + 职业.HP成长)),
            升级人物.长期HP);
        Assert.Equal(
            unchecked((byte)(原人物.长期MP + 职业.MP成长)),
            升级人物.长期MP);
        Assert.Equal((1, 1), (升级单位.HP, 升级单位.MP));

        var 第二次 = 第一阶段行动效果规则.处理阵营阶段后半段并同步人物(
            模组,
            null,
            第一次.单位,
            处理我方: true,
            第一次.人物);
        Assert.Equal(升级人物.长期HP, 第二次.人物[21].长期HP);
        Assert.Equal(升级人物.长期MP, 第二次.人物[21].长期MP);
    }

    [Fact]
    [Trait("类别", "真实模组")]
    public void 固定回合经验经正式Phase0跨两阈值逐级复核并同步同人物记录()
    {
        var 模组 = 打开真实模组包() ?? throw new InvalidOperationException();
        var 控制器 = new 第一阶段战斗控制器(模组);
        var 待阶段 = 控制器.建立第一场战斗(建立S00战前完成状态(模组));
        var 原我方 = 待阶段.战场.单位
            .Where(项 => 战场阵营关系.属于我方(项.阵营))
            .OrderBy(项 => 项.记录号)
            .Take(2)
            .ToArray();
        Assert.Equal(2, 原我方.Length);

        var 长期缓存 = Enumerable.Range(0, 5)
            .SelectMany(位置 => new[]
            {
                new 命名整数状态($"{人物长期能力计算器.状态名称前缀}{位置}", 100),
                new 命名整数状态($"{人物长期能力计算器.成长状态名称前缀}{位置}", 3),
            })
            .ToArray();
        var 主记录 = 原我方[0] with
        {
            静态人物号 = 21,
            职业号 = 255,
            等级 = 39,
            经验 = 149,
            HP = 1000,
            MP = 100,
            武器号 = 34,
            武器等级 = 10,
            武器经验 = byte.MaxValue,
            防具号 = 60,
            防具等级 = 4,
            防具经验 = 13,
            辅助号 = 60,
            辅助等级 = 2,
            辅助经验 = 17,
            原版活动类型 = 2,
            原版阵营分类 = 0,
            临时状态 = 长期缓存,
        };
        var 同人物记录 = 原我方[1] with
        {
            静态人物号 = 21,
            职业号 = 255,
            等级 = 39,
            经验 = 149,
            HP = 777,
            MP = 66,
            武器号 = 34,
            武器等级 = 10,
            武器经验 = byte.MaxValue,
            防具号 = 60,
            防具等级 = 4,
            防具经验 = 13,
            辅助号 = 60,
            辅助等级 = 2,
            辅助经验 = 17,
            原版活动类型 = 3,
            原版阵营分类 = 0,
            可以行动 = false,
            临时状态 = 长期缓存
                .Append(new 命名整数状态("同人物固定回合局部哨兵", 31415))
                .ToArray(),
        };
        var 人物 = 待阶段.队伍与人物.人物.ToArray();
        var 原人物位置 = Array.FindIndex(人物, 项 => 项.静态人物号 == 21);
        Assert.True(原人物位置 >= 0);
        var 在场人物号 = 待阶段.战场.单位
            .Where(项 => 项.记录号 != 主记录.记录号 && 项.记录号 != 同人物记录.记录号)
            .Select(项 => 项.静态人物号)
            .Append(21)
            .ToHashSet();
        var 交换位置 = Enumerable.Range(0, 人物.Length)
            .First(位置 => 位置 != 原人物位置 && !在场人物号.Contains(人物[位置].静态人物号));
        (人物[原人物位置], 人物[交换位置]) = (人物[交换位置], 人物[原人物位置]);
        var 人物位置 = Array.FindIndex(人物, 项 => 项.静态人物号 == 21);
        Assert.Equal(交换位置, 人物位置);
        Assert.NotEqual(21, 人物位置);
        人物[人物位置] = 人物[人物位置] with
        {
            加入状态 = 人物加入状态.已加入,
            职业号 = 255,
            等级 = 39,
            经验 = 149,
            长期HP = 1000,
            长期MP = 100,
            武器 = new 装备运行状态(34, 10, byte.MaxValue),
            防具 = new 装备运行状态(60, 4, 13),
            辅助 = new 装备运行状态(60, 2, 17),
            五维剧情修正WORD = [0, 0, 0, 0, 0],
            专属剧情状态 = Enumerable.Range(0, 5)
                .Select(位置 => new 命名整数状态($"人物属性:{位置}", 100))
                .ToArray(),
        };
        var 单位 = 待阶段.战场.单位
            .Select(项 => 项.记录号 == 主记录.记录号
                ? 主记录
                : 项.记录号 == 同人物记录.记录号
                    ? 同人物记录
                    : 项)
            .ToArray();
        var 地图 = 第一阶段战场地图.读取(模组, 待阶段.战场.地图号);
        待阶段 = 待阶段 with
        {
            队伍与人物 = 待阶段.队伍与人物 with { 人物 = 人物 },
            战场 = 待阶段.战场 with
            {
                单位 = 单位,
                原版地图占用表 = 建立正式占用表(地图, 单位),
            },
        };
        var 输入快照 = 模组包Json.序列化(待阶段);
        var 回读输入 = 存档回归工具.写出销毁并读回(
            待阶段,
            模组,
            "固定回合经验规范事务输入");

        var 直接结果 = 完成S00Phase0(待阶段, 模组);
        var 回读结果 = 完成S00Phase0(回读输入, 模组);
        Assert.True(游戏状态比较器.比较(直接结果, 回读结果).完全一致);
        Assert.Equal(输入快照, 模组包Json.序列化(待阶段));
        var 保存结果 = 存档回归工具.写出销毁并读回(
            直接结果,
            模组,
            "固定回合经验规范事务结果");
        Assert.True(游戏状态比较器.比较(直接结果, 保存结果).完全一致);

        var 新人物 = 直接结果.队伍与人物.人物[人物位置];
        var 同人物结果 = 直接结果.战场.单位
            .Where(项 => 项.静态人物号 == 21)
            .OrderBy(项 => 项.记录号)
            .ToArray();
        Assert.Equal(2, 同人物结果.Length);
        foreach (var 当前 in 同人物结果)
        {
            Assert.Equal((1, 41, 59), (当前.职业号, 当前.等级, 当前.经验));
            Assert.Equal((10, 5, byte.MaxValue), (当前.武器号, 当前.武器等级, 当前.武器经验));
            Assert.Equal((58, 5, byte.MaxValue), (当前.防具号, 当前.防具等级, 当前.防具经验));
            Assert.Equal((60, 2, 17), (当前.辅助号, 当前.辅助等级, 当前.辅助经验));
        }
        var 新主记录 = 同人物结果.Single(项 => 项.记录号 == 主记录.记录号);
        Assert.Equal((1000, 100), (新主记录.HP, 新主记录.MP));
        Assert.Equal((1, 41, 59), (新人物.职业号, 新人物.等级, 新人物.经验));
        Assert.Equal((10, 5, byte.MaxValue), (新人物.武器.物品号, 新人物.武器.等级, 新人物.武器.经验));
        Assert.Equal((58, 5, byte.MaxValue), (新人物.防具.物品号, 新人物.防具.等级, 新人物.防具.经验));
        var 新同人物记录 = 同人物结果.Single(项 => 项.记录号 == 同人物记录.记录号);
        Assert.Equal((同人物记录.坐标, 777, 66, 3),
            (新同人物记录.坐标, 新同人物记录.HP, 新同人物记录.MP, 新同人物记录.原版活动类型));
        Assert.Equal(
            31415,
            新同人物记录.临时状态.Single(项 => 项.名称 == "同人物固定回合局部哨兵").值);

        var 无成长输入 = 模组包Json.反序列化<游戏状态>(输入快照);
        var 无成长人物 = 无成长输入.队伍与人物.人物.ToArray();
        无成长人物[人物位置] = 无成长人物[人物位置] with { 等级 = 99, 经验 = 17 };
        var 无成长单位 = 无成长输入.战场.单位
            .Select(项 => 项.静态人物号 == 21 ? 项 with { 等级 = 99, 经验 = 17 } : 项)
            .ToArray();
        无成长输入 = 无成长输入 with
        {
            队伍与人物 = 无成长输入.队伍与人物 with { 人物 = 无成长人物 },
            战场 = 无成长输入.战场 with { 单位 = 无成长单位 },
        };
        var 无成长结果 = 完成S00Phase0(无成长输入, 模组);
        Assert.Equal(直接结果.随机数.全局随机状态, 无成长结果.随机数.全局随机状态);
        Assert.Equal(直接结果.随机数.当前回合概率表, 无成长结果.随机数.当前回合概率表);
        Assert.Equal(直接结果.随机数.我方表位置, 无成长结果.随机数.我方表位置);
        Assert.Equal(直接结果.随机数.敌方表位置, 无成长结果.随机数.敌方表位置);
        Assert.Equal(直接结果.随机数.当前使用方, 无成长结果.随机数.当前使用方);
        Assert.Equal(直接结果.随机数.随机消耗序号, 无成长结果.随机数.随机消耗序号);
        Assert.Equal(直接结果.随机数.当前动作, 无成长结果.随机数.当前动作);
        Assert.Equal(直接结果.随机数.攻击轮次, 无成长结果.随机数.攻击轮次);
        Assert.Equal(直接结果.随机数.目标位置, 无成长结果.随机数.目标位置);
        Assert.Equal(直接结果.随机数.概率来源阶段, 无成长结果.随机数.概率来源阶段);
        Assert.Throws<InvalidOperationException>(() => 控制器.完成普通Phase0前置(直接结果));
    }

    [Fact]
    [Trait("类别", "真实模组")]
    public void 固定回合公开阶段规则在人物身份缺失时关闭失败()
    {
        var 模组 = 打开真实模组包() ?? throw new InvalidOperationException();
        var 状态 = 建立S00战前完成状态(模组);
        var 单位 = 状态.战场.单位.First(项 => 战场阵营关系.属于我方(项.阵营)) with
        {
            记录号 = 0,
            静态人物号 = 21,
            原版活动类型 = 2,
            原版阵营分类 = 0,
        };
        var 缺失人物 = 状态.队伍与人物.人物
            .Where(项 => 项.静态人物号 != 21)
            .ToArray();

        var 异常 = Assert.Throws<InvalidDataException>(() =>
            第一阶段行动效果规则.处理阵营阶段后半段并同步人物(
                模组,
                null,
                [单位],
                处理我方: true,
                缺失人物));

        Assert.Contains("人物21不存在", 异常.Message, StringComparison.Ordinal);
    }

    [Fact]
    [Trait("类别", "真实模组")]
    public void 敌军默认AI与原脚本方针1使用同一运行规则()
    {
        var 模组 = 打开真实模组包();
        if (模组 is null)
        {
            return;
        }

        var 战斗 = new 第一阶段战斗控制器(模组);
        var 状态 = 建立S00首回合状态(模组);
        var 主角 = 状态.战场.单位.Single(项 => 项.静态人物号 == 0) with
        {
            坐标 = new 坐标(7, 7),
        };
        var 林平之 = 状态.战场.单位.Single(项 => 项.静态人物号 == 3) with
        {
            坐标 = new 坐标(7, 4),
            MP = 0,
        };
        状态 = 状态 with
        {
            战场 = 状态.战场 with { 单位 = [主角, 林平之] },
        };
        var AI = new 第一阶段敌方行动选择(
            模组,
            第一阶段战场地图.读取(模组, 0));

        var 默认选择 = AI.选择(状态, 林平之 with { AI方针 = "默认AI" });
        var 方针1选择 = AI.选择(状态, 林平之 with { AI方针 = "原脚本方针1" });

        Assert.Equal(方针1选择.落点, 默认选择.落点);
        Assert.Equal(方针1选择.移动路径, 默认选择.移动路径);
        Assert.Equal(方针1选择.动作类型, 默认选择.动作类型);
        Assert.Equal(方针1选择.目标记录号, 默认选择.目标记录号);
        Assert.Equal(方针1选择.招式号, 默认选择.招式号);
        Assert.Equal(方针1选择.分数, 默认选择.分数);
    }

    [Fact]
    [Trait("类别", "真实模组")]
    public void 敌方行动序号由正式动作生成并随状态保存()
    {
        var 模组 = 打开真实模组包()!;
        var 控制器 = new 第一阶段战斗控制器(模组);
        var 地图 = 第一阶段战场地图.读取(模组, 0);
        var 状态 = 新游戏状态工厂.建立(
            模组,
            Guid.Parse("83333333-3333-3333-3333-333333333333"),
            new DateTimeOffset(2026, 8, 7, 13, 0, 0, TimeSpan.Zero));
        var 玩家 = 建立SP测试单位(战场阵营.我军) with
        {
            记录号 = 0,
            静态人物号 = 0,
            坐标 = new 坐标(10, 10),
            HP = 999,
            可以行动 = false,
            原版活动类型 = 2,
            原版阵营分类 = 0,
        };
        var 首人 = 建立SP测试单位(战场阵营.敌军) with
        {
            记录号 = 35,
            静态人物号 = 1,
            坐标 = new 坐标(10, 9),
            HP = 999,
            SP = 100,
            AI方针 = "原脚本方针2",
            原版活动类型 = 2,
            原版阵营分类 = 2,
        };
        var 低血人 = 建立SP测试单位(战场阵营.敌军) with
        {
            记录号 = 36,
            静态人物号 = 2,
            坐标 = new 坐标(12, 10),
            HP = 1,
            SP = 0,
            AI方针 = "原脚本方针2",
            原版活动类型 = 2,
            原版阵营分类 = 2,
        };
        var 后排人 = 建立SP测试单位(战场阵营.敌军) with
        {
            记录号 = 37,
            静态人物号 = 3,
            职业号 = 30,
            坐标 = new 坐标(14, 10),
            HP = 999,
            SP = 0,
            AI方针 = "原脚本方针2",
            原版活动类型 = 2,
            原版阵营分类 = 2,
        };
        var 模式零后续轮人 = 建立SP测试单位(战场阵营.敌军) with
        {
            记录号 = 38,
            静态人物号 = 4,
            // 兵种系2的攻击类型表值为2：第3轮不会收纳。模式0跳过第4轮
            // 成长条件后仍继续第5至7轮，最终由第7轮收回。
            职业号 = 6,
            坐标 = new 坐标(16, 10),
            HP = 999,
            SP = 0,
            AI方针 = "原脚本方针2",
            原版活动类型 = 2,
            原版阵营分类 = 2,
        };
        状态 = 状态 with
        {
            战场 = 状态.战场 with
            {
                进行中 = true,
                实例ID = Guid.Parse("84444444-4444-4444-4444-444444444444"),
                地图号 = 0,
                S剧本文件 = "S_00.EEX",
                回合 = 1,
                当前阵营 = 战场阵营.敌军,
                阶段 = "等待敌方逐人行动",
                单位 = [玩家, 首人, 低血人, 后排人, 模式零后续轮人],
                原版地图占用表 = 建立正式占用表(
                    地图,
                    [玩家, 首人, 低血人, 后排人, 模式零后续轮人]),
                临时全局值 =
                [
                    new 命名整数状态("绝技SP费用", 100),
                    new 命名整数状态("原版AI行动排序模式", 0),
                    new 命名整数状态("天气类别", 0),
                ],
                敌方行动调度 = new 敌方行动调度状态(
                    true,
                    0,
                    false,
                    0,
                    原版自动记录区规则.普通敌方自动区参数),
            },
            随机数 = 状态.随机数 with { 概率来源阶段 = 1 },
        };
        var 共享SP人物 = 状态.队伍与人物;
        var 共享SP单位 = 状态.战场.单位.ToArray();
        foreach (var (静态人物号, SP) in new[]
                 {
                     (0, 0),
                     (1, 100),
                     (2, 0),
                     (3, 0),
                     (4, 0),
                 })
        {
            (共享SP人物, 共享SP单位) = 人物共享SP规则.写入(
                共享SP人物,
                共享SP单位,
                静态人物号,
                SP);
        }
        状态 = 状态 with
        {
            队伍与人物 = 共享SP人物,
            战场 = 状态.战场 with { 单位 = 共享SP单位 },
        };
        状态 = 状态 with
        {
            战场 = 状态.战场 with
            {
                单位 = 控制器.生成稳定敌方行动序号(
                    状态,
                    状态.战场.单位,
                    100,
                    原版自动记录区规则.普通敌方自动区参数),
            },
        };

        var 首次结果 = 控制器.执行下一名敌方行动(状态);
        Assert.True(首次结果.战场.敌方行动调度.已生成);
        Assert.Equal(
            原版自动记录区规则.普通敌方自动区参数,
            首次结果.战场.敌方行动调度.原版自动记录区参数);
        Assert.Equal(0, 首次结果.战场.单位.Single(项 => 项.记录号 == 35).原版行动序号);
        Assert.Equal(1, 首次结果.战场.单位.Single(项 => 项.记录号 == 36).原版行动序号);
        Assert.Equal(2, 首次结果.战场.单位.Single(项 => 项.记录号 == 37).原版行动序号);
        Assert.Equal(3, 首次结果.战场.单位.Single(项 => 项.记录号 == 38).原版行动序号);
        Assert.Equal(
            战场动作收尾入口.敌方普通动作,
            首次结果.战场.动作收尾?.入口);
        首次结果 = 模组包Json.反序列化<游戏状态>(模组包Json.序列化(首次结果));
        Assert.True(首次结果.战场.敌方行动调度.已生成);
        Assert.Equal(0, 首次结果.战场.敌方行动调度.当前行动序号);
        Assert.Equal(
            战场动作收尾入口.敌方普通动作,
            首次结果.战场.动作收尾?.入口);
        Assert.Equal(0, 首次结果.战场.单位.Single(项 => 项.记录号 == 35).原版行动序号);
        Assert.Equal(1, 首次结果.战场.单位.Single(项 => 项.记录号 == 36).原版行动序号);
        Assert.Equal(2, 首次结果.战场.单位.Single(项 => 项.记录号 == 37).原版行动序号);
        Assert.Equal(3, 首次结果.战场.单位.Single(项 => 项.记录号 == 38).原版行动序号);
    }

    [Fact]
    [Trait("类别", "真实模组")]
    public void 敌方行动边界跳过AI分类七并保留概率来源阶段二()
    {
        var 模组 = 打开真实模组包();
        if (模组 is null)
        {
            return;
        }

        var 控制器 = new 第一阶段战斗控制器(模组);
        var (状态, AI分类七记录号, 正常AI记录号) = 建立AI分类七敌方行动边界状态(模组);
        状态 = 状态 with
        {
            随机数 = 状态.随机数 with { 概率来源阶段 = 2 },
        };

        var 结果 = 控制器.执行下一名敌方行动(状态);

        Assert.Equal(正常AI记录号, 结果.战场.动作收尾?.主行动者记录号);
        Assert.Equal((byte)2, 结果.随机数.概率来源阶段);
        Assert.True(结果.战场.单位.Single(项 => 项.记录号 == AI分类七记录号).可以行动);
    }

    [Fact]
    [Trait("类别", "真实模组")]
    public void 仅AI分类七的敌方会越过两遍扫描进入下一回合()
    {
        var 模组 = 打开真实模组包();
        if (模组 is null)
        {
            return;
        }

        var 控制器 = new 第一阶段战斗控制器(模组);
        var (基础, _, _) = 建立AI分类七敌方行动边界状态(模组);
        var 状态 = 基础 with
        {
            战场 = 基础.战场 with
            {
                单位 = 基础.战场.单位
                    .Select(项 => 项.原版活动类型 == 2
                        && 战场阵营关系.属于敌方(项.阵营)
                        ? 项 with { 原版AI分类 = 7 }
                        : 项)
                    .ToArray(),
            },
        };

        var 结果 = 控制器.执行下一名敌方行动(状态);

        Assert.Equal(
            战场总循环继续点.Phase2完成,
            结果.战场.总循环继续点);
        Assert.Null(结果.战场.动作收尾);
        var 下一Phase0 = 控制器.完成Phase2并进入下一Phase0(结果);
        Assert.Equal(2, 下一Phase0.战场.回合);
        Assert.Equal(战场阵营.我军, 下一Phase0.战场.当前阵营);
    }

    [Fact]
    [Trait("类别", "真实模组")]
    public void 敌方行动边界拒绝无效概率来源且不改输入()
    {
        var 模组 = 打开真实模组包();
        if (模组 is null)
        {
            return;
        }

        var (基础, _, _) = 建立AI分类七敌方行动边界状态(模组);
        foreach (var 概率来源阶段 in new byte[] { 0, 3 })
        {
            var 控制器 = new 第一阶段战斗控制器(模组);
            var 状态 = 基础 with
            {
                随机数 = 基础.随机数 with { 概率来源阶段 = 概率来源阶段 },
            };
            var 随机前 = 模组包Json.序列化(状态.随机数);
            var 单位前 = 模组包Json.序列化(状态.战场.单位);

            var 异常 = Assert.Throws<InvalidOperationException>(
                () => 控制器.执行下一名敌方行动(状态));
            Assert.Equal(
                "当前敌方行动边界的概率来源阶段必须是1或2。",
                异常.Message);
            Assert.Equal(随机前, 模组包Json.序列化(状态.随机数));
            Assert.Equal(单位前, 模组包Json.序列化(状态.战场.单位));
        }
    }

    [Fact]
    [Trait("类别", "真实模组")]
    public void 敌方行动边界接受概率来源一并保持粘滞的二()
    {
        var 模组 = 打开真实模组包();
        if (模组 is null)
        {
            return;
        }

        var (基础, _, 正常AI记录号) = 建立AI分类七敌方行动边界状态(模组);
        foreach (var 概率来源阶段 in new byte[] { 1, 2 })
        {
            var 控制器 = new 第一阶段战斗控制器(模组);
            var 结果 = 控制器.执行下一名敌方行动(基础 with
            {
                随机数 = 基础.随机数 with { 概率来源阶段 = 概率来源阶段 },
            });

            Assert.Equal(正常AI记录号, 结果.战场.动作收尾?.主行动者记录号);
            Assert.Equal(概率来源阶段, 结果.随机数.概率来源阶段);
        }
    }

    [Fact]
    [Trait("类别", "真实模组")]
    public void 敌方自动区参数和边界非法时正式入口拒绝()
    {
        var 模组 = 打开真实模组包();
        if (模组 is null)
        {
            return;
        }

        Assert.Equal((0, 35), 原版自动记录区规则.取得范围(0));
        Assert.Equal((35, 115), 原版自动记录区规则.取得范围(1));
        Assert.Throws<ArgumentOutOfRangeException>(
            () => 原版自动记录区规则.取得范围(2));

        var 控制器 = new 第一阶段战斗控制器(模组);
        var 基础 = 建立S00Phase2自动边界(模组);

        void 断言调度拒绝(游戏状态 候选)
        {
            var 随机前 = 模组包Json.序列化(候选.随机数);
            var 单位前 = 模组包Json.序列化(候选.战场.单位);
            Assert.Throws<InvalidOperationException>(
                () => 控制器.执行下一名敌方行动(候选));
            Assert.Equal(随机前, 模组包Json.序列化(候选.随机数));
            Assert.Equal(单位前, 模组包Json.序列化(候选.战场.单位));
        }

        断言调度拒绝(基础 with
        {
            战场 = 基础.战场 with
            {
                敌方行动调度 = new 敌方行动调度状态(true, 0, false, 0, null),
            },
        });
        断言调度拒绝(基础 with
        {
            战场 = 基础.战场 with
            {
                敌方行动调度 = new 敌方行动调度状态(true, 0, false, 0, 2),
            },
        });
        Assert.Throws<游戏状态核对异常>(() => 游戏状态核对器.核对(
            基础 with
            {
                战场 = 基础.战场 with
                {
                    敌方行动调度 = new 敌方行动调度状态(
                        true,
                        0,
                        true,
                        0,
                        原版自动记录区规则.普通敌方自动区参数),
                },
            },
            模组));
        断言调度拒绝(基础 with
        {
            战场 = 基础.战场 with
            {
                敌方行动调度 = new 敌方行动调度状态(false, 0, false, 0, 1),
            },
        });
        断言调度拒绝(基础 with
        {
            战场 = 基础.战场 with
            {
                敌方行动调度 = new 敌方行动调度状态(true, 0, false, 0, 0),
            },
        });

        var 越过终点 = 基础 with
        {
            战场 = 基础.战场 with
            {
                敌方行动调度 = new 敌方行动调度状态(
                    true,
                    116,
                    false,
                    0,
                    原版自动记录区规则.普通敌方自动区参数),
            },
        };
        Assert.Throws<InvalidOperationException>(
            () => 控制器.执行下一名敌方行动(越过终点));

        var 记录114位置 = Array.FindIndex(
            基础.战场.单位.ToArray(),
            项 => 战场阵营关系.属于敌方(项.阵营));
        Assert.True(记录114位置 >= 0);
        var 记录114单位 = 基础.战场.单位.ToArray();
        Assert.DoesNotContain(记录114单位, 项 => 项.记录号 == 114);
        记录114单位[记录114位置] = 记录114单位[记录114位置] with
        {
            记录号 = 114,
            原版活动类型 = 2,
            原版行动序号 = 0,
            可以行动 = true,
        };
        var 记录114正例 = 基础 with
        {
            战场 = 基础.战场 with
            {
                单位 = 记录114单位,
                敌方行动调度 = new 敌方行动调度状态(
                    true,
                    0,
                    false,
                    0,
                    原版自动记录区规则.普通敌方自动区参数),
            },
        };
        游戏状态核对器.核对(记录114正例, 模组);
        var 记录114结果 = 控制器.执行下一名敌方行动(记录114正例);
        Assert.Equal(
            114,
            记录114结果.战场.动作收尾?.主行动者记录号);

        var 哨兵单位 = 基础.战场.单位
            .Select(项 => 项 with
            {
                可以行动 = false,
                原版行动序号 = byte.MaxValue,
            })
            .ToArray();
        var 哨兵状态 = 基础 with
        {
            战场 = 基础.战场 with
            {
                单位 = 哨兵单位,
                敌方行动调度 = new 敌方行动调度状态(
                    true,
                    原版自动记录区规则.行动序号终止哨兵,
                    false,
                    0,
                    原版自动记录区规则.普通敌方自动区参数),
            },
        };
        游戏状态核对器.核对(哨兵状态, 模组);
        var 哨兵结果 = 控制器.执行下一名敌方行动(哨兵状态);
        Assert.Equal(1, 哨兵结果.战场.回合);
        Assert.Equal(战场阵营.敌军, 哨兵结果.战场.当前阵营);
        Assert.Equal(
            战场总循环继续点.Phase2完成,
            哨兵结果.战场.总循环继续点);
        var 下一Phase0 = 控制器.完成Phase2并进入下一Phase0(哨兵结果);
        Assert.Equal(2, 下一Phase0.战场.回合);
        Assert.Equal(战场阵营.我军, 下一Phase0.战场.当前阵营);

    }

    [Fact]
    [Trait("类别", "真实模组")]
    public void 敌方排序第五轮只看远程第六轮只看速度且生成过程不消费随机()
    {
        var 模组 = 打开真实模组包()!;
        var 控制器 = new 第一阶段战斗控制器(模组);
        var 常量 = 模组.读取已核对Json<当前版本战斗常量>(
            "数据/当前版本战斗常量.json");
        var 地图 = 第一阶段战场地图.读取(模组, 0);
        var 普通格 = Enumerable.Range(0, 地图.宽 * 地图.高)
            .Select(索引 => new 坐标(索引 % 地图.宽, 索引 / 地图.宽))
            .Where(坐标 => 地图.取得地形(坐标) is < 0x12 or > 0x16)
            .Take(4)
            .ToArray();
        Assert.Equal(4, 普通格.Length);

        int 找职业(Func<int, IReadOnlyList<byte>, bool> 额外条件)
        {
            return 模组.DATA.职业详细.First(职业 =>
            {
                var 兵种系 = 第一阶段普通物理规则.职业转兵种系(职业.职业号);
                return 兵种系 is >= 0 and < 40
                    && 常量.AI攻击类型表[兵种系] == 2
                    && 职业.五项能力成长等级.Length >= 2
                    && 职业.五项能力成长等级[0] < 4
                    && 职业.五项能力成长等级[1] < 4
                    && 额外条件(兵种系, 职业.五项能力成长等级);
            }).职业号;
        }

        var 远程职业 = 找职业((兵种系, _) => 常量.AI远程标志表[兵种系] != 0);
        var 第五轮成长陷阱职业 = 找职业((兵种系, 成长) =>
            常量.AI远程标志表[兵种系] == 0
            && 常量.AI移动显示速度表[兵种系] == 0
            && 成长.Count >= 3
            && 成长[2] >= 4);
        var 第六轮成长陷阱职业 = 找职业((兵种系, 成长) =>
            常量.AI远程标志表[兵种系] == 0
            && 常量.AI移动显示速度表[兵种系] != 0
            && 成长.Count >= 4
            && 成长[2] < 4
            && 成长[3] >= 4);
        var 速度零职业 = 找职业((兵种系, 成长) =>
            常量.AI远程标志表[兵种系] == 0
            && 常量.AI移动显示速度表[兵种系] == 0
            && 成长.Count >= 4
            && 成长[2] < 4
            && 成长[3] < 4);

        var 第五轮成长 = 模组.DATA.职业详细[第五轮成长陷阱职业].五项能力成长等级;
        var 第六轮成长 = 模组.DATA.职业详细[第六轮成长陷阱职业].五项能力成长等级;
        Assert.True(第五轮成长[2] >= 4);
        Assert.True(第六轮成长[3] >= 4);

        战场单位状态 建立候选(int 记录号, int 人物号, int 职业号, 坐标 坐标) =>
            建立SP测试单位(战场阵营.敌军) with
            {
                记录号 = 记录号,
                静态人物号 = 人物号,
                职业号 = 职业号,
                坐标 = 坐标,
                HP = 999,
                SP = 0,
                原版活动类型 = 2,
                原版阵营分类 = 2,
            };

        var 状态 = 新游戏状态工厂.建立(
            模组,
            Guid.Parse("85555555-5555-5555-5555-555555555555"),
            new DateTimeOffset(2026, 8, 7, 13, 30, 0, TimeSpan.Zero));
        状态 = 状态 with
        {
            战场 = 状态.战场 with
            {
                地图号 = 0,
                单位 =
                [
                    建立候选(35, 10, 第五轮成长陷阱职业, 普通格[0]),
                    建立候选(36, 11, 第六轮成长陷阱职业, 普通格[1]),
                    建立候选(37, 12, 速度零职业, 普通格[2]),
                    建立候选(38, 13, 远程职业, 普通格[3]),
                ],
                临时全局值 =
                [
                    new 命名整数状态("原版AI行动排序模式", 1),
                ],
            },
            随机数 = 状态.随机数 with
            {
                全局随机状态 = 0x12345678,
                随机消耗序号 = 29,
                我方表位置 = 17,
                敌方表位置 = 23,
            },
        };
        var 排序前随机 = 模组包Json.序列化(状态.随机数);

        var 排序结果 = 控制器.生成稳定敌方行动序号(
            状态,
            状态.战场.单位,
            100,
            原版自动记录区规则.普通敌方自动区参数);

        Assert.Equal(0, 排序结果.Single(项 => 项.记录号 == 38).原版行动序号);
        Assert.Equal(1, 排序结果.Single(项 => 项.记录号 == 35).原版行动序号);
        Assert.Equal(2, 排序结果.Single(项 => 项.记录号 == 37).原版行动序号);
        Assert.Equal(3, 排序结果.Single(项 => 项.记录号 == 36).原版行动序号);
        Assert.Equal(排序前随机, 模组包Json.序列化(状态.随机数));
    }

    [Fact]
    public void 满SP职业绝技9生成075且不占用正常行动序号()
    {
        var 绝技9 = 第一阶段战斗控制器.分配满SP敌方行动序号(9, 12);
        var 普通绝技 = 第一阶段战斗控制器.分配满SP敌方行动序号(7, 12);

        Assert.Equal(((byte)0x75, (byte)12), 绝技9);
        Assert.Equal(((byte)12, (byte)13), 普通绝技);
    }

    [Fact]
    [Trait("类别", "真实模组")]
    public void 模式零职业绝技9标记在第八轮回收且不占前序号()
    {
        var 原模组 = 打开真实模组包()!;
        var 原常量 = 原模组.读取已核对Json<当前版本战斗常量>(
            "数据/当前版本战斗常量.json");
        var 可用兵种系 = 原模组.DATA.职业详细
            .Select(项 => 第一阶段普通物理规则.职业转兵种系(项.职业号))
            .Where(项 => 项 is >= 0 and < 40)
            .Distinct()
            .OrderBy(项 => 项)
            .ToArray();
        Assert.NotEmpty(可用兵种系);

        var 绝技9兵种系 = 可用兵种系
            .Where(项 => 项 < 原常量.职业绝技号表.Count
                && 原常量.职业绝技号表[项] == 9)
            .DefaultIfEmpty(-1)
            .First();
        var 临时模组目录 = (string?)null;
        var 模组 = 原模组;
        try
        {
            if (绝技9兵种系 < 0)
            {
                // 当前正式MOD没有9号职业绝技时，只在隔离的协议6临时包中
                // 变异正式常量表，生产代码仍只读取正式模组常量。
                绝技9兵种系 = 可用兵种系
                    .Where(项 => 项 < 原常量.职业绝技号表.Count)
                    .First();
                临时模组目录 = Path.Combine(
                    Path.GetTempPath(),
                    $"曹操传兼容引擎AI模式0职业绝技9测试-{Guid.NewGuid():N}");
                复制目录(原模组.根目录, 临时模组目录);
                模组 = 写入职业绝技号表项(
                    临时模组目录,
                    绝技9兵种系,
                    9);
            }

            var 普通兵种系 = 可用兵种系
                .Where(项 => 项 != 绝技9兵种系)
                .First();
            var 绝技9职业号 = 模组.DATA.职业详细
                .First(项 => 第一阶段普通物理规则.职业转兵种系(项.职业号)
                    == 绝技9兵种系)
                .职业号;
            var 普通职业号 = 模组.DATA.职业详细
                .First(项 => 第一阶段普通物理规则.职业转兵种系(项.职业号)
                    == 普通兵种系)
                .职业号;
            var 地图 = 第一阶段战场地图.读取(模组, 0);
            var 普通格 = Enumerable.Range(0, 地图.宽 * 地图.高)
                .Select(索引 => new 坐标(索引 % 地图.宽, 索引 / 地图.宽))
                .Where(坐标 => 地图.取得地形(坐标) is < 0x12 or > 0x16)
                .Take(2)
                .ToArray();
            Assert.Equal(2, 普通格.Length);

            var 状态 = 新游戏状态工厂.建立(
                模组,
                Guid.Parse("86666666-6666-6666-6666-666666666666"),
                new DateTimeOffset(2026, 8, 7, 14, 0, 0, TimeSpan.Zero));
            var 普通单位 = 建立SP测试单位(战场阵营.敌军) with
            {
                记录号 = 35,
                静态人物号 = 0,
                职业号 = 普通职业号,
                坐标 = 普通格[0],
                HP = 999,
                SP = 100,
                原版活动类型 = 2,
                原版阵营分类 = 2,
            };
            var 绝技9单位 = 建立SP测试单位(战场阵营.敌军) with
            {
                记录号 = 36,
                静态人物号 = 1,
                职业号 = 绝技9职业号,
                坐标 = 普通格[1],
                HP = 999,
                SP = 100,
                原版活动类型 = 2,
                原版阵营分类 = 2,
            };
            var 单位 = new[] { 普通单位, 绝技9单位 };
            var (人物1, 单位1) = 人物共享SP规则.写入(
                状态.队伍与人物,
                单位,
                普通单位.静态人物号,
                100);
            var (人物2, 单位2) = 人物共享SP规则.写入(
                人物1,
                单位1,
                绝技9单位.静态人物号,
                100);
            状态 = 状态 with
            {
                队伍与人物 = 人物2,
                战场 = 状态.战场 with
                {
                    地图号 = 0,
                    单位 = 单位2,
                    临时全局值 =
                    [
                        new 命名整数状态("原版AI行动排序模式", 0),
                    ],
                },
            };

            var 控制器 = new 第一阶段战斗控制器(模组);
            var 排序前随机 = 模组包Json.序列化(状态.随机数);
            var 排序结果 = 控制器.生成稳定敌方行动序号(
                状态,
                状态.战场.单位,
                100,
                原版自动记录区规则.普通敌方自动区参数);

            // 第0轮的9号只写0x75，不增加下一序号；模式0跳过第4轮
            // 成长条件后仍执行第8轮，因此它在普通单位之后得到1。
            Assert.Equal(0, 排序结果.Single(项 => 项.记录号 == 35).原版行动序号);
            Assert.Equal(1, 排序结果.Single(项 => 项.记录号 == 36).原版行动序号);
            Assert.Equal(排序前随机, 模组包Json.序列化(状态.随机数));
        }
        finally
        {
            安全删除复制模组目录(临时模组目录);
        }
    }

    [Fact]
    [Trait("类别", "真实模组")]
    public void 敌军指定人物会按战场记录号找到目标而不是按静态人物号误认()
    {
        var 模组 = 打开真实模组包();
        if (模组 is null)
        {
            return;
        }

        static 战场单位状态 建立单位(
            int 记录号,
            int 静态人物号,
            战场阵营 阵营,
            坐标 坐标,
            int? AI目标记录号 = null) => new(
            记录号, 静态人物号, 阵营, 坐标, 0, true, 200, 0, true,
            0, 1, -1, -1, -1, "原脚本方针2", AI目标记录号,
            null, 0, 0, 0, []);

        // 目标的记录号90和静态人物号0故意不同；另放一个静态人物号90的
        // 假目标。若仍按静态人物号读取，AI就会选错后者。
        var 主角 = 建立单位(90, 0, 战场阵营.我军, new 坐标(7, 5));
        var 同伴 = 建立单位(1, 90, 战场阵营.我军, new 坐标(7, 3));
        var 林平之 = 建立单位(36, 3, 战场阵营.敌军, new 坐标(7, 4), 主角.记录号);
        var 状态 = 新游戏状态工厂.建立(
            模组,
            Guid.Parse("44444444-4444-4444-4444-444444444444"),
            DateTimeOffset.UnixEpoch);
        var 地图 = 第一阶段战场地图.读取(模组, 0);
        状态 = 状态 with
        {
            战场 = 状态.战场 with
            {
                进行中 = true,
                实例ID = Guid.Parse("55555555-5555-5555-5555-555555555555"),
                单位 = [同伴, 主角, 林平之],
                原版地图占用表 = 建立正式占用表(地图, [同伴, 主角, 林平之]),
            },
        };
        var AI = new 第一阶段敌方行动选择(模组, 地图);

        var 选择 = AI.选择(状态, 林平之);

        Assert.Equal(玩家战斗动作类型.普通攻击, 选择.动作类型);
        Assert.Equal(主角.记录号, 选择.目标记录号);
    }

    [Fact]
    [Trait("类别", "真实模组")]
    public void G07G08首战开局敌方动作与原游戏既有样本一致()
    {
        var 模组 = 打开真实模组包();
        if (模组 is null)
        {
            return;
        }

        var 状态 = 建立S00首回合状态(模组);
        // G-07/G-08来自原游戏“存档1”的第一回合现场，不是裸装新游戏。
        // 把测试输入对齐到该现场的两名我方装备，避免拿不同防御力的局面
        // 强行比较同一个AI落点。
        状态 = 状态 with
        {
            战场 = 状态.战场 with
            {
                单位 = 状态.战场.单位
                    .Select(项 => 项.记录号 switch
                    {
                        0 => 项 with
                        {
                            坐标 = new 坐标(7, 14),
                            HP = 127,
                            朝向 = 0,
                            武器号 = 9,
                            防具号 = 57,
                            辅助号 = -1,
                        },
                        1 => 项 with
                        {
                            静态人物号 = 12,
                            职业号 = 模组.DATA.人物[12].职业号,
                            等级 = 1,
                            坐标 = new 坐标(8, 14),
                            HP = 125,
                            武器号 = 0,
                            防具号 = 60,
                            辅助号 = -1,
                            临时状态 =
                            [
                                new 命名整数状态("长期能力:0", 54),
                                new 命名整数状态("长期能力:1", 41),
                                new 命名整数状态("长期能力:2", 42),
                                new 命名整数状态("长期能力:3", 47),
                                new 命名整数状态("长期能力:4", 41),
                            ],
                        },
                        _ => 项,
                    })
                    .ToArray(),
            },
        };
        var AI = new 第一阶段敌方行动选择(
            模组,
            第一阶段战场地图.读取(模组, 0));
        var 镖师1 = 状态.战场.单位.Single(项 => 项.坐标 == new 坐标(6, 10));
        var 林平之 = 状态.战场.单位.Single(项 => 项.静态人物号 == 3);

        Assert.Equal(new 坐标(6, 10), 镖师1.坐标);
        var 物理 = new 第一阶段普通物理规则(
            模组,
            第一阶段战场地图.读取(模组, 0));
        Assert.Equal(
            53,
            物理.计算有效能力(
                状态.战场.单位.Single(项 => 项.记录号 == 0),
                战斗能力.防御));
        Assert.Equal(
            51,
            物理.计算有效能力(
                状态.战场.单位.Single(项 => 项.记录号 == 1),
                战斗能力.防御));
        var 主角 = 状态.战场.单位.Single(项 => 项.静态人物号 == 0);
        Assert.Equal(
            26,
            物理.预览确定性伤害(
                镖师1 with { 坐标 = new 坐标(7, 13) },
                主角));
        var 镖师动作 = AI.选择(状态, 镖师1);
        Assert.Equal(new 坐标(7, 13), 镖师动作.落点);
        Assert.Equal(玩家战斗动作类型.普通攻击, 镖师动作.动作类型);
        Assert.Equal(
            状态.战场.单位.Single(项 => 项.静态人物号 == 12).记录号,
            镖师动作.目标记录号);
        var 原版普通候选 = 镖师动作.诊断!.动作候选
            .Where(项 => 项.动作类型 == 玩家战斗动作类型.普通攻击)
            .Select(项 => (项.落点, 目标: 项.目标记录号!.Value, 项.动作分))
            .ToArray();
        Assert.Equal(
            [
                (new 坐标(6, 13), 0, 23),
                (new 坐标(7, 13), 0, 23),
                (new 坐标(7, 13), 1, 27),
                (new 坐标(6, 14), 0, 24),
                (new 坐标(8, 13), 1, 26),
                (new 坐标(8, 13), 0, 23),
            ],
            原版普通候选);

        Assert.Equal(new 坐标(7, 3), 林平之.坐标);
        var 林平之动作 = AI.选择(状态, 林平之);
        Assert.Equal(林平之.坐标, 林平之动作.落点);
        Assert.Equal(玩家战斗动作类型.待命, 林平之动作.动作类型);
        Assert.Equal("被动开关没有打开", 林平之动作.原因);
    }

    [Fact]
    [Trait("类别", "真实模组")]
    public void 林平之满百SP时普通攻击换成落雁剑并覆盖模板二()
    {
        var 模组 = 打开真实模组包();
        if (模组 is null)
        {
            return;
        }

        var 战斗 = new 第一阶段战斗控制器(模组);
        var 状态 = 建立S00Phase2自动边界(模组);
        Assert.Equal((byte)2, 状态.战场.原版回合阶段);
        Assert.Equal(战场阵营.敌军, 状态.战场.当前阵营);
        Assert.Equal(
            战场总循环继续点.Phase2自动调度,
            状态.战场.总循环继续点);
        Assert.False(状态.战场.敌方行动调度.已生成);
        Assert.Null(状态.战场.动作收尾);
        Assert.Null(状态.战场.战场回合阶段S);
        var 地图 = 第一阶段战场地图.读取(模组, 状态.战场.地图号);
        var 单位 = 状态.战场.单位
            .Select(项 => 项 with
            {
                在场 = false,
                可以行动 = false,
                原版活动类型 = 0,
                原版行动序号 = byte.MaxValue,
                原版行动状态位 = 0x06,
            })
            .ToArray();
        var 主角位置 = Array.FindIndex(单位, 项 => 项.静态人物号 == 0);
        var 同伴位置 = Array.FindIndex(
            单位,
            项 => 项.阵营 == 战场阵营.我军 && 项.静态人物号 != 0);
        var 林平之位置 = Array.FindIndex(单位, 项 => 项.静态人物号 == 3);
        var 后续敌人位置 = Array.FindIndex(单位, 项 => 项.静态人物号 == 202);
        单位[主角位置] = 单位[主角位置] with
        {
            在场 = true,
            HP = 500,
            坐标 = new 坐标(5, 6),
            朝向 = 0,
            原版活动类型 = 2,
            原版阵营分类 = 0,
            原版行动状态位 = 0x06,
        };
        单位[同伴位置] = 单位[同伴位置] with
        {
            在场 = true,
            HP = 500,
            坐标 = new 坐标(4, 6),
            朝向 = 0,
            原版活动类型 = 2,
            原版阵营分类 = 0,
            原版行动状态位 = 0x06,
        };
        单位[林平之位置] = 单位[林平之位置] with
        {
            在场 = true,
            可以行动 = true,
            HP = 500,
            MP = 0,
            SP = 100,
            坐标 = new 坐标(5, 5),
            AI方针 = "原脚本方针2",
            AI目标记录号 = 单位[主角位置].记录号,
            阵营 = 战场阵营.敌军,
            原版活动类型 = 2,
            原版阵营分类 = 2,
            原版行动状态位 = 0,
        };
        单位[后续敌人位置] = 单位[后续敌人位置] with
        {
            在场 = true,
            可以行动 = true,
            坐标 = new 坐标(17, 5),
            阵营 = 战场阵营.敌军,
            原版活动类型 = 2,
            原版阵营分类 = 2,
            原版行动状态位 = 0,
        };
        var SP同步 = 人物共享SP规则.写入(
            状态.队伍与人物,
            单位,
            单位[林平之位置].静态人物号,
            100);
        单位 = SP同步.单位.ToArray();
        状态 = 状态 with
        {
            队伍与人物 = SP同步.队伍与人物,
            战场 = 状态.战场 with
            {
                单位 = 单位,
                原版地图占用表 = 建立正式占用表(
                    地图,
                    单位.Where(项 => 项.参与战场).ToArray()),
                敌方行动调度 = 敌方行动调度状态.空,
                动作收尾 = null,
                战场回合阶段S = null,
                当前选择记录号 = null,
                当前目标记录号 = null,
                当前移动路径 = [],
                玩家待执行动作 = null,
                玩家待执行编号 = null,
            },
            随机数 = 状态.随机数 with
            {
                全局随机状态 = 0,
                当前回合概率表 = Enumerable.Repeat(100, 200).ToArray(),
                敌方表位置 = 0,
                当前使用方 = 战场阵营.敌军,
                概率来源阶段 = 1,
                随机消耗序号 = 0,
            },
        };
        状态 = 战斗.建立自动区调度(状态);
        Assert.True(状态.战场.敌方行动调度.已生成);
        Assert.Equal(
            原版自动记录区规则.敌军自动区索引,
            状态.战场.敌方行动调度.原版自动记录区参数);
        Assert.Equal(0, 状态.战场.敌方行动调度.当前行动序号);
        var 第一候选 = 状态.战场.单位.Single(
            项 => 战场阵营关系.属于敌方(项.阵营)
                && 项.原版行动序号 == 状态.战场.敌方行动调度.当前行动序号);
        Assert.Equal(单位[林平之位置].记录号, 第一候选.记录号);
        var 执行前随机 = 状态.随机数;

        var AI = new 第一阶段敌方行动选择(
            模组,
            第一阶段战场地图.读取(模组, 0));
        var 动作 = AI.选择(状态, 单位[林平之位置]);
        Assert.Equal(玩家战斗动作类型.普通攻击, 动作.动作类型);
        Assert.Equal(单位[主角位置].记录号, 动作.目标记录号);

        var 结果 = 战斗.执行下一名敌方行动(状态);
        var 结果主角 = 结果.战场.单位[主角位置];
        var 结果同伴 = 结果.战场.单位[同伴位置];
        var 结果林平之 = 结果.战场.单位[林平之位置];
        var 结果后续敌人 = 结果.战场.单位[后续敌人位置];
        var 结果主角人物 = 结果.队伍与人物.人物[结果主角.静态人物号];
        var 结果同伴人物 = 结果.队伍与人物.人物[结果同伴.静态人物号];
        var 结果林平之人物 = 结果.队伍与人物.人物[结果林平之.静态人物号];
        var 结果后续敌人人物 = 结果.队伍与人物.人物[结果后续敌人.静态人物号];
        static int 读取异常位(战场单位状态 当前) =>
            当前.临时状态.FirstOrDefault(项 => 项.名称 == "异常状态位")?.值 ?? 0;

        Assert.Equal(0, 结果林平之.SP);
        Assert.False(结果林平之.可以行动);
        // 旧私有落雁剑路径已统一到正式两阶段链；这里按统一链的实际主副目标结果重基线，
        // 不是用泛化的“修测试”放宽规则断言。
        Assert.Equal(
            (主角HP: 458, 同伴HP: 466, 主角SP: 10, 同伴SP: 8),
            (主角HP: 结果主角.HP,
                同伴HP: 结果同伴.HP,
                主角SP: 结果主角.SP,
                同伴SP: 结果同伴.SP));
        Assert.Equal(500, 结果林平之.HP);

        // 全目标先预计算，随后主目标重击、再按有序副目标提交；四单位成长值钉住统一链写回。
        Assert.Equal(
            (458, 31, 10, 1, 0, 0, 3),
            (结果主角.HP, 结果主角.MP, 结果主角.SP, 结果主角.累计受击次数,
                结果主角.经验, 结果主角.武器经验, 结果主角.防具经验));
        Assert.Equal(
            (466, 32, 8, 1, 0, 0, 0),
            (结果同伴.HP, 结果同伴.MP, 结果同伴.SP, 结果同伴.累计受击次数,
                结果同伴.经验, 结果同伴.武器经验, 结果同伴.防具经验));
        Assert.Equal(
            (500, 0, 0, 0, 4, 5, 0),
            (结果林平之.HP, 结果林平之.MP, 结果林平之.SP, 结果林平之.累计受击次数,
                结果林平之.经验, 结果林平之.武器经验, 结果林平之.防具经验));
        Assert.Equal(
            (134, 12, 0, 0, 0, 0, 0),
            (结果后续敌人.HP, 结果后续敌人.MP, 结果后续敌人.SP, 结果后续敌人.累计受击次数,
                结果后续敌人.经验, 结果后续敌人.武器经验, 结果后续敌人.防具经验));
        Assert.All(
            new[] { 结果主角, 结果同伴, 结果林平之, 结果后续敌人 },
            当前 => Assert.Equal(0, 读取异常位(当前)));
        Assert.Equal((10, 0, 0, 3), (结果主角人物.SP, 结果主角人物.经验, 结果主角人物.武器.经验, 结果主角人物.防具.经验));
        Assert.Equal((8, 0, 0, 0), (结果同伴人物.SP, 结果同伴人物.经验, 结果同伴人物.武器.经验, 结果同伴人物.防具.经验));
        Assert.Equal((0, 4, 5, 0), (结果林平之人物.SP, 结果林平之人物.经验, 结果林平之人物.武器.经验, 结果林平之人物.防具.经验));
        Assert.Equal((0, 0, 0, 0), (结果后续敌人人物.SP, 结果后续敌人人物.经验, 结果后续敌人人物.武器.经验, 结果后续敌人人物.防具.经验));

        // 对白全局LCG后，第一轮尾连续门是最后一次消费；没有进入普通反击或第二轮。
        Assert.Equal(2802067423u, 结果.随机数.全局随机状态);
        Assert.Equal(200, 结果.随机数.当前回合概率表.Length);
        Assert.Equal(执行前随机.当前回合概率表, 结果.随机数.当前回合概率表);
        Assert.Equal(0, 结果.随机数.我方表位置);
        Assert.Equal(3, 结果.随机数.敌方表位置);
        Assert.Equal(战场阵营.敌军, 结果.随机数.当前使用方);
        Assert.Equal(3, 结果.随机数.随机消耗序号);
        Assert.Equal("人物绝技26第1轮后连续判定", 结果.随机数.当前动作);
        Assert.Equal(0, 结果.随机数.攻击轮次);
        // 0x4060C3轮后连续判定仍处在本次统一物理交锋的正式主目标上下文。
        Assert.Equal(单位[主角位置].坐标, 结果.随机数.目标位置);
        Assert.Equal((byte)1, 结果.随机数.概率来源阶段);

        var 收尾 = 结果.战场.动作收尾;
        Assert.NotNull(收尾);
        Assert.Equal(战场动作收尾入口.敌方普通动作, 收尾!.入口);
        Assert.Equal(战场动作收尾阶段.首次S事件扫描, 收尾.阶段);
        Assert.Equal(结果林平之.记录号, 收尾.主行动者记录号);
        Assert.Equal((int?)0, 收尾.敌方本次行动序号);
        Assert.Equal(2, 收尾.生命周期ID);
        Assert.Equal((int?)原版自动记录区规则.敌军自动区索引, 收尾.自动区索引);
        Assert.Empty(收尾.协同参加记录号);
        Assert.False(收尾.请求敌方重排);
        Assert.False(收尾.主行动者二次行动已触发);
        Assert.False(收尾.后续调度已完成);
        Assert.Equal(结果林平之.记录号, 收尾.动作后触发?.记录号);
        Assert.Equal(结果林平之.静态人物号, 收尾.动作后触发?.静态人物号);
        Assert.Equal(结果林平之.坐标, 收尾.动作后触发?.坐标);

        var 表现 = Assert.Single(结果.战场.表现事件);
        Assert.Equal(0, 表现.序号);
        Assert.Equal(普通攻击表现类别.主动攻击, 表现.类别);
        Assert.Equal(0, 表现.攻击轮次);
        Assert.Equal(结果林平之.记录号, 表现.攻击者.记录号);
        Assert.Equal(结果主角.记录号, 表现.目标.记录号);
        Assert.True(表现.命中);
        Assert.True(表现.重击);
        Assert.Equal(42, 表现.HP伤害);
        Assert.Equal(458, 表现.目标结算后.HP);
        Assert.Equal(3, 表现.目标结算后.防具经验);
        var 副目标 = Assert.Single(表现.副目标!);
        Assert.Equal(结果同伴.记录号, 副目标.目标.记录号);
        Assert.Equal(34, 副目标.HP伤害);
        Assert.Equal(466, 副目标.目标结算后.HP);
        Assert.Equal(0, 副目标.目标结算后.防具经验);
        Assert.Equal(26, 表现.绝技号);
        Assert.False(表现.是职业绝技);
        Assert.False(表现.是死亡退场);
        Assert.Null(表现.战斗台词);
    }

    [Fact]
    [Trait("类别", "真实模组")]
    public void 三十三张攻击范围都直接来自Hitarea真实像素()
    {
        var 模组 = 打开真实模组包();
        if (模组 is null)
        {
            return;
        }

        var 范围 = new 第一阶段攻击范围模板(模组);
        var 原资源格数 = new[]
        {
            4, 8, 8, 22, 20, 8, 12, 12, 22, 4, 64,
            0, 26, 24, 18, 30, 14, 16, 26, 14, 20, 16,
            28, 4, 8, 12, 16, 4, 8, 16, 6, 10, 12,
        };

        Assert.Equal(33, 范围.模板数);
        Assert.Equal(
            原资源格数,
            Enumerable.Range(0, 范围.模板数)
                .Select(范围.取得偏移)
                .Select(项 => 项.Count)
                .ToArray());
        Assert.Equal(
            [new 坐标(0, -1), new 坐标(-1, 0), new 坐标(1, 0), new 坐标(0, 1)],
            范围.取得偏移(0));
        Assert.Equal(8, 范围.取得偏移(1).Count);
        Assert.Contains(new 坐标(-1, -1), 范围.取得偏移(1));
        Assert.Contains(new 坐标(1, 1), 范围.取得偏移(1));
        Assert.Equal(
            [
                new 坐标(0, -2), new 坐标(0, -1),
                new 坐标(-2, 0), new 坐标(-1, 0),
                new 坐标(1, 0), new 坐标(2, 0),
                new 坐标(0, 1), new 坐标(0, 2),
            ],
            范围.取得偏移(5));
        Assert.Empty(范围.取得偏移(11));
    }

    [Fact]
    public void 原生攻击范围写格顺序与静态调用链一致()
    {
        var 原生唯一格数 = new[]
        {
            4, 8, 8, 20, 36, 8, 12, 16, 36, 4, 0,
            0, 24, 40, 12, 20, 12, 28, 48, 12, 20, 24,
            44, 4, 8, 12, 16, 4, 8, 16, 4, 8, 12,
        };
        var 原生写格次数 = new[]
        {
            4, 8, 8, 20, 36, 8, 12, 16, 36, 4, 0,
            0, 24, 40, 12, 20, 16, 36, 60, 12, 20, 24,
            44, 4, 8, 12, 16, 4, 8, 20, 4, 8, 16,
        };

        for (var 模板号 = 0; 模板号 < 33; 模板号 += 1)
        {
            var 偏移 = 第一阶段攻击范围模板.取得原生写格偏移(模板号);
            Assert.Equal(原生写格次数[模板号], 偏移.Count);
            Assert.Equal(原生唯一格数[模板号], 偏移.Distinct().Count());
        }

        Assert.Equal(
            [
                new 坐标(0, -1), new 坐标(0, 1),
                new 坐标(-1, 0), new 坐标(1, 0),
                new 坐标(-1, -1), new 坐标(-1, 1),
                new 坐标(1, -1), new 坐标(1, 1),
            ],
            第一阶段攻击范围模板.取得原生写格偏移(1));
    }

    [Fact]
    [Trait("类别", "真实模组")]
    public void 当前八十个职业的普通攻击范围都有真实模板可用()
    {
        var 模组 = 打开真实模组包();
        if (模组 is null)
        {
            return;
        }

        var 范围 = new 第一阶段攻击范围模板(模组);
        var AI = new 第一阶段敌方行动选择(
            模组,
            第一阶段战场地图.读取(模组, 0));
        var 攻击点 = new 坐标(20, 20);
        for (var 职业号 = 0; 职业号 < 模组.DATA.职业详细.Count; 职业号 += 1)
        {
            var 模板号 = 模组.DATA.职业详细[职业号].攻击范围模板号;
            var 偏移 = 第一阶段攻击范围模板
                .取得原生写格偏移(模板号)
                .Distinct();
            foreach (var 当前 in 偏移)
            {
                Assert.True(
                    AI.在普通攻击范围(
                        职业号,
                        攻击点,
                        new 坐标(攻击点.X + 当前.X, 攻击点.Y + 当前.Y)),
                    $"职业{职业号}的模板{模板号}没有认出原生偏移({当前.X},{当前.Y})。");
            }

            if (模板号 == 10)
            {
                Assert.True(AI.在普通攻击范围(职业号, 攻击点, new 坐标(100, 100)));
            }
            else
            {
                Assert.False(AI.在普通攻击范围(职业号, 攻击点, new 坐标(100, 100)));
            }
            Assert.False(AI.在普通攻击范围(职业号, 攻击点, 攻击点));
        }
    }

    [Fact]
    [Trait("类别", "真实模组")]
    public void 首战九名敌人的移动格和普通攻击覆盖与原游戏一致()
    {
        var 模组 = 打开真实模组包();
        if (模组 is null)
        {
            return;
        }

        var 地图 = 第一阶段战场地图.读取(模组, 0);
        var 状态 = 建立S00首回合状态(模组);
        var AI = new 第一阶段敌方行动选择(模组, 地图);
        var 敌人 = 状态.战场.单位
            .Where(项 => 项.参与战场
                && 项.原版活动类型 == 2
                && (项.阵营 is 战场阵营.敌军 or 战场阵营.援军))
            .OrderBy(项 => 项.记录号)
            .ToArray();
        var 原游戏 = new (int 格数, string 格摘要, int 攻击格数, string 攻击摘要)[]
        {
            (52, "c55be034", 416, "4d854b47"),
            (37, "2dd3bb34", 296, "57f3964b"),
            (40, "53ba1f66", 320, "bb2037ec"),
            (28, "d69d724e", 224, "d884c9b9"),
            (29, "14d87723", 232, "f01ccd6d"),
            (32, "79ac6f5a", 256, "fb3c96c1"),
            (26, "22498215", 208, "4ca01d0c"),
            (28, "223d8418", 224, "f231af14"),
            (31, "a41a6e54", 248, "170521f9"),
        };

        Assert.Equal(原游戏.Length, 敌人.Length);
        var 差异 = new List<string>();
        for (var i = 0; i < 敌人.Length; i += 1)
        {
            var 行动者 = 敌人[i];
            var 移动图 = AI.取得当前移动图(状态, 行动者);
            var 坐标 = new[] { 行动者.坐标 }
                .Concat(移动图.可停留坐标
                    .Where(项 => 项 != 行动者.坐标)
                    .OrderBy(项 => 项.Y)
                    .ThenBy(项 => 项.X))
                .ToArray();
            var 攻击覆盖 = 坐标
                .SelectMany((落点, 移动下标) =>
                    Enumerable.Range(0, 地图.高)
                        .SelectMany(y => Enumerable.Range(0, 地图.宽)
                            .Select(x => new 坐标(x, y)))
                        .Where(目标 => AI.在普通攻击范围(行动者.职业号, 落点, 目标))
                        .Select(目标 => new[] { 移动下标, 目标.X, 目标.Y }))
                .ToArray();

            var 实际格摘要 = Fnv1a坐标摘要(坐标);
            var 实际攻击摘要 = Fnv1a整数数组摘要(攻击覆盖);
            if (原游戏[i].格数 != 坐标.Length
                || 原游戏[i].格摘要 != 实际格摘要
                || 原游戏[i].攻击格数 != 攻击覆盖.Length
                || 原游戏[i].攻击摘要 != 实际攻击摘要)
            {
                差异.Add(
                    $"敌方下标{i} 人物{行动者.静态人物号}/职业{行动者.职业号}/等级{行动者.等级}："
                    + $"移动{坐标.Length}/{实际格摘要}，应为{原游戏[i].格数}/{原游戏[i].格摘要}；"
                    + $"攻击{攻击覆盖.Length}/{实际攻击摘要}，"
                    + $"应为{原游戏[i].攻击格数}/{原游戏[i].攻击摘要}。");
            }
        }

        Assert.True(差异.Count == 0, string.Join(Environment.NewLine, 差异));
    }

    [Fact]
    [Trait("类别", "真实模组")]
    public void 首战林平之的EEX装备编号和移动效果与原程序一致()
    {
        var 模组 = 打开真实模组包();
        if (模组 is null)
        {
            return;
        }

        Assert.Equal(
            9,
            第一阶段EEX装备编号.转换(模组.物品, 0, 11, -1));
        Assert.Equal(
            70,
            第一阶段EEX装备编号.转换(模组.物品, 1, 15, -1));
        Assert.Equal(
            144,
            第一阶段EEX装备编号.转换(模组.物品, 2, 19, -1));
        Assert.Equal(
            88,
            第一阶段EEX装备编号.转换(模组.物品, 2, 0, 88));
        Assert.Equal(
            -1,
            第一阶段EEX装备编号.转换(模组.物品, 2, 1, 88));

        var 状态 = 建立S00首回合状态(模组);
        var 林平之 = Assert.Single(
            状态.战场.单位,
            项 => 项.静态人物号 == 3 && 项.阵营 == 战场阵营.敌军);
        var 移动规则 = new 第一阶段移动规则(模组);

        Assert.Equal(144, 林平之.辅助号);
        Assert.Equal(7, 移动规则.取得最终移动力(林平之));
        Assert.All(
            移动规则.取得地形移动消耗(林平之),
            消耗 => Assert.True(消耗 is 1 or byte.MaxValue));
    }

    [Fact]
    [Trait("类别", "真实模组")]
    public void 混乱中的敌人直接跳过本次行动且不消耗随机数()
    {
        var 模组 = 打开真实模组包();
        if (模组 is null)
        {
            return;
        }

        var (状态, 战斗, 派发器) = 建立S00Phase2敌方自动调度边界(模组);
        var 混乱敌人记录号 = 状态.战场.单位
            .Single(项 => 项.坐标 == new 坐标(6, 10))
            .记录号;
        Assert.InRange(混乱敌人记录号, 35, 114);
        状态 = 状态 with
        {
            战场 = 状态.战场 with
            {
                单位 = 状态.战场.单位
                    .Select(项 =>
                    {
                        if (!战场阵营关系.属于敌方(项.阵营))
                        {
                            return 项;
                        }

                        return 项.记录号 == 混乱敌人记录号
                            ? 原版行动状态位规则.投影(项 with
                            {
                                原版行动状态位 = 0,
                                临时状态 = 项.临时状态
                                    .Where(值 => 值.名称 != "异常状态位")
                                    .Append(new 命名整数状态("异常状态位", 0x08))
                                    .ToArray(),
                            })
                            : 原版行动状态位规则.写入(项, 0x02);
                    })
                    .ToArray(),
            },
        };
        var 行动前敌人 = 状态.战场.单位.Single(项 => 项.记录号 == 混乱敌人记录号);
        var 行动前我方HP = 状态.战场.单位
            .Where(项 => 项.阵营 == 战场阵营.我军)
            .ToDictionary(项 => 项.记录号, 项 => 项.HP);
        var 无可行动敌人 = 状态 with
        {
            战场 = 状态.战场 with
            {
                单位 = 状态.战场.单位
                    .Select(项 => 战场阵营关系.属于敌方(项.阵营)
                        ? 原版行动状态位规则.写入(项, 0x02)
                        : 项)
                    .ToArray(),
            },
        };
        var 只进行回合切换 = 战斗.执行下一名敌方行动(无可行动敌人);

        var 结果 = 战斗.执行下一名敌方行动(状态);

        var 行动后敌人 = 结果.战场.单位.Single(项 => 项.记录号 == 混乱敌人记录号);
        Assert.Equal(行动前敌人.坐标, 行动后敌人.坐标);
        Assert.Equal(0, 行动后敌人.原版行动状态位 & 0x06);
        Assert.True(行动后敌人.可以行动);
        Assert.Equal(战场动作收尾入口.敌方普通动作, 结果.战场.动作收尾?.入口);
        var 混乱跳过次数 = 1;
        结果 = 推进动作后事件(派发器, 结果);
        while (结果.战场.总循环继续点 == 战场总循环继续点.Phase2自动调度)
        {
            结果 = 战斗.执行下一名敌方行动(结果);
            if (结果.战场.动作收尾 is null)
            {
                break;
            }
            Assert.Equal(混乱敌人记录号, 结果.战场.动作收尾.主行动者记录号);
            混乱跳过次数 += 1;
            结果 = 推进动作后事件(派发器, 结果);
        }
        Assert.Equal(2, 混乱跳过次数);
        Assert.Null(结果.战场.动作收尾);
        Assert.Equal(战场总循环继续点.Phase2完成, 结果.战场.总循环继续点);
        Assert.Equal(战场总循环继续点.Phase2完成, 只进行回合切换.战场.总循环继续点);
        Assert.Null(结果.战场.动作收尾);
        Assert.Equal(只进行回合切换.随机数.全局随机状态, 结果.随机数.全局随机状态);
        Assert.Equal(只进行回合切换.随机数.随机消耗序号, 结果.随机数.随机消耗序号);
        Assert.Equal(只进行回合切换.随机数.我方表位置, 结果.随机数.我方表位置);
        Assert.Equal(只进行回合切换.随机数.敌方表位置, 结果.随机数.敌方表位置);
        Assert.Equal(只进行回合切换.随机数.当前回合概率表, 结果.随机数.当前回合概率表);
        Assert.Equal(1, 结果.战场.回合);
        Assert.All(
            结果.战场.单位.Where(项 => 项.阵营 == 战场阵营.我军),
            项 => Assert.Equal(行动前我方HP[项.记录号], 项.HP));
    }

    [Fact]
    [Trait("类别", "真实模组")]
    public void 敌军和援军都属于敌对方并参加同一敌方回合()
    {
        var 模组 = 打开真实模组包();
        if (模组 is null)
        {
            return;
        }

        var 解释器 = new 第一阶段EEX解释器(模组);
        var 派发器 = new S战场事件派发器(解释器);
        var 协调器 = new 第一阶段战场回合协调器(解释器);
        var 状态 = 建立S00首回合状态(模组);
        Assert.Equal(
            9,
            状态.战场.单位.Count(
                项 => 项.原版活动类型 == 2 && 战场阵营关系.属于敌方(项.阵营)));

        var 援军记录号 = 状态.战场.单位
            .Where(项 => 项.原版活动类型 == 2 && 项.阵营 == 战场阵营.敌军)
            .OrderBy(项 => 项.记录号)
            .Select(项 => 项.记录号)
            .First();
        状态 = 状态 with
        {
            战场 = 状态.战场 with
            {
                单位 = 状态.战场.单位
                    .Select(项 => 项.记录号 == 援军记录号
                        ? 项 with
                        {
                            阵营 = 战场阵营.援军,
                            原版阵营分类 = 3,
                        }
                        : 项)
                    .ToArray(),
            },
        };

        状态 = 状态 with
        {
            战场 = 状态.战场 with
            {
                单位 = 状态.战场.单位
                    .Select(项 => 战场阵营关系.属于我方(项.阵营)
                        ? 项 with { HP = 30_000 }
                        : 项)
                    .ToArray(),
            },
        };
        状态 = 进入S00Phase1玩家边界(模组, 状态);
        Assert.Equal(战场总循环继续点.Phase1阶段S, 状态.战场.总循环继续点);

        var 敌方记录号 = 状态.战场.单位
            .Where(项 => 项.原版活动类型 == 2 && 战场阵营关系.属于敌方(项.阵营))
            .Select(项 => 项.记录号)
            .ToHashSet();
        Assert.Contains(
            状态.战场.单位,
            项 => 项.原版活动类型 == 2 && 项.阵营 == 战场阵营.援军);

        var 自动区 = 原版自动记录区规则.取得范围(
            原版自动记录区规则.普通敌方自动区参数);
        var 调用次数 = 0;
        var 结果 = 协调器.推进(状态);
        for (var i = 0; i < 512; i += 1)
        {
            if (结果.类型 == 剧本推进结果类型.等待)
            {
                if (结果.等待?.类型 == 剧本等待类型.单挑
                    && 结果.状态.单挑.结果码 is null)
                {
                    var 单挑状态 = 结果.状态;
                    foreach (var 选择 in new[] { 0, 0, 0, 2, 0, 1 })
                    {
                        单挑状态 = 第一阶段单挑系统.提交选择(单挑状态, 选择);
                        if (单挑状态.单挑.结果码 is not null)
                        {
                            break;
                        }
                    }

                    结果 = 结果 with { 状态 = 单挑状态 };
                    continue;
                }

                结果 = 协调器.推进(
                    结果.状态,
                    建立战场扫描测试输入(结果.等待!));
                continue;
            }

            状态 = 结果.状态;
            if (状态.战场.动作收尾 is not null)
            {
                var 收尾 = 状态.战场.动作收尾;
                if (收尾!.入口 == 战场动作收尾入口.敌方普通动作)
                {
                    调用次数 += 1;
                    Assert.True(
                        调用次数 <= 18,
                        "敌军和援军两遍扫描没有在115个记录范围内结束。");
                    Assert.Equal(
                        原版自动记录区规则.普通敌方自动区参数,
                        状态.战场.敌方行动调度.原版自动记录区参数);
                    Assert.InRange(
                        收尾.主行动者记录号,
                        自动区.起点,
                        自动区.终点 - 1);
                    Assert.Contains(收尾.主行动者记录号, 敌方记录号);
                    Assert.True(
                        战场阵营关系.属于敌方(
                            状态.战场.单位.Single(
                                项 => 项.记录号 == 收尾.主行动者记录号).阵营));
                    if (调用次数 == 1)
                    {
                        var 动作前随机序号 = 状态.随机数.随机消耗序号;
                        var 回读 = 存档回归工具.写出销毁并读回(
                            状态,
                            模组,
                            "敌方自动区i1动作收尾回读");
                        Assert.Equal(动作前随机序号, 回读.随机数.随机消耗序号);
                        状态 = 回读;
                    }

                    状态 = 推进动作后事件(派发器, 状态);
                }
            }

            if (状态.战场.原版回合阶段 == 0
                && 状态.战场.战场回合阶段S is not null)
            {
                break;
            }

            if (状态.战场.原版回合阶段 == 0
                && 状态.战场.战场回合阶段S is null
                && 状态.战场.动作收尾 is null
                && string.Equals(
                    状态.战场.阶段,
                    "等待玩家选择",
                    StringComparison.Ordinal))
            {
                break;
            }

            if (!状态.战场.进行中)
            {
                break;
            }

            结果 = 协调器.推进(状态);
        }

        Assert.InRange(调用次数, 1, 18);
        Assert.Equal(2, 状态.战场.回合);
        Assert.Equal(战场阵营.我军, 状态.战场.当前阵营);
    }

    [Fact]
    [Trait("类别", "真实模组")]
    public void 敌方零HP离场保留陈旧序号时仍可存档并继续下一名行动()
    {
        var 模组 = 打开真实模组包();
        if (模组 is null)
        {
            return;
        }

        var (状态, 战斗, 派发器) = 建立S00Phase2敌方自动调度边界(模组);

        Assert.Equal(战场阵营.敌军, 状态.战场.当前阵营);
        Assert.Equal(
            原版自动记录区规则.普通敌方自动区参数,
            状态.战场.敌方行动调度.原版自动记录区参数);
        var 目标 = 状态.战场.单位.First(
            项 => 项.记录号 is 35 or 114
                && 项.原版活动类型 == 2
                && 项.原版行动序号
                    < 原版自动记录区规则.行动序号终止哨兵);
        var 原序号 = 目标.原版行动序号;
        var 零HP单位 = 状态.战场.单位
            .Select(项 => 项.记录号 == 目标.记录号
                ? 项 with { HP = 0 }
                : 项)
            .ToArray();
        var 常量 = 模组.读取已核对Json<当前版本战斗常量>(
            "数据/当前版本战斗常量.json");
        var (地图宽, 地图高) = 模组.取得战场地图尺寸(状态.战场.地图号);
        var 离场 = 原版战场离场规则.执行(
            状态.队伍与人物,
            零HP单位,
            状态.战场.表现事件,
            状态.战场.原版地图占用表,
            地图宽,
            地图高,
            目标.记录号,
            0,
            1,
            常量.剧本方针转运行方针,
            null);
        状态 = 状态 with
        {
            队伍与人物 = 离场.队伍与人物,
            战场 = 状态.战场 with
            {
                单位 = 离场.单位,
                表现事件 = 离场.表现事件,
                原版地图占用表 = 离场.地图占用表,
            },
        };

        var 离场单位 = 状态.战场.单位.Single(项 => 项.记录号 == 目标.记录号);
        Assert.Equal((byte)3, 离场单位.原版活动类型);
        Assert.Equal(原序号, 离场单位.原版行动序号);
        var 回读 = 存档回归工具.写出销毁并读回(
            状态,
            模组,
            "敌方零HP离场陈旧序号回读");
        Assert.Equal((byte)3, 回读.战场.单位.Single(
            项 => 项.记录号 == 目标.记录号).原版活动类型);
        Assert.Equal(
            原序号,
            回读.战场.单位.Single(项 => 项.记录号 == 目标.记录号).原版行动序号);

        var 下一名 = 战斗.执行下一名敌方行动(回读);
        Assert.NotNull(下一名.战场.动作收尾);
        Assert.NotEqual(
            目标.记录号,
            下一名.战场.动作收尾!.主行动者记录号);
        下一名 = 推进动作后事件(派发器, 下一名);
        Assert.Equal((byte)3, 下一名.战场.单位.Single(
            项 => 项.记录号 == 目标.记录号).原版活动类型);
        Assert.Equal(
            原序号,
            下一名.战场.单位.Single(项 => 项.记录号 == 目标.记录号).原版行动序号);
    }

    [Fact]
    [Trait("类别", "真实模组")]
    public void 玩家普通攻击可以选择敌方援军()
    {
        var 模组 = 打开真实模组包();
        if (模组 is null)
        {
            return;
        }

        var 战斗 = new 第一阶段战斗控制器(模组);
        var 状态 = 建立S00首回合状态(模组);
        var 单位 = 状态.战场.单位.ToArray();
        var 主角位置 = Array.FindIndex(单位, 项 => 项.静态人物号 == 0);
        var 援军位置 = Array.FindIndex(单位, 项 => 项.阵营 == 战场阵营.敌军);
        单位[主角位置] = 单位[主角位置] with { 坐标 = new 坐标(6, 10) };
        单位[援军位置] = 单位[援军位置] with
        {
            阵营 = 战场阵营.援军,
            坐标 = new 坐标(6, 9),
        };
        状态 = 状态 with { 战场 = 状态.战场 with { 单位 = 单位 } };

        var 结果 = 战斗.执行玩家动作(
            状态,
            new 玩家战斗动作(
                单位[主角位置].记录号,
                单位[主角位置].坐标,
                玩家战斗动作类型.普通攻击,
                单位[援军位置].记录号));

        Assert.False(
            结果.战场.单位.Single(项 => 项.记录号 == 单位[主角位置].记录号).可以行动);
        Assert.Equal(单位[主角位置].记录号, 结果.战场.动作后触发?.记录号);
        Assert.Equal(单位[主角位置].静态人物号, 结果.战场.动作后触发?.静态人物号);
    }

    [Fact]
    [Trait("类别", "真实模组")]
    public void S00战中十段会逐段扫描且同一奖励不会重复()
    {
        var 模组 = 打开真实模组包();
        if (模组 is null)
        {
            return;
        }

        var 解释器 = new 第一阶段EEX解释器(模组);
        var 战斗 = new 第一阶段战斗控制器(模组);
        var 基础状态 = 建立S00首回合状态(模组);
        var 单位 = 基础状态.战场.单位.ToArray();
        var 主角位置 = Array.FindIndex(单位, 项 => 项.静态人物号 == 0);
        var 林平之位置 = Array.FindIndex(单位, 项 => 项.静态人物号 == 3);
        单位[主角位置] = 单位[主角位置] with { 坐标 = new 坐标(0, 0) };
        单位[林平之位置] = 单位[林平之位置] with { 坐标 = new 坐标(10, 10) };
        Assert.Equal(0, 单位[主角位置].静态人物号);
        Assert.Equal(3, 单位[林平之位置].静态人物号);
        var 共同状态 = 基础状态 with
        {
            全局剧情 = 基础状态.全局剧情 with
            {
                布尔变量 = 基础状态.全局剧情.布尔变量
                    .Select((值, 位置) => 位置 == 23 ? true : 值)
                    .ToArray(),
            },
            战场 = 基础状态.战场 with
            {
                单位 = 单位,
            },
        };

        // 林平之分支临时投影为我军，只保留他一个可行动单位，使用正式玩家
        // 动作生产者产生收尾和触发快照；这里不再直接写旧动作后触发字段。
        var 林平之动作单位 = 共同状态.战场.单位
            .Select((项, 位置) => 位置 == 林平之位置
                ? 项 with
                {
                    阵营 = 战场阵营.我军,
                    在场 = true,
                    隐藏 = false,
                    可以行动 = true,
                    HP = Math.Max(1, 项.HP),
                }
                : 项 with
                {
                    在场 = false,
                    可以行动 = false,
                })
            .ToArray();
        var 地图 = 第一阶段战场地图.读取(模组, 共同状态.战场.地图号);
        var 林平之动作前 = 共同状态 with
        {
            战场 = 共同状态.战场 with
            {
                当前阵营 = 战场阵营.我军,
                阶段 = "等待玩家选择",
                单位 = 林平之动作单位,
                原版地图占用表 = 建立正式占用表(地图, 林平之动作单位),
            },
        };
        var 林平之 = 林平之动作前.战场.单位[林平之位置];
        var 林平之动作后 = 战斗.执行玩家动作(
            林平之动作前,
            new 玩家战斗动作(
                林平之.记录号,
                林平之.坐标,
                玩家战斗动作类型.待命));
        Assert.Equal(
            3,
            林平之动作后.战场.动作收尾?.动作后触发?.静态人物号);
        Assert.False(解释器.测试段条件(林平之动作后, 2, 1).成立);

        // 主角从同一基础状态正式提交原地待命，产生可保存动作收尾和触发快照。
        var 主角动作前 = 共同状态 with
        {
            战场 = 共同状态.战场 with
            {
                当前阵营 = 战场阵营.我军,
                阶段 = "等待玩家选择",
            },
        };
        var 主角 = 主角动作前.战场.单位[主角位置];
        var 主角动作后 = 战斗.执行玩家动作(
            主角动作前,
            new 玩家战斗动作(
                主角.记录号,
                主角.坐标,
                玩家战斗动作类型.待命));
        Assert.Equal(
            主角.记录号,
            主角动作后.战场.动作收尾?.动作后触发?.记录号);
        Assert.True(解释器.测试段条件(主角动作后, 2, 1).成立);
        var 派发器 = new S战场事件派发器(解释器);

        var 第一次 = 推进战场扫描到结束(派发器, 派发器.开始动作后扫描(主角动作后));

        Assert.True(第一次.状态.全局剧情.布尔变量[20]);
        Assert.Equal(
            1,
            第一次.状态.背包和金钱.物品.Single(项 => 项.物品号 == 103).数量);
        Assert.False(第一次.状态.战场.事件扫描中);
        Assert.Null(第一次.状态.战场.动作后触发);

        // 第一次扫描清掉收尾后，必须再次走正式动作入口再扫描，不能直接重启扫描。
        var 第二次动作前 = 第一次.状态 with
        {
            战场 = 第一次.状态.战场 with
            {
                单位 = 第一次.状态.战场.单位
                    .Select(项 => 项.记录号 == 主角.记录号
                        ? 项 with { 可以行动 = true }
                        : 项)
                    .ToArray(),
            },
        };
        var 第二次动作后 = 战斗.执行玩家动作(
            第二次动作前,
            new 玩家战斗动作(
                主角.记录号,
                主角.坐标,
                玩家战斗动作类型.待命));
        Assert.NotNull(第二次动作后.战场.动作收尾);
        var 第二次 = 推进战场扫描到结束(
            派发器,
            派发器.开始动作后扫描(第二次动作后));
        Assert.Equal(
            1,
            第二次.状态.背包和金钱.物品.Single(项 => 项.物品号 == 103).数量);
    }

    [Fact]
    [Trait("类别", "真实模组")]
    public void S事件段撤下最后敌人后经同一动作重扫并进入正式战利品结算()
    {
        var 模组 = 打开真实模组包();
        if (模组 is null)
        {
            return;
        }

        var 解释器 = new 第一阶段EEX解释器(模组);
        var 状态 = 新游戏状态工厂.建立(
            模组,
            Guid.Parse("82222222-2222-2222-2222-222222222222"),
            new DateTimeOffset(2026, 8, 7, 12, 0, 0, TimeSpan.Zero));
        状态 = 解释器.装入剧本(
            状态,
            new 剧本请求(剧本类别.S战场, 0),
            "合成S00战中事件重扫状态");
        var 布尔变量 = 状态.全局剧情.布尔变量.ToArray();
        foreach (var 编号 in new[] { 20, 21, 22, 23, 30, 32, 33 })
        {
            布尔变量[编号] = true;
        }
        布尔变量[0] = false;
        布尔变量[1] = false;
        布尔变量[31] = false;
        var 人物 = 状态.队伍与人物.人物.ToArray();
        人物[0] = 人物[0] with { 加入状态 = 人物加入状态.已加入 };
        var 初始主角功勋 = 人物[0].五维功勋.ToArray();
        战场单位状态[] 单位 =
        [
            建立事件重扫合成单位(0, 0, 战场阵营.我军, 0, 100),
            建立事件重扫合成单位(60, 3, 战场阵营.敌军, 2, 0),
        ];
        var (地图宽, 地图高) = 模组.取得战场地图尺寸(状态.战场.地图号);
        var 占用表 = 原版战场占用表规则.建立空表();
        foreach (var 当前单位 in 单位)
        {
            占用表 = 原版战场占用表规则.写入(
                占用表,
                地图宽,
                地图高,
                当前单位.坐标,
                当前单位.记录号,
                当前单位.原版活动类型);
        }
        状态 = 状态 with
        {
            全局剧情 = 状态.全局剧情 with { 布尔变量 = 布尔变量 },
            队伍与人物 = 状态.队伍与人物 with { 人物 = 人物 },
            剧本解释器 = 状态.剧本解释器 with
            {
                正在执行 = false,
                场景号 = 2,
                段号 = 1,
                事件路径 = [],
                栈 = [],
                等待类型 = 剧本等待类型.无,
                等待任务ID = null,
                等待数据 = null,
                本轮命令保护计数 = 0,
            },
            战场 = 状态.战场 with
            {
                进行中 = true,
                实例ID = Guid.Parse("83333333-3333-3333-3333-333333333333"),
                回合 = 1,
                当前阵营 = 战场阵营.我军,
                阶段 = "合成稳定动作完成",
                单位 = 单位,
                原版地图占用表 = 占用表,
                胜利事件已发布 = false,
                失败事件已发布 = false,
                结果 = 战斗结果.未结束,
                临时全局值 = 状态.战场.临时全局值
                    .Where(项 => 项.名称 is not ("最大回合数" or "天气类别"))
                    .Append(new 命名整数状态("天气类别", 0))
                    .Append(new 命名整数状态("最大回合数", 20))
                    .Append(new 命名整数状态("敌方主将人物号", 3))
                    .Append(new 命名整数状态(
                        原版战斗胜负事件规则.敌方特殊目标有效状态名,
                        1))
                    .Append(new 命名整数状态("我方主将人物号", 0))
                    .Append(new 命名整数状态(
                        原版战斗胜负事件规则.我方特殊目标有效状态名,
                        1))
                    .ToArray(),
            },
        };
        var 战前金钱 = 状态.背包和金钱.金钱;
        var 已加入等级 = 状态.队伍与人物.人物
            .Where(项 => 项.静态人物号 < 127 && 项.加入状态 == 人物加入状态.已加入)
            .Select(项 => 项.等级)
            .ToArray();
        var 平均等级 = 已加入等级.Length == 0
            ? 1
            : Math.Max(1, 已加入等级.Sum() / 已加入等级.Length);
        var 战利品金钱 = 500 + 700 + 100 * 平均等级;
        var 战前物品 = 状态.背包和金钱.物品
            .ToDictionary(项 => 项.物品号, 项 => 项.数量);

        var 战斗 = new 第一阶段战斗控制器(模组);
        var 主角 = 状态.战场.单位.Single(项 => 项.记录号 == 0);
        状态 = 战斗.执行玩家动作(
            状态,
            new 玩家战斗动作(
                主角.记录号,
                主角.坐标,
                玩家战斗动作类型.待命));
        Assert.Equal(
            战场动作收尾入口.玩家动作完成,
            状态.战场.动作收尾?.入口);

        var 派发器 = new S战场事件派发器(解释器);
        var 结果 = 派发器.开始动作后扫描(状态);
        for (var i = 0; i < 100 && 结果.等待?.指令号 != 0x53; i += 1)
        {
            var 等待 = 结果.等待
                ?? throw new Xunit.Sdk.XunitException("S00段6没有执行到0x53撤退等待。");
            结果 = 派发器.继续(结果.状态, 建立战场扫描测试输入(等待));
        }

        Assert.Equal(0x53, 结果.等待?.指令号);
        Assert.False(结果.状态.战场.胜利事件已发布);
        Assert.Equal(战斗结果.未结束, 结果.状态.战场.结果);
        Assert.Equal(2, 结果.状态.战场.事件扫描下一段);

        结果 = 派发器.继续(
            结果.状态,
            建立战场扫描测试输入(结果.等待!));

        Assert.NotNull(结果.等待);
        Assert.NotEqual(0x53, 结果.等待!.指令号);
        Assert.False(结果.状态.战场.胜利事件已发布);
        Assert.Equal(战斗结果.未结束, 结果.状态.战场.结果);
        Assert.Equal(2, 结果.状态.战场.事件扫描下一段);

        for (var i = 0;
             i < 100
             && 结果.类型 == 剧本推进结果类型.等待
             && !结果.状态.战场.胜利事件已发布;
             i += 1)
        {
            结果 = 派发器.继续(
                结果.状态,
                建立战场扫描测试输入(结果.等待!));
        }

        Assert.True(结果.状态.战场.胜利事件已发布);
        Assert.Equal(战斗结果.胜利, 结果.状态.战场.结果);
        Assert.True(结果.状态.战场.事件扫描下一段 >= 3);

        for (var i = 0;
             i < 400
             && 结果.类型 == 剧本推进结果类型.等待
             && 初始主角功勋.SequenceEqual(结果.状态.队伍与人物.人物[0].五维功勋);
             i += 1)
        {
            结果 = 派发器.继续(
                结果.状态,
                建立战场扫描测试输入(结果.等待!));
        }

        Assert.Equal(剧本推进结果类型.等待, 结果.类型);
        var 已结算功勋 = 结果.状态.队伍与人物.人物[0].五维功勋;
        var 期望功勋 = 初始主角功勋
            .Select(值 => unchecked((int)(ushort)(值 + 76)))
            .ToArray();
        Assert.True(
            期望功勋.SequenceEqual(已结算功勋),
            $"实际={string.Join(',', 已结算功勋)};"
            + $"加入={结果.状态.队伍与人物.人物[0].加入状态};"
            + $"单位={string.Join('|', 结果.状态.战场.单位.Select(项 => $"{项.记录号}/{项.静态人物号}/A{项.原版活动类型}"))};"
            + $"全局={string.Join('|', 结果.状态.战场.临时全局值.Select(项 => $"{项.名称}={项.值}"))}");
        for (var i = 0;
             i < 400
             && !(结果.类型 == 剧本推进结果类型.等待
                 && 结果.等待?.类型 == 剧本等待类型.文字
                 && 结果.等待.用途 == "战利品");
             i += 1)
        {
            var 等待 = 结果.等待
                ?? throw new Xunit.Sdk.XunitException("S00正式终局没有到达战利品提示。");
            结果 = 派发器.继续(
                结果.状态,
                建立战场扫描测试输入(等待));
        }

        Assert.Equal(剧本推进结果类型.等待, 结果.类型);
        Assert.Equal(剧本等待类型.文字, 结果.等待?.类型);
        Assert.Equal("战利品", 结果.等待?.用途);
        Assert.Contains("作战结束", 结果.等待?.文字, StringComparison.Ordinal);
        Assert.Contains($"酬金　{战利品金钱}", 结果.等待?.文字, StringComparison.Ordinal);
        Assert.Contains("六阳正气丹 × 1", 结果.等待?.文字, StringComparison.Ordinal);
        Assert.Contains("玉灵散 × 1", 结果.等待?.文字, StringComparison.Ordinal);
        var 战后等待回读 = 存档回归工具.写出销毁并读回(
            结果.状态,
            模组,
            "合成胜利战利品提示等待");
        var 直接结果 = 推进战场扫描(派发器, 结果);
        var 回读结果 = 推进战场扫描(
            派发器,
            结果 with { 状态 = 战后等待回读 });
        Assert.True(游戏状态比较器.比较(直接结果.状态, 回读结果.状态).完全一致);
        Assert.Equal(已结算功勋, 直接结果.状态.队伍与人物.人物[0].五维功勋);
        结果 = 直接结果;

        Assert.Equal(剧本推进结果类型.请求切换剧本, 结果.类型);
        Assert.True(结果.状态.全局剧情.布尔变量[31]);
        Assert.True(结果.状态.全局剧情.布尔变量[0]);
        Assert.False(结果.状态.战场.进行中);
        Assert.Equal(战前金钱 + 战利品金钱, 结果.状态.背包和金钱.金钱);
        Assert.Contains(
            结果.状态.背包和金钱.物品,
            项 => 项.物品号 == 90
                && 项.数量 == 战前物品.GetValueOrDefault(90) + 1);
        Assert.Contains(
            结果.状态.背包和金钱.物品,
            项 => 项.物品号 == 88
                && 项.数量 == 战前物品.GetValueOrDefault(88) + 1);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    [InlineData(2)]
    [Trait("类别", "真实模组")]
    public void G10林平之相邻决斗三种结果分别执行自己的处置(int 结果码)
    {
        var 模组 = 打开真实模组包();
        if (模组 is null)
        {
            return;
        }

        var 解释器 = new 第一阶段EEX解释器(模组);
        var 战斗 = new 第一阶段战斗控制器(模组);
        var 状态 = 建立S00首回合状态(模组);
        var 单位 = 状态.战场.单位.ToArray();
        var 主角位置 = Array.FindIndex(单位, 项 => 项.静态人物号 == 0);
        var 林平之位置 = Array.FindIndex(单位, 项 => 项.静态人物号 == 3);
        单位[主角位置] = 单位[主角位置] with
        {
            坐标 = new 坐标(7, 4),
            HP = 500,
        };
        单位[林平之位置] = 单位[林平之位置] with { 坐标 = new 坐标(7, 3) };
        状态 = 状态 with
        {
            全局剧情 = 状态.全局剧情 with
            {
                // 避免“首次击破敌人”在人工分支夹具中抢先触发。
                布尔变量 = 状态.全局剧情.布尔变量
                    .Select((值, 位置) => 位置 == 23 ? true : 值)
                    .ToArray(),
            },
            战场 = 状态.战场 with { 单位 = 单位 },
        };
        var 派发器 = new S战场事件派发器(解释器);
        var 推进 = 派发器.开始动作后扫描(状态);
        for (var i = 0; i < 100
            && !(推进.等待?.类型 == 剧本等待类型.单挑
                && 推进.状态.单挑.实例ID is not null); i += 1)
        {
            var 等待 = 推进.等待
                ?? throw new Xunit.Sdk.XunitException("相邻决斗没有进入等待。");
            推进 = 派发器.继续(
                推进.状态,
                等待.类型 switch
                {
                    剧本等待类型.延时 => new 剧本输入(
                        等待.任务ID,
                        经过兼容时间格: long.MaxValue),
                    剧本等待类型.文字 => new 剧本输入(等待.任务ID, 已确认: true),
                    _ => new 剧本输入(等待.任务ID, 外部任务已完成: true),
                });
        }

        Assert.Equal(剧本等待类型.单挑, 推进.等待?.类型);
        推进 = 推进 with
        {
            状态 = 推进.状态 with
            {
                单挑 = 推进.状态.单挑 with { 结果码 = 结果码 },
            },
        };
        推进 = 派发器.继续(
            推进.状态,
            new 剧本输入(推进.等待!.任务ID, 外部任务已完成: true));
        推进 = 推进战场扫描允许单挑表现(派发器, 推进);

        Assert.True(推进.状态.全局剧情.布尔变量[30]);
        var 主角 = 推进.状态.战场.单位.Single(项 => 项.静态人物号 == 0);
        var 林平之 = 推进.状态.战场.单位.Single(项 => 项.静态人物号 == 3);
        if (结果码 == 0)
        {
            Assert.False(主角.在场);
            Assert.True(林平之.在场);
        }
        else if (结果码 == 1)
        {
            Assert.True(主角.在场);
            Assert.False(林平之.在场);
            Assert.True(推进.状态.全局剧情.布尔变量[31]);
            Assert.Contains(
                推进.状态.背包和金钱.物品,
                项 => 项.物品号 == 87 && 项.数量 >= 1);
        }
        else
        {
            Assert.True(主角.在场);
            Assert.True(林平之.在场);
            Assert.Equal(400, 主角.HP);
            Assert.Equal(33, 林平之.HP);
        }
    }

    [Fact]
    [Trait("类别", "真实模组")]
    public void S00失败结算只走失败段并清理战场()
    {
        var 模组 = 打开真实模组包();
        if (模组 is null)
        {
            return;
        }

        var 解释器 = new 第一阶段EEX解释器(模组);
        var 战斗 = new 第一阶段战斗控制器(模组);
        var 状态 = 建立S00首回合状态(模组);
        状态 = 状态 with
        {
            战场 = 状态.战场 with
            {
                结果 = 战斗结果.失败,
                单位 = 状态.战场.单位
                    .Select(项 => 项.静态人物号 == 0
                        ? 项 with { 在场 = false, HP = 0, 可以行动 = false }
                        : 项)
                    .ToArray(),
            },
        };
        var 派发器 = new S战场事件派发器(解释器);

        var 结果 = 推进战场扫描到结束(
            派发器,
            派发器.开始动作后扫描(状态));

        Assert.True(结果.状态.全局剧情.布尔变量[1]);
        Assert.True(结果.状态.错误与诊断.可以继续运行);
        Assert.False(结果.状态.全局剧情.布尔变量[23]);
        Assert.False(结果.状态.战场.进行中);
        Assert.Empty(结果.状态.战场.单位);
        Assert.Null(结果.状态.全局剧情.下一剧本);
    }

    [Fact]
    [Trait("类别", "真实模组")]
    public void 首战五类恢复点读回后与不中断路线一致()
    {
        var 模组 = 打开真实模组包();
        if (模组 is null)
        {
            return;
        }

        var 解释器 = new 第一阶段EEX解释器(模组);
        var 战斗 = new 第一阶段战斗控制器(模组);
        var 派发器 = new S战场事件派发器(解释器);
        var 首次可操作 = 建立S00首回合状态(模组);
        var 首次可操作回读 = 存档回归工具.写出销毁并读回(
            首次可操作,
            模组,
            "第一战首次可操作");

        var 直接行动前 = 首次可操作;
        var 回读行动前 = 首次可操作回读;
        var 我方顺序 = 首次可操作.战场.单位
            .Where(项 => 项.在场 && 项.阵营 == 战场阵营.我军)
            .OrderBy(项 => 项.记录号)
            .ToArray();
        for (var i = 0; i < 我方顺序.Length; i += 1)
        {
            var 我方 = 我方顺序[i];
            var 动作 = new 玩家战斗动作(
                我方.记录号,
                我方.坐标,
                玩家战斗动作类型.待命);
            直接行动前 = 战斗.执行玩家动作(直接行动前, 动作);
            回读行动前 = 战斗.执行玩家动作(回读行动前, 动作);
            if (i == 0)
            {
                回读行动前 = 存档回归工具.写出销毁并读回(
                    直接行动前,
                    模组,
                    "下一名玩家行动前");
            }

            直接行动前 = 推进动作后事件(派发器, 直接行动前);
            回读行动前 = 推进动作后事件(派发器, 回读行动前);
        }

        Assert.True(游戏状态比较器.比较(直接行动前, 回读行动前).完全一致);
        Assert.Equal(战场阵营.友军, 直接行动前.战场.当前阵营);
        Assert.Equal((byte)1, 直接行动前.战场.原版回合阶段);
        Assert.Equal(
            战场总循环继续点.Phase1阶段S,
            直接行动前.战场.总循环继续点);
        Assert.False(直接行动前.战场.敌方行动调度.已生成);
        Assert.Equal("等待phase1阶段S", 直接行动前.战场.阶段);
        var Phase1阶段S回读 = 存档回归工具.写出销毁并读回(
            直接行动前,
            模组,
            "最后一名我军动作后Phase1阶段S");
        Assert.True(
            游戏状态比较器.比较(直接行动前, Phase1阶段S回读).完全一致);
        Assert.Throws<InvalidOperationException>(
            () => 战斗.执行下一名敌方行动(Phase1阶段S回读));

        var 协调器 = new 第一阶段战场回合协调器(解释器);
        var 协调结果 = 协调器.推进(Phase1阶段S回读);
        游戏状态? 第一名Phase2敌人动作后 = null;
        for (var i = 0; i < 768; i += 1)
        {
            if (协调结果.类型 == 剧本推进结果类型.等待)
            {
                if (协调结果.等待?.类型 == 剧本等待类型.单挑
                    && 协调结果.状态.单挑.结果码 is null)
                {
                    var 单挑状态 = 协调结果.状态;
                    foreach (var 选择 in new[] { 0, 0, 0, 2, 0, 1 })
                    {
                        单挑状态 = 第一阶段单挑系统.提交选择(单挑状态, 选择);
                        if (单挑状态.单挑.结果码 is not null)
                        {
                            break;
                        }
                    }

                    协调结果 = 协调结果 with { 状态 = 单挑状态 };
                    continue;
                }

                协调结果 = 协调器.推进(
                    协调结果.状态,
                    建立战场扫描测试输入(协调结果.等待!));
                continue;
            }

            var 协调状态 = 协调结果.状态;
            if (协调状态.战场.动作收尾 is
                {
                    入口: 战场动作收尾入口.敌方普通动作,
                    自动区索引: int 自动区索引,
                }
                && 自动区索引 == 原版自动记录区规则.敌军自动区索引)
            {
                第一名Phase2敌人动作后 = 协调状态;
                break;
            }

            if (协调状态.战场.动作收尾 is not null)
            {
                协调状态 = 推进动作后事件(派发器, 协调状态);
                协调状态 = 战斗表现模式规则.消费表现队列(
                    协调状态,
                    战斗表现模式.快速);
            }

            协调结果 = 协调器.推进(协调状态);
        }

        Assert.NotNull(第一名Phase2敌人动作后);
        Assert.Equal(战场阵营.敌军, 第一名Phase2敌人动作后!.战场.当前阵营);
        Assert.Equal((byte)2, 第一名Phase2敌人动作后.战场.原版回合阶段);
        Assert.Equal(
            战场总循环继续点.Phase2自动调度,
            第一名Phase2敌人动作后.战场.总循环继续点);
        Assert.True(第一名Phase2敌人动作后.战场.敌方行动调度.已生成);
        var 第一名敌人以后 = 战斗表现模式规则.消费表现队列(
            推进动作后事件(派发器, 第一名Phase2敌人动作后),
            战斗表现模式.快速);
        Assert.Null(第一名敌人以后.战场.动作收尾);
        var 敌方间回读 = 存档回归工具.写出销毁并读回(
            第一名敌人以后,
            模组,
            "两名敌方人物行动之间");
        Assert.True(游戏状态比较器.比较(第一名敌人以后, 敌方间回读).完全一致);
        var 直接下一敌人 = new 第一阶段战场回合协调器(
            new 第一阶段EEX解释器(模组)).推进(第一名敌人以后);
        var 回读下一敌人 = new 第一阶段战场回合协调器(
            new 第一阶段EEX解释器(模组)).推进(敌方间回读);
        Assert.Equal(直接下一敌人.类型, 回读下一敌人.类型);
        Assert.Equal(直接下一敌人.等待, 回读下一敌人.等待);
        Assert.True(
            游戏状态比较器.比较(直接下一敌人.状态, 回读下一敌人.状态).完全一致);

        var 失败触发者 = 首次可操作.战场.单位.First(
            项 => 项.在场
                && 项.阵营 == 战场阵营.我军
                && 项.可以行动);
        var 冲突失败动作后 = 战斗.执行玩家动作(
            首次可操作,
            new 玩家战斗动作(
                失败触发者.记录号,
                失败触发者.坐标,
                玩家战斗动作类型.待命));
        var 冲突失败状态 = 冲突失败动作后 with
        {
            战场 = 冲突失败动作后.战场 with
            {
                结果 = 战斗结果.失败,
                单位 = 冲突失败动作后.战场.单位
                    .Select((项, 位置) =>
                        项.静态人物号 == 0
                            || 项.阵营 == 战场阵营.敌军 && 位置 % 2 == 0
                                ? 项 with { 在场 = false, HP = 0, 可以行动 = false }
                                : 项)
                    .ToArray(),
            },
        };
        var 战中天气类别 = 冲突失败状态.战场.临时全局值
            .Where(项 => 项.名称 == "天气类别")
            .ToArray();
        Assert.NotEqual(0, 冲突失败状态.战场.天气);
        Assert.Single(战中天气类别);
        var 非清战场收尾 = 战场动作收尾器.清理(冲突失败状态, 清理战场: false);
        Assert.Equal(冲突失败状态.战场.天气, 非清战场收尾.战场.天气);
        Assert.Equal(
            冲突失败状态.战场.天气序列位置,
            非清战场收尾.战场.天气序列位置);
        Assert.Equal(
            冲突失败状态.战场.原版回合阶段,
            非清战场收尾.战场.原版回合阶段);
        Assert.Equal(
            模组包Json.序列化(战中天气类别),
            模组包Json.序列化(非清战场收尾.战场.临时全局值
                .Where(项 => 项.名称 == "天气类别")
                .ToArray()));
        var 事件等待 = 派发器.开始动作后扫描(冲突失败状态);
        Assert.Equal(剧本推进结果类型.等待, 事件等待.类型);
        var 事件等待回读 = 存档回归工具.写出销毁并读回(
            事件等待.状态,
            模组,
            "战中失败事件文字等待");
        var 输入 = new 剧本输入(事件等待.等待!.任务ID, 已确认: true);
        var 直接事件继续 = 派发器.继续(事件等待.状态, 输入);
        var 回读事件继续 = 派发器.继续(事件等待回读, 输入);
        Assert.True(
            游戏状态比较器.比较(直接事件继续.状态, 回读事件继续.状态).完全一致);

        游戏状态 推进失败终局到稳定位置(游戏状态 起点)
        {
            var 终局派发器 = new S战场事件派发器(
                new 第一阶段EEX解释器(模组));
            var 终局协调器 = new 第一阶段战场回合协调器(
                new 第一阶段EEX解释器(模组));
            var 终局结果 = 终局协调器.推进(起点);
            for (var i = 0; i < 256; i += 1)
            {
                if (!终局结果.状态.战场.进行中)
                {
                    return 终局结果.状态;
                }

                if (终局结果.状态.战场.雷具表现事件.Count > 0
                    || 终局结果.状态.战场.表现事件.Count > 0
                    || 终局结果.状态.战场.离场表现屏障 is not null)
                {
                    var 表现步骤 = 战斗表现屏障接口.明确快跳一步(
                        终局派发器,
                        终局结果.状态);
                    终局结果 = 表现步骤.剧本结果
                        ?? new 剧本推进结果(
                            表现步骤.可保存规则状态,
                            剧本推进结果类型.场景结束,
                            null,
                            []);
                    continue;
                }

                终局结果 = 终局结果.类型 == 剧本推进结果类型.等待
                    ? 终局协调器.推进(
                        终局结果.状态,
                        建立战场扫描测试输入(终局结果.等待!))
                    : 终局协调器.推进(终局结果.状态);
            }

            throw new Xunit.Sdk.XunitException(
                "失败终局没有在256次正式协调推进内到达稳定位置："
                + $"类型={终局结果.类型}，等待={终局结果.等待?.类型}，"
                + $"战斗结果={终局结果.状态.战场.结果}，"
                + $"动作尾={终局结果.状态.战场.动作收尾?.阶段}，"
                + $"阶段S={终局结果.状态.战场.战场回合阶段S?.阶段}，"
                + $"继续点={终局结果.状态.战场.总循环继续点}，"
                + $"阶段={终局结果.状态.战场.阶段}。");
        }

        var 战后稳定 = 推进失败终局到稳定位置(直接事件继续.状态);
        var 战后稳定直线回读分支 = 推进失败终局到稳定位置(回读事件继续.状态);
        Assert.False(战后稳定.战场.进行中);
        Assert.Equal(0, 战后稳定.战场.天气);
        Assert.Equal(0, 战后稳定.战场.天气序列位置);
        Assert.DoesNotContain(
            战后稳定.战场.临时全局值,
            项 => 项.名称 == "天气类别");
        Assert.Equal((byte)0, 战后稳定.战场.原版回合阶段);
        Assert.True(
            游戏状态比较器.比较(战后稳定, 战后稳定直线回读分支).完全一致);
        var 战后稳定回读 = 存档回归工具.写出销毁并读回(
            战后稳定,
            模组,
            "失败战后稳定位置");
        Assert.True(游戏状态比较器.比较(战后稳定, 战后稳定回读).完全一致);
    }

    [Fact]
    [Trait("类别", "真实模组")]
    public void 战斗交换会真正互换同槽装备并只消耗发动者行动()
    {
        var 模组 = 打开真实模组包()!;
        var 控制器 = new 第一阶段战斗控制器(模组);
        var 状态 = 建立S00首回合状态(模组);
        var 单位 = 状态.战场.单位.ToList();
        var 主角位置 = 单位.FindIndex(项 => 项.静态人物号 == 0);
        单位.Add(单位[主角位置] with
        {
            记录号 = 单位.Max(项 => 项.记录号) + 1,
            静态人物号 = 12,
            职业号 = 模组.DATA.人物[12].职业号,
            坐标 = new 坐标(单位[主角位置].坐标.X + 1, 单位[主角位置].坐标.Y),
        });
        var 令狐冲位置 = 单位.Count - 1;
        var 共同装备组 = 模组.物品
            .Where(物品 => 当前版本装备与商店规则.取得装备槽位(物品) is not null
                && 当前版本装备与商店规则.可以装备(
                    模组.DATA.职业详细[单位[主角位置].职业号],
                    物品)
                && 当前版本装备与商店规则.可以装备(
                    模组.DATA.职业详细[单位[令狐冲位置].职业号],
                    物品))
            .GroupBy(物品 => 当前版本装备与商店规则.取得装备槽位(物品)!.Value)
            .FirstOrDefault(组 => 组.Count() >= 2);
        Assert.NotNull(共同装备组);
        var 共同装备 = 共同装备组
            .Take(2)
            .ToArray();
        var 槽位 = 当前版本装备与商店规则.取得装备槽位(共同装备[0])!.Value;
        单位[主角位置] = 写入战场装备(
            单位[主角位置], 槽位, 共同装备[0].物品号, 2, 17);
        单位[令狐冲位置] = 写入战场装备(
            单位[令狐冲位置], 槽位, 共同装备[1].物品号, 4, 33);
        状态 = 状态 with { 战场 = 状态.战场 with { 单位 = 单位.ToArray() } };

        状态 = 控制器.执行玩家动作(
            状态,
            new 玩家战斗动作(
                单位[主角位置].记录号,
                单位[主角位置].坐标,
                玩家战斗动作类型.交换,
                单位[令狐冲位置].记录号,
                装备槽号: (int)槽位));

        var 主角 = 状态.战场.单位.Single(项 => 项.静态人物号 == 0);
        var 令狐冲 = 状态.战场.单位.Single(项 => 项.静态人物号 == 12);
        Assert.Equal(共同装备[1].物品号, 读取战场装备(主角, 槽位));
        Assert.Equal(共同装备[0].物品号, 读取战场装备(令狐冲, 槽位));
        Assert.Equal((4, 33), 读取战场装备成长(主角, 槽位));
        Assert.Equal((2, 17), 读取战场装备成长(令狐冲, 槽位));
        Assert.False(主角.可以行动);
        Assert.True(令狐冲.可以行动);
        Assert.Equal(
            读取战场装备(主角, 槽位),
            读取人物装备(状态.队伍与人物.人物[0], 槽位));
        Assert.Equal(
            (4, 33),
            读取人物装备成长(状态.队伍与人物.人物[0], 槽位));
    }

    [Fact]
    [Trait("类别", "真实模组")]
    public void 战斗交换菜单和目标保留原版各自的门槛()
    {
        var 模组 = 打开真实模组包()!;
        var 控制器 = new 第一阶段战斗控制器(模组);
        var 装备 = 模组.物品.First(项 =>
            当前版本装备与商店规则.取得装备槽位(项) is not null
            && 当前版本装备与商店规则.可以装备(模组.DATA.职业详细[0], 项));
        var 槽位 = 当前版本装备与商店规则.取得装备槽位(装备)!.Value;
        var 槽号 = (int)槽位;
        var 行动者 = 写入战场装备(
            建立SP测试单位(战场阵营.我军) with
            {
                记录号 = 0,
                坐标 = new 坐标(10, 10),
                原版活动类型 = 2,
                原版阵营分类 = 0,
            },
            槽位,
            装备.物品号,
            1,
            0);
        var 目标 = 行动者 with
        {
            记录号 = 114,
            静态人物号 = 行动者.静态人物号 + 1,
            坐标 = new 坐标(行动者.坐标.X + 1, 行动者.坐标.Y),
            原版活动类型 = 2,
            原版阵营分类 = 0,
            装备交换禁止值 = 0,
        };
        var 两人 = new[] { 行动者, 目标 };

        Assert.True(第一阶段战斗控制器.可以显示装备交换命令(两人, 行动者));
        Assert.False(第一阶段战斗控制器.可以显示装备交换命令(两人, 行动者 with { 原版阵营分类 = 1 }));
        Assert.False(第一阶段战斗控制器.可以显示装备交换命令(两人, 行动者 with { 装备交换禁止值 = 1 }));
        Assert.False(第一阶段战斗控制器.可以显示装备交换命令([行动者], 行动者));
        Assert.True(第一阶段战斗控制器.可以显示装备交换命令([行动者, 目标 with { 原版阵营分类 = 6 }], 行动者));

        Assert.True(控制器.可以选择装备交换目标(行动者, 目标, 槽号));
        Assert.True(控制器.可以选择装备交换目标(行动者 with { 装备交换禁止值 = 1 }, 目标, 槽号));
        Assert.False(控制器.可以选择装备交换目标(行动者, 目标 with { 坐标 = new 坐标(行动者.坐标.X + 2, 行动者.坐标.Y) }, 槽号));
        Assert.False(控制器.可以选择装备交换目标(行动者, 目标 with { 原版活动类型 = 0 }, 槽号));
        Assert.False(控制器.可以选择装备交换目标(行动者, 目标 with { 原版阵营分类 = 1 }, 槽号));
        Assert.False(控制器.可以选择装备交换目标(行动者, 目标 with { 装备交换禁止值 = 1 }, 槽号));
        Assert.False(控制器.可以选择装备交换目标(行动者, 目标 with { 静态人物号 = 行动者.静态人物号 }, 槽号));
    }

    [Fact]
    [Trait("类别", "真实模组")]
    public void 主动围攻会让发动者和邻近参加者依次攻击并消耗行动()
    {
        var 模组 = 打开真实模组包()!;
        var 控制器 = new 第一阶段战斗控制器(模组);
        var 状态 = 建立S00首回合状态(模组);
        var 单位 = 状态.战场.单位.ToList();
        var 主角位置 = 单位.FindIndex(项 => 项.静态人物号 == 0);
        var 令狐冲记录号 = Enumerable.Range(0, 35)
            .First(记录号 => 单位.All(项 => 项.记录号 != 记录号));
        单位.Add(单位[主角位置] with
        {
            记录号 = 令狐冲记录号,
            静态人物号 = 12,
            职业号 = 模组.DATA.人物[12].职业号,
            坐标 = new 坐标(11, 9),
        });
        var 令狐冲位置 = 单位.Count - 1;
        var 敌人位置 = 单位.FindIndex(项 => 战场阵营关系.属于敌方(项.阵营));
        单位[主角位置] = 单位[主角位置] with
        {
            坐标 = new 坐标(10, 10),
            武器号 = 35,
            武器等级 = 7,
        };
        单位[令狐冲位置] = 单位[令狐冲位置] with { 坐标 = new 坐标(11, 9) };
        单位[敌人位置] = 单位[敌人位置] with { 坐标 = new 坐标(11, 10), HP = 600 };
        for (var i = 0; i < 单位.Count; i += 1)
        {
            if (i != 主角位置 && i != 令狐冲位置 && i != 敌人位置)
            {
                单位[i] = 单位[i] with { 在场 = false };
            }
        }

        var 地图 = 第一阶段战场地图.读取(模组, 状态.战场.地图号);
        状态 = 状态 with
        {
            队伍与人物 = 状态.队伍与人物 with
            {
                人物 = 状态.队伍与人物.人物
                    .Select(项 => 项.静态人物号 == 12 ? 项 with { SP = 0 } : 项)
                    .ToArray(),
            },
            战场 = 状态.战场 with
            {
                单位 = 单位.ToArray(),
                原版地图占用表 = 建立正式占用表(
                    地图,
                    单位.Where(项 => 项.参与战场).ToArray()),
            },
            随机数 = 状态.随机数 with
            {
                当前回合概率表 = Enumerable.Repeat(99, 200).ToArray(),
            },
        };
        var 围攻预检 = 控制器.取得围攻参加者(
            状态,
            状态.战场.单位,
            单位[主角位置],
            单位[敌人位置],
            100);
        Assert.Contains(围攻预检, 项 => 项.记录号 == 单位[令狐冲位置].记录号);
        状态 = 控制器.执行玩家动作(
            状态,
            new 玩家战斗动作(
                单位[主角位置].记录号,
                单位[主角位置].坐标,
                玩家战斗动作类型.围攻,
                单位[敌人位置].记录号));

        var 主角 = 状态.战场.单位.Single(项 => 项.静态人物号 == 0);
        var 令狐冲 = 状态.战场.单位.Single(项 => 项.静态人物号 == 12);
        var 敌人 = 状态.战场.单位.Single(项 => 项.记录号 == 单位[敌人位置].记录号);
        Assert.False(主角.可以行动);
        Assert.False(令狐冲.可以行动);
        Assert.True(敌人.累计受击次数 >= 2);
        var 发动者首击 = 状态.战场.表现事件.First(项 =>
            项.攻击者.记录号 == 主角.记录号
            && 项.类别 == 普通攻击表现类别.主动攻击);
        Assert.Equal(32, 发动者首击.HP伤害);
    }

    [Fact]
    [Trait("类别", "真实模组")]
    public void 赵敏即使已经行动也会在普通攻击后发动同仇敌忾()
    {
        var 模组 = 打开真实模组包()!;
        var 控制器 = new 第一阶段战斗控制器(模组);
        var 状态 = 建立S00首回合状态(模组);
        var 单位 = 状态.战场.单位.ToList();
        var 主角位置 = 单位.FindIndex(项 => 项.静态人物号 == 0);
        var 敌人位置 = 单位.FindIndex(项 => 战场阵营关系.属于敌方(项.阵营));
        单位.Add(单位[主角位置] with
        {
            记录号 = 1,
            静态人物号 = 36,
            职业号 = 模组.DATA.人物[36].职业号,
            坐标 = new 坐标(11, 9),
            可以行动 = false,
        });
        var 赵敏位置 = 单位.Count - 1;
        单位[主角位置] = 单位[主角位置] with { 坐标 = new 坐标(10, 10) };
        单位[敌人位置] = 单位[敌人位置] with { 坐标 = new 坐标(11, 10), HP = 600 };
        for (var i = 0; i < 单位.Count; i += 1)
        {
            if (i != 主角位置 && i != 赵敏位置 && i != 敌人位置)
            {
                单位[i] = 单位[i] with { 在场 = false };
            }
        }

        状态 = 状态 with { 战场 = 状态.战场 with { 单位 = 单位.ToArray() } };
        状态 = 控制器.执行玩家动作(
            状态,
            new 玩家战斗动作(
                单位[主角位置].记录号,
                单位[主角位置].坐标,
                玩家战斗动作类型.普通攻击,
                单位[敌人位置].记录号));

        var 赵敏 = 状态.战场.单位.Single(项 => 项.静态人物号 == 36);
        var 敌人 = 状态.战场.单位.Single(项 => 项.记录号 == 单位[敌人位置].记录号);
        Assert.False(赵敏.可以行动);
        Assert.True(敌人.累计受击次数 >= 2);
    }

    [Fact]
    [Trait("类别", "真实模组")]
    public void 主角满一百SP能从菜单发动游龙掌并只扣一百SP()
    {
        var 模组 = 打开真实模组包()!;
        var 控制器 = new 第一阶段战斗控制器(模组);
        var 状态 = 建立S00首回合状态(模组);
        var 单位 = 状态.战场.单位.ToArray();
        var 主角位置 = Array.FindIndex(单位, 项 => 项.静态人物号 == 0);
        var 敌人位置 = Array.FindIndex(单位, 项 => 战场阵营关系.属于敌方(项.阵营));
        单位[主角位置] = 单位[主角位置] with { 坐标 = new 坐标(10, 10), SP = 120 };
        单位[敌人位置] = 单位[敌人位置] with { 坐标 = new 坐标(11, 10), HP = 600 };
        var SP同步 = 人物共享SP规则.写入(
            状态.队伍与人物,
            单位,
            单位[主角位置].静态人物号,
            120);
        单位 = SP同步.单位.ToArray();
        var 地图 = 第一阶段战场地图.读取(模组, 状态.战场.地图号);
        状态 = 状态 with
        {
            队伍与人物 = SP同步.队伍与人物,
            战场 = 状态.战场 with
            {
                单位 = 单位,
                原版地图占用表 = 建立正式占用表(地图, 单位.Where(项 => 项.参与战场).ToArray()),
            },
            界面与输入 = 状态.界面与输入 with { 战场光标 = 单位[主角位置].坐标 },
        };
        状态 = 控制器.确认(状态);
        状态 = 控制器.确认(状态);

        Assert.Contains(23, 控制器.取得当前行动者人物绝技(状态));
        状态 = 控制器.选择待执行动作(状态, 玩家战斗动作类型.绝技, 23);
        Assert.Contains(单位[敌人位置].坐标, 控制器.取得当前可选目标格(状态));
        状态 = 控制器.执行玩家动作(
            状态,
            new 玩家战斗动作(
                单位[主角位置].记录号,
                单位[主角位置].坐标,
                玩家战斗动作类型.绝技,
                单位[敌人位置].记录号,
                绝技号: 23));

        var 主角 = 状态.战场.单位.Single(项 => 项.静态人物号 == 0);
        Assert.Equal(20, 主角.SP);
        Assert.False(主角.可以行动);
        Assert.Equal(
            120,
            状态.战场.表现事件.Last(项 => 项.绝技号 == 23).攻击者结算后!.SP);
    }

    [Fact]
    [Trait("类别", "真实模组")]
    public void 游龙掌按原生格序稳定前置可击倒目标并分别开新交锋()
    {
        var 模组 = 打开真实模组包()!;
        var 控制器 = new 第一阶段战斗控制器(模组);
        var (状态, 行动者, 主目标) = 建立人物绝技测试状态(模组, 控制器, 0);
        var 单位 = 状态.战场.单位.ToArray();
        var 行动位置 = Array.FindIndex(单位, 项 => 项.记录号 == 行动者.记录号);
        var 主目标位置 = Array.FindIndex(单位, 项 => 项.记录号 == 主目标.记录号);
        var 追加敌人位置 = 单位
            .Select((项, 位置) => (项, 位置))
            .Where(项 => 项.位置 != 主目标位置 && 战场阵营关系.属于敌方(项.项.阵营))
            .Take(3)
            .Select(项 => 项.位置)
            .ToArray();
        var 备用我方位置 = 单位
            .Select((项, 位置) => (项, 位置))
            .First(项 => 项.位置 != 行动位置 && 项.项.阵营 == 战场阵营.我军)
            .位置;

        单位[行动位置] = 单位[行动位置] with
        {
            坐标 = new 坐标(10, 10),
            武器号 = -1,
            防具号 = -1,
            辅助号 = -1,
        };
        单位[主目标位置] = 单位[主目标位置] with { 在场 = true, HP = 5000, 坐标 = new 坐标(11, 10) };
        单位[追加敌人位置[0]] = 单位[追加敌人位置[0]] with { 在场 = true, HP = 5000, 坐标 = new 坐标(10, 9) };
        单位[追加敌人位置[1]] = 单位[追加敌人位置[1]] with { 在场 = true, HP = 1, 坐标 = new 坐标(10, 11) };
        单位[追加敌人位置[2]] = 单位[追加敌人位置[2]] with { 在场 = true, HP = 5000, 坐标 = new 坐标(9, 10) };
        单位[备用我方位置] = 单位[备用我方位置] with
        {
            在场 = true,
            可以行动 = true,
            HP = 500,
            坐标 = new 坐标(5, 5),
        };
        var 地图 = 第一阶段战场地图.读取(模组, 状态.战场.地图号);
        Assert.Equal(1, new 第一阶段敌方行动选择(模组, 地图).取得普通攻击范围模板号(单位[行动位置]));
        状态 = 状态 with
        {
            战场 = 状态.战场 with
            {
                单位 = 单位,
                原版地图占用表 = 建立正式占用表(地图, 单位.Where(项 => 项.参与战场).ToArray()),
            },
            随机数 = 状态.随机数 with
            {
                当前回合概率表 = Enumerable.Repeat(100, 200).ToArray(),
                我方表位置 = 0,
            },
        };
        状态 = 控制器.选择待执行动作(状态, 玩家战斗动作类型.绝技, 23);
        状态 = 控制器.执行玩家动作(
            状态,
            new 玩家战斗动作(
                单位[行动位置].记录号,
                单位[行动位置].坐标,
                玩家战斗动作类型.绝技,
                单位[主目标位置].记录号,
                绝技号: 23));

        var 每场首轮主目标 = 状态.战场.表现事件
            .Where(项 => 项.绝技号 == 23 && 项.攻击轮次 == 0)
            .Select(项 => 项.目标.记录号)
            .ToArray();
        Assert.Equal(
            [
                单位[主目标位置].记录号,
                单位[追加敌人位置[1]].记录号,
                单位[追加敌人位置[0]].记录号,
                单位[追加敌人位置[2]].记录号,
            ],
            每场首轮主目标);
        Assert.All(
            状态.战场.表现事件.Where(项 => 项.绝技号 == 23 && 项.攻击轮次 == 0),
            项 => Assert.True(项.重击));
    }

    [Fact]
    [Trait("类别", "真实模组")]
    public void 当前模组人物绝技分配完整且同一人物最多显示三项()
    {
        var 模组 = 打开真实模组包()!;
        var 控制器 = new 第一阶段战斗控制器(模组);
        var (状态, _, _) = 建立人物绝技测试状态(模组, 控制器, 22);

        Assert.Equal([21, 23], 控制器.取得当前行动者人物绝技(状态));

        var 已覆盖绝技 = new HashSet<int>();
        foreach (var 人物号 in new[] { 42, 101, 68, 10, 16, 15, 2, 0, 11, 30, 12, 1 })
        {
            var (人物状态, _, _) = 建立人物绝技测试状态(模组, 控制器, 人物号);
            已覆盖绝技.UnionWith(控制器.取得当前行动者人物绝技(人物状态));
        }

        Assert.Equal([15, 16, 17, 18, 19, 21, 22, 23, 24, 25, 26, 27], 已覆盖绝技.Order());
    }

    [Fact]
    [Trait("类别", "真实模组")]
    public void 四种异常人物绝技都能由玩家真正打到敌人身上()
    {
        var 模组 = 打开真实模组包()!;
        var 控制器 = new 第一阶段战斗控制器(模组);
        (int 人物号, int 绝技号, int 位)[] 样本 =
            [(42, 15, 0x02), (101, 16, 0x04), (68, 17, 0x08), (10, 18, 0x10)];
        foreach (var (人物号, 绝技号, 位) in 样本)
        {
            var (状态, 行动者, 目标) = 建立人物绝技测试状态(模组, 控制器, 人物号);
            状态 = 控制器.选择待执行动作(状态, 玩家战斗动作类型.绝技, 绝技号);
            Assert.Contains(目标.坐标, 控制器.取得当前可选目标格(状态));
            var 行动前SP = 人物共享SP规则.读取(状态, 行动者);
            Assert.Equal(100, 行动前SP);
            状态 = 控制器.执行玩家动作(
                状态,
                new 玩家战斗动作(
                    行动者.记录号,
                    行动者.坐标,
                    玩家战斗动作类型.绝技,
                    目标.记录号,
                    绝技号: 绝技号));

            var 结果行动者 = 状态.战场.单位.Single(项 => 项.记录号 == 行动者.记录号);
            var 结果目标 = 状态.战场.单位.Single(项 => 项.记录号 == 目标.记录号);
            Assert.Equal(0, 结果行动者.SP);
            Assert.Equal(0, 人物共享SP规则.读取(状态.队伍与人物, 行动者.静态人物号));
            Assert.True((结果目标.临时状态.Single(项 => 项.名称 == "异常状态位").值 & 位) != 0);
            Assert.True(结果目标.HP < 目标.HP);
            Assert.NotEmpty(状态.战场.表现事件);
            Assert.All(
                状态.战场.表现事件,
                表现 =>
                {
                    Assert.Equal(绝技号, 表现.绝技号);
                    Assert.False(表现.是职业绝技);
                    Assert.Equal(行动前SP, 表现.攻击者.SP);
                });
            var 最后一击 = 状态.战场.表现事件[^1];
            Assert.Equal(行动前SP, 最后一击.攻击者结算后?.SP);
            Assert.Contains(
                new[] { 最后一击.目标结算后 }
                    .Concat((最后一击.副目标 ?? []).Select(项 => 项.目标结算后)),
                项 => 项.记录号 == 结果目标.记录号
                    && (项.临时状态.Single(状态项 => 状态项.名称 == "异常状态位").值 & 位) != 0);
        }
    }

    [Fact]
    [Trait("类别", "真实模组")]
    public void 降龙掌能击退而一线贯穿能攻击直线上的多个敌人()
    {
        var 模组 = 打开真实模组包()!;
        var 控制器 = new 第一阶段战斗控制器(模组);
        var (降龙状态, 降龙行动者, 降龙目标) = 建立人物绝技测试状态(模组, 控制器, 2);
        降龙状态 = 控制器.选择待执行动作(降龙状态, 玩家战斗动作类型.绝技, 22);
        降龙状态 = 控制器.执行玩家动作(
            降龙状态,
            new 玩家战斗动作(
                降龙行动者.记录号,
                降龙行动者.坐标,
                玩家战斗动作类型.绝技,
                降龙目标.记录号,
                绝技号: 22));
        Assert.Equal(
            new 坐标(降龙目标.坐标.X + 1, 降龙目标.坐标.Y),
            降龙状态.战场.单位.Single(项 => 项.记录号 == 降龙目标.记录号).坐标);
        var (降龙地图宽, 降龙地图高) = 模组.取得战场地图尺寸(降龙状态.战场.地图号);
        Assert.Equal(
            原版战场占用表规则.空记录,
            原版战场占用表规则.读取(
                降龙状态.战场.原版地图占用表,
                降龙地图宽,
                降龙地图高,
                降龙目标.坐标));
        Assert.Equal(
            降龙目标.记录号,
            原版战场占用表规则.读取(
                降龙状态.战场.原版地图占用表,
                降龙地图宽,
                降龙地图高,
                new 坐标(降龙目标.坐标.X + 1, 降龙目标.坐标.Y)));

        var (贯穿状态, 贯穿行动者, 贯穿目标) = 建立人物绝技测试状态(模组, 控制器, 1);
        var 单位 = 贯穿状态.战场.单位.ToList();
        var 副目标 = 单位.First(项 => 项.记录号 != 贯穿目标.记录号 && 战场阵营关系.属于敌方(项.阵营));
        var 副目标位置 = 单位.FindIndex(项 => 项.记录号 == 副目标.记录号);
        单位[副目标位置] = 副目标 with
        {
            在场 = true,
            HP = 600,
            坐标 = new 坐标(贯穿目标.坐标.X + 2, 贯穿目标.坐标.Y),
        };
        var (贯穿地图宽, 贯穿地图高) = 模组.取得战场地图尺寸(贯穿状态.战场.地图号);
        var 贯穿占用表 = 原版战场占用表规则.建立空表();
        foreach (var 当前单位 in 单位)
        {
            贯穿占用表 = 原版战场占用表规则.写入(
                贯穿占用表,
                贯穿地图宽,
                贯穿地图高,
                当前单位.坐标,
                当前单位.记录号,
                当前单位.原版活动类型);
        }
        贯穿状态 = 贯穿状态 with
        {
            战场 = 贯穿状态.战场 with
            {
                单位 = 单位.ToArray(),
                原版地图占用表 = 贯穿占用表,
            },
        };
        贯穿状态 = 控制器.选择待执行动作(贯穿状态, 玩家战斗动作类型.绝技, 27);
        贯穿状态 = 控制器.执行玩家动作(
            贯穿状态,
            new 玩家战斗动作(
                贯穿行动者.记录号,
                贯穿行动者.坐标,
                玩家战斗动作类型.绝技,
                贯穿目标.记录号,
                绝技号: 27));
        Assert.True(贯穿状态.战场.单位.Single(项 => 项.记录号 == 贯穿目标.记录号).HP < 贯穿目标.HP);
        Assert.True(贯穿状态.战场.单位.Single(项 => 项.记录号 == 副目标.记录号).HP < 600);
    }

    [Fact]
    [Trait("类别", "真实模组")]
    public void 两种职业绝技都不需要选择目标并按原版模板作用于友军()
    {
        var 模组 = 打开真实模组包()!;
        var 控制器 = new 第一阶段战斗控制器(模组);
        var 混天职业 = Enumerable.Range(0, 模组.DATA.职业详细.Count)
            .First(编号 => 第一阶段普通物理规则.职业转兵种系(编号) is 10 or 11 or 34);
        var (混天状态, 混天行动者, _) = 建立人物绝技测试状态(模组, 控制器, 0, 混天职业);
        var 混天单位 = 混天状态.战场.单位.ToArray();
        var 友军位置 = Array.FindIndex(
            混天单位,
            项 => 项.记录号 != 混天行动者.记录号
                && 项.静态人物号 != 混天行动者.静态人物号
                && 项.阵营 == 战场阵营.我军);
        混天单位[友军位置] = 混天单位[友军位置] with
        {
            在场 = true,
            HP = 1,
            坐标 = new 坐标(9, 10),
            临时状态 = [new 命名整数状态("异常状态位", 0x1E)],
        };
        var 混天地图 = 第一阶段战场地图.读取(模组, 混天状态.战场.地图号);
        混天状态 = 混天状态 with
        {
            战场 = 混天状态.战场 with
            {
                单位 = 混天单位,
                原版地图占用表 = 建立正式占用表(混天地图, 混天单位),
            },
        };
        Assert.Equal(7, 控制器.取得当前行动者职业绝技(混天状态));
        混天状态 = 控制器.选择待执行动作(混天状态, 玩家战斗动作类型.绝技, 7);
        var 混天友军 = 混天状态.战场.单位[友军位置];
        Assert.True(混天友军.HP > 1);
        Assert.Equal(0, 混天友军.临时状态.Single(项 => 项.名称 == "异常状态位").值 & 0x1E);
        var 混天行动者结算后 = 混天状态.战场.单位.Single(项 => 项.记录号 == 混天行动者.记录号);
        Assert.Equal(0, 混天行动者结算后.SP);
        Assert.Equal(混天行动者.经验, 混天行动者结算后.经验);
        var 混天表现 = Assert.Single(混天状态.战场.表现事件);
        Assert.Equal(战斗表现事件类型.绝技, 混天表现.类型);
        Assert.True(混天表现.是职业绝技);
        Assert.Equal(7, 混天表现.绝技号);
        Assert.NotNull(混天表现.职业绝技目标效果);
        Assert.All(
            混天表现.职业绝技目标效果!,
            项 => Assert.Equal(0xBF, 项.效果码));
        Assert.Contains(
            混天表现.副目标 ?? [],
            项 => 项.目标.记录号 == 混天友军.记录号
                && 项.目标.HP == 1
                && 项.目标结算后.HP > 1);

        var 昂扬职业 = Enumerable.Range(0, 模组.DATA.职业详细.Count)
            .First(编号 => 第一阶段普通物理规则.职业转兵种系(编号) == 37);
        var (昂扬状态, 昂扬行动者, _) = 建立人物绝技测试状态(模组, 控制器, 0, 昂扬职业);
        Assert.Equal(5, 控制器.取得当前行动者职业绝技(昂扬状态));
        昂扬状态 = 控制器.选择待执行动作(昂扬状态, 玩家战斗动作类型.绝技, 5);
        var 昂扬后 = 昂扬状态.战场.单位.Single(项 => 项.记录号 == 昂扬行动者.记录号);
        Assert.Equal(0, 昂扬后.SP);
        Assert.Equal(昂扬行动者.经验, 昂扬后.经验);
        Assert.Equal(6, 昂扬后.临时状态.Single(项 => 项.名称 == "能力档:2").值);
        var 昂扬表现 = Assert.Single(昂扬状态.战场.表现事件);
        Assert.Equal(战斗表现事件类型.绝技, 昂扬表现.类型);
        Assert.Equal(5, 昂扬表现.绝技号);
        Assert.NotNull(昂扬表现.职业绝技目标效果);
        Assert.All(
            昂扬表现.职业绝技目标效果!,
            项 => Assert.Equal(0xA0, 项.效果码));
        Assert.Equal(-1, 昂扬表现.攻击音效号);
        Assert.All(
            new[] { 昂扬表现.命中音效号 }.Concat((昂扬表现.副目标 ?? []).Select(项 => 项.命中音效号)),
            音效号 => Assert.Equal(-1, 音效号));
        var 职业表现资源 = new 模组表现资源库(Environment.GetEnvironmentVariable("E5_TEST_PACKAGE_DIR")!);
        var 昂扬时间线 = 兼容引擎游戏.观察职业绝技表现时间线(昂扬表现, 职业表现资源);
        Assert.Equal((24, 0, 16, "鼓舞", 24), (
            昂扬时间线.公共前缀格数,
            昂扬时间线.攻击图片起始格,
            昂扬时间线.攻击图片结束格,
            昂扬时间线.名称,
            昂扬时间线.名称提示开始格));
        Assert.Collection(
            昂扬时间线.阶段,
            第一段 => Assert.Equal((17, 20), (第一段.动画值, 第一段.格数)),
            第二段 => Assert.Equal((38, 20), (第二段.动画值, 第二段.格数)));
    }

    [Fact]
    [Trait("类别", "真实模组")]
    public void 我军职业绝技按实际友军目标取成长最大值并在扣SP前写回()
    {
        var 模组 = 打开真实模组包()!;
        var 控制器 = new 第一阶段战斗控制器(模组);
        var 昂扬职业 = Enumerable.Range(0, 模组.DATA.职业详细.Count)
            .First(编号 => 第一阶段普通物理规则.职业转兵种系(编号) == 37);
        var (状态, 原行动者, _) = 建立人物绝技测试状态(模组, 控制器, 0, 昂扬职业);
        var 单位 = 状态.战场.单位.ToArray();
        var 行动位置 = Array.FindIndex(单位, 项 => 项.记录号 == 原行动者.记录号);
        var 友军位置 = Array.FindIndex(
            单位,
            项 => 项.记录号 != 原行动者.记录号
                && 项.静态人物号 != 原行动者.静态人物号
                && 项.阵营 == 战场阵营.我军);
        单位[行动位置] = 单位[行动位置] with
        {
            等级 = 10,
            经验 = 140,
            SP = 100,
            武器号 = 0,
            武器等级 = 1,
            武器经验 = 98,
            原版阵营分类 = 0,
        };
        单位[友军位置] = 单位[友军位置] with
        {
            在场 = true,
            可以行动 = false,
            等级 = 20,
            原版阵营分类 = 1,
            坐标 = new 坐标(9, 10),
        };
        var 地图 = 第一阶段战场地图.读取(模组, 状态.战场.地图号);
        状态 = 状态 with
        {
            战场 = 状态.战场 with
            {
                单位 = 单位,
                原版地图占用表 = 建立正式占用表(地图, 单位),
            },
        };
        var 原随机 = 状态.随机数;

        var 结果 = 控制器.选择待执行动作(状态, 玩家战斗动作类型.绝技, 5);
        var 行动者 = 结果.战场.单位.Single(项 => 项.记录号 == 原行动者.记录号);

        Assert.Equal((11, 40), (行动者.等级, 行动者.经验));
        Assert.Equal((2, 1), (行动者.武器等级, 行动者.武器经验));
        Assert.Equal(0, 行动者.SP);
        Assert.Equal(原随机.全局随机状态, 结果.随机数.全局随机状态);
        Assert.Equal(原随机.我方表位置, 结果.随机数.我方表位置);
        Assert.Equal(原随机.随机消耗序号, 结果.随机数.随机消耗序号);

        单位[行动位置] = 单位[行动位置] with
        {
            原版阵营分类 = 1,
            原版AI分类 = 0,
        };
        var 非我军分类状态 = 状态 with
        {
            战场 = 状态.战场 with
            {
                单位 = 单位,
                原版地图占用表 = 建立正式占用表(地图, 单位),
            },
        };
        var 非我军分类结果 = 控制器.选择待执行动作(
            非我军分类状态,
            玩家战斗动作类型.绝技,
            5);
        var 非我军分类行动者 = 非我军分类结果.战场.单位[行动位置];
        Assert.Equal((10, 140), (非我军分类行动者.等级, 非我军分类行动者.经验));
        Assert.Equal((1, 98), (非我军分类行动者.武器等级, 非我军分类行动者.武器经验));
    }

    [Fact]
    [Trait("类别", "真实模组")]
    public void 敌军满百SP也会按同一套规则发动非范围人物绝技()
    {
        var 模组 = 打开真实模组包()!;
        var 控制器 = new 第一阶段战斗控制器(模组);
        var 状态 = 建立S00首回合状态(模组);
        var 单位 = 状态.战场.单位
            .Select(项 => 项 with { 在场 = false, 可以行动 = false })
            .ToArray();
        var 玩家位置 = Array.FindIndex(单位, 项 => 项.阵营 == 战场阵营.我军);
        var 敌军位置 = Array.FindIndex(单位, 项 => 战场阵营关系.属于敌方(项.阵营));
        单位[玩家位置] = 单位[玩家位置] with
        {
            在场 = true,
            HP = 600,
            坐标 = new 坐标(11, 10),
        };
        单位[敌军位置] = 单位[敌军位置] with
        {
            静态人物号 = 42,
            职业号 = 单位[玩家位置].职业号,
            等级 = 99,
            在场 = true,
            可以行动 = true,
            HP = 600,
            SP = 100,
            坐标 = new 坐标(10, 10),
            AI目标记录号 = 单位[玩家位置].记录号,
        };
        状态 = 状态 with
        {
            战场 = 状态.战场 with
            {
                单位 = 单位,
                当前阵营 = 战场阵营.敌军,
                阶段 = "等待敌方逐人行动",
            },
            随机数 = 状态.随机数 with
            {
                当前使用方 = 战场阵营.敌军,
                概率来源阶段 = 1,
                当前回合概率表 = Enumerable.Repeat(100, 200).ToArray(),
                敌方表位置 = 0,
                随机消耗序号 = 0,
            },
        };

        状态 = 控制器.执行下一名敌方行动(状态);

        var 敌军 = 状态.战场.单位[敌军位置];
        var 玩家 = 状态.战场.单位[玩家位置];
        Assert.Equal(0, 敌军.SP);
        Assert.False(敌军.可以行动);
        Assert.True(玩家.HP < 600);
        Assert.True((玩家.临时状态.Single(项 => 项.名称 == "异常状态位").值 & 0x02) != 0);
    }

    [Fact]
    [Trait("类别", "真实模组")]
    public void 寒阴箭韦陀掌逍遥扇和柔云剑都有各自真实效果()
    {
        var 模组 = 打开真实模组包()!;
        var 控制器 = new 第一阶段战斗控制器(模组);

        var (寒阴状态, 寒阴行动者, 寒阴目标) = 建立人物绝技测试状态(模组, 控制器, 16);
        var 寒阴单位 = 寒阴状态.战场.单位.ToArray();
        var 寒阴目标位置 = Array.FindIndex(寒阴单位, 项 => 项.记录号 == 寒阴目标.记录号);
        var 寒阴目标上限 = new 当前版本特殊效果规则(模组).计算最大HP(寒阴目标, 寒阴状态.队伍与人物.人物[寒阴目标.静态人物号]);
        var 寒阴目标初始HP = Math.Max(5000, 寒阴目标上限);
        寒阴单位[寒阴目标位置] = 寒阴目标 with
        {
            // 本用例验证四种异常，不让连续判定顺序修正后的伤害随机位置
            // 偶然击倒目标并在后续敌方阶段清掉异常。
            HP = 寒阴目标初始HP,
            防具号 = 70,
            防具等级 = 1,
        };
        寒阴状态 = 寒阴状态 with
        {
            战场 = 寒阴状态.战场 with { 单位 = 寒阴单位 },
            随机数 = 寒阴状态.随机数 with { 当前回合概率表 = Enumerable.Repeat(0, 200).ToArray() },
        };
        寒阴状态 = 控制器.选择待执行动作(寒阴状态, 玩家战斗动作类型.绝技, 19);
        寒阴状态 = 控制器.执行玩家动作(
            寒阴状态,
            new 玩家战斗动作(
                寒阴行动者.记录号,
                寒阴行动者.坐标,
                玩家战斗动作类型.绝技,
                寒阴目标.记录号,
                绝技号: 19));
        var 寒阴表现后 = 寒阴状态.战场.表现事件
            .Last(项 => 项.绝技号 == 19 && 项.目标.记录号 == 寒阴目标.记录号)
            .目标结算后;
        // 完整物理链会在寒阴箭四次异常判定之前消费重击等全局随机。
        // 本固定战斗种子因此是0x04；四次判定本身由独立定向用例验证。
        Assert.Equal(
            0x04,
            寒阴表现后.临时状态.Single(项 => 项.名称 == "异常状态位").值 & 0x1E);
        Assert.True(寒阴表现后.HP < 寒阴目标初始HP);

        var (韦陀状态, 韦陀行动者, 韦陀目标) = 建立人物绝技测试状态(模组, 控制器, 15);
        var 韦陀单位 = 韦陀状态.战场.单位.ToArray();
        var 韦陀目标位置 = Array.FindIndex(韦陀单位, 项 => 项.记录号 == 韦陀目标.记录号);
        var 韦陀目标上限 = new 当前版本特殊效果规则(模组).计算最大HP(韦陀目标, 韦陀状态.队伍与人物.人物[韦陀目标.静态人物号]);
        韦陀单位[韦陀目标位置] = 韦陀目标 with
        {
            HP = 韦陀目标上限,
            防具号 = 70,
            防具等级 = 1,
        };
        韦陀状态 = 韦陀状态 with { 战场 = 韦陀状态.战场 with { 单位 = 韦陀单位 } };
        韦陀状态 = 控制器.选择待执行动作(韦陀状态, 玩家战斗动作类型.绝技, 21);
        韦陀状态 = 控制器.执行玩家动作(
            韦陀状态,
            new 玩家战斗动作(
                韦陀行动者.记录号,
                韦陀行动者.坐标,
                玩家战斗动作类型.绝技,
                韦陀目标.记录号,
                绝技号: 21));
        var 韦陀固定伤害 = 韦陀目标上限 * 30 / 100;
        var 韦陀第一轮 = 韦陀状态.战场.表现事件
            .First(项 => 项.绝技号 == 21 && 项.攻击轮次 == 0);
        Assert.Equal(
            韦陀目标上限 - Math.Min(韦陀目标上限, 韦陀固定伤害 * 3 / 2),
            韦陀第一轮.目标结算后.HP);

        (int 人物号, int 绝技号, 坐标 副目标格)[] 范围样本 =
            [(11, 24, new 坐标(12, 11)), (30, 25, new 坐标(12, 10))];
        foreach (var (人物号, 绝技号, 副目标格) in 范围样本)
        {
            var (状态, 行动者, 目标) = 建立人物绝技测试状态(模组, 控制器, 人物号);
            var 单位 = 状态.战场.单位.ToArray();
            var 副目标位置 = Array.FindIndex(
                单位,
                项 => 项.记录号 != 目标.记录号 && 战场阵营关系.属于敌方(项.阵营));
            单位[副目标位置] = 单位[副目标位置] with
            {
                在场 = true,
                HP = 600,
                坐标 = 副目标格,
            };
            状态 = 状态 with { 战场 = 状态.战场 with { 单位 = 单位 } };
            状态 = 控制器.选择待执行动作(状态, 玩家战斗动作类型.绝技, 绝技号);
            状态 = 控制器.执行玩家动作(
                状态,
                new 玩家战斗动作(
                    行动者.记录号,
                    行动者.坐标,
                    玩家战斗动作类型.绝技,
                    目标.记录号,
                    绝技号: 绝技号));
            Assert.True(状态.战场.单位[副目标位置].HP < 600);
        }
    }

    [Fact]
    [Trait("类别", "真实模组")]
    public void 人物绝技首轮击倒仍判连续并保留固定目标进入第二轮()
    {
        var 模组 = 打开真实模组包()!;
        var 控制器 = new 第一阶段战斗控制器(模组);
        var (状态, 行动者, 目标) = 建立人物绝技测试状态(模组, 控制器, 15);
        var 单位 = 状态.战场.单位.ToArray();
        var 目标位置 = Array.FindIndex(单位, 项 => 项.记录号 == 目标.记录号);
        var 备用位置 = Array.FindIndex(
            单位,
            项 => 项.记录号 != 行动者.记录号 && 项.阵营 == 战场阵营.我军);
        单位[目标位置] = 目标 with { HP = 1 };
        单位[备用位置] = 单位[备用位置] with
        {
            在场 = true,
            可以行动 = true,
            HP = 500,
            坐标 = new 坐标(5, 5),
        };
        var (地图宽, 地图高) = 模组.取得战场地图尺寸(状态.战场.地图号);
        IReadOnlyList<byte> 占用表 = 原版战场占用表规则.建立空表();
        foreach (var 当前 in 单位.Where(项 => 项.参与战场))
        {
            占用表 = 原版战场占用表规则.写入(
                占用表,
                地图宽,
                地图高,
                当前.坐标,
                当前.记录号,
                当前.原版活动类型);
        }
        状态 = 状态 with
        {
            战场 = 状态.战场 with
            {
                单位 = 单位,
                原版地图占用表 = 占用表,
            },
            随机数 = 状态.随机数 with
            {
                当前回合概率表 = Enumerable.Repeat(0, 200).ToArray(),
                我方表位置 = 0,
                随机消耗序号 = 0,
            },
        };
        状态 = 控制器.选择待执行动作(状态, 玩家战斗动作类型.绝技, 21);

        var 结果 = 控制器.执行玩家动作(
            状态,
            new 玩家战斗动作(
                行动者.记录号,
                行动者.坐标,
                玩家战斗动作类型.绝技,
                目标.记录号,
                绝技号: 21));

        Assert.Equal("人物绝技21第2轮后连续判定", 结果.随机数.当前动作);
        Assert.True(结果.随机数.我方表位置 > 1);
        var 绝技表现 = 结果.战场.表现事件
            .Where(项 => 项.绝技号 == 21 && 项.目标.记录号 == 目标.记录号)
            .OrderBy(项 => 项.攻击轮次)
            .ToArray();
        Assert.Equal([0, 1], 绝技表现.Select(项 => 项.攻击轮次).ToArray());
        Assert.Equal(1, 绝技表现[0].HP伤害);
        Assert.Equal(0, 绝技表现[1].HP伤害);
        Assert.Equal(0, 结果.战场.单位.Single(项 => 项.记录号 == 目标.记录号).HP);
    }

    private static (游戏状态 状态, 战场单位状态 行动者, 战场单位状态 目标) 建立人物绝技测试状态(
        只读模组包 模组,
        第一阶段战斗控制器 控制器,
        int 人物号,
        int? 职业号 = null)
    {
        var 状态 = 建立S00首回合状态(模组);
        var 单位 = 状态.战场.单位
            .Select(项 => 项 with { 在场 = false, 可以行动 = false })
            .ToArray();
        var 行动位置 = Array.FindIndex(单位, 项 => 项.阵营 == 战场阵营.我军);
        var 目标位置 = Array.FindIndex(单位, 项 => 战场阵营关系.属于敌方(项.阵营));
        var 原行动者 = 单位[行动位置];
        单位[行动位置] = 原行动者 with
        {
            静态人物号 = 人物号,
            职业号 = 职业号 ?? 原行动者.职业号,
            等级 = 99,
            HP = 500,
            SP = 100,
            在场 = true,
            可以行动 = true,
            坐标 = new 坐标(10, 10),
        };
        单位[目标位置] = 单位[目标位置] with
        {
            HP = 600,
            在场 = true,
            可以行动 = true,
            坐标 = new 坐标(11, 10),
        };
        var (地图宽, 地图高) = 模组.取得战场地图尺寸(状态.战场.地图号);
        var 占用表 = 原版战场占用表规则.建立空表();
        foreach (var 当前单位 in 单位)
        {
            占用表 = 原版战场占用表规则.写入(
                占用表,
                地图宽,
                地图高,
                当前单位.坐标,
                当前单位.记录号,
                当前单位.原版活动类型);
        }
        状态 = 状态 with
        {
            战场 = 状态.战场 with
            {
                单位 = 单位,
                原版地图占用表 = 占用表,
                当前阵营 = 战场阵营.我军,
                阶段 = "等待玩家选择单位",
                当前选择记录号 = null,
                菜单层级 = 0,
                玩家待执行动作 = null,
                玩家待执行编号 = null,
            },
            界面与输入 = 状态.界面与输入 with { 战场光标 = 单位[行动位置].坐标 },
            随机数 = 状态.随机数 with
            {
                当前使用方 = 战场阵营.我军,
                当前回合概率表 = Enumerable.Repeat(100, 200).ToArray(),
                我方表位置 = 0,
                随机消耗序号 = 0,
            },
        };
        var SP同步 = 人物共享SP规则.写入(
            状态.队伍与人物,
            状态.战场.单位,
            单位[行动位置].静态人物号,
            100);
        状态 = 状态 with
        {
            队伍与人物 = SP同步.队伍与人物,
            战场 = 状态.战场 with { 单位 = SP同步.单位 },
        };
        状态 = 控制器.确认(状态);
        状态 = 控制器.确认(状态);
        return (状态, 单位[行动位置], 单位[目标位置]);
    }

    private static 剧本推进结果 推进战场扫描到结束(
        S战场事件派发器 派发器,
        剧本推进结果 结果)
    {
        结果 = 推进战场扫描(派发器, 结果);
        Assert.True(
            结果.类型 == 剧本推进结果类型.场景结束,
            结果.状态.错误与诊断.最近错误说明);
        return 结果;
    }

    private static 剧本推进结果 推进S00胜利终局到剧本请求(
        只读模组包 模组,
        剧本推进结果 结果)
    {
        for (var i = 0; i < 2000 && 结果.类型 == 剧本推进结果类型.等待; i += 1)
        {
            结果 = new 第一阶段战场回合协调器(
                new 第一阶段EEX解释器(模组)).推进(
                    结果.状态,
                    建立战场扫描测试输入(结果.等待!));
        }

        Assert.NotEqual(剧本推进结果类型.等待, 结果.类型);
        return 结果;
    }

    private static string 战斗终局摘要(游戏状态 状态) =>
        $"结果={状态.战场.结果},回合={状态.战场.回合};"
        + string.Join(
            ";",
            状态.战场.单位
                .Where(项 => 项.在场 || 项.阵营 == 战场阵营.我军)
                .Select(项 =>
                    $"{项.记录号}/{项.静态人物号}/{项.阵营}"
                    + $"@{项.坐标.X},{项.坐标.Y}:HP{项.HP}:MP{项.MP}:AI{项.AI方针}"));

    private static 剧本推进结果 推进战场扫描(
        S战场事件派发器 派发器,
        剧本推进结果 结果)
    {
        for (var i = 0; i < 100 && 结果.类型 == 剧本推进结果类型.等待; i += 1)
        {
            var 等待 = 结果.等待!;
            Assert.True(
                等待.类型 != 剧本等待类型.单挑,
                string.Join(
                    ";",
                    结果.状态.战场.单位
                        .Where(项 => 项.静态人物号 is 0 or 3)
                        .Select(项 => $"{项.静态人物号}@{项.坐标.X},{项.坐标.Y}")));
            var 输入 = 等待.类型 switch
            {
                剧本等待类型.延时 => new 剧本输入(
                    等待.任务ID,
                    经过兼容时间格: long.MaxValue),
                剧本等待类型.文字 => new 剧本输入(等待.任务ID, 已确认: true),
                _ => new 剧本输入(等待.任务ID, 外部任务已完成: true),
            };
            结果 = 派发器.继续(结果.状态, 输入);
        }

        return 结果;
    }

    private static 剧本输入 建立战场扫描测试输入(剧本等待请求 等待) =>
        等待.类型 switch
        {
            剧本等待类型.延时 => new 剧本输入(
                等待.任务ID,
                经过兼容时间格: long.MaxValue),
            剧本等待类型.文字 => new 剧本输入(等待.任务ID, 已确认: true),
            剧本等待类型.选择 => new 剧本输入(等待.任务ID, 选择位置: 0),
            _ => new 剧本输入(等待.任务ID, 外部任务已完成: true),
        };

    private static 战场单位状态 建立事件重扫合成单位(
        int 记录号,
        int 人物号,
        战场阵营 阵营,
        byte 阵营分类,
        int hp) =>
        new(
            记录号,
            人物号,
            阵营,
            人物号 == 0 ? new 坐标(7, 14) : new 坐标(7, 3),
            0,
            true,
            hp,
            100,
            hp > 0,
            0,
            1,
            -1,
            -1,
            -1,
            "",
            null,
            null,
            0,
            0,
            0,
            [],
            原版活动类型: 2,
            原版阵营分类: 阵营分类);

    private static 剧本推进结果 推进战场扫描允许单挑表现(
        S战场事件派发器 派发器,
        剧本推进结果 结果)
    {
        for (var i = 0; i < 300 && 结果.类型 == 剧本推进结果类型.等待; i += 1)
        {
            var 等待 = 结果.等待!;
            var 输入 = 等待.类型 switch
            {
                剧本等待类型.延时 => new 剧本输入(
                    等待.任务ID,
                    经过兼容时间格: long.MaxValue),
                剧本等待类型.文字 => new 剧本输入(等待.任务ID, 已确认: true),
                剧本等待类型.选择 => new 剧本输入(等待.任务ID, 选择位置: 0),
                _ => new 剧本输入(等待.任务ID, 外部任务已完成: true),
            };
            结果 = 派发器.继续(结果.状态, 输入);
        }

        return 结果;
    }

    internal static 游戏状态 推进动作后事件(
        S战场事件派发器 派发器,
        游戏状态 状态)
    {
        var 结果 = 派发器.开始动作后扫描(状态);
        var 单挑选择 = new[] { 0, 0, 0, 2, 0, 1 };
        for (var i = 0; i < 200; i += 1)
        {
            if (结果.类型 == 剧本推进结果类型.场景结束
                && 结果.状态.战场.动作收尾?.阶段
                    == 战场动作收尾阶段.等待离场表现)
            {
                var 已消费表现 = 战斗表现模式规则.消费表现队列(
                    结果.状态,
                    战斗表现模式.快速);
                结果 = 派发器.继续自动离场后的动作收尾(已消费表现);
                continue;
            }

            if (结果.类型 != 剧本推进结果类型.等待)
            {
                break;
            }

            var 等待 = 结果.等待!;
            if (等待.类型 == 剧本等待类型.单挑
                && 结果.状态.单挑.结果码 is null)
            {
                var 位置 = Math.Clamp(
                    结果.状态.单挑.当前回合 - 1,
                    0,
                    单挑选择.Length - 1);
                var 新状态 = 第一阶段单挑系统.提交选择(
                    结果.状态,
                    单挑选择[位置]);
                结果 = 结果 with { 状态 = 新状态 };
                continue;
            }

            var 输入 = 等待.类型 switch
            {
                剧本等待类型.延时 => new 剧本输入(
                    等待.任务ID,
                    经过兼容时间格: long.MaxValue),
                剧本等待类型.文字 => new 剧本输入(等待.任务ID, 已确认: true),
                _ => new 剧本输入(等待.任务ID, 外部任务已完成: true),
            };
            结果 = 派发器.继续(结果.状态, 输入);
        }

        return 结果.状态;
    }

    private static 战场单位状态 建立SP测试单位(战场阵营 阵营) =>
        new(
            1,
            0,
            阵营,
            new 坐标(0, 0),
            0,
            true,
            100,
            10,
            true,
            0,
            1,
            -1,
            -1,
            -1,
            "原脚本方针0",
            null,
            null,
            0,
            0,
            0,
            []);

    [Fact]
    [Trait("类别", "真实模组")]
    public void 真实基础宝物和扩展宝物都从各自字段取得效果()
    {
        var 模组 = 打开真实模组包() ?? throw new InvalidOperationException();
        var 状态 = 建立S00首回合状态(模组);
        var 样本 = 状态.战场.单位.First(项 => 战场阵营关系.属于我方(项.阵营));
        var 规则 = new 当前版本特殊效果规则(模组);

        Assert.Equal(20, 规则.取得装备效果值(
            样本 with { 武器号 = 53, 武器等级 = 1 },
            0x33));
        Assert.Equal(1, 规则.取得装备效果值(
            样本 with { 辅助号 = 148, 辅助等级 = 1 },
            0x3A));
        Assert.Equal(50, 规则.取得装备效果值(
            样本 with { 辅助号 = 149, 辅助等级 = 1 },
            0x27));
        Assert.Equal(20, 规则.取得装备效果值(
            样本 with { 武器号 = 40, 武器等级 = 1 },
            0x24));
        Assert.Equal(1, 规则.取得装备效果值(
            样本 with { 辅助号 = 137, 辅助等级 = 1 },
            0x62));
        Assert.Equal(28, 规则.取得装备效果值(
            样本 with { 武器号 = 35, 武器等级 = 7 },
            0x1F));
        Assert.Equal(0, 规则.取得装备效果值(
            样本 with { 武器号 = 0, 武器等级 = 10 },
            0x33));
    }

    [Fact]
    [Trait("类别", "真实模组")]
    public void 最大生命和内力宝物按人物基础值逐件增加()
    {
        var 模组 = 打开真实模组包() ?? throw new InvalidOperationException();
        var 状态 = 建立S00首回合状态(模组);
        var 样本 = 状态.战场.单位.First(项 => 战场阵营关系.属于我方(项.阵营)) with
        {
            武器号 = -1,
            防具号 = -1,
            辅助号 = -1,
        };
        var 规则 = new 当前版本特殊效果规则(模组);
        var 样本人物 = 状态.队伍与人物.人物[样本.静态人物号];
        var 基础HP = 规则.计算最大HP(样本, 样本人物);
        var 基础MP = 规则.计算最大MP(样本, 样本人物);

        Assert.Equal(
            基础HP + 基础HP * 30 / 100,
            规则.计算最大HP(样本 with { 防具号 = 73, 防具等级 = 1 }, 样本人物));
        Assert.Equal(
            基础MP + 基础MP * 30 / 100,
            规则.计算最大MP(样本 with { 防具号 = 78, 防具等级 = 1 }, 样本人物));
    }

    [Fact]
    [Trait("类别", "真实模组")]
    public void 闪电貂毒龙鞭和大燕国玉玺会改变真实战斗选择()
    {
        var 模组 = 打开真实模组包() ?? throw new InvalidOperationException();
        var 状态 = 建立S00首回合状态(模组);
        var 样本 = 状态.战场.单位.First(项 => 战场阵营关系.属于我方(项.阵营));
        var 闪电貂低级 = 样本 with { 辅助号 = 150, 辅助等级 = 6 };
        var 闪电貂高级 = 样本 with { 辅助号 = 150, 辅助等级 = 7 };
        var 毒龙鞭 = 样本 with { 武器号 = 44, 武器等级 = 1 };
        var AI选择 = new 第一阶段敌方行动选择(
            模组,
            第一阶段战场地图.读取(模组, 0));

        Assert.Equal(4, AI选择.取得普通攻击范围模板号(闪电貂低级));
        Assert.Equal(4, AI选择.取得普通攻击范围模板号(闪电貂高级));
        Assert.Equal(3, AI选择.取得普通攻击范围模板号(毒龙鞭));
        Assert.True(AI选择.在普通攻击范围(
            闪电貂低级,
            new 坐标(10, 10),
            new 坐标(10, 14)));
        Assert.True(AI选择.在普通攻击范围(
            闪电貂高级,
            new 坐标(10, 10),
            new 坐标(10, 14)));
        Assert.False(AI选择.在普通攻击范围(
            闪电貂高级,
            new 坐标(10, 10),
            new 坐标(10, 15)));
        Assert.True(AI选择.在普通攻击范围(
            毒龙鞭,
            new 坐标(10, 10),
            new 坐标(10, 13)));
        Assert.False(AI选择.在普通攻击范围(
            毒龙鞭,
            new 坐标(10, 10),
            new 坐标(12, 12)));

        var 招式 = new 第一阶段招式与物品规则(
            模组,
            第一阶段战场地图.读取(模组, 0));
        var 玉玺持有者 = 样本 with { 辅助号 = 148, 辅助等级 = 1 };
        foreach (var 编号 in Enumerable.Range(66, 4))
        {
            Assert.Contains(编号, 招式.取得战场可用招式(玉玺持有者, [玉玺持有者]));
        }
    }

    [Fact]
    [Trait("类别", "真实模组")]
    public void 霓云羽衣从普通敌方选敌中消失但其他我方仍可被攻击()
    {
        var 模组 = 打开真实模组包() ?? throw new InvalidOperationException();
        var 战斗 = new 第一阶段战斗控制器(模组);
        var 状态 = 建立S00首回合状态(模组);
        var 地图 = 第一阶段战场地图.读取(模组, 状态.战场.地图号);
        var 原敌人 = 状态.战场.单位.First(项 => 战场阵营关系.属于敌方(项.阵营));
        var 原我方 = 状态.战场.单位.Where(项 => 战场阵营关系.属于我方(项.阵营)).Take(2).ToArray();
        var 敌人 = 原敌人 with
        {
            坐标 = new 坐标(8, 10),
            AI方针 = "原脚本方针3",
            AI目标记录号 = null,
            AI目标坐标 = null,
        };
        var 隐身目标 = 原我方[0] with
        {
            坐标 = new 坐标(8, 9),
            HP = 1,
            防具号 = 76,
            防具等级 = 1,
        };
        var 普通目标 = 原我方[1] with { 坐标 = new 坐标(9, 10) };
        战场单位状态[] 单位 = [敌人, 隐身目标, 普通目标];
        状态 = 状态 with
        {
            战场 = 状态.战场 with
            {
                单位 = 单位,
                原版地图占用表 = 建立正式占用表(
                    地图,
                    单位.Where(项 => 项.参与战场).ToArray()),
            },
        };

        var 选择 = new 第一阶段敌方行动选择(
            模组,
            第一阶段战场地图.读取(模组, 0)).选择(状态, 敌人);

        Assert.Equal(普通目标.记录号, 选择.目标记录号);
    }

    [Fact]
    [Trait("类别", "真实模组")]
    public void 含沙射影会打到首目标周围二十格里的额外敌人()
    {
        var 模组 = 打开真实模组包() ?? throw new InvalidOperationException();
        var 战斗 = new 第一阶段战斗控制器(模组);
        var 状态 = 建立S00首回合状态(模组);
        var 地图 = 第一阶段战场地图.读取(模组, 状态.战场.地图号);
        var 原我方 = 状态.战场.单位.First(项 => 战场阵营关系.属于我方(项.阵营));
        var 原敌人 = 状态.战场.单位.Where(项 => 战场阵营关系.属于敌方(项.阵营)).Take(2).ToArray();
        var 攻击者 = 原我方 with
        {
            静态人物号 = 100,
            坐标 = new 坐标(8, 12),
            武器号 = 53,
            武器等级 = 1,
            可以行动 = true,
        };
        var 首目标 = 原敌人[0] with { 坐标 = new 坐标(8, 11), HP = 500 };
        var 额外目标 = 原敌人[1] with { 坐标 = new 坐标(8, 9), HP = 500 };
        战场单位状态[] 单位 = [攻击者, 首目标, 额外目标];
        状态 = 状态 with
        {
            战场 = 状态.战场 with
            {
                单位 = 单位,
                当前阵营 = 战场阵营.我军,
                原版地图占用表 = 建立正式占用表(
                    地图,
                    单位.Where(项 => 项.参与战场).ToArray()),
            },
        };

        状态 = 战斗.执行玩家动作(
            状态,
            new 玩家战斗动作(
                攻击者.记录号,
                攻击者.坐标,
                玩家战斗动作类型.普通攻击,
                首目标.记录号));

        Assert.True(状态.战场.单位.Single(项 => 项.记录号 == 额外目标.记录号).HP < 500);
    }

    [Fact]
    [Trait("类别", "真实模组")]
    public void 含沙射影不依赖剧情推进也能完成两阶段多目标结算()
    {
        var 模组 = 打开真实模组包() ?? throw new InvalidOperationException();
        var 战斗 = new 第一阶段战斗控制器(模组);
        var 状态 = 新游戏状态工厂.建立(
            模组,
            Guid.Parse("94444444-4444-4444-4444-444444444444"),
            new DateTimeOffset(2026, 8, 7, 14, 0, 0, TimeSpan.Zero));
        var 攻击者 = 建立SP测试单位(战场阵营.我军) with
        {
            记录号 = 0,
            静态人物号 = 100,
            坐标 = new 坐标(8, 12),
            武器号 = 53,
            武器等级 = 1,
            HP = 999,
            可以行动 = true,
            原版活动类型 = 2,
            原版阵营分类 = 0,
        };
        var 主目标 = 建立SP测试单位(战场阵营.敌军) with
        {
            记录号 = 35,
            静态人物号 = 1,
            坐标 = new 坐标(8, 11),
            HP = 500,
            可以行动 = false,
            原版活动类型 = 2,
            原版阵营分类 = 2,
        };
        var 副目标 = 建立SP测试单位(战场阵营.敌军) with
        {
            记录号 = 36,
            静态人物号 = 2,
            坐标 = new 坐标(8, 9),
            HP = 500,
            可以行动 = false,
            原版活动类型 = 2,
            原版阵营分类 = 2,
        };
        var 地图 = 第一阶段战场地图.读取(模组, 0);
        状态 = 状态 with
        {
            战场 = 状态.战场 with
            {
                进行中 = true,
                地图号 = 0,
                回合 = 1,
                当前阵营 = 战场阵营.我军,
                阶段 = "等待玩家行动",
                单位 = [攻击者, 主目标, 副目标],
                原版地图占用表 = 建立正式占用表(
                    地图,
                    new[] { 攻击者, 主目标, 副目标 }.Where(项 => 项.参与战场).ToArray()),
                临时全局值 = [new 命名整数状态("绝技SP费用", 100)],
            },
        };

        var 结果 = 战斗.执行玩家动作(
            状态,
            new 玩家战斗动作(
                攻击者.记录号,
                攻击者.坐标,
                玩家战斗动作类型.普通攻击,
                主目标.记录号));

        Assert.True(结果.战场.单位.Single(项 => 项.记录号 == 主目标.记录号).HP < 500);
        Assert.True(结果.战场.单位.Single(项 => 项.记录号 == 副目标.记录号).HP < 500);
        Assert.Contains(
            结果.战场.表现事件,
            事件 => 事件.类型 == 战斗表现事件类型.普通物理
                && 事件.副目标?.Any(项 => 项.目标.记录号 == 副目标.记录号) == true);
    }

    [Fact]
    [Trait("类别", "真实模组")]
    public void 主动第二击折减且普通反击不会消费连续判定()
    {
        var 模组 = 打开真实模组包() ?? throw new InvalidOperationException();
        var 战斗 = new 第一阶段战斗控制器(模组);
        var 状态 = 新游戏状态工厂.建立(
            模组,
            Guid.Parse("95555555-5555-5555-5555-555555555555"),
            new DateTimeOffset(2026, 8, 7, 14, 30, 0, TimeSpan.Zero));
        var 攻击者 = 建立SP测试单位(战场阵营.我军) with
        {
            记录号 = 0,
            静态人物号 = 0,
            坐标 = new 坐标(10, 10),
            HP = 999,
            可以行动 = true,
            原版活动类型 = 2,
            原版阵营分类 = 0,
        };
        var 目标 = 建立SP测试单位(战场阵营.敌军) with
        {
            记录号 = 35,
            静态人物号 = 1,
            坐标 = new 坐标(10, 9),
            朝向 = 0,
            HP = 999,
            可以行动 = false,
            原版活动类型 = 2,
            原版阵营分类 = 2,
        };
        var 地图 = 第一阶段战场地图.读取(模组, 0);
        状态 = 状态 with
        {
            战场 = 状态.战场 with
            {
                进行中 = true,
                地图号 = 0,
                回合 = 1,
                当前阵营 = 战场阵营.我军,
                阶段 = "等待玩家行动",
                单位 = [攻击者, 目标],
                原版地图占用表 = 建立正式占用表(
                    地图,
                    new[] { 攻击者, 目标 }.Where(项 => 项.参与战场).ToArray()),
                临时全局值 = [new 命名整数状态("绝技SP费用", 100)],
            },
            随机数 = 状态.随机数 with
            {
                当前回合概率表 = Enumerable.Repeat(1, 200).ToArray(),
                我方表位置 = 0,
                敌方表位置 = 0,
                概率来源阶段 = 0,
            },
        };

        var 结果 = 战斗.执行玩家动作(
            状态,
            new 玩家战斗动作(
                攻击者.记录号,
                攻击者.坐标,
                玩家战斗动作类型.普通攻击,
                目标.记录号));
        var 主动事件 = 结果.战场.表现事件
            .Where(项 => 项.类型 == 战斗表现事件类型.普通物理
                && 项.类别 == 普通攻击表现类别.主动攻击)
            .ToArray();
        var 反击事件 = 结果.战场.表现事件
            .Where(项 => 项.类型 == 战斗表现事件类型.普通物理
                && 项.类别 == 普通攻击表现类别.反击)
            .ToArray();

        Assert.Equal(2, 主动事件.Length);
        Assert.Single(反击事件);
        Assert.Equal(0, 主动事件[0].目标.朝向);
        Assert.True(主动事件[1].HP伤害 < 主动事件[0].HP伤害);
        // 主动两轮各消耗命中、重击、轮后连续三次；反击只消耗命中和
        // 重击两次，0x892E04分支禁止再抽一次普通连续概率。
        Assert.Equal(8, 结果.随机数.我方表位置);
    }

    [Fact]
    [Trait("类别", "真实模组")]
    public void 无极宝甲遇到必定重击时该轮伤害归零()
    {
        var 模组 = 打开真实模组包() ?? throw new InvalidOperationException();
        var 战斗 = new 第一阶段战斗控制器(模组);
        var 状态 = 建立S00首回合状态(模组);
        var 攻击者 = 状态.战场.单位.First(项 => 战场阵营关系.属于我方(项.阵营)) with
        {
            坐标 = new 坐标(10, 10),
            等级 = 99,
            武器号 = 33,
            武器等级 = 1,
            可以行动 = true,
        };
        var 目标 = 状态.战场.单位.First(项 => 战场阵营关系.属于敌方(项.阵营)) with
        {
            坐标 = new 坐标(10, 9),
            HP = 500,
            防具号 = 70,
            防具等级 = 1,
        };
        状态 = 状态 with
        {
            战场 = 状态.战场 with
            {
                单位 = [攻击者, 目标],
                当前阵营 = 战场阵营.我军,
            },
            随机数 = 状态.随机数 with
            {
                当前回合概率表 = Enumerable.Repeat(1, 200).ToArray(),
                当前使用方 = 战场阵营.我军,
            },
        };

        var 结果 = 战斗.执行玩家动作(
            状态,
            new 玩家战斗动作(
                攻击者.记录号,
                攻击者.坐标,
                玩家战斗动作类型.普通攻击,
                目标.记录号));

        var 主动重击 = 结果.战场.表现事件
            .Where(项 => 项.攻击者.记录号 == 攻击者.记录号 && 项.重击)
            .ToArray();
        Assert.NotEmpty(主动重击);
        Assert.All(主动重击, 项 => Assert.Equal(0, 项.HP伤害));
    }

    [Fact]
    [Trait("类别", "真实模组")]
    public void 无极宝甲不会取消第二击而是让第二击伤害归零()
    {
        var 模组 = 打开真实模组包() ?? throw new InvalidOperationException();
        var 战斗 = new 第一阶段战斗控制器(模组);
        var 状态 = 建立S00首回合状态(模组);
        var 攻击者 = 状态.战场.单位.First(项 => 战场阵营关系.属于我方(项.阵营)) with
        {
            坐标 = new 坐标(10, 10),
            等级 = 99,
            武器号 = 30,
            武器等级 = 1,
            可以行动 = true,
        };
        var 目标 = 状态.战场.单位.First(项 => 战场阵营关系.属于敌方(项.阵营)) with
        {
            坐标 = new 坐标(10, 9),
            HP = 500,
            防具号 = 70,
            防具等级 = 1,
        };
        状态 = 状态 with
        {
            战场 = 状态.战场 with
            {
                单位 = [攻击者, 目标],
                当前阵营 = 战场阵营.我军,
            },
            随机数 = 状态.随机数 with
            {
                当前回合概率表 = Enumerable.Repeat(50, 200).ToArray(),
                当前使用方 = 战场阵营.我军,
            },
        };

        var 结果 = 战斗.执行玩家动作(
            状态,
            new 玩家战斗动作(
                攻击者.记录号,
                攻击者.坐标,
                玩家战斗动作类型.普通攻击,
                目标.记录号));

        var 主动两轮 = 结果.战场.表现事件
            .Where(项 => 项.攻击者.记录号 == 攻击者.记录号
                && 项.类别 == 普通攻击表现类别.主动攻击)
            .OrderBy(项 => 项.攻击轮次)
            .ToArray();
        Assert.Equal(2, 主动两轮.Length);
        Assert.Equal(0, 主动两轮[0].攻击轮次);
        Assert.True(主动两轮[0].HP伤害 > 0);
        Assert.Equal(1, 主动两轮[1].攻击轮次);
        Assert.True(主动两轮[1].命中);
        Assert.Equal(0, 主动两轮[1].HP伤害);
    }

    [Fact]
    [Trait("类别", "真实模组")]
    public void 闯王藏宝图会花钱把物理伤害压到一点()
    {
        var 模组 = 打开真实模组包() ?? throw new InvalidOperationException();
        var 战斗 = new 第一阶段战斗控制器(模组);
        var (状态, 目标记录号) = 建立敌方紧邻攻击状态(
            模组,
            战斗,
            目标 => 目标 with { HP = 500, 辅助号 = 86, 辅助等级 = 1 },
            攻击者 => 攻击者 with { 等级 = 99 });
        状态 = 状态 with
        {
            背包和金钱 = 状态.背包和金钱 with { 金钱 = 999_999 },
        };

        var 结果 = 战斗.执行下一名敌方行动(状态);

        var 受击后 = 结果.战场.单位.Single(项 => 项.记录号 == 目标记录号);
        Assert.Equal(500 - 受击后.累计受击次数, 受击后.HP);
        Assert.True(结果.背包和金钱.金钱 < 999_999);
    }

    [Fact]
    [Trait("类别", "真实模组")]
    public void 闯王藏宝图持有者攻击敌人会把主目标普通物理伤害换成金钱()
    {
        var 模组 = 打开真实模组包() ?? throw new InvalidOperationException();
        var 战斗 = new 第一阶段战斗控制器(模组);
        var 状态 = 建立S00首回合状态(模组);
        var 行动者 = 状态.战场.单位.First(项 => 战场阵营关系.属于我方(项.阵营)) with
        {
            静态人物号 = 72,
            职业号 = 3,
            坐标 = new 坐标(10, 10),
            等级 = 99,
            辅助号 = 86,
            辅助等级 = 1,
        };
        var 目标 = 状态.战场.单位.First(项 => 战场阵营关系.属于敌方(项.阵营)) with
        {
            坐标 = new 坐标(10, 9), HP = 500,
        };
        状态 = 状态 with
        {
            战场 = 状态.战场 with { 单位 = [行动者, 目标] },
            背包和金钱 = 状态.背包和金钱 with { 金钱 = 0 },
            随机数 = 状态.随机数 with
            {
                当前回合概率表 = Enumerable.Repeat(1, 200).ToArray(),
                当前使用方 = 战场阵营.我军,
            },
        };

        var 结果 = 战斗.执行玩家动作(
            状态,
            new 玩家战斗动作(行动者.记录号, 行动者.坐标, 玩家战斗动作类型.普通攻击, 目标.记录号));
        var 换钱伤害 = 结果.战场.表现事件
            .Where(项 => 项.类型 == 战斗表现事件类型.普通物理
                && 项.类别 == 普通攻击表现类别.主动攻击
                && 项.攻击者.记录号 == 行动者.记录号
                && 项.目标.记录号 == 目标.记录号)
            .Sum(项 => 项.HP伤害);

        Assert.True(换钱伤害 > 0);
        Assert.Equal(换钱伤害, 结果.背包和金钱.金钱);
    }

    [Fact]
    [Trait("类别", "真实模组")]
    public void 普通攻击吸血只在整次交锋后按主目标累计伤害结算一次()
    {
        var 模组 = 打开真实模组包() ?? throw new InvalidOperationException();
        var 战斗 = new 第一阶段战斗控制器(模组);
        var 状态 = 建立S00首回合状态(模组);
        var 攻击者 = 状态.战场.单位.First(项 => 战场阵营关系.属于我方(项.阵营)) with
        {
            静态人物号 = 72,
            职业号 = 3,
            坐标 = new 坐标(10, 10),
            HP = 10,
            等级 = 1,
            武器号 = 38,
            武器等级 = 1,
            辅助号 = 53,
            辅助等级 = 1,
            可以行动 = true,
        };
        var 敌人 = 状态.战场.单位
            .Where(项 => 战场阵营关系.属于敌方(项.阵营))
            .OrderBy(项 => 项.记录号)
            .Take(2)
            .ToArray();
        var 主目标 = 敌人[0] with
        {
            坐标 = new 坐标(10, 9),
            HP = 500,
            等级 = 99,
            可以行动 = false,
        };
        var 副目标 = 敌人[1] with
        {
            坐标 = new 坐标(11, 9),
            HP = 500,
            等级 = 99,
            可以行动 = false,
        };
        状态 = 状态 with
        {
            战场 = 状态.战场 with
            {
                单位 = [攻击者, 主目标, 副目标],
                当前阵营 = 战场阵营.我军,
            },
            随机数 = 状态.随机数 with
            {
                当前回合概率表 = Enumerable.Repeat(1, 200).ToArray(),
                当前使用方 = 战场阵营.我军,
            },
        };

        var 结果 = 战斗.执行玩家动作(
            状态,
            new 玩家战斗动作(
                攻击者.记录号,
                攻击者.坐标,
                玩家战斗动作类型.普通攻击,
                主目标.记录号));
        var 主动事件 = 结果.战场.表现事件
            .Where(项 => 项.类型 == 战斗表现事件类型.普通物理
                && 项.攻击者.记录号 == 攻击者.记录号
                && 项.类别 == 普通攻击表现类别.主动攻击)
            .OrderBy(项 => 项.攻击轮次)
            .ToArray();
        var 主目标累计伤害 = 主动事件.Sum(项 => 项.HP伤害);
        var 副目标累计伤害 = 主动事件.Sum(
            项 => (项.副目标 ?? [])
                .Where(副项 => 副项.目标.记录号 == 副目标.记录号)
                .Sum(副项 => 副项.HP伤害));
        var 结算后攻击者 = 结果.战场.单位.Single(项 => 项.记录号 == 攻击者.记录号);

        Assert.Equal(2, 主动事件.Length);
        Assert.True(主目标累计伤害 > 0);
        Assert.True(副目标累计伤害 > 0);
        Assert.Equal(主目标累计伤害 * 30 / 100, 结算后攻击者.HP - 攻击者.HP);
    }

    [Fact]
    [Trait("类别", "真实模组")]
    public void 普通攻击反伤只读取最后一轮伤害数组并在吸血前统一封顶()
    {
        var 模组 = 打开真实模组包() ?? throw new InvalidOperationException();
        var 战斗 = new 第一阶段战斗控制器(模组);
        var 状态 = 建立S00首回合状态(模组);
        var 攻击者 = 状态.战场.单位.First(项 => 战场阵营关系.属于我方(项.阵营)) with
        {
            静态人物号 = 72,
            职业号 = 2,
            坐标 = new 坐标(10, 10),
            HP = 500,
            等级 = 99,
            可以行动 = true,
        };
        var 目标 = 状态.战场.单位.First(项 => 战场阵营关系.属于敌方(项.阵营)) with
        {
            静态人物号 = 28,
            坐标 = new 坐标(10, 9),
            HP = 5000,
            等级 = 1,
            可以行动 = false,
        };
        状态 = 状态 with
        {
            战场 = 状态.战场 with
            {
                单位 = [攻击者, 目标],
                当前阵营 = 战场阵营.我军,
            },
            随机数 = 状态.随机数 with
            {
                当前回合概率表 = Enumerable.Repeat(1, 200).ToArray(),
                当前使用方 = 战场阵营.我军,
            },
        };

        var 结果 = 战斗.执行玩家动作(
            状态,
            new 玩家战斗动作(
                攻击者.记录号,
                攻击者.坐标,
                玩家战斗动作类型.普通攻击,
                目标.记录号));
        var 主动事件 = 结果.战场.表现事件
            .Where(项 => 项.类型 == 战斗表现事件类型.普通物理
                && 项.攻击者.记录号 == 攻击者.记录号
                && 项.类别 == 普通攻击表现类别.主动攻击)
            .OrderBy(项 => 项.攻击轮次)
            .ToArray();
        var 最后一轮反伤 = 主动事件[^1].HP伤害 * 30 / 100;
        var 结算后攻击者 = 结果.战场.单位.Single(项 => 项.记录号 == 攻击者.记录号);

        Assert.Equal(2, 主动事件.Length);
        Assert.All(主动事件, 项 => Assert.True(项.HP伤害 > 0));
        Assert.Equal(攻击者.HP - 最后一轮反伤, 结算后攻击者.HP);
    }

    [Fact]
    [Trait("类别", "真实模组")]
    public void 带内力代伤职业时物理伤害会先扣内力()
    {
        var 模组 = 打开真实模组包() ?? throw new InvalidOperationException();
        var 战斗 = new 第一阶段战斗控制器(模组);
        var (状态, 目标记录号) = 建立敌方紧邻攻击状态(
            模组,
            战斗,
            目标 => 目标 with { HP = 500, MP = 80, 职业号 = 38 },
            攻击者 => 攻击者 with { 等级 = 20 });

        var 结果 = 战斗.执行下一名敌方行动(状态);
        var 目标 = 结果.战场.单位.Single(项 => 项.记录号 == 目标记录号);

        Assert.Equal(500, 目标.HP);
        Assert.InRange(目标.MP, 0, 79);
    }

    [Fact]
    [Trait("类别", "真实模组")]
    public void 敌方行动开始会把无效指定目标和运行方针一起写回状态()
    {
        var 模组 = 打开真实模组包() ?? throw new InvalidOperationException();
        var 战斗 = new 第一阶段战斗控制器(模组);
        var (状态, 目标记录号) = 建立敌方紧邻攻击状态(
            模组,
            战斗,
            目标 => 目标 with { 原版活动类型 = 0 },
            攻击者 => 攻击者 with { AI方针 = "原脚本方针5" });
        var 行动者记录号 = 状态.战场.单位
            .Single(项 => 项.AI目标记录号 == 目标记录号)
            .记录号;
        var 单位 = 状态.战场.单位
            .Select(项 => 项.记录号 == 行动者记录号
                ? 项 with
                {
                    可以行动 = true,
                    原版行动状态位 = 0,
                    原版行动序号 = 0,
                }
                : 项 with
                {
                    可以行动 = false,
                    原版行动状态位 = 0x06,
                    原版行动序号 = byte.MaxValue,
                })
            .ToArray();
        状态 = 状态 with
        {
            战场 = 状态.战场 with
            {
                单位 = 单位,
                敌方行动调度 = new 敌方行动调度状态(
                    true,
                    0,
                    false,
                    0,
                    原版自动记录区规则.普通敌方自动区参数),
            },
        };

        var 结果 = 战斗.执行下一名敌方行动(状态);
        var 行动后 = 结果.战场.单位.Single(项 => 项.记录号 == 行动者记录号);

        Assert.Equal(行动者记录号, 结果.战场.动作后触发?.记录号);
        Assert.Null(行动后.AI目标记录号);
        Assert.Equal(
            1,
            当前版本AI目标规则.读取运行方针(
                行动后.AI方针,
                [3, 1, 2, 0, 0, 4, 4]));
    }

    [Fact]
    [Trait("类别", "真实模组")]
    public void 药王神篇会在受伤后自动消耗玉真散()
    {
        var 模组 = 打开真实模组包() ?? throw new InvalidOperationException();
        var 战斗 = new 第一阶段战斗控制器(模组);
        var 特效 = new 当前版本特殊效果规则(模组);
        var 原HP = 0;
        var (状态, 目标记录号) = 建立敌方紧邻攻击状态(
            模组,
            战斗,
            目标 =>
            {
                var 带宝物 = 目标 with { 辅助号 = 138, 辅助等级 = 1 };
                原HP = 特效.计算最大HP(带宝物, 带宝物.HP) - 79;
                return 带宝物 with { HP = 原HP };
            },
            攻击者 => 攻击者 with { 等级 = 1 });
        状态 = 状态 with
        {
            背包和金钱 = 状态.背包和金钱 with
            {
                物品 = [new 物品数量状态(87, 1)],
            },
        };

        var 结果 = 战斗.执行下一名敌方行动(状态);
        var 目标 = 结果.战场.单位.Single(项 => 项.记录号 == 目标记录号);

        Assert.True(目标.HP > 原HP);
        Assert.DoesNotContain(结果.背包和金钱.物品, 项 => 项.物品号 == 87);
    }

    [Fact]
    [Trait("类别", "真实模组")]
    public void 玩家原地待命仍按原版重写当前格占用记录()
    {
        var 模组 = 打开真实模组包() ?? throw new InvalidOperationException();
        var 战斗 = new 第一阶段战斗控制器(模组);
        var 状态 = 建立S00首回合状态(模组);
        var 行动者 = 状态.战场.单位.First(项 => 战场阵营关系.属于我方(项.阵营));
        var 覆盖记录 = 状态.战场.单位.First(项 => 项.记录号 != 行动者.记录号).记录号;
        var (地图宽, 地图高) = 模组.取得战场地图尺寸(状态.战场.地图号);
        var 被历史记录覆盖的占用表 = 原版战场占用表规则.写入(
            状态.战场.原版地图占用表,
            地图宽,
            地图高,
            行动者.坐标,
            覆盖记录,
            2);
        状态 = 状态 with
        {
            战场 = 状态.战场 with { 原版地图占用表 = 被历史记录覆盖的占用表 },
        };

        状态 = 战斗.执行玩家动作(
            状态,
            new 玩家战斗动作(
                行动者.记录号,
                行动者.坐标,
                玩家战斗动作类型.待命));

        Assert.Equal(
            行动者.记录号,
            原版战场占用表规则.读取(
                状态.战场.原版地图占用表,
                地图宽,
                地图高,
                行动者.坐标));
    }

    [Fact]
    [Trait("类别", "真实模组")]
    public void 敌方原地行动按四三A九五九短路并保留历史占用记录()
    {
        var 模组 = 打开真实模组包() ?? throw new InvalidOperationException();
        var 战斗 = new 第一阶段战斗控制器(模组);
        var (状态, _) = 建立敌方紧邻攻击状态(
            模组,
            战斗,
            目标 => 目标 with { HP = 999 },
            攻击者 => 攻击者);
        var 攻击者 = 状态.战场.单位.First(项 => 战场阵营关系.属于敌方(项.阵营) && 项.可以行动);
        var 后续敌人 = 状态.战场.单位.First(项 => 战场阵营关系.属于敌方(项.阵营) && 项.记录号 != 攻击者.记录号);
        var 固定顺序单位 = 状态.战场.单位.Select(项 => 项.记录号 switch
        {
            var 记录号 when 记录号 == 攻击者.记录号 => 项 with { 原版行动序号 = 0 },
            var 记录号 when 记录号 == 后续敌人.记录号 => 项 with { 原版行动序号 = 1 },
            _ => 项,
        }).ToArray();
        var (地图宽, 地图高) = 模组.取得战场地图尺寸(状态.战场.地图号);
        var 被历史记录覆盖的占用表 = 原版战场占用表规则.写入(
            状态.战场.原版地图占用表,
            地图宽,
            地图高,
            攻击者.坐标,
            后续敌人.记录号,
            后续敌人.原版活动类型);
        状态 = 状态 with
        {
            战场 = 状态.战场 with
            {
                单位 = 固定顺序单位,
                原版地图占用表 = 被历史记录覆盖的占用表,
                敌方行动调度 = new 敌方行动调度状态(
                    true,
                    0,
                    false,
                    0,
                    原版自动记录区规则.普通敌方自动区参数),
            },
        };

        var 结果 = 战斗.执行下一名敌方行动(状态);
        var 行动后攻击者 = 结果.战场.单位.Single(项 => 项.记录号 == 攻击者.记录号);

        Assert.Equal(攻击者.坐标, 行动后攻击者.坐标);
        Assert.Equal(
            后续敌人.记录号,
            原版战场占用表规则.读取(
                结果.战场.原版地图占用表,
                地图宽,
                地图高,
                攻击者.坐标));
    }

    [Fact]
    [Trait("类别", "真实模组")]
    public void 玄铁令会让同一人在一回合内行动两次()
    {
        var 模组 = 打开真实模组包() ?? throw new InvalidOperationException();
        var 战斗 = new 第一阶段战斗控制器(模组);
        var 派发器 = new S战场事件派发器(new 第一阶段EEX解释器(模组));
        var 状态 = 建立S00首回合状态(模组);
        var 行动者 = 状态.战场.单位.First(项 => 战场阵营关系.属于我方(项.阵营)) with
        {
            辅助号 = 84,
            辅助等级 = 1,
            可以行动 = true,
        };
        状态 = 状态 with
        {
            战场 = 状态.战场 with
            {
                单位 = 状态.战场.单位.Select(项 => 项.记录号 == 行动者.记录号
                    ? 行动者
                    : 战场阵营关系.属于我方(项.阵营) ? 项 with { 可以行动 = false } : 项).ToArray(),
            },
        };

        状态 = 战斗.执行玩家动作(状态, new 玩家战斗动作(行动者.记录号, 行动者.坐标, 玩家战斗动作类型.待命));
        状态 = 推进动作后事件(派发器, 状态);
        Assert.True(状态.战场.单位.Single(项 => 项.记录号 == 行动者.记录号).可以行动);

        状态 = 战斗.执行玩家动作(状态, new 玩家战斗动作(行动者.记录号, 行动者.坐标, 玩家战斗动作类型.待命));
        Assert.False(状态.战场.单位.Single(项 => 项.记录号 == 行动者.记录号).可以行动);
    }

    [Fact]
    [Trait("类别", "真实模组")]
    public void 打狗棒法会免费重复施放同一招式()
    {
        var 模组 = 打开真实模组包() ?? throw new InvalidOperationException();
        var 战斗 = new 第一阶段战斗控制器(模组);
        var 基础 = 建立S00首回合状态(模组);
        var 原行动者 = 基础.战场.单位.First(项 => 战场阵营关系.属于我方(项.阵营));
        var 原目标 = 基础.战场.单位.First(项 => 战场阵营关系.属于敌方(项.阵营));

        游戏状态 建立(bool 重复)
        {
            var 行动者 = 原行动者 with
            {
                坐标 = new 坐标(7, 7), 等级 = 1, MP = 200,
                辅助号 = 重复 ? 137 : -1, 辅助等级 = 1,
                剧情已学招式号 = [10], 可以行动 = true,
            };
            var 目标 = 原目标 with { 坐标 = new 坐标(7, 4), 等级 = 99 };
            目标 = 目标 with { HP = new 当前版本特殊效果规则(模组).计算最大HP(目标, 基础.队伍与人物.人物[目标.静态人物号]) };
            return 基础 with
            {
                战场 = 基础.战场 with { 单位 = [行动者, 目标] },
                随机数 = 基础.随机数 with
                {
                    当前使用方 = 战场阵营.我军,
                    当前回合概率表 = Enumerable.Repeat(1, 200).ToArray(),
                    我方表位置 = 0,
                },
            };
        }

        var 普通状态 = 建立(false);
        var 重复状态 = 建立(true);
        var 行动者记录号 = 普通状态.战场.单位[0].记录号;
        var 目标记录号 = 普通状态.战场.单位[1].记录号;
        var 动作 = new 玩家战斗动作(行动者记录号, new 坐标(7, 7), 玩家战斗动作类型.招式, 目标记录号, 10);

        var 普通结果 = 战斗.执行玩家动作(普通状态, 动作);
        var 重复结果 = 战斗.执行玩家动作(重复状态, 动作);
        var 目标原HP = 普通状态.战场.单位[1].HP;
        var 普通伤害 = 目标原HP - 普通结果.战场.单位.Single(项 => 项.记录号 == 目标记录号).HP;
        var 重复伤害 = 目标原HP - 重复结果.战场.单位.Single(项 => 项.记录号 == 目标记录号).HP;

        Assert.Equal(18, 普通伤害);
        Assert.Equal(33, 重复伤害);
        Assert.Equal(普通结果.战场.单位[0].MP, 重复结果.战场.单位[0].MP);
    }

    [Fact]
    [Trait("类别", "真实模组")]
    public void 回合上限在阶段效果前按原版固定记录号扫描()
    {
        var 模组 = 打开真实模组包() ?? throw new InvalidOperationException();
        var 战斗 = new 第一阶段战斗控制器(模组);
        var 基础 = 建立S00首回合状态(模组);
        var 人物模板 = 基础.战场.单位.First(项 => 战场阵营关系.属于我方(项.阵营));
        var 敌人模板 = 基础.战场.单位.First(项 => 战场阵营关系.属于敌方(项.阵营));

        游戏状态 建立边界状态(int 回合, params 战场单位状态[] 单位) => 基础 with
        {
            战场 = 基础.战场 with
            {
                回合 = 回合,
                当前阵营 = 战场阵营.敌军,
                结果 = 战斗结果.未结束,
                单位 = 单位,
                表现事件 = [],
                临时全局值 = 基础.战场.临时全局值
                    .Where(项 => 项.名称 is not ("最大回合数" or "我方主将人物号"))
                    // 原版上限字段是BYTE，276在战斗控制对象内等同20。
                    .Append(new 命名整数状态("最大回合数", 276))
                    .Append(new 命名整数状态("我方主将人物号", 0))
                    .ToArray(),
            },
            随机数 = 基础.随机数 with
            {
                当前使用方 = 战场阵营.敌军,
                概率来源阶段 = 1,
            },
        };

        var 零号记录 = 人物模板 with
        {
            记录号 = 0,
            静态人物号 = 1,
            在场 = true,
            隐藏 = false,
            HP = Math.Max(1, 人物模板.HP),
            可以行动 = false,
        };
        var 敌人 = 敌人模板 with
        {
            记录号 = 50,
            在场 = true,
            隐藏 = false,
            HP = Math.Max(1, 敌人模板.HP),
            可以行动 = false,
        };

        var 边界内人物零 = 人物模板 with
        {
            记录号 = 34,
            静态人物号 = 0,
            在场 = true,
            隐藏 = false,
            HP = Math.Max(1, 人物模板.HP),
            可以行动 = false,
        };
        var 最后一回合结果 = 战斗.执行下一名敌方行动(
            建立边界状态(19, 零号记录, 边界内人物零, 敌人));
        Assert.Equal(战斗结果.未结束, 最后一回合结果.战场.结果);
        Assert.Equal(20, 最后一回合结果.战场.回合);
        Assert.True(最后一回合结果.战场.单位.Single(项 => 项.记录号 == 34).显示在战场);

        var 边界内状态 = 建立边界状态(20, 零号记录, 边界内人物零, 敌人);
        var 边界内结果 = 战斗.执行下一名敌方行动(边界内状态);

        Assert.Equal(战斗结果.失败, 边界内结果.战场.结果);
        Assert.Equal(21, 边界内结果.战场.回合);
        Assert.True(边界内结果.战场.单位.Single(项 => 项.记录号 == 0).显示在战场);
        Assert.False(边界内结果.战场.单位.Single(项 => 项.记录号 == 34).显示在战场);
        Assert.Equal(34, Assert.Single(边界内结果.战场.表现事件).目标.记录号);
        Assert.Equal(边界内状态.随机数.全局随机状态, 边界内结果.随机数.全局随机状态);
        Assert.Equal(边界内状态.随机数.当前回合概率表, 边界内结果.随机数.当前回合概率表);
        Assert.Equal(边界内状态.随机数.我方表位置, 边界内结果.随机数.我方表位置);
        Assert.Equal(边界内状态.随机数.敌方表位置, 边界内结果.随机数.敌方表位置);
        Assert.Equal(边界内状态.随机数.随机消耗序号, 边界内结果.随机数.随机消耗序号);

        var 边界外人物零 = 边界内人物零 with { 记录号 = 35 };
        var 边界外结果 = 战斗.执行下一名敌方行动(
            建立边界状态(20, 零号记录, 边界外人物零, 敌人));

        Assert.False(边界外结果.战场.单位.Single(项 => 项.记录号 == 0).显示在战场);
        Assert.True(边界外结果.战场.单位.Single(项 => 项.记录号 == 35).显示在战场);
        Assert.Equal(0, Assert.Single(边界外结果.战场.表现事件).目标.记录号);

        var 已隐藏人物零 = 边界内人物零 with { 在场 = true, 隐藏 = true };
        var 已隐藏结果 = 战斗.执行下一名敌方行动(
            建立边界状态(20, 零号记录, 已隐藏人物零, 敌人));

        Assert.True(已隐藏结果.战场.单位.Single(项 => 项.记录号 == 0).显示在战场);
        Assert.True(已隐藏结果.战场.单位.Single(项 => 项.记录号 == 34).在场);
        Assert.Empty(已隐藏结果.战场.表现事件);
    }

    private static (游戏状态 状态, int 目标记录号) 建立敌方紧邻攻击状态(
        只读模组包 模组,
        第一阶段战斗控制器 战斗,
        Func<战场单位状态, 战场单位状态> 改目标,
        Func<战场单位状态, 战场单位状态> 改攻击者)
    {
        var 状态 = 建立S00Phase2自动边界(模组);
        var 原目标 = 状态.战场.单位.First(项 => 战场阵营关系.属于我方(项.阵营));
        var 原敌人 = 状态.战场.单位
            .Where(项 => 战场阵营关系.属于敌方(项.阵营))
            .OrderBy(项 => 项.记录号)
            .Take(2)
            .ToArray();
        var 目标 = 改目标(原目标 with
        {
            坐标 = new 坐标(10, 10),
            可以行动 = false,
        });
        var 攻击者 = 改攻击者(原敌人[0] with
        {
            坐标 = new 坐标(10, 9),
            HP = 999,
            MP = 0,
            SP = 0,
            可以行动 = true,
            AI方针 = "原脚本方针2",
            AI目标记录号 = 目标.记录号,
            AI目标坐标 = 目标.坐标,
        });
        var 后续敌人 = 原敌人[1] with
        {
            坐标 = new 坐标(17, 5),
            MP = 0,
            SP = 0,
            可以行动 = true,
            AI方针 = "原脚本方针2",
        };
        战场单位状态[] 单位 = [目标, 攻击者, 后续敌人];
        var 地图 = 第一阶段战场地图.读取(模组, 状态.战场.地图号);
        状态 = 状态 with
        {
            战场 = 状态.战场 with
            {
                单位 = 单位,
                原版地图占用表 = 建立正式占用表(
                    地图,
                    单位.Where(项 => 项.参与战场).ToArray()),
            },
            随机数 = 状态.随机数 with
            {
                当前使用方 = 战场阵营.敌军,
                概率来源阶段 = 1,
                当前回合概率表 = Enumerable.Repeat(1, 200).ToArray(),
                敌方表位置 = 0,
                随机消耗序号 = 0,
            },
        };
        状态 = 战斗.建立自动区调度(状态);
        Assert.Equal(
            战场总循环继续点.Phase2自动调度,
            状态.战场.总循环继续点);
        Assert.Equal(战场阵营.敌军, 状态.战场.当前阵营);
        Assert.Equal(
            原版自动记录区规则.敌军自动区索引,
            状态.战场.敌方行动调度.原版自动记录区参数);
        Assert.True(状态.战场.敌方行动调度.已生成);
        Assert.Null(状态.战场.动作收尾);
        return (状态, 目标.记录号);
    }

    [Fact]
    [Trait("类别", "真实模组")]
    public void 白虎玄武不接收首目标并按固定记录号扫描绑定结果()
    {
        var 模组 = 打开真实模组包() ?? throw new InvalidOperationException();
        var 战斗 = new 第一阶段战斗控制器(模组);
        var 基础 = 建立S00首回合状态(模组);
        var 我方模板 = 基础.战场.单位
            .Where(项 => 战场阵营关系.属于我方(项.阵营))
            .Take(2)
            .ToArray();
        var 敌方模板 = 基础.战场.单位
            .Where(项 => 战场阵营关系.属于敌方(项.阵营))
            .Take(2)
            .ToArray();
        Assert.Equal(2, 我方模板.Length);
        Assert.Equal(2, 敌方模板.Length);

        var 朋友 = 我方模板[1] with
        {
            记录号 = 2,
            坐标 = new 坐标(10, 10),
            在场 = true,
            隐藏 = false,
            HP = Math.Max(1, 我方模板[1].HP / 2),
            原版活动类型 = 2,
            可以行动 = true,
            临时状态 = [],
        };
        var 施法者 = 我方模板[0] with
        {
            记录号 = 7,
            坐标 = new 坐标(5, 5),
            在场 = true,
            隐藏 = false,
            MP = 999,
            原版活动类型 = 2,
            剧情已学招式号 = [66, 67],
            辅助号 = 137,
            辅助等级 = 1,
            可以行动 = true,
            临时状态 = [],
        };
        var 敌人 = 敌方模板[0] with
        {
            记录号 = 40,
            坐标 = new 坐标(9, 9),
            在场 = true,
            隐藏 = false,
            HP = Math.Max(1, 敌方模板[0].HP),
            原版活动类型 = 2,
            临时状态 = [],
        };
        var 非活动二单位 = 敌方模板[1] with
        {
            记录号 = 41,
            坐标 = new 坐标(7, 7),
            在场 = true,
            隐藏 = false,
            HP = Math.Max(1, 敌方模板[1].HP),
            原版活动类型 = 1,
            临时状态 = [],
        };
        战场单位状态[] 乱序单位 = [敌人, 施法者, 非活动二单位, 朋友];
        var 规则 = new 第一阶段招式与物品规则(
            模组,
            第一阶段战场地图.读取(模组, 基础.战场.地图号));

        游戏状态 选择允许天气(int 招式号, uint 种子) =>
            Enumerable.Range(0, 6)
                .Select(天气 => 基础 with
                {
                    战场 = 基础.战场 with { 单位 = 乱序单位, 天气 = 天气 },
                    随机数 = 基础.随机数 with
                    {
                        全局随机状态 = 种子,
                        随机消耗序号 = 0,
                    },
                })
                .First(状态 => 规则.招式天气允许(状态, 招式号));

        Assert.True(规则.招式无需选择目标(66));
        Assert.True(规则.招式无需选择目标(67));
        var 白虎 = 规则.施放(
            选择允许天气(67, 1),
            施法者.记录号,
            67,
            敌人.记录号);
        Assert.Equal([2, 7], 白虎.目标记录号);
        Assert.DoesNotContain(非活动二单位.记录号, 白虎.目标记录号);
        Assert.Null(白虎.表现中心坐标);

        var 菜单状态 = 选择允许天气(67, 1) with
        {
            战场 = 选择允许天气(67, 1).战场 with
            {
                当前阵营 = 战场阵营.我军,
                当前选择记录号 = 施法者.记录号,
                当前移动路径 = [施法者.坐标],
                菜单层级 = 1,
                玩家待执行动作 = null,
                玩家待执行编号 = null,
            },
        };
        var 菜单执行后 = 战斗.选择待执行动作(菜单状态, 玩家战斗动作类型.招式, 67);
        Assert.Null(菜单执行后.战场.玩家待执行动作);
        Assert.Single(
            菜单执行后.战场.表现事件,
            项 => 项.类型 == 战斗表现事件类型.招式 && 项.招式号 == 67);
        Assert.Equal(
            施法者.MP - 模组.DATA.招式[67].MP消耗,
            菜单执行后.战场.单位.Single(项 => 项.记录号 == 施法者.记录号).MP);

        var 玄武 = 规则.施放(
            选择允许天气(66, 35),
            施法者.记录号,
            66,
            null);
        Assert.Equal([7, 40, 2], 玄武.目标记录号);
        Assert.Equal(3, 玄武.随机数.随机消耗序号);
        int 异常位(int 记录号) => 玄武.单位
            .Single(项 => 项.记录号 == 记录号)
            .临时状态.FirstOrDefault(项 => 项.名称 == "异常状态位")?.值 ?? 0;
        Assert.Equal(0x08, 异常位(2) & 0x1E);
        Assert.Equal(0x04, 异常位(7) & 0x1E);
        Assert.Equal(0x10, 异常位(40) & 0x1E);
        Assert.DoesNotContain(非活动二单位.记录号, 玄武.目标记录号);
        Assert.Null(玄武.表现中心坐标);
    }

    private static (剧本推进结果 结果, long 初始随机序号) 建立S00段9战利品等待状态(
        只读模组包 模组)
    {
        var 开局 = new 第一阶段战斗控制器(模组)
            .建立第一场战斗(建立S00战前完成状态(模组));
        var 初始随机序号 = 开局.随机数.随机消耗序号;
        var 常量 = 模组.读取已核对Json<当前版本战斗常量>(
            "数据/当前版本战斗常量.json");
        var (地图宽, 地图高) = 模组.取得战场地图尺寸(开局.战场.地图号);
        var 终局准备 = 开局;
        foreach (var 记录号 in 终局准备.战场.单位
                     .Where(项 => 项.原版活动类型 == 2
                         && 项.原版阵营分类 is 2 or 3)
                     .Select(项 => 项.记录号)
                     .ToArray())
        {
            var 离场 = 原版战场离场规则.执行(
                终局准备.队伍与人物,
                终局准备.战场.单位,
                终局准备.战场.表现事件,
                终局准备.战场.原版地图占用表,
                地图宽,
                地图高,
                记录号,
                0,
                0,
                常量.剧本方针转运行方针,
                null);
            终局准备 = 终局准备 with
            {
                队伍与人物 = 离场.队伍与人物,
                战场 = 终局准备.战场 with
                {
                    单位 = 离场.单位,
                    表现事件 = 离场.表现事件,
                    原版地图占用表 = 离场.地图占用表,
                },
            };
        }

        var 扫描前 = 终局准备 with
        {
            战场 = 终局准备.战场 with
            {
                战场回合阶段S = new 战场回合阶段S状态(战场回合阶段S阶段.扫描中),
                事件扫描中 = true,
                事件扫描下一段 = 10,
            },
        };
        var 解释器 = new 第一阶段EEX解释器(模组);
        var 直接场景 = 解释器.开始场景(
            扫描前,
            2,
            9,
            "T1正式执行S_00场景2段9");
        return (解释器.推进(直接场景), 初始随机序号);
    }

    internal static 游戏状态 进入S00Phase1玩家边界(
        只读模组包 模组,
        游戏状态? 初始状态 = null)
    {
        var 战斗 = new 第一阶段战斗控制器(模组);
        var 派发器 = new S战场事件派发器(new 第一阶段EEX解释器(模组));
        var 状态 = 初始状态 ?? 建立S00首回合状态(模组);
        for (var i = 0; i < 128; i += 1)
        {
            var 行动者 = 状态.战场.单位
                .Where(项 => 项.在场
                    && 项.阵营 == 战场阵营.我军
                    && 项.可以行动)
                .OrderBy(项 => 项.记录号)
                .FirstOrDefault();
            if (行动者 is null)
            {
                break;
            }

            状态 = 战斗.执行玩家动作(
                状态,
                new 玩家战斗动作(
                    行动者.记录号,
                    行动者.坐标,
                    玩家战斗动作类型.待命));
            Assert.NotNull(状态.战场.动作收尾);
            状态 = 推进动作后事件(派发器, 状态);
        }

        Assert.Equal((byte)1, 状态.战场.原版回合阶段);
        Assert.Equal(
            战场总循环继续点.Phase1阶段S,
            状态.战场.总循环继续点);
        Assert.Null(状态.战场.战场回合阶段S);
        Assert.Null(状态.战场.动作收尾);
        Assert.False(状态.战场.敌方行动调度.已生成);
        return 状态;
    }

    internal static (游戏状态 状态, 第一阶段战斗控制器 战斗, S战场事件派发器 派发器)
        建立S00Phase2敌方自动调度边界(只读模组包 模组)
    {
        var 解释器 = new 第一阶段EEX解释器(模组);
        var 派发器 = new S战场事件派发器(解释器);
        var 战斗 = new 第一阶段战斗控制器(模组);
        var 状态 = 建立S00Phase2自动边界(模组);

        状态 = 战斗.建立自动区调度(状态);
        Assert.Equal((byte)2, 状态.战场.原版回合阶段);
        Assert.Equal(战场阵营.敌军, 状态.战场.当前阵营);
        Assert.Equal(
            战场总循环继续点.Phase2自动调度,
            状态.战场.总循环继续点);
        Assert.True(状态.战场.敌方行动调度.已生成);
        Assert.Null(状态.战场.动作收尾);
        return (状态, 战斗, 派发器);
    }

    internal static 游戏状态 建立S00Phase2自动边界(只读模组包 模组)
    {
        var 解释器 = new 第一阶段EEX解释器(模组);
        var 派发器 = new S战场事件派发器(解释器);
        var 战斗 = new 第一阶段战斗控制器(模组);
        var 状态 = 进入S00Phase1玩家边界(模组);

        状态 = 推进自动阶段S到结束(战斗, 派发器, 状态);
        Assert.Equal(
            战场总循环继续点.Phase1自动调度,
            状态.战场.总循环继续点);
        状态 = 战斗.建立自动区调度(状态);

        for (var i = 0; i < 256; i += 1)
        {
            var 下一步 = 战斗.执行下一名敌方行动(状态);
            if (下一步.战场.动作收尾 is not null)
            {
                状态 = 推进动作后事件(派发器, 下一步);
            }
            else
            {
                状态 = 下一步;
            }

            if (状态.战场.总循环继续点
                == 战场总循环继续点.Phase2前置)
            {
                break;
            }
        }

        Assert.Equal(
            战场总循环继续点.Phase2前置,
            状态.战场.总循环继续点);
        状态 = 战斗.执行Phase2前置(状态);
        状态 = 推进自动阶段S到结束(战斗, 派发器, 状态);
        Assert.Equal(
            战场总循环继续点.Phase2阶段效果,
            状态.战场.总循环继续点);
        状态 = 战斗.执行Phase2阶段效果(状态);
        Assert.Equal(
            战场总循环继续点.Phase2自动调度,
            状态.战场.总循环继续点);
        Assert.Equal((byte)2, 状态.战场.原版回合阶段);
        Assert.Null(状态.战场.战场回合阶段S);
        Assert.Null(状态.战场.动作收尾);
        Assert.False(状态.战场.敌方行动调度.已生成);
        return 状态;
    }

    private static 游戏状态 推进自动阶段S到结束(
        第一阶段战斗控制器 战斗,
        S战场事件派发器 派发器,
        游戏状态 状态)
    {
        var 结果 = 派发器.推进回合阶段S(
            战斗.发布自动阶段S(状态));
        for (var i = 0; i < 256 && 结果.类型 == 剧本推进结果类型.等待; i += 1)
        {
            if (结果.等待?.类型 == 剧本等待类型.单挑
                && 结果.状态.单挑.结果码 is null)
            {
                var 单挑状态 = 结果.状态;
                foreach (var 选择 in new[] { 0, 0, 0, 2, 0, 1 })
                {
                    单挑状态 = 第一阶段单挑系统.提交选择(单挑状态, 选择);
                    if (单挑状态.单挑.结果码 is not null)
                    {
                        break;
                    }
                }

                结果 = 结果 with { 状态 = 单挑状态 };
                continue;
            }

            结果 = 派发器.继续(
                结果.状态,
                建立战场扫描测试输入(结果.等待!));
        }

        Assert.Equal(剧本推进结果类型.场景结束, 结果.类型);
        return 战斗.完成自动阶段S(结果.状态);
    }

    internal static 游戏状态 建立S00首回合状态(只读模组包 模组)
    {
        var 状态 = new 第一阶段战斗控制器(模组)
            .建立第一场战斗(建立S00战前完成状态(模组));
        return 完成S00Phase0(状态, 模组);
    }

    internal static 游戏状态 建立正式玩家踩雷动作后状态(只读模组包 模组)
    {
        var 控制器 = new 第一阶段战斗控制器(模组);
        var 状态 = 建立S00首回合状态(模组);
        var 动作 = 控制器.取得全部合法玩家动作(状态)
            .First(项 => 项.类型 == 玩家战斗动作类型.待命
                && 项.落点 != 状态.战场.单位
                    .First(单位 => 单位.记录号 == 项.行动者记录号).坐标);
        var 单位 = 状态.战场.单位.ToArray();
        var 行动位置 = Array.FindIndex(单位, 项 => 项.记录号 == 动作.行动者记录号);
        单位[行动位置] = 单位[行动位置] with { HP = 500, 可以行动 = true };
        状态 = 状态 with
        {
            战场 = 状态.战场 with
            {
                单位 = 单位,
                原版战场格触发 = 原版战场格触发规则.写入(
                    状态.战场.原版战场格触发,
                    状态.战场.临时全局值.First(项 => 项.名称 == "地图格宽").值,
                    动作.落点,
                    111,
                    2),
                动态地图覆盖 = 状态.战场.动态地图覆盖
                    .Append(new 动态地图覆盖状态(动作.落点, 0, 201, true))
                    .ToArray(),
            },
        };

        var 结果 = 控制器.执行玩家动作(状态, 动作);
        Assert.NotNull(结果.战场.动作收尾);
        Assert.Single(结果.战场.雷具表现事件);
        Assert.Empty(结果.战场.表现事件);
        return 结果;
    }

    private static void 断言状态一致(游戏状态 期望, 游戏状态 实际)
    {
        var 差分 = 游戏状态比较器.比较(期望, 实际);
        Assert.True(
            差分.完全一致,
            string.Join(
                Environment.NewLine,
                差分.差异.Take(10).Select(项 => $"{项.字段路径}: {项.甲值} != {项.乙值}")));
    }

    private static 游戏状态 执行快速宿主更新一次(
        游戏状态 状态,
        只读模组包 模组,
        bool 无画面 = false)
    {
        var 配置 = 无画面
            ? new 兼容引擎运行配置(验收自动完整路线: true)
            : new 兼容引擎运行配置(战斗表现模式: 战斗表现模式.快速);
        using var 宿主 = new 兼容引擎游戏(
            配置);
        var 容器 = new 游戏状态容器(状态);
        const System.Reflection.BindingFlags 私有实例 =
            System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic;
        var 类型 = typeof(兼容引擎游戏);
        类型.GetField("当前游戏", 私有实例)!.SetValue(宿主, 容器);
        var 解释器 = new 第一阶段EEX解释器(模组);
        类型.GetField("剧本解释器", 私有实例)!.SetValue(宿主, 解释器);
        类型.GetField("自由R派发器", 私有实例)!.SetValue(
            宿主,
            new 自由R事件派发器(解释器));
        类型.GetField("S战场派发器", 私有实例)!.SetValue(
            宿主,
            new S战场事件派发器(解释器));
        类型.GetField("战场回合协调器", 私有实例)!.SetValue(
            宿主,
            new 第一阶段战场回合协调器(解释器));
        类型.GetField("战斗控制器", 私有实例)!.SetValue(
            宿主,
            new 第一阶段战斗控制器(模组, 状态.战场.地图号));
        类型.GetMethod("更新战斗", 私有实例)!.Invoke(宿主, null);
        return 容器.当前状态;
    }

    private static (游戏状态 状态, int AI分类七记录号, int 正常AI记录号)
        建立AI分类七敌方行动边界状态(只读模组包 模组)
    {
        var 控制器 = new 第一阶段战斗控制器(模组);
        var 状态 = 建立S00Phase2自动边界(模组);
        状态 = 控制器.建立自动区调度(状态);
        Assert.Equal((byte)2, 状态.战场.原版回合阶段);
        Assert.Equal(战场阵营.敌军, 状态.战场.当前阵营);
        Assert.Equal(
            战场总循环继续点.Phase2自动调度,
            状态.战场.总循环继续点);
        Assert.True(状态.战场.敌方行动调度.已生成);
        Assert.Equal((byte)1, 状态.随机数.概率来源阶段);
        Assert.Equal(
            原版自动记录区规则.普通敌方自动区参数,
            状态.战场.敌方行动调度.原版自动记录区参数);
        var 候选 = 状态.战场.单位
            .Where(项 => 项.原版活动类型 == 2
                && 战场阵营关系.属于敌方(项.阵营)
                && 项.可以行动)
            .OrderBy(项 => 项.原版行动序号)
            .ThenBy(项 => 项.记录号)
            .Take(2)
            .ToArray();
        Assert.Equal(2, 候选.Length);
        var AI分类七记录号 = 候选[0].记录号;
        var 正常AI记录号 = 候选[1].记录号;
        状态 = 状态 with
        {
            战场 = 状态.战场 with
            {
                单位 = 状态.战场.单位.Select(项 => 项.记录号 switch
                {
                    var 记录号 when 记录号 == AI分类七记录号 => 项 with { 原版AI分类 = 7 },
                    var 记录号 when 记录号 == 正常AI记录号 => 项 with { 原版AI分类 = 0 },
                    _ => 项,
                }).ToArray(),
            },
        };
        return (状态, AI分类七记录号, 正常AI记录号);
    }

    private static 游戏状态 完成S00Phase0(
        游戏状态 状态,
        只读模组包 模组)
    {
        var 解释器 = new 第一阶段EEX解释器(模组);
        var 协调器 = new 第一阶段战场回合协调器(解释器);
        var 结果 = 协调器.推进(状态);
        for (var i = 0; i < 2000 && 结果.类型 == 剧本推进结果类型.等待; i += 1)
        {
            var 等待 = 结果.等待!;
            if (等待.类型 == 剧本等待类型.单挑
                && 结果.状态.单挑.结果码 is null)
            {
                var 单挑状态 = 结果.状态;
                foreach (var 选择 in new[] { 0, 0, 0, 2, 0, 1 })
                {
                    单挑状态 = 第一阶段单挑系统.提交选择(单挑状态, 选择);
                    if (单挑状态.单挑.结果码 is not null)
                    {
                        break;
                    }
                }

                结果 = 结果 with { 状态 = 单挑状态 };
            }

            var 输入 = 等待.类型 switch
            {
                剧本等待类型.延时 => new 剧本输入(
                    等待.任务ID,
                    经过兼容时间格: long.MaxValue),
                剧本等待类型.文字 => new 剧本输入(等待.任务ID, 已确认: true),
                剧本等待类型.选择 => new 剧本输入(等待.任务ID, 选择位置: 0),
                剧本等待类型.姓名输入 => new 剧本输入(
                    等待.任务ID,
                    输入文字: "金权"),
                _ => new 剧本输入(等待.任务ID, 外部任务已完成: true),
            };
            结果 = 协调器.推进(结果.状态, 输入);
        }

        Assert.Equal(
            剧本推进结果类型.场景结束,
            结果.类型);
        Assert.Null(结果.状态.战场.战场回合阶段S);
        Assert.Equal("等待玩家选择", 结果.状态.战场.阶段);
        return 结果.状态;
    }

    private static 游戏状态 建立S00战前完成状态(只读模组包 模组)
    {
        var (解释器, 状态) = 建立S00首次推进前边界(模组);
        var 结果 = 解释器.推进(状态);
        结果 = 推进普通剧情到边界(解释器, 结果);
        Assert.True(
            结果.类型 == 剧本推进结果类型.场景结束,
            $"S00战前推进失败：{结果.类型}，"
            + $"{结果.状态.错误与诊断.最近错误系统}："
            + 结果.状态.错误与诊断.最近错误说明);
        return 结果.状态;
    }

    internal static 游戏状态 建立S00首次推进前状态(只读模组包 模组) =>
        建立S00首次推进前边界(模组).状态;

    private static (第一阶段EEX解释器 解释器, 游戏状态 状态)
        建立S00首次推进前边界(只读模组包 模组)
    {
        var 解释器 = new 第一阶段EEX解释器(模组);
        var 状态 = 新游戏状态工厂.建立(
            模组,
            Guid.Parse("81111111-1111-1111-1111-111111111111"),
            new DateTimeOffset(2026, 7, 27, 18, 30, 0, TimeSpan.Zero));
        for (var 场景号 = 1; 场景号 <= 4; 场景号 += 1)
        {
            if (场景号 > 1)
            {
                状态 = 解释器.开始场景(
                    状态,
                    场景号,
                    触发来源: $"战斗测试进入R00场景{场景号}");
            }

            var 场景结果 = 解释器.推进(状态);
            场景结果 = 推进普通剧情到边界(解释器, 场景结果);
            Assert.True(
                场景结果.类型 == 剧本推进结果类型.场景结束,
                $"R00场景{场景号}推进失败：{场景结果.类型}，"
                + $"{场景结果.状态.错误与诊断.最近错误系统}："
                + 场景结果.状态.错误与诊断.最近错误说明);
            状态 = 场景结果.状态;
        }

        var R派发器 = new 自由R事件派发器(解释器);
        int?[] R路线 =
        [
            null,
            1002, 32, 1005, null,
            1004, null, 916, 38, 914, null,
            1008, 914, null, 1005, null,
            1003, null, 4, 1005, null,
            1001,
        ];
        剧本推进结果? R结果 = null;
        foreach (var 目标 in R路线)
        {
            R结果 = 目标 is null
                ? R派发器.开始刷新(状态)
                : R派发器.开始点击(状态, 目标.Value);
            R结果 = 推进R剧情到边界(R派发器, R结果);
            状态 = R结果.状态;
        }

        Assert.NotNull(R结果);
        Assert.Equal(剧本推进结果类型.请求切换剧本, R结果!.类型);
        状态 = 解释器.装入剧本(
            状态,
            new 剧本请求(剧本类别.S战场, 0),
            "战斗测试按真实R00路线进入S00");
        return (解释器, 状态);
    }

    private static 剧本推进结果 推进普通剧情到边界(
        第一阶段EEX解释器 解释器,
        剧本推进结果 结果)
    {
        for (var i = 0; i < 2000 && 结果.类型 == 剧本推进结果类型.等待; i += 1)
        {
            var 等待 = 结果.等待!;
            if (等待.类型 == 剧本等待类型.单挑
                && 结果.状态.单挑.结果码 is null)
            {
                var 单挑状态 = 结果.状态;
                foreach (var 选择 in new[] { 0, 0, 0, 2, 0, 1 })
                {
                    单挑状态 = 第一阶段单挑系统.提交选择(单挑状态, 选择);
                    if (单挑状态.单挑.结果码 is not null)
                    {
                        break;
                    }
                }

                结果 = 结果 with { 状态 = 单挑状态 };
            }

            var 输入 = 等待.类型 switch
            {
                剧本等待类型.延时 => new 剧本输入(
                    等待.任务ID,
                    经过兼容时间格: long.MaxValue),
                剧本等待类型.文字 => new 剧本输入(等待.任务ID, 已确认: true),
                剧本等待类型.选择 => new 剧本输入(等待.任务ID, 选择位置: 0),
                剧本等待类型.姓名输入 => new 剧本输入(
                    等待.任务ID,
                    输入文字: "金权"),
                _ => new 剧本输入(等待.任务ID, 外部任务已完成: true),
            };
            结果 = 解释器.推进(结果.状态, 输入);
        }

        return 结果;
    }

    private static 剧本推进结果 推进R剧情到边界(
        自由R事件派发器 派发器,
        剧本推进结果 结果)
    {
        for (var i = 0; i < 2000 && 结果.类型 == 剧本推进结果类型.等待; i += 1)
        {
            var 等待 = 结果.等待!;
            if (等待.类型 == 剧本等待类型.单挑
                && 结果.状态.单挑.结果码 is null)
            {
                var 单挑状态 = 结果.状态;
                foreach (var 选择 in new[] { 0, 0, 0, 2, 0, 1 })
                {
                    单挑状态 = 第一阶段单挑系统.提交选择(单挑状态, 选择);
                    if (单挑状态.单挑.结果码 is not null)
                    {
                        break;
                    }
                }

                结果 = 结果 with { 状态 = 单挑状态 };
            }

            var 输入 = 等待.类型 switch
            {
                剧本等待类型.延时 => new 剧本输入(
                    等待.任务ID,
                    经过兼容时间格: long.MaxValue),
                剧本等待类型.文字 => new 剧本输入(等待.任务ID, 已确认: true),
                剧本等待类型.选择 => new 剧本输入(等待.任务ID, 选择位置: 0),
                剧本等待类型.姓名输入 => new 剧本输入(
                    等待.任务ID,
                    输入文字: "金权"),
                _ => new 剧本输入(等待.任务ID, 外部任务已完成: true),
            };
            结果 = 派发器.继续(结果.状态, 输入);
        }

        return 结果;
    }

    private static 战场单位状态 写入战场装备(
        战场单位状态 单位,
        装备槽位 槽位,
        int 物品号,
        int 等级 = 1,
        int 经验 = 0) =>
        槽位 switch
        {
            装备槽位.武器 => 单位 with
            {
                武器号 = 物品号,
                武器等级 = 等级,
                武器经验 = 经验,
            },
            装备槽位.防具 => 单位 with
            {
                防具号 = 物品号,
                防具等级 = 等级,
                防具经验 = 经验,
            },
            装备槽位.辅助 => 单位 with
            {
                辅助号 = 物品号,
                辅助等级 = 等级,
                辅助经验 = 经验,
            },
            _ => throw new ArgumentOutOfRangeException(nameof(槽位)),
        };

    private static IReadOnlyList<byte> 建立正式占用表(
        第一阶段战场地图 地图,
        IReadOnlyList<战场单位状态> 单位)
    {
        var 结果 = 原版战场占用表规则.建立空表();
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

    private static (int 等级, int 经验) 读取战场装备成长(
        战场单位状态 单位,
        装备槽位 槽位) =>
        槽位 switch
        {
            装备槽位.武器 => (单位.武器等级, 单位.武器经验),
            装备槽位.防具 => (单位.防具等级, 单位.防具经验),
            装备槽位.辅助 => (单位.辅助等级, 单位.辅助经验),
            _ => throw new ArgumentOutOfRangeException(nameof(槽位)),
        };

    private static int? 读取战场装备(战场单位状态 单位, 装备槽位 槽位) =>
        槽位 switch
        {
            装备槽位.武器 => 单位.武器号,
            装备槽位.防具 => 单位.防具号,
            装备槽位.辅助 => 单位.辅助号,
            _ => throw new ArgumentOutOfRangeException(nameof(槽位)),
        };

    private static int? 读取人物装备(人物运行状态 人物, 装备槽位 槽位) =>
        槽位 switch
        {
            装备槽位.武器 => 人物.武器.物品号,
            装备槽位.防具 => 人物.防具.物品号,
            装备槽位.辅助 => 人物.辅助.物品号,
            _ => throw new ArgumentOutOfRangeException(nameof(槽位)),
        };

    private static (int 等级, int 经验) 读取人物装备成长(
        人物运行状态 人物,
        装备槽位 槽位) =>
        槽位 switch
        {
            装备槽位.武器 => (人物.武器.等级, 人物.武器.经验),
            装备槽位.防具 => (人物.防具.等级, 人物.防具.经验),
            装备槽位.辅助 => (人物.辅助.等级, 人物.辅助.经验),
            _ => throw new ArgumentOutOfRangeException(nameof(槽位)),
        };

    private static string Fnv1a坐标摘要(IReadOnlyList<坐标> 坐标) =>
        Fnv1a(
            "[" + string.Join(",", 坐标.Select(项 => $"[{项.X},{项.Y}]")) + "]");

    private static string Fnv1a整数数组摘要(IReadOnlyList<int[]> 数组) =>
        Fnv1a(
            "[" + string.Join(",", 数组.Select(项 => $"[{string.Join(",", 项)}]")) + "]");

    private static string Fnv1a(string 文本)
    {
        var 摘要 = 2166136261U;
        foreach (var 字符 in 文本)
        {
            摘要 ^= 字符;
            摘要 *= 16777619U;
        }

        return 摘要.ToString("x8", System.Globalization.CultureInfo.InvariantCulture);
    }

    private static 只读模组包 写入职业绝技号表项(
        string 模组目录,
        int 兵种系,
        byte 职业绝技号)
    {
        const string 数据相对路径 = "数据/当前版本战斗常量.json";
        var 清单路径 = Path.Combine(模组目录, 模组包协议.清单文件名);
        var 清单 = 模组包Json.反序列化<模组包清单>(
            File.ReadAllBytes(清单路径));
        var 数据项 = 清单.转换数据.Single(项 => 项.相对路径 == 数据相对路径);
        var 数据路径 = Path.Combine(
            模组目录,
            数据相对路径.Replace('/', Path.DirectorySeparatorChar));
        var 原常量 = 模组包Json.反序列化<当前版本战斗常量>(
            File.ReadAllBytes(数据路径));
        var 职业绝技号表 = 原常量.职业绝技号表.ToArray();
        Assert.InRange(兵种系, 0, 职业绝技号表.Length - 1);
        职业绝技号表[兵种系] = 职业绝技号;
        var 新数据字节 = 模组包Json.序列化(
            原常量 with { 职业绝技号表 = 职业绝技号表 });
        File.WriteAllBytes(数据路径, 新数据字节);

        var 新清单 = 清单 with
        {
            转换数据 = 清单.转换数据.Select(项 => 项.相对路径 == 数据相对路径
                ? 项 with
                {
                    字节数 = 新数据字节.LongLength,
                    SHA256 = Convert.ToHexStringLower(
                        System.Security.Cryptography.SHA256.HashData(新数据字节)),
                }
                : 项).ToArray(),
        };
        File.WriteAllBytes(清单路径, 模组包Json.序列化(新清单));
        return 只读模组包.打开(模组目录);
    }

    private static 只读模组包 删除精确R01并更新清单(string 模组目录)
    {
        const string 原始相对路径 = "R_01.EEX";
        const string 数据相对路径 = "数据/剧本/R_01.json";
        var 清单路径 = Path.Combine(模组目录, 模组包协议.清单文件名);
        var 清单 = 模组包Json.反序列化<模组包清单>(
            File.ReadAllBytes(清单路径));
        Assert.Contains(清单.原始文件, 项 => 项.相对路径 == 原始相对路径);
        Assert.Contains(清单.转换数据, 项 => 项.相对路径 == 数据相对路径);
        Assert.Contains(清单.转换数据, 项 => 项.相对路径 == "数据/剧本/R_02.json");

        var 原始文件 = 清单.原始文件
            .Where(项 => 项.相对路径 != 原始相对路径)
            .ToArray();
        var 转换数据 = 清单.转换数据
            .Where(项 => 项.相对路径 != 数据相对路径)
            .ToArray();
        File.Delete(Path.Combine(
            模组目录,
            数据相对路径.Replace('/', Path.DirectorySeparatorChar)));
        var 新清单 = 清单 with
        {
            原始文件 = 原始文件,
            转换数据 = 转换数据,
            模组内容SHA256 = 计算模组内容摘要(清单, 原始文件),
        };
        File.WriteAllBytes(清单路径, 模组包Json.序列化(新清单));
        return 只读模组包.打开(模组目录);
    }

    private static string 计算模组内容摘要(
        模组包清单 清单,
        IEnumerable<原始文件清单项> 原始文件)
    {
        using var 哈希 = System.Security.Cryptography.IncrementalHash.CreateHash(
            System.Security.Cryptography.HashAlgorithmName.SHA256);
        添加字符串(模组包协议.协议名称);
        添加字符串(清单.引擎规则版本);
        添加字符串(清单.格式适配器版本);
        添加字符串(清单.导入器版本);
        Span<byte> 整数字节 = stackalloc byte[sizeof(long)];
        foreach (var 文件 in 原始文件.OrderBy(项 => 项.相对路径, StringComparer.Ordinal))
        {
            添加字符串(文件.相对路径);
            System.Buffers.Binary.BinaryPrimitives.WriteInt64LittleEndian(整数字节, 文件.字节数);
            哈希.AppendData(整数字节);
            添加字符串(文件.SHA256);
            添加字符串(文件.职责);
        }

        return Convert.ToHexStringLower(哈希.GetHashAndReset());

        void 添加字符串(string 值)
        {
            var 字节 = System.Text.Encoding.UTF8.GetBytes(值);
            Span<byte> 长度 = stackalloc byte[sizeof(int)];
            System.Buffers.Binary.BinaryPrimitives.WriteInt32LittleEndian(长度, 字节.Length);
            哈希.AppendData(长度);
            哈希.AppendData(字节);
        }
    }

    private static void 复制目录(string 来源目录, string 目标目录)
    {
        foreach (var 来源文件 in Directory.EnumerateFiles(
                     来源目录,
                     "*",
                     SearchOption.AllDirectories))
        {
            var 相对路径 = Path.GetRelativePath(来源目录, 来源文件);
            var 目标文件 = Path.Combine(目标目录, 相对路径);
            Directory.CreateDirectory(Path.GetDirectoryName(目标文件)!);
            File.Copy(来源文件, 目标文件, overwrite: false);
        }
    }

    private static void 安全删除复制模组目录(string? 目录)
    {
        if (string.IsNullOrWhiteSpace(目录))
        {
            return;
        }

        var 完整路径 = Path.GetFullPath(目录);
        var 临时根 = Path.GetFullPath(Path.GetTempPath())
            .TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
        var 父目录 = Path.GetDirectoryName(完整路径);
        var 目录名 = Path.GetFileName(完整路径);
        var 是旧AI测试目录 = 目录名.StartsWith(
            "曹操传兼容引擎AI模式0职业绝技9测试-",
            StringComparison.Ordinal);
        var 是新E5测试目录 = 目录名.StartsWith(
            "曹操传兼容引擎E5精确R交接测试-",
            StringComparison.Ordinal);
        var 允许删除 = (是旧AI测试目录
                && string.Equals(
                    父目录,
                    临时根,
                    StringComparison.OrdinalIgnoreCase))
            || (是新E5测试目录
                && string.Equals(父目录, 取得测试产物根(), StringComparison.OrdinalIgnoreCase));
        if (Directory.Exists(完整路径)
            && 允许删除)
        {
            Directory.Delete(完整路径, recursive: true);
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

    private static 只读模组包? 打开真实模组包()
    {
        var 路径 = Environment.GetEnvironmentVariable("E5_TEST_PACKAGE_DIR");
        if (string.IsNullOrWhiteSpace(路径))
        {
            throw new InvalidOperationException(
                "未设置E5_TEST_PACKAGE_DIR，真实模组测试没有执行。");
        }

        return 只读模组包.打开(路径);
    }
}
