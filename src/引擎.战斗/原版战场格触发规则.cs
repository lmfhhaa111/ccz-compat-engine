using 引擎.核心.状态;

namespace 引擎.战斗;

/// <summary>
/// 原版0x00510000两字节格表以及0x004376E8的纯规则。
/// 这张表不是地图资源，也不能由动态地图覆盖反推。
/// </summary>
public static class 原版战场格触发规则
{
    public sealed record 逐格触发路径结果(
        IReadOnlyList<坐标> 实际路径,
        坐标? 雷具命中格);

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

    /// <summary>
    /// 对应0x437D59中调用0x4376E8(..., 0)的规划阻挡部分。
    /// 按地图坐标逐格读取，保留原版“宽字段-1”线性索引别名。
    /// </summary>
    public static HashSet<坐标> 建立规划阻挡格(
        IReadOnlyList<原版战场格触发状态> 表,
        int 地图宽字段,
        int 地图高,
        byte 单位原始阵营分类,
        Func<byte, byte> 读取雷具触发方式)
    {
        ArgumentNullException.ThrowIfNull(表);
        ArgumentNullException.ThrowIfNull(读取雷具触发方式);
        var 结果 = new HashSet<坐标>();
        if (表.Count == 0)
        {
            return 结果;
        }
        var 按线性索引 = 表
            .GroupBy(项 => 项.原版线性格索引)
            .ToDictionary(组 => 组.Key, 组 => 组.Last());
        for (var y = 0; y < 地图高; y += 1)
        {
            for (var x = 0; x < 地图宽字段; x += 1)
            {
                var 坐标 = new 坐标(x, y);
                按线性索引.TryGetValue(计算原版线性格索引(地图宽字段, 坐标), out var 格);
                var 触发方式 = 格 is null
                    ? byte.MaxValue
                    : 读取雷具触发方式(格.雷具物品号);
                if (判断规划阻挡(格, 触发方式, 单位原始阵营分类))
                {
                    结果.Add(坐标);
                }
            }
        }
        return 结果;
    }

    /// <summary>
    /// 对应玩家0x43D531和敌方0x43A959的真实逐格循环。起点不检查；
    /// 每走入一个新格才调用0x4376E8(..., 1)，命中后保留该格并丢弃后续路径。
    /// </summary>
    public static 逐格触发路径结果 截断到首个逐格触发(
        IReadOnlyList<坐标> 原路径,
        IReadOnlyList<原版战场格触发状态> 表,
        int 地图宽字段,
        byte 单位原始阵营分类,
        Func<byte, byte> 读取雷具触发方式)
    {
        ArgumentNullException.ThrowIfNull(原路径);
        ArgumentNullException.ThrowIfNull(表);
        ArgumentNullException.ThrowIfNull(读取雷具触发方式);
        if (原路径.Count <= 1)
        {
            return new 逐格触发路径结果(原路径.ToArray(), null);
        }

        for (var i = 1; i < 原路径.Count; i += 1)
        {
            var 坐标 = 原路径[i];
            var 格 = 读取(表, 地图宽字段, 坐标);
            var 触发方式 = 格 is null
                ? byte.MaxValue
                : 读取雷具触发方式(格.雷具物品号);
            if (!判断逐格触发(格, 触发方式, 单位原始阵营分类))
            {
                continue;
            }

            return new 逐格触发路径结果(原路径.Take(i + 1).ToArray(), 坐标);
        }

        return new 逐格触发路径结果(原路径.ToArray(), null);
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
