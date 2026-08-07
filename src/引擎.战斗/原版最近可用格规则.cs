using 引擎.核心.模组;
using 引擎.核心.状态;

namespace 引擎.战斗;

/// <summary>
/// 还原0x0043F040：剧本显示、剧本移动等原版调用共同使用的合法落点搜索。
/// </summary>
public sealed class 原版最近可用格规则
{
    private static readonly 坐标[] 四方向 =
    [
        new(0, -1),
        new(1, 0),
        new(0, 1),
        new(-1, 0),
    ];

    private readonly 只读模组包 模组;

    public 原版最近可用格规则(只读模组包 模组)
    {
        this.模组 = 模组 ?? throw new ArgumentNullException(nameof(模组));
    }

    public 坐标 查找(
        第一阶段战场地图 地图,
        IReadOnlyList<byte> 地图占用表,
        坐标 目标,
        战场单位状态 单位)
    {
        var 职业系 = 第一阶段普通物理规则.职业转兵种系(单位.职业号);
        IReadOnlyList<byte> 地形移动消耗;
        if (职业系 == 当前版本职业系40边界规则.哨兵兵种系)
        {
            地形移动消耗 = 当前版本职业系40边界规则.建立哨兵地形移动消耗();
        }
        else
        {
            if (职业系 < 0 || 职业系 >= 模组.DATA.职业地形.Count)
            {
                throw new InvalidDataException(
                    $"职业{单位.职业号}换算出的职业系{职业系}越界。");
            }

            // 0x43F040直接读职业系地形记录+30的基础移动消耗，
            // 不经过黑玫瑰、汗血宝马等正常移动时的装备修正。
            地形移动消耗 = 模组.DATA.职业地形[职业系].三十种地形移动消耗;
        }

        return 查找(地图, 地图占用表, 目标, 地形移动消耗);
    }

    public static 坐标 查找(
        第一阶段战场地图 地图,
        IReadOnlyList<byte> 地图占用表,
        坐标 目标,
        IReadOnlyList<byte> 地形移动消耗)
    {
        if (地形移动消耗.Count != 30)
        {
            throw new InvalidDataException("职业地形移动消耗必须有30项。");
        }

        var 当前 = new 坐标(unchecked((byte)目标.X), unchecked((byte)目标.Y));
        for (var 外层方向 = 0; 外层方向 < 4; 外层方向 += 1)
        {
            if (当前.X != byte.MaxValue)
            {
                if (可以落脚(地图, 地图占用表, 当前, 地形移动消耗))
                {
                    return 当前;
                }

                for (var 邻格方向 = 0; 邻格方向 < 4; 邻格方向 += 1)
                {
                    var 邻格 = 按原版BYTE推进(地图, 当前, 邻格方向);
                    if (邻格.X != byte.MaxValue
                        && 可以落脚(地图, 地图占用表, 邻格, 地形移动消耗))
                    {
                        return 邻格;
                    }
                }
            }

            当前 = 按原版BYTE推进(地图, 当前, 外层方向);
        }

        var 最佳 = new 坐标(byte.MaxValue, byte.MaxValue);
        var 最佳距离 = (int)ushort.MaxValue;
        var 目标X = unchecked((byte)目标.X);
        var 目标Y = unchecked((byte)目标.Y);
        for (var y = 0; y < 地图.高; y += 1)
        {
            for (var x = 0; x < 地图.宽; x += 1)
            {
                var 候选 = new 坐标(x, y);
                if (!可以落脚(地图, 地图占用表, 候选, 地形移动消耗))
                {
                    continue;
                }

                var Y距离 = Math.Abs(目标Y - y);
                // 原版0x43F318..0x43F333的历史错误：候选在目标右侧时，
                // X距离被算成0，而不是绝对值。攻略复现必须保留。
                var X距离 = 目标X - x < 0 ? 0 : 目标X - x;
                var 距离 = X距离 + Y距离;
                if (距离 < 最佳距离)
                {
                    最佳 = 候选;
                    最佳距离 = 距离;
                }
            }
        }

        return 最佳;
    }

    private static bool 可以落脚(
        第一阶段战场地图 地图,
        IReadOnlyList<byte> 地图占用表,
        坐标 坐标,
        IReadOnlyList<byte> 地形移动消耗) =>
        坐标.X >= 0 && 坐标.X < 地图.宽
        && 坐标.Y >= 0 && 坐标.Y < 地图.高
        && 原版战场占用表规则.读取(地图占用表, 地图.宽, 地图.高, 坐标)
            == 原版战场占用表规则.空记录
        && 地形移动消耗[地图.取得地形(坐标)] != byte.MaxValue;

    private static 坐标 按原版BYTE推进(
        第一阶段战场地图 地图,
        坐标 来源,
        int 方向)
    {
        var X = unchecked((byte)(来源.X + 四方向[方向].X));
        var Y = unchecked((byte)(来源.Y + 四方向[方向].Y));
        return X >= 地图.宽 || Y >= 地图.高
            ? new 坐标(byte.MaxValue, Y)
            : new 坐标(X, Y);
    }
}
