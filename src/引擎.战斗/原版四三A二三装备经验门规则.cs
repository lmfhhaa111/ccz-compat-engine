namespace 引擎.战斗;

/// <summary>
/// 原版0x0043A23A。只用于普通物理和招式调用的武器/护具经验入口，
/// 不能拿它禁止回合成长、道具等其他装备经验来源。
/// </summary>
public static class 原版四三A二三装备经验门规则
{
    public static bool 允许攻击装备经验(
        int 原版规则模式4087,
        bool 当前版本四CE二一F开关,
        bool 特殊战斗上下文) =>
        unchecked((byte)原版规则模式4087) == 0
        || 当前版本四CE二一F开关
        || 特殊战斗上下文;
}
