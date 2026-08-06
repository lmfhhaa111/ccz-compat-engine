using System.Globalization;
using 引擎.核心.模组;
using 引擎.核心.状态;
using 引擎.数据.模组包;

namespace 引擎.战斗;

public sealed record 第一阶段战场地图(
    int 宽,
    int 高,
    IReadOnlyList<byte> 地形号)
{
    public byte 取得地形(坐标 坐标)
    {
        if (坐标.X < 0 || 坐标.X >= 宽 || 坐标.Y < 0 || 坐标.Y >= 高)
        {
            throw new ArgumentOutOfRangeException(nameof(坐标));
        }

        return 地形号[坐标.Y * 宽 + 坐标.X];
    }

    public static 第一阶段战场地图 读取(只读模组包 模组, int 地图号)
    {
        var 索引 = 模组.读取已核对Json<E5资源索引>("数据/E5资源索引.json");
        var 资源 = 索引.资源.Single(
            项 => string.Equals(项.来源文件, "Hexzmap.e5", StringComparison.OrdinalIgnoreCase)
                && 项.条目号 == 地图号);
        var 宽 = 读取属性(资源, "格宽");
        var 高 = 读取属性(资源, "格高");
        var 片段 = 资源.二进制片段.Single(项 => 项.名称 == "原始条目");
        var 汇总 = 模组.读取已核对资源(片段.相对路径);
        var 字节 = 汇总.AsSpan((int)片段.文件内偏移, 片段.字节数).ToArray();
        if (字节.Length != 2 + 宽 * 高
            || 字节[0] / 3 != 宽
            || 字节[1] / 3 != 高)
        {
            throw new InvalidDataException($"Hexzmap第{地图号}项尺寸不一致。");
        }

        return new 第一阶段战场地图(宽, 高, 字节[2..]);
    }

    private static int 读取属性(E5资源索引项 资源, string 名称)
    {
        if (!资源.属性.TryGetValue(名称, out var 文本)
            || !int.TryParse(文本, NumberStyles.Integer, CultureInfo.InvariantCulture, out var 值))
        {
            throw new InvalidDataException($"Hexzmap缺少属性{名称}。");
        }

        return 值;
    }
}

public sealed record 第一阶段移动图(
    IReadOnlyDictionary<坐标, int> 到达代价,
    IReadOnlyDictionary<坐标, 坐标> 前一格,
    IReadOnlyList<坐标> 发现顺序,
    IReadOnlyList<坐标> 全部发现顺序,
    IReadOnlySet<坐标> 可停留坐标)
{
    public IReadOnlyList<坐标> 取得路径(坐标 起点, 坐标 终点)
    {
        if (!到达代价.ContainsKey(终点))
        {
            return [];
        }

        var 反向 = new List<坐标> { 终点 };
        var 当前 = 终点;
        while (当前 != 起点)
        {
            if (!前一格.TryGetValue(当前, out 当前))
            {
                throw new InvalidDataException("移动图缺少前一格，不能重建路径。");
            }

            反向.Add(当前);
        }

        反向.Reverse();
        return 反向;
    }
}

public static class 第一阶段原生移动图
{
    private static readonly 坐标[] 方向 =
    [
        new(0, -1),
        new(1, 0),
        new(0, 1),
        new(-1, 0),
    ];

    public static 第一阶段移动图 建立(
        第一阶段战场地图 地图,
        坐标 起点,
        int 移动预算,
        IReadOnlyList<byte> 地形移动消耗,
        IReadOnlySet<坐标> 占用) =>
        建立(
            地图,
            起点,
            移动预算,
            地形移动消耗,
            占用,
            占用);

    public static 第一阶段移动图 建立(
        第一阶段战场地图 地图,
        坐标 起点,
        int 移动预算,
        IReadOnlyList<byte> 地形移动消耗,
        IReadOnlySet<坐标> 不可停留,
        IReadOnlySet<坐标> 不可经过)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(移动预算);
        if (地形移动消耗.Count != 30)
        {
            throw new InvalidDataException("职业地形移动消耗必须有30项。");
        }

        var 距离 = new int[地图.宽 * 地图.高];
        Array.Fill(距离, -1);
        var 前一格 = new Dictionary<坐标, 坐标>();
        var 发现顺序 = new List<坐标> { 起点 };
        // flag 8的敌方探测会在格子第一次写入距离图时立即返回单位。
        // 被单位占住的格不能成为落点，所以不在“发现顺序”里；但它仍然
        // 必须保留在这份完整顺序里，否则无法复刻AI最先发现了谁。
        var 全部发现顺序 = new List<坐标> { 起点 };
        距离[起点.Y * 地图.宽 + 起点.X] = 0;
        for (var 当前代价 = 0; 当前代价 <= 移动预算; 当前代价 += 1)
        {
            for (var y = 0; y < 地图.高; y += 1)
            {
                for (var x = 0; x < 地图.宽; x += 1)
                {
                    if (距离[y * 地图.宽 + x] != 当前代价)
                    {
                        continue;
                    }

                    var 来源 = new 坐标(x, y);
                    if (来源 != 起点 && 不可经过.Contains(来源))
                    {
                        continue;
                    }

                    foreach (var 偏移 in 方向)
                    {
                        var 目标 = new 坐标(x + 偏移.X, y + 偏移.Y);
                        if (目标.X < 0 || 目标.X >= 地图.宽
                            || 目标.Y < 0 || 目标.Y >= 地图.高)
                        {
                            continue;
                        }

                        var 索引 = 目标.Y * 地图.宽 + 目标.X;
                        if (距离[索引] >= 0)
                        {
                            continue;
                        }

                        var 地形号 = 地图.取得地形(目标);
                        var 消耗 = 地形移动消耗[地形号];
                        if (消耗 == byte.MaxValue || 当前代价 + 消耗 > 移动预算)
                        {
                            continue;
                        }

                        距离[索引] = 当前代价 + 消耗;
                        前一格[目标] = 来源;
                        全部发现顺序.Add(目标);
                        if (!不可停留.Contains(目标))
                        {
                            发现顺序.Add(目标);
                        }
                    }
                }
            }
        }

        var 到达 = new Dictionary<坐标, int>();
        for (var y = 0; y < 地图.高; y += 1)
        {
            for (var x = 0; x < 地图.宽; x += 1)
            {
                var 值 = 距离[y * 地图.宽 + x];
                if (值 >= 0)
                {
                    到达[new 坐标(x, y)] = 值;
                }
            }
        }

        return new 第一阶段移动图(
            到达,
            前一格,
            发现顺序,
            全部发现顺序,
            发现顺序.ToHashSet());
    }
}
