using 引擎.核心.状态;

namespace 引擎.表现.MonoGame;

public sealed record 战场视口布局(
    int 地图像素X,
    int 地图像素Y,
    int 宽,
    int 高)
{
    public const int 格边长 = 48;

    public static 战场视口布局 以光标为中心(
        坐标 光标,
        int 地图格宽,
        int 地图格高,
        int 画布宽 = 游戏画面规格.基准宽,
        int 画布高 = 游戏画面规格.基准高)
    {
        var 地图宽 = checked(地图格宽 * 格边长);
        var 地图高 = checked(地图格高 * 格边长);
        var x = Math.Clamp(
            光标.X * 格边长 + 格边长 / 2 - 画布宽 / 2,
            0,
            Math.Max(0, 地图宽 - 画布宽));
        var y = Math.Clamp(
            光标.Y * 格边长 + 格边长 / 2 - 画布高 / 2,
            0,
            Math.Max(0, 地图高 - 画布高));
        return new 战场视口布局(x, y, Math.Min(画布宽, 地图宽), Math.Min(画布高, 地图高));
    }

    public 坐标? 画布转地图格(int 画布X, int 画布Y, int 地图格宽, int 地图格高)
    {
        var x = (地图像素X + 画布X) / 格边长;
        var y = (地图像素Y + 画布Y) / 格边长;
        return x >= 0 && x < 地图格宽 && y >= 0 && y < 地图格高
            ? new 坐标(x, y)
            : null;
    }

    public (int X, int Y) 地图格转画布(坐标 地图格) =>
        (地图格.X * 格边长 - 地图像素X, 地图格.Y * 格边长 - 地图像素Y);
}
