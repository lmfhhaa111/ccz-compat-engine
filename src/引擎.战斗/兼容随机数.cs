using 引擎.核心.状态;

namespace 引擎.战斗;

/// <summary>
/// 当前兼容版本唯一的随机数入口。调用者必须把返回的新状态写回游戏状态。
/// </summary>
public sealed class 兼容随机数
{
    private 随机数状态 状态;

    public 兼容随机数(随机数状态 状态)
    {
        ArgumentNullException.ThrowIfNull(状态);
        if (状态.当前回合概率表.Length != 200)
        {
            throw new InvalidDataException("回合概率表必须恰好有200项。");
        }

        this.状态 = 状态 with
        {
            当前回合概率表 = 状态.当前回合概率表.ToArray(),
        };
    }

    public 随机数状态 导出(string? 当前动作 = null) =>
        状态 with
        {
            当前回合概率表 = 状态.当前回合概率表.ToArray(),
            当前动作 = 当前动作 ?? 状态.当前动作,
        };

    public void 设置种子(uint 种子) =>
        状态 = 状态 with { 全局随机状态 = 种子 };

    public int 下一个十五位()
    {
        var 新状态 = unchecked(状态.全局随机状态 * 1103515245U + 12345U);
        状态 = 状态 with
        {
            全局随机状态 = 新状态,
            随机消耗序号 = checked(状态.随机消耗序号 + 1),
        };
        return (int)((新状态 & 0x7FFF0000U) >> 16);
    }

    public int 小于(int 上界)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(上界);
        return 上界 < 2 ? 0 : 下一个十五位() % 上界;
    }

    public void 生成回合概率表()
    {
        var 表 = new int[200];
        for (var i = 0; i < 表.Length; i += 1)
        {
            表[i] = 小于(100) + 1;
        }

        状态 = 状态 with
        {
            当前回合概率表 = 表,
            我方表位置 = 0,
            敌方表位置 = 0,
        };
    }

    public bool 概率判断(int 百分比, int 模式 = 0)
    {
        if (模式 is < 0 or > 2)
        {
            throw new ArgumentOutOfRangeException(nameof(模式));
        }

        if (模式 == 2)
        {
            return 小于(100) < 百分比;
        }

        var 百分比上限 = Math.Min(百分比, 100);
        var 使用我方 = 状态.当前使用方 == 战场阵营.我军;
        var 表位置 = 使用我方 ? 状态.我方表位置 : 状态.敌方表位置;
        var 表起点 = 使用我方 ? 0 : 100;
        var 表值 = 状态.当前回合概率表[表起点 + 表位置];
        var 下一位置 = (表位置 + 1) % 100;
        状态 = 使用我方
            ? 状态 with { 我方表位置 = 下一位置 }
            : 状态 with { 敌方表位置 = 下一位置 };
        return 模式 == 0
            ? 表值 <= 百分比上限
            : 表值 >= 100 - 百分比上限;
    }
}

/// <summary>当前引擎版本0x00449F91中会影响规则状态的天气切换部分。</summary>
internal static class 当前版本天气切换规则
{
    public static int 切换六段序号(
        int 当前序号,
        byte 目标或命令,
        兼容随机数 随机)
    {
        ArgumentNullException.ThrowIfNull(随机);

        // 原版每次进入0x00449F91都先rand(8)。固定天气命令虽然不用结果，
        // 也不能省掉这次共享随机消费。
        var 随机目标 = unchecked((byte)随机.小于(8));
        if (目标或命令 < 6)
        {
            return 目标或命令;
        }

        var 当前字节序号 = unchecked((byte)当前序号);
        var 候选 = unchecked((byte)(当前字节序号 + 1));
        if (候选 > 随机目标)
        {
            候选 = unchecked((byte)(候选 - 1));
        }
        else if (候选 < 随机目标)
        {
            候选 = unchecked((byte)(候选 + 1));
        }

        return 候选 switch
        {
            0 => 5,
            7 => 0,
            _ => unchecked((byte)(候选 - 1)),
        };
    }
}
