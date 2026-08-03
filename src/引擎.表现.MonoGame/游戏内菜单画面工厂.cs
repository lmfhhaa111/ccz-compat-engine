using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Globalization;
using System.Runtime.InteropServices;
using System.Windows.Forms;
using 引擎.核心.存档;
using 引擎.核心.状态;
using 引擎.数据.当前版本;
using DrawingColor = System.Drawing.Color;
using DrawingRectangle = System.Drawing.Rectangle;

namespace 引擎.表现.MonoGame;

public static class 游戏内菜单画面工厂
{
    private static readonly DrawingColor 面板色 = DrawingColor.FromArgb(245, 232, 232, 224);
    private static readonly DrawingColor 深色面板 = DrawingColor.FromArgb(245, 10, 18, 30);
    private static readonly DrawingColor 存档背景色 = DrawingColor.FromArgb(250, 9, 15, 27);
    private static readonly DrawingColor 存档卡片色 = DrawingColor.FromArgb(255, 20, 30, 47);
    private static readonly DrawingColor 存档次级色 = DrawingColor.FromArgb(255, 143, 158, 180);
    private static readonly DrawingColor 存档强调色 = DrawingColor.FromArgb(255, 219, 172, 75);

    public static 已解码画面 建立(
        游戏状态? 状态,
        DATA字段表? 数据,
        IReadOnlyList<DATA基础物品>? 全物品,
        已解码画面 工具栏,
        bool 显示工具栏,
        bool 功能按钮可用,
        游戏内菜单状态 菜单)
    {
        using var 位图 = new Bitmap(游戏画面规格.基准宽, 游戏画面规格.基准高, PixelFormat.Format32bppArgb);
        using var 画笔 = Graphics.FromImage(位图);
        画笔.Clear(DrawingColor.Transparent);
        if (显示工具栏)
        {
            画工具栏(画笔, 状态, 工具栏, 功能按钮可用);
        }
        if (菜单.已打开)
        {
            画页面(画笔, 状态, 数据, 全物品, 菜单);
        }

        return 转为画面(位图);
    }

    private static void 画工具栏(
        Graphics 画笔,
        游戏状态? 状态,
        已解码画面 工具栏,
        bool 功能按钮可用)
    {
        using var 工具栏位图 = 转为位图(工具栏);
        using var 背景 = new SolidBrush(DrawingColor.FromArgb(240, 240, 240));
        using var 暗边 = new Pen(DrawingColor.FromArgb(120, 120, 120));
        using var 亮边 = new Pen(DrawingColor.White);
        画笔.FillRectangle(背景, 0, 0, 640, 40);
        画笔.DrawLine(暗边, 0, 38, 639, 38);
        画笔.DrawLine(亮边, 0, 39, 639, 39);

        for (var i = 0; i < 游戏内菜单状态.工具栏按钮.Count; i += 1)
        {
            var 框 = 转换(游戏内菜单状态.工具栏按钮[i]);
            画笔.DrawLine(亮边, 框.Left, 框.Bottom - 1, 框.Left, 框.Top);
            画笔.DrawLine(亮边, 框.Left, 框.Top, 框.Right - 1, 框.Top);
            画笔.DrawLine(暗边, 框.Right - 1, 框.Top, 框.Right - 1, 框.Bottom - 1);
            画笔.DrawLine(暗边, 框.Right - 1, 框.Bottom - 1, 框.Left, 框.Bottom - 1);
            var 启用 = i == 0 || 功能按钮可用;
            if (启用)
            {
                画笔.DrawImage(工具栏位图, new DrawingRectangle(框.X + 2, 框.Y + 1, 24, 28), i * 24, 0, 24, 28, GraphicsUnit.Pixel);
            }
            else
            {
                using var 灰图 = 灰度图标(工具栏位图, i);
                画笔.DrawImageUnscaled(灰图, 框.X + 2, 框.Y + 1);
            }
        }

        using var 字体 = 新字体(9);
        var 人物 = 状态?.队伍与人物.当前队伍人物号
            .Select(号 => 状态.队伍与人物.人物[号])
            .FirstOrDefault();
        画状态框(画笔, new DrawingRectangle(248, 5, 150, 13), 人物 is null ? "" : $"{人物.姓名}  Lv.{人物.等级}", 字体);
        画状态框(画笔, new DrawingRectangle(414, 5, 218, 13), 状态?.R剧情场景.场所名 ?? "", 字体);
        if (状态 is not null)
        {
            var 值 = Math.Clamp(状态.全局剧情.红蓝条, -100, 100);
            画笔.FillRectangle(Brushes.Black, 322, 24, 182, 10);
            画笔.FillRectangle(Brushes.RoyalBlue, 413, 26, 89, 6);
            画笔.FillRectangle(Brushes.OrangeRed, 324, 26, 89, 6);
            var 位置 = 413 + 值 * 89 / 100;
            using var 标记 = new Pen(DrawingColor.Gold, 2);
            画笔.DrawLine(标记, 位置, 23, 位置, 35);
            TextRenderer.DrawText(画笔, "邪", 字体, new DrawingRectangle(306, 21, 16, 15), DrawingColor.Red, TextFormatFlags.HorizontalCenter);
            TextRenderer.DrawText(画笔, "正", 字体, new DrawingRectangle(505, 21, 16, 15), DrawingColor.Blue, TextFormatFlags.HorizontalCenter);
        }
    }

    private static void 画页面(
        Graphics 画笔,
        游戏状态? 状态,
        DATA字段表? 数据,
        IReadOnlyList<DATA基础物品>? 全物品,
        游戏内菜单状态 菜单)
    {
        using var 遮罩 = new SolidBrush(DrawingColor.FromArgb(120, 0, 0, 0));
        画笔.FillRectangle(遮罩, 0, 40, 640, 440);
        if (菜单.当前页 is 游戏内菜单页.保存进度 or 游戏内菜单页.读取进度)
        {
            画现代存档页(画笔, 状态, 菜单);
            return;
        }

        var 框 = new DrawingRectangle(54, 64, 532, 378);
        using var 面板刷 = new SolidBrush(面板色);
        using var 边框 = new Pen(DrawingColor.FromArgb(70, 70, 70), 2);
        画笔.FillRectangle(面板刷, 框);
        画笔.DrawRectangle(边框, 框);
        using var 标题字体 = 新字体(12, FontStyle.Bold);
        using var 正文字体 = 新字体(10);
        TextRenderer.DrawText(画笔, 页标题(菜单.当前页), 标题字体, new DrawingRectangle(72, 76, 490, 28), DrawingColor.Black);
        画笔.DrawLine(Pens.Gray, 70, 105, 570, 105);

        switch (菜单.当前页)
        {
            case 游戏内菜单页.系统设置:
                画设置页(画笔, 状态, 菜单, 正文字体);
                break;
            case 游戏内菜单页.部队装备:
                画部队页(画笔, 状态, 全物品, 菜单, 正文字体);
                break;
            case 游戏内菜单页.背包物品:
                画背包页(画笔, 状态, 全物品, 菜单, 正文字体);
                break;
            case 游戏内菜单页.人物情报:
                画人物情报(画笔, 状态, 数据, 菜单, 正文字体);
                break;
            case 游戏内菜单页.宝物图鉴:
                画宝物图鉴(画笔, 状态, 全物品, 菜单, 正文字体);
                break;
            case 游戏内菜单页.退出确认:
                TextRenderer.DrawText(画笔, "要返回标题画面吗？\n\n没有保存的进度会丢失。", 正文字体, new DrawingRectangle(120, 160, 400, 100), DrawingColor.Black);
                画底部按钮(画笔, "确认返回", null, "取消", 正文字体);
                break;
        }

        if (!string.IsNullOrWhiteSpace(菜单.提示))
        {
            TextRenderer.DrawText(画笔, 菜单.提示, 正文字体, new DrawingRectangle(76, 396, 480, 24), DrawingColor.DarkRed, TextFormatFlags.EndEllipsis);
        }
    }

    private static void 画现代存档页(Graphics 画笔, 游戏状态? 状态, 游戏内菜单状态 菜单)
    {
        var 是保存 = 菜单.当前页 == 游戏内菜单页.保存进度;
        画笔.SmoothingMode = SmoothingMode.AntiAlias;
        画圆角面板(画笔, new DrawingRectangle(20, 54, 600, 390), 12, 存档背景色, DrawingColor.FromArgb(255, 48, 64, 87));
        using var 标题字体 = 新现代字体(16, FontStyle.Bold);
        using var 正文字体 = 新现代字体(9.5f);
        using var 小字体 = 新现代字体(8.5f);
        using var 加粗小字体 = 新现代字体(9, FontStyle.Bold);

        TextRenderer.DrawText(
            画笔,
            是保存 ? "保存游戏" : "读取游戏",
            标题字体,
            new DrawingRectangle(36, 66, 200, 28),
            DrawingColor.White,
            TextFormatFlags.VerticalCenter);
        var 总大小 = 菜单.存档.Sum(项 => 项.文件字节数);
        var 可读数量 = 菜单.存档.Count(项 => 项.可以读取);
        var 损坏数量 = 菜单.存档.Count - 可读数量;
        var 摘要 = $"{菜单.存档.Count} 个存档 · {格式化大小(总大小)}" + (损坏数量 > 0 ? $" · {损坏数量} 个需处理" : " · 全部可用");
        TextRenderer.DrawText(画笔, 摘要, 小字体, new DrawingRectangle(36, 94, 430, 17), 存档次级色, TextFormatFlags.VerticalCenter);
        画胶囊(画笔, new DrawingRectangle(520, 69, 82, 24), 是保存 ? "新建存档" : "安全读档", 是保存 ? 存档强调色 : DrawingColor.FromArgb(255, 77, 188, 139), 小字体);

        TextRenderer.DrawText(画笔, "存档记录", 加粗小字体, new DrawingRectangle(34, 113, 180, 18), DrawingColor.FromArgb(255, 218, 225, 236));
        var 当前起点 = 菜单.存档.Count == 0 ? 0 : Math.Clamp(菜单.滚动位置, 0, 菜单.存档.Count - 1) + 1;
        var 当前终点 = Math.Min(菜单.存档.Count, 当前起点 + 游戏内菜单状态.存档可见行数 - 1);
        var 列表位置 = 菜单.存档.Count == 0 ? "暂无记录" : $"{当前起点}-{当前终点} / {菜单.存档.Count} · 最近优先";
        TextRenderer.DrawText(画笔, 列表位置, 小字体, new DrawingRectangle(205, 113, 169, 18), 存档次级色, TextFormatFlags.Right);
        画圆角面板(画笔, new DrawingRectangle(386, 113, 220, 259), 8, DrawingColor.FromArgb(255, 14, 23, 38), DrawingColor.FromArgb(255, 38, 53, 74));
        TextRenderer.DrawText(画笔, "存档详情", 加粗小字体, new DrawingRectangle(400, 126, 150, 20), DrawingColor.White, TextFormatFlags.VerticalCenter);

        if (菜单.存档.Count == 0)
        {
            画圆角面板(画笔, 转换(游戏内菜单状态.存档列表区域), 8, DrawingColor.FromArgb(255, 14, 23, 38), DrawingColor.FromArgb(255, 38, 53, 74));
            TextRenderer.DrawText(画笔, "还没有存档", 加粗小字体, new DrawingRectangle(54, 203, 300, 24), DrawingColor.White, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
            TextRenderer.DrawText(画笔, 是保存 ? "在下方输入名称，建立第一份进度。" : "请先在游戏中保存一次进度。", 小字体, new DrawingRectangle(54, 231, 300, 36), 存档次级色, TextFormatFlags.HorizontalCenter | TextFormatFlags.WordBreak);
            画空详情(画笔, 状态, 是保存, 正文字体, 小字体);
        }
        else
        {
            var 起始 = Math.Clamp(菜单.滚动位置, 0, Math.Max(0, 菜单.存档.Count - 1));
            for (var 行 = 0; 行 < 游戏内菜单状态.存档可见行数 && 起始 + 行 < 菜单.存档.Count; 行 += 1)
            {
                var 索引 = 起始 + 行;
                画存档卡片(画笔, 菜单.存档[索引], 索引 == 菜单.选择位置, 行, 正文字体, 小字体);
            }
            画存档详情(画笔, 菜单.存档[Math.Clamp(菜单.选择位置, 0, 菜单.存档.Count - 1)], 正文字体, 小字体);
        }

        if (是保存)
        {
            TextRenderer.DrawText(画笔, "存档名称", 小字体, new DrawingRectangle(34, 375, 78, 17), 存档次级色);
            画圆角面板(画笔, new DrawingRectangle(34, 394, 340, 34), 6, DrawingColor.FromArgb(255, 20, 30, 47), DrawingColor.FromArgb(255, 65, 82, 108));
            var 输入文字 = string.IsNullOrEmpty(菜单.存档名称) ? "输入名称（留空则自动命名）" : 菜单.存档名称 + "│";
            TextRenderer.DrawText(画笔, 输入文字, 正文字体, new DrawingRectangle(46, 396, 316, 30), string.IsNullOrEmpty(菜单.存档名称) ? 存档次级色 : DrawingColor.White, TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis);
        }
        else
        {
            TextRenderer.DrawText(画笔, "双击记录可直接读取 · ↑↓ 选择", 小字体, new DrawingRectangle(34, 398, 340, 28), 存档次级色, TextFormatFlags.VerticalCenter);
        }

        画现代按钮(画笔, 转换(游戏内菜单状态.存档主要按钮), 是保存 ? "保存" : "读取", 存档强调色, DrawingColor.FromArgb(255, 31, 24, 11), 加粗小字体);
        画现代按钮(画笔, 转换(游戏内菜单状态.存档删除按钮), "删除", DrawingColor.FromArgb(255, 58, 31, 38), DrawingColor.FromArgb(255, 255, 175, 185), 小字体);
        画现代按钮(画笔, 转换(游戏内菜单状态.存档返回按钮), "返回", DrawingColor.FromArgb(255, 35, 47, 65), DrawingColor.White, 小字体);
        if (菜单.确认删除)
        {
            using var 警告刷 = new SolidBrush(DrawingColor.FromArgb(245, 77, 25, 35));
            画笔.FillRectangle(警告刷, 20, 350, 600, 32);
            TextRenderer.DrawText(画笔, "再次点击“删除”或按 Delete 确认；Esc 取消。", 小字体, new DrawingRectangle(34, 353, 572, 26), DrawingColor.FromArgb(255, 255, 220, 224), TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
        }
        else if (!string.IsNullOrWhiteSpace(菜单.提示))
        {
            var 成功 = 菜单.提示.StartsWith("保存成功", StringComparison.Ordinal) || 菜单.提示.StartsWith("存档已经", StringComparison.Ordinal);
            var 颜色 = 成功 ? DrawingColor.FromArgb(255, 112, 224, 170) : DrawingColor.FromArgb(255, 255, 194, 110);
            TextRenderer.DrawText(画笔, 菜单.提示, 小字体, new DrawingRectangle(386, 372, 220, 18), 颜色, TextFormatFlags.EndEllipsis | TextFormatFlags.Right);
        }
    }

    private static void 画存档卡片(Graphics 画笔, 存档目录项 项, bool 选中, int 行, Font 字体, Font 小字体)
    {
        var y = 游戏内菜单状态.存档列表区域.Y + 行 * 游戏内菜单状态.存档行高;
        var 框 = new DrawingRectangle(34, y, 340, 39);
        var 背景 = 选中 ? DrawingColor.FromArgb(255, 37, 51, 72) : 存档卡片色;
        var 边 = 选中 ? 存档强调色 : DrawingColor.FromArgb(255, 31, 44, 63);
        画圆角面板(画笔, 框, 6, 背景, 边);
        if (选中)
        {
            using var 强调刷 = new SolidBrush(存档强调色);
            画笔.FillRectangle(强调刷, 框.X, 框.Y + 7, 3, 框.Height - 14);
        }

        var 正常 = 项.头 is not null;
        var 标题 = 正常 ? 显示名称(项.头!) : "损坏的存档";
        var 进度 = 正常 ? 进度文字(项.头!) : 项.错误 ?? 项.文件名;
        TextRenderer.DrawText(画笔, 标题, 字体, new DrawingRectangle(47, y + 3, 224, 18), 正常 ? DrawingColor.White : DrawingColor.FromArgb(255, 255, 147, 158), TextFormatFlags.EndEllipsis);
        TextRenderer.DrawText(画笔, 进度, 小字体, new DrawingRectangle(47, y + 20, 316, 15), 存档次级色, TextFormatFlags.EndEllipsis);
        var 右字 = 正常 ? 项.头!.创建时间.LocalDateTime.ToString("MM-dd HH:mm", CultureInfo.InvariantCulture) : "不可读取";
        TextRenderer.DrawText(画笔, 右字, 小字体, new DrawingRectangle(270, y + 3, 92, 18), 正常 ? DrawingColor.FromArgb(255, 197, 207, 221) : DrawingColor.FromArgb(255, 255, 147, 158), TextFormatFlags.Right | TextFormatFlags.EndEllipsis);
    }

    private static void 画存档详情(Graphics 画笔, 存档目录项 项, Font 字体, Font 小字体)
    {
        if (项.头 is null)
        {
            画详情标签(画笔, "状态", "无法读取", 154, 字体, 小字体, DrawingColor.FromArgb(255, 255, 147, 158));
            画详情标签(画笔, "文件", 项.文件名, 198, 字体, 小字体);
            画详情标签(画笔, "原因", 项.错误 ?? "文件内容损坏", 242, 字体, 小字体);
            TextRenderer.DrawText(画笔, "可以安全删除，读取时不会替换当前进度。", 小字体, new DrawingRectangle(400, 306, 190, 42), 存档次级色, TextFormatFlags.WordBreak);
            return;
        }

        var 头 = 项.头;
        画详情标签(画笔, "进度", 进度文字(头), 154, 字体, 小字体);
        画详情标签(画笔, "保存时间", 头.创建时间.LocalDateTime.ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture), 198, 字体, 小字体);
        画详情标签(画笔, "文件大小", 格式化大小(项.文件字节数), 242, 字体, 小字体);
        var 分支 = 头.父存档ID is Guid 父 ? $"分支 · {父.ToString("N")[..8]}" : "起始存档";
        画详情标签(画笔, "进度关系", 分支, 286, 字体, 小字体);
        画胶囊(画笔, new DrawingRectangle(400, 333, 66, 22), 头.状态摘要.战斗中 ? "战斗中" : "剧情中", 头.状态摘要.战斗中 ? DrawingColor.FromArgb(255, 224, 102, 96) : DrawingColor.FromArgb(255, 77, 188, 139), 小字体);
        TextRenderer.DrawText(画笔, "完整性已核对", 小字体, new DrawingRectangle(474, 334, 116, 20), DrawingColor.FromArgb(255, 124, 211, 166), TextFormatFlags.Right | TextFormatFlags.VerticalCenter);
    }

    private static void 画空详情(Graphics 画笔, 游戏状态? 状态, bool 是保存, Font 字体, Font 小字体)
    {
        if (是保存 && 状态 is not null)
        {
            画详情标签(画笔, "当前地点", 状态.R剧情场景.场所名, 154, 字体, 小字体);
            画详情标签(画笔, "当前进度", 状态.战场.进行中 ? $"战斗第 {状态.战场.回合} 回合" : "剧情场景", 198, 字体, 小字体);
            TextRenderer.DrawText(画笔, "新存档会保留旧进度，不会覆盖任何文件。", 小字体, new DrawingRectangle(400, 260, 190, 48), 存档次级色, TextFormatFlags.WordBreak);
        }
        else
        {
            TextRenderer.DrawText(画笔, "选择左侧存档后，这里会显示时间、进度、大小和完整性。", 小字体, new DrawingRectangle(400, 168, 190, 60), 存档次级色, TextFormatFlags.WordBreak);
        }
    }

    private static void 画详情标签(Graphics 画笔, string 标签, string 值, int y, Font 字体, Font 小字体, DrawingColor? 值颜色 = null)
    {
        TextRenderer.DrawText(画笔, 标签, 小字体, new DrawingRectangle(400, y, 190, 16), 存档次级色);
        TextRenderer.DrawText(画笔, 值, 字体, new DrawingRectangle(400, y + 16, 190, 23), 值颜色 ?? DrawingColor.White, TextFormatFlags.EndEllipsis | TextFormatFlags.VerticalCenter);
    }

    private static void 画胶囊(Graphics 画笔, DrawingRectangle 框, string 文字, DrawingColor 背景色, Font 字体)
    {
        画圆角面板(画笔, 框, 框.Height / 2, 背景色, 背景色);
        TextRenderer.DrawText(画笔, 文字, 字体, 框, DrawingColor.FromArgb(255, 17, 20, 25), TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
    }

    private static void 画现代按钮(Graphics 画笔, DrawingRectangle 框, string 文字, DrawingColor 背景色, DrawingColor 文字色, Font 字体)
    {
        画圆角面板(画笔, 框, 6, 背景色, DrawingColor.FromArgb(90, DrawingColor.White));
        TextRenderer.DrawText(画笔, 文字, 字体, 框, 文字色, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
    }

    private static void 画圆角面板(Graphics 画笔, DrawingRectangle 框, int 半径, DrawingColor 填充色, DrawingColor 边框色)
    {
        using var 路径 = 建立圆角路径(框, 半径);
        using var 刷 = new SolidBrush(填充色);
        using var 边 = new Pen(边框色);
        画笔.FillPath(刷, 路径);
        画笔.DrawPath(边, 路径);
    }

    private static GraphicsPath 建立圆角路径(DrawingRectangle 框, int 半径)
    {
        var 直径 = Math.Max(2, 半径 * 2);
        var 路径 = new GraphicsPath();
        路径.AddArc(框.Left, 框.Top, 直径, 直径, 180, 90);
        路径.AddArc(框.Right - 直径, 框.Top, 直径, 直径, 270, 90);
        路径.AddArc(框.Right - 直径, 框.Bottom - 直径, 直径, 直径, 0, 90);
        路径.AddArc(框.Left, 框.Bottom - 直径, 直径, 直径, 90, 90);
        路径.CloseFigure();
        return 路径;
    }

    private static string 格式化大小(long 字节) => 字节 switch
    {
        < 1024 => $"{字节} B",
        < 1024 * 1024 => $"{字节 / 1024d:0.0} KB",
        _ => $"{字节 / 1024d / 1024d:0.0} MB",
    };

    private static void 画设置页(Graphics 画笔, 游戏状态? 状态, 游戏内菜单状态 菜单, Font 字体)
    {
        var 音乐 = (int)Math.Round((状态?.音频.音乐音量 ?? 1) * 10);
        var 音效 = (int)Math.Round((状态?.音频.音效音量 ?? 1) * 10);
        画选择行(画笔, 0, 菜单.选择位置, $"音乐音量　{音乐}/10", 130, 字体);
        画选择行(画笔, 1, 菜单.选择位置, $"音效音量　{音效}/10", 168, 字体);
        TextRenderer.DrawText(画笔, "← → 调整音量，设置会随存档保存。", 字体, new DrawingRectangle(96, 220, 450, 24), DrawingColor.Black);
        TextRenderer.DrawText(画笔, "方向键：移动/选择　Enter/空格：确认　Esc：取消\nF5：打开保存界面　鼠标：点击按钮和场景人物", 字体, new DrawingRectangle(96, 260, 450, 70), DrawingColor.DimGray);
        画底部按钮(画笔, null, null, "返回", 字体);
    }

    private static void 画部队页(Graphics 画笔, 游戏状态? 状态, IReadOnlyList<DATA基础物品>? 物品, 游戏内菜单状态 菜单, Font 字体)
    {
        var 队伍 = 状态?.队伍与人物.当前队伍人物号 ?? [];
        if (状态 is null || 队伍.Count == 0)
        {
            TextRenderer.DrawText(画笔, "当前没有已加入队伍的人物。", 字体, new DrawingRectangle(82, 130, 450, 24), DrawingColor.Black);
            return;
        }

        var 位置 = Math.Clamp(菜单.选择位置, 0, 队伍.Count - 1);
        var 人物 = 状态.队伍与人物.人物[队伍[位置]];
        TextRenderer.DrawText(画笔, $"{位置 + 1}/{队伍.Count}　{人物.姓名}　等级 {人物.等级}　经验 {人物.经验}", 字体, new DrawingRectangle(82, 120, 460, 24), DrawingColor.Black);
        TextRenderer.DrawText(画笔, $"HP {人物.长期HP}　MP {人物.长期MP}\n武力 {人物.武力}　统帅 {人物.统帅}　智力 {人物.智力}　敏捷 {人物.敏捷}　士气 {人物.士气}", 字体, new DrawingRectangle(82, 158, 460, 60), DrawingColor.Black);
        TextRenderer.DrawText(画笔, $"武器：{装备名(人物.武器, 物品)}\n防具：{装备名(人物.防具, 物品)}\n辅助：{装备名(人物.辅助, 物品)}", 字体, new DrawingRectangle(82, 232, 460, 80), DrawingColor.Black);
        var 招式 = 人物.已学招式.Count == 0 ? "无" : string.Join("、", 人物.已学招式.Select(项 => 项.招式号));
        TextRenderer.DrawText(画笔, $"已学招式：{招式}", 字体, new DrawingRectangle(82, 324, 460, 40), DrawingColor.Black, TextFormatFlags.WordBreak);
        画底部按钮(画笔, "上一个", "下一个", "返回", 字体);
    }

    private static void 画背包页(Graphics 画笔, 游戏状态? 状态, IReadOnlyList<DATA基础物品>? 全物品, 游戏内菜单状态 菜单, Font 字体)
    {
        var 物品 = 状态?.背包和金钱.物品.Where(项 => 项.数量 > 0).OrderBy(项 => 项.物品号).ToArray() ?? [];
        TextRenderer.DrawText(画笔, $"金钱：{状态?.背包和金钱.金钱 ?? 0}", 字体, new DrawingRectangle(80, 116, 250, 22), DrawingColor.Black);
        画列表(画笔, 物品.Length, 菜单, 146, 8, 索引 =>
        {
            var 项 = 物品[索引];
            var 名称 = 全物品?.FirstOrDefault(物 => 物.物品号 == 项.物品号)?.名称 ?? $"物品{项.物品号}";
            return $"{名称}　×{项.数量}";
        }, 字体);
        if (物品.Length == 0)
        {
            TextRenderer.DrawText(画笔, "背包是空的。", 字体, new DrawingRectangle(82, 154, 440, 24), DrawingColor.Black);
        }
        画底部按钮(画笔, null, null, "返回", 字体);
    }

    private static void 画人物情报(Graphics 画笔, 游戏状态? 状态, DATA字段表? 数据, 游戏内菜单状态 菜单, Font 字体)
    {
        var 人物 = 状态?.队伍与人物.人物.Where(项 => 项.加入状态 != 人物加入状态.未加入).ToArray() ?? [];
        画列表(画笔, 人物.Length, 菜单, 120, 9, 索引 =>
        {
            var 项 = 人物[索引];
            var 职业 = 数据 is not null && 项.职业号 >= 0 && 项.职业号 < 数据.职业详细.Count ? $"职业{项.职业号}" : $"职业{项.职业号}";
            return $"{项.姓名,-8}　Lv.{项.等级,-3}　{职业}　HP {项.长期HP}　{项.加入状态}";
        }, 字体);
        if (人物.Length == 0)
        {
            TextRenderer.DrawText(画笔, "还没有可查看的人物情报。", 字体, new DrawingRectangle(82, 140, 440, 24), DrawingColor.Black);
        }
        画底部按钮(画笔, null, null, "返回", 字体);
    }

    private static void 画宝物图鉴(Graphics 画笔, 游戏状态? 状态, IReadOnlyList<DATA基础物品>? 全物品, 游戏内菜单状态 菜单, Font 字体)
    {
        var 持有 = 状态?.背包和金钱.物品.Where(项 => 项.数量 > 0).Select(项 => 项.物品号).ToHashSet() ?? [];
        var 宝物 = 全物品?.Where(项 => 项.宝物图鉴标记 != 0).ToArray() ?? [];
        画列表(画笔, 宝物.Length, 菜单, 120, 9, 索引 =>
        {
            var 项 = 宝物[索引];
            return 持有.Contains(项.物品号)
                ? $"已获得　{项.名称}　能力 {项.初始能力}"
                : "未获得　？？？？";
        }, 字体);
        TextRenderer.DrawText(画笔, $"发现 {宝物.Count(项 => 持有.Contains(项.物品号))} / {宝物.Length}", 字体, new DrawingRectangle(410, 80, 140, 22), DrawingColor.Black, TextFormatFlags.Right);
        画底部按钮(画笔, null, null, "返回", 字体);
    }

    private static void 画列表(Graphics 画笔, int 数量, 游戏内菜单状态 菜单, int y, int 行数, Func<int, string> 文字, Font 字体)
    {
        var 起始 = Math.Clamp(菜单.滚动位置, 0, Math.Max(0, 数量 - 1));
        for (var 行 = 0; 行 < 行数 && 起始 + 行 < 数量; 行 += 1)
        {
            var 索引 = 起始 + 行;
            var 框 = new DrawingRectangle(76, y + 行 * 29, 484, 27);
            if (索引 == 菜单.选择位置)
            {
                using var 选择刷 = new SolidBrush(DrawingColor.FromArgb(185, 190, 215, 245));
                画笔.FillRectangle(选择刷, 框);
            }
            TextRenderer.DrawText(画笔, 文字(索引), 字体, 框, DrawingColor.Black, TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis);
        }
    }

    private static void 画选择行(Graphics 画笔, int 索引, int 当前, string 文字, int y, Font 字体)
    {
        var 框 = new DrawingRectangle(96, y, 420, 30);
        if (索引 == 当前)
        {
            using var 刷 = new SolidBrush(DrawingColor.FromArgb(185, 190, 215, 245));
            画笔.FillRectangle(刷, 框);
        }
        TextRenderer.DrawText(画笔, 文字, 字体, 框, DrawingColor.Black, TextFormatFlags.VerticalCenter);
    }

    private static void 画底部提示(Graphics 画笔, string 文字, Font 字体) =>
        TextRenderer.DrawText(画笔, 文字, 字体, new DrawingRectangle(76, 416, 480, 20), DrawingColor.DimGray, TextFormatFlags.Right);

    private static void 画底部按钮(Graphics 画笔, string? 主要, string? 次要, string 返回, Font 字体)
    {
        if (主要 is not null) 画按钮(画笔, new DrawingRectangle(76, 407, 82, 27), 主要, 字体);
        if (次要 is not null) 画按钮(画笔, new DrawingRectangle(166, 407, 82, 27), 次要, 字体);
        画按钮(画笔, new DrawingRectangle(478, 407, 82, 27), 返回, 字体);
    }

    private static void 画按钮(Graphics 画笔, DrawingRectangle 框, string 文字, Font 字体)
    {
        画笔.FillRectangle(Brushes.WhiteSmoke, 框);
        画笔.DrawRectangle(Pens.Gray, 框.X, 框.Y, 框.Width - 1, 框.Height - 1);
        TextRenderer.DrawText(画笔, 文字, 字体, 框, DrawingColor.Black, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
    }

    private static string 页标题(游戏内菜单页 页) => 页 switch
    {
        游戏内菜单页.保存进度 => "保存进度",
        游戏内菜单页.读取进度 => "读取进度",
        游戏内菜单页.系统设置 => "系统设置",
        游戏内菜单页.部队装备 => "部队与装备",
        游戏内菜单页.背包物品 => "背包物品",
        游戏内菜单页.人物情报 => "人物情报一览",
        游戏内菜单页.宝物图鉴 => "宝物图鉴",
        游戏内菜单页.退出确认 => "返回标题画面",
        _ => "",
    };

    private static string 显示名称(新引擎存档头 头) =>
        string.IsNullOrWhiteSpace(头.玩家备注) ? 头.保存原因 : 头.玩家备注;

    private static string 进度文字(新引擎存档头 头) =>
        头.状态摘要.战斗中
            ? $"战斗第 {头.状态摘要.战斗回合} 回合　{头.状态摘要.剧本文件}"
            : $"{头.状态摘要.剧本文件}　第{头.状态摘要.场景号}场景　第{头.状态摘要.段号}段";

    private static string 装备名(装备运行状态 装备, IReadOnlyList<DATA基础物品>? 物品)
    {
        if (装备.物品号 is not int 编号)
        {
            return "无";
        }
        var 名称 = 物品?.FirstOrDefault(项 => 项.物品号 == 编号)?.名称 ?? $"物品{编号}";
        return $"{名称}　Lv.{装备.等级}";
    }

    private static void 画状态框(Graphics 画笔, DrawingRectangle 框, string 文字, Font 字体)
    {
        画笔.FillRectangle(Brushes.White, 框);
        画笔.DrawRectangle(Pens.LightGray, 框.X, 框.Y, 框.Width - 1, 框.Height - 1);
        TextRenderer.DrawText(画笔, 文字, 字体, 框, DrawingColor.Black, TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis);
    }

    private static Bitmap 灰度图标(Bitmap 原图, int 图标号)
    {
        var 结果 = new Bitmap(24, 28, PixelFormat.Format32bppArgb);
        using var g = Graphics.FromImage(结果);
        var 矩阵 = new ColorMatrix([
            [0.3f, 0.3f, 0.3f, 0, 0],
            [0.59f, 0.59f, 0.59f, 0, 0],
            [0.11f, 0.11f, 0.11f, 0, 0],
            [0, 0, 0, 1, 0],
            [0.18f, 0.18f, 0.18f, 0, 1],
        ]);
        using var 属性 = new ImageAttributes();
        属性.SetColorMatrix(矩阵);
        g.DrawImage(原图, new DrawingRectangle(0, 0, 24, 28), 图标号 * 24, 0, 24, 28, GraphicsUnit.Pixel, 属性);
        return 结果;
    }

    private static Font 新字体(float 大小, FontStyle 样式 = FontStyle.Regular) => new("SimSun", 大小, 样式, GraphicsUnit.Point);
    private static Font 新现代字体(float 大小, FontStyle 样式 = FontStyle.Regular) => new("Microsoft YaHei UI", 大小, 样式, GraphicsUnit.Point);
    private static DrawingRectangle 转换(Microsoft.Xna.Framework.Rectangle 框) => new(框.X, 框.Y, 框.Width, 框.Height);

    private static Bitmap 转为位图(已解码画面 画面)
    {
        var 位图 = new Bitmap(画面.宽, 画面.高, PixelFormat.Format32bppArgb);
        var 区域 = new DrawingRectangle(0, 0, 画面.宽, 画面.高);
        var 锁定 = 位图.LockBits(区域, ImageLockMode.WriteOnly, PixelFormat.Format32bppArgb);
        try
        {
            var 字节 = new byte[checked(Math.Abs(锁定.Stride) * 画面.高)];
            for (var y = 0; y < 画面.高; y += 1)
            for (var x = 0; x < 画面.宽; x += 1)
            {
                var 像素 = 画面.像素[y * 画面.宽 + x];
                var 位置 = y * Math.Abs(锁定.Stride) + x * 4;
                字节[位置] = 像素.蓝;
                字节[位置 + 1] = 像素.绿;
                字节[位置 + 2] = 像素.红;
                字节[位置 + 3] = 像素.透明度;
            }
            Marshal.Copy(字节, 0, 锁定.Scan0, 字节.Length);
        }
        finally
        {
            位图.UnlockBits(锁定);
        }
        return 位图;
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
            for (var x = 0; x < 位图.Width; x += 1)
            {
                var 位置 = y * Math.Abs(锁定.Stride) + x * 4;
                像素[y * 位图.Width + x] = new 像素颜色(原始[位置 + 2], 原始[位置 + 1], 原始[位置], 原始[位置 + 3]);
            }
            return new 已解码画面(位图.Width, 位图.Height, 像素);
        }
        finally
        {
            位图.UnlockBits(锁定);
        }
    }
}
