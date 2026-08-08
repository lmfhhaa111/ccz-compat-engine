using System.Buffers.Binary;
using 引擎.核心.状态;
using 引擎.数据.当前版本;

namespace 引擎.战斗;

/// <summary>
/// 原版雷具的静态数据、范围、伤害和连锁排队规则。
/// 这一层不播放画面、不消耗随机数，玩家模式和MCP模式必须共用。
/// </summary>
public static class 原版雷具结算规则
{
    private static readonly (坐标 偏移, byte 权重)[] 中心 =
    [
        (new 坐标(0, 0), 100),
    ];

    private static readonly (坐标 偏移, byte 权重)[] 四邻 =
    [
        (new 坐标(0, -1), 90),
        (new 坐标(1, 0), 90),
        (new 坐标(0, 1), 90),
        (new 坐标(-1, 0), 90),
    ];

    private static readonly (坐标 偏移, byte 权重)[] 四斜角 =
    [
        (new 坐标(1, -1), 90),
        (new 坐标(1, 1), 90),
        (new 坐标(-1, 1), 90),
        (new 坐标(-1, -1), 90),
    ];

    private static readonly (坐标 偏移, byte 权重)[] 范围三外圈 =
    [
        (new 坐标(2, 0), 80),
        (new 坐标(-2, 0), 80),
        (new 坐标(0, -2), 80),
        (new 坐标(0, 2), 80),
    ];

    private static readonly (坐标 偏移, byte 权重)[] 范围八外圈 =
    [
        (new 坐标(-1, -2), 80),
        (new 坐标(-1, 2), 80),
        (new 坐标(0, -2), 80),
        (new 坐标(0, 2), 80),
        (new 坐标(1, -2), 80),
        (new 坐标(1, 2), 80),
        (new 坐标(-2, -1), 80),
        (new 坐标(2, -1), 80),
        (new 坐标(-2, 0), 80),
        (new 坐标(2, 0), 80),
        (new 坐标(-2, 1), 80),
        (new 坐标(2, 1), 80),
    ];

    public static 原版雷具定义 读取定义(DATA基础物品 物品)
    {
        ArgumentNullException.ThrowIfNull(物品);
        var 原始记录 = 物品.原始记录;
        if (原始记录.Length < 24)
        {
            throw new InvalidDataException($"雷具物品{物品.物品号}原始记录只有{原始记录.Length}字节，无法读取+0x17范围字段。");
        }

        if (原始记录[0x11] != 87)
        {
            throw new InvalidDataException($"物品{物品.物品号}的+0x11效果类型为{原始记录[0x11]}，不是雷具87。");
        }

        var 范围类型 = 原始记录[0x17];
        if (范围类型 is not (0 or 1 or 2 or 3 or 8))
        {
            throw new InvalidDataException($"雷具物品{物品.物品号}使用了尚未确认的范围类型{范围类型}。");
        }

        return new 原版雷具定义(
            物品.物品号,
            原始记录[0x10],
            BinaryPrimitives.ReadUInt16LittleEndian(原始记录.AsSpan(0x15, 2)),
            范围类型);
    }

    public static IReadOnlyList<原版雷具范围格> 生成范围(
        原版雷具定义 定义,
        坐标 中心坐标,
        int 地图宽,
        int 地图高)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(地图宽);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(地图高);

        var 偏移表 = 定义.范围类型 switch
        {
            0 => 中心,
            1 => [..中心, ..四邻],
            2 => [..中心, ..四邻, ..四斜角],
            3 => [..中心, ..四邻, ..四斜角, ..范围三外圈],
            8 => [..中心, ..四邻, ..四斜角, ..范围八外圈],
            _ => throw new InvalidDataException($"尚未确认的雷具范围类型{定义.范围类型}。"),
        };

        return 偏移表
            .Select(项 => new 原版雷具范围格(
                new 坐标(中心坐标.X + 项.偏移.X, 中心坐标.Y + 项.偏移.Y),
                项.权重))
            .Where(项 => 项.坐标.X >= 0 && 项.坐标.X < 地图宽
                && 项.坐标.Y >= 0 && 项.坐标.Y < 地图高)
            .ToArray();
    }

    public static 原版雷具伤害 计算伤害(ushort 威力, byte 权重, int 当前HP)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(当前HP);
        var 计算值 = 威力 * 权重 / 100;
        if (威力 != 0 && 计算值 == 0)
        {
            计算值 = 1;
        }

        return new 原版雷具伤害(计算值, Math.Min(计算值, 当前HP));
    }
}

public sealed record 原版雷具定义(
    int 物品号,
    byte 模式,
    ushort 威力,
    byte 范围类型);

public sealed record 原版雷具范围格(坐标 坐标, byte 权重);

public sealed record 原版雷具伤害(int 计算伤害, int 实际伤害);

/// <summary>
/// 0x0040D98A的FIFO待爆队列。雷具在入队时去重，而不是出队时去重。
/// 调用者必须先完整结算当前雷具，再按它的范围坐标顺序调用扫描范围。
/// </summary>
public sealed class 原版雷具FIFO队列
{
    private readonly Queue<原版战场格触发状态> 队列 = new();
    private readonly HashSet<int> 已入队线性格 = [];

    public int 数量 => 队列.Count;

    public bool 尝试入队(原版战场格触发状态 雷具)
    {
        ArgumentNullException.ThrowIfNull(雷具);
        if (雷具.雷具物品号 == 0 || !已入队线性格.Add(雷具.原版线性格索引))
        {
            return false;
        }

        队列.Enqueue(雷具);
        return true;
    }

    public void 扫描范围(
        IEnumerable<原版雷具范围格> 范围,
        坐标 当前中心,
        Func<坐标, 原版战场格触发状态?> 读取雷具)
    {
        ArgumentNullException.ThrowIfNull(范围);
        ArgumentNullException.ThrowIfNull(读取雷具);
        foreach (var 范围格 in 范围)
        {
            if (范围格.坐标 == 当前中心)
            {
                continue;
            }

            if (读取雷具(范围格.坐标) is { 雷具物品号: not 0 } 雷具)
            {
                尝试入队(雷具);
            }
        }
    }

    public bool 尝试出队(out 原版战场格触发状态? 雷具) => 队列.TryDequeue(out 雷具);
}
