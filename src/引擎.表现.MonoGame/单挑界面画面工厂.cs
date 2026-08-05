using System.Drawing;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;
using System.Windows.Forms;
using 引擎.核心.状态;
using DrawingColor = System.Drawing.Color;
using DrawingRectangle = System.Drawing.Rectangle;
using TextRenderer = 引擎.表现.MonoGame.清晰文字绘制;

namespace 引擎.表现.MonoGame;

public static class 单挑界面画面工厂
{
    private const int 选项左 = 104;
    private const int 选项上 = 365;
    private const int 选项宽 = 104;
    private const int 选项高 = 38;
    private const int 选项间隔 = 8;

    private static readonly string[] 招式名称 = ["攻击", "突击", "防御", "回避"];

    public static 已解码画面 建立(
        游戏状态 状态,
        string 我方姓名,
        string 敌方姓名,
        int 当前选择,
        string? 剧本文字)
    {
        using var 位图 = new Bitmap(640, 480, PixelFormat.Format32bppArgb);
        using var 画笔 = Graphics.FromImage(位图);
        清晰文字绘制.准备画布(画笔);
        画笔.Clear(DrawingColor.Transparent);
        using var 全屏暗色 = new SolidBrush(DrawingColor.FromArgb(92, 0, 0, 0));
        using var 顶栏 = new SolidBrush(DrawingColor.FromArgb(235, 8, 13, 22));
        using var 底栏 = new SolidBrush(DrawingColor.FromArgb(240, 8, 13, 22));
        using var 边框 = new Pen(DrawingColor.FromArgb(230, 220, 230, 238), 2);
        画笔.FillRectangle(全屏暗色, 0, 0, 640, 480);
        画笔.FillRectangle(顶栏, 0, 0, 640, 92);
        画笔.FillRectangle(底栏, 0, 330, 640, 150);
        画笔.DrawLine(边框, 0, 92, 640, 92);
        画笔.DrawLine(边框, 0, 330, 640, 330);

        using var 名称字体 = new Font("Microsoft YaHei UI", 14, FontStyle.Bold, GraphicsUnit.Point);
        using var 普通字体 = new Font("Microsoft YaHei UI", 10, FontStyle.Regular, GraphicsUnit.Point);
        TextRenderer.DrawText(画笔, 我方姓名, 名称字体, new DrawingRectangle(28, 12, 220, 28), DrawingColor.DeepSkyBlue);
        TextRenderer.DrawText(画笔, 敌方姓名, 名称字体, new DrawingRectangle(392, 12, 220, 28), DrawingColor.OrangeRed, TextFormatFlags.Right);
        绘制点数(画笔, 28, 49, 状态.单挑.我方HP, 10, DrawingColor.LimeGreen, "体力");
        绘制点数(画笔, 392, 49, 状态.单挑.敌方HP, 10, DrawingColor.OrangeRed, "体力");
        绘制点数(画笔, 28, 70, 状态.单挑.我方内力, 5, DrawingColor.DodgerBlue, "内力");
        绘制点数(画笔, 392, 70, 状态.单挑.敌方内力, 5, DrawingColor.MediumPurple, "内力");

        var 结果文字 = 状态.单挑.结果码 switch
        {
            0 => "单挑失败",
            1 => "单挑胜利",
            2 => "单挑平手",
            _ => $"第 {状态.单挑.当前回合} 回合",
        };
        TextRenderer.DrawText(
            画笔,
            结果文字,
            名称字体,
            new DrawingRectangle(245, 28, 150, 36),
            状态.单挑.结果码 is null ? DrawingColor.Gold : DrawingColor.White,
            TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);

        var 回合说明 = 状态.单挑.上次我方选择 is int 我方
            && 状态.单挑.上次敌方选择 is int 敌方
                ? $"上一回合：{我方姓名}使用{招式名称[我方]}，{敌方姓名}使用{招式名称[敌方]}"
                : 剧本文字;
        if (!string.IsNullOrWhiteSpace(回合说明))
        {
            TextRenderer.DrawText(
                画笔,
                回合说明,
                普通字体,
                new DrawingRectangle(24, 338, 592, 24),
                DrawingColor.White,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis);
        }

        if (状态.单挑.结果码 is null && 状态.单挑.阶段 == "等待玩家选择")
        {
            for (var i = 0; i < 招式名称.Length; i += 1)
            {
                var 框 = 选项矩形(i);
                using var 刷 = new SolidBrush(i == 当前选择
                    ? DrawingColor.FromArgb(245, 160, 92, 22)
                    : DrawingColor.FromArgb(235, 38, 66, 92));
                画笔.FillRectangle(刷, 框);
                画笔.DrawRectangle(边框, 框);
                var 后缀 = i == 1 ? " -3内力" : "";
                TextRenderer.DrawText(
                    画笔,
                    招式名称[i] + 后缀,
                    普通字体,
                    框,
                    DrawingColor.White,
                    TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
            }
        }
        else
        {
            TextRenderer.DrawText(
                画笔,
                "Enter / 鼠标左键继续",
                普通字体,
                new DrawingRectangle(200, 395, 240, 36),
                DrawingColor.Gold,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
        }

        return 转为画面(位图);
    }

    public static int? 命中选项(int 画布X, int 画布Y)
    {
        for (var i = 0; i < 4; i += 1)
        {
            if (选项矩形(i).Contains(画布X, 画布Y))
            {
                return i;
            }
        }

        return null;
    }

    private static DrawingRectangle 选项矩形(int 位置) =>
        new(选项左 + 位置 * (选项宽 + 选项间隔), 选项上, 选项宽, 选项高);

    private static void 绘制点数(
        Graphics 画笔,
        int x,
        int y,
        int 当前,
        int 最大,
        DrawingColor 颜色,
        string 名称)
    {
        using var 字体 = new Font("Microsoft YaHei UI", 8, FontStyle.Regular, GraphicsUnit.Point);
        using var 底 = new SolidBrush(DrawingColor.FromArgb(230, 40, 40, 40));
        using var 值刷 = new SolidBrush(颜色);
        TextRenderer.DrawText(画笔, $"{名称} {当前}", 字体, new DrawingRectangle(x, y - 3, 62, 18), DrawingColor.White);
        画笔.FillRectangle(底, x + 62, y, 150, 10);
        画笔.FillRectangle(值刷, x + 63, y + 1, (int)Math.Round(148 * Math.Clamp(当前 / (double)最大, 0, 1)), 8);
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
                        原始[来源 + 2], 原始[来源 + 1], 原始[来源], 原始[来源 + 3]);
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
