using 引擎.核心.状态;

namespace 引擎.表现.MonoGame;

public sealed record R画布坐标(int X, int Y);

public static class R场景投影
{
    private const int 当前版本投影宽 = 200;
    private const int 当前版本镜头X = 60;
    private const int 当前版本镜头Y = 25;

    public static R画布坐标 地图格转画布(坐标 地图格, int 高度 = 0) =>
        new(
            8 * (地图格.X - 地图格.Y)
                + 4 * 当前版本投影宽
                - 8
                - 8 * 当前版本镜头X,
            4 * (地图格.X + 地图格.Y)
                - 8 * 高度
                - (8 * 当前版本镜头Y - 8));

    public static 坐标 画布转最近地图格(int 画布X, int 画布Y)
    {
        var 差 = (画布X - 312) / 8D;
        var 和 = (画布Y + 192) / 4D;
        return new 坐标(
            (int)Math.Round((差 + 和) / 2D, MidpointRounding.AwayFromZero),
            (int)Math.Round((和 - 差) / 2D, MidpointRounding.AwayFromZero));
    }
}
