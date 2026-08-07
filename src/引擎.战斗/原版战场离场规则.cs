using 引擎.核心.状态;

namespace 引擎.战斗;

/// <summary>
/// 当前原版0x00441744的规则收尾。调用者只负责按各自入口选择记录，
/// 这里不改HP，也不消费随机数。
/// </summary>
public static class 原版战场离场规则
{
    public static 原版战场离场结果 执行(
        队伍与人物状态 原队伍与人物,
        IReadOnlyList<战场单位状态> 原单位,
        IReadOnlyList<战斗表现事件状态> 原表现事件,
        IReadOnlyList<byte> 原地图占用表,
        int 地图宽,
        int 地图高,
        int 记录号,
        byte 第二参数,
        byte 第三参数,
        IReadOnlyList<int> 剧本方针转运行方针,
        string? 撤退台词)
    {
        ArgumentNullException.ThrowIfNull(原队伍与人物);
        ArgumentNullException.ThrowIfNull(原单位);
        ArgumentNullException.ThrowIfNull(原表现事件);
        ArgumentNullException.ThrowIfNull(原地图占用表);
        ArgumentNullException.ThrowIfNull(剧本方针转运行方针);

        var 位置 = Enumerable.Range(0, 原单位.Count)
            .FirstOrDefault(索引 => 原单位[索引].记录号 == 记录号, -1);
        if (位置 < 0 || 原单位[位置].原版活动类型 != 2)
        {
            return new 原版战场离场结果(
                原队伍与人物,
                原单位,
                原表现事件,
                原地图占用表,
                false);
        }

        var 前 = 原单位[位置];
        var 临时 = 前.临时状态
            .Where(项 => 项.名称 is not ("异常状态位" or "离场方式"))
            .ToList();
        临时.Add(new 命名整数状态("异常状态位", 0));
        var 后 = 前 with
        {
            在场 = false,
            原版活动类型 = 3,
            可以行动 = false,
            原版行动状态位 = unchecked((byte)(前.原版行动状态位 & ~0x08)),
            临时状态 = 临时,
        };
        var 单位 = 原单位.ToArray();
        单位[位置] = 后;
        单位 = 当前版本AI目标规则.清理离场目标引用(
            单位,
            记录号,
            剧本方针转运行方针);
        var 地图占用表 = 原版战场占用表规则.无条件清除(
            原地图占用表,
            地图宽,
            地图高,
            前.坐标);

        var 队伍与人物 = 原队伍与人物;
        if (第二参数 == 0)
        {
            var 人物 = 原队伍与人物.人物.ToArray();
            var 人物位置 = Array.FindIndex(人物, 项 => 项.静态人物号 == 前.静态人物号);
            // 原版+0x2A恰好为0时才累计。0x3B加入执行链会在两种加入方式
            // 完成后都把该字节写0，0x3C也直接用它测试“加入状态”；当前
            // 已加入正是这个原始0的可序列化表示。这里只映射零值，不猜
            // +0x2A其他非零值的业务名称。
            if (人物位置 >= 0 && 人物[人物位置].加入状态 == 人物加入状态.已加入)
            {
                人物[人物位置] = 人物[人物位置] with
                {
                    撤退数 = Math.Min(byte.MaxValue, 人物[人物位置].撤退数 + 1),
                };
                队伍与人物 = 原队伍与人物 with { 人物 = 人物 };
            }
        }

        var 使用死亡表现 = 第二参数 == 0 && (第三参数 != 0 || 前.静态人物号 == 0);
        var 事件 = 原表现事件.Append(
            new 战斗表现事件状态(
                原表现事件.Count,
                普通攻击表现类别.主动攻击,
                0,
                前,
                前,
                后,
                true,
                false,
                0,
                0,
                后.HP,
                后.MP,
                类型: 战斗表现事件类型.退场,
                攻击者结算后: 后,
                是死亡退场: 第三参数 != 0,
                使用死亡退场表现: 使用死亡表现,
                战斗台词: 第二参数 == 0 ? 撤退台词 : null,
                使用消失退场表现: 第二参数 != 0))
            .ToArray();
        return new 原版战场离场结果(
            队伍与人物,
            单位,
            事件,
            地图占用表,
            true);
    }

    /// <summary>
    /// 原版0x00456079按记录号0..114查第一个人物号相同且活动类型非0的记录。
    /// 找到活动1或3后也不会继续寻找后面的活动2记录。
    /// </summary>
    public static int? 查找单人入口记录号(
        IReadOnlyList<战场单位状态> 单位,
        int 静态人物号) =>
        单位
            .Where(项 => 项.记录号 is >= 0 and <= 114
                && 项.静态人物号 == 静态人物号
                && 项.原版活动类型 != 0)
            .OrderBy(项 => 项.记录号)
            .Select(项 => (int?)项.记录号)
            .FirstOrDefault();

    /// <summary>原版0x0043BC2A只确认115条内活动类型2且HP恰好为0的记录。</summary>
    public static IReadOnlyList<int> 取得零HP确认记录(IReadOnlyList<战场单位状态> 单位) =>
        单位
            .Where(项 => 项.记录号 is >= 0 and <= 114
                && 项.原版活动类型 == 2
                && 项.HP == 0)
            .OrderBy(项 => 项.记录号)
            .Select(项 => 项.记录号)
            .ToArray();
}

public sealed record 原版战场离场结果(
    队伍与人物状态 队伍与人物,
    IReadOnlyList<战场单位状态> 单位,
    IReadOnlyList<战斗表现事件状态> 表现事件,
    IReadOnlyList<byte> 地图占用表,
    bool 已执行);
