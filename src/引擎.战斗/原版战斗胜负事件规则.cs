using 引擎.核心.状态;

namespace 引擎.战斗;

/// <summary>
/// 原版0x0044C658/0x0044C74D只发布EEX事件5/6，
/// 不直接把战斗结果写成胜利或失败。
/// </summary>
public static class 原版战斗胜负事件规则
{
    public const string 敌方特殊目标有效状态名 = "敌方主将条件有效";
    public const string 我方特殊目标有效状态名 = "我方主将条件有效";

    public static 战场状态 发布胜利事件(战场状态 战场)
    {
        ArgumentNullException.ThrowIfNull(战场);
        if (战场.结果 != 战斗结果.未结束)
        {
            return 战场;
        }

        var 特殊目标 = 读取人物号(战场, "敌方主将人物号");
        var 特殊目标有效 = 读取存在标志(
            战场,
            敌方特殊目标有效状态名);
        var 特殊目标已离场 = 特殊目标有效
            && 战场.单位.Any(单位 =>
                单位.记录号 is >= 0x23 and <= 0x73
                && 单位.原版活动类型 is 3 or 4
                && unchecked((ushort)单位.静态人物号) == 特殊目标);
        var 普通敌方已全部离场 = !战场.单位.Any(单位 =>
            单位.记录号 is >= 0 and < 0x73
            && 单位.原版活动类型 == 2
            && 单位.原版阵营分类 is 2 or 3);

        return 特殊目标已离场 || 普通敌方已全部离场
            ? 战场 with { 胜利事件已发布 = true }
            : 战场;
    }

    public static 战场状态 发布失败事件(战场状态 战场)
    {
        ArgumentNullException.ThrowIfNull(战场);
        if (战场.结果 != 战斗结果.未结束)
        {
            return 战场;
        }

        var 特殊目标 = 读取人物号(战场, "我方主将人物号");
        var 特殊目标有效 = 读取存在标志(
            战场,
            我方特殊目标有效状态名);
        var 特殊目标已离场 = 特殊目标有效
            && 战场.单位.Any(单位 =>
                单位.记录号 is >= 0 and <= 0x23
                && 单位.原版活动类型 is 3 or 4
                && unchecked((ushort)单位.静态人物号) == 特殊目标);
        if (特殊目标已离场)
        {
            return 战场 with { 失败事件已发布 = true };
        }

        var 零号记录人物号 = 战场.单位
            .FirstOrDefault(单位 => 单位.记录号 == 0)?.静态人物号 ?? 0;
        var 仍有我方记录 = 零号记录人物号 != 0
            ? 战场.单位.Any(单位 =>
                单位.记录号 is >= 0 and < 0x73
                && 单位.原版活动类型 == 2
                && 规范化原版阵营分类(单位.原版阵营分类) == 0)
            : 战场.单位.Any(单位 =>
                单位.记录号 is >= 0 and <= 0x0F
                && 单位.原版活动类型 is 1 or 2);

        return 仍有我方记录
            ? 战场
            : 战场 with { 失败事件已发布 = true };
    }

    private static ushort 读取人物号(战场状态 战场, string 名称) =>
        unchecked((ushort)(战场.临时全局值.FirstOrDefault(项 => 项.名称 == 名称)?.值 ?? -1));

    private static bool 读取存在标志(战场状态 战场, string 名称)
    {
        var 显式标志 = 战场.临时全局值.FirstOrDefault(项 => 项.名称 == 名称);
        return 显式标志 is not null && (显式标志.值 & 1) != 0;
    }

    private static byte 规范化原版阵营分类(byte 原始分类) =>
        原始分类 <= 5 ? 原始分类 : (byte)0;
}
