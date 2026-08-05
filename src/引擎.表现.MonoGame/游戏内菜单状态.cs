using Microsoft.Xna.Framework;
using 引擎.核心.存档;

namespace 引擎.表现.MonoGame;

public enum 游戏内菜单页
{
    无,
    保存进度,
    读取进度,
    系统设置,
    部队装备,
    背包物品,
    人物情报,
    宝物图鉴,
    战前大厅,
    选择出战,
    商店买入,
    商店卖出,
    退出确认,
}

public enum 部队装备操作阶段
{
    浏览人物,
    选择槽位,
    选择仓库物品,
}

public sealed class 游戏内菜单状态
{
    public static readonly IReadOnlyList<Rectangle> 工具栏按钮 = 建立工具栏按钮();
    public static readonly Rectangle 存档列表区域 = new(34, 132, 340, 220);
    public static readonly Rectangle 存档主要按钮 = new(386, 394, 94, 34);
    public static readonly Rectangle 存档删除按钮 = new(488, 394, 56, 34);
    public static readonly Rectangle 存档返回按钮 = new(552, 394, 54, 34);
    public static readonly Rectangle 设置音乐区域 = new(76, 130, 484, 48);
    public static readonly Rectangle 设置音效区域 = new(76, 188, 484, 48);
    public static readonly Rectangle 人物情报列表区域 = new(48, 132, 238, 216);
    public static readonly Rectangle 宝物图鉴列表区域 = new(76, 120, 484, 243);
    public static readonly Rectangle 战前大厅按钮 = new(536, 4, 94, 30);
    public static readonly Rectangle 大厅列表区域 = new(76, 132, 484, 216);
    public static readonly Rectangle 大厅确认按钮 = new(360, 398, 116, 34);
    public static readonly Rectangle 大厅返回按钮 = new(486, 398, 74, 34);
    public const int 存档可见行数 = 5;
    public const int 存档行高 = 44;
    public const int 人物情报可见行数 = 6;
    public const int 人物情报行高 = 36;
    public const int 宝物图鉴可见行数 = 9;
    public const int 宝物图鉴行高 = 27;

    public 游戏内菜单页 当前页 { get; set; }
    public int 选择位置 { get; set; }
    public int 滚动位置 { get; set; }
    public string 存档名称 { get; set; } = "";
    public string? 提示 { get; set; }
    public IReadOnlyList<存档目录项> 存档 { get; set; } = [];
    public bool 确认删除 { get; set; }
    public 部队装备操作阶段 装备阶段 { get; set; }
    public int 人物选择位置 { get; set; }
    public int 装备槽选择位置 { get; set; }
    public List<int> 出战选择人物号 { get; } = [];
    public int 交易数量 { get; set; } = 1;

    public bool 已打开 => 当前页 != 游戏内菜单页.无;

    public void 打开(游戏内菜单页 页面)
    {
        当前页 = 页面;
        选择位置 = 0;
        滚动位置 = 0;
        存档名称 = "";
        提示 = null;
        确认删除 = false;
        装备阶段 = 部队装备操作阶段.浏览人物;
        人物选择位置 = 0;
        装备槽选择位置 = 0;
        交易数量 = 1;
        if (页面 != 游戏内菜单页.选择出战)
        {
            出战选择人物号.Clear();
        }
    }

    public void 关闭()
    {
        当前页 = 游戏内菜单页.无;
        提示 = null;
        确认删除 = false;
    }

    public static int? 命中工具栏按钮(int x, int y)
    {
        for (var i = 0; i < 工具栏按钮.Count; i += 1)
        {
            if (工具栏按钮[i].Contains(x, y))
            {
                return i;
            }
        }

        return null;
    }

    private static List<Rectangle> 建立工具栏按钮()
    {
        var 结果 = new List<Rectangle>(8);
        for (var i = 0; i < 8; i += 1)
        {
            var 间隔 = i >= 4 ? 5 : 0;
            结果.Add(new Rectangle(6 + i * 29 + 间隔, 4, 28, 30));
        }

        return 结果;
    }
}
