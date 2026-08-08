using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Globalization;
using System.Runtime.InteropServices;
using System.Windows.Forms;
using 引擎.核心.状态;
using 引擎.战斗;
using DrawingColor = System.Drawing.Color;
using DrawingRectangle = System.Drawing.Rectangle;

namespace 引擎.表现.MonoGame;

public enum 战场菜单页面
{
    主菜单,
    招式,
    道具,
    交换,
    绝技,
}

public sealed record 战场菜单显示项(
    string 名称,
    string 图标,
    bool 可用,
    string? 效果 = null,
    string? 消耗 = null);

public sealed record 战场菜单显示状态(
    战场菜单页面 页面,
    IReadOnlyList<战场菜单显示项> 项目,
    int 当前选择,
    int 当前MP,
    int 最大MP);

public sealed record 战场攻击预览显示状态(
    string 行动者姓名,
    string 目标姓名,
    坐标 目标坐标,
    int 目标当前HP,
    int 目标最大HP,
    int 预计伤害,
    int 命中率);

public sealed record 战斗表现显示状态(
    战斗表现事件状态? 事件,
    bool 显示主目标伤害数字,
    IReadOnlyList<int> 显示副目标伤害数字,
    int 资料目标索引,
    雷具目标表现状态? 雷具目标 = null);

public enum 战斗阻塞提示类型
{
    普通文字,
    招式名称,
    原版模式2公告,
    人物升级,
    装备升级公告,
    装备升级,
}

public sealed record 装备升级能力变化显示状态(
    string 能力名称,
    int 原能力,
    int 新能力);

public sealed record 装备升级提示显示状态(
    int 物品号,
    int 图标号,
    string 物品名称,
    string 人物名称,
    int 新等级,
    IReadOnlyList<装备升级能力变化显示状态> 能力变化);

public sealed record 战斗阻塞提示显示状态(
    string 文字,
    int 人物号,
    bool 显示人物头像,
    战斗阻塞提示类型 类型 = 战斗阻塞提示类型.普通文字,
    装备升级提示显示状态? 装备升级 = null,
    int 战场记录号 = -1,
    坐标? 说话人物坐标 = null,
    bool 头像在左 = true);

public sealed record 战斗台词布局(
    DrawingRectangle 头像框,
    DrawingRectangle 文字框);

public static class 战场界面画面工厂
{
    public const int 攻击者资料目标索引 = -2;
    private const int 主菜单项高 = 29;
    private const int 子菜单项高 = 28;
    private static readonly string[] 当前版本职业名称 =
    [
        "游侠", "少侠", "大侠", "武僧", "高僧", "方丈", "帮众", "长老", "帮主", "刀手",
        "刀客", "刀霸", "飞狐侠", "血刀客", "采花贼", "教众", "护法", "教主", "剑手", "剑客",
        "剑侠", "神雕侠", "酒剑仙", "少镖头", "玉女", "侠女", "圣女", "世子", "郡主", "丹青",
        "郎中", "药王", "神医", "道姑", "师太", "赤炼仙", "道童", "道长", "道尊", "杀手",
        "毒手", "魔仙", "行僧", "番僧", "神僧", "隐士", "掌门", "剑圣", "恶人", "怪侠",
        "刀神", "官兵", "都统", "王汗", "庄主", "岛主", "宗主", "武当侠", "全真子", "中神通",
        "东邪", "西毒", "南僧", "北丐", "国师", "百姓", "怪物", "铜人", "毒物", "五毒教主",
        "少庄主", "玉箫女", "金蛇君", "摩天侠", "毒仙", "段氏", "南慕容", "神仙姐姐", "火器手", "老顽童",
    ];

    public static string 取得当前版本职业名称(int 职业号) =>
        职业号 >= 0 && 职业号 < 当前版本职业名称.Length
            ? 当前版本职业名称[职业号]
            : $"职业{职业号}";

    public static 战斗台词布局 计算原版战斗台词布局(
        战场视口布局 视口,
        坐标 说话人物坐标,
        bool 头像在左)
    {
        const int 边距 = 24;
        const int 头像宽 = 128;
        const int 头像高 = 160;
        const int 文字框高 = 104;
        const int 交叠 = 4;
        var (_, 人物Y, _, 人物高) = 视口.地图格转画布矩形(说话人物坐标);
        var 放在上方 = 人物Y + 人物高 / 2 > (视口.画布Y + 视口.画布高 / 2);
        var 头像Y = 放在上方
            ? 视口.画布Y + 边距
            : 视口.总画布高 - 头像高 - 边距;
        var 文字框Y = 放在上方
            ? 头像Y
            : 视口.总画布高 - 文字框高 - 边距;
        var 头像X = 头像在左
            ? 边距
            : 视口.总画布宽 - 头像宽 - 边距;
        var 文字框X = 头像在左
            ? 头像X + 头像宽 - 交叠
            : 边距;
        var 文字框右 = 头像在左
            ? 视口.总画布宽 - 边距
            : 头像X + 交叠;
        return new 战斗台词布局(
            new DrawingRectangle(头像X, 头像Y, 头像宽, 头像高),
            new DrawingRectangle(
                文字框X,
                文字框Y,
                Math.Max(240, 文字框右 - 文字框X),
                文字框高));
    }
    private static readonly string[] 当前版本地形名称 =
    [
        "平原", "草原", "树林", "荒地", "山地", "岩山", "山崖", "雪原", "桥梁", "浅滩",
        "沼泽", "池塘", "小河", "大河", "栅栏", "城墙", "城内", "城门", "城池", "关隘",
        "鹿砦", "村庄", "兵营", "民居", "宝物库", "水池", "火", "船", "祭坛", "地下",
    ];

    // 原引擎sub_451DBD不是做真正的半透明混合，而是在48×48格子里
    // 只画“横纵奇偶相同”的一半像素。蓝色使用当前战场调色板60号，
    // 红色使用40号；当前0号调色板按原程序量化后分别是这两个颜色。
    public static DrawingColor 原版移动范围色 { get; } = DrawingColor.FromArgb(255, 0, 0, 192);
    public static DrawingColor 原版攻击范围色 { get; } = DrawingColor.FromArgb(255, 240, 0, 0);

    public static 已解码画面 建立(
        游戏状态 状态,
        战场视口布局 视口,
        模组表现资源库 资源库,
        战场菜单显示状态? 行动菜单 = null,
        IReadOnlyList<坐标>? 可移动格 = null,
        IReadOnlyList<坐标>? 可选目标格 = null,
        string? 战斗消息 = null,
        战场攻击预览显示状态? 攻击预览 = null,
        战场状态条设置? 状态条设置 = null,
        战斗表现显示状态? 战斗表现 = null,
        战斗阻塞提示显示状态? 阻塞提示 = null)
    {
        using var 位图 = new Bitmap(
            视口.总画布宽,
            视口.总画布高,
            PixelFormat.Format32bppArgb);
        using var 画笔 = Graphics.FromImage(位图);
        画笔.Clear(DrawingColor.Transparent);
        绘制选择(画笔, 状态, 视口);
        绘制单位血条(
            画笔,
            状态,
            视口,
            资源库,
            (状态条设置 ?? 战场状态条设置.默认).标准化());
        绘制战斗表现(画笔, 状态, 视口, 资源库, 战斗表现);
        绘制状态栏(画笔, 状态, 视口, 战斗消息);
        绘制攻击预览(画笔, 视口, 攻击预览);
        绘制行动菜单(画笔, 状态, 视口, 行动菜单);
        if (攻击预览 is null && 战斗表现 is null)
        {
            绘制光标人物资料(画笔, 状态, 视口, 资源库);
        }
        绘制胜负(画笔, 状态, 视口);
        绘制阻塞提示(画笔, 状态, 视口, 资源库, 阻塞提示);
        return 转为画面(位图);
    }

    private static void 绘制阻塞提示(
        Graphics 画笔,
        游戏状态 状态,
        战场视口布局 视口,
        模组表现资源库 资源库,
        战斗阻塞提示显示状态? 提示)
    {
        if (提示 is null)
        {
            return;
        }

        if (提示 is { 类型: 战斗阻塞提示类型.装备升级, 装备升级: { } 装备升级 })
        {
            绘制装备升级提示(画笔, 状态, 视口, 资源库, 装备升级);
            return;
        }

        if (提示.类型 is 战斗阻塞提示类型.招式名称
            or 战斗阻塞提示类型.原版模式2公告
            or 战斗阻塞提示类型.人物升级
            or 战斗阻塞提示类型.装备升级公告)
        {
            绘制原版模式2公告(画笔, 视口, 提示.文字);
            return;
        }

        const int 边距 = 24;
        var 布局 = 提示.显示人物头像 && 提示.说话人物坐标 is { } 说话人物坐标
            ? 计算原版战斗台词布局(视口, 说话人物坐标, 提示.头像在左)
            : new 战斗台词布局(
                new DrawingRectangle(
                    边距,
                    Math.Max(战场视口布局.战斗顶部界面高, 视口.总画布高 - 160 - 边距),
                    128,
                    160),
                new DrawingRectangle(
                    提示.显示人物头像 ? 148 : 边距,
                    视口.总画布高 - 104 - 边距,
                    Math.Max(240, 视口.总画布宽 - (提示.显示人物头像 ? 148 : 边距) - 边距),
                    104));
        var 头像框 = 布局.头像框;
        var 文字框 = 布局.文字框;

        using var 背景 = new SolidBrush(DrawingColor.FromArgb(244, 248, 248, 248));
        using var 边框 = new Pen(DrawingColor.FromArgb(255, 24, 24, 24), 2);
        using var 字体 = new Font("SimSun", 18, FontStyle.Bold, GraphicsUnit.Pixel);
        画笔.FillRectangle(背景, 文字框);
        画笔.DrawRectangle(边框, 文字框);
        TextRenderer.DrawText(
            画笔,
            提示.文字,
            字体,
            new DrawingRectangle(文字框.X + 22, 文字框.Y + 18, 文字框.Width - 44, 58),
            DrawingColor.Black,
            TextFormatFlags.Left | TextFormatFlags.Top | TextFormatFlags.WordBreak | TextFormatFlags.NoPadding);

        if (!提示.显示人物头像)
        {
            return;
        }

        using var 头像 = 转为位图(资源库.读取战斗人物头像(提示.人物号, 状态.战场.地图号));
        var 原插值 = 画笔.InterpolationMode;
        var 原像素偏移 = 画笔.PixelOffsetMode;
        画笔.InterpolationMode = InterpolationMode.NearestNeighbor;
        画笔.PixelOffsetMode = PixelOffsetMode.Half;
        画笔.DrawImage(头像, 头像框);
        画笔.InterpolationMode = 原插值;
        画笔.PixelOffsetMode = 原像素偏移;
    }

    private static void 绘制原版模式2公告(
        Graphics 画笔,
        战场视口布局 视口,
        string 文字)
    {
        // 0x42F433按GBK字节数折成每块48像素，最少两块；高度固定48。
        var 字节数 = 文字.Sum(字符 => 字符 <= 0x7F ? 1 : 2);
        var 半字节数 = (字节数 + 1) / 2;
        var 商 = 半字节数 / 3;
        var 余数 = 半字节数 % 3;
        var 块数 = 余数 switch
        {
            0 or 1 => Math.Max(2, 商 + 1),
            _ => 商 == 0 ? 2 : 商 + 2,
        };
        var 文字偏移 = 余数 switch
        {
            0 => 24,
            1 => 16,
            _ => 32,
        };
        var 宽 = 48 * 块数;
        const int 高 = 48;
        var x = (视口.总画布宽 - 宽) / 2;
        var y = 视口.总画布高 / 2 - 48;
        using var 背景 = new SolidBrush(DrawingColor.FromArgb(248, 240, 240, 232));
        using var 外框 = new Pen(DrawingColor.FromArgb(255, 24, 24, 24), 2);
        using var 内框 = new Pen(DrawingColor.FromArgb(255, 112, 112, 104), 1);
        using var 字体 = new Font("SimSun", 14, FontStyle.Bold, GraphicsUnit.Pixel);
        画笔.FillRectangle(背景, x, y, 宽, 高);
        画笔.DrawRectangle(外框, x, y, 宽, 高);
        画笔.DrawRectangle(内框, x + 3, y + 3, 宽 - 6, 高 - 6);
        TextRenderer.DrawText(
            画笔,
            文字,
            字体,
            new DrawingRectangle(x + 文字偏移, y + 16, 宽 - 文字偏移 - 8, 18),
            DrawingColor.Black,
            TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);
    }

    private static void 绘制装备升级提示(
        Graphics 画笔,
        游戏状态 状态,
        战场视口布局 视口,
        模组表现资源库 资源库,
        装备升级提示显示状态 提示)
    {
        // 原版0x4083C6固定使用240×96，并放在战场画布中央。
        const int 宽 = 240;
        const int 高 = 96;
        var x = (视口.总画布宽 - 宽) / 2;
        var y = (视口.总画布高 - 高) / 2;
        var 框 = new DrawingRectangle(x, y, 宽, 高);

        using var 背景 = new SolidBrush(DrawingColor.FromArgb(248, 240, 240, 232));
        using var 外框 = new Pen(DrawingColor.FromArgb(255, 24, 24, 24), 2);
        using var 内框 = new Pen(DrawingColor.FromArgb(255, 112, 112, 104), 1);
        using var 正文字体 = new Font("SimSun", 14, FontStyle.Bold, GraphicsUnit.Pixel);
        using var 数值字体 = new Font("SimSun", 13, FontStyle.Bold, GraphicsUnit.Pixel);
        画笔.FillRectangle(背景, 框);
        画笔.DrawRectangle(外框, 框);
        画笔.DrawRectangle(内框, x + 3, y + 3, 宽 - 6, 高 - 6);

        var 调色板号 = 状态.战场.地图号;
        using var 图标 = 转为位图(资源库.读取物品图标(提示.图标号, 调色板号));
        var 原插值 = 画笔.InterpolationMode;
        var 原像素偏移 = 画笔.PixelOffsetMode;
        画笔.InterpolationMode = InterpolationMode.NearestNeighbor;
        画笔.PixelOffsetMode = PixelOffsetMode.Half;
        画笔.DrawImage(图标, new DrawingRectangle(x + 16, y + 16, 32, 32));
        画笔.InterpolationMode = 原插值;
        画笔.PixelOffsetMode = 原像素偏移;

        TextRenderer.DrawText(
            画笔,
            $"{提示.物品名称}  Lv {提示.新等级}",
            正文字体,
            new DrawingRectangle(x + 56, y + 10, 168, 22),
            DrawingColor.Black,
            TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPadding);
        TextRenderer.DrawText(
            画笔,
            $"{提示.人物名称}  装备中",
            正文字体,
            new DrawingRectangle(x + 56, y + 34, 168, 22),
            DrawingColor.FromArgb(255, 48, 48, 48),
            TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPadding);
        var 首行Y = 提示.能力变化.Count > 1 ? 56 : 68;
        for (var i = 0; i < 提示.能力变化.Count; i += 1)
        {
            var 变化 = 提示.能力变化[i];
            var 行Y = y + 首行Y + i * 18;
            TextRenderer.DrawText(
                画笔,
                变化.能力名称,
                数值字体,
                new DrawingRectangle(x + 48, 行Y, 64, 18),
                DrawingColor.Black,
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);
            TextRenderer.DrawText(
                画笔,
                $"+{变化.原能力}  →  +{变化.新能力}",
                数值字体,
                new DrawingRectangle(x + 112, 行Y, 112, 18),
                DrawingColor.FromArgb(255, 16, 96, 176),
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);
        }
    }

    private static void 绘制战斗表现(
        Graphics 画笔,
        游戏状态 状态,
        战场视口布局 视口,
        模组表现资源库 资源库,
        战斗表现显示状态? 表现)
    {
        if (表现 is null)
        {
            return;
        }

        var 事件 = 表现.事件;
        var 副目标 = 事件?.副目标 ?? [];
        if (事件 is not null && 表现.显示主目标伤害数字)
        {
            绘制伤害数字(
                画笔,
                视口,
                事件.目标.坐标,
                事件.HP伤害,
                事件.MP伤害,
                事件.重击);
        }
        foreach (var 索引 in 表现.显示副目标伤害数字)
        {
            if (事件 is not null && 索引 >= 0 && 索引 < 副目标.Count)
            {
                var 当前 = 副目标[索引];
                绘制伤害数字(
                    画笔,
                    视口,
                    当前.目标.坐标,
                    当前.HP伤害,
                    当前.MP伤害,
                    false);
            }
        }

        var 雷具目标 = 表现.雷具目标;
        var 是攻击者资料 = 雷具目标 is null
            && 表现.资料目标索引 == 攻击者资料目标索引;
        if (雷具目标 is null
            && (事件 is null
                || (!是攻击者资料 && 表现.资料目标索引 < 0)
                || 表现.资料目标索引 > 副目标.Count))
        {
            return;
        }

        var 资料副目标 = 雷具目标 is not null || 是攻击者资料 || 表现.资料目标索引 == 0
            ? null
            : 副目标[表现.资料目标索引 - 1];
        var 原目标 = 雷具目标?.结算前
            ?? (是攻击者资料
                ? 事件!.攻击者
                : 资料副目标?.目标 ?? 事件!.目标);
        var 结算后目标 = 雷具目标?.结算后
            ?? (是攻击者资料
                ? 事件!.攻击者结算后 ?? 事件.攻击者
                : 资料副目标?.目标结算后 ?? 事件!.目标结算后);
        if (!存在资料变化(原目标, 结算后目标))
        {
            return;
        }
        var 目标 = 状态.战场.单位.FirstOrDefault(项 => 项.记录号 == 原目标.记录号)
            ?? 原目标;
        var (格X, 格Y, 格宽, _) = 视口.地图格转画布矩形(原目标.坐标);

        var 框宽 = 格宽 * 4;
        var 框高 = 格宽 * 3;
        var 框X = 格X + 格宽 / 2 < 视口.总画布宽 / 2
            ? 视口.总画布宽 - 框宽 - 8
            : 8;
        var 战场顶部Y = 视口.画布Y + 8;
        var 战场底部Y = Math.Max(
            战场顶部Y,
            Math.Min(视口.总画布高, 视口.画布Y + 视口.画布高) - 框高 - 8);
        var 框Y = 格Y + 格宽 / 2 < 视口.画布Y + 视口.画布高 / 2
            ? 战场底部Y
            : 战场顶部Y;
        var 攻击框 = 事件 is null
            ? DrawingRectangle.Empty
            : 视口.地图格转画布矩形(事件.攻击者.坐标) is var 攻击格
                ? new DrawingRectangle(攻击格.X, 攻击格.Y, 攻击格.宽, 攻击格.高)
                : DrawingRectangle.Empty;
        if (!攻击框.IsEmpty
            && new DrawingRectangle(框X, 框Y, 框宽, 框高).IntersectsWith(攻击框))
        {
            框Y = 框Y == 战场顶部Y
                ? 战场底部Y
                : 战场顶部Y;
        }
        var 框 = new DrawingRectangle(框X, 框Y, 框宽, 框高);
        using var 背景 = new SolidBrush(DrawingColor.FromArgb(190, 0, 0, 24));
        using var 网点 = new SolidBrush(DrawingColor.FromArgb(35, 176, 184, 208));
        using var 边框 = new Pen(DrawingColor.FromArgb(224, 224, 224), 1);
        using var 标题字体 = new Font("SimSun", 13, FontStyle.Bold, GraphicsUnit.Pixel);
        using var 数值字体 = new Font("SimSun", 12, FontStyle.Regular, GraphicsUnit.Pixel);
        画笔.FillRectangle(背景, 框);
        for (var y = 框.Top + 1; y < 框.Bottom; y += 2)
        {
            for (var x = 框.Left + 1 + (y & 1); x < 框.Right; x += 2)
            {
                画笔.FillRectangle(网点, x, y, 1, 1);
            }
        }
        画笔.DrawRectangle(边框, 框);

        var 姓名 = 去掉战场复制人物序号(状态.队伍与人物.人物[目标.静态人物号].姓名);
        var 职业名 = 目标.职业号 >= 0 && 目标.职业号 < 当前版本职业名称.Length
            ? 当前版本职业名称[目标.职业号]
            : $"职业{目标.职业号}";
        var 名称色 = 战场阵营关系.属于敌方(目标.阵营)
            ? DrawingColor.FromArgb(255, 70, 70)
            : DrawingColor.White;
        TextRenderer.DrawText(
            画笔,
            姓名,
            标题字体,
            new DrawingRectangle(框X + 8, 框Y + 5, 84, 18),
            名称色,
            TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);
        TextRenderer.DrawText(
            画笔,
            $"Lv{目标.等级,2}  {职业名}",
            标题字体,
            new DrawingRectangle(框X + 84, 框Y + 5, 框宽 - 92, 18),
            DrawingColor.White,
            TextFormatFlags.Right | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);

        var 特殊效果 = new 当前版本特殊效果规则(资源库.模组包);
        var 人物 = 当前版本特殊效果规则.取得人物运行状态(状态, 目标);
        var 最大HP = Math.Max(1, 特殊效果.计算最大HP(目标, 人物));
        var 最大MP = Math.Max(1, 特殊效果.计算最大MP(目标, 人物));
        绘制资料数值行(画笔, 数值字体, 框X, 框Y + 28, 框宽, "命", 目标.HP, 最大HP, DrawingColor.LimeGreen);
        绘制资料数值行(画笔, 数值字体, 框X, 框Y + 48, 框宽, "内", 目标.MP, 最大MP, DrawingColor.DeepSkyBlue);
        绘制资料数值行(画笔, 数值字体, 框X, 框Y + 68, 框宽, "气", 目标.SP, 255, DrawingColor.HotPink);

        var 武器名 = 目标.武器号 >= 0 && 目标.武器号 < 资源库.模组包.物品.Count
            ? 资源库.模组包.物品[目标.武器号].名称
            : "无";
        var 防具名 = 目标.防具号 >= 0 && 目标.防具号 < 资源库.模组包.物品.Count
            ? 资源库.模组包.物品[目标.防具号].名称
            : "无";
        var 武器成长 = 格式化装备成长(资源库, 目标.武器号, 目标.武器等级, 目标.武器经验);
        var 防具成长 = 格式化装备成长(资源库, 目标.防具号, 目标.防具等级, 目标.防具经验);
        var 目标地形号 = 雷具目标 is not null
            ? 0
            : 资料副目标?.目标地形号 ?? 事件!.目标地形号;
        var 目标地形发挥 = 雷具目标 is not null
            ? 100
            : 资料副目标?.目标地形发挥百分比 ?? 事件!.目标地形发挥百分比;
        var 地形名 = 目标地形号 >= 0 && 目标地形号 < 当前版本地形名称.Length
            ? 当前版本地形名称[目标地形号]
            : $"地形{目标地形号}";
        TextRenderer.DrawText(画笔, $"武 {武器成长} {武器名}", 数值字体,
            new DrawingRectangle(框X + 8, 框Y + 88, 框宽 - 16, 16), DrawingColor.White,
            TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPadding);
        TextRenderer.DrawText(画笔, $"防 {防具成长} {防具名}", 数值字体,
            new DrawingRectangle(框X + 8, 框Y + 104, 框宽 - 16, 16), DrawingColor.White,
            TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPadding);
        TextRenderer.DrawText(画笔, $"经验 {目标.经验}/150   {地形名} {目标地形发挥}%", 数值字体,
            new DrawingRectangle(框X + 8, 框Y + 122, 框宽 - 16, 16), DrawingColor.FromArgb(224, 224, 224),
            TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPadding);
    }

    public static bool 存在资料变化(战场单位状态 原目标, 战场单位状态 结算后目标) =>
        原目标.HP != 结算后目标.HP
        || 原目标.MP != 结算后目标.MP
        || 原目标.SP != 结算后目标.SP
        || 原目标.经验 != 结算后目标.经验
        || 原目标.武器号 != 结算后目标.武器号
        || 原目标.防具号 != 结算后目标.防具号
        || 原目标.武器等级 != 结算后目标.武器等级
        || 原目标.武器经验 != 结算后目标.武器经验
        || 原目标.防具等级 != 结算后目标.防具等级
        || 原目标.防具经验 != 结算后目标.防具经验;

    private static string 格式化装备成长(模组表现资源库 资源库, int 物品号, int 等级, int 经验)
    {
        if (物品号 < 0 || 物品号 >= 资源库.模组包.物品.Count)
        {
            return "";
        }
        var 是宝物 = 资源库.模组包.物品[物品号].宝物图鉴标记 != 0;
        var 最高等级 = 是宝物 ? 9 : 5;
        var 门槛 = 是宝物 ? 200 : 100;
        return 等级 >= 最高等级
            ? $"Lv{Math.Max(1, 等级)} 满"
            : $"Lv{Math.Max(1, 等级)} {经验}/{门槛}";
    }

    private static void 绘制伤害数字(
        Graphics 画笔,
        战场视口布局 视口,
        坐标 坐标,
        int HP伤害,
        int MP伤害,
        bool 重击)
    {
        var 数值 = HP伤害 > 0 ? HP伤害 : MP伤害;
        if (数值 <= 0)
        {
            return;
        }

        var (格X, 格Y, 格宽, _) = 视口.地图格转画布矩形(坐标);
        using var 字体 = new Font("SimSun", 18, FontStyle.Bold, GraphicsUnit.Pixel);
        var 文字 = 数值.ToString(CultureInfo.InvariantCulture);
        var 原版纵向基准 = 格Y + Math.Max(1, 56 * 格宽 / 48);
        var 区域 = new DrawingRectangle(格X - 24, 原版纵向基准 - 12, 格宽 + 48, 26);
        TextRenderer.DrawText(
            画笔,
            文字,
            字体,
            new DrawingRectangle(区域.X + 1, 区域.Y + 1, 区域.Width, 区域.Height),
            DrawingColor.Black,
            TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);
        TextRenderer.DrawText(
            画笔,
            文字,
            字体,
            区域,
            MP伤害 > 0
                ? DrawingColor.FromArgb(64, 192, 255)
                : 重击 ? DrawingColor.FromArgb(255, 72, 24) : DrawingColor.FromArgb(255, 32, 32),
            TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);
    }

    private static string 去掉战场复制人物序号(string 姓名)
    {
        var 结尾 = 姓名.Length;
        while (结尾 > 0 && char.IsDigit(姓名[结尾 - 1]))
        {
            结尾 -= 1;
        }
        return 结尾 == 0 ? 姓名 : 姓名[..结尾];
    }

    private static void 绘制资料数值行(
        Graphics 画笔,
        Font 字体,
        int 框X,
        int Y,
        int 框宽,
        string 名称,
        int 当前,
        int 最大,
        DrawingColor 颜色)
    {
        TextRenderer.DrawText(
            画笔,
            名称,
            字体,
            new DrawingRectangle(框X + 8, Y - 3, 20, 18),
            颜色,
            TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);
        var 条 = new DrawingRectangle(框X + 30, Y, Math.Max(40, 框宽 - 94), 8);
        using var 空条 = new SolidBrush(DrawingColor.FromArgb(220, 20, 20, 20));
        using var 满条 = new SolidBrush(颜色);
        画笔.FillRectangle(空条, 条);
        var 宽 = (int)Math.Round(条.Width * Math.Clamp(当前 / (float)Math.Max(1, 最大), 0, 1));
        if (宽 > 0)
        {
            画笔.FillRectangle(满条, 条.X, 条.Y, 宽, 条.Height);
        }
        画笔.DrawRectangle(Pens.White, 条);
        TextRenderer.DrawText(
            画笔,
            $"{当前} / {最大}",
            字体,
            new DrawingRectangle(条.Right + 4, Y - 5, 56, 18),
            DrawingColor.White,
            TextFormatFlags.Right | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);
    }

    public static 已解码画面 建立范围(
        游戏状态 状态,
        战场视口布局 视口,
        模组表现资源库 资源库,
        IReadOnlyList<坐标>? 可移动格 = null,
        IReadOnlyList<坐标>? 可选目标格 = null)
    {
        var 像素 = new 像素颜色[checked(视口.总画布宽 * 视口.总画布高)];
        var 蓝色 = 资源库.读取战场调色板颜色(状态.战场.地图号, 60);
        var 红色 = 资源库.读取战场调色板颜色(状态.战场.地图号, 40);
        foreach (var 格 in (可移动格 ?? []).Distinct())
        {
            var (x, y, 宽, 高) = 视口.地图格转画布矩形(格);
            填充网点矩形(像素, 视口.总画布宽, 视口.总画布高, x, y, 宽, 高, 蓝色);
        }

        var 是普通攻击提示 = 状态.战场.玩家待执行动作 is null
            || 状态.战场.玩家待执行动作 == 玩家战斗动作类型.普通攻击.ToString();
        foreach (var 格 in (可选目标格 ?? []).Distinct())
        {
            var (x, y, 宽, 高) = 视口.地图格转画布矩形(格);
            if (是普通攻击提示)
            {
                填充起伏空心格(
                    像素,
                    视口.总画布宽,
                    视口.总画布高,
                    x,
                    y,
                    宽,
                    高,
                    红色);
            }
            else
            {
                填充网点矩形(像素, 视口.总画布宽, 视口.总画布高, x, y, 宽, 高, 红色);
            }
        }

        foreach (var 路径格 in 状态.战场.当前移动路径)
        {
            var (x, y, 宽, 高) = 视口.地图格转画布矩形(路径格);
            填充网点矩形(像素, 视口.总画布宽, 视口.总画布高, x, y, 宽, 高, 蓝色);
        }

        return new 已解码画面(视口.总画布宽, 视口.总画布高, 像素);
    }

    public static int? 命中菜单(
        int 画布X,
        int 画布Y,
        游戏状态 状态,
        战场视口布局 视口,
        战场菜单显示状态? 菜单)
    {
        if (菜单 is null || 菜单.项目.Count == 0)
        {
            return null;
        }

        var 菜单区域 = 取得菜单区域(状态, 视口, 菜单);
        if (!菜单区域.Contains(画布X, 画布Y))
        {
            return null;
        }

        var 顶部 = 菜单.页面 == 战场菜单页面.主菜单
            ? 菜单区域.Top + 5
            : 菜单区域.Top + 58;
        var 项高 = 菜单.页面 == 战场菜单页面.主菜单 ? 主菜单项高 : 子菜单项高;
        var 位置 = (画布Y - 顶部) / 项高;
        return 画布Y >= 顶部 && 位置 >= 0 && 位置 < 菜单.项目.Count ? 位置 : null;
    }

    public static DrawingRectangle 取得菜单区域(
        游戏状态 状态,
        战场视口布局 视口,
        战场菜单显示状态 菜单)
    {
        var 行动者 = 状态.战场.当前选择记录号 is int 记录号
            ? 状态.战场.单位.FirstOrDefault(项 => 项.记录号 == 记录号 && 项.参与战场)
            : null;
        var 人物位置 = 行动者 is null
            ? (X: 视口.画布X, Y: 视口.画布Y, 宽: 48, 高: 48)
            : 视口.地图格转画布矩形(行动者.坐标);
        var 人物框 = new DrawingRectangle(
            人物位置.X,
            人物位置.Y,
            人物位置.宽,
            人物位置.高);
        var 宽 = 菜单.页面 == 战场菜单页面.主菜单 ? 134 : 370;
        var 高 = 菜单.页面 == 战场菜单页面.主菜单
            ? 菜单.项目.Count * 主菜单项高 + 10
            : 菜单.项目.Count * 子菜单项高 + 66;
        var x = 人物框.Right + 8;
        if (x + 宽 > 视口.总画布宽 - 8)
        {
            x = 人物框.Left - 宽 - 8;
        }

        x = Math.Clamp(x, 8, Math.Max(8, 视口.总画布宽 - 宽 - 8));
        var y = Math.Clamp(
            人物框.Top,
            视口.画布Y + 8,
            Math.Max(视口.画布Y + 8, 视口.总画布高 - 高 - 8));
        return new DrawingRectangle(x, y, 宽, 高);
    }

    private static void 填充网点矩形(
        像素颜色[] 像素,
        int 画布宽,
        int 画布高,
        int x,
        int y,
        int 宽,
        int 高,
        像素颜色 颜色)
    {
        var 左 = Math.Clamp(x, 0, 画布宽);
        var 上 = Math.Clamp(y, 0, 画布高);
        var 右 = Math.Clamp(x + 宽, 0, 画布宽);
        var 下 = Math.Clamp(y + 高, 0, 画布高);
        for (var 当前Y = 上; 当前Y < 下; 当前Y += 1)
        {
            for (var 当前X = 左; 当前X < 右; 当前X += 1)
            {
                if ((当前X & 1) == (当前Y & 1))
                {
                    像素[当前Y * 画布宽 + 当前X] = 颜色;
                }
            }
        }
    }

    private static void 填充起伏空心格(
        像素颜色[] 像素,
        int 画布宽,
        int 画布高,
        int x,
        int y,
        int 宽,
        int 高,
        像素颜色 颜色)
    {
        int[] 起伏 = [0, 0, 1, 1, 0, 0, -1, -1];
        var 基准边宽 = Math.Max(3, Math.Min(宽, 高) / 6);
        for (var 横 = 0; 横 < 宽; 横 += 1)
        {
            var 上边宽 = Math.Clamp(基准边宽 + 起伏[(x + 横) & 7], 1, 高);
            var 下边宽 = Math.Clamp(基准边宽 + 起伏[(x + 横 + 4) & 7], 1, 高);
            填充网点矩形(像素, 画布宽, 画布高, x + 横, y, 1, 上边宽, 颜色);
            填充网点矩形(
                像素,
                画布宽,
                画布高,
                x + 横,
                y + 高 - 下边宽,
                1,
                下边宽,
                颜色);
        }

        for (var 纵 = 0; 纵 < 高; 纵 += 1)
        {
            var 左边宽 = Math.Clamp(基准边宽 + 起伏[(y + 纵 + 2) & 7], 1, 宽);
            var 右边宽 = Math.Clamp(基准边宽 + 起伏[(y + 纵 + 6) & 7], 1, 宽);
            填充网点矩形(像素, 画布宽, 画布高, x, y + 纵, 左边宽, 1, 颜色);
            填充网点矩形(
                像素,
                画布宽,
                画布高,
                x + 宽 - 右边宽,
                y + 纵,
                右边宽,
                1,
                颜色);
        }
    }

    private static void 绘制选择(
        Graphics 画笔,
        游戏状态 状态,
        战场视口布局 视口)
    {
        if (状态.战场.当前选择记录号 is int 记录号)
        {
            var 选中 = 状态.战场.单位.FirstOrDefault(项 => 项.记录号 == 记录号 && 项.参与战场);
            if (选中 is not null)
            {
                var (x, y, 宽, 高) = 视口.地图格转画布矩形(选中.坐标);
                using var 选择笔 = new Pen(DrawingColor.Blue, 2);
                画笔.DrawRectangle(选择笔, x + 1, y + 1, Math.Max(1, 宽 - 2), Math.Max(1, 高 - 2));
            }
        }

        var (光标X, 光标Y, 光标宽, 光标高) = 视口.地图格转画布矩形(状态.界面与输入.战场光标);
        using var 光标笔 = new Pen(DrawingColor.Blue, 2);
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
        模组表现资源库 资源库,
        战场状态条设置 设置)
    {
        if (设置.显示项数 == 0)
        {
            return;
        }

        var 特殊效果 = new 当前版本特殊效果规则(资源库.模组包);
        using var 我方血 = new SolidBrush(DrawingColor.FromArgb(35, 225, 80));
        using var 敌方血 = new SolidBrush(DrawingColor.FromArgb(245, 55, 45));
        using var 法力 = new SolidBrush(DrawingColor.FromArgb(255, 222, 34));
        using var 精神 = new SolidBrush(DrawingColor.FromArgb(45, 142, 255));
        using var 经验 = new SolidBrush(DrawingColor.FromArgb(255, 92, 190));
        using var 空血 = new SolidBrush(DrawingColor.FromArgb(105, 120, 105, 105));
        using var 空法力 = new SolidBrush(DrawingColor.FromArgb(105, 125, 115, 70));
        using var 空精神 = new SolidBrush(DrawingColor.FromArgb(105, 70, 95, 125));
        using var 空经验 = new SolidBrush(DrawingColor.FromArgb(105, 125, 75, 105));
        using var 状态条边框 = new SolidBrush(DrawingColor.FromArgb(210, 45, 45, 45));
        foreach (var 单位 in 状态.战场.单位.Where(项 => 项.显示在战场))
        {
            var (x, y, 宽, 高) = 视口.地图格转画布矩形(单位.坐标);
            var 血 = 战场阵营关系.属于我方(单位.阵营) ? 我方血 : 敌方血;
            var 状态条X = x + 2;
            var 状态条Y = y + Math.Max(0, 高 - 设置.显示项数 * 设置.每条高度);
            var 状态条宽 = Math.Max(3, 宽 - 4);
            var 当前条Y = 状态条Y;
            if (设置.显示HP)
            {
                var 最大HP = 特殊效果.计算最大HP(
                    单位,
                    当前版本特殊效果规则.取得人物运行状态(状态, 单位));
                绘制细状态条(单位.HP / (float)Math.Max(1, 最大HP), 空血, 血);
            }
            if (设置.显示MP)
            {
                var 最大MP = 特殊效果.计算最大MP(
                    单位,
                    当前版本特殊效果规则.取得人物运行状态(状态, 单位));
                绘制细状态条(单位.MP / (float)Math.Max(1, 最大MP), 空法力, 法力);
            }
            if (设置.显示SP)
            {
                绘制细状态条(单位.SP / 255f, 空精神, 精神);
            }
            if (设置.显示经验)
            {
                绘制细状态条(单位.经验 / 150f, 空经验, 经验);
            }

            void 绘制细状态条(float 数值比例, Brush 空条, Brush 数值条)
            {
                画笔.FillRectangle(
                    状态条边框,
                    状态条X,
                    当前条Y,
                    状态条宽,
                    设置.每条高度);
                var 内宽 = Math.Max(1, 状态条宽 - 2);
                var 内高 = Math.Max(1, 设置.每条高度 - 2);
                画笔.FillRectangle(空条, 状态条X + 1, 当前条Y + 1, 内宽, 内高);
                var 数值宽 = (int)Math.Round(内宽 * Math.Clamp(数值比例, 0, 1));
                if (数值宽 > 0)
                {
                    画笔.FillRectangle(数值条, 状态条X + 1, 当前条Y + 1, 数值宽, 内高);
                }
                当前条Y += 设置.每条高度;
            }
        }
    }

    private static void 绘制攻击预览(
        Graphics 画笔,
        战场视口布局 视口,
        战场攻击预览显示状态? 预览)
    {
        if (预览 is null)
        {
            return;
        }

        const int 宽 = 276;
        const int 高 = 108;
        var 目标框 = 视口.地图格转画布矩形(预览.目标坐标);
        var x = 目标框.X + 目标框.宽 + 8;
        if (x + 宽 > 视口.总画布宽 - 8)
        {
            x = 目标框.X - 宽 - 8;
        }
        x = Math.Clamp(x, 8, Math.Max(8, 视口.总画布宽 - 宽 - 8));
        var y = Math.Clamp(
            目标框.Y - 24,
            72,
            Math.Max(72, 视口.总画布高 - 高 - 8));
        var 框 = new DrawingRectangle(x, y, 宽, 高);
        using var 背景 = new SolidBrush(DrawingColor.FromArgb(238, 12, 18, 24));
        using var 标题背景 = new SolidBrush(DrawingColor.FromArgb(245, 35, 72, 110));
        using var 边框 = new Pen(DrawingColor.FromArgb(225, 210, 225, 238), 2);
        using var 标题字体 = new Font("SimSun", 10, FontStyle.Bold, GraphicsUnit.Point);
        using var 字体 = new Font("SimSun", 9, FontStyle.Bold, GraphicsUnit.Point);
        using var 血条底 = new SolidBrush(DrawingColor.FromArgb(255, 48, 48, 48));
        using var 血条 = new SolidBrush(DrawingColor.FromArgb(255, 62, 220, 92));
        画笔.FillRectangle(背景, 框);
        画笔.FillRectangle(标题背景, x, y, 宽, 27);
        画笔.DrawRectangle(边框, 框);
        TextRenderer.DrawText(
            画笔,
            $"攻击预览　{预览.行动者姓名} → {预览.目标姓名}",
            标题字体,
            new DrawingRectangle(x + 9, y + 2, 宽 - 18, 23),
            DrawingColor.White,
            TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis);

        var 血量行Y = y + 34;
        TextRenderer.DrawText(
            画笔,
            $"目标血量  {预览.目标当前HP}/{预览.目标最大HP}",
            字体,
            new DrawingRectangle(x + 10, 血量行Y, 118, 20),
            DrawingColor.White,
            TextFormatFlags.Left | TextFormatFlags.VerticalCenter);
        var 血条X = x + 132;
        var 血条Y = 血量行Y + 5;
        var 血条宽 = 宽 - 144;
        画笔.FillRectangle(血条底, 血条X, 血条Y, 血条宽, 10);
        var 比例 = Math.Clamp(预览.目标当前HP / (float)Math.Max(1, 预览.目标最大HP), 0, 1);
        画笔.FillRectangle(血条, 血条X + 1, 血条Y + 1, (int)Math.Round((血条宽 - 2) * 比例), 8);

        var 受击后 = Math.Max(0, 预览.目标当前HP - 预览.预计伤害);
        TextRenderer.DrawText(
            画笔,
            $"预计伤害  {预览.预计伤害}　　受击后  {受击后}",
            字体,
            new DrawingRectangle(x + 10, y + 59, 宽 - 20, 20),
            DrawingColor.FromArgb(255, 255, 205, 80),
            TextFormatFlags.Left | TextFormatFlags.VerticalCenter);
        TextRenderer.DrawText(
            画笔,
            $"命中率    {预览.命中率}%　（单击确认攻击）",
            字体,
            new DrawingRectangle(x + 10, y + 82, 宽 - 20, 20),
            DrawingColor.FromArgb(255, 120, 220, 255),
            TextFormatFlags.Left | TextFormatFlags.VerticalCenter);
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
        游戏状态 状态,
        战场视口布局 视口,
        战场菜单显示状态? 行动菜单)
    {
        if (行动菜单 is null || 行动菜单.项目.Count == 0)
        {
            return;
        }

        var 菜单区域 = 取得菜单区域(状态, 视口, 行动菜单);
        using var 背景 = new SolidBrush(DrawingColor.FromArgb(246, 246, 242));
        using var 内框 = new Pen(DrawingColor.FromArgb(180, 180, 180));
        using var 暗边 = new Pen(DrawingColor.FromArgb(85, 85, 85), 2);
        画笔.FillRectangle(背景, 菜单区域);
        画笔.DrawRectangle(暗边, 菜单区域);
        画笔.DrawRectangle(
            内框,
            菜单区域.X + 3,
            菜单区域.Y + 3,
            菜单区域.Width - 6,
            菜单区域.Height - 6);
        if (行动菜单.页面 == 战场菜单页面.主菜单)
        {
            绘制主行动菜单(画笔, 菜单区域, 行动菜单);
        }
        else
        {
            绘制招式或道具菜单(画笔, 菜单区域, 行动菜单);
        }
    }

    private static void 绘制主行动菜单(
        Graphics 画笔,
        DrawingRectangle 菜单区域,
        战场菜单显示状态 菜单)
    {
        using var 字体 = new Font("SimSun", 11, FontStyle.Regular, GraphicsUnit.Point);
        using var 图标字体 = new Font("SimSun", 9, FontStyle.Bold, GraphicsUnit.Point);
        using var 内框 = new Pen(DrawingColor.FromArgb(180, 180, 180));
        for (var i = 0; i < 菜单.项目.Count; i += 1)
        {
            var 项 = 菜单.项目[i];
            var 框 = new DrawingRectangle(
                菜单区域.X + 5,
                菜单区域.Y + 5 + i * 主菜单项高,
                菜单区域.Width - 10,
                主菜单项高 - 1);
            if (i == 菜单.当前选择)
            {
                using var 选择刷 = new SolidBrush(DrawingColor.FromArgb(218, 232, 248));
                using var 选择框 = new Pen(DrawingColor.FromArgb(40, 88, 155), 2);
                画笔.FillRectangle(选择刷, 框);
                画笔.DrawRectangle(选择框, 框);
            }
            else
            {
                画笔.DrawLine(内框, 框.Left, 框.Bottom, 框.Right, 框.Bottom);
            }

            var 图标框 = new DrawingRectangle(框.X + 4, 框.Y + 3, 22, 22);
            using var 图标刷 = new SolidBrush(项.可用
                ? DrawingColor.FromArgb(218, 226, 205)
                : DrawingColor.FromArgb(225, 225, 225));
            画笔.FillRectangle(图标刷, 图标框);
            画笔.DrawRectangle(Pens.Gray, 图标框);
            TextRenderer.DrawText(
                画笔,
                项.图标,
                图标字体,
                图标框,
                项.可用 ? DrawingColor.FromArgb(70, 75, 45) : DrawingColor.Gray,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
            TextRenderer.DrawText(
                画笔,
                项.名称,
                字体,
                new DrawingRectangle(框.X + 34, 框.Y, 框.Width - 38, 框.Height),
                项.可用 ? DrawingColor.Black : DrawingColor.FromArgb(160, 160, 160),
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis);
        }
    }

    private static void 绘制招式或道具菜单(
        Graphics 画笔,
        DrawingRectangle 菜单区域,
        战场菜单显示状态 菜单)
    {
        using var 字体 = new Font("SimSun", 10, FontStyle.Regular, GraphicsUnit.Point);
        using var 粗体 = new Font("SimSun", 10, FontStyle.Bold, GraphicsUnit.Point);
        using var 内框 = new Pen(DrawingColor.FromArgb(180, 180, 180));
        var 标题 = 菜单.页面 == 战场菜单页面.招式 ? "招式" : "道具";
        TextRenderer.DrawText(
            画笔,
            标题,
            粗体,
            new DrawingRectangle(菜单区域.X + 10, 菜单区域.Y + 8, 46, 20),
            DrawingColor.Black,
            TextFormatFlags.VerticalCenter);
        if (菜单.页面 == 战场菜单页面.招式)
        {
            var 最大MP = Math.Max(1, 菜单.最大MP);
            var MP比例 = Math.Clamp(菜单.当前MP / (float)最大MP, 0, 1);
            var 条 = new DrawingRectangle(菜单区域.X + 58, 菜单区域.Y + 10, 160, 16);
            画笔.FillRectangle(Brushes.DimGray, 条);
            画笔.FillRectangle(
                Brushes.Gold,
                条.X + 2,
                条.Y + 2,
                (int)Math.Round((条.Width - 4) * MP比例),
                条.Height - 4);
            TextRenderer.DrawText(
                画笔,
                $"MP  {菜单.当前MP}/{菜单.最大MP}",
                粗体,
                new DrawingRectangle(条.X, 条.Y - 1, 条.Width, 条.Height + 2),
                DrawingColor.Black,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
        }

        var 表头Y = 菜单区域.Y + 34;
        画笔.DrawRectangle(内框, 菜单区域.X + 7, 表头Y, 菜单区域.Width - 14, 23);
        TextRenderer.DrawText(画笔, 标题 + "名", 粗体, new DrawingRectangle(菜单区域.X + 12, 表头Y, 142, 23), DrawingColor.Black, TextFormatFlags.VerticalCenter);
        TextRenderer.DrawText(画笔, "效果", 粗体, new DrawingRectangle(菜单区域.X + 160, 表头Y, 140, 23), DrawingColor.Black, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
        TextRenderer.DrawText(画笔, 菜单.页面 == 战场菜单页面.招式 ? "MP" : "数量", 粗体, new DrawingRectangle(菜单区域.Right - 62, 表头Y, 50, 23), DrawingColor.Black, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);

        for (var i = 0; i < 菜单.项目.Count; i += 1)
        {
            var 项 = 菜单.项目[i];
            var 框 = new DrawingRectangle(
                菜单区域.X + 7,
                菜单区域.Y + 58 + i * 子菜单项高,
                菜单区域.Width - 14,
                子菜单项高);
            if (i == 菜单.当前选择)
            {
                using var 选择刷 = new SolidBrush(DrawingColor.FromArgb(218, 232, 248));
                画笔.FillRectangle(选择刷, 框);
                画笔.DrawRectangle(Pens.RoyalBlue, 框);
            }

            var 颜色 = 项.可用 ? DrawingColor.Black : DrawingColor.FromArgb(155, 155, 155);
            TextRenderer.DrawText(画笔, 项.名称, 字体, new DrawingRectangle(框.X + 5, 框.Y, 140, 框.Height), 颜色, TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis);
            TextRenderer.DrawText(画笔, 项.效果 ?? "", 字体, new DrawingRectangle(框.X + 150, 框.Y, 140, 框.Height), 颜色, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis);
            TextRenderer.DrawText(画笔, 项.消耗 ?? "", 字体, new DrawingRectangle(框.Right - 55, 框.Y, 48, 框.Height), 颜色, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
        }
    }

    private static void 绘制光标人物资料(
        Graphics 画笔,
        游戏状态 状态,
        战场视口布局 视口,
        模组表现资源库 资源库)
    {
        var 单位 = 状态.战场.单位.FirstOrDefault(
            项 => 项.参与战场 && 项.坐标 == 状态.界面与输入.战场光标);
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
            + $"HP {单位.HP}/{取得HP上限(状态, 单位, 资源库)}　MP {单位.MP}　SP {单位.SP}\n"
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

    private static int 取得HP上限(
        游戏状态 状态,
        战场单位状态 单位,
        模组表现资源库 资源库)
        => new 当前版本特殊效果规则(资源库.模组包).计算最大HP(
            单位,
            当前版本特殊效果规则.取得人物运行状态(状态, 单位));

    private static Bitmap 转为位图(已解码画面 画面)
    {
        var 位图 = new Bitmap(画面.宽, 画面.高, PixelFormat.Format32bppArgb);
        var 区域 = new DrawingRectangle(0, 0, 画面.宽, 画面.高);
        var 锁定 = 位图.LockBits(区域, ImageLockMode.WriteOnly, PixelFormat.Format32bppArgb);
        try
        {
            var 绝对步长 = Math.Abs(锁定.Stride);
            var 字节 = new byte[checked(绝对步长 * 画面.高)];
            for (var y = 0; y < 画面.高; y += 1)
            {
                var 目标Y = 锁定.Stride < 0 ? 画面.高 - 1 - y : y;
                for (var x = 0; x < 画面.宽; x += 1)
                {
                    var 像素 = 画面.像素[y * 画面.宽 + x];
                    var 位置 = 目标Y * 绝对步长 + x * 4;
                    字节[位置] = 像素.蓝;
                    字节[位置 + 1] = 像素.绿;
                    字节[位置 + 2] = 像素.红;
                    字节[位置 + 3] = 像素.透明度;
                }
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
            var 宽 = 位图.Width;
            var 高 = 位图.Height;
            var 步长 = 锁定.Stride;
            var 绝对步长 = Math.Abs(步长);
            var 原始 = new byte[checked(绝对步长 * 高)];
            Marshal.Copy(锁定.Scan0, 原始, 0, 原始.Length);
            var 像素 = new 像素颜色[checked(宽 * 高)];
            Parallel.For(0, 高, y =>
            {
                var 原始Y = 步长 < 0 ? 高 - 1 - y : y;
                for (var x = 0; x < 宽; x += 1)
                {
                    var 来源 = 原始Y * 绝对步长 + x * 4;
                    像素[y * 宽 + x] = new 像素颜色(
                        原始[来源 + 2],
                        原始[来源 + 1],
                        原始[来源],
                        原始[来源 + 3]);
                }
            });

            return new 已解码画面(宽, 高, 像素);
        }
        finally
        {
            位图.UnlockBits(锁定);
        }
    }
}
