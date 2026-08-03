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
    public static readonly DrawingRectangle 菜单区域 = new(438, 54, 194, 318);

    public static 已解码画面 建立(
        游戏状态 状态,
        战场视口布局 视口,
        模组表现资源库 资源库,
        IReadOnlyList<string>? 行动菜单 = null,
        IReadOnlyList<坐标>? 可移动格 = null,
        IReadOnlyList<坐标>? 可选目标格 = null,
        string? 战斗消息 = null)
    {
        using var 位图 = new Bitmap(
            游戏画面规格.基准宽,
            游戏画面规格.基准高,
            PixelFormat.Format32bppArgb);
        using var 画笔 = Graphics.FromImage(位图);
        画笔.Clear(DrawingColor.Transparent);
        绘制格线和选择(画笔, 状态, 视口, 可移动格, 可选目标格);
        绘制单位血条(画笔, 状态, 视口, 资源库);
        绘制状态栏(画笔, 状态, 战斗消息);
        绘制行动菜单(画笔, 行动菜单);
        绘制光标人物资料(画笔, 状态, 资源库);
        绘制胜负(画笔, 状态);
        return 转为画面(位图);
    }

    public static int? 命中菜单(int 画布X, int 画布Y, int 项目数)
    {
        if (项目数 <= 0 || !菜单区域.Contains(画布X, 画布Y))
        {
            return null;
        }

        const int 顶部 = 84;
        const int 项高 = 30;
        var 位置 = (画布Y - 顶部) / 项高;
        return 画布Y >= 顶部 && 位置 >= 0 && 位置 < 项目数 ? 位置 : null;
    }

    private static void 绘制格线和选择(
        Graphics 画笔,
        游戏状态 状态,
        战场视口布局 视口,
        IReadOnlyList<坐标>? 可移动格,
        IReadOnlyList<坐标>? 可选目标格)
    {
        foreach (var 格 in 可移动格 ?? [])
        {
            var (x, y) = 视口.地图格转画布(格);
            using var 刷 = new SolidBrush(DrawingColor.FromArgb(76, 35, 135, 220));
            画笔.FillRectangle(刷, x + 2, y + 2, 44, 44);
        }

        foreach (var 格 in 可选目标格 ?? [])
        {
            var (x, y) = 视口.地图格转画布(格);
            using var 刷 = new SolidBrush(DrawingColor.FromArgb(104, 235, 74, 55));
            画笔.FillRectangle(刷, x + 2, y + 2, 44, 44);
        }

        using var 格线 = new Pen(DrawingColor.FromArgb(65, 255, 255, 255));
        var 首列 = 视口.地图像素X / 战场视口布局.格边长;
        var 末列 = (视口.地图像素X + 视口.宽) / 战场视口布局.格边长 + 1;
        var 首行 = 视口.地图像素Y / 战场视口布局.格边长;
        var 末行 = (视口.地图像素Y + 视口.高) / 战场视口布局.格边长 + 1;
        for (var x = 首列; x <= 末列; x += 1)
        {
            var 画布X = x * 战场视口布局.格边长 - 视口.地图像素X;
            画笔.DrawLine(格线, 画布X, 0, 画布X, 480);
        }

        for (var y = 首行; y <= 末行; y += 1)
        {
            var 画布Y = y * 战场视口布局.格边长 - 视口.地图像素Y;
            画笔.DrawLine(格线, 0, 画布Y, 640, 画布Y);
        }

        foreach (var 路径格 in 状态.战场.当前移动路径)
        {
            var (x, y) = 视口.地图格转画布(路径格);
            using var 路径刷 = new SolidBrush(DrawingColor.FromArgb(72, 80, 220, 120));
            画笔.FillRectangle(路径刷, x + 2, y + 2, 44, 44);
        }

        if (状态.战场.当前选择记录号 is int 记录号)
        {
            var 选中 = 状态.战场.单位.FirstOrDefault(项 => 项.记录号 == 记录号 && 项.在场);
            if (选中 is not null)
            {
                var (x, y) = 视口.地图格转画布(选中.坐标);
                using var 选择笔 = new Pen(DrawingColor.DeepSkyBlue, 3);
                画笔.DrawRectangle(选择笔, x + 2, y + 2, 43, 43);
            }
        }

        var (光标X, 光标Y) = 视口.地图格转画布(状态.界面与输入.战场光标);
        using var 光标笔 = new Pen(DrawingColor.Gold, 3);
        画笔.DrawRectangle(光标笔, 光标X + 1, 光标Y + 1, 45, 45);
    }

    private static void 绘制单位血条(
        Graphics 画笔,
        游戏状态 状态,
        战场视口布局 视口,
        模组表现资源库 资源库)
    {
        foreach (var 单位 in 状态.战场.单位.Where(项 => 项.在场))
        {
            var (x, y) = 视口.地图格转画布(单位.坐标);
            if (x <= -48 || y <= -48 || x >= 640 || y >= 480)
            {
                continue;
            }

            var 人物 = 资源库.模组包.DATA.人物[单位.静态人物号];
            var 职业 = 资源库.模组包.DATA.职业详细[单位.职业号];
            var 最大HP = Math.Max(1, 人物.初始HP + 单位.等级 * 职业.HP成长);
            var 比例 = Math.Clamp(单位.HP / (float)Math.Max(1, 最大HP), 0, 1);
            using var 底 = new SolidBrush(DrawingColor.FromArgb(220, 20, 20, 20));
            using var 血 = new SolidBrush(战场阵营关系.属于我方(单位.阵营)
                ? DrawingColor.LimeGreen
                : DrawingColor.OrangeRed);
            画笔.FillRectangle(底, x + 3, y + 43, 42, 4);
            画笔.FillRectangle(血, x + 4, y + 44, (int)Math.Round(40 * 比例), 2);
        }
    }

    private static void 绘制状态栏(Graphics 画笔, 游戏状态 状态, string? 战斗消息)
    {
        using var 字体 = new Font("SimSun", 10, FontStyle.Bold, GraphicsUnit.Point);
        using var 背景 = new SolidBrush(DrawingColor.FromArgb(220, 5, 12, 20));
        画笔.FillRectangle(背景, 0, 0, 640, 34);
        var 阵营 = 状态.战场.当前阵营 == 战场阵营.我军 ? "我方行动" : "敌方行动";
        TextRenderer.DrawText(
            画笔,
            $"第 {状态.战场.回合} 回合　{阵营}　{状态.战场.阶段}",
            字体,
            new DrawingRectangle(12, 7, 616, 22),
            DrawingColor.White,
            TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis);
        if (!string.IsNullOrWhiteSpace(战斗消息))
        {
            using var 消息背景 = new SolidBrush(DrawingColor.FromArgb(225, 45, 20, 12));
            画笔.FillRectangle(消息背景, 114, 36, 412, 28);
            TextRenderer.DrawText(
                画笔,
                战斗消息,
                字体,
                new DrawingRectangle(122, 40, 396, 20),
                DrawingColor.Gold,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis);
        }
    }

    private static void 绘制行动菜单(Graphics 画笔, IReadOnlyList<string>? 行动菜单)
    {
        if (行动菜单 is null || 行动菜单.Count == 0)
        {
            return;
        }

        using var 背景 = new SolidBrush(DrawingColor.FromArgb(238, 5, 14, 24));
        using var 边框 = new Pen(DrawingColor.FromArgb(230, 205, 225, 245), 2);
        画笔.FillRectangle(背景, 菜单区域);
        画笔.DrawRectangle(边框, 菜单区域);
        using var 标题字体 = new Font("SimSun", 10, FontStyle.Bold, GraphicsUnit.Point);
        using var 项目字体 = new Font("SimSun", 9, FontStyle.Regular, GraphicsUnit.Point);
        TextRenderer.DrawText(
            画笔,
            "选择行动",
            标题字体,
            new DrawingRectangle(450, 59, 170, 23),
            DrawingColor.Gold,
            TextFormatFlags.Left | TextFormatFlags.VerticalCenter);
        for (var i = 0; i < 行动菜单.Count; i += 1)
        {
            var 框 = new DrawingRectangle(448, 84 + i * 30, 174, 25);
            using var 菜单刷 = new SolidBrush(DrawingColor.FromArgb(235, 35, 67, 95));
            画笔.FillRectangle(菜单刷, 框);
            TextRenderer.DrawText(
                画笔,
                行动菜单[i],
                项目字体,
                框,
                DrawingColor.White,
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis);
        }
    }

    private static void 绘制光标人物资料(
        Graphics 画笔,
        游戏状态 状态,
        模组表现资源库 资源库)
    {
        var 单位 = 状态.战场.单位.FirstOrDefault(
            项 => 项.在场 && 项.坐标 == 状态.界面与输入.战场光标);
        if (单位 is null)
        {
            return;
        }

        using var 背景 = new SolidBrush(DrawingColor.FromArgb(225, 5, 12, 20));
        using var 字体 = new Font("SimSun", 9, FontStyle.Regular, GraphicsUnit.Point);
        var 框 = new DrawingRectangle(8, 394, 254, 78);
        画笔.FillRectangle(背景, 框);
        TextRenderer.DrawText(
            画笔,
            $"{状态.队伍与人物.人物[单位.静态人物号].姓名}　等级 {单位.等级}\n"
            + $"HP {单位.HP}/{取得HP上限(单位, 资源库)}　MP {单位.MP}　SP {单位.SP}\n"
            + $"{单位.阵营}　{(单位.可以行动 ? "可以行动" : "已经行动")}",
            字体,
            框,
            DrawingColor.White,
            TextFormatFlags.Left | TextFormatFlags.Top);
    }

    private static void 绘制胜负(Graphics 画笔, 游戏状态 状态)
    {
        if (状态.战场.结果 == 战斗结果.未结束)
        {
            return;
        }

        using var 遮罩 = new SolidBrush(DrawingColor.FromArgb(170, 0, 0, 0));
        using var 字体 = new Font("SimSun", 28, FontStyle.Bold, GraphicsUnit.Point);
        画笔.FillRectangle(遮罩, 0, 0, 640, 480);
        var 文字 = 状态.战场.结果 == 战斗结果.胜利 ? "战斗胜利" : "战斗失败";
        TextRenderer.DrawText(
            画笔,
            文字,
            字体,
            new DrawingRectangle(120, 180, 400, 100),
            状态.战场.结果 == 战斗结果.胜利 ? DrawingColor.Gold : DrawingColor.OrangeRed,
            TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
    }

    private static int 取得HP上限(战场单位状态 单位, 模组表现资源库 资源库)
    {
        var 人物 = 资源库.模组包.DATA.人物[单位.静态人物号];
        var 职业 = 资源库.模组包.DATA.职业详细[单位.职业号];
        return Math.Max(1, 人物.初始HP + 单位.等级 * 职业.HP成长);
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
