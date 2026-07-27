using 引擎.核心.状态;

namespace 引擎.战斗;

/// <summary>
/// 战斗动作共同使用的资源变化。这里保存的是原游戏的整数折算顺序，
/// 不能在普通攻击、招式和物品里各写一套近似算法。
/// </summary>
public static class 第一阶段行动效果规则
{
    public static 战场单位状态 增加SP(战场单位状态 单位, int 输入量)
    {
        if (输入量 <= 0 || 单位.SP >= byte.MaxValue)
        {
            return 单位;
        }

        var 除数 = 战场阵营关系.属于我方(单位.阵营) ? 4 : 2;
        var 增量 = Math.Max(1, 输入量 / 除数);
        return 单位 with { SP = Math.Min(byte.MaxValue, 单位.SP + 增量) };
    }

    public static int 计算人物经验候选(
        战场单位状态 行动者,
        战场单位状态 目标,
        bool 击倒)
    {
        var 等级差 = Math.Clamp(目标.等级 - 行动者.等级, -1, 47);
        var 候选 = 2 * 等级差 + 6;
        if (!击倒)
        {
            return 候选;
        }

        var 特殊目标 = 目标.临时状态
            .Any(项 => 项.名称 == "特殊经验目标" && 项.值 != 0);
        return 候选 + (特殊目标
            ? 48
            : 64 / (Math.Max(行动者.等级 - 目标.等级, 0) + 2));
    }

    public static 战场单位状态 增加人物经验(
        战场单位状态 单位,
        int 经验增量)
    {
        if (经验增量 <= 0 || 单位.等级 >= 99)
        {
            return 单位.等级 >= 99
                ? 单位 with { 经验 = byte.MaxValue }
                : 单位;
        }

        var 等级 = 单位.等级;
        var 经验 = checked(单位.经验 + 经验增量);
        while (等级 < 99 && 经验 >= 150)
        {
            经验 -= 150;
            等级 += 1;
        }

        return 单位 with
        {
            等级 = 等级,
            经验 = 等级 >= 99 ? byte.MaxValue : 经验,
        };
    }
}
