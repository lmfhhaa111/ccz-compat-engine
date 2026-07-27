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
}
