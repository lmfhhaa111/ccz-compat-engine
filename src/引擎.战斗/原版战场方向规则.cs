using 引擎.核心.状态;

namespace 引擎.战斗;

/// <summary>
/// 当前原版0x0042855F的两点四方向判定。
/// </summary>
public static class 原版战场方向规则
{
    public static int 计算朝向(坐标 起点, 坐标 目标)
    {
        var x1 = unchecked((short)起点.X);
        var y1 = unchecked((short)起点.Y);
        var x2 = unchecked((short)目标.X);
        var y2 = unchecked((short)目标.Y);

        if (x2 <= x1)
        {
            var 横向差 = unchecked((ushort)(x1 - x2));
            if (y2 <= y1)
            {
                var 上向差 = unchecked((ushort)(y1 - y2));
                return 横向差 < 上向差 ? 0 : 3;
            }

            var 下向差 = unchecked((ushort)(y2 - y1));
            return 横向差 < 下向差 ? 2 : 3;
        }

        var 右向差 = unchecked((ushort)(x2 - x1));
        if (y2 <= y1)
        {
            var 上向差 = unchecked((ushort)(y1 - y2));
            return 右向差 >= 上向差 ? 1 : 0;
        }

        var 右下纵向差 = unchecked((ushort)(y2 - y1));
        return 右向差 < 右下纵向差 ? 2 : 1;
    }
}
