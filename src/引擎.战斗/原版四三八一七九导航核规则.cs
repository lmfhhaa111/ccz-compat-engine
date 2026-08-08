using 引擎.核心.状态;

namespace 引擎.战斗;

/// <summary>
/// 原版0x00438179写入的AI导航核。它不是单纯的曼哈顿距离公式：
/// 分数只写入地形可通行且未被其他单位占用的格，但递归扩散本身仍按
/// 固定上、右、下、左顺序继续，因此必须保留“先到的路径先写”语义。
/// </summary>
public sealed record 原版四三八一七九导航核结果(
    int 宽,
    int 高,
    IReadOnlyList<byte> 分数)
{
    public byte 读取(坐标 坐标)
    {
        if (坐标.X < 0 || 坐标.X >= 宽 || 坐标.Y < 0 || 坐标.Y >= 高)
        {
            return 0;
        }

        return 分数[坐标.Y * 宽 + 坐标.X];
    }
}

public static class 原版四三八一七九导航核规则
{
    private static readonly 坐标[] 四方向 =
    [
        new(0, -1),
        new(1, 0),
        new(0, 1),
        new(-1, 0),
    ];

    public static 原版四三八一七九导航核结果 建立(
        第一阶段战场地图 地图,
        坐标 中心,
        int 中心分,
        int 详细职业号,
        坐标 当前单位坐标,
        Func<坐标, bool> 地形可通行,
        Func<坐标, byte> 读取占用记录号)
    {
        ArgumentNullException.ThrowIfNull(地图);
        ArgumentNullException.ThrowIfNull(地形可通行);
        ArgumentNullException.ThrowIfNull(读取占用记录号);
        if (中心分 is not (10 or 20))
        {
            throw new ArgumentOutOfRangeException(nameof(中心分));
        }

        var 分数 = new byte[地图.宽 * 地图.高];
        传播(中心, 中心分);
        return new 原版四三八一七九导航核结果(地图.宽, 地图.高, 分数);

        void 传播(坐标 当前, int 值)
        {
            if (值 < 9 || !在地图内(地图, 当前))
            {
                return;
            }

            var 索引 = 当前.Y * 地图.宽 + 当前.X;
            var 占用记录号 = 读取占用记录号(当前);
            if (地形可通行(当前)
                && 分数[索引] == 0
                && (占用记录号 == 原版战场占用表规则.空记录
                    || 当前 == 当前单位坐标))
            {
                分数[索引] = unchecked((byte)(分数[索引] + 值));
            }

            // 详细职业15/16在尝试写中心格后立刻返回，不扩散到任何邻格。
            if (详细职业号 is 15 or 16)
            {
                return;
            }

            var 下一值 = 值 <= 10 ? 值 - 1 : 值 - 10;
            foreach (var 偏移 in 四方向)
            {
                传播(new 坐标(当前.X + 偏移.X, 当前.Y + 偏移.Y), 下一值);
            }
        }
    }

    private static bool 在地图内(第一阶段战场地图 地图, 坐标 坐标) =>
        坐标.X >= 0 && 坐标.X < 地图.宽
        && 坐标.Y >= 0 && 坐标.Y < 地图.高;
}
