using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.Windows.Forms;
using DrawingColor = System.Drawing.Color;
using DrawingRectangle = System.Drawing.Rectangle;
using DrawingSize = System.Drawing.Size;

namespace 引擎.表现.MonoGame;

/// <summary>
/// 专门把界面文字画进游戏画布。
/// 不使用ClearType彩色子像素，避免640画布放大后出现红蓝彩边。
/// </summary>
public static class 清晰文字绘制
{
    public static void 准备画布(Graphics 画笔)
    {
        画笔.SmoothingMode = SmoothingMode.AntiAlias;
        画笔.PixelOffsetMode = PixelOffsetMode.HighQuality;
        画笔.CompositingQuality = CompositingQuality.HighQuality;
        画笔.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;
    }

    public static void DrawText(
        Graphics 画笔,
        string? 文字,
        Font 字体,
        DrawingRectangle 区域,
        DrawingColor 颜色,
        TextFormatFlags 标志 = TextFormatFlags.Left)
    {
        using var 字刷 = new SolidBrush(颜色);
        using var 格式 = 建立格式(标志);
        画笔.DrawString(文字 ?? string.Empty, 字体, 字刷, 区域, 格式);
    }

    public static DrawingSize MeasureText(
        Graphics 画笔,
        string? 文字,
        Font 字体,
        DrawingSize 建议大小,
        TextFormatFlags 标志 = TextFormatFlags.Left)
    {
        using var 格式 = 建立格式(标志);
        var 尺寸 = 画笔.MeasureString(
            文字 ?? string.Empty,
            字体,
            new SizeF(Math.Max(1, 建议大小.Width), Math.Max(1, 建议大小.Height)),
            格式);
        return new DrawingSize((int)Math.Ceiling(尺寸.Width), (int)Math.Ceiling(尺寸.Height));
    }

    private static StringFormat 建立格式(TextFormatFlags 标志)
    {
        var 格式 = (StringFormat)StringFormat.GenericTypographic.Clone();
        格式.Alignment = 标志.HasFlag(TextFormatFlags.HorizontalCenter)
            ? StringAlignment.Center
            : 标志.HasFlag(TextFormatFlags.Right) ? StringAlignment.Far : StringAlignment.Near;
        格式.LineAlignment = 标志.HasFlag(TextFormatFlags.VerticalCenter)
            ? StringAlignment.Center
            : StringAlignment.Near;
        格式.Trimming = 标志.HasFlag(TextFormatFlags.EndEllipsis)
            ? StringTrimming.EllipsisCharacter
            : StringTrimming.None;
        if (标志.HasFlag(TextFormatFlags.SingleLine) || !标志.HasFlag(TextFormatFlags.WordBreak))
        {
            格式.FormatFlags |= StringFormatFlags.NoWrap;
        }

        return 格式;
    }
}
