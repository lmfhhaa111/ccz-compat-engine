using Microsoft.Xna.Framework;
using 引擎.数据.当前版本;

namespace 引擎.表现.MonoGame;

public static class R地点光标画面工厂
{
    public const int 宽 = 18;
    public const int 高 = 20;

    public static 已解码画面 建立() => 建立箭头(
        new 像素颜色(7, 24, 31, 255),
        new 像素颜色(54, 225, 255, 255),
        new 像素颜色(240, 253, 255, 255));

    public static 已解码画面 建立人物箭头() => 建立箭头(
        new 像素颜色(55, 5, 9, 255),
        new 像素颜色(238, 45, 55, 255),
        new 像素颜色(255, 228, 228, 255));

    private static 已解码画面 建立箭头(像素颜色 外框, 像素颜色 主色, 像素颜色 高光)
    {
        var 像素 = Enumerable.Repeat(new 像素颜色(0, 0, 0, 0), 宽 * 高).ToArray();

        // 高对比度的向下箭头。箭头本身位于真实鼠标命中框里面，
        // 玩家直接点箭头也能触发对应地点。
        填矩形(像素, 6, 1, 7, 10, 外框);
        for (var 行 = 0; 行 < 7; 行 += 1)
        {
            填矩形(像素, 1 + 行, 9 + 行, 16 - 行 * 2, 1, 外框);
        }

        填矩形(像素, 8, 3, 3, 7, 主色);
        for (var 行 = 0; 行 < 5; 行 += 1)
        {
            填矩形(像素, 3 + 行, 10 + 行, 12 - 行 * 2, 1, 主色);
        }

        填矩形(像素, 8, 3, 1, 6, 高光);
        像素[9 * 宽 + 4] = 高光;
        像素[10 * 宽 + 5] = 高光;
        return new 已解码画面(宽, 高, 像素);
    }

    public static bool 应该显示(
        bool 玩家正在选择地点,
        bool 对象可见,
        bool 对象可点击,
        DATA人物 静态人物) =>
        玩家正在选择地点
        && 对象可见
        && 对象可点击
        && 当前版本R场景对象规则.是地点槽(静态人物);

    public static bool 应该显示人物箭头(
        bool 玩家正在选择对象,
        bool 对象可见,
        bool 对象可点击,
        DATA人物 静态人物) =>
        玩家正在选择对象
        && 对象可见
        && 对象可点击
        && !当前版本R场景对象规则.是地点槽(静态人物);

    public static Rectangle 计算绘制矩形(Rectangle 点击矩形) =>
        new(
            点击矩形.Center.X - 宽 / 2,
            点击矩形.Y + 3,
            宽,
            高);

    private static void 填矩形(
        像素颜色[] 像素,
        int x,
        int y,
        int 宽度,
        int 高度,
        像素颜色 颜色)
    {
        for (var 当前Y = y; 当前Y < y + 高度; 当前Y += 1)
        {
            for (var 当前X = x; 当前X < x + 宽度; 当前X += 1)
            {
                像素[当前Y * 宽 + 当前X] = 颜色;
            }
        }
    }
}
