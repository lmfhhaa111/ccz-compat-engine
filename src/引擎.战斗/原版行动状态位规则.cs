using 引擎.核心.状态;

namespace 引擎.战斗;

/// <summary>
/// 原版战场记录+0x0D的行动状态位。原始值0是有效状态，不能根据
/// 合并后的“可以行动”字段反推0x06。
/// </summary>
public static class 原版行动状态位规则
{
    public static 战场单位状态 写入(战场单位状态 单位, byte 状态位) =>
        投影(单位 with
        {
            原版行动状态位 = unchecked((byte)(单位.原版行动状态位 | 状态位)),
        });

    public static 战场单位状态 清除(战场单位状态 单位, byte 状态位) =>
        投影(单位 with
        {
            原版行动状态位 = unchecked((byte)(单位.原版行动状态位 & ~状态位)),
        });

    public static 战场单位状态 投影(战场单位状态 单位) =>
        单位 with
        {
            可以行动 = 单位.参与战场
                && (单位.原版行动状态位 & 0x0A) == 0,
        };
}
