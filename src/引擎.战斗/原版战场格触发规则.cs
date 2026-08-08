using 引擎.核心.状态;

namespace 引擎.战斗;

/// <summary>
/// 原版0x00510000两字节格表以及0x004376E8的纯规则。
/// 这张表不是地图资源，也不能由动态地图覆盖反推。
/// </summary>
public static class 原版战场格触发规则
{
    public static int 计算原版线性格索引(int 地图宽字段, 坐标 坐标)
    {
        ArgumentOutOfRangeException.ThrowIfLessThanOrEqual(地图宽字段, 1);

        if (坐标.X < 0 || 坐标.X > byte.MaxValue
            || 坐标.Y < 0 || 坐标.Y > byte.MaxValue)
        {
            throw new ArgumentOutOfRangeException(nameof(坐标));
        }

        // 0x004362C2明确使用“地图宽字段-1”作为行跨度；不能擅自
        // 换成常见的Y*宽+X，否则边界坐标的历史别名会消失。
        return checked(坐标.X + 坐标.Y * (地图宽字段 - 1));
    }

    public static IReadOnlyList<原版战场格触发状态> 写入(
        IReadOnlyList<原版战场格触发状态> 原表,
        int 地图宽字段,
        坐标 坐标,
        byte 雷具物品号,
        byte 触发阵营模式)
    {
        ArgumentNullException.ThrowIfNull(原表);
        var 索引 = 计算原版线性格索引(地图宽字段, 坐标);
        return 原表
            .Where(项 => 项.原版线性格索引 != 索引)
            .Append(new 原版战场格触发状态(
                索引,
                坐标,
                雷具物品号,
                触发阵营模式))
            .ToArray();
    }

    public static 原版战场格触发状态? 读取(
        IReadOnlyList<原版战场格触发状态> 表,
        int 地图宽字段,
        坐标 坐标)
    {
        ArgumentNullException.ThrowIfNull(表);
        var 索引 = 计算原版线性格索引(地图宽字段, 坐标);
        return 表.LastOrDefault(项 => 项.原版线性格索引 == 索引);
    }

    public static IReadOnlyList<原版战场格触发状态> 移除(
        IReadOnlyList<原版战场格触发状态> 原表,
        int 地图宽字段,
        坐标 坐标)
    {
        ArgumentNullException.ThrowIfNull(原表);
        var 索引 = 计算原版线性格索引(地图宽字段, 坐标);
        return 原表.Where(项 => 项.原版线性格索引 != 索引).ToArray();
    }

    public static bool 判断规划阻挡(
        原版战场格触发状态? 格,
        byte 雷具触发方式,
        byte 单位原始阵营分类) =>
        通过公共启用门(格, 雷具触发方式)
        && 格!.触发阵营模式 != 2
        && 单位原始阵营分类 == 0;

    public static bool 判断逐格触发(
        原版战场格触发状态? 格,
        byte 雷具触发方式,
        byte 单位原始阵营分类)
    {
        if (!通过公共启用门(格, 雷具触发方式))
        {
            return false;
        }

        return 格!.触发阵营模式 switch
        {
            0 => 单位原始阵营分类 != 1,
            1 => 单位原始阵营分类 == 0,
            _ => 单位原始阵营分类 < 2,
        };
    }

    public static IReadOnlyList<原版战场格触发状态> 写入EEX特殊障碍(
        IReadOnlyList<原版战场格触发状态> 原表,
        int 地图宽字段,
        int 原始X,
        int 原始Y,
        int 原始对象号,
        int 触发来源值)
    {
        var x = unchecked((byte)原始X);
        if (x < 40)
        {
            return 原表;
        }

        var 坐标 = new 坐标(unchecked((byte)(x - 40)), unchecked((byte)原始Y));
        var 雷具物品号 = unchecked((byte)(原始对象号 + 0x6F));
        var 模式 = 触发来源值 == 0
            ? (byte)0
            : unchecked((byte)(触发来源值 + 1));
        return 写入(原表, 地图宽字段, 坐标, 雷具物品号, 模式);
    }

    private static bool 通过公共启用门(
        原版战场格触发状态? 格,
        byte 雷具触发方式) =>
        格 is { 雷具物品号: not 0 }
        && 雷具触发方式 == 0;
}
