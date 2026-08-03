using Microsoft.Xna.Framework;

namespace 引擎.表现.MonoGame;

public sealed record 逻辑画布布局(Rectangle 窗口内画面, int 整数倍)
{
    public Point? 换算鼠标(int 窗口X, int 窗口Y)
    {
        if (!窗口内画面.Contains(窗口X, 窗口Y))
        {
            return null;
        }

        return new Point(
            (窗口X - 窗口内画面.X) / 整数倍,
            (窗口Y - 窗口内画面.Y) / 整数倍);
    }
}

public static class 逻辑画布
{
    public static 逻辑画布布局 计算布局(
        int 窗口宽,
        int 窗口高,
        int 画布宽 = 游戏画面规格.基准宽,
        int 画布高 = 游戏画面规格.基准高)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(窗口宽);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(窗口高);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(画布宽);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(画布高);

        var 倍率 = Math.Max(
            1,
            Math.Min(
                窗口宽 / 画布宽,
                窗口高 / 画布高));
        var 宽 = 画布宽 * 倍率;
        var 高 = 画布高 * 倍率;
        return new 逻辑画布布局(
            new Rectangle((窗口宽 - 宽) / 2, (窗口高 - 高) / 2, 宽, 高),
            倍率);
    }
}
