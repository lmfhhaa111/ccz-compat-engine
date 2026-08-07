using 引擎.核心.状态;

namespace 引擎.战斗;

/// <summary>
/// 原版0x00435884、0x00435900、0x00442ABB、0x00442AE4和
/// 0x00442B03对应的独立地图占用状态。清格是无条件的，不能因为
/// 当前格里显示的是另一条记录就拒绝清除。
/// </summary>
public static class 原版战场占用表规则
{
    public const int 容量 = 1600;
    public const byte 空记录 = byte.MaxValue;

    public static IReadOnlyList<byte> 建立空表() =>
        Enumerable.Repeat(空记录, 容量).ToArray();

    public static byte 读取(
        IReadOnlyList<byte> 原表,
        int 地图宽,
        int 地图高,
        坐标 坐标)
    {
        核对表(原表);
        if (地图宽 <= 0
            || 地图高 <= 0
            || 坐标.X < 0
            || 坐标.X >= 地图宽
            || 坐标.Y < 0
            || 坐标.Y >= 地图高)
        {
            return 空记录;
        }

        var 位置 = checked(坐标.X + 地图宽 * 坐标.Y);
        return 位置 >= 容量 ? 空记录 : 原表[位置];
    }

    public static IReadOnlyList<byte> 写入(
        IReadOnlyList<byte> 原表,
        int 地图宽,
        int 地图高,
        坐标 坐标,
        int 记录号,
        byte 活动类型)
    {
        var 写入值 = 记录号 is >= 0 and <= 114 && 活动类型 != 3
            ? checked((byte)记录号)
            : 空记录;
        return 写入原始值(原表, 地图宽, 地图高, 坐标, 写入值);
    }

    public static IReadOnlyList<byte> 无条件清除(
        IReadOnlyList<byte> 原表,
        int 地图宽,
        int 地图高,
        坐标 坐标) =>
        写入原始值(原表, 地图宽, 地图高, 坐标, 空记录);

    public static IReadOnlyList<byte> 移动(
        IReadOnlyList<byte> 原表,
        int 地图宽,
        int 地图高,
        坐标 原坐标,
        坐标 新坐标,
        int 记录号,
        byte 活动类型)
    {
        var 已清旧格 = 无条件清除(原表, 地图宽, 地图高, 原坐标);
        return 写入(已清旧格, 地图宽, 地图高, 新坐标, 记录号, 活动类型);
    }

    private static IReadOnlyList<byte> 写入原始值(
        IReadOnlyList<byte> 原表,
        int 地图宽,
        int 地图高,
        坐标 坐标,
        byte 值)
    {
        核对表(原表);
        if (地图宽 <= 0
            || 地图高 <= 0
            || 坐标.X < 0
            || 坐标.X >= 地图宽
            || 坐标.Y < 0
            || 坐标.Y >= 地图高)
        {
            return 原表;
        }

        var 位置 = checked(坐标.X + 地图宽 * 坐标.Y);
        if (位置 >= 容量)
        {
            return 原表;
        }

        var 新表 = 原表.ToArray();
        新表[位置] = 值;
        return 新表;
    }

    private static void 核对表(IReadOnlyList<byte> 表)
    {
        ArgumentNullException.ThrowIfNull(表);
        if (表.Count != 容量)
        {
            throw new InvalidDataException(
                $"原版地图占用表必须是{容量}字节，实际{表.Count}字节。");
        }
    }
}
