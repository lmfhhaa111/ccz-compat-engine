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
using TextRenderer = 引擎.表现.MonoGame.清晰文字绘制;

namespace 引擎.表现.MonoGame;

public static class 游戏内菜单画面工厂
{
    private static readonly DrawingColor 存档背景色 = DrawingColor.FromArgb(250, 9, 15, 27);
    private static readonly DrawingColor 存档卡片色 = DrawingColor.FromArgb(255, 20, 30, 47);
    private static readonly DrawingColor 存档次级色 = DrawingColor.FromArgb(255, 143, 158, 180);
    private static readonly DrawingColor 存档强调色 = DrawingColor.FromArgb(255, 79, 142, 220);

    public static 已解码画面 建立(
        游戏状态? 状态,
        DATA字段表? 数据,
        IReadOnlyList<DATA基础物品>? 全物品,
        已解码画面 工具栏,
        bool 显示工具栏,
        bool 功能按钮可用,
        bool 保存按钮可用,
        bool 设置按钮可用,
        游戏内菜单状态 菜单,
        int 画布宽 = 游戏画面规格.基准宽,
        int 画布高 = 游戏画面规格.基准高)
    {
        using var 位图 = new Bitmap(画布宽, 画布高, PixelFormat.Format32bppArgb);
        using var 画笔 = Graphics.FromImage(位图);
        清晰文字绘制.准备画布(画笔);
        画笔.Clear(DrawingColor.Transparent);
        if (显示工具栏)
        {
            画工具栏(
                画笔,
                状态,
                工具栏,
                功能按钮可用,
                保存按钮可用,
                设置按钮可用,
                画布宽);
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
        bool 功能按钮可用,
        bool 保存按钮可用,
        bool 设置按钮可用,
        int 画布宽)
    {
        using var 工具栏位图 = 转为位图(工具栏);
        using var 背景 = new SolidBrush(DrawingColor.FromArgb(240, 240, 240));
        using var 暗边 = new Pen(DrawingColor.FromArgb(120, 120, 120));
        using var 亮边 = new Pen(DrawingColor.White);
        画笔.FillRectangle(背景, 0, 0, 画布宽, 40);
        画笔.DrawLine(暗边, 0, 38, 画布宽 - 1, 38);
        画笔.DrawLine(亮边, 0, 39, 画布宽 - 1, 39);

        for (var i = 0; i < 游戏内菜单状态.工具栏按钮.Count; i += 1)
        {
            var 框 = 转换(游戏内菜单状态.工具栏按钮[i]);
            画笔.DrawLine(亮边, 框.Left, 框.Bottom - 1, 框.Left, 框.Top);
            画笔.DrawLine(亮边, 框.Left, 框.Top, 框.Right - 1, 框.Top);
            画笔.DrawLine(暗边, 框.Right - 1, 框.Top, 框.Right - 1, 框.Bottom - 1);
            画笔.DrawLine(暗边, 框.Right - 1, 框.Bottom - 1, 框.Left, 框.Bottom - 1);
            var 启用 = i switch
            {
                0 => true,
                1 => 保存按钮可用,
                3 => 设置按钮可用,
                _ => 功能按钮可用,
            };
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

        var 大厅框 = 转换(游戏内菜单状态.战前大厅按钮);
        画现代按钮(
            画笔,
            大厅框,
            "战前大厅",
            功能按钮可用 ? DrawingColor.FromArgb(255, 55, 92, 132) : DrawingColor.FromArgb(255, 170, 170, 170),
            功能按钮可用 ? DrawingColor.White : DrawingColor.FromArgb(255, 215, 215, 215),
            字体);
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
        if (菜单.当前页 == 游戏内菜单页.快照树)
        {
            画快照树页(画笔, 菜单);
            return;
        }
        if (菜单.当前页 is 游戏内菜单页.保存进度 or 游戏内菜单页.读取进度)
        {
            画现代存档页(画笔, 状态, 菜单);
            return;
        }

        画笔.SmoothingMode = SmoothingMode.AntiAlias;
        using var 标题字体 = 新现代字体(16, FontStyle.Bold);
        using var 正文字体 = 新现代字体(9.5f);
        using var 小字体 = 新现代字体(8.5f);
        画左侧工作台外壳(画笔, 菜单, 小字体);
        TextRenderer.DrawText(画笔, 页标题(菜单.当前页), 标题字体, new DrawingRectangle(150, 66, 300, 28), DrawingColor.White, TextFormatFlags.VerticalCenter);
        TextRenderer.DrawText(画笔, 页面说明(菜单.当前页), 小字体, new DrawingRectangle(150, 94, 350, 17), 存档次级色, TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis);
        var 角标 = 页面角标(状态, 全物品, 菜单.当前页);
        if (!string.IsNullOrWhiteSpace(角标))
        {
            画工作台角标(画笔, new DrawingRectangle(506, 69, 96, 24), 角标, 小字体);
        }

        switch (菜单.当前页)
        {
            case 游戏内菜单页.系统设置:
                画设置页(画笔, 状态, 菜单, 正文字体);
                break;
            case 游戏内菜单页.部队装备:
                画部队页(画笔, 状态, 数据, 全物品, 菜单, 正文字体);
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
            case 游戏内菜单页.战前大厅:
                画战前大厅(画笔, 状态, 菜单, 正文字体);
                画底部按钮(画笔, "进入", null, "返回", 正文字体);
                break;
            case 游戏内菜单页.选择出战:
                画选择出战(画笔, 状态, 菜单, 正文字体);
                画底部按钮(画笔, "切换选择", "确认出战", "返回", 正文字体);
                break;
            case 游戏内菜单页.商店买入:
            case 游戏内菜单页.商店卖出:
                画商店(画笔, 状态, 数据, 菜单, 正文字体);
                画底部按钮(画笔, 菜单.当前页 == 游戏内菜单页.商店买入 ? "购买" : "出售", "← → 数量", "返回", 正文字体);
                break;
            case 游戏内菜单页.退出确认:
                画退出确认(画笔, 正文字体, 小字体);
                画底部按钮(画笔, "确认返回", null, "取消", 正文字体);
                break;
        }

        if (!string.IsNullOrWhiteSpace(菜单.提示))
        {
            TextRenderer.DrawText(画笔, 菜单.提示, 小字体, new DrawingRectangle(300, 376, 292, 20), DrawingColor.FromArgb(255, 255, 194, 110), TextFormatFlags.EndEllipsis | TextFormatFlags.Right);
        }
    }

    private static void 画左侧工作台外壳(Graphics 画笔, 游戏内菜单状态 菜单, Font 小字体)
    {
        var 页面 = 菜单.当前页;
        using var 主背景 = new SolidBrush(DrawingColor.FromArgb(250, 9, 15, 23));
        using var 左栏背景 = new SolidBrush(DrawingColor.FromArgb(255, 12, 20, 29));
        using var 内容背景 = new SolidBrush(DrawingColor.FromArgb(255, 14, 23, 34));
        using var 边框 = new Pen(DrawingColor.FromArgb(255, 78, 91, 106));
        using var 分隔 = new Pen(DrawingColor.FromArgb(255, 42, 54, 67));
        画笔.FillRectangle(主背景, 20, 54, 600, 390);
        画笔.FillRectangle(左栏背景, 20, 54, 112, 390);
        画笔.FillRectangle(内容背景, 132, 118, 488, 254);
        画笔.DrawRectangle(边框, 20, 54, 599, 389);
        画笔.DrawLine(分隔, 132, 54, 132, 443);
        画笔.DrawLine(分隔, 132, 118, 619, 118);
        画笔.DrawLine(分隔, 132, 372, 619, 372);

        TextRenderer.DrawText(画笔, "功能", 小字体, new DrawingRectangle(36, 72, 80, 18), 存档次级色);
        using var 左栏标题字体 = 新现代字体(12.5f, FontStyle.Bold);
        TextRenderer.DrawText(
            画笔,
            页标题(页面),
            左栏标题字体,
            new DrawingRectangle(36, 96, 82, 62),
            DrawingColor.White,
            TextFormatFlags.Left | TextFormatFlags.WordBreak);

        var 分区 = 页面分区(页面);
        for (var i = 0; i < 分区.Length; i += 1)
        {
            var y = 174 + i * 34;
            if (i == 菜单.页面分区选择位置)
            {
                using var 强调刷 = new SolidBrush(DrawingColor.FromArgb(255, 40, 95, 145));
                画笔.FillRectangle(强调刷, 20, y, 112, 30);
                using var 左线 = new SolidBrush(DrawingColor.FromArgb(255, 151, 207, 250));
                画笔.FillRectangle(左线, 20, y, 4, 30);
            }
            TextRenderer.DrawText(
                画笔,
                分区[i],
                小字体,
                new DrawingRectangle(34, y, 84, 30),
                i == 菜单.页面分区选择位置 ? DrawingColor.White : 存档次级色,
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis);
        }
        TextRenderer.DrawText(画笔, "Esc 返回", 小字体, new DrawingRectangle(34, 410, 84, 18), 存档次级色, TextFormatFlags.VerticalCenter);
    }

    private static void 画工作台角标(Graphics 画笔, DrawingRectangle 框, string 文字, Font 字体)
    {
        using var 背景 = new SolidBrush(DrawingColor.FromArgb(255, 29, 61, 90));
        using var 边框 = new Pen(DrawingColor.FromArgb(255, 77, 122, 160));
        画笔.FillRectangle(背景, 框);
        画笔.DrawRectangle(边框, 框.X, 框.Y, 框.Width - 1, 框.Height - 1);
        TextRenderer.DrawText(画笔, 文字, 字体, 框, DrawingColor.FromArgb(255, 223, 232, 241), TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis);
    }

    private static void 画战前大厅(
        Graphics 画笔,
        游戏状态? 状态,
        游戏内菜单状态 菜单,
        Font 字体)
    {
        string[] 名称 = ["出战编成", "仓库与装备", "购买物品", "出售物品"];
        string[] 说明 = ["选择下一战出场人物并开始战斗", "为所有已加入队员更换装备", "购买当前剧情阶段开放的商品", "出售仓库装备和背包物品"];
        for (var i = 0; i < 名称.Length; i += 1)
        {
            var y = 132 + i * 52;
            var 选中 = 菜单.选择位置 == i;
            using var 背景 = new SolidBrush(选中 ? DrawingColor.FromArgb(255, 39, 75, 116) : DrawingColor.FromArgb(255, 22, 34, 51));
            画笔.FillRectangle(背景, 156, y, 436, 44);
            TextRenderer.DrawText(画笔, 名称[i], 字体, new DrawingRectangle(172, y + 3, 128, 20), DrawingColor.White, TextFormatFlags.VerticalCenter);
            TextRenderer.DrawText(画笔, 说明[i], 字体, new DrawingRectangle(304, y + 3, 270, 20), 存档次级色, TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis);
        }
    }

    private static void 画选择出战(
        Graphics 画笔,
        游戏状态? 状态,
        游戏内菜单状态 菜单,
        Font 字体)
    {
        if (状态 is null)
        {
            画空状态(画笔, "没有正在进行的游戏", "返回标题画面后重新开始。", 字体);
            return;
        }
        var 快照 = 当前版本战前大厅规则.建立出战快照(状态, 菜单.出战选择人物号);
        var 起点 = Math.Clamp(菜单.滚动位置, 0, Math.Max(0, 快照.人物.Count - 1));
        for (var 行 = 0; 行 < 7 && 起点 + 行 < 快照.人物.Count; 行 += 1)
        {
            var 索引 = 起点 + 行;
            var 项 = 快照.人物[索引];
            var 人物 = 状态.队伍与人物.人物[项.人物号];
            var y = 132 + 行 * 30;
            using var 背景 = new SolidBrush(菜单.选择位置 == 索引 ? DrawingColor.FromArgb(255, 39, 75, 116) : DrawingColor.FromArgb(255, 22, 34, 51));
            画笔.FillRectangle(背景, 156, y, 436, 26);
            var 选择 = 项.禁止出战 ? "禁用" : 项.强制出战 ? "必选" : 项.已选择 ? "已选" : "未选";
            var 颜色 = 项.禁止出战 ? DrawingColor.FromArgb(255, 156, 164, 177) : 项.已选择 ? DrawingColor.FromArgb(255, 120, 222, 163) : DrawingColor.White;
            TextRenderer.DrawText(画笔, 选择, 字体, new DrawingRectangle(168, y, 50, 26), 颜色, TextFormatFlags.VerticalCenter);
            TextRenderer.DrawText(画笔, 人物.姓名, 字体, new DrawingRectangle(224, y, 142, 26), 颜色, TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis);
            TextRenderer.DrawText(画笔, $"Lv.{人物.等级}  职业{人物.职业号}", 字体, new DrawingRectangle(372, y, 202, 26), 存档次级色, TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis);
        }
        TextRenderer.DrawText(画笔, $"至少{快照.最低确认人数}人 / 最多{快照.人数上限}人", 字体, new DrawingRectangle(156, 350, 260, 20), 存档次级色);
    }

    private static void 画商店(
        Graphics 画笔,
        游戏状态? 状态,
        DATA字段表? 数据,
        游戏内菜单状态 菜单,
        Font 字体)
    {
        if (状态 is null || 数据 is null)
        {
            画空状态(画笔, "商店数据不可用", "请重新装入MOD。", 字体);
            return;
        }
        var 项 = 取得商店显示项(状态, 数据, 菜单.当前页);
        var 起点 = Math.Clamp(菜单.滚动位置, 0, Math.Max(0, 项.Length - 1));
        for (var 行 = 0; 行 < 7 && 起点 + 行 < 项.Length; 行 += 1)
        {
            var 索引 = 起点 + 行;
            var 当前 = 项[索引];
            var y = 132 + 行 * 30;
            using var 背景 = new SolidBrush(菜单.选择位置 == 索引 ? DrawingColor.FromArgb(255, 39, 75, 116) : DrawingColor.FromArgb(255, 22, 34, 51));
            画笔.FillRectangle(背景, 156, y, 436, 26);
            TextRenderer.DrawText(画笔, 当前.名称, 字体, new DrawingRectangle(170, y, 208, 26), DrawingColor.White, TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis);
            TextRenderer.DrawText(画笔, 当前.数量文字, 字体, new DrawingRectangle(384, y, 72, 26), 存档次级色, TextFormatFlags.Right | TextFormatFlags.VerticalCenter);
            TextRenderer.DrawText(画笔, $"{当前.单价} 金", 字体, new DrawingRectangle(464, y, 110, 26), DrawingColor.FromArgb(255, 255, 210, 118), TextFormatFlags.Right | TextFormatFlags.VerticalCenter);
        }
        TextRenderer.DrawText(画笔, $"金钱：{状态.背包和金钱.金钱}　数量：{菜单.交易数量}", 字体, new DrawingRectangle(156, 350, 360, 20), DrawingColor.White);
        if (项.Length == 0)
        {
            画空状态(画笔, "没有可以交易的物品", "当前货架或背包里没有可交易内容。", 字体);
        }
    }

    private sealed record 商店显示项(string 名称, string 数量文字, int 单价);

    private static 商店显示项[] 取得商店显示项(
        游戏状态 状态,
        DATA字段表 数据,
        游戏内菜单页 页面)
    {
        if (页面 == 游戏内菜单页.商店买入)
        {
            var 文件 = Path.GetFileNameWithoutExtension(状态.剧本解释器.剧本文件);
            var 编号 = 文件.StartsWith("R_", StringComparison.OrdinalIgnoreCase)
                && int.TryParse(文件.AsSpan(2), out var R编号)
                ? R编号
                : 0;
            var 商店 = 数据.商店[Math.Clamp(编号, 0, Math.Min(126, 数据.商店.Count - 1))];
            return 商店.可售装备物品号.Concat(商店.可售消耗物品号)
                .Where(物品号 => 物品号 != byte.MaxValue && 物品号 < 数据.基础物品.Count)
                .Distinct()
                .Select(物品号 => new 商店显示项(
                    数据.基础物品[物品号].名称,
                    "货架",
                    当前版本装备与商店规则.计算买价(数据.基础物品[物品号])))
                .ToArray();
        }
        var 装备 = 状态.背包和金钱.装备实例
            .Where(项 => 当前版本装备与商店规则.计算卖价(数据.基础物品[项.物品号], 项.等级) > 0)
            .Select(项 => new 商店显示项(
                $"{数据.基础物品[项.物品号].名称} Lv.{项.等级}",
                "×1",
                当前版本装备与商店规则.计算卖价(数据.基础物品[项.物品号], 项.等级)));
        var 物品 = 状态.背包和金钱.物品
            .Where(项 => 项.数量 > 0 && 当前版本装备与商店规则.计算卖价(数据.基础物品[项.物品号]) > 0)
            .Select(项 => new 商店显示项(
                数据.基础物品[项.物品号].名称,
                $"×{项.数量}",
                当前版本装备与商店规则.计算卖价(数据.基础物品[项.物品号])));
        return 装备.Concat(物品).ToArray();
    }

    private static void 画现代存档页(Graphics 画笔, 游戏状态? 状态, 游戏内菜单状态 菜单)
    {
        var 是保存 = 菜单.当前页 == 游戏内菜单页.保存进度;
        画笔.SmoothingMode = SmoothingMode.AntiAlias;
        using var 主背景 = new SolidBrush(存档背景色);
        using var 左栏背景 = new SolidBrush(DrawingColor.FromArgb(255, 12, 20, 29));
        using var 内容背景 = new SolidBrush(DrawingColor.FromArgb(255, 14, 23, 34));
        using var 外框 = new Pen(DrawingColor.FromArgb(255, 78, 91, 106));
        using var 分隔线 = new Pen(DrawingColor.FromArgb(255, 42, 54, 67));
        画笔.FillRectangle(主背景, 20, 54, 600, 390);
        画笔.FillRectangle(左栏背景, 20, 54, 92, 390);
        画笔.FillRectangle(内容背景, 112, 116, 508, 256);
        画笔.DrawRectangle(外框, 20, 54, 599, 389);
        画笔.DrawLine(分隔线, 112, 54, 112, 443);
        画笔.DrawLine(分隔线, 112, 116, 619, 116);
        画笔.DrawLine(分隔线, 112, 372, 619, 372);
        using var 标题字体 = 新现代字体(16, FontStyle.Bold);
        using var 正文字体 = 新现代字体(9.5f);
        using var 小字体 = 新现代字体(8.5f);
        using var 加粗小字体 = 新现代字体(9, FontStyle.Bold);

        TextRenderer.DrawText(
            画笔,
            是保存 ? "保存游戏" : "读取游戏",
            标题字体,
            new DrawingRectangle(126, 66, 200, 28),
            DrawingColor.White,
            TextFormatFlags.VerticalCenter);
        var 总大小 = 菜单.存档.Sum(项 => 项.文件字节数);
        var 可读数量 = 菜单.存档.Count(项 => 项.可以读取);
        var 损坏数量 = 菜单.存档.Count - 可读数量;
        var 摘要 = $"{菜单.存档.Count} 个存档 · {格式化大小(总大小)}" + (损坏数量 > 0 ? $" · {损坏数量} 个需处理" : " · 全部可用");
        TextRenderer.DrawText(画笔, 摘要, 小字体, new DrawingRectangle(126, 94, 350, 17), 存档次级色, TextFormatFlags.VerticalCenter);
        画工作台角标(画笔, new DrawingRectangle(508, 69, 94, 24), 是保存 ? "新建存档" : "安全读档", 小字体);

        TextRenderer.DrawText(画笔, "存档", 加粗小字体, new DrawingRectangle(34, 72, 62, 18), 存档次级色);
        using (var 强调刷 = new SolidBrush(DrawingColor.FromArgb(255, 40, 95, 145)))
        using (var 左线 = new SolidBrush(DrawingColor.FromArgb(255, 151, 207, 250)))
        {
            画笔.FillRectangle(强调刷, 20, 112, 92, 34);
            画笔.FillRectangle(左线, 20, 112, 4, 34);
        }
        TextRenderer.DrawText(画笔, 是保存 ? "保存进度" : "读取进度", 加粗小字体, new DrawingRectangle(32, 112, 70, 34), DrawingColor.White, TextFormatFlags.VerticalCenter);
        TextRenderer.DrawText(画笔, "快照树", 小字体, new DrawingRectangle(32, 152, 70, 30), 存档次级色, TextFormatFlags.VerticalCenter);
        TextRenderer.DrawText(画笔, "Esc 返回", 小字体, new DrawingRectangle(32, 410, 70, 18), 存档次级色, TextFormatFlags.VerticalCenter);

        TextRenderer.DrawText(画笔, "存档记录", 加粗小字体, new DrawingRectangle(124, 118, 120, 18), DrawingColor.FromArgb(255, 218, 225, 236));
        var 当前起点 = 菜单.存档.Count == 0 ? 0 : Math.Clamp(菜单.滚动位置, 0, 菜单.存档.Count - 1) + 1;
        var 当前终点 = Math.Min(菜单.存档.Count, 当前起点 + 游戏内菜单状态.存档可见行数 - 1);
        var 列表位置 = 菜单.存档.Count == 0 ? "暂无记录" : $"{当前起点}-{当前终点} / {菜单.存档.Count} · 最近优先";
        TextRenderer.DrawText(画笔, 列表位置, 小字体, new DrawingRectangle(244, 118, 156, 18), 存档次级色, TextFormatFlags.Right);
        using (var 详情边 = new Pen(DrawingColor.FromArgb(255, 42, 54, 67)))
        {
            画笔.DrawLine(详情边, 400, 116, 400, 371);
        }
        TextRenderer.DrawText(画笔, "存档详情", 加粗小字体, new DrawingRectangle(414, 126, 150, 20), DrawingColor.White, TextFormatFlags.VerticalCenter);

        if (菜单.存档.Count == 0)
        {
            画圆角面板(画笔, 转换(游戏内菜单状态.存档列表区域), 8, DrawingColor.FromArgb(255, 14, 23, 38), DrawingColor.FromArgb(255, 38, 53, 74));
            TextRenderer.DrawText(画笔, "还没有存档", 加粗小字体, new DrawingRectangle(138, 203, 248, 24), DrawingColor.White, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
            TextRenderer.DrawText(画笔, 是保存 ? "在下方输入名称，建立第一份进度。" : "请先在游戏中保存一次进度。", 小字体, new DrawingRectangle(138, 231, 248, 36), 存档次级色, TextFormatFlags.HorizontalCenter | TextFormatFlags.WordBreak);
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
            TextRenderer.DrawText(画笔, "存档名称", 小字体, new DrawingRectangle(124, 376, 78, 17), 存档次级色);
            using (var 输入背景 = new SolidBrush(DrawingColor.FromArgb(255, 20, 30, 47)))
            using (var 输入边框 = new Pen(DrawingColor.FromArgb(255, 65, 82, 108)))
            {
                画笔.FillRectangle(输入背景, 124, 398, 264, 32);
                画笔.DrawRectangle(输入边框, 124, 398, 263, 31);
            }
            var 输入文字 = string.IsNullOrEmpty(菜单.存档名称) ? "输入名称（留空则自动命名）" : 菜单.存档名称 + "│";
            TextRenderer.DrawText(画笔, 输入文字, 正文字体, new DrawingRectangle(136, 399, 240, 30), string.IsNullOrEmpty(菜单.存档名称) ? 存档次级色 : DrawingColor.White, TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis);
        }
        else
        {
            TextRenderer.DrawText(画笔, "双击记录可直接读取 · ↑↓ 选择", 小字体, new DrawingRectangle(124, 399, 264, 28), 存档次级色, TextFormatFlags.VerticalCenter);
        }

        画现代按钮(画笔, 转换(游戏内菜单状态.存档主要按钮), 是保存 ? "保存" : "读取", 存档强调色, DrawingColor.White, 加粗小字体);
        画现代按钮(画笔, 转换(游戏内菜单状态.存档删除按钮), "删除", DrawingColor.FromArgb(255, 58, 31, 38), DrawingColor.FromArgb(255, 255, 175, 185), 小字体);
        画现代按钮(画笔, 转换(游戏内菜单状态.存档返回按钮), "返回", DrawingColor.FromArgb(255, 35, 47, 65), DrawingColor.White, 小字体);
        if (菜单.确认删除)
        {
            using var 警告刷 = new SolidBrush(DrawingColor.FromArgb(245, 77, 25, 35));
            画笔.FillRectangle(警告刷, 112, 340, 508, 32);
            TextRenderer.DrawText(画笔, "再次点击“删除”或按 Delete 确认；Esc 取消。", 小字体, new DrawingRectangle(124, 343, 484, 26), DrawingColor.FromArgb(255, 255, 220, 224), TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
        }
        else if (!string.IsNullOrWhiteSpace(菜单.提示))
        {
            var 成功 = 菜单.提示.StartsWith("保存成功", StringComparison.Ordinal) || 菜单.提示.StartsWith("存档已经", StringComparison.Ordinal);
            var 颜色 = 成功 ? DrawingColor.FromArgb(255, 112, 224, 170) : DrawingColor.FromArgb(255, 255, 194, 110);
            TextRenderer.DrawText(画笔, 菜单.提示, 小字体, new DrawingRectangle(400, 376, 208, 18), 颜色, TextFormatFlags.EndEllipsis | TextFormatFlags.Right);
        }
    }

    private static void 画快照树页(Graphics 画笔, 游戏内菜单状态 菜单)
    {
        画笔.SmoothingMode = SmoothingMode.AntiAlias;
        using var 背景 = new SolidBrush(存档背景色);
        using var 左栏 = new SolidBrush(DrawingColor.FromArgb(255, 12, 20, 29));
        using var 内容 = new SolidBrush(DrawingColor.FromArgb(255, 14, 23, 34));
        using var 外框 = new Pen(DrawingColor.FromArgb(255, 78, 91, 106));
        画笔.FillRectangle(背景, 20, 54, 600, 390);
        画笔.FillRectangle(左栏, 20, 54, 92, 390);
        画笔.FillRectangle(内容, 112, 116, 508, 256);
        画笔.DrawRectangle(外框, 20, 54, 599, 389);
        using var 标题字体 = 新现代字体(16, FontStyle.Bold);
        using var 正文字体 = 新现代字体(9.5f);
        using var 小字体 = 新现代字体(8.5f);
        using var 加粗 = 新现代字体(9, FontStyle.Bold);

        TextRenderer.DrawText(画笔, "快照树", 标题字体, new DrawingRectangle(126, 66, 200, 28), DrawingColor.White, TextFormatFlags.VerticalCenter);
        TextRenderer.DrawText(
            画笔,
            $"{菜单.快照树.节点.Count} 个节点 · {菜单.快照树.分支数} 个分叉 · {格式化大小(菜单.快照树.总字节数)}",
            小字体,
            new DrawingRectangle(126, 94, 360, 17),
            存档次级色);
        TextRenderer.DrawText(画笔, "进度", 加粗, new DrawingRectangle(32, 112, 70, 34), DrawingColor.White, TextFormatFlags.VerticalCenter);
        using (var 选中 = new SolidBrush(DrawingColor.FromArgb(255, 40, 95, 145)))
        {
            画笔.FillRectangle(选中, 20, 148, 92, 34);
        }
        TextRenderer.DrawText(画笔, "快照树", 加粗, new DrawingRectangle(32, 148, 70, 34), DrawingColor.White, TextFormatFlags.VerticalCenter);
        TextRenderer.DrawText(画笔, "点击返回普通存档", 小字体, new DrawingRectangle(27, 188, 76, 42), 存档次级色, TextFormatFlags.WordBreak);
        TextRenderer.DrawText(画笔, "Esc 返回", 小字体, new DrawingRectangle(32, 410, 70, 18), 存档次级色);

        var 起始 = Math.Clamp(菜单.滚动位置, 0, Math.Max(0, 菜单.快照树.节点.Count - 1));
        for (var 行 = 0; 行 < 游戏内菜单状态.存档可见行数 && 起始 + 行 < 菜单.快照树.节点.Count; 行 += 1)
        {
            var 索引 = 起始 + 行;
            var 节点 = 菜单.快照树.节点[索引];
            var y = 游戏内菜单状态.存档列表区域.Y + 行 * 游戏内菜单状态.存档行高;
            var 框 = new DrawingRectangle(124, y, 276, 39);
            画圆角面板(
                画笔,
                框,
                6,
                索引 == 菜单.选择位置 ? DrawingColor.FromArgb(255, 37, 51, 72) : 存档卡片色,
                节点.在当前路线 ? DrawingColor.FromArgb(255, 77, 188, 139) : DrawingColor.FromArgb(255, 31, 44, 63));
            var 缩进 = Math.Min(48, 节点.深度 * 10);
            var 标记 = 节点.是当前节点 ? "● " : 节点.子节点数 > 1 ? "◆ " : "└ ";
            TextRenderer.DrawText(画笔, 标记 + 节点.名称, 正文字体, new DrawingRectangle(134 + 缩进, y + 3, 190 - 缩进, 18), DrawingColor.White, TextFormatFlags.EndEllipsis);
            var 头 = 节点.存档.头;
            var 进度 = 头 is null ? 节点.存档.错误 : 进度文字(头);
            TextRenderer.DrawText(画笔, 进度 ?? "不可读取", 小字体, new DrawingRectangle(134 + 缩进, y + 21, 248 - 缩进, 14), 存档次级色, TextFormatFlags.EndEllipsis);
        }

        if (菜单.快照树.节点.Count > 0)
        {
            var 节点 = 菜单.快照树.节点[Math.Clamp(菜单.选择位置, 0, 菜单.快照树.节点.Count - 1)];
            TextRenderer.DrawText(画笔, "节点详情", 加粗, new DrawingRectangle(414, 126, 170, 20), DrawingColor.White);
            画详情标签(画笔, "关系", $"深度 {节点.深度} · 子节点 {节点.子节点数}", 154, 正文字体, 小字体);
            画详情标签(画笔, "名称", 菜单.快照名称 + (菜单.快照编辑字段 == 0 ? "│" : ""), 198, 正文字体, 小字体);
            画详情标签(画笔, "备注", 菜单.快照备注 + (菜单.快照编辑字段 == 1 ? "│" : ""), 242, 正文字体, 小字体);
            画详情标签(画笔, "空间", 格式化大小(节点.存档.文件字节数), 286, 正文字体, 小字体);
        }
        TextRenderer.DrawText(画笔, "Tab 切换名称/备注 · F5 保存说明", 小字体, new DrawingRectangle(124, 376, 264, 18), 存档次级色);
        if (string.IsNullOrWhiteSpace(菜单.提示))
        {
            画现代按钮(
                画笔,
                转换(游戏内菜单状态.快照说明按钮),
                "保存名称与备注",
                DrawingColor.FromArgb(255, 35, 47, 65),
                DrawingColor.White,
                小字体);
        }
        画现代按钮(画笔, 转换(游戏内菜单状态.存档主要按钮), "跳转", 存档强调色, DrawingColor.White, 加粗);
        画现代按钮(画笔, 转换(游戏内菜单状态.存档删除按钮), "删枝", DrawingColor.FromArgb(255, 58, 31, 38), DrawingColor.FromArgb(255, 255, 175, 185), 小字体);
        画现代按钮(画笔, 转换(游戏内菜单状态.存档返回按钮), "返回", DrawingColor.FromArgb(255, 35, 47, 65), DrawingColor.White, 小字体);
        if (!string.IsNullOrWhiteSpace(菜单.提示))
        {
            TextRenderer.DrawText(画笔, 菜单.提示, 小字体, new DrawingRectangle(400, 376, 208, 18), DrawingColor.FromArgb(255, 255, 194, 110), TextFormatFlags.Right | TextFormatFlags.EndEllipsis);
        }
    }

    private static void 画存档卡片(Graphics 画笔, 存档目录项 项, bool 选中, int 行, Font 字体, Font 小字体)
    {
        var y = 游戏内菜单状态.存档列表区域.Y + 行 * 游戏内菜单状态.存档行高;
        var 框 = new DrawingRectangle(游戏内菜单状态.存档列表区域.X, y, 游戏内菜单状态.存档列表区域.Width, 39);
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
        TextRenderer.DrawText(画笔, 标题, 字体, new DrawingRectangle(框.X + 13, y + 3, 174, 18), 正常 ? DrawingColor.White : DrawingColor.FromArgb(255, 255, 147, 158), TextFormatFlags.EndEllipsis);
        TextRenderer.DrawText(画笔, 进度, 小字体, new DrawingRectangle(框.X + 13, y + 20, 框.Width - 24, 15), 存档次级色, TextFormatFlags.EndEllipsis);
        var 右字 = 正常 ? 项.头!.创建时间.LocalDateTime.ToString("MM-dd HH:mm", CultureInfo.InvariantCulture) : "不可读取";
        TextRenderer.DrawText(画笔, 右字, 小字体, new DrawingRectangle(框.Right - 91, y + 3, 80, 18), 正常 ? DrawingColor.FromArgb(255, 197, 207, 221) : DrawingColor.FromArgb(255, 255, 147, 158), TextFormatFlags.Right | TextFormatFlags.EndEllipsis);
    }

    private static void 画存档详情(Graphics 画笔, 存档目录项 项, Font 字体, Font 小字体)
    {
        if (项.头 is null)
        {
            画详情标签(画笔, "状态", "无法读取", 154, 字体, 小字体, DrawingColor.FromArgb(255, 255, 147, 158));
            画详情标签(画笔, "文件", 项.文件名, 198, 字体, 小字体);
            画详情标签(画笔, "原因", 项.错误 ?? "文件内容损坏", 242, 字体, 小字体);
            TextRenderer.DrawText(画笔, "可以安全删除，读取时不会替换当前进度。", 小字体, new DrawingRectangle(414, 306, 178, 42), 存档次级色, TextFormatFlags.WordBreak);
            return;
        }

        var 头 = 项.头;
        画详情标签(画笔, "进度", 进度文字(头), 154, 字体, 小字体);
        画详情标签(画笔, "保存时间", 头.创建时间.LocalDateTime.ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture), 198, 字体, 小字体);
        画详情标签(画笔, "文件大小", 格式化大小(项.文件字节数), 242, 字体, 小字体);
        var 分支 = 头.父存档ID is Guid 父 ? $"分支 · {父.ToString("N")[..8]}" : "起始存档";
        画详情标签(画笔, "进度关系", 分支, 286, 字体, 小字体);
        画胶囊(画笔, new DrawingRectangle(414, 333, 66, 22), 头.状态摘要.战斗中 ? "战斗中" : "剧情中", 头.状态摘要.战斗中 ? DrawingColor.FromArgb(255, 224, 102, 96) : DrawingColor.FromArgb(255, 77, 188, 139), 小字体);
        TextRenderer.DrawText(画笔, "完整性已核对", 小字体, new DrawingRectangle(484, 334, 108, 20), DrawingColor.FromArgb(255, 124, 211, 166), TextFormatFlags.Right | TextFormatFlags.VerticalCenter);
    }

    private static void 画空详情(Graphics 画笔, 游戏状态? 状态, bool 是保存, Font 字体, Font 小字体)
    {
        if (是保存 && 状态 is not null)
        {
            画详情标签(画笔, "当前地点", 状态.R剧情场景.场所名, 154, 字体, 小字体);
            画详情标签(画笔, "当前进度", 状态.战场.进行中 ? $"战斗第 {状态.战场.回合} 回合" : "剧情场景", 198, 字体, 小字体);
            TextRenderer.DrawText(画笔, "新存档会保留旧进度，不会覆盖任何文件。", 小字体, new DrawingRectangle(414, 260, 178, 48), 存档次级色, TextFormatFlags.WordBreak);
        }
        else
        {
            TextRenderer.DrawText(画笔, "选择左侧存档后，这里会显示时间、进度、大小和完整性。", 小字体, new DrawingRectangle(414, 168, 178, 60), 存档次级色, TextFormatFlags.WordBreak);
        }
    }

    private static void 画详情标签(Graphics 画笔, string 标签, string 值, int y, Font 字体, Font 小字体, DrawingColor? 值颜色 = null)
    {
        TextRenderer.DrawText(画笔, 标签, 小字体, new DrawingRectangle(414, y, 178, 16), 存档次级色);
        TextRenderer.DrawText(画笔, 值, 字体, new DrawingRectangle(414, y + 16, 178, 23), 值颜色 ?? DrawingColor.White, TextFormatFlags.EndEllipsis | TextFormatFlags.VerticalCenter);
    }

    private static void 画胶囊(Graphics 画笔, DrawingRectangle 框, string 文字, DrawingColor 背景色, Font 字体)
    {
        画圆角面板(画笔, 框, 框.Height / 2, 背景色, 背景色);
        TextRenderer.DrawText(画笔, 文字, 字体, 框, DrawingColor.FromArgb(255, 17, 20, 25), TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
    }

    private static void 画现代按钮(Graphics 画笔, DrawingRectangle 框, string 文字, DrawingColor 背景色, DrawingColor 文字色, Font 字体)
    {
        using var 背景 = new SolidBrush(背景色);
        using var 边框 = new Pen(DrawingColor.FromArgb(120, DrawingColor.White));
        画笔.FillRectangle(背景, 框);
        画笔.DrawRectangle(边框, 框.X, 框.Y, 框.Width - 1, 框.Height - 1);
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
        if (菜单.页面分区选择位置 == 1)
        {
            画战场显示设置(画笔, 菜单, 字体);
            return;
        }

        var 音乐 = (int)Math.Round((状态?.音频.音乐音量 ?? 1) * 10);
        var 音效 = (int)Math.Round((状态?.音频.音效音量 ?? 1) * 10);
        画音量卡片(画笔, 0, 菜单.选择位置, "背景音乐", "剧情与战斗音乐", 音乐, 132, 字体);
        画音量卡片(画笔, 1, 菜单.选择位置, "游戏音效", "攻击、界面与提示音", 音效, 182, 字体);
        画圆角面板(画笔, new DrawingRectangle(156, 260, 436, 82), 4, DrawingColor.FromArgb(255, 20, 30, 47), DrawingColor.FromArgb(255, 38, 53, 74));
        using var 小字体 = 新现代字体(8.5f);
        TextRenderer.DrawText(画笔, "快捷操作", 字体, new DrawingRectangle(172, 271, 120, 20), DrawingColor.White, TextFormatFlags.VerticalCenter);
        TextRenderer.DrawText(画笔, "← → 调整音量　　↑ ↓ 选择项目　　Esc 返回\nF5 打开保存界面　　鼠标可点击场景人物和菜单", 小字体, new DrawingRectangle(172, 296, 402, 40), 存档次级色, TextFormatFlags.WordBreak);
        画底部按钮(画笔, null, null, "返回", 字体);
    }

    private static void 画战场显示设置(Graphics 画笔, 游戏内菜单状态 菜单, Font 字体)
    {
        var 设置 = 菜单.状态条设置;
        画战场显示卡片(
            画笔,
            0,
            菜单.选择位置,
            "状态条高度",
            $"可调范围 {战场状态条设置.最小高度}～{战场状态条设置.最大高度} 像素",
            $"{设置.每条高度} 像素",
            存档强调色,
            字体);
        画战场显示卡片(画笔, 1, 菜单.选择位置, "HP", "生命值状态条", 设置.显示HP ? "显示" : "隐藏", DrawingColor.FromArgb(255, 35, 225, 80), 字体);
        画战场显示卡片(画笔, 2, 菜单.选择位置, "MP", "法力值状态条", 设置.显示MP ? "显示" : "隐藏", DrawingColor.FromArgb(255, 255, 222, 34), 字体);
        画战场显示卡片(画笔, 3, 菜单.选择位置, "SP", "精神值状态条", 设置.显示SP ? "显示" : "隐藏", DrawingColor.FromArgb(255, 45, 142, 255), 字体);
        画战场显示卡片(画笔, 4, 菜单.选择位置, "经验", "升级经验状态条", 设置.显示经验 ? "显示" : "隐藏", DrawingColor.FromArgb(255, 255, 92, 190), 字体);
        using var 小字体 = 新现代字体(8.2f);
        TextRenderer.DrawText(
            画笔,
            "← → 调整　　回车切换显示/隐藏　　设置对所有存档生效",
            小字体,
            new DrawingRectangle(166, 382, 420, 18),
            存档次级色,
            TextFormatFlags.VerticalCenter);
        画底部按钮(画笔, null, null, "返回", 字体);
    }

    private static void 画战场显示卡片(
        Graphics 画笔,
        int 索引,
        int 当前,
        string 标题,
        string 说明,
        string 当前值,
        DrawingColor 标记色,
        Font 字体)
    {
        var 区域 = 游戏内菜单状态.设置项目区域(索引);
        var 框 = new DrawingRectangle(区域.X, 区域.Y, 区域.Width, 区域.Height);
        var 选中 = 索引 == 当前;
        画圆角面板(
            画笔,
            框,
            4,
            选中 ? DrawingColor.FromArgb(255, 37, 51, 72) : 存档卡片色,
            选中 ? 存档强调色 : DrawingColor.FromArgb(255, 38, 53, 74));
        using var 小字体 = 新现代字体(8.2f);
        using var 标记刷 = new SolidBrush(标记色);
        画笔.FillRectangle(标记刷, 框.X + 12, 框.Y + 10, 5, 24);
        TextRenderer.DrawText(画笔, 标题, 字体, new DrawingRectangle(框.X + 26, 框.Y + 3, 126, 20), DrawingColor.White, TextFormatFlags.VerticalCenter);
        TextRenderer.DrawText(画笔, 说明, 小字体, new DrawingRectangle(框.X + 26, 框.Y + 23, 190, 16), 存档次级色, TextFormatFlags.VerticalCenter);
        TextRenderer.DrawText(
            画笔,
            当前值,
            字体,
            new DrawingRectangle(框.Right - 126, 框.Y + 7, 106, 28),
            选中 ? 存档强调色 : DrawingColor.White,
            TextFormatFlags.Right | TextFormatFlags.VerticalCenter);
    }

    private static void 画音量卡片(Graphics 画笔, int 索引, int 当前, string 标题, string 说明, int 音量, int y, Font 字体)
    {
        var 选中 = 索引 == 当前;
        画圆角面板(画笔, new DrawingRectangle(156, y, 436, 48), 4, 选中 ? DrawingColor.FromArgb(255, 37, 51, 72) : 存档卡片色, 选中 ? 存档强调色 : DrawingColor.FromArgb(255, 38, 53, 74));
        using var 小字体 = 新现代字体(8.2f);
        TextRenderer.DrawText(画笔, 标题, 字体, new DrawingRectangle(172, y + 5, 130, 20), DrawingColor.White, TextFormatFlags.VerticalCenter);
        TextRenderer.DrawText(画笔, 说明, 小字体, new DrawingRectangle(172, y + 25, 140, 16), 存档次级色, TextFormatFlags.VerticalCenter);
        for (var i = 0; i < 10; i += 1)
        {
            var 色 = i < 音量 ? 存档强调色 : DrawingColor.FromArgb(255, 48, 61, 80);
            using var 刷 = new SolidBrush(色);
            画笔.FillRectangle(刷, 322 + i * 19, y + 16, 14, 12);
        }
        TextRenderer.DrawText(画笔, $"{音量}/10", 字体, new DrawingRectangle(536, y + 6, 40, 30), 选中 ? 存档强调色 : DrawingColor.White, TextFormatFlags.Right | TextFormatFlags.VerticalCenter);
    }

    private static void 画部队页(
        Graphics 画笔,
        游戏状态? 状态,
        DATA字段表? 数据,
        IReadOnlyList<DATA基础物品>? 物品,
        游戏内菜单状态 菜单,
        Font 字体)
    {
        var 队伍 = 状态?.队伍与人物.人物
            .Where(人物 => 人物.加入状态 == 人物加入状态.已加入)
            .Select(人物 => 人物.静态人物号)
            .ToArray() ?? [];
        if (状态 is null || 队伍.Length == 0)
        {
            画空状态(画笔, "当前没有队伍成员", "剧情推进后，已加入的人物会显示在这里。", 字体);
            return;
        }

        var 位置 = Math.Clamp(菜单.人物选择位置, 0, 队伍.Length - 1);
        var 人物 = 状态.队伍与人物.人物[队伍[位置]];
        using var 人名字体 = 新现代字体(14, FontStyle.Bold);
        using var 小字体 = 新现代字体(8.5f);
        画圆角面板(画笔, new DrawingRectangle(150, 132, 150, 220), 4, 存档卡片色, DrawingColor.FromArgb(255, 38, 53, 74));
        TextRenderer.DrawText(画笔, "当前成员", 小字体, new DrawingRectangle(164, 146, 122, 18), 存档次级色);
        TextRenderer.DrawText(画笔, 人物.姓名, 人名字体, new DrawingRectangle(164, 168, 122, 30), DrawingColor.White, TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis);
        TextRenderer.DrawText(画笔, $"等级 {人物.等级}　经验 {人物.经验}", 小字体, new DrawingRectangle(164, 201, 122, 18), 存档次级色, TextFormatFlags.EndEllipsis);
        画数值徽章(画笔, "HP", 人物.长期HP, 164, 232, 小字体);
        画数值徽章(画笔, "MP", 人物.长期MP, 230, 232, 小字体);
        TextRenderer.DrawText(画笔, $"成员位置　{位置 + 1} / {队伍.Length}", 小字体, new DrawingRectangle(164, 282, 122, 20), DrawingColor.FromArgb(255, 218, 225, 236));
        TextRenderer.DrawText(画笔, "使用左右方向键，或点击下方按钮切换成员。", 小字体, new DrawingRectangle(164, 310, 122, 34), 存档次级色, TextFormatFlags.WordBreak);

        if (菜单.页面分区选择位置 == 1)
        {
            画能力详情(画笔, 人物, 字体, 小字体);
            画底部按钮(画笔, "上一个", "下一个", "返回", 字体);
            return;
        }

        画圆角面板(画笔, new DrawingRectangle(312, 132, 280, 88), 4, 存档卡片色, DrawingColor.FromArgb(255, 38, 53, 74));
        TextRenderer.DrawText(画笔, "人物能力", 字体, new DrawingRectangle(326, 142, 120, 20), DrawingColor.White);
        TextRenderer.DrawText(画笔, $"武力 {人物.武力}　统帅 {人物.统帅}　智力 {人物.智力}\n敏捷 {人物.敏捷}　士气 {人物.士气}", 小字体, new DrawingRectangle(326, 169, 250, 42), DrawingColor.FromArgb(255, 218, 225, 236), TextFormatFlags.WordBreak);
        画圆角面板(画笔, new DrawingRectangle(312, 230, 280, 122), 4, 存档卡片色, DrawingColor.FromArgb(255, 38, 53, 74));
        if (菜单.装备阶段 == 部队装备操作阶段.选择仓库物品)
        {
            TextRenderer.DrawText(画笔, "选择仓库装备", 字体, new DrawingRectangle(326, 238, 160, 20), DrawingColor.White);
            var 候选 = 取得可装备仓库项(状态, 数据, 菜单, 人物);
            var 起始 = Math.Clamp(菜单.滚动位置, 0, Math.Max(0, 候选.Length));
            for (var 行 = 0; 行 < 4 && 起始 + 行 <= 候选.Length; 行 += 1)
            {
                var 索引 = 起始 + 行;
                var 选中 = 索引 == 菜单.选择位置;
                var y = 262 + 行 * 21;
                if (选中)
                {
                    using var 选中刷 = new SolidBrush(DrawingColor.FromArgb(255, 37, 51, 72));
                    画笔.FillRectangle(选中刷, 322, y, 258, 19);
                }
                var 文字 = 索引 == 0
                    ? "卸下当前装备"
                    : $"{物品名(候选[索引 - 1].物品号, 物品)}　Lv.{候选[索引 - 1].等级}　经验 {候选[索引 - 1].经验}";
                TextRenderer.DrawText(画笔, 文字, 小字体, new DrawingRectangle(328, y, 246, 19), 选中 ? DrawingColor.White : DrawingColor.FromArgb(255, 218, 225, 236), TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis);
            }
        }
        else
        {
            TextRenderer.DrawText(画笔, "当前装备", 字体, new DrawingRectangle(326, 240, 120, 20), DrawingColor.White);
            var 装备 = new[]
            {
                ("武器", 人物.武器),
                ("防具", 人物.防具),
                ("辅助", 人物.辅助),
            };
            for (var 槽 = 0; 槽 < 装备.Length; 槽 += 1)
            {
                var y = 264 + 槽 * 24;
                var 选中 = 菜单.装备阶段 == 部队装备操作阶段.选择槽位
                    && 菜单.选择位置 == 槽;
                if (选中)
                {
                    using var 选中刷 = new SolidBrush(DrawingColor.FromArgb(255, 37, 51, 72));
                    画笔.FillRectangle(选中刷, 322, y, 258, 21);
                }
                TextRenderer.DrawText(
                    画笔,
                    $"{装备[槽].Item1}　{物品名(装备[槽].Item2.物品号, 物品)}　Lv.{装备[槽].Item2.等级}  经验 {装备[槽].Item2.经验}",
                    小字体,
                    new DrawingRectangle(328, y, 246, 21),
                    选中 ? DrawingColor.White : DrawingColor.FromArgb(255, 218, 225, 236),
                    TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis);
            }
            var 招式 = 人物.已学招式.Count == 0 ? "无" : string.Join("、", 人物.已学招式.Select(项 => 项.招式号));
            TextRenderer.DrawText(画笔, $"招式：{招式}", 小字体, new DrawingRectangle(326, 336, 250, 14), 存档次级色, TextFormatFlags.EndEllipsis);
        }

        var 左按钮 = 菜单.装备阶段 == 部队装备操作阶段.浏览人物 ? "上一个" : "确认";
        var 中按钮 = 菜单.装备阶段 == 部队装备操作阶段.浏览人物 ? "下一个" : null;
        画底部按钮(画笔, 左按钮, 中按钮, 菜单.装备阶段 == 部队装备操作阶段.浏览人物 ? "返回" : "上一步", 字体);
    }

    private static void 画能力详情(
        Graphics 画笔,
        人物运行状态 人物,
        Font 字体,
        Font 小字体)
    {
        画圆角面板(画笔, new DrawingRectangle(312, 132, 280, 220), 4, 存档卡片色, DrawingColor.FromArgb(255, 38, 53, 74));
        TextRenderer.DrawText(画笔, "人物能力", 字体, new DrawingRectangle(326, 144, 120, 22), DrawingColor.White);
        TextRenderer.DrawText(画笔, $"武力　{人物.武力}\n统帅　{人物.统帅}\n智力　{人物.智力}\n敏捷　{人物.敏捷}\n士气　{人物.士气}", 字体, new DrawingRectangle(326, 176, 112, 142), DrawingColor.FromArgb(255, 218, 225, 236), TextFormatFlags.WordBreak);
        TextRenderer.DrawText(画笔, $"HP　{人物.长期HP}\nMP　{人物.长期MP}\n等级　{人物.等级}\n经验　{人物.经验}", 字体, new DrawingRectangle(454, 176, 118, 112), DrawingColor.FromArgb(255, 218, 225, 236), TextFormatFlags.WordBreak);
        var 招式 = 人物.已学招式.Count == 0 ? "无" : string.Join("、", 人物.已学招式.Select(项 => 项.招式号));
        TextRenderer.DrawText(画笔, $"已学招式：{招式}", 小字体, new DrawingRectangle(326, 316, 246, 24), 存档次级色, TextFormatFlags.EndEllipsis | TextFormatFlags.VerticalCenter);
    }

    private static 装备实例状态[] 取得可装备仓库项(
        游戏状态 状态,
        DATA字段表? 数据,
        游戏内菜单状态 菜单,
        人物运行状态 人物)
    {
        if (数据 is null)
        {
            return [];
        }

        var 槽位 = (装备槽位)Math.Clamp(菜单.装备槽选择位置, 0, 2);
        return 状态.背包和金钱.装备实例
            .Where(项 => 项.物品号 >= 0
                && 项.物品号 < 数据.基础物品.Count
                && 当前版本装备与商店规则.取得装备槽位(数据.基础物品[项.物品号]) == 槽位
                && 当前版本装备与商店规则.可以装备(数据, 人物.职业号, 项.物品号))
            .OrderBy(项 => 项.物品号)
            .ThenBy(项 => 项.等级)
            .ThenBy(项 => 项.经验)
            .ToArray();
    }

    private static void 画数值徽章(Graphics 画笔, string 标签, long 值, int x, int y, Font 字体)
    {
        画圆角面板(画笔, new DrawingRectangle(x, y, 64, 34), 4, DrawingColor.FromArgb(255, 14, 23, 38), DrawingColor.FromArgb(255, 45, 60, 80));
        TextRenderer.DrawText(画笔, 标签, 字体, new DrawingRectangle(x + 5, y + 2, 23, 28), 存档次级色, TextFormatFlags.VerticalCenter);
        TextRenderer.DrawText(画笔, 值.ToString(CultureInfo.InvariantCulture), 字体, new DrawingRectangle(x + 24, y + 2, 34, 28), DrawingColor.White, TextFormatFlags.Right | TextFormatFlags.VerticalCenter);
    }

    private static void 画背包页(Graphics 画笔, 游戏状态? 状态, IReadOnlyList<DATA基础物品>? 全物品, 游戏内菜单状态 菜单, Font 字体)
    {
        var 物品 = 状态?.背包和金钱.物品.Where(项 => 项.数量 > 0).OrderBy(项 => 项.物品号).ToArray() ?? [];
        画工作台角标(画笔, new DrawingRectangle(446, 126, 132, 24), $"金钱  {状态?.背包和金钱.金钱 ?? 0}", 字体);
        画列表(画笔, 物品.Length, 菜单, 146, 8, 索引 =>
        {
            var 项 = 物品[索引];
            var 名称 = 全物品?.FirstOrDefault(物 => 物.物品号 == 项.物品号)?.名称 ?? $"物品{项.物品号}";
            return $"{名称}　　　　　　　　　持有 ×{项.数量}";
        }, 字体);
        if (物品.Length == 0)
        {
            画空状态(画笔, "背包是空的", "剧情奖励和购买的物品会出现在这里。", 字体);
        }
        画底部按钮(画笔, null, null, "返回", 字体);
    }

    private static void 画人物情报(Graphics 画笔, 游戏状态? 状态, DATA字段表? 数据, 游戏内菜单状态 菜单, Font 字体)
    {
        var 人物 = 状态?.队伍与人物.人物.Where(项 => 项.加入状态 != 人物加入状态.未加入).ToArray() ?? [];
        if (人物.Length == 0)
        {
            画空状态(画笔, "还没有人物情报", "遇到或加入队伍的人物会出现在这里。", 字体);
            画底部按钮(画笔, null, null, "返回", 字体);
            return;
        }

        using var 小字体 = 新现代字体(8.5f);
        var 起始 = Math.Clamp(菜单.滚动位置, 0, Math.Max(0, 人物.Length - 1));
        for (var 行 = 0; 行 < 6 && 起始 + 行 < 人物.Length; 行 += 1)
        {
            var 索引 = 起始 + 行;
            var 项 = 人物[索引];
            var y = 132 + 行 * 36;
            var 选中 = 索引 == 菜单.选择位置;
            画圆角面板(画笔, new DrawingRectangle(150, y, 176, 31), 4, 选中 ? DrawingColor.FromArgb(255, 37, 51, 72) : 存档卡片色, 选中 ? 存档强调色 : DrawingColor.FromArgb(255, 31, 44, 63));
            TextRenderer.DrawText(画笔, 项.姓名, 字体, new DrawingRectangle(162, y, 82, 31), DrawingColor.White, TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis);
            TextRenderer.DrawText(画笔, $"Lv.{项.等级}", 小字体, new DrawingRectangle(246, y, 34, 31), 存档次级色, TextFormatFlags.VerticalCenter);
            TextRenderer.DrawText(画笔, 项.加入状态.ToString(), 小字体, new DrawingRectangle(278, y, 38, 31), 选中 ? DrawingColor.FromArgb(255, 139, 202, 255) : 存档次级色, TextFormatFlags.Right | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis);
        }

        var 当前 = 人物[Math.Clamp(菜单.选择位置, 0, 人物.Length - 1)];
        画圆角面板(画笔, new DrawingRectangle(338, 132, 254, 211), 4, 存档卡片色, DrawingColor.FromArgb(255, 38, 53, 74));
        using var 名称字体 = 新现代字体(13, FontStyle.Bold);
        TextRenderer.DrawText(画笔, 当前.姓名, 名称字体, new DrawingRectangle(354, 145, 142, 28), DrawingColor.White, TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis);
        画胶囊(画笔, new DrawingRectangle(502, 148, 72, 22), 当前.加入状态.ToString(), DrawingColor.FromArgb(255, 77, 188, 139), 小字体);
        TextRenderer.DrawText(画笔, $"等级 {当前.等级}　经验 {当前.经验}　职业编号 {当前.职业号}", 小字体, new DrawingRectangle(354, 182, 220, 20), 存档次级色, TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis);
        画数值徽章(画笔, "HP", 当前.长期HP, 354, 214, 小字体);
        画数值徽章(画笔, "MP", 当前.长期MP, 424, 214, 小字体);
        TextRenderer.DrawText(画笔, "基础能力", 小字体, new DrawingRectangle(354, 266, 90, 18), 存档次级色);
        TextRenderer.DrawText(画笔, $"武力 {当前.武力}　统帅 {当前.统帅}　智力 {当前.智力}\n敏捷 {当前.敏捷}　士气 {当前.士气}", 字体, new DrawingRectangle(354, 287, 220, 44), DrawingColor.FromArgb(255, 218, 225, 236), TextFormatFlags.WordBreak);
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
                : "未获得　尚未发现";
        }, 字体);
        画底部按钮(画笔, null, null, "返回", 字体);
    }

    private static void 画列表(Graphics 画笔, int 数量, 游戏内菜单状态 菜单, int y, int 行数, Func<int, string> 文字, Font 字体)
    {
        var 起始 = Math.Clamp(菜单.滚动位置, 0, Math.Max(0, 数量 - 1));
        var 步长 = 行数 >= 9 ? 27 : 29;
        for (var 行 = 0; 行 < 行数 && 起始 + 行 < 数量; 行 += 1)
        {
            var 索引 = 起始 + 行;
            var 框 = new DrawingRectangle(156, y + 行 * 步长, 436, 步长 - 2);
            var 选中 = 索引 == 菜单.选择位置;
            画圆角面板(画笔, 框, 5, 选中 ? DrawingColor.FromArgb(255, 37, 51, 72) : 存档卡片色, 选中 ? 存档强调色 : DrawingColor.FromArgb(255, 31, 44, 63));
            TextRenderer.DrawText(画笔, 文字(索引), 字体, new DrawingRectangle(框.X + 10, 框.Y, 框.Width - 20, 框.Height), 选中 ? DrawingColor.White : DrawingColor.FromArgb(255, 218, 225, 236), TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis);
        }
    }

    private static void 画底部提示(Graphics 画笔, string 文字, Font 字体) =>
        TextRenderer.DrawText(画笔, 文字, 字体, new DrawingRectangle(156, 416, 436, 20), DrawingColor.DimGray, TextFormatFlags.Right);

    private static void 画底部按钮(Graphics 画笔, string? 主要, string? 次要, string 返回, Font 字体)
    {
        if (主要 is not null)
        {
            var 危险 = 主要.Contains("确认", StringComparison.Ordinal);
            画现代按钮(画笔, 转换(游戏内菜单状态.页面主要按钮), 主要, 危险 ? DrawingColor.FromArgb(255, 111, 42, 52) : 存档强调色, DrawingColor.White, 字体);
        }
        if (次要 is not null) 画现代按钮(画笔, 转换(游戏内菜单状态.页面次要按钮), 次要, DrawingColor.FromArgb(255, 35, 47, 65), DrawingColor.White, 字体);
        画现代按钮(画笔, 转换(游戏内菜单状态.页面返回按钮), 返回, DrawingColor.FromArgb(255, 35, 47, 65), DrawingColor.White, 字体);
    }

    private static void 画退出确认(Graphics 画笔, Font 字体, Font 小字体)
    {
        using var 图标刷 = new SolidBrush(DrawingColor.FromArgb(255, 111, 42, 52));
        画笔.FillEllipse(图标刷, 330, 142, 82, 82);
        using var 大字 = 新现代字体(27, FontStyle.Bold);
        using var 确认标题字体 = 新现代字体(13, FontStyle.Bold);
        TextRenderer.DrawText(画笔, "！", 大字, new DrawingRectangle(330, 142, 82, 82), DrawingColor.White, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
        TextRenderer.DrawText(画笔, "返回标题画面？", 确认标题字体, new DrawingRectangle(228, 240, 286, 30), DrawingColor.White, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
        TextRenderer.DrawText(画笔, "没有保存的进度会丢失。建议先返回游戏保存。", 小字体, new DrawingRectangle(210, 278, 322, 42), 存档次级色, TextFormatFlags.HorizontalCenter | TextFormatFlags.WordBreak);
    }

    private static void 画空状态(Graphics 画笔, string 标题, string 说明, Font 字体)
    {
        using var 小字体 = 新现代字体(8.5f);
        TextRenderer.DrawText(画笔, 标题, 字体, new DrawingRectangle(170, 210, 410, 28), DrawingColor.White, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
        TextRenderer.DrawText(画笔, 说明, 小字体, new DrawingRectangle(170, 242, 410, 38), 存档次级色, TextFormatFlags.HorizontalCenter | TextFormatFlags.WordBreak);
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
        游戏内菜单页.战前大厅 => "战前大厅",
        游戏内菜单页.选择出战 => "选择出战人物",
        游戏内菜单页.商店买入 => "购买物品",
        游戏内菜单页.商店卖出 => "出售物品",
        游戏内菜单页.退出确认 => "返回标题画面",
        _ => "",
    };

    private static string 页面说明(游戏内菜单页 页) => 页 switch
    {
        游戏内菜单页.系统设置 => "调整声音和战场状态条；战场显示设置对所有存档生效",
        游戏内菜单页.部队装备 => "查看当前队伍成员、能力、装备和已经学会的招式",
        游戏内菜单页.背包物品 => "查看当前持有的物品数量与金钱",
        游戏内菜单页.人物情报 => "浏览已经加入或离开过队伍的人物资料",
        游戏内菜单页.宝物图鉴 => "记录已经发现的宝物，未获得条目保持隐藏",
        游戏内菜单页.战前大厅 => "出战、换装、购买和出售都从这里进入",
        游戏内菜单页.选择出战 => "强制人物不能取消，禁止人物不能选择；人数满足后可以确认",
        游戏内菜单页.商店买入 => "方向键选择商品，左右键调整数量",
        游戏内菜单页.商店卖出 => "方向键选择物品，左右键调整数量",
        游戏内菜单页.退出确认 => "返回标题画面前，请确认当前进度已经保存",
        _ => "",
    };

    private static string[] 页面分区(游戏内菜单页 页) => 页 switch
    {
        游戏内菜单页.系统设置 => ["声音", "战场显示"],
        游戏内菜单页.部队装备 => ["成员", "能力", "装备"],
        游戏内菜单页.背包物品 => ["物品", "金钱"],
        游戏内菜单页.人物情报 => ["名单", "资料", "能力"],
        游戏内菜单页.宝物图鉴 => ["图鉴", "发现进度"],
        游戏内菜单页.战前大厅 => ["大厅", "编成", "交易"],
        游戏内菜单页.选择出战 => ["人物", "出战确认"],
        游戏内菜单页.商店买入 => ["商品", "购买数量"],
        游戏内菜单页.商店卖出 => ["持有物", "出售数量"],
        游戏内菜单页.退出确认 => ["返回标题", "保存提醒"],
        _ => ["当前页面"],
    };

    private static string 页面角标(游戏状态? 状态, IReadOnlyList<DATA基础物品>? 物品, 游戏内菜单页 页) => 页 switch
    {
        游戏内菜单页.系统设置 => "游戏设置",
        游戏内菜单页.部队装备 => $"成员 {状态?.队伍与人物.人物.Count(人物 => 人物.加入状态 == 人物加入状态.已加入) ?? 0} 人",
        游戏内菜单页.背包物品 => $"物品 {状态?.背包和金钱.物品.Count(项 => 项.数量 > 0) ?? 0} 种",
        游戏内菜单页.人物情报 => $"人物 {状态?.队伍与人物.人物.Count(项 => 项.加入状态 != 人物加入状态.未加入) ?? 0} 名",
        游戏内菜单页.宝物图鉴 => 宝物进度(状态, 物品),
        游戏内菜单页.战前大厅 => "四项功能",
        游戏内菜单页.选择出战 => "阵容",
        游戏内菜单页.商店买入 or 游戏内菜单页.商店卖出 => $"金钱 {状态?.背包和金钱.金钱 ?? 0}",
        游戏内菜单页.退出确认 => "危险操作",
        _ => "",
    };

    private static string 宝物进度(游戏状态? 状态, IReadOnlyList<DATA基础物品>? 物品)
    {
        var 持有 = 状态?.背包和金钱.物品.Where(项 => 项.数量 > 0).Select(项 => 项.物品号).ToHashSet() ?? [];
        var 宝物 = 物品?.Where(项 => 项.宝物图鉴标记 != 0).ToArray() ?? [];
        return $"发现 {宝物.Count(项 => 持有.Contains(项.物品号))} / {宝物.Length}";
    }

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

    private static string 物品名(int? 编号, IReadOnlyList<DATA基础物品>? 物品) =>
        编号 is not int 实际编号
            ? "无"
            : 物品?.FirstOrDefault(项 => 项.物品号 == 实际编号)?.名称 ?? $"物品{实际编号}";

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

    private static Font 新字体(float 大小, FontStyle 样式 = FontStyle.Regular) => new("Microsoft YaHei UI", 大小, 样式, GraphicsUnit.Point);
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
