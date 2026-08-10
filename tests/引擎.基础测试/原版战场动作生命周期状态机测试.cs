using System.Buffers.Binary;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using 引擎.核心.存档;
using 引擎.核心.模组;
using 引擎.核心.状态;
using 引擎.剧本;
using 引擎.战斗;
using 引擎.数据.模组包;

namespace 引擎.基础测试;

/// <summary>
/// 0x45B5FE不能只用“最终稳定”验收：这里直接记录正式派发器每次调用
/// 实际经过的阶段、S扫描/零HP确认次数和随机快照。故意把第二次扫描前新造的
/// 零HP记录留在场上，以击穿旧版“最多115轮重扫直到稳定”的实现。
/// </summary>
public sealed class 原版战场动作生命周期状态机测试
{
    [Fact]
    [Trait("类别", "真实模组")]
    public void State5特殊后缀只扫描候选零HP且不写候选表现FIFO或随机()
    {
        var (模组, 解释器, 候选) = 建立生命周期状态(敌方HP: 0);
        候选 = 追加单位到正式占用表(
            候选,
            模组,
            建立单位(114, 10, 战场阵营.敌军, 2, 0, new 坐标(9, 3)));
        候选 = 追加单位到正式占用表(
            候选,
            模组,
            建立单位(2, 2, 战场阵营.敌军, 2, 0, new 坐标(8, 3)));
        var 候选FIFO = 候选.战场.表现事件.ToArray();
        var 候选随机 = 模组包Json.序列化(候选.随机数);

        var 结果 = new S战场事件派发器(解释器)
            .执行State5四零六五D九特殊后缀(候选);

        Assert.Equal([2, 8, 114], 结果.正式离场记录号);
        Assert.Equal([2, 8, 114], 结果.瞬态事件切片.Select(项 => 项.来源记录号));
        Assert.Equal(0x08, 结果.顶层重派标志);
        Assert.All(
            结果.正式离场记录号,
            记录号 => Assert.Equal(
                3,
                结果.状态.战场.单位.Single(项 => 项.记录号 == 记录号).原版活动类型));
        Assert.Equal(候选FIFO, 结果.状态.战场.表现事件);
        Assert.Equal(候选随机, 模组包Json.序列化(结果.状态.随机数));
    }

    [Fact]
    [Trait("类别", "真实模组")]
    public void State5特殊后缀保留候选D19动作尾继续点并完全绕过奖励调度()
    {
        var (_, 解释器, 候选) = 建立生命周期状态(敌方HP: 0);
        候选 = 附加野球拳生产状态(候选, 野球拳续执行点.目标后四零六五D九);
        候选 = 战场动作收尾器.发布特殊包装四零六五D九(候选);
        var D19 = 模组包Json.序列化(候选.战场.野球拳续执行状态);
        var 动作尾 = 模组包Json.序列化(候选.战场.动作收尾);
        var 调度 = 奖励调度快照(候选);
        var 随机 = 模组包Json.序列化(候选.随机数);
        var 下一生命周期 = 候选.战场.下一动作生命周期序号;

        var 结果 = new S战场事件派发器(解释器)
            .执行State5四零六五D九特殊后缀(候选);

        Assert.Equal(D19, 模组包Json.序列化(结果.状态.战场.野球拳续执行状态));
        Assert.Equal(动作尾, 模组包Json.序列化(结果.状态.战场.动作收尾));
        Assert.Equal(下一生命周期, 结果.状态.战场.下一动作生命周期序号);
        Assert.Equal(调度, 奖励调度快照(结果.状态));
        Assert.Equal(随机, 模组包Json.序列化(结果.状态.随机数));
        Assert.Equal(战斗结果.未结束, 结果.状态.战场.结果);
        Assert.False(结果.状态.战场.胜利事件已发布);
        Assert.False(结果.状态.战场.失败事件已发布);
    }

    [Fact]
    [Trait("类别", "真实模组")]
    public void ABC18三恢复显式确认屏障后继续主协同第二S并发布胜利()
    {
        var (模组, 解释器, 状态) = 建立生命周期状态(敌方HP: 0);
        var 主角 = 状态.战场.单位.Single(项 => 项.记录号 == 0);
        状态 = new 第一阶段战斗控制器(模组).执行玩家动作(
            状态,
            new 玩家战斗动作(主角.记录号, 主角.坐标, 玩家战斗动作类型.待命));
        var 派发器 = new S战场事件派发器(解释器);
        var 到屏障 = 派发器.推进动作收尾(状态);
        Assert.Equal(战场动作收尾阶段.等待离场表现, 到屏障.状态.战场.动作收尾?.阶段);

        var 完成 = ABC18_03携带引用确认并完成动作收尾(
            派发器,
            到屏障.状态,
            到屏障.状态.战场.离场表现屏障!.引用,
            快速表现: true);

        Assert.Contains(战场动作收尾阶段.主行动者二次行动, 完成.阶段轨迹);
        Assert.Contains(战场动作收尾阶段.第二次S事件扫描, 完成.阶段轨迹);
        Assert.Equal(0, 完成.本次零HP确认次数);
        var 最终 = 推进到动作收尾稳定(派发器, 完成);
        Assert.True(最终.战场.胜利事件已发布);
        Assert.Equal(战斗结果.胜利, 最终.战场.结果);
        Assert.Null(最终.战场.动作收尾);
        Assert.Null(最终.战场.离场表现屏障);
    }

    [Fact]
    [Trait("类别", "真实模组")]
    public void ABC18三恢复完整与快速消费同一屏障后最终规则状态全等()
    {
        var (模组, 解释器, 状态) = 建立生命周期状态(敌方HP: 0);
        var 主角 = 状态.战场.单位.Single(项 => 项.记录号 == 0);
        状态 = new 第一阶段战斗控制器(模组).执行玩家动作(
            状态,
            new 玩家战斗动作(主角.记录号, 主角.坐标, 玩家战斗动作类型.待命));
        var 派发器 = new S战场事件派发器(解释器);
        var 到屏障 = 派发器.推进动作收尾(状态).状态;
        var 引用 = 到屏障.战场.离场表现屏障!.引用;

        var 完整推进 = ABC18_03携带引用确认并完成动作收尾(
            派发器,
            到屏障,
            引用,
            快速表现: false);
        var 完整 = 推进到动作收尾稳定(派发器, 完整推进);
        var 快速派发器 = new S战场事件派发器(解释器);
        var 快速推进 = ABC18_03携带引用确认并完成动作收尾(
            快速派发器,
            到屏障,
            引用,
            快速表现: true);
        var 快速 = 推进到动作收尾稳定(快速派发器, 快速推进);

        Assert.True(游戏状态比较器.比较(完整, 快速).完全一致);
        Assert.Null(完整.战场.离场表现屏障);
        Assert.Null(快速.战场.离场表现屏障);
    }

    [Fact]
    [Trait("类别", "真实模组")]
    public void 连续完整动作发布生成单调且存档稳定的生命周期ID()
    {
        var (模组, 解释器, 状态) = 建立生命周期状态(敌方HP: 100);
        var 控制器 = new 第一阶段战斗控制器(模组);
        var 派发器 = new S战场事件派发器(解释器);
        var 主角 = 状态.战场.单位.Single(项 => 项.记录号 == 0);

        var 第一次 = 控制器.执行玩家动作(
            状态,
            new 玩家战斗动作(主角.记录号, 主角.坐标, 玩家战斗动作类型.待命));
        var 第一次ID = Assert.IsType<战场动作收尾状态>(第一次.战场.动作收尾).生命周期ID;
        var 第一次下一序号 = 第一次.战场.下一动作生命周期序号;
        var 第一次回读 = 存档回归工具.写出销毁并读回(
            第一次,
            模组,
            "第一项动作生命周期身份");

        Assert.Equal(0, 第一次ID);
        Assert.Equal(1, 第一次下一序号);
        Assert.Equal(
            第一次ID,
            Assert.IsType<战场动作收尾状态>(第一次回读.战场.动作收尾).生命周期ID);
        Assert.Equal(第一次下一序号, 第一次回读.战场.下一动作生命周期序号);

        var 第一次完成 = 派发器.推进动作收尾(第一次回读).状态;
        Assert.Null(第一次完成.战场.动作收尾);
        var 第二次主角 = 第一次完成.战场.单位.Single(项 => 项.记录号 == 主角.记录号);
        var 第二次 = 控制器.执行玩家动作(
            第一次完成,
            new 玩家战斗动作(第二次主角.记录号, 第二次主角.坐标, 玩家战斗动作类型.待命));

        Assert.Equal(
            1,
            Assert.IsType<战场动作收尾状态>(第二次.战场.动作收尾).生命周期ID);
        Assert.Equal(2, 第二次.战场.下一动作生命周期序号);
    }

    [Fact]
    [Trait("类别", "真实模组")]
    public void 生命周期序号为longMaxValue减一时正式生产者拒绝且不生成耗尽状态()
    {
        var (模组, _, 状态) = 建立生命周期状态(敌方HP: 100);
        var 耗尽前 = 状态 with
        {
            战场 = 状态.战场 with
            {
                下一动作生命周期序号 = long.MaxValue - 1,
            },
        };
        var 拒绝前逐字段快照 = 模组包Json.序列化(耗尽前);
        var 主角 = 耗尽前.战场.单位.Single(项 => 项.记录号 == 0);
        var 控制器 = new 第一阶段战斗控制器(模组);

        var 异常 = Assert.Throws<InvalidOperationException>(
            () => 控制器.执行玩家动作(
                耗尽前,
                new 玩家战斗动作(主角.记录号, 主角.坐标, 玩家战斗动作类型.待命)));

        Assert.Contains("不能继续分配", 异常.Message);
        Assert.Equal(拒绝前逐字段快照, 模组包Json.序列化(耗尽前));
        Assert.Equal(long.MaxValue - 1, 耗尽前.战场.下一动作生命周期序号);
        Assert.Null(耗尽前.战场.动作收尾);
    }

    [Fact]
    [Trait("类别", "真实模组")]
    public void v18等待离场表现由正式生产者携带BarrierRef和不可变切片()
    {
        var (模组, 解释器, 状态) = 建立生命周期状态(敌方HP: 0);
        var 控制器 = new 第一阶段战斗控制器(模组);
        var 主角 = 状态.战场.单位.Single(项 => 项.记录号 == 0);
        var 动作后 = 控制器.执行玩家动作(
            状态,
            new 玩家战斗动作(主角.记录号, 主角.坐标, 玩家战斗动作类型.待命));
        var 等待离场 = new S战场事件派发器(解释器).推进动作收尾(动作后).状态;

        Assert.Equal(战场动作收尾阶段.等待离场表现, 等待离场.战场.动作收尾?.阶段);
        var 屏障 = Assert.IsType<战场离场表现屏障状态>(等待离场.战场.离场表现屏障);
        Assert.Equal(等待离场.战场.动作收尾?.生命周期ID, 屏障.引用.生命周期ID);
        Assert.Single(屏障.事件切片);
        游戏状态核对器.核对(等待离场, 模组);
        游戏状态核对器.核对可保存边界(等待离场);
    }

    [Fact]
    [Trait("类别", "真实模组")]
    public void v18BarrierRef首次S令牌和不可变切片结构可原样存档回读()
    {
        var (模组, 解释器, 状态) = 建立生命周期状态(敌方HP: 0);
        var 控制器 = new 第一阶段战斗控制器(模组);
        var 主角 = 状态.战场.单位.Single(项 => 项.记录号 == 0);
        var 动作后 = 控制器.执行玩家动作(
            状态,
            new 玩家战斗动作(主角.记录号, 主角.坐标, 玩家战斗动作类型.待命));
        var 等待离场 = new S战场事件派发器(解释器).推进动作收尾(动作后).状态;
        var 收尾 = Assert.IsType<战场动作收尾状态>(等待离场.战场.动作收尾);
        var 正式屏障 = Assert.IsType<战场离场表现屏障状态>(等待离场.战场.离场表现屏障);

        游戏状态核对器.核对(等待离场, 模组);
        游戏状态核对器.核对可保存边界(等待离场);
        var 回读 = 存档回归工具.写出销毁并读回(等待离场, 模组, "v18离场屏障结构");

        Assert.Equal(收尾.生命周期ID, 回读.战场.离场表现屏障?.引用.生命周期ID);
        Assert.Equal(正式屏障.首次S完成令牌, 回读.战场.离场表现屏障?.首次S完成令牌);
        Assert.Equal(
            模组包Json.序列化(正式屏障.事件切片),
            模组包Json.序列化(回读.战场.离场表现屏障?.事件切片));
    }

    [Theory]
    [Trait("类别", "真实模组")]
    [InlineData(坏屏障切片情形.切片项为空, "战场.离场表现屏障.事件切片[0]")]
    [InlineData(坏屏障切片情形.事件为空, "战场.离场表现屏障.事件切片[0].事件")]
    [InlineData(坏屏障切片情形.事件类型非退场, "战场.离场表现屏障.事件切片[0].事件.类型")]
    [InlineData(坏屏障切片情形.事件目标来源不匹配, "战场.离场表现屏障.事件切片[0].事件.目标.记录号")]
    [InlineData(坏屏障切片情形.事件结算后目标来源不匹配, "战场.离场表现屏障.事件切片[0].事件.目标结算后.记录号")]
    public void v18等待离场切片坏事件载荷在核对和保存时都明确拒绝(
        坏屏障切片情形 情形,
        string 期望路径)
    {
        var (模组, 坏状态) = 建立v18坏屏障切片状态(情形);

        var 核对异常 = Assert.Throws<游戏状态核对异常>(
            () => 游戏状态核对器.核对(坏状态, 模组));
        Assert.Equal(期望路径, 核对异常.字段路径);

        var 目录 = Path.Combine(Path.GetTempPath(), $"生命周期坏屏障-{Guid.NewGuid():N}");
        try
        {
            var 保存异常 = Assert.Throws<游戏状态核对异常>(
                () => 新引擎存档写入器.保存(
                    坏状态,
                    模组,
                    目录,
                    null,
                    "坏屏障必须拒绝",
                    "",
                    new DateTimeOffset(2026, 8, 9, 12, 0, 0, TimeSpan.Zero),
                    Guid.NewGuid()));
            Assert.Equal(期望路径, 保存异常.字段路径);
        }
        finally
        {
            if (Directory.Exists(目录))
            {
                Directory.Delete(目录, recursive: true);
            }
        }
    }

    [Fact]
    [Trait("类别", "真实模组")]
    public void 玩家普通动作严格经过首次扫描零HP离场二次行动协同逆序和第二扫描()
    {
        var (模组, 解释器, 状态) = 建立生命周期状态(敌方HP: 10000);
        var 控制器 = new 第一阶段战斗控制器(模组);
        var 单位 = 状态.战场.单位.Select(项 => 项.记录号 switch
        {
            0 => 项 with { 坐标 = new 坐标(7, 4) },
            7 => 项 with { 坐标 = new 坐标(6, 3), 可以行动 = true, 原版行动状态位 = 0 },
            9 => 项 with { 坐标 = new 坐标(8, 3), 可以行动 = true, 原版行动状态位 = 0 },
            _ => 项,
        }).ToArray();
        var 初始零HP = 建立单位(10, 12, 战场阵营.敌军, 2, 0, new 坐标(9, 3));
        状态 = 状态 with
        {
            战场 = 状态.战场 with
            {
                单位 = 单位.Append(初始零HP).ToArray(),
                原版地图占用表 = 建立正式占用表(
                    模组,
                    状态.战场.地图号,
                    单位.Append(初始零HP).ToArray()),
            },
        };
        var 主角 = 状态.战场.单位.Single(项 => 项.记录号 == 0);
        状态 = 控制器.执行玩家动作(
            状态,
            new 玩家战斗动作(主角.记录号, 主角.坐标, 玩家战斗动作类型.围攻, 8));
        // 正式围攻链按原版收集为9、7；收尾游标从末项开始，实际二次行动顺序为7、9。
        Assert.Equal([9, 7], 状态.战场.动作收尾?.协同参加记录号);

        var 派发器 = new S战场事件派发器(解释器);
        var 首次 = 派发器.推进动作收尾(状态);

        断言推进(
            首次,
            [战场动作收尾阶段.首次S事件扫描, 战场动作收尾阶段.确认零HP],
            S扫描次数: 1,
            零HP确认次数: 1,
            "玩家首次扫描到离场表现");
        Assert.Equal(战场动作收尾阶段.等待离场表现, 首次.状态.战场.动作收尾?.阶段);

        // 这名单位模拟第一次S正文或离场表现以外的正式状态变化。
        // 它只能留给第二次S扫描看见，绝不能回到0x43BC2A再确认一次。
        var 第二扫描新零HP = 建立单位(11, 13, 战场阵营.敌军, 2, 0, new 坐标(9, 3));
        var 继续状态 = 追加单位到正式占用表(首次.状态, 模组, 第二扫描新零HP);
        var 继续 = ABC18_03携带引用确认并完成动作收尾(
            派发器,
            继续状态,
            首次.状态.战场.离场表现屏障!.引用,
            快速表现: true);

        断言推进(
            继续,
            [
                战场动作收尾阶段.主行动者二次行动,
                战场动作收尾阶段.协同参加者二次行动,
                战场动作收尾阶段.第二次S事件扫描,
                战场动作收尾阶段.胜负与奖励,
            ],
            S扫描次数: 1,
            零HP确认次数: 0,
            "玩家离场后续阶段");
        Assert.Contains(继续.状态.战场.单位, 项 => 项.记录号 == 第二扫描新零HP.记录号
            && 项.原版活动类型 == 2 && 项.HP == 0);
        Assert.True(继续.状态.战场.单位.Single(项 => 项.记录号 == 主角.记录号).可以行动);
    }

    [Fact]
    [Trait("类别", "真实模组")]
    public void 敌方动作只在第二次扫描以后消费重排()
    {
        var (模组, 解释器, 状态) = 建立生命周期状态(敌方HP: 100);
        var 单位 = 状态.战场.单位.Select(项 => 项.记录号 switch
        {
            // 让AI有相邻且高血量的合法普攻对象，避免测试误落入
            // “没有写0x02动作位”的原地/失败分支。
            0 => 项 with { 坐标 = new 坐标(7, 4), HP = 5000, 可以行动 = false },
            8 => 项 with
            {
                记录号 = 35,
                可以行动 = true,
                原版行动序号 = 0,
                AI方针 = "原脚本方针2",
                原版阵营分类 = 2,
            },
            _ => 项,
        }).ToArray();
        var 敌人 = 单位.Single(项 => 项.记录号 == 35);
        状态 = 状态 with
        {
            随机数 = 状态.随机数 with
            {
                当前使用方 = 战场阵营.敌军,
                概率来源阶段 = 1,
                当前回合概率表 = Enumerable.Repeat(99, 200).ToArray(),
            },
            战场 = 状态.战场 with
            {
                当前阵营 = 战场阵营.敌军,
                原版回合阶段 = 2,
                总循环继续点 = 战场总循环继续点.Phase2自动调度,
                阶段 = "等待phase2自动调度",
                单位 = 单位,
                原版地图占用表 = 建立正式占用表(模组, 状态.战场.地图号, 单位),
                敌方行动调度 = new 敌方行动调度状态(
                    true,
                    0,
                    false,
                    0,
                    原版自动记录区规则.普通敌方自动区参数),
            },
        };

        var 控制器 = new 第一阶段战斗控制器(模组);
        状态 = 控制器.执行下一名敌方行动(状态);
        Assert.True(
            状态.战场.动作收尾?.入口 == 战场动作收尾入口.敌方普通动作,
            $"敌方阶段={状态.战场.阶段};阵营={状态.战场.当前阵营};"
            + $"调度={状态.战场.敌方行动调度};单位="
            + string.Join(',', 状态.战场.单位.Select(项 =>
                $"{项.记录号}/{项.原版行动序号}/{项.可以行动}/{项.原版活动类型}/{项.HP}")));
        Assert.Equal(0, 状态.战场.敌方行动调度.当前行动序号);

        var 推进 = new S战场事件派发器(解释器).推进动作收尾(状态);
        断言推进(
            推进,
            [
                战场动作收尾阶段.首次S事件扫描,
                战场动作收尾阶段.确认零HP,
                战场动作收尾阶段.主行动者二次行动,
                战场动作收尾阶段.第二次S事件扫描,
                战场动作收尾阶段.消费敌方重排,
                战场动作收尾阶段.胜负与奖励,
            ],
            S扫描次数: 2,
            零HP确认次数: 1,
            "敌方动作到重排");
        Assert.False(推进.状态.战场.敌方行动调度.请求重排);
    }

    [Fact]
    [Trait("类别", "真实模组")]
    public void 第二次扫描新造零HP绝不回环确认()
    {
        var (模组, 解释器, 状态) = 建立生命周期状态(敌方HP: 0);
        var 控制器 = new 第一阶段战斗控制器(模组);
        var 主角 = 状态.战场.单位.Single(项 => 项.记录号 == 0);
        状态 = 控制器.执行玩家动作(
            状态,
            new 玩家战斗动作(主角.记录号, 主角.坐标, 玩家战斗动作类型.待命));
        var 派发器 = new S战场事件派发器(解释器);
        var 首次 = 派发器.推进动作收尾(状态);
        var 新零HP = 建立单位(11, 13, 战场阵营.敌军, 2, 0, new 坐标(10, 3));
        var 第二次 = ABC18_03携带引用确认并完成动作收尾(
            派发器,
            追加单位到正式占用表(首次.状态, 模组, 新零HP),
            首次.状态.战场.离场表现屏障!.引用,
            快速表现: true);

        Assert.Equal(1, 首次.本次零HP确认次数);
        Assert.Equal(0, 第二次.本次零HP确认次数);
        Assert.DoesNotContain(战场动作收尾阶段.确认零HP, 第二次.阶段轨迹);
        Assert.Contains(第二次.状态.战场.单位, 项 => 项.记录号 == 新零HP.记录号 && 项.在场);
    }

    [Fact]
    [Trait("类别", "真实模组")]
    public void 最外层取消只扫描一次并保留行动权()
    {
        var (模组, 解释器, 状态) = 建立生命周期状态(敌方HP: 0);
        var 主角 = 状态.战场.单位.Single(项 => 项.记录号 == 0);
        状态 = 状态 with
        {
            战场 = 状态.战场 with
            {
                当前选择记录号 = 主角.记录号,
                菜单层级 = 0,
                当前移动路径 = [],
            },
        };

        var 取消后 = new 第一阶段战斗控制器(模组).取消选择(状态);
        Assert.Equal(战场动作收尾入口.玩家最外层取消, 取消后.战场.动作收尾?.入口);
        var 推进 = new S战场事件派发器(解释器).推进动作收尾(取消后);

        断言推进(
            推进,
            [战场动作收尾阶段.首次S事件扫描, 战场动作收尾阶段.胜负与奖励],
            S扫描次数: 1,
            零HP确认次数: 0,
            "玩家最外层取消");
        Assert.True(推进.状态.战场.单位.Single(项 => 项.记录号 == 主角.记录号).可以行动);
    }

    [Fact]
    [Trait("类别", "真实模组")]
    public void 内层目标凌波和移动撤销不发布收尾而第二次根取消才发布()
    {
        var (模组, _, 状态) = 建立生命周期状态(敌方HP: 100);
        var 控制器 = new 第一阶段战斗控制器(模组);
        var 主角 = 状态.战场.单位.Single(项 => 项.记录号 == 0);

        var 目标取消 = 状态 with
        {
            战场 = 状态.战场 with
            {
                当前选择记录号 = 主角.记录号,
                菜单层级 = 2,
                玩家待执行动作 = "普通攻击",
            },
        };
        Assert.Null(控制器.取消选择(目标取消).战场.动作收尾);

        var 凌波取消 = 目标取消 with
        {
            战场 = 目标取消.战场 with { 玩家待执行动作 = "凌波微步额外移动" },
        };
        Assert.Null(控制器.取消选择(凌波取消).战场.动作收尾);

        var 移动后 = 状态 with
        {
            战场 = 状态.战场 with
            {
                当前选择记录号 = 主角.记录号,
                菜单层级 = 1,
                当前移动路径 = [主角.坐标, 主角.坐标],
            },
        };
        var 撤销后 = 控制器.取消选择(移动后);
        Assert.Null(撤销后.战场.动作收尾);
        Assert.Equal(主角.记录号, 撤销后.战场.当前选择记录号);
        Assert.NotNull(控制器.取消选择(撤销后).战场.动作收尾);
    }

    [Fact]
    [Trait("类别", "真实模组")]
    public void 正式离场等待态可保存且停在屏障不重扫不推进后续阶段()
    {
        var (模组, 解释器, 状态) = 建立生命周期状态(敌方HP: 0);
        var 控制器 = new 第一阶段战斗控制器(模组);
        var 主角 = 状态.战场.单位.Single(项 => 项.记录号 == 0);
        状态 = 控制器.执行玩家动作(
            状态,
            new 玩家战斗动作(主角.记录号, 主角.坐标, 玩家战斗动作类型.待命));
        var 派发器 = new S战场事件派发器(解释器);
        var 到屏障 = 派发器.推进动作收尾(状态);
        var 随机屏障 = 随机快照(到屏障.状态);
        var 屏障收尾 = Assert.IsType<战场动作收尾状态>(到屏障.状态.战场.动作收尾);
        var 屏障 = Assert.IsType<战场离场表现屏障状态>(到屏障.状态.战场.离场表现屏障);
        游戏状态核对器.核对可保存边界(到屏障.状态);
        var 回读 = 存档回归工具.写出销毁并读回(
            到屏障.状态,
            模组,
            "正式离场等待态");

        Assert.Equal(随机屏障, 随机快照(回读));
        Assert.Equal(
            模组包Json.序列化(屏障收尾),
            模组包Json.序列化(回读.战场.动作收尾));
        Assert.Equal(
            模组包Json.序列化(屏障),
            模组包Json.序列化(回读.战场.离场表现屏障));
        Assert.Equal(战场动作收尾阶段.等待离场表现, 回读.战场.动作收尾?.阶段);
    }

    [Fact]
    [Trait("类别", "真实模组")]
    public void 野球拳目标后特殊包装恰好一次S和零HP后交还生产者且不进奖励()
    {
        var (_, 解释器, 状态) = 建立生命周期状态(敌方HP: 100);
        状态 = 附加野球拳生产状态(状态, 野球拳续执行点.目标后四零六五D九);
        var 生产状态 = Assert.IsType<野球拳续执行状态>(状态.战场.野球拳续执行状态);
        var 派发器 = new S战场事件派发器(解释器);

        var 结果 = 派发器.开始特殊包装四零六五D九(状态);

        Assert.Equal(1, 结果.本次S事件扫描次数);
        Assert.Equal(1, 结果.本次零HP确认次数);
        Assert.DoesNotContain(战场动作收尾阶段.胜负与奖励, 结果.阶段轨迹);
        Assert.Null(结果.状态.战场.野球拳续执行状态);
        Assert.Equal(战场动作收尾入口.玩家动作完成, 结果.状态.战场.动作收尾?.入口);
        Assert.Equal(战场动作收尾阶段.首次S事件扫描, 结果.状态.战场.动作收尾?.阶段);
        Assert.Equal(战斗结果.未结束, 结果.状态.战场.结果);
        Assert.False(结果.状态.战场.胜利事件已发布);
        Assert.False(结果.状态.战场.失败事件已发布);
    }

    [Fact]
    [Trait("类别", "真实模组")]
    public void 特殊包装实际S扫描必须空触发且合法生产续点可核对保存回读()
    {
        var (模组, _, 状态) = 建立生命周期状态(敌方HP: 100);
        var 扫描中 = 建立特殊包装扫描状态(
            状态,
            野球拳续执行点.目标后四零六五D九,
            动作后触发: null);

        游戏状态核对器.核对(扫描中, 模组);
        游戏状态核对器.核对可保存边界(扫描中);
        var 回读 = 存档回归工具.写出销毁并读回(
            扫描中,
            模组,
            "特殊4065实际S扫描空触发");

        Assert.True(回读.战场.事件扫描中);
        Assert.Equal(战场动作收尾入口.特殊包装四零六五D九, 回读.战场.动作收尾?.入口);
        Assert.Null(回读.战场.动作收尾?.动作后触发);
        Assert.Equal(
            野球拳续执行点.目标后四零六五D九,
            回读.战场.野球拳续执行状态?.续点);
    }

    [Fact]
    [Trait("类别", "真实模组")]
    public void 普通扫描空触发仍拒绝而特殊扫描伪造触发也拒绝且输入不变()
    {
        var (模组, _, 状态) = 建立生命周期状态(敌方HP: 100);
        var 主角 = 状态.战场.单位.Single(项 => 项.记录号 == 0);
        var 特殊空触发 = 建立特殊包装扫描状态(
            状态,
            野球拳续执行点.目标后四零六五D九,
            动作后触发: null);
        var 普通空触发 = 特殊空触发 with
        {
            战场 = 特殊空触发.战场 with
            {
                野球拳续执行状态 = null,
                动作收尾 = 特殊空触发.战场.动作收尾! with
                {
                    入口 = 战场动作收尾入口.玩家动作完成,
                },
            },
        };
        var 伪造触发 = 建立特殊包装扫描状态(
            状态,
            野球拳续执行点.施术者后四零六五D九,
            new 战场动作后触发状态(
                主角.记录号,
                主角.静态人物号,
                主角.阵营,
                主角.坐标));

        断言核对拒绝且输入不变(普通空触发, 模组);
        断言核对拒绝且输入不变(伪造触发, 模组);
    }

    [Theory]
    [Trait("类别", "真实模组")]
    [InlineData(true, 野球拳续执行点.目标后四零六五D九)]
    [InlineData(false, 野球拳续执行点.单场交锋)]
    public void 特殊扫描缺生产状态或生产续点错误必须拒绝且输入不变(
        bool 清除生产状态,
        野球拳续执行点 续点)
    {
        var (模组, _, 状态) = 建立生命周期状态(敌方HP: 100);
        var 非法 = 建立特殊包装扫描状态(状态, 续点, 动作后触发: null);
        if (清除生产状态)
        {
            非法 = 非法 with
            {
                战场 = 非法.战场 with { 野球拳续执行状态 = null },
            };
        }

        断言核对拒绝且输入不变(非法, 模组);
    }

    [Fact]
    [Trait("类别", "真实模组")]
    public void 特殊包装缺生产状态错续点或已有动作尾都拒绝且输入不变()
    {
        var (模组, 解释器, 状态) = 建立生命周期状态(敌方HP: 100);
        var 派发器 = new S战场事件派发器(解释器);
        var 错续点 = 附加野球拳生产状态(状态, 野球拳续执行点.单场交锋);
        var 主角 = 状态.战场.单位.Single(项 => 项.记录号 == 0);
        var 已有普通动作尾 = new 第一阶段战斗控制器(模组).执行玩家动作(
            状态,
            new 玩家战斗动作(主角.记录号, 主角.坐标, 玩家战斗动作类型.待命));
        var 已有动作尾 = 附加野球拳生产状态(
            已有普通动作尾,
            野球拳续执行点.目标后四零六五D九);

        foreach (var 非法 in new[] { 状态, 错续点, 已有动作尾 })
        {
            var 输入JSON = 模组包Json.序列化(非法);
            Assert.Throws<InvalidOperationException>(
                () => 派发器.开始特殊包装四零六五D九(非法));
            Assert.Equal(输入JSON, 模组包Json.序列化(非法));
        }
    }

    [Theory]
    [Trait("类别", "真实模组")]
    [InlineData(野球拳续执行点.目标后四零六五D九, 8)]
    [InlineData(野球拳续执行点.施术者后四零六五D九, 0)]
    public void 野球拳两种零HP原因都恰好一次S一次确认并停在正式屏障(
        野球拳续执行点 续点,
        int 零HP记录号)
    {
        var (模组, 解释器, 状态) = 建立生命周期状态(敌方HP: 100);
        状态 = 状态 with
        {
            战场 = 状态.战场 with
            {
                单位 = 状态.战场.单位.Select(项 => 项.记录号 == 零HP记录号
                    ? 项 with { HP = 0, 可以行动 = false }
                    : 项).ToArray(),
            },
        };
        状态 = 附加野球拳生产状态(状态, 续点);
        var 生产状态 = 状态.战场.野球拳续执行状态;

        var 结果 = new S战场事件派发器(解释器).开始特殊包装四零六五D九(状态);

        Assert.Equal(1, 结果.本次S事件扫描次数);
        Assert.Equal(1, 结果.本次零HP确认次数);
        Assert.DoesNotContain(战场动作收尾阶段.胜负与奖励, 结果.阶段轨迹);
        Assert.Equal(战场动作收尾阶段.等待离场表现, 结果.状态.战场.动作收尾?.阶段);
        Assert.Equal(战场动作收尾入口.特殊包装四零六五D九, 结果.状态.战场.动作收尾?.入口);
        Assert.Null(结果.状态.战场.动作收尾?.动作后触发);
        Assert.Equal(生产状态, 结果.状态.战场.野球拳续执行状态);
        var 屏障 = Assert.IsType<战场离场表现屏障状态>(结果.状态.战场.离场表现屏障);
        Assert.Contains(屏障.事件切片, 项 => 项.来源记录号 == 零HP记录号);
        游戏状态核对器.核对(结果.状态, 模组);
        游戏状态核对器.核对可保存边界(结果.状态);
    }

    [Fact]
    [Trait("类别", "真实模组")]
    public void 特殊屏障保存回读后完整与快跳只消费既有切片且规则随机奖励调度全等()
    {
        var (模组, 解释器, 初始) = 建立生命周期状态(敌方HP: 0);
        初始 = 附加野球拳生产状态(
            初始,
            野球拳续执行点.目标后四零六五D九);
        var 派发器 = new S战场事件派发器(解释器);

        var 完整屏障 = 派发器.开始特殊包装四零六五D九(初始).状态;
        var 快速屏障 = 派发器.开始特殊包装四零六五D九(初始).状态;
        var 完整回读 = 存档回归工具.写出销毁并读回(
            完整屏障,
            模组,
            "特殊4065离场屏障恢复");
        var 完整结果 = ABC18_03携带引用确认并完成动作收尾(
            派发器,
            完整回读,
            Assert.IsType<战场离场表现屏障状态>(完整回读.战场.离场表现屏障).引用,
            快速表现: false);
        var 快速结果 = ABC18_03携带引用确认并完成动作收尾(
            派发器,
            快速屏障,
            Assert.IsType<战场离场表现屏障状态>(快速屏障.战场.离场表现屏障).引用,
            快速表现: true);

        var 完整外层动作尾 = Assert.IsType<战场动作收尾状态>(完整结果.状态.战场.动作收尾);
        var 快速外层动作尾 = Assert.IsType<战场动作收尾状态>(快速结果.状态.战场.动作收尾);
        Assert.Equal(战场动作收尾入口.玩家动作完成, 完整外层动作尾.入口);
        Assert.Equal(战场动作收尾阶段.首次S事件扫描, 完整外层动作尾.阶段);
        Assert.Equal(完整外层动作尾.生命周期ID, 快速外层动作尾.生命周期ID);
        Assert.Equal(完整外层动作尾.主行动者记录号, 快速外层动作尾.主行动者记录号);
        Assert.Equal(0, 完整外层动作尾.主行动者记录号);
        Assert.Null(完整结果.状态.战场.离场表现屏障);
        Assert.Null(完整结果.状态.战场.野球拳续执行状态);
        Assert.Equal(奖励调度快照(完整结果.状态), 奖励调度快照(快速结果.状态));
        Assert.Equal(战斗结果.未结束, 完整结果.状态.战场.结果);
        Assert.False(完整结果.状态.战场.胜利事件已发布);
        Assert.False(完整结果.状态.战场.失败事件已发布);
        Assert.True(
            完整结果.状态.随机数.随机消耗序号
            >= 初始.随机数.随机消耗序号);
        Assert.Equal(随机快照(完整结果.状态), 随机快照(快速结果.状态));
        Assert.Equal(
            模组包Json.序列化(完整结果.状态),
            模组包Json.序列化(快速结果.状态));
        Assert.DoesNotContain(战场动作收尾阶段.胜负与奖励, 完整结果.阶段轨迹);

        var 已完成JSON = 模组包Json.序列化(完整结果.状态);
        Assert.Throws<InvalidOperationException>(() => 派发器.确认离场表现并推进(
            完整结果.状态,
            Assert.IsType<战场离场表现屏障状态>(完整回读.战场.离场表现屏障).引用,
            离场表现屏障确认方式.已播放,
            []));
        Assert.Equal(已完成JSON, 模组包Json.序列化(完整结果.状态));
    }

    [Fact]
    [Trait("类别", "真实模组")]
    public void 特殊S正式发布后的扫描保存恢复与直线推进规则和随机全等()
    {
        var (模组, 解释器, 初始) = 建立生命周期状态(敌方HP: 100);
        初始 = 附加野球拳生产状态(
            初始,
            野球拳续执行点.施术者后四零六五D九);
        var 已发布 = 战场动作收尾器.发布特殊包装四零六五D九(初始);
        var 扫描中 = 战场动作收尾器.开始当前S事件扫描(已发布).状态;
        游戏状态核对器.核对(扫描中, 模组);
        游戏状态核对器.核对可保存边界(扫描中);
        var 回读 = 存档回归工具.写出销毁并读回(
            扫描中,
            模组,
            "特殊4065扫描中恢复");
        var 派发器 = new S战场事件派发器(解释器);

        var 直线 = 派发器.推进动作收尾(扫描中);
        var 恢复 = 派发器.推进动作收尾(回读);

        Assert.Equal(1, 直线.本次S事件扫描次数);
        Assert.Equal(1, 直线.本次零HP确认次数);
        var 直线外层动作尾 = Assert.IsType<战场动作收尾状态>(直线.状态.战场.动作收尾);
        var 恢复外层动作尾 = Assert.IsType<战场动作收尾状态>(恢复.状态.战场.动作收尾);
        Assert.Equal(战场动作收尾入口.玩家动作完成, 直线外层动作尾.入口);
        Assert.Equal(战场动作收尾阶段.首次S事件扫描, 直线外层动作尾.阶段);
        Assert.Equal(直线外层动作尾.生命周期ID, 恢复外层动作尾.生命周期ID);
        Assert.Equal(直线外层动作尾.主行动者记录号, 恢复外层动作尾.主行动者记录号);
        Assert.Equal(0, 直线外层动作尾.主行动者记录号);
        Assert.Null(直线.状态.战场.野球拳续执行状态);
        Assert.Equal(奖励调度快照(直线.状态), 奖励调度快照(恢复.状态));
        Assert.Equal(战斗结果.未结束, 直线.状态.战场.结果);
        Assert.False(直线.状态.战场.胜利事件已发布);
        Assert.False(直线.状态.战场.失败事件已发布);
        Assert.DoesNotContain(战场动作收尾阶段.胜负与奖励, 直线.阶段轨迹);
        Assert.Equal(随机快照(直线.状态), 随机快照(恢复.状态));
        Assert.Equal(
            模组包Json.序列化(直线.状态),
            模组包Json.序列化(恢复.状态));
    }

    [Theory]
    [Trait("类别", "真实模组")]
    [InlineData(战场动作收尾阶段.主行动者二次行动)]
    [InlineData(战场动作收尾阶段.协同参加者二次行动)]
    [InlineData(战场动作收尾阶段.第二次S事件扫描)]
    [InlineData(战场动作收尾阶段.消费敌方重排)]
    [InlineData(战场动作收尾阶段.胜负与奖励)]
    public void 特殊包装伪造任何普通后缀阶段都被核对保存和正式派发拒绝且状态不变(
        战场动作收尾阶段 非法阶段)
    {
        var (模组, 解释器, 状态) = 建立生命周期状态(敌方HP: 100);
        var 非法 = 建立特殊包装扫描状态(
            状态,
            野球拳续执行点.目标后四零六五D九,
            动作后触发: null);
        非法 = 非法 with
        {
            战场 = 非法.战场 with
            {
                事件扫描中 = 非法阶段 == 战场动作收尾阶段.第二次S事件扫描,
                动作收尾 = 非法.战场.动作收尾! with { 阶段 = 非法阶段 },
            },
        };
        var 输入JSON = 模组包Json.序列化(非法);

        Assert.Throws<游戏状态核对异常>(() => 游戏状态核对器.核对(非法, 模组));
        Assert.Equal(输入JSON, 模组包Json.序列化(非法));
        Assert.Throws<游戏状态核对异常>(() => 游戏状态核对器.核对可保存边界(非法));
        Assert.Equal(输入JSON, 模组包Json.序列化(非法));
        Assert.Throws<InvalidOperationException>(
            () => new S战场事件派发器(解释器).推进动作收尾(非法));
        Assert.Equal(输入JSON, 模组包Json.序列化(非法));
    }

    [Fact]
    [Trait("类别", "真实模组")]
    public void 非零地图正式离场屏障保留当前地图并可保存回读()
    {
        var (模组, 解释器, 状态) = 建立生命周期状态(敌方HP: 100);
        var 地图差异 = 查找非零地图恢复地形差异(模组);
        var 可用坐标 = Enumerable.Range(0, 地图差异.地图.宽 * 地图差异.地图.高)
            .Select(索引 => new 坐标(索引 % 地图差异.地图.宽, 索引 / 地图差异.地图.宽))
            .Where(坐标 => 坐标 != 地图差异.恢复坐标)
            .Take(3)
            .ToArray();
        Assert.Equal(3, 可用坐标.Length);

        var 玩家 = 状态.战场.单位.Single(项 => 项.记录号 == 0) with
        {
            坐标 = 可用坐标[0],
            辅助号 = -1,
            可以行动 = true,
        };
        var 待恢复敌人 = 状态.战场.单位.Single(项 => 项.记录号 == 8) with
        {
            记录号 = 35,
            坐标 = 地图差异.恢复坐标,
            HP = 1,
            可以行动 = false,
            原版行动序号 = byte.MaxValue,
            原版阵营分类 = 2,
            AI方针 = "原脚本方针2",
        };
        var 待离场敌人 = 建立单位(
            36,
            12,
            战场阵营.敌军,
            2,
            0,
            可用坐标[1]);
        var 阶段一辅助友军 = 建立单位(
            1,
            1,
            战场阵营.我军,
            0,
            100,
            可用坐标[2]) with
        {
            可以行动 = false,
            AI方针 = "原脚本方针2",
        };
        战场单位状态[] 单位 = [玩家, 待恢复敌人, 待离场敌人, 阶段一辅助友军];
        状态 = 状态 with
        {
            战场 = 状态.战场 with
            {
                地图号 = 地图差异.地图号,
                单位 = 单位,
                当前阵营 = 战场阵营.我军,
                原版地图占用表 = 建立正式占用表(
                    模组,
                    地图差异.地图号,
                    单位),
            },
            界面与输入 = 状态.界面与输入 with { 战场光标 = 玩家.坐标 },
        };
        var 控制器 = new 第一阶段战斗控制器(模组, 地图差异.地图号);
        状态 = 控制器.执行玩家动作(
            状态,
            new 玩家战斗动作(玩家.记录号, 玩家.坐标, 玩家战斗动作类型.待命));
        var 派发器 = new S战场事件派发器(解释器);
        var 屏障 = 派发器.推进动作收尾(状态);
        Assert.Equal(战场动作收尾阶段.等待离场表现, 屏障.状态.战场.动作收尾?.阶段);
        var 正式屏障 = Assert.IsType<战场离场表现屏障状态>(屏障.状态.战场.离场表现屏障);
        游戏状态核对器.核对可保存边界(屏障.状态);
        var 回读 = 存档回归工具.写出销毁并读回(
            屏障.状态,
            模组,
            "非零地图正式离场屏障");

        Assert.Equal(地图差异.地图号, 回读.战场.地图号);
        Assert.Equal(战场动作收尾阶段.等待离场表现, 回读.战场.动作收尾?.阶段);
        Assert.Equal(
            模组包Json.序列化(正式屏障),
            模组包Json.序列化(回读.战场.离场表现屏障));
        Assert.Equal(1, 回读.战场.单位.Single(项 => 项.记录号 == 35).HP);

        var 完成推进 = ABC18_03携带引用确认并完成动作收尾(
            派发器,
            回读,
            正式屏障.引用,
            快速表现: true);
        var 当前 = 推进到动作收尾稳定(派发器, 完成推进);

        // 玩家动作收尾只发布phase1阶段S；敌方地形恢复必须由正式总循环
        // 继续跨过i0和AC28前置，直到phase2自动调度边界才能观察。
        var 协调器 = new 第一阶段战场回合协调器(解释器);
        var 已到Phase2自动边界 = false;
        for (var 步骤 = 0; 步骤 < 16; 步骤 += 1)
        {
            var 下一步 = 协调器.推进(当前);
            Assert.NotEqual(剧本推进结果类型.错误, 下一步.类型);
            当前 = 下一步.状态;
            var 敌人 = 当前.战场.单位.Single(项 => 项.记录号 == 35);
            if (当前.战场.原版回合阶段 == 2
                && 当前.战场.总循环继续点 == 战场总循环继续点.Phase2自动调度
                && 敌人.HP > 1)
            {
                已到Phase2自动边界 = true;
                break;
            }
        }

        Assert.True(已到Phase2自动边界, $"总循环未到phase2自动边界；阶段={当前.战场.阶段};"
            + $"phase={当前.战场.原版回合阶段};继续点={当前.战场.总循环继续点};"
            + $"阵营={当前.战场.当前阵营}");
        var 恢复后敌人 = 当前.战场.单位.Single(项 => 项.记录号 == 35);
        Assert.Equal(战场阵营.敌军, 当前.战场.当前阵营);
        Assert.Equal(战场总循环继续点.Phase2自动调度, 当前.战场.总循环继续点);
        Assert.Equal(
            原版自动记录区规则.敌军自动区索引,
            当前.战场.敌方行动调度.原版自动记录区参数);
        Assert.True(恢复后敌人.HP > 1);
        Assert.Equal(0, 恢复后敌人.原版行动序号);
        Assert.True(恢复后敌人.可以行动);
    }

    [Fact]
    [Trait("类别", "真实模组")]
    public void 真实一一版字段顺序容器先核对原字节再迁移且篡改SHA和摘要均拒绝()
    {
        var 模组 = 打开真实模组包();
        var 当前 = 新游戏状态工厂.建立(
            模组,
            Guid.Parse("ee333333-3333-3333-3333-333333333333"),
            new DateTimeOffset(2026, 8, 8, 16, 0, 0, TimeSpan.Zero));
        var 旧状态字节 = 建立真实一一版状态字节(当前);
        var 旧状态 = 模组包Json.反序列化<游戏状态>(旧状态字节);
        var 当前模型重序列化 = 模组包Json.序列化(旧状态);
        using var 旧文档 = JsonDocument.Parse(旧状态字节);
        var 战场字段 = 旧文档.RootElement
            .GetProperty("战场")
            .EnumerateObject()
            .ToArray();
        var 动作后位置 = Array.FindIndex(战场字段, 项 => 项.NameEquals("动作后触发"));
        var 动作收尾位置 = Array.FindIndex(战场字段, 项 => 项.NameEquals("动作收尾"));
        var 动作后触发 = 战场字段[动作后位置].Value;

        Assert.Equal(11, 旧状态.身份与版本.存档格式次版本);
        Assert.NotNull(旧状态.战场.旧版动作后触发);
        Assert.InRange(动作后位置, 0, 动作收尾位置 - 1);
        Assert.Equal(
            ["记录号", "静态人物号", "阵营", "坐标"],
            动作后触发.EnumerateObject().Select(项 => 项.Name).ToArray());
        Assert.Equal(7, 动作后触发.GetProperty("记录号").GetInt32());
        Assert.Equal(9, 动作后触发.GetProperty("静态人物号").GetInt32());
        Assert.Equal(0, 动作后触发.GetProperty("阵营").GetInt32());
        Assert.Equal(3, 动作后触发.GetProperty("坐标").GetProperty("X").GetInt32());
        Assert.Equal(4, 动作后触发.GetProperty("坐标").GetProperty("Y").GetInt32());
        Assert.Equal(JsonValueKind.Null, 战场字段[动作收尾位置].Value.ValueKind);
        Assert.False(旧状态字节.AsSpan().SequenceEqual(当前模型重序列化));

        var 正确头 = 建立一一版测试头(旧状态, 旧状态字节);
        var 正确容器 = 组成测试容器(正确头, 旧状态字节);
        断言容器原始长度与摘要(正确容器, 正确头, 旧状态字节);
        var 读取 = 尝试读取测试容器(正确容器, 模组, "正确一一版");

        Assert.True(读取.成功, 读取.错误?.说明);
        Assert.NotNull(读取.状态);
        Assert.Equal(新游戏状态工厂.存档格式次版本, 读取.状态!.身份与版本.存档格式次版本);
        Assert.Null(读取.状态.战场.旧版动作后触发);
        Assert.Null(读取.状态.战场.动作收尾);

        var 坏容器SHA = 正确容器.ToArray();
        坏容器SHA[坏容器SHA.Length - 新引擎存档协议.完整性摘要字节数 - 1] ^= 0x5A;
        var 坏容器结果 = 尝试读取测试容器(坏容器SHA, 模组, "坏容器SHA");
        Assert.False(坏容器结果.成功);
        Assert.Equal("容器", 坏容器结果.错误?.阶段);
        Assert.Equal("整个存档SHA256", 坏容器结果.错误?.字段路径);

        var 坏运行SHA头 = 正确头 with { 运行状态SHA256 = new string('0', 64) };
        var 坏运行SHA结果 = 尝试读取测试容器(
            组成测试容器(坏运行SHA头, 旧状态字节),
            模组,
            "坏运行状态SHA");
        Assert.False(坏运行SHA结果.成功);
        Assert.Equal("完整性", 坏运行SHA结果.错误?.阶段);
        Assert.Equal("头部.运行状态SHA256", 坏运行SHA结果.错误?.字段路径);

        var 坏摘要头 = 正确头 with
        {
            状态摘要 = 正确头.状态摘要 with { 状态字节数 = 旧状态字节.LongLength + 1 },
        };
        var 坏摘要结果 = 尝试读取测试容器(
            组成测试容器(坏摘要头, 旧状态字节),
            模组,
            "坏旧摘要");
        Assert.False(坏摘要结果.成功);
        Assert.Equal("状态摘要", 坏摘要结果.错误?.阶段);
        Assert.Equal("头部.状态摘要.状态字节数", 坏摘要结果.错误?.字段路径);

        var 迁移目录 = Path.Combine(Path.GetTempPath(), $"生命周期一一版迁移-{Guid.NewGuid():N}");
        try
        {
            var 写出 = 新引擎存档写入器.保存(
                读取.状态,
                模组,
                迁移目录,
                null,
                "一一版迁移到一二版",
                "",
                new DateTimeOffset(2026, 8, 8, 17, 0, 0, TimeSpan.Zero),
                Guid.Parse("ee444444-4444-4444-4444-444444444444"));
            var 新头 = 新引擎存档读取器.读取头部(写出.文件路径);
            Assert.Equal(新游戏状态工厂.存档格式次版本, 新头.格式次版本);
            Assert.True(写出.文件字节数 > 旧状态字节.LongLength);
        }
        finally
        {
            if (Directory.Exists(迁移目录))
            {
                Directory.Delete(迁移目录, recursive: true);
            }
        }
    }

    private static (int 地图号, 第一阶段战场地图 地图, 第一阶段战场地图 地图零, 坐标 恢复坐标)
        查找非零地图恢复地形差异(只读模组包 模组)
    {
        var 地图零 = 第一阶段战场地图.读取(模组, 0);
        var 索引 = 模组.读取已核对Json<E5资源索引>("数据/E5资源索引.json");
        var 地图号 = 索引.资源
            .Where(项 => string.Equals(项.来源文件, "Hexzmap.e5", StringComparison.OrdinalIgnoreCase))
            .Select(项 => 项.条目号)
            .Where(编号 => 编号 is > 0)
            .Select(编号 => 编号!.Value)
            .Order()
            .FirstOrDefault(编号 =>
            {
                var 地图 = 第一阶段战场地图.读取(模组, 编号);
                var 宽 = Math.Min(地图零.宽, 地图.宽);
                var 高 = Math.Min(地图零.高, 地图.高);
                return Enumerable.Range(0, 宽 * 高).Any(索引值 =>
                {
                    var 坐标 = new 坐标(索引值 % 宽, 索引值 / 宽);
                    return 是恢复地形(地图.取得地形(坐标))
                        && !是恢复地形(地图零.取得地形(坐标));
                });
            });
        Assert.True(地图号 > 0, "真实模组没有找到可与地图0区分的非0恢复地形地图。");
        var 非零地图 = 第一阶段战场地图.读取(模组, 地图号);
        var 重叠宽 = Math.Min(地图零.宽, 非零地图.宽);
        var 重叠高 = Math.Min(地图零.高, 非零地图.高);
        var 恢复坐标 = Enumerable.Range(0, 重叠宽 * 重叠高)
            .Select(索引值 => new 坐标(索引值 % 重叠宽, 索引值 / 重叠宽))
            .First(坐标 => 是恢复地形(非零地图.取得地形(坐标))
                && !是恢复地形(地图零.取得地形(坐标)));
        return (地图号, 非零地图, 地图零, 恢复坐标);
    }

    private static bool 是恢复地形(byte 地形) => 地形 is 18 or 19 or 20 or 21 or 22;

    private static byte[] 建立真实一一版状态字节(游戏状态 当前)
    {
        using var 当前文档 = JsonDocument.Parse(模组包Json.序列化(当前));
        using var 流 = new MemoryStream();
        using (var 写入器 = new Utf8JsonWriter(流))
        {
            写入器.WriteStartObject();
            foreach (var 属性 in 当前文档.RootElement.EnumerateObject())
            {
                写入器.WritePropertyName(属性.Name);
                if (属性.NameEquals("身份与版本"))
                {
                    写入器.WriteStartObject();
                    foreach (var 身份字段 in 属性.Value.EnumerateObject())
                    {
                        写入器.WritePropertyName(身份字段.Name);
                        if (身份字段.NameEquals("存档格式次版本"))
                        {
                            写入器.WriteNumberValue(11);
                        }
                        else
                        {
                            身份字段.Value.WriteTo(写入器);
                        }
                    }
                    写入器.WriteEndObject();
                }
                else if (属性.NameEquals("战场"))
                {
                    写入一一版战场(写入器, 属性.Value);
                }
                else
                {
                    属性.Value.WriteTo(写入器);
                }
            }
            写入器.WriteEndObject();
        }
        return 流.ToArray();
    }

    private static void 写入一一版战场(Utf8JsonWriter 写入器, JsonElement 当前战场)
    {
        写入器.WriteStartObject();
        foreach (var 属性 in 当前战场.EnumerateObject())
        {
            if (属性.NameEquals("动作后触发"))
            {
                continue;
            }
            if (属性.NameEquals("动作收尾"))
            {
                写入器.WritePropertyName("动作后触发");
                写入器.WriteStartObject();
                写入器.WriteNumber("记录号", 7);
                写入器.WriteNumber("静态人物号", 9);
                写入器.WriteNumber("阵营", (int)战场阵营.我军);
                写入器.WritePropertyName("坐标");
                写入器.WriteStartObject();
                写入器.WriteNumber("X", 3);
                写入器.WriteNumber("Y", 4);
                写入器.WriteEndObject();
                写入器.WriteEndObject();
            }
            写入器.WritePropertyName(属性.Name);
            属性.Value.WriteTo(写入器);
        }
        写入器.WriteEndObject();
    }

    private static 新引擎存档头 建立一一版测试头(游戏状态 状态, byte[] 原始状态字节)
    {
        var SHA = Convert.ToHexStringLower(SHA256.HashData(原始状态字节));
        var 摘要 = new 游戏状态摘要(
            SHA,
            原始状态字节.LongLength,
            状态.身份与版本.本局ID,
            状态.身份与版本.状态代次,
            状态.游戏时钟.累计兼容时间格,
            状态.剧本解释器.剧本文件,
            状态.剧本解释器.场景号,
            状态.剧本解释器.段号,
            状态.剧本解释器.当前命令全局序号,
            状态.R剧情场景.自由R取得控制权,
            状态.战场.进行中,
            状态.战场.回合,
            状态.战场.当前选择记录号);
        return new 新引擎存档头(
            新引擎存档协议.协议,
            状态.身份与版本.存档格式主版本,
            11,
            状态.身份与版本.引擎版本,
            状态.身份与版本.MOD包摘要,
            状态.身份与版本.原始文件清单摘要,
            状态.身份与版本.兼容规则版本,
            状态.身份与版本.本局ID,
            Guid.Parse("ee555555-5555-5555-5555-555555555555"),
            null,
            new DateTimeOffset(2026, 8, 8, 16, 30, 0, TimeSpan.Zero),
            状态.游戏时钟.累计兼容时间格,
            "真实一一版顺序迁移测试",
            "",
            原始状态字节.LongLength,
            SHA,
            摘要);
    }

    private static byte[] 组成测试容器(新引擎存档头 头, byte[] 状态字节)
    {
        var 头字节 = 模组包Json.序列化(头);
        using var 流 = new MemoryStream();
        流.Write(新引擎存档协议.文件头);
        Span<byte> 整数 = stackalloc byte[sizeof(long)];
        BinaryPrimitives.WriteInt32LittleEndian(整数[..sizeof(int)], 头字节.Length);
        流.Write(整数[..sizeof(int)]);
        流.Write(头字节);
        BinaryPrimitives.WriteInt64LittleEndian(整数, 状态字节.LongLength);
        流.Write(整数);
        流.Write(状态字节);
        var 正文 = 流.ToArray();
        流.Write(SHA256.HashData(正文));
        return 流.ToArray();
    }

    private static void 断言容器原始长度与摘要(
        byte[] 容器,
        新引擎存档头 头,
        byte[] 状态字节)
    {
        var 头长度 = BinaryPrimitives.ReadInt32LittleEndian(
            容器.AsSpan(新引擎存档协议.文件头.Length, sizeof(int)));
        var 状态长度位置 = 新引擎存档协议.文件头.Length + sizeof(int) + 头长度;
        var 状态长度 = BinaryPrimitives.ReadInt64LittleEndian(
            容器.AsSpan(状态长度位置, sizeof(long)));
        var 期望长度 = 新引擎存档协议.文件头.Length
            + sizeof(int)
            + 头长度
            + sizeof(long)
            + 状态字节.Length
            + 新引擎存档协议.完整性摘要字节数;
        var 正文长度 = 容器.Length - 新引擎存档协议.完整性摘要字节数;

        Assert.Equal(状态字节.LongLength, 状态长度);
        Assert.Equal(期望长度, 容器.Length);
        Assert.Equal(
            SHA256.HashData(容器.AsSpan(0, 正文长度)),
            容器.AsSpan(正文长度).ToArray());
        Assert.Equal(
            Convert.ToHexStringLower(SHA256.HashData(状态字节)),
            头.运行状态SHA256);
        Assert.Equal(头.运行状态SHA256, 头.状态摘要.状态SHA256);
        Assert.Equal(状态字节.LongLength, 头.状态摘要.状态字节数);
    }

    private static 存档读取结果 尝试读取测试容器(
        byte[] 容器,
        只读模组包 模组,
        string 名称)
    {
        var 路径 = Path.Combine(Path.GetTempPath(), $"生命周期-{名称}-{Guid.NewGuid():N}.cczsave");
        try
        {
            File.WriteAllBytes(路径, 容器);
            return 新引擎存档读取器.尝试读取(路径, 模组);
        }
        finally
        {
            if (File.Exists(路径))
            {
                File.Delete(路径);
            }
        }
    }

    private static void 断言推进(
        战场动作收尾公开推进结果 结果,
        IReadOnlyList<战场动作收尾阶段> 期望轨迹,
        int S扫描次数,
        int 零HP确认次数,
        string 场景)
    {
        var 诊断 = $"{场景};阶段={string.Join('>', 结果.阶段轨迹)};S={结果.本次S事件扫描次数};"
            + $"HP0={结果.本次零HP确认次数};随机={随机快照(结果.状态)}";
        Assert.Equal(期望轨迹, 结果.阶段轨迹);
        Assert.Equal(S扫描次数, 结果.本次S事件扫描次数);
        Assert.Equal(零HP确认次数, 结果.本次零HP确认次数);
        Assert.True(结果.状态.随机数.随机消耗序号 >= 0, 诊断);
    }

    private static string 随机快照(游戏状态 状态) =>
        $"{状态.随机数.全局随机状态:X8}/{状态.随机数.我方表位置}/"
        + $"{状态.随机数.敌方表位置}/{状态.随机数.随机消耗序号}";

    private static string 奖励调度快照(游戏状态 状态) =>
        Convert.ToHexStringLower(SHA256.HashData(模组包Json.序列化(
            new
            {
                状态.队伍与人物,
                状态.全局剧情.下一剧本,
                剧本下一请求 = 状态.剧本解释器.下一剧本,
                状态.战场.结果,
                状态.战场.胜利事件已发布,
                状态.战场.失败事件已发布,
                状态.战场.总循环继续点,
                状态.战场.敌方行动调度,
            })));

    private static 游戏状态 附加野球拳生产状态(
        游戏状态 状态,
        野球拳续执行点 续点)
    {
        var 当前目标记录号 = 续点 is 野球拳续执行点.单场交锋
            or 野球拳续执行点.目标后四零六五D九
                ? 8
                : (int?)null;
        return 状态 with
        {
            战场 = 状态.战场 with
            {
                单位 = 状态.战场.单位.Select(项 => 项.记录号 == 0
                    ? 项 with { 原版AI分类 = 7 }
                    : 项).ToArray(),
                野球拳续执行状态 = new 野球拳续执行状态(
                    72,
                    0,
                    2,
                    0,
                    1,
                    8,
                    byte.MaxValue,
                    续点,
                    状态.随机数.随机消耗序号,
                    false),
                当前选择记录号 = 0,
                当前目标记录号 = 当前目标记录号,
                玩家待执行动作 = 玩家战斗动作类型.招式.ToString(),
                玩家待执行编号 = 72,
            },
        };
    }

    private static 游戏状态 建立特殊包装扫描状态(
        游戏状态 状态,
        野球拳续执行点 续点,
        战场动作后触发状态? 动作后触发)
    {
        var 生产状态 = new 野球拳续执行状态(
            72,
            0,
            2,
            0,
            1,
            8,
            byte.MaxValue,
            续点,
            状态.随机数.随机消耗序号,
            false);
        var 收尾 = new 战场动作收尾状态(
            战场动作收尾入口.特殊包装四零六五D九,
            战场动作收尾阶段.首次S事件扫描,
            生产状态.施术者记录号,
            动作后触发,
            [],
            -1,
            null,
            false,
            false,
            false)
        {
            生命周期ID = 状态.战场.下一动作生命周期序号,
        };
        return 状态 with
        {
            战场 = 状态.战场 with
            {
                单位 = 状态.战场.单位.Select(项 => 项.记录号 == 生产状态.施术者记录号
                    ? 项 with { 原版AI分类 = 7 }
                    : 项).ToArray(),
                事件扫描中 = true,
                事件扫描下一段 = 1,
                下一动作生命周期序号 = checked(状态.战场.下一动作生命周期序号 + 1),
                动作收尾 = 收尾,
                野球拳续执行状态 = 生产状态,
                当前选择记录号 = 生产状态.施术者记录号,
                当前目标记录号 = 续点 is 野球拳续执行点.单场交锋
                    or 野球拳续执行点.目标后四零六五D九
                        ? 生产状态.当前目标记录号
                        : null,
                玩家待执行动作 = 玩家战斗动作类型.招式.ToString(),
                玩家待执行编号 = 生产状态.内部招式号,
            },
        };
    }

    private static void 断言核对拒绝且输入不变(
        游戏状态 状态,
        只读模组包 模组)
    {
        var 输入JSON = 模组包Json.序列化(状态);
        Assert.Throws<游戏状态核对异常>(() => 游戏状态核对器.核对(状态, 模组));
        Assert.Equal(输入JSON, 模组包Json.序列化(状态));
    }

    private static 游戏状态 推进到动作收尾稳定(
        S战场事件派发器 派发器,
        战场动作收尾公开推进结果 初始)
    {
        var 当前 = 初始;
        for (var 步骤 = 0; 步骤 < 500 && 当前.状态.战场.动作收尾 is not null; 步骤 += 1)
        {
            if (当前.状态.战场.动作收尾?.阶段 == 战场动作收尾阶段.等待离场表现)
            {
                throw new InvalidOperationException("测试续播遇到未显式确认的新离场表现屏障。 ");
            }

            if (当前.类型 == 剧本推进结果类型.等待)
            {
                var 等待 = 当前.剧本结果.等待!;
                var 输入 = 等待.类型 switch
                {
                    剧本等待类型.延时 => new 剧本输入(
                        等待.任务ID,
                        经过兼容时间格: long.MaxValue),
                    剧本等待类型.文字 => new 剧本输入(等待.任务ID, 已确认: true),
                    剧本等待类型.选择 => new 剧本输入(等待.任务ID, 选择位置: 0),
                    _ => new 剧本输入(等待.任务ID, 外部任务已完成: true),
                };
                当前 = 派发器.推进动作收尾(当前.状态, 输入);
                continue;
            }

            当前 = 派发器.推进动作收尾(当前.状态);
        }

        Assert.Null(当前.状态.战场.动作收尾);
        return 当前.状态;
    }

    private static 战场动作收尾公开推进结果 ABC18_03携带引用确认并完成动作收尾(
        S战场事件派发器 派发器,
        游戏状态 状态,
        战场离场表现屏障引用 BarrierRef,
        bool 快速表现)
    {
        var 屏障 = Assert.IsType<战场离场表现屏障状态>(状态.战场.离场表现屏障);
        var 完整身份表 = 屏障.事件切片.Select(项 => new 离场表现事件完整身份(
            屏障.引用.生命周期ID,
            屏障.首次S完成令牌,
            屏障.引用.确认代次,
            项.来源记录号,
            项.本记录内事件序号)).ToArray();
        return 派发器.确认离场表现并推进(
            状态,
            BarrierRef,
            快速表现
                ? 离场表现屏障确认方式.明确快跳
                : 离场表现屏障确认方式.已播放,
            完整身份表);
    }

    private static (只读模组包 模组, 游戏状态 状态) 建立v18坏屏障切片状态(
        坏屏障切片情形 情形)
    {
        var (模组, 解释器, 状态) = 建立生命周期状态(敌方HP: 0);
        var 控制器 = new 第一阶段战斗控制器(模组);
        var 主角 = 状态.战场.单位.Single(项 => 项.记录号 == 0);
        var 动作后 = 控制器.执行玩家动作(
            状态,
            new 玩家战斗动作(主角.记录号, 主角.坐标, 玩家战斗动作类型.待命));
        var 等待离场 = new S战场事件派发器(解释器).推进动作收尾(动作后).状态;
        var 收尾 = Assert.IsType<战场动作收尾状态>(等待离场.战场.动作收尾);
        var 来源目标 = 等待离场.战场.单位.Single(项 => 项.记录号 == 8);
        var 其他目标 = 等待离场.战场.单位.Single(项 => 项.记录号 == 0);
        var 退场事件 = new 战斗表现事件状态(
            0,
            普通攻击表现类别.主动攻击,
            0,
            主角,
            来源目标,
            来源目标,
            false,
            false,
            0,
            0,
            来源目标.HP,
            来源目标.MP,
            类型: 战斗表现事件类型.退场,
            是死亡退场: true);
        IReadOnlyList<战场离场表现事件切片状态> 切片 = 情形 switch
        {
            坏屏障切片情形.切片项为空 => [null!],
            坏屏障切片情形.事件为空 =>
                [new 战场离场表现事件切片状态(来源目标.记录号, 0, null!)],
            坏屏障切片情形.事件类型非退场 =>
                [new 战场离场表现事件切片状态(
                    来源目标.记录号,
                    0,
                    退场事件 with { 类型 = 战斗表现事件类型.普通物理 })],
            坏屏障切片情形.事件目标来源不匹配 =>
                [new 战场离场表现事件切片状态(
                    来源目标.记录号,
                    0,
                    退场事件 with { 目标 = 其他目标 })],
            坏屏障切片情形.事件结算后目标来源不匹配 =>
                [new 战场离场表现事件切片状态(
                    来源目标.记录号,
                    0,
                    退场事件 with { 目标结算后 = 其他目标 })],
            _ => throw new ArgumentOutOfRangeException(nameof(情形), 情形, null),
        };
        return (模组, 等待离场 with
        {
            战场 = 等待离场.战场 with
            {
                离场表现屏障 = new 战场离场表现屏障状态(
                    new 战场离场表现屏障引用(
                        收尾.生命周期ID,
                        战场离场表现屏障阶段.首次S后离场确认,
                        1),
                    7,
                    切片),
            },
        });
    }

    public enum 坏屏障切片情形
    {
        切片项为空,
        事件为空,
        事件类型非退场,
        事件目标来源不匹配,
        事件结算后目标来源不匹配,
    }

    private static (只读模组包 模组, 第一阶段EEX解释器 解释器, 游戏状态 状态)
        建立生命周期状态(int 敌方HP)
    {
        var 模组 = 打开真实模组包();
        var 解释器 = new 第一阶段EEX解释器(模组);
        var 状态 = 新游戏状态工厂.建立(
            模组,
            Guid.Parse("ee111111-1111-1111-1111-111111111111"),
            new DateTimeOffset(2026, 8, 8, 12, 0, 0, TimeSpan.Zero));
        状态 = 解释器.装入剧本(
            状态,
            new 剧本请求(剧本类别.S战场, 0),
            "动作生命周期正式链测试");

        var 主角 = 建立单位(0, 0, 战场阵营.我军, 0, 100, new 坐标(7, 14)) with
        {
            辅助号 = 84,
            辅助等级 = 1,
        };
        var 敌人 = 建立单位(8, 8, 战场阵营.敌军, 2, 敌方HP, new 坐标(7, 3));
        var 协同甲 = 建立单位(7, 7, 战场阵营.我军, 0, 100, new 坐标(6, 14)) with
        {
            辅助号 = 84,
            辅助等级 = 1,
            可以行动 = false,
            原版行动状态位 = 0x06,
        };
        var 协同乙 = 建立单位(9, 9, 战场阵营.我军, 0, 100, new 坐标(8, 14)) with
        {
            辅助号 = 84,
            辅助等级 = 1,
            可以行动 = false,
            原版行动状态位 = 0x06,
        };
        var 占用表 = 原版战场占用表规则.建立空表();
        foreach (var 单位 in new[] { 主角, 敌人, 协同甲, 协同乙 })
        {
            占用表 = 写入占用(占用表, 模组, 0, 单位);
        }

        var 布尔变量 = 状态.全局剧情.布尔变量.ToArray();
        foreach (var 编号 in new[] { 20, 21, 22, 23, 30, 32, 33 })
        {
            布尔变量[编号] = true;
        }
        布尔变量[0] = false;
        布尔变量[1] = false;
        布尔变量[31] = false;

        return (模组, 解释器, 状态 with
        {
            全局剧情 = 状态.全局剧情 with { 布尔变量 = 布尔变量 },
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
                实例ID = Guid.Parse("ee222222-2222-2222-2222-222222222222"),
                地图号 = 0,
                回合 = 1,
                当前阵营 = 战场阵营.我军,
                阶段 = "生命周期测试待命",
                结果 = 战斗结果.未结束,
                单位 = [主角, 敌人, 协同甲, 协同乙],
                原版地图占用表 = 占用表,
                临时全局值 =
                [
                    new 命名整数状态("绝技SP费用", 100),
                    new 命名整数状态("原版AI行动排序模式", 0),
                    new 命名整数状态("天气类别", 0),
                    new 命名整数状态("最大回合数", 20),
                    new 命名整数状态("敌方主将人物号", 3),
                    new 命名整数状态("敌方主将条件有效", 0),
                    new 命名整数状态("我方主将人物号", 0),
                    new 命名整数状态("我方主将条件有效", 1),
                ],
            },
            界面与输入 = 状态.界面与输入 with { 战场光标 = 主角.坐标 },
        });
    }

    private static 游戏状态 追加单位到正式占用表(
        游戏状态 状态,
        只读模组包 模组,
        战场单位状态 单位) =>
        状态 with
        {
            战场 = 状态.战场 with
            {
                单位 = 状态.战场.单位.Append(单位).ToArray(),
                原版地图占用表 = 写入占用(
                    状态.战场.原版地图占用表,
                    模组,
                    状态.战场.地图号,
                    单位),
            },
        };

    private static IReadOnlyList<byte> 写入占用(
        IReadOnlyList<byte> 原表,
        只读模组包 模组,
        int 地图号,
        战场单位状态 单位)
    {
        var (宽, 高) = 模组.取得战场地图尺寸(地图号);
        return 原版战场占用表规则.写入(
            原表,
            宽,
            高,
            单位.坐标,
            单位.记录号,
            单位.原版活动类型);
    }

    private static IReadOnlyList<byte> 建立正式占用表(
        只读模组包 模组,
        int 地图号,
        IReadOnlyList<战场单位状态> 单位)
    {
        var 占用表 = 原版战场占用表规则.建立空表();
        foreach (var 当前 in 单位)
        {
            占用表 = 写入占用(占用表, 模组, 地图号, 当前);
        }
        return 占用表;
    }

    private static 战场单位状态 建立单位(
        int 记录号,
        int 人物号,
        战场阵营 阵营,
        byte 阵营分类,
        int HP,
        坐标 坐标) =>
        new(
            记录号, 人物号, 阵营, 坐标, 0, true, HP, 100, HP > 0,
            0, 1, -1, -1, -1, "", null, null, 0, 0, 0, [],
            原版活动类型: 2,
            原版阵营分类: 阵营分类);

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
