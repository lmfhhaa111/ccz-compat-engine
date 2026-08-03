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
    public static DrawingRectangle 取得菜单区域(战场视口布局 视口) =>
        new(视口.总画布宽 - 202, 视口.画布Y + 14, 194, 318);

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
            视口.总画布宽,
            视口.总画布高,
            PixelFormat.Format32bppArgb);
        using var 画笔 = Graphics.FromImage(位图);
        画笔.Clear(DrawingColor.Transparent);
        绘制格线和选择(画笔, 状态, 视口, 可移动格, 可选目标格);
        绘制单位血条(画笔, 状态, 视口, 资源库);
        绘制状态栏(画笔, 状态, 视口, 战斗消息);
        绘制行动菜单(画笔, 视口, 行动菜单);
        绘制光标人物资料(画笔, 状态, 视口, 资源库);
        绘制胜负(画笔, 状态, 视口);
        return 转为画面(位图);
    }

    public static int? 命中菜单(
        int 画布X,
        int 画布Y,
        int 项目数,
        战场视口布局 视口)
    {
        var 菜单区域 = 取得菜单区域(视口);
        if (项目数 <= 0 || !菜单区域.Contains(画布X, 画布Y))
        {
            return null;
        }

        var 顶部 = 菜单区域.Top + 30;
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
            var (x, y, 宽, 高) = 视口.地图格转画布矩形(格);
            using var 刷 = new SolidBrush(DrawingColor.FromArgb(76, 35, 135, 220));
            画笔.FillRectangle(刷, x + 1, y + 1, Math.Max(1, 宽 - 2), Math.Max(1, 高 - 2));
        }

        foreach (var 格 in 可选目标格 ?? [])
        {
            var (x, y, 宽, 高) = 视口.地图格转画布矩形(格);
            using var 刷 = new SolidBrush(DrawingColor.FromArgb(104, 235, 74, 55));
            画笔.FillRectangle(刷, x + 1, y + 1, Math.Max(1, 宽 - 2), Math.Max(1, 高 - 2));
        }

        using var 格线 = new Pen(DrawingColor.FromArgb(65, 255, 255, 255));
        for (var x = 0; x <= 视口.地图格宽; x += 1)
        {
            var 画布X = 视口.地图列边界转画布(x);
            画笔.DrawLine(格线, 画布X, 视口.画布Y, 画布X, 视口.画布Y + 视口.画布高);
        }

        for (var y = 0; y <= 视口.地图格高; y += 1)
        {
            var 画布Y = 视口.地图行边界转画布(y);
            画笔.DrawLine(格线, 视口.画布X, 画布Y, 视口.画布X + 视口.画布宽, 画布Y);
        }

        foreach (var 路径格 in 状态.战场.当前移动路径)
        {
            var (x, y, 宽, 高) = 视口.地图格转画布矩形(路径格);
            using var 路径刷 = new SolidBrush(DrawingColor.FromArgb(72, 80, 220, 120));
            画笔.FillRectangle(路径刷, x + 1, y + 1, Math.Max(1, 宽 - 2), Math.Max(1, 高 - 2));
        }

        if (状态.战场.当前选择记录号 is int 记录号)
        {
            var 选中 = 状态.战场.单位.FirstOrDefault(项 => 项.记录号 == 记录号 && 项.在场);
            if (选中 is not null)
            {
                var (x, y, 宽, 高) = 视口.地图格转画布矩形(选中.坐标);
                using var 选择笔 = new Pen(DrawingColor.DeepSkyBlue, 2);
                画笔.DrawRectangle(选择笔, x + 1, y + 1, Math.Max(1, 宽 - 2), Math.Max(1, 高 - 2));
            }
        }

        var (光标X, 光标Y, 光标宽, 光标高) = 视口.地图格转画布矩形(状态.界面与输入.战场光标);
        using var 光标笔 = new Pen(DrawingColor.Gold, 2);
        画笔.DrawRectangle(
            光标笔,
            光标X + 1,
            光标Y + 1,
            Math.Max(1, 光标宽 - 2),
            Math.Max(1, 光标高 - 2));
    }

    private static void 绘制单位血条(
        Graphics 画笔,
        游戏状态 状态,
        战场视口布局 视口,
        模组表现资源库 资源库)
    {
        foreach (var 单位 in 状态.战场.单位.Where(项 => 项.在场))
        {
            var (x, y, 宽, 高) = 视口.地图格转画布矩形(单位.坐标);

            var 人物 = 资源库.模组包.DATA.人物[单位.静态人物号];
            var 职业 = 资源库.模组包.DATA.职业详细[单位.职业号];
            var 最大HP = Math.Max(1, 人物.初始HP + 单位.等级 * 职业.HP成长);
            var 比例 = Math.Clamp(单位.HP / (float)Math.Max(1, 最大HP), 0, 1);
            using var 底 = new SolidBrush(DrawingColor.FromArgb(220, 20, 20, 20));
            using var 血 = new SolidBrush(战场阵营关系.属于我方(单位.阵营)
                ? DrawingColor.LimeGreen
                : DrawingColor.OrangeRed);
            var 血条X = x + 1;
            var 血条Y = y + Math.Max(1, 高 - 3);
            var 血条宽 = Math.Max(3, 宽 - 2);
            画笔.FillRectangle(底, 血条X, 血条Y, 血条宽, 3);
            画笔.FillRectangle(
                血,
                血条X + 1,
                血条Y + 1,
                (int)Math.Round(Math.Max(1, 血条宽 - 2) * 比例),
                1);
        }
    }

    private static void 绘制状态栏(
        Graphics 画笔,
        游戏状态 状态,
        战场视口布局 视口,
        string? 战斗消息)
    {
        using var 字体 = new Font("SimSun", 10, FontStyle.Bold, GraphicsUnit.Point);
        using var 背景 = new SolidBrush(DrawingColor.FromArgb(220, 5, 12, 20));
        画笔.FillRectangle(背景, 0, 40, 视口.总画布宽, 28);
        var 阵营 = 状态.战场.当前阵营 == 战场阵营.我军 ? "我方行动" : "敌方行动";
        TextRenderer.DrawText(
            画笔,
            $"第 {状态.战场.回合} 回合　{阵营}　{状态.战场.阶段}",
            字体,
            new DrawingRectangle(12, 43, 视口.总画布宽 - 24, 22),
            DrawingColor.White,
            TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis);
        if (!string.IsNullOrWhiteSpace(战斗消息))
        {
            using var 消息背景 = new SolidBrush(DrawingColor.FromArgb(225, 45, 20, 12));
            var 消息X = Math.Max(8, (视口.总画布宽 - 412) / 2);
            画笔.FillRectangle(消息背景, 消息X, 70, 412, 28);
            TextRenderer.DrawText(
                画笔,
                战斗消息,
                字体,
                new DrawingRectangle(消息X + 8, 74, 396, 20),
                DrawingColor.Gold,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis);
        }
    }

    private static void 绘制行动菜单(
        Graphics 画笔,
        战场视口布局 视口,
        IReadOnlyList<string>? 行动菜单)
    {
        if (行动菜单 is null || 行动菜单.Count == 0)
        {
            return;
        }

        using var 背景 = new SolidBrush(DrawingColor.FromArgb(238, 5, 14, 24));
        using var 边框 = new Pen(DrawingColor.FromArgb(230, 205, 225, 245), 2);
        var 菜单区域 = 取得菜单区域(视口);
        画笔.FillRectangle(背景, 菜单区域);
        画笔.DrawRectangle(边框, 菜单区域);
        using var 标题字体 = new Font("SimSun", 10, FontStyle.Bold, GraphicsUnit.Point);
        using var 项目字体 = new Font("SimSun", 9, FontStyle.Regular, GraphicsUnit.Point);
        TextRenderer.DrawText(
            画笔,
            "选择行动",
            标题字体,
            new DrawingRectangle(菜单区域.X + 12, 菜单区域.Y + 5, 170, 23),
            DrawingColor.Gold,
            TextFormatFlags.Left | TextFormatFlags.VerticalCenter);
        for (var i = 0; i < 行动菜单.Count; i += 1)
        {
            var 框 = new DrawingRectangle(
                菜单区域.X + 10,
                菜单区域.Y + 30 + i * 30,
                174,
                25);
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
        战场视口布局 视口,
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
        var 框 = new DrawingRectangle(8, 视口.总画布高 - 86, 254, 78);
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

    private static void 绘制胜负(
        Graphics 画笔,
        游戏状态 状态,
        战场视口布局 视口)
    {
        if (状态.战场.结果 == 战斗结果.未结束)
        {
            return;
        }

        using var 遮罩 = new SolidBrush(DrawingColor.FromArgb(170, 0, 0, 0));
        using var 字体 = new Font("SimSun", 28, FontStyle.Bold, GraphicsUnit.Point);
        画笔.FillRectangle(遮罩, 0, 0, 视口.总画布宽, 视口.总画布高);
        var 文字 = 状态.战场.结果 == 战斗结果.胜利 ? "战斗胜利" : "战斗失败";
        TextRenderer.DrawText(
            画笔,
            文字,
            字体,
            new DrawingRectangle(
                (视口.总画布宽 - 400) / 2,
                (视口.总画布高 - 100) / 2,
                400,
                100),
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
