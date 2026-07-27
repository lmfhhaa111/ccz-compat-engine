using Microsoft.Xna.Framework;

namespace 引擎.表现.MonoGame;

public enum 启动画面阶段
{
    片头,
    主菜单,
    新游戏已经建立,
}

public enum 启动流程动作
{
    无,
    开始新游戏,
    读取存档,
    退出游戏,
}

public sealed record 主菜单项目(
    int 顺序,
    int 原资源ID,
    string 文字);

public sealed record 主菜单像素布局(
    Rectangle 对话框,
    Rectangle 标题栏,
    Rectangle 客户区,
    IReadOnlyList<Rectangle> 按钮)
{
    private const int 横向基本单位 = 6;
    private const int 纵向基本单位 = 12;
    private const int 客户宽对话框单位 = 133;
    private const int 客户高对话框单位 = 94;

    public static 主菜单像素布局 建立()
    {
        var 客户宽 = 横向换算(客户宽对话框单位);
        var 客户高 = 纵向换算(客户高对话框单位);
        const int 边框 = 2;
        const int 标题栏高 = 24;
        var 对话框宽 = 客户宽 + 边框 * 2;
        var 对话框高 = 客户高 + 标题栏高 + 边框 * 2;
        var 对话框 = new Rectangle(
            (游戏画面规格.基准宽 - 对话框宽) / 2,
            (游戏画面规格.基准高 - 对话框高) / 2,
            对话框宽,
            对话框高);
        var 标题栏 = new Rectangle(
            对话框.X + 边框,
            对话框.Y + 边框,
            客户宽,
            标题栏高);
        var 客户区 = new Rectangle(
            对话框.X + 边框,
            标题栏.Bottom,
            客户宽,
            客户高);
        var 按钮 = Enumerable.Range(0, 4)
            .Select(顺序 => new Rectangle(
                客户区.X + 横向换算(8),
                客户区.Y + 纵向换算(7 + 20 * 顺序),
                横向换算(117),
                纵向换算(20)))
            .ToArray();
        return new 主菜单像素布局(对话框, 标题栏, 客户区, 按钮);
    }

    private static int 横向换算(int 对话框单位) =>
        (对话框单位 * 横向基本单位 + 2) / 4;

    private static int 纵向换算(int 对话框单位) =>
        (对话框单位 * 纵向基本单位 + 4) / 8;
}

public sealed class 启动流程状态机
{
    public static readonly IReadOnlyList<主菜单项目> 菜单项目 =
    [
        new(0, 0x403, "闯荡江湖"),
        new(1, 0x404, "重出江湖"),
        new(2, 0x422, "笑傲江湖"),
        new(3, 0x423, "归隐江湖"),
    ];

    public 启动流程状态机(bool 跳过片头)
    {
        阶段 = 跳过片头 ? 启动画面阶段.主菜单 : 启动画面阶段.片头;
    }

    public 启动画面阶段 阶段 { get; private set; }
    public 片头结束原因 片头结束原因 { get; private set; }
    public int 当前项目 { get; private set; }
    public string? 最近提示 { get; private set; }

    public void 片头自然结束()
    {
        if (阶段 != 启动画面阶段.片头)
        {
            return;
        }

        片头结束原因 = 片头结束原因.自然播放结束;
        阶段 = 启动画面阶段.主菜单;
    }

    public void 片头无法播放()
    {
        if (阶段 != 启动画面阶段.片头)
        {
            return;
        }

        片头结束原因 = 片头结束原因.无法播放;
        阶段 = 启动画面阶段.主菜单;
    }

    public 启动流程动作 处理输入(输入边沿事件 输入, 主菜单像素布局 布局)
    {
        if (阶段 == 启动画面阶段.片头)
        {
            if (输入.新鼠标左键 || 输入.新按键.Contains(游戏输入键.确认))
            {
                片头结束原因 = 片头结束原因.玩家跳过;
                阶段 = 启动画面阶段.主菜单;
            }

            return 启动流程动作.无;
        }

        if (阶段 != 启动画面阶段.主菜单)
        {
            return 启动流程动作.无;
        }

        var 鼠标项目 = 输入.鼠标在画布内
            ? 查找项目(布局, 输入.鼠标逻辑X, 输入.鼠标逻辑Y)
            : null;
        if (鼠标项目 is not null)
        {
            当前项目 = 鼠标项目.Value;
        }

        if (输入.新按键.Contains(游戏输入键.上))
        {
            当前项目 = (当前项目 + 菜单项目.Count - 1) % 菜单项目.Count;
        }
        else if (输入.新按键.Contains(游戏输入键.下))
        {
            当前项目 = (当前项目 + 1) % 菜单项目.Count;
        }

        if (输入.新鼠标左键 && 鼠标项目 is not null)
        {
            当前项目 = 鼠标项目.Value;
            return 执行当前项目();
        }

        return 输入.新按键.Contains(游戏输入键.确认)
            ? 执行当前项目()
            : 启动流程动作.无;
    }

    public 启动流程动作 执行当前项目()
    {
        最近提示 = null;
        switch (当前项目)
        {
            case 0:
                阶段 = 启动画面阶段.新游戏已经建立;
                return 启动流程动作.开始新游戏;
            case 1:
                return 启动流程动作.读取存档;
            case 2:
                最近提示 = "设置界面会在后续任务接入。";
                return 启动流程动作.无;
            case 3:
                return 启动流程动作.退出游戏;
            default:
                throw new InvalidOperationException($"主菜单项目{当前项目}不存在。");
        }
    }

    public void 返回主菜单()
    {
        阶段 = 启动画面阶段.主菜单;
        当前项目 = 0;
        最近提示 = null;
    }

    public void 游戏已经载入()
    {
        阶段 = 启动画面阶段.新游戏已经建立;
        最近提示 = null;
    }

    public void 显示主菜单提示(string 提示)
    {
        if (阶段 != 启动画面阶段.主菜单)
        {
            return;
        }

        最近提示 = 提示;
    }

    private static int? 查找项目(主菜单像素布局 布局, int X, int Y)
    {
        for (var i = 0; i < 布局.按钮.Count; i += 1)
        {
            if (布局.按钮[i].Contains(X, Y))
            {
                return i;
            }
        }

        return null;
    }
}
