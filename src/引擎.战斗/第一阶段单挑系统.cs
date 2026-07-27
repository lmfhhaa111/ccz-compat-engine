using 引擎.核心.状态;

namespace 引擎.战斗;

/// <summary>
/// 当前原引擎版本的一对一单挑规则。这里保存的全是会影响胜负和读档重现的状态，
/// 画面播放不能反过来修改这些结果。
/// </summary>
public static class 第一阶段单挑系统
{
    public const uint 当前版本主角初始四能力 = 0x0F553232;

    public static 游戏状态 提交选择(游戏状态 状态, int 我方选择)
    {
        ArgumentNullException.ThrowIfNull(状态);
        if (!状态.单挑.进行中 || 状态.单挑.结果码 is not null)
        {
            throw new InvalidOperationException("当前没有等待玩家出招的单挑。");
        }

        if (我方选择 is < 0 or > 3)
        {
            throw new ArgumentOutOfRangeException(
                nameof(我方选择),
                我方选择,
                "单挑选择只能是0攻击、1突击、2防御、3回避。");
        }

        var 单挑 = 状态.单挑;
        if (我方选择 == 1 && 单挑.我方内力 < 3)
        {
            throw new InvalidOperationException("我方内力不足3点，不能使用突击。");
        }

        var 随机 = new 随机读取器(状态.随机数);
        var (敌方选择, 连续防守次数) = 选择敌方招式(单挑, 随机);
        var 我方HP = 单挑.我方HP;
        var 敌方HP = 单挑.敌方HP;
        var 我方内力 = 单挑.我方内力 - (我方选择 == 1 ? 3 : 0);
        var 敌方内力 = 单挑.敌方内力 - (敌方选择 == 1 ? 3 : 0);
        var (我方伤害, 敌方伤害) = 计算本回合伤害(
            我方选择,
            敌方选择,
            单挑.我方四能力,
            单挑.敌方四能力,
            随机);

        我方HP = Math.Max(0, 我方HP - 我方伤害);
        敌方HP = Math.Max(0, 敌方HP - 敌方伤害);
        我方内力 = Math.Min(5, 我方内力 + 我方伤害);
        敌方内力 = Math.Min(5, 敌方内力 + 敌方伤害);

        int? 结果 = null;
        if (我方HP == 0)
        {
            结果 = 0;
        }
        else if (敌方HP == 0)
        {
            结果 = 1;
        }
        else if (单挑.当前回合 >= 10)
        {
            结果 = 2;
        }

        var 下一回合 = 单挑.当前回合;
        if (结果 is null)
        {
            下一回合 += 1;
            我方内力 = Math.Min(5, 我方内力 + 1);
            敌方内力 = Math.Min(5, 敌方内力 + 1);
        }

        var 新单挑 = 单挑 with
        {
            当前回合 = 下一回合,
            我方HP = 我方HP,
            敌方HP = 敌方HP,
            我方内力 = 我方内力,
            敌方内力 = 敌方内力,
            敌方连续防守次数 = 连续防守次数,
            上次我方选择 = 我方选择,
            上次敌方选择 = 敌方选择,
            阶段 = 结果 is null ? "等待玩家选择" : "胜负已经确定",
            结果码 = 结果,
            表现进度 = 0,
            已消耗随机序号 = 随机.已消耗序号,
        };
        var 新状态 = 状态 with
        {
            单挑 = 新单挑,
            随机数 = 随机.导出(),
        };
        return 结果 is null ? 新状态 : 写整数变量(新状态, 4084, 结果.Value);
    }

    private static (int 选择, int 连续防守次数) 选择敌方招式(
        单挑状态 单挑,
        随机读取器 随机)
    {
        while (true)
        {
            var 选择 = 随机.取余数(4);
            if (选择 == 1 && 单挑.敌方内力 < 3)
            {
                continue;
            }

            // 原程序这里检查的是玩家内力。这个行为虽然反常，但必须原样保留。
            if (选择 == 3 && 单挑.我方内力 < 3)
            {
                continue;
            }

            if (选择 >= 2)
            {
                if (单挑.敌方连续防守次数 > 2)
                {
                    continue;
                }

                return (选择, 单挑.敌方连续防守次数 + 1);
            }

            return (选择, 0);
        }
    }

    private static (int 我方伤害, int 敌方伤害) 计算本回合伤害(
        int 我方,
        int 敌方,
        uint 我方能力,
        uint 敌方能力,
        随机读取器 随机) =>
        (我方, 敌方) switch
        {
            (0, 0) => (1, 1),
            (0, 1) => (2, 0),
            (0, 2) => 随机.命中(正差(能力(我方能力, 0), 能力(敌方能力, 0)))
                ? (0, 1)
                : (1, 0),
            (0, 3) => (0, 1),
            (1, 0) => (0, 2),
            (1, 1) => 随机.取余数(4) switch
            {
                0 => (2, 0),
                1 => (0, 2),
                2 => (2, 2),
                _ => (0, 0),
            },
            (1, 2) => (0, 1),
            (1, 3) => 随机.命中(正差(能力(我方能力, 3), 能力(敌方能力, 3)))
                ? (0, 2)
                : (2, 0),
            (2, 0) => 随机.命中(字节概率(能力(敌方能力, 1) + 100 - 能力(我方能力, 1)))
                ? (1, 0)
                : (0, 1),
            (2, 1) => (1, 0),
            (2, 2) or (2, 3) => (0, 0),
            (3, 0) => (1, 0),
            (3, 1) => 随机.命中(字节概率(能力(敌方能力, 2) + 100 - 能力(我方能力, 2)))
                ? (2, 0)
                : (0, 2),
            (3, 2) or (3, 3) => (0, 0),
            _ => throw new InvalidOperationException($"不认识单挑招式组合{我方}/{敌方}。"),
        };

    private static int 能力(uint 四能力, int 位置) =>
        (byte)(四能力 >> checked(位置 * 8));

    private static int 正差(int 左, int 右) => Math.Max(0, 左 - 右);

    private static int 字节概率(int 值) => unchecked((byte)值);

    private static 游戏状态 写整数变量(游戏状态 状态, int 编号, int 值)
    {
        var 名称 = $"整数变量:{编号}";
        var 扩展 = 状态.全局剧情.全局兼容状态
            .Where(项 => 项.名称 != 名称)
            .Append(new 命名整数状态(名称, 值))
            .ToArray();
        return 状态 with
        {
            全局剧情 = 状态.全局剧情 with { 全局兼容状态 = 扩展 },
        };
    }

    private sealed class 随机读取器
    {
        private uint 状态;
        private readonly 随机数状态 原状态;

        public 随机读取器(随机数状态 原状态)
        {
            this.原状态 = 原状态;
            状态 = 原状态.全局随机状态;
            已消耗序号 = 原状态.随机消耗序号;
        }

        public long 已消耗序号 { get; private set; }

        public int 取余数(int 上界)
        {
            状态 = unchecked(1103515245U * 状态 + 12345U);
            已消耗序号 += 1;
            var 值 = (int)((状态 & 0x7FFF0000U) >> 16);
            return 上界 >= 2 ? 值 % 上界 : 0;
        }

        public bool 命中(int 百分比) => 取余数(100) < 百分比;

        public 随机数状态 导出() =>
            原状态 with
            {
                全局随机状态 = 状态,
                随机消耗序号 = 已消耗序号,
                当前动作 = "单挑",
            };
    }
}
