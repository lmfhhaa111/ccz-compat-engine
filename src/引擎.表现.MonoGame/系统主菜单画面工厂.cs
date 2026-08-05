using System.Drawing;
using System.Drawing.Imaging;
using System.Drawing.Drawing2D;
using System.Runtime.InteropServices;
using System.Windows.Forms;
using DrawingColor = System.Drawing.Color;
using DrawingRectangle = System.Drawing.Rectangle;
using TextRenderer = 引擎.表现.MonoGame.清晰文字绘制;

namespace 引擎.表现.MonoGame;

public static class 系统主菜单画面工厂
{
    private static readonly DrawingColor 透明色 = DrawingColor.FromArgb(0, 0, 0, 0);
    private static readonly DrawingColor 面板色 = DrawingColor.FromArgb(247, 12, 18, 25);
    private static readonly DrawingColor 按钮色 = DrawingColor.FromArgb(238, 19, 29, 41);
    private static readonly DrawingColor 普通边色 = DrawingColor.FromArgb(200, 47, 58, 71);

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
        清晰文字绘制.准备画布(画笔);
        画笔.Clear(透明色);
        画笔.CompositingMode = System.Drawing.Drawing2D.CompositingMode.SourceCopy;
        画笔.FillRectangle(Brushes.Transparent, 0, 0, 位图.Width, 位图.Height);
        画笔.CompositingMode = System.Drawing.Drawing2D.CompositingMode.SourceOver;

        画实用对话框(画笔, 布局);
        using var 字体 = 建立界面字体();
        TextRenderer.DrawText(
            画笔,
            "开始与管理",
            字体,
            转换(布局.标题栏),
            DrawingColor.FromArgb(255, 235, 242, 250),
            TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine);

        for (var i = 0; i < 启动流程状态机.菜单项目.Count; i += 1)
        {
            画实用按钮(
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

    private static Font 建立界面字体()
    {
        return new Font("Microsoft YaHei UI", 10, FontStyle.Regular, GraphicsUnit.Point);
    }

    private static void 画实用对话框(Graphics 画笔, 主菜单像素布局 布局)
    {
        var 外框 = 转换(布局.对话框);
        using var 面板刷 = new SolidBrush(面板色);
        using var 边笔 = new Pen(DrawingColor.FromArgb(235, 102, 114, 128));
        画笔.FillRectangle(面板刷, 外框);
        画笔.DrawRectangle(边笔, 外框.X, 外框.Y, 外框.Width - 1, 外框.Height - 1);
        using var 分隔线 = new Pen(DrawingColor.FromArgb(210, 52, 63, 76));
        画笔.DrawLine(
            分隔线,
            布局.标题栏.X + 8,
            布局.标题栏.Bottom - 1,
            布局.标题栏.Right - 8,
            布局.标题栏.Bottom - 1);
    }

    private static void 画实用按钮(
        Graphics 画笔,
        Microsoft.Xna.Framework.Rectangle 按钮,
        string 文字,
        Font 字体,
        bool 已选中)
    {
        var 框 = 转换(按钮);
        using var 按钮刷 = new SolidBrush(已选中
            ? DrawingColor.FromArgb(248, 40, 95, 145)
            : 按钮色);
        using var 边笔 = new Pen(已选中
            ? DrawingColor.FromArgb(255, 132, 196, 244)
            : 普通边色);
        画笔.FillRectangle(按钮刷, 框);
        画笔.DrawRectangle(边笔, 框.X, 框.Y, 框.Width - 1, 框.Height - 1);
        if (已选中)
        {
            using var 强调刷 = new SolidBrush(DrawingColor.FromArgb(255, 151, 207, 250));
            画笔.FillRectangle(强调刷, 框.X, 框.Y, 4, 框.Height);
        }

        TextRenderer.DrawText(
            画笔,
            文字,
            字体,
            new DrawingRectangle(框.X + 15, 框.Y, 框.Width - 30, 框.Height),
            已选中
                ? DrawingColor.White
                : DrawingColor.FromArgb(255, 213, 224, 237),
            TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine);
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
