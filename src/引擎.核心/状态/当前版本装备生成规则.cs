using 引擎.数据.当前版本;

namespace 引擎.核心.状态;

/// <summary>
/// 原版0x00407DEC和0x00407FE7对应的装备状态生产者。
/// 玩家模式和MCP模式必须共用这一层；模式开关只能跳过表现，不能改变等级、经验或物品号。
/// </summary>
public static class 当前版本装备生成规则
{
    private static readonly int[] 默认装备组起始物品号 =
        [0, 3, 6, 9, 12, 15, 18, 21, 24, 27, 57, 60, 63];

    public static 装备运行状态 空槽() => new(null, 0, 0);

    /// <summary>
    /// 按原版通用setter建立指定装备。等级编码0表示按人物等级自动计算。
    /// 普通装备显式最高Lv5，宝物显式最高Lv10；辅助装备固定为255/255。
    /// </summary>
    public static 装备运行状态 建立指定装备(
        DATA基础物品 物品,
        int 人物等级,
        int 等级编码)
    {
        ArgumentNullException.ThrowIfNull(物品);
        var 槽位 = 当前版本装备与商店规则.取得装备槽位(物品)
            ?? throw new InvalidDataException($"物品{物品.物品号}不是装备，不能生成装备状态。");
        if (槽位 == 装备槽位.辅助)
        {
            return new 装备运行状态(物品.物品号, byte.MaxValue, byte.MaxValue);
        }

        var 是宝物 = (物品.类型 & 1) != 0;
        var 最高显式等级 = 是宝物 ? 10 : 5;
        var 等级 = 等级编码 == 0
            ? 计算自动等级(是宝物, 人物等级)
            : 等级编码 == byte.MaxValue
                ? byte.MaxValue
                : Math.Clamp(等级编码, 1, 最高显式等级);
        var 经验 = 是宝物
            ? 等级 >= 9 ? byte.MaxValue : 0
            : 等级 >= 5 ? byte.MaxValue : 0;
        return new 装备运行状态(物品.物品号, 等级, 经验);
    }

    /// <summary>
    /// 按原版0x00407FE7扫描职业的第一个许可类别，生成默认武器或防具。
    /// 找不到合法类别时，原版不改原槽位。
    /// </summary>
    public static 装备运行状态 生成默认装备(
        DATA字段表 数据,
        DATA职业详细 职业,
        int 人物等级,
        装备槽位 槽位,
        bool 降低一小级,
        装备运行状态 原槽位)
    {
        ArgumentNullException.ThrowIfNull(数据);
        ArgumentNullException.ThrowIfNull(职业);
        ArgumentNullException.ThrowIfNull(原槽位);
        if (槽位 == 装备槽位.辅助)
        {
            return 原槽位;
        }

        var 开始类型 = 槽位 == 装备槽位.武器 ? 0 : 20;
        var 结束类型 = 槽位 == 装备槽位.武器 ? 20 : 26;
        var 类型 = Enumerable.Range(开始类型, 结束类型 - 开始类型)
            .FirstOrDefault(
                候选 => 候选 < 职业.装备许可.Length && 职业.装备许可[候选] != 0,
                -1);
        if (类型 < 0)
        {
            return 原槽位;
        }

        var 原版等级 = unchecked((byte)人物等级);
        var 装备阶数 = Math.Min(原版等级 / 20, 2);
        var 装备等级 = 原版等级 < 60
            ? 原版等级 % 20 / 4 + 1
            : 5;
        if (降低一小级)
        {
            装备等级 = Math.Max(0, 装备等级 - 1);
            if (装备等级 < 1)
            {
                if (装备阶数 >= 1)
                {
                    装备等级 = 5;
                    装备阶数 -= 1;
                }
                else
                {
                    装备等级 = 1;
                }
            }
        }

        var 映射位置 = 类型 / 2;
        if (映射位置 >= 默认装备组起始物品号.Length)
        {
            throw new InvalidDataException($"装备类型{类型}没有默认装备组映射。");
        }

        var 物品号 = 默认装备组起始物品号[映射位置] + 装备阶数;
        if (物品号 < 0
            || 物品号 >= 数据.基础物品.Count
            || 当前版本装备与商店规则.取得装备槽位(数据.基础物品[物品号]) != 槽位)
        {
            throw new InvalidDataException($"默认装备类型{类型}和阶数{装备阶数}换算得到了无效物品{物品号}。");
        }

        return new 装备运行状态(
            物品号,
            装备等级,
            装备等级 < 5 ? 0 : byte.MaxValue);
    }

    public static int 计算自动等级(bool 是宝物, int 人物等级)
    {
        var 原版等级 = unchecked((byte)人物等级);
        if (是宝物)
        {
            return Math.Min(9, 原版等级 / 6 + 1);
        }

        return 原版等级 < 60
            ? 原版等级 % 20 / 4 + 1
            : 5;
    }
}
