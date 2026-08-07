using 引擎.核心.状态;

namespace 引擎.战斗;

/// <summary>
/// 原版战斗物品库存的BYTE槽规则。
/// 对应0x45AFA9的槽号换算和0x40D955的单次扣除。
/// </summary>
public static class 原版战斗物品库存规则
{
    public const int 第一个物品号 = 87;
    public const int 库存槽数 = 169;
    public const byte 无效槽号 = byte.MaxValue;

    /// <summary>
    /// 原版先把传入编号截成无符号BYTE，再用低八位减87。
    /// 低八位小于87时返回0xFF。
    /// </summary>
    public static byte 映射库存槽(int 原始物品号)
    {
        var 低八位物品号 = unchecked((byte)原始物品号);
        return 低八位物品号 < 第一个物品号
            ? 无效槽号
            : unchecked((byte)(低八位物品号 - 第一个物品号));
    }

    public static byte 读取数量(
        背包和金钱状态 背包和金钱,
        int 原始物品号)
    {
        ArgumentNullException.ThrowIfNull(背包和金钱);

        var 槽号 = 映射库存槽(原始物品号);
        if (槽号 == 无效槽号)
        {
            return 0;
        }

        var 规范物品号 = 第一个物品号 + 槽号;
        var 找到位置 = 查找唯一稀疏项(背包和金钱.物品, 规范物品号);
        if (找到位置 < 0)
        {
            return 0;
        }

        return 读取BYTE数量(背包和金钱.物品[找到位置]);
    }

    /// <summary>
    /// 原版先换算槽号；槽号无效、槽为空或数量为0时都不写库存。
    /// 数量非0时只把对应BYTE减1，不读取或改动其他槽。
    /// </summary>
    public static 战斗物品库存扣除结果 扣除一次(
        背包和金钱状态 背包和金钱,
        int 原始物品号)
    {
        ArgumentNullException.ThrowIfNull(背包和金钱);

        var 槽号 = 映射库存槽(原始物品号);
        if (槽号 == 无效槽号)
        {
            return new 战斗物品库存扣除结果(
                背包和金钱,
                槽号,
                规范物品号: -1,
                原数量: 0,
                剩余数量: 0,
                已扣除: false);
        }

        var 规范物品号 = 第一个物品号 + 槽号;
        var 找到位置 = 查找唯一稀疏项(背包和金钱.物品, 规范物品号);

        if (找到位置 < 0)
        {
            return new 战斗物品库存扣除结果(
                背包和金钱,
                槽号,
                规范物品号,
                原数量: 0,
                剩余数量: 0,
                已扣除: false);
        }

        var 原数量 = 读取BYTE数量(背包和金钱.物品[找到位置]);
        if (原数量 == 0)
        {
            return new 战斗物品库存扣除结果(
                背包和金钱,
                槽号,
                规范物品号,
                原数量,
                剩余数量: 0,
                已扣除: false);
        }

        var 剩余数量 = unchecked((byte)(原数量 - 1));
        var 物品 = 背包和金钱.物品.ToList();
        if (剩余数量 == 0)
        {
            // 稀疏列表不保存零数量项；这与原版槽中写入0具有相同可见结果。
            物品.RemoveAt(找到位置);
        }
        else
        {
            物品[找到位置] = 物品[找到位置] with { 数量 = 剩余数量 };
        }

        var 新背包和金钱 = 背包和金钱 with { 物品 = 物品 };
        return new 战斗物品库存扣除结果(
            新背包和金钱,
            槽号,
            规范物品号,
            原数量,
            剩余数量,
            已扣除: true);
    }

    private static int 查找唯一稀疏项(
        IReadOnlyList<物品数量状态> 物品,
        int 规范物品号)
    {
        var 找到位置 = -1;
        for (var 位置 = 0; 位置 < 物品.Count; 位置 += 1)
        {
            if (物品[位置].物品号 != 规范物品号)
            {
                continue;
            }

            if (找到位置 >= 0)
            {
                throw new InvalidDataException($"背包物品号{规范物品号}重复；原版一个物品号只有一个BYTE库存槽。");
            }

            找到位置 = 位置;
        }

        return 找到位置;
    }

    private static byte 读取BYTE数量(物品数量状态 物品)
    {
        if (物品.数量 is < byte.MinValue or > byte.MaxValue)
        {
            throw new InvalidDataException(
                $"物品{物品.物品号}数量{物品.数量}无法放入原版BYTE库存槽。");
        }

        return (byte)物品.数量;
    }
}

public sealed record 战斗物品库存扣除结果(
    背包和金钱状态 背包和金钱,
    byte 槽号,
    int 规范物品号,
    byte 原数量,
    byte 剩余数量,
    bool 已扣除);
