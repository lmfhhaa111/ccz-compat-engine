using System.Drawing;
using System.Drawing.Imaging;
using System.Drawing.Drawing2D;
using System.Runtime.InteropServices;
using System.Windows.Forms;
using DrawingColor = System.Drawing.Color;
using DrawingRectangle = System.Drawing.Rectangle;

namespace 引擎.表现.MonoGame;

public static class 系统主菜单画面工厂
{
    private static readonly DrawingColor 透明色 = DrawingColor.FromArgb(0, 0, 0, 0);
    private static readonly DrawingColor 面板色 = DrawingColor.FromArgb(235, 250, 250, 250);
    private static readonly DrawingColor 按钮色 = DrawingColor.FromArgb(205, 255, 255, 255);
    private static readonly DrawingColor 普通边色 = DrawingColor.FromArgb(128, 128, 128);

    public static 已解码画面 建立(
        主菜单像素布局 布局,
        int 当前项目,
        string? 提示)
    {
        using var 位图 = new Bitmap(
            游戏画面规格.基准宽,
            游戏画面规格.基准高,
            PixelFormat.Format32bppArgb);
        using var 画笔 = Graphics.FromImage(位图);
        画笔.Clear(透明色);
        画笔.CompositingMode = System.Drawing.Drawing2D.CompositingMode.SourceCopy;
        画笔.FillRectangle(Brushes.Transparent, 0, 0, 位图.Width, 位图.Height);
        画笔.CompositingMode = System.Drawing.Drawing2D.CompositingMode.SourceOver;

        画经典对话框(画笔, 布局);
        using var 字体 = 建立宋体();
        TextRenderer.DrawText(
            画笔,
            "新金庸群侠传",
            字体,
            转换(布局.标题栏),
            DrawingColor.Black,
            TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine);

        for (var i = 0; i < 启动流程状态机.菜单项目.Count; i += 1)
        {
            画经典按钮(
                画笔,
                布局.按钮[i],
                启动流程状态机.菜单项目[i].文字,
                字体,
                i == 当前项目);
        }

        if (!string.IsNullOrWhiteSpace(提示))
        {
            var 提示框 = new DrawingRectangle(
                布局.对话框.X - 140,
                布局.对话框.Bottom + 8,
                布局.对话框.Width + 280,
                24);
            TextRenderer.DrawText(
                画笔,
                提示,
                字体,
                提示框,
                DrawingColor.White,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine);
        }

        return 转为画面(位图);
    }

    private static Font 建立宋体()
    {
        var 字体 = new Font("SimSun", 9, FontStyle.Regular, GraphicsUnit.Point);
        if (!string.Equals(字体.FontFamily.Name, "SimSun", StringComparison.OrdinalIgnoreCase)
            && !string.Equals(字体.FontFamily.Name, "宋体", StringComparison.OrdinalIgnoreCase))
        {
            字体.Dispose();
            throw new InvalidOperationException("当前Windows没有找到9号宋体，不能假装主菜单字体正确。");
        }

        return 字体;
    }

    private static void 画经典对话框(Graphics 画笔, 主菜单像素布局 布局)
    {
        var 外框 = 转换(布局.对话框);
        using var 路径 = 建立圆角矩形(外框, 10);
        using var 面板刷 = new SolidBrush(面板色);
        using var 边笔 = new Pen(DrawingColor.FromArgb(190, 190, 190));
        画笔.FillPath(面板刷, 路径);
        画笔.DrawPath(边笔, 路径);
    }

    private static void 画经典按钮(
        Graphics 画笔,
        Microsoft.Xna.Framework.Rectangle 按钮,
        string 文字,
        Font 字体,
        bool 已选中)
    {
        var 框 = 转换(按钮);
        using var 按钮刷 = new SolidBrush(按钮色);
        using var 普通边笔 = new Pen(普通边色);
        画笔.FillRectangle(按钮刷, 框);
        画笔.DrawRectangle(普通边笔, 框.X, 框.Y, 框.Width - 1, 框.Height - 1);
        if (已选中)
        {
            using var 选中笔 = new Pen(DrawingColor.FromArgb(60, 60, 60), 2);
            画笔.DrawRectangle(选中笔, 框.X + 1, 框.Y + 1, 框.Width - 3, 框.Height - 3);
        }

        TextRenderer.DrawText(
            画笔,
            文字,
            字体,
            框,
            DrawingColor.Black,
            TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine);
    }

    private static GraphicsPath 建立圆角矩形(DrawingRectangle 框, int 半径)
    {
        var 直径 = 半径 * 2;
        var 路径 = new GraphicsPath();
        路径.AddArc(框.Left, 框.Top, 直径, 直径, 180, 90);
        路径.AddArc(框.Right - 直径, 框.Top, 直径, 直径, 270, 90);
        路径.AddArc(框.Right - 直径, 框.Bottom - 直径, 直径, 直径, 0, 90);
        路径.AddArc(框.Left, 框.Bottom - 直径, 直径, 直径, 90, 90);
        路径.CloseFigure();
        return 路径;
    }

    private static DrawingRectangle 转换(Microsoft.Xna.Framework.Rectangle 框) =>
        new(框.X, 框.Y, 框.Width, 框.Height);

    private static 已解码画面 转为画面(Bitmap 位图)
    {
        var 区域 = new DrawingRectangle(0, 0, 位图.Width, 位图.Height);
        var 锁定 = 位图.LockBits(区域, ImageLockMode.ReadOnly, PixelFormat.Format32bppArgb);
        try
        {
            var 原始 = new byte[checked(Math.Abs(锁定.Stride) * 位图.Height)];
            Marshal.Copy(锁定.Scan0, 原始, 0, 原始.Length);
            var 像素 = new 像素颜色[checked(位图.Width * 位图.Height)];
            for (var Y = 0; Y < 位图.Height; Y += 1)
            {
                var 原始Y = 锁定.Stride < 0 ? 位图.Height - 1 - Y : Y;
                for (var X = 0; X < 位图.Width; X += 1)
                {
                    var 来源 = 原始Y * Math.Abs(锁定.Stride) + X * 4;
                    var 目标 = Y * 位图.Width + X;
                    像素[目标] = new 像素颜色(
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
