using 引擎.核心.状态;

namespace 引擎.表现.MonoGame;

public sealed record 战场视口布局(
    int 地图像素X,
    int 地图像素Y,
    int 宽,
    int 高,
    int 画布X,
    int 画布Y,
    int 画布宽,
    int 画布高,
    int 地图格宽,
    int 地图格高,
    int 总画布宽,
    int 总画布高)
{
    public const int 原始格边长 = 48;
    public const int 战斗顶部界面高 = 68;

    public static 战场视口布局 原尺寸完整显示(int 地图格宽, int 地图格高)
    {
        if (地图格宽 <= 0 || 地图格高 <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(地图格宽), "战场尺寸必须大于零。");
        }

        var 地图宽 = checked(地图格宽 * 原始格边长);
        var 地图高 = checked(地图格高 * 原始格边长);
        var 总画布宽 = Math.Max(游戏画面规格.基准宽, 地图宽);
        var 地图画布X = (总画布宽 - 地图宽) / 2;

        return new 战场视口布局(
            0,
            0,
            地图宽,
            地图高,
            地图画布X,
            战斗顶部界面高,
            地图宽,
            地图高,
            地图格宽,
            地图格高,
            总画布宽,
            checked(战斗顶部界面高 + 地图高));
    }

    public 坐标? 画布转地图格(int 画布X, int 画布Y, int 地图格宽, int 地图格高)
    {
        if (地图格宽 != this.地图格宽 || 地图格高 != this.地图格高)
        {
            throw new ArgumentException("点击换算使用的战场尺寸与当前视口不一致。");
        }

        if (画布X < this.画布X
            || 画布Y < this.画布Y
            || 画布X >= this.画布X + 画布宽
            || 画布Y >= this.画布Y + 画布高)
        {
            return null;
        }

        return new 坐标(
            (画布X - this.画布X) / 原始格边长,
            (画布Y - this.画布Y) / 原始格边长);
    }

    public (int X, int Y) 地图格转画布(坐标 地图格)
    {
        var 矩形 = 地图格转画布矩形(地图格);
        return (矩形.X, 矩形.Y);
    }

    public (int X, int Y, int 宽, int 高) 地图格转画布矩形(坐标 地图格) =>
        (
            画布X + 地图格.X * 原始格边长,
            画布Y + 地图格.Y * 原始格边长,
            原始格边长,
            原始格边长);

    public int 地图列边界转画布(int 列) => 画布X + 列 * 原始格边长;

    public int 地图行边界转画布(int 行) => 画布Y + 行 * 原始格边长;
}
