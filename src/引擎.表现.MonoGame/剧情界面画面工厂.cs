using System.Drawing;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;
using System.Windows.Forms;
using 引擎.剧本;
using DrawingColor = System.Drawing.Color;
using DrawingRectangle = System.Drawing.Rectangle;
using TextRenderer = 引擎.表现.MonoGame.清晰文字绘制;

namespace 引擎.表现.MonoGame;

public static class 剧情界面画面工厂
{
    public static 已解码画面 建立(
        剧本等待请求? 等待,
        int 当前选择,
        string 姓名输入,
        string? 提示,
        int 当前文字页 = 0,
        bool 剧情快进已激活 = false)
    {
        using var 位图 = new Bitmap(
            游戏画面规格.基准宽,
            游戏画面规格.基准高,
            PixelFormat.Format32bppArgb);
        using var 画笔 = Graphics.FromImage(位图);
        清晰文字绘制.准备画布(画笔);
        画笔.Clear(DrawingColor.Transparent);
        using var 字体 = new Font("Microsoft YaHei UI", 12, FontStyle.Regular, GraphicsUnit.Point);
        using var 小字体 = new Font("Microsoft YaHei UI", 9, FontStyle.Regular, GraphicsUnit.Point);
        if (等待 is not null)
        {
            switch (等待.类型)
            {
                case 核心.状态.剧本等待类型.文字:
                    var 页 = 剧情文字分页器.拆分(等待.文字 ?? "");
                    var 当前页 = Math.Clamp(
                        当前文字页,
                        0,
                        Math.Max(0, 页.Count - 1));
                    if (等待.用途 is "获得物品" or "战利品")
                    {
                        // 战后结算最多有三件战利品，原版在同一个结算面板里一次显示。
                        // 这里不能套用普通对话的五行分页，否则第三件物品会被拆到下一页。
                        画奖励框(
                            画笔,
                            字体,
                            等待.文字 ?? string.Empty,
                            等待.用途 == "战利品",
                            剧情快进已激活);
                    }
                    else
                    {
                        画文字框(
                            画笔,
                            字体,
                            清理说话人标记(页[当前页]),
                            当前页,
                            页.Count,
                            剧情快进已激活);
                    }
                    break;
                case 核心.状态.剧本等待类型.选择:
                    画选择框(画笔, 字体, 等待.选项, 当前选择);
                    break;
                case 核心.状态.剧本等待类型.姓名输入:
                    画姓名框(画笔, 字体, 姓名输入);
                    break;
            }
        }

        if (!string.IsNullOrWhiteSpace(提示))
        {
            TextRenderer.DrawText(
                画笔,
                提示,
                小字体,
                new DrawingRectangle(8, 6, 624, 24),
                DrawingColor.White,
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine);
        }

        return 转为画面(位图);
    }

    private static void 画文字框(
        Graphics 画笔,
        Font 字体,
        string 文字,
        int 当前页,
        int 总页数,
        bool 快进已激活)
    {
        const int 框底 = 462;
        const int 文字宽 = 568;
        var 文字尺寸 = TextRenderer.MeasureText(
            画笔,
            文字,
            字体,
            new Size(文字宽, int.MaxValue),
            TextFormatFlags.Left
            | TextFormatFlags.Top
            | TextFormatFlags.WordBreak
            | TextFormatFlags.NoPrefix);
        var 框高 = Math.Clamp(文字尺寸.Height + 58, 136, 240);
        var 框 = new DrawingRectangle(18, 框底 - 框高, 604, 框高);
        画面板(画笔, 框);
        TextRenderer.DrawText(
            画笔,
            文字,
            字体,
            new DrawingRectangle(框.X + 18, 框.Y + 14, 文字宽, 框.Height - 52),
            DrawingColor.White,
            TextFormatFlags.Left
            | TextFormatFlags.Top
            | TextFormatFlags.WordBreak
            | TextFormatFlags.NoPrefix);
        using var 页脚字体 = new Font("Microsoft YaHei UI", 9, FontStyle.Regular, GraphicsUnit.Point);
        if (总页数 > 1)
        {
            TextRenderer.DrawText(
                画笔,
                $"{当前页 + 1}/{总页数}",
                页脚字体,
                new DrawingRectangle(框.X + 18, 框.Bottom - 23, 70, 18),
                DrawingColor.LightGray,
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter);
        }

        TextRenderer.DrawText(
            画笔,
            快进已激活
                ? "▶▶ 正在快速跳过"
                : 当前页 + 1 < 总页数
                    ? "Enter/点击翻页  ·  长按Enter快进"
                    : "Enter/点击继续  ·  长按Enter快进",
            页脚字体,
            new DrawingRectangle(框.Right - 255, 框.Bottom - 23, 240, 18),
            快进已激活 ? DrawingColor.FromArgb(255, 116, 232, 174) : DrawingColor.LightGray,
            TextFormatFlags.Right | TextFormatFlags.VerticalCenter);
    }

    private static void 画选择框(
        Graphics 画笔,
        Font 字体,
        IReadOnlyList<string> 选项,
        int 当前选择)
    {
        var 高 = Math.Max(120, 42 + 34 * 选项.Count);
        var 框 = new DrawingRectangle(150, (480 - 高) / 2, 340, 高);
        画面板(画笔, 框);
        for (var i = 0; i < 选项.Count; i += 1)
        {
            var 项框 = new DrawingRectangle(框.X + 18, 框.Y + 20 + i * 34, 框.Width - 36, 28);
            if (i == 当前选择)
            {
                using var 选择刷 = new SolidBrush(DrawingColor.FromArgb(150, 70, 110, 160));
                画笔.FillRectangle(选择刷, 项框);
            }

            TextRenderer.DrawText(
                画笔,
                $"{(i == 当前选择 ? "▶" : " ")} {选项[i]}",
                字体,
                项框,
                DrawingColor.White,
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine);
        }
    }

    private static void 画奖励框(
        Graphics 画笔,
        Font 字体,
        string 文字,
        bool 是战利品,
        bool 快进已激活)
    {
        var 框 = 是战利品
            ? new DrawingRectangle(155, 105, 330, 270)
            : new DrawingRectangle(160, 185, 320, 110);
        using var 全屏遮罩 = new SolidBrush(DrawingColor.FromArgb(105, 0, 0, 0));
        画笔.FillRectangle(全屏遮罩, 0, 0, 游戏画面规格.基准宽, 游戏画面规格.基准高);
        画面板(画笔, 框);
        TextRenderer.DrawText(
            画笔,
            文字,
            字体,
            new DrawingRectangle(框.X + 24, 框.Y + 18, 框.Width - 48, 框.Height - 58),
            DrawingColor.White,
            TextFormatFlags.Left
            | TextFormatFlags.Top
            | TextFormatFlags.WordBreak
            | TextFormatFlags.NoPrefix);
        using var 提示字体 = new Font("Microsoft YaHei UI", 9, FontStyle.Regular, GraphicsUnit.Point);
        TextRenderer.DrawText(
            画笔,
            快进已激活
                ? "▶▶ 正在快速跳过"
                : "Enter/点击继续  ·  长按Enter快进",
            提示字体,
            new DrawingRectangle(框.X + 20, 框.Bottom - 31, 框.Width - 40, 20),
            快进已激活 ? DrawingColor.FromArgb(255, 116, 232, 174) : DrawingColor.LightGray,
            TextFormatFlags.Right | TextFormatFlags.VerticalCenter);
    }

    private static void 画姓名框(Graphics 画笔, Font 字体, string 姓名)
    {
        var 框 = new DrawingRectangle(130, 175, 380, 130);
        画面板(画笔, 框);
        TextRenderer.DrawText(
            画笔,
            "请输入主角姓名：",
            字体,
            new DrawingRectangle(框.X + 22, 框.Y + 18, 框.Width - 44, 28),
            DrawingColor.White,
            TextFormatFlags.Left | TextFormatFlags.VerticalCenter);
        TextRenderer.DrawText(
            画笔,
            $"{姓名}_",
            字体,
            new DrawingRectangle(框.X + 22, 框.Y + 57, 框.Width - 44, 36),
            DrawingColor.Gold,
            TextFormatFlags.Left | TextFormatFlags.VerticalCenter);
    }

    private static void 画面板(Graphics 画笔, DrawingRectangle 框)
    {
        using var 背景 = new SolidBrush(DrawingColor.FromArgb(225, 8, 16, 28));
        using var 边框 = new Pen(DrawingColor.FromArgb(225, 210, 210, 225), 2);
        画笔.FillRectangle(背景, 框);
        画笔.DrawRectangle(边框, 框.X, 框.Y, 框.Width - 1, 框.Height - 1);
    }

    private static string 清理说话人标记(string 文字)
    {
        var 结果 = 文字.Replace("\r", "", StringComparison.Ordinal);
        if (!结果.StartsWith('&'))
        {
            return 结果;
        }

        var 换行 = 结果.IndexOf('\n');
        return 换行 < 0
            ? 结果[1..]
            : $"{结果[1..换行]}：\n{结果[(换行 + 1)..]}";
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
