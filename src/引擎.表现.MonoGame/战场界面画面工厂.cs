using System.Drawing;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;
using System.Windows.Forms;
using 引擎.核心.状态;
using DrawingColor = System.Drawing.Color;
using DrawingRectangle = System.Drawing.Rectangle;

namespace 引擎.表现.MonoGame;

public static class 战场界面画面工厂
{
    private const int 格边长 = 20;
    private const int 地图显示宽 = 360;

    public static 已解码画面 建立(
        游戏状态 状态,
        IReadOnlyList<string>? 行动菜单 = null)
    {
        using var 位图 = new Bitmap(
            游戏画面规格.基准宽,
            游戏画面规格.基准高,
            PixelFormat.Format32bppArgb);
        using var 画笔 = Graphics.FromImage(位图);
        画笔.Clear(DrawingColor.Transparent);
        using var 细笔 = new Pen(DrawingColor.FromArgb(75, 255, 255, 255));
        for (var x = 0; x <= 18; x += 1)
        {
            画笔.DrawLine(细笔, x * 格边长, 0, x * 格边长, 480);
        }

        for (var y = 0; y <= 24; y += 1)
        {
            画笔.DrawLine(细笔, 0, y * 格边长, 地图显示宽, y * 格边长);
        }

        using var 字体 = new Font("SimSun", 9, FontStyle.Regular, GraphicsUnit.Point);
        foreach (var 单位 in 状态.战场.单位.Where(项 => 项.在场))
        {
            var 框 = new DrawingRectangle(
                单位.坐标.X * 格边长 + 2,
                单位.坐标.Y * 格边长 + 2,
                格边长 - 4,
                格边长 - 4);
            var 颜色 = 战场阵营关系.属于我方(单位.阵营)
                ? (单位.可以行动 ? DrawingColor.DeepSkyBlue : DrawingColor.SteelBlue)
                : DrawingColor.IndianRed;
            using var 刷 = new SolidBrush(DrawingColor.FromArgb(225, 颜色));
            画笔.FillEllipse(刷, 框);
            TextRenderer.DrawText(
                画笔,
                单位.静态人物号.ToString(System.Globalization.CultureInfo.InvariantCulture),
                字体,
                框,
                DrawingColor.White,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
        }

        var 光标 = 状态.界面与输入.战场光标;
        using var 光标笔 = new Pen(DrawingColor.Gold, 3);
        画笔.DrawRectangle(
            光标笔,
            光标.X * 格边长 + 1,
            光标.Y * 格边长 + 1,
            格边长 - 2,
            格边长 - 2);

        using var 面板刷 = new SolidBrush(DrawingColor.FromArgb(235, 8, 14, 22));
        画笔.FillRectangle(面板刷, 地图显示宽, 0, 280, 480);
        TextRenderer.DrawText(
            画笔,
            $"第一场战斗\n\n回合：{状态.战场.回合}\n{状态.战场.阶段}\n\n"
            + "方向键：移动光标\nEnter/鼠标：选择与确认\nEsc：取消选择\n\n"
            + "蓝色：我军\n红色：敌军\n击败最前方敌军主将即可胜利\n\n"
            + "已接入真实地图、移动、普通攻击、首战招式与恢复药。",
            字体,
            new DrawingRectangle(376, 18, 245, 150),
            DrawingColor.White,
            TextFormatFlags.Left | TextFormatFlags.Top | TextFormatFlags.WordBreak);

        if (行动菜单 is not null)
        {
            for (var i = 0; i < 行动菜单.Count; i += 1)
            {
                var 菜单框 = new DrawingRectangle(376, 174 + i * 28, 245, 24);
                using var 菜单刷 = new SolidBrush(DrawingColor.FromArgb(230, 40, 68, 98));
                画笔.FillRectangle(菜单刷, 菜单框);
                TextRenderer.DrawText(
                    画笔,
                    行动菜单[i],
                    字体,
                    菜单框,
                    DrawingColor.White,
                    TextFormatFlags.Left | TextFormatFlags.VerticalCenter);
            }
        }

        var 光标单位 = 状态.战场.单位.FirstOrDefault(
            项 => 项.在场 && 项.坐标 == 光标);
        if (光标单位 is not null)
        {
            TextRenderer.DrawText(
                画笔,
                $"人物号：{光标单位.静态人物号}\nHP：{光标单位.HP}\n"
                + $"等级：{光标单位.等级}\n阵营：{光标单位.阵营}",
                字体,
                new DrawingRectangle(376, 370, 245, 100),
                DrawingColor.LightGoldenrodYellow,
                TextFormatFlags.Left | TextFormatFlags.Top);
        }

        if (状态.战场.结果 != 战斗结果.未结束)
        {
            using var 结果字体 = new Font("SimSun", 24, FontStyle.Bold, GraphicsUnit.Point);
            var 文字 = 状态.战场.结果 == 战斗结果.胜利 ? "战斗胜利" : "战斗失败";
            TextRenderer.DrawText(
                画笔,
                文字,
                结果字体,
                new DrawingRectangle(60, 190, 240, 80),
                状态.战场.结果 == 战斗结果.胜利 ? DrawingColor.Gold : DrawingColor.OrangeRed,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
        }

        return 转为画面(位图);
    }

    private static 已解码画面 转为画面(Bitmap 位图)
    {
        var 区域 = new DrawingRectangle(0, 0, 位图.Width, 位图.Height);
        var 锁定 = 位图.LockBits(区域, ImageLockMode.ReadOnly, PixelFormat.Format32bppArgb);
        try
        {
            var 原始 = new byte[checked(Math.Abs(锁定.Stride) * 位图.Height)];
            Marshal.Copy(锁定.Scan0, 原始, 0, 原始.Length);
            var 像素 = new 像素颜色[checked(位图.Width * 位图.Height)];
            for (var y = 0; y < 位图.Height; y += 1)
            {
                var 原始Y = 锁定.Stride < 0 ? 位图.Height - 1 - y : y;
                for (var x = 0; x < 位图.Width; x += 1)
                {
                    var 来源 = 原始Y * Math.Abs(锁定.Stride) + x * 4;
                    像素[y * 位图.Width + x] = new 像素颜色(
                        原始[来源 + 2],
                        原始[来源 + 1],
                        原始[来源],
                        原始[来源 + 3]);
                }
            }

            return new 已解码画面(位图.Width, 位图.Height, 像素);
        }
        finally
        {
            位图.UnlockBits(锁定);
        }
    }
}
