using System.Text.Json;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using 引擎.核心.存档;
using 引擎.核心.状态;
using 引擎.剧本;
using 引擎.战斗;

namespace 引擎.表现.MonoGame;

public sealed record 兼容引擎运行配置(
    int? 自动退出帧 = null,
    string? 模组包目录 = null,
    string? 验收截图路径 = null,
    string? 验收报告路径 = null,
    bool 跳过片头 = false,
    bool 验收自动开始新游戏 = false,
    bool 验收自动完整路线 = false,
    string? 存档目录 = null,
    string? 启动读档路径 = null,
    bool 验收稳定后保存 = false,
    string? 验收开场截图路径 = null,
    string? 验收画面截图目录 = null,
    string? 验收自动打开菜单页 = null);

public sealed class 兼容引擎游戏 : Game
{
    private enum 战斗菜单命令
    {
        普通攻击,
        打开招式,
        打开道具,
        打开交换,
        打开绝技,
        围攻,
        绝技,
        待命,
        取消,
        选择招式,
        选择道具,
        选择交换槽,
        选择绝技,
    }

    private sealed record 战斗菜单项(
        战场菜单显示项 显示,
        战斗菜单命令 命令,
        int? 编号 = null);

    private static readonly JsonSerializerOptions 报告Json选项 = new() { WriteIndented = true };
    private readonly GraphicsDeviceManager 图形;
    private readonly 兼容引擎运行配置 配置;
    private readonly 输入边沿服务 输入服务 = new();
    private readonly 主菜单像素布局 菜单布局 = 主菜单像素布局.建立();
    private readonly 启动流程状态机 启动流程;
    private readonly List<Texture2D> 纹理资源 = [];
    private readonly Dictionary<Guid, Texture2D> R人物纹理 = [];
    private readonly Dictionary<int, Texture2D> 战场人物纹理 = [];
    private readonly HashSet<string> 已保存验收画面 = new(StringComparer.Ordinal);
    private readonly 游戏内菜单状态 游戏内菜单 = new();
    private readonly int[] 自动R路线 =
    [
        1002, 32, 1005,
        1004, 916, 38, 914,
        1008, 914, 1005,
        1003, 4, 1005,
        1001,
    ];
    private SpriteBatch? 图像批次;
    private RenderTarget2D? 基准画布;
    private 模组表现资源库? 资源库;
    private 音频播放服务? 音频;
    private Windows片头播放器? 片头;
    private Texture2D? 标题画面;
    private Texture2D? 菜单画面;
    private Texture2D? 剧情背景;
    private Texture2D? 剧情界面;
    private Texture2D? 战场底图;
    private Texture2D? 战场界面;
    private Texture2D? 单挑界面;
    private Texture2D? 单挑我方人物;
    private Texture2D? 单挑敌方人物;
    private Texture2D? 游戏内菜单画面;
    private 已解码画面? 原版工具栏画面;
    private 游戏状态容器? 当前游戏;
    private 第一阶段EEX解释器? 剧本解释器;
    private 自由R事件派发器? 自由R派发器;
    private S战场事件派发器? S战场派发器;
    private 剧本推进结果? 剧本结果;
    private 第一阶段战斗控制器? 战斗控制器;
    private 游戏状态摘要? 新游戏摘要;
    private int 已更新帧数;
    private int 上次菜单项目 = -1;
    private string? 上次菜单提示;
    private bool 已尝试打开片头;
    private bool 自动新游戏已执行;
    private bool 截图已写;
    private bool 开场截图已写;
    private bool 报告已写;
    private bool 验收菜单已打开;
    private bool 片头打开成功;
    private bool 片头确认播放;
    private string? 片头错误;
    private 输入边沿事件? 最近输入;
    private int 剧情当前选择;
    private string 姓名输入 = "";
    private int 已显示背景编号 = int.MinValue;
    private int? 已同步音乐;
    private int? 已同步音效;
    private string R人物纹理签名 = "";
    private string 战场人物纹理签名 = "";
    private string 单挑纹理签名 = "";
    private string 游戏内菜单画面签名 = "";
    private bool 自由R需要刷新;
    private bool 自由R正在无点击刷新;
    private bool 自由R正在点击;
    private bool 自由R等待输入;
    private int 自动R路线位置;
    private 游戏状态? 最近完成状态;
    private bool 失败已经稳定返回主菜单;
    private Guid? 当前父存档ID;
    private string? 最后保存路径;
    private string? 读档来源路径;
    private string? 存档提示;
    private int? 战斗动画记录号;
    private int 战斗动画开始帧;
    private string? 战斗消息;
    private int 战斗消息截止帧;
    private 战场菜单页面 战斗菜单页 = 战场菜单页面.主菜单;
    private int 战斗菜单选择;

    public 兼容引擎游戏(int? 自动退出帧 = null)
        : this(new 兼容引擎运行配置(自动退出帧))
    {
    }

    public 兼容引擎游戏(兼容引擎运行配置 配置)
    {
        if (配置.自动退出帧 is not null)
        {
            ArgumentOutOfRangeException.ThrowIfNegativeOrZero(配置.自动退出帧.Value);
        }

        this.配置 = 配置;
        启动流程 = new 启动流程状态机(
            配置.跳过片头 || string.IsNullOrWhiteSpace(配置.模组包目录));
        图形 = new GraphicsDeviceManager(this)
        {
            PreferredBackBufferWidth = 游戏画面规格.基准宽,
            PreferredBackBufferHeight = 游戏画面规格.基准高,
            SynchronizeWithVerticalRetrace = true,
        };

        IsFixedTimeStep = true;
        TargetElapsedTime = 游戏画面规格.逻辑更新时间;
        IsMouseVisible = true;
        Window.AllowUserResizing = true;
        Window.Title = "新金庸群侠传2 - 曹操传兼容引擎";
        Window.TextInput += (_, 事件) => 接收文字输入(事件.Character);
    }

    protected override void LoadContent()
    {
        图像批次 = new SpriteBatch(GraphicsDevice);
        基准画布 = new RenderTarget2D(
            GraphicsDevice,
            游戏画面规格.基准宽,
            游戏画面规格.基准高,
            false,
            SurfaceFormat.Color,
            DepthFormat.None,
            0,
            RenderTargetUsage.PreserveContents);

        if (配置.模组包目录 is not null)
        {
            资源库 = new 模组表现资源库(配置.模组包目录);
            标题画面 = 建立并登记(资源库.读取Logo画面(0));
            原版工具栏画面 = 资源库.读取原版工具栏();
            音频 = new 音频播放服务(资源库);
            音频.加载第一阶段全部资源();
        }

        if (!string.IsNullOrWhiteSpace(配置.启动读档路径))
        {
            读取存档(配置.启动读档路径);
        }

        刷新菜单画面();
        base.LoadContent();
    }

    protected override void Update(GameTime gameTime)
    {
        已更新帧数 += 1;
        最近输入 = 输入服务.更新(读取输入());
        音频?.每帧更新();
        if (战斗消息 is not null && 已更新帧数 >= 战斗消息截止帧)
        {
            战斗消息 = null;
            if (当前游戏?.当前状态.战场.进行中 == true)
            {
                刷新战场画面();
            }
        }

        if (战斗动画记录号 is not null)
        {
            if (已更新帧数 - 战斗动画开始帧 >= 20)
            {
                战斗动画记录号 = null;
            }

            刷新战场人物纹理();
        }

        if (启动流程.阶段 == 启动画面阶段.片头)
        {
            更新片头();
        }

        var 菜单已处理输入 = 游戏内菜单.已打开 && 更新游戏内菜单();
        var 动作 = 菜单已处理输入
            ? 启动流程动作.无
            : 启动流程.处理输入(最近输入, 菜单布局);
        if (启动流程.阶段 != 启动画面阶段.片头 && 片头 is not null)
        {
            关闭片头();
        }

        if ((配置.验收自动开始新游戏 || 配置.验收自动完整路线)
            && !自动新游戏已执行
            && 启动流程.阶段 == 启动画面阶段.主菜单
            && 已更新帧数 >= 5)
        {
            自动新游戏已执行 = true;
            动作 = 启动流程.执行当前项目();
        }

        执行动作(动作);
        if (!验收菜单已打开
            && !string.IsNullOrWhiteSpace(配置.验收自动打开菜单页)
            && 当前游戏 is not null
            && 工具栏功能可用())
        {
            验收菜单已打开 = true;
            打开验收菜单页(配置.验收自动打开菜单页);
            菜单已处理输入 = true;
        }
        if (!菜单已处理输入 && !游戏内菜单.已打开)
        {
            菜单已处理输入 = 处理工具栏和快捷键();
        }

        if (!菜单已处理输入 && !游戏内菜单.已打开)
        {
            if (当前游戏?.当前状态.战场.进行中 == true
                && 当前游戏.当前状态.战场.阶段 != "战前剧本"
                && !当前游戏.当前状态.战场.事件扫描中)
            {
                更新战斗();
            }
            else
            {
                更新剧情();
            }
        }
        同步逻辑画布和窗口();
        刷新菜单画面();
        刷新游戏内菜单画面();

        if (配置.验收稳定后保存
            && 最后保存路径 is null
            && (验收路线已经到达稳定结局() || 验收菜单已打开)
            && 当前游戏 is not null)
        {
            保存当前游戏("完整路线稳定边界验收");
        }

        if (配置.验收报告路径 is not null
            && !报告已写
            && (配置.验收截图路径 is null || 截图已写)
            && (!配置.验收自动完整路线
                && 已更新帧数 >= (
                    配置.启动读档路径 is not null && 配置.自动退出帧 is not null
                        ? Math.Max(1, 配置.自动退出帧.Value - 2)
                        : Math.Min(22, 配置.自动退出帧 ?? 22))
                || 配置.验收自动完整路线
                && (验收路线已经到达稳定结局()
                    || 已更新帧数 >= (配置.自动退出帧 ?? int.MaxValue) - 2)))
        {
            写验收报告();
            报告已写 = true;
        }

        if (配置.验收自动完整路线
            && 验收路线已经到达稳定结局()
            && (配置.验收报告路径 is null || 报告已写)
            && (配置.验收截图路径 is null || 截图已写))
        {
            Exit();
        }
        else if (Keyboard.GetState().IsKeyDown(Keys.Escape)
            && 当前游戏 is null
            && !游戏内菜单.已打开)
        {
            Exit();
        }
        else if (配置.自动退出帧 is not null && 已更新帧数 >= 配置.自动退出帧.Value)
        {
            Exit();
        }

        base.Update(gameTime);
    }

    private void 更新片头()
    {
        if (!已尝试打开片头 && 已更新帧数 >= 2)
        {
            已尝试打开片头 = true;
            if (资源库 is null)
            {
                启动流程.片头无法播放();
                片头错误 = "没有提供MOD包，无法取得片头视频。";
                return;
            }

            try
            {
                片头 = new Windows片头播放器();
                var 路径 = 资源库.取得已核对文件路径(资源库.音频视频.片头视频.包内相对路径);
                片头.打开并播放(
                    路径,
                    Window.Handle,
                    游戏画面规格.基准宽,
                    游戏画面规格.基准高);
                片头打开成功 = true;
            }
            catch (Exception 异常)
            {
                片头错误 = $"{异常.GetType().Name}: {异常.Message}";
                关闭片头();
                启动流程.片头无法播放();
                return;
            }
        }

        if (片头 is null)
        {
            return;
        }

        try
        {
            if (!片头确认播放)
            {
                片头确认播放 = 片头.正在播放;
            }

            if (片头.已自然结束())
            {
                关闭片头();
                启动流程.片头自然结束();
            }
        }
        catch (Exception 异常)
        {
            片头错误 = $"{异常.GetType().Name}: {异常.Message}";
            关闭片头();
            启动流程.片头无法播放();
        }
    }

    private void 执行动作(启动流程动作 动作)
    {
        switch (动作)
        {
            case 启动流程动作.无:
                return;
            case 启动流程动作.开始新游戏:
                建立新游戏();
                return;
            case 启动流程动作.读取存档:
                打开存档页面(游戏内菜单页.读取进度);
                return;
            case 启动流程动作.退出游戏:
                Exit();
                return;
            default:
                throw new InvalidOperationException($"未知启动动作：{动作}");
        }
    }

    private void 建立新游戏()
    {
        if (资源库 is null)
        {
            throw new InvalidOperationException("没有MOD包，不能建立新游戏。");
        }

        音频?.停止音乐();
        音频?.停止音效();
        var 状态 = 新游戏状态工厂.建立(
            资源库.模组包,
            Guid.NewGuid(),
            DateTimeOffset.UtcNow);
        游戏状态核对器.核对(状态, 资源库.模组包);
        当前游戏 = new 游戏状态容器(状态);
        最近完成状态 = null;
        失败已经稳定返回主菜单 = false;
        当前父存档ID = null;
        最后保存路径 = null;
        读档来源路径 = null;
        存档提示 = null;
        剧本解释器 = new 第一阶段EEX解释器(资源库.模组包);
        自由R派发器 = new 自由R事件派发器(剧本解释器);
        S战场派发器 = new S战场事件派发器(剧本解释器);
        战斗控制器 = new 第一阶段战斗控制器(资源库.模组包);
        剧本结果 = 剧本解释器.推进(状态);
        当前游戏.替换(剧本结果.状态);
        新游戏摘要 = 游戏状态比较器.生成摘要(状态);
        刷新剧情画面();
    }

    private string 取得存档目录()
    {
        if (!string.IsNullOrWhiteSpace(配置.存档目录))
        {
            return Path.GetFullPath(配置.存档目录);
        }

        return Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "曹操传兼容引擎",
            "新金庸群侠传2",
            "存档");
    }

    private bool 工具栏功能可用()
    {
        var 状态 = 当前游戏?.当前状态;
        if (状态 is null || 状态.战场.进行中 || 状态.单挑.进行中)
        {
            return false;
        }

        var 许可 = 状态.全局剧情.全局兼容状态
            .LastOrDefault(项 => string.Equals(项.名称, "R菜单许可", StringComparison.Ordinal))
            ?.值 ?? 0;
        return 许可 != 0
            && 状态.R剧情场景.自由R取得控制权
            && !状态.R剧情场景.事件扫描中
            && !状态.剧本解释器.正在执行
            && 状态.剧本解释器.等待类型 == 剧本等待类型.无;
    }

    private bool 保存功能可用()
    {
        var 状态 = 当前游戏?.当前状态;
        if (状态 is null
            || !状态.错误与诊断.可以继续运行
            || 状态.单挑.进行中)
        {
            return false;
        }

        return 状态.战场.进行中 || 工具栏功能可用();
    }

    private bool 处理工具栏和快捷键()
    {
        if (当前游戏 is null || 最近输入 is null)
        {
            return false;
        }

        var 功能可用 = 工具栏功能可用();
        var 保存可用 = 保存功能可用();
        if (最近输入.新按键.Contains(游戏输入键.保存))
        {
            if (保存可用)
            {
                打开存档页面(游戏内菜单页.保存进度);
            }
            return true;
        }

        if (最近输入.新鼠标右键 && 功能可用)
        {
            打开存档页面(游戏内菜单页.保存进度);
            return true;
        }

        if (!最近输入.新鼠标左键 || !最近输入.鼠标在画布内)
        {
            return false;
        }

        var 按钮 = 游戏内菜单状态.命中工具栏按钮(最近输入.鼠标逻辑X, 最近输入.鼠标逻辑Y);
        if (按钮 is null)
        {
            return false;
        }

        if (按钮 == 0)
        {
            游戏内菜单.打开(游戏内菜单页.退出确认);
        }
        else if (按钮 == 1 && 保存可用)
        {
            打开存档页面(游戏内菜单页.保存进度);
        }
        else if (功能可用)
        {
            switch (按钮.Value)
            {
                case 2:
                    打开存档页面(游戏内菜单页.读取进度);
                    break;
                case 3:
                    游戏内菜单.打开(游戏内菜单页.系统设置);
                    break;
                case 4:
                    游戏内菜单.打开(游戏内菜单页.部队装备);
                    break;
                case 5:
                    游戏内菜单.打开(游戏内菜单页.背包物品);
                    break;
                case 6:
                    游戏内菜单.打开(游戏内菜单页.人物情报);
                    break;
                case 7:
                    游戏内菜单.打开(游戏内菜单页.宝物图鉴);
                    break;
            }
        }

        return true;
    }

    private void 打开存档页面(游戏内菜单页 页面)
    {
        游戏内菜单.打开(页面);
        刷新存档目录();
    }

    private void 打开验收菜单页(string 页面)
    {
        if (!Enum.TryParse<游戏内菜单页>(页面, ignoreCase: false, out var 结果)
            || 结果 == 游戏内菜单页.无)
        {
            throw new ArgumentException($"未知验收菜单页：{页面}");
        }

        if (结果 is 游戏内菜单页.保存进度 or 游戏内菜单页.读取进度)
        {
            打开存档页面(结果);
        }
        else
        {
            游戏内菜单.打开(结果);
        }
    }

    private void 刷新存档目录()
    {
        游戏内菜单.存档 = 新引擎存档目录.列出(取得存档目录());
        if (游戏内菜单.存档.Count == 0)
        {
            游戏内菜单.选择位置 = 0;
            游戏内菜单.滚动位置 = 0;
            return;
        }

        游戏内菜单.选择位置 = Math.Clamp(游戏内菜单.选择位置, 0, 游戏内菜单.存档.Count - 1);
        修正菜单滚动(游戏内菜单状态.存档可见行数);
    }

    private bool 更新游戏内菜单()
    {
        if (最近输入 is null)
        {
            return true;
        }

        if (最近输入.新按键.Contains(游戏输入键.取消))
        {
            if (游戏内菜单.当前页 == 游戏内菜单页.部队装备
                && 游戏内菜单.装备阶段 != 部队装备操作阶段.浏览人物)
            {
                游戏内菜单.装备阶段 = 游戏内菜单.装备阶段 == 部队装备操作阶段.选择仓库物品
                    ? 部队装备操作阶段.选择槽位
                    : 部队装备操作阶段.浏览人物;
                游戏内菜单.选择位置 = 游戏内菜单.装备槽选择位置;
                游戏内菜单.滚动位置 = 0;
                游戏内菜单.提示 = null;
                return true;
            }

            if (游戏内菜单.确认删除)
            {
                游戏内菜单.确认删除 = false;
                游戏内菜单.提示 = null;
            }
            else
            {
                游戏内菜单.关闭();
            }
            return true;
        }

        if (最近输入.新鼠标右键)
        {
            游戏内菜单.关闭();
            return true;
        }

        var 数量 = 当前页面项目数();
        if (最近输入.新按键.Contains(游戏输入键.上) && 数量 > 0)
        {
            游戏内菜单.选择位置 = (游戏内菜单.选择位置 + 数量 - 1) % 数量;
            游戏内菜单.确认删除 = false;
            修正菜单滚动(页面可见行数());
        }
        else if (最近输入.新按键.Contains(游戏输入键.下) && 数量 > 0)
        {
            游戏内菜单.选择位置 = (游戏内菜单.选择位置 + 1) % 数量;
            游戏内菜单.确认删除 = false;
            修正菜单滚动(页面可见行数());
        }

        if (游戏内菜单.当前页 == 游戏内菜单页.系统设置)
        {
            if (最近输入.新按键.Contains(游戏输入键.左)) 调整音量(-1);
            if (最近输入.新按键.Contains(游戏输入键.右)) 调整音量(1);
        }
        else if (游戏内菜单.当前页 == 游戏内菜单页.部队装备 && 数量 > 0)
        {
            var 人物数 = 当前游戏?.当前状态.队伍与人物.当前队伍人物号.Count ?? 0;
            if (游戏内菜单.装备阶段 == 部队装备操作阶段.浏览人物
                && 最近输入.新按键.Contains(游戏输入键.左)
                && 人物数 > 0)
            {
                游戏内菜单.人物选择位置 =
                    (游戏内菜单.人物选择位置 + 人物数 - 1) % 人物数;
            }
            if (游戏内菜单.装备阶段 == 部队装备操作阶段.浏览人物
                && 最近输入.新按键.Contains(游戏输入键.右)
                && 人物数 > 0)
            {
                游戏内菜单.人物选择位置 =
                    (游戏内菜单.人物选择位置 + 1) % 人物数;
            }
        }

        处理菜单鼠标(数量);

        if (最近输入.新按键.Contains(游戏输入键.删除)
            && 游戏内菜单.当前页 is 游戏内菜单页.保存进度 or 游戏内菜单页.读取进度
            && 游戏内菜单.存档.Count > 0)
        {
            删除当前存档();
        }

        if (最近输入.新按键.Contains(游戏输入键.确认))
        {
            执行菜单确认();
        }

        return true;
    }

    private int 当前页面项目数()
    {
        var 状态 = 当前游戏?.当前状态;
        return 游戏内菜单.当前页 switch
        {
            游戏内菜单页.保存进度 or 游戏内菜单页.读取进度 => 游戏内菜单.存档.Count,
            游戏内菜单页.系统设置 => 2,
            游戏内菜单页.部队装备 => 游戏内菜单.装备阶段 switch
            {
                部队装备操作阶段.浏览人物 => 状态?.队伍与人物.当前队伍人物号.Count ?? 0,
                部队装备操作阶段.选择槽位 => 3,
                部队装备操作阶段.选择仓库物品 => 取得可装备仓库项().Length + 1,
                _ => 0,
            },
            游戏内菜单页.背包物品 => 状态?.背包和金钱.物品.Count(项 => 项.数量 > 0) ?? 0,
            游戏内菜单页.人物情报 => 状态?.队伍与人物.人物.Count(项 => 项.加入状态 != 人物加入状态.未加入) ?? 0,
            游戏内菜单页.宝物图鉴 => 资源库?.模组包.物品.Count(项 => 项.宝物图鉴标记 != 0) ?? 0,
            _ => 0,
        };
    }

    private int 页面可见行数() => 游戏内菜单.当前页 switch
    {
        游戏内菜单页.保存进度 or 游戏内菜单页.读取进度 => 游戏内菜单状态.存档可见行数,
        游戏内菜单页.背包物品 => 8,
        游戏内菜单页.人物情报 => 游戏内菜单状态.人物情报可见行数,
        游戏内菜单页.宝物图鉴 => 游戏内菜单状态.宝物图鉴可见行数,
        游戏内菜单页.部队装备 => 游戏内菜单.装备阶段 == 部队装备操作阶段.选择仓库物品 ? 6 : 3,
        _ => 1,
    };

    private void 修正菜单滚动(int 可见行)
    {
        if (游戏内菜单.选择位置 < 游戏内菜单.滚动位置)
        {
            游戏内菜单.滚动位置 = 游戏内菜单.选择位置;
        }
        else if (游戏内菜单.选择位置 >= 游戏内菜单.滚动位置 + 可见行)
        {
            游戏内菜单.滚动位置 = 游戏内菜单.选择位置 - 可见行 + 1;
        }
    }

    private void 处理菜单鼠标(int 数量)
    {
        if (最近输入 is null || !最近输入.新鼠标左键 || !最近输入.鼠标在画布内)
        {
            return;
        }

        if (游戏内菜单.当前页 is 游戏内菜单页.保存进度 or 游戏内菜单页.读取进度)
        {
            处理存档页鼠标(数量);
            return;
        }

        if (最近输入.鼠标逻辑Y is >= 407 and < 435)
        {
            if (最近输入.鼠标逻辑X is >= 478 and < 560)
            {
                if (游戏内菜单.当前页 == 游戏内菜单页.部队装备
                    && 游戏内菜单.装备阶段 != 部队装备操作阶段.浏览人物)
                {
                    游戏内菜单.装备阶段 = 游戏内菜单.装备阶段 == 部队装备操作阶段.选择仓库物品
                        ? 部队装备操作阶段.选择槽位
                        : 部队装备操作阶段.浏览人物;
                    游戏内菜单.选择位置 = 游戏内菜单.装备槽选择位置;
                    游戏内菜单.滚动位置 = 0;
                }
                else
                {
                    游戏内菜单.关闭();
                }
                return;
            }
            if (最近输入.鼠标逻辑X is >= 76 and < 158)
            {
                if (游戏内菜单.当前页 == 游戏内菜单页.部队装备 && 数量 > 0)
                {
                    if (游戏内菜单.装备阶段 == 部队装备操作阶段.浏览人物)
                    {
                        游戏内菜单.人物选择位置 =
                            (游戏内菜单.人物选择位置 + 数量 - 1) % 数量;
                    }
                    else
                    {
                        执行部队装备确认();
                    }
                }
                else
                {
                    执行菜单确认();
                }
                return;
            }
            if (最近输入.鼠标逻辑X is >= 166 and < 248)
            {
                if (游戏内菜单.当前页 == 游戏内菜单页.部队装备 && 数量 > 0)
                {
                    if (游戏内菜单.装备阶段 == 部队装备操作阶段.浏览人物)
                    {
                        游戏内菜单.人物选择位置 =
                            (游戏内菜单.人物选择位置 + 1) % 数量;
                    }
                }
                else if (游戏内菜单.当前页 is 游戏内菜单页.保存进度 or 游戏内菜单页.读取进度
                    && 游戏内菜单.存档.Count > 0)
                {
                    删除当前存档();
                }
                return;
            }
        }

        if (数量 == 0)
        {
            return;
        }

        int? 命中 = null;
        if (游戏内菜单.当前页 == 游戏内菜单页.系统设置)
        {
            var 点 = new Microsoft.Xna.Framework.Point(最近输入.鼠标逻辑X, 最近输入.鼠标逻辑Y);
            if (游戏内菜单状态.设置音乐区域.Contains(点)) 命中 = 0;
            if (游戏内菜单状态.设置音效区域.Contains(点)) 命中 = 1;
        }
        else if (游戏内菜单.当前页 == 游戏内菜单页.部队装备)
        {
            if (游戏内菜单.装备阶段 == 部队装备操作阶段.选择槽位
                && 最近输入.鼠标逻辑X is >= 244 and < 580)
            {
                var 行 = (最近输入.鼠标逻辑Y - 264) / 24;
                if (行 is >= 0 and < 3) 命中 = 行;
            }
            else if (游戏内菜单.装备阶段 == 部队装备操作阶段.选择仓库物品
                && 最近输入.鼠标逻辑X is >= 244 and < 580)
            {
                var 行 = (最近输入.鼠标逻辑Y - 262) / 21;
                if (行 is >= 0 and < 4) 命中 = 游戏内菜单.滚动位置 + 行;
            }
        }
        else if (游戏内菜单.当前页 == 游戏内菜单页.背包物品)
        {
            var 行 = (最近输入.鼠标逻辑Y - 146) / 29;
            if (最近输入.鼠标逻辑X is >= 76 and < 560 && 行 is >= 0 and < 8) 命中 = 游戏内菜单.滚动位置 + 行;
        }
        else if (游戏内菜单.当前页 == 游戏内菜单页.人物情报)
        {
            var 行 = (最近输入.鼠标逻辑Y - 游戏内菜单状态.人物情报列表区域.Y) / 游戏内菜单状态.人物情报行高;
            if (最近输入.鼠标逻辑X is >= 48 and < 286 && 行 is >= 0 and < 游戏内菜单状态.人物情报可见行数) 命中 = 游戏内菜单.滚动位置 + 行;
        }
        else if (游戏内菜单.当前页 == 游戏内菜单页.宝物图鉴)
        {
            var 行 = (最近输入.鼠标逻辑Y - 游戏内菜单状态.宝物图鉴列表区域.Y) / 游戏内菜单状态.宝物图鉴行高;
            if (最近输入.鼠标逻辑X is >= 76 and < 560 && 行 is >= 0 and < 游戏内菜单状态.宝物图鉴可见行数) 命中 = 游戏内菜单.滚动位置 + 行;
        }

        if (命中 is not null && 命中 >= 0 && 命中 < 数量)
        {
            if (游戏内菜单.当前页 == 游戏内菜单页.系统设置)
            {
                游戏内菜单.选择位置 = 命中.Value;
                调整音量(最近输入.鼠标逻辑X < 306 ? -1 : 1);
            }
            else if (游戏内菜单.选择位置 == 命中 && 游戏内菜单.当前页 is 游戏内菜单页.读取进度)
            {
                执行菜单确认();
            }
            else
            {
                游戏内菜单.选择位置 = 命中.Value;
                游戏内菜单.确认删除 = false;
            }
        }
    }

    private void 处理存档页鼠标(int 数量)
    {
        var 点 = new Microsoft.Xna.Framework.Point(最近输入!.鼠标逻辑X, 最近输入.鼠标逻辑Y);
        if (游戏内菜单状态.存档返回按钮.Contains(点))
        {
            游戏内菜单.关闭();
            return;
        }
        if (游戏内菜单状态.存档主要按钮.Contains(点))
        {
            执行菜单确认();
            return;
        }
        if (游戏内菜单状态.存档删除按钮.Contains(点) && 数量 > 0)
        {
            删除当前存档();
            return;
        }
        if (数量 == 0 || !游戏内菜单状态.存档列表区域.Contains(点))
        {
            return;
        }

        var 行 = (点.Y - 游戏内菜单状态.存档列表区域.Y) / 游戏内菜单状态.存档行高;
        if (行 < 0 || 行 >= 游戏内菜单状态.存档可见行数)
        {
            return;
        }
        var 命中 = 游戏内菜单.滚动位置 + 行;
        if (命中 < 0 || 命中 >= 数量)
        {
            return;
        }
        if (游戏内菜单.选择位置 == 命中 && 游戏内菜单.当前页 == 游戏内菜单页.读取进度)
        {
            执行菜单确认();
            return;
        }
        游戏内菜单.选择位置 = 命中;
        游戏内菜单.确认删除 = false;
    }

    private void 执行菜单确认()
    {
        switch (游戏内菜单.当前页)
        {
            case 游戏内菜单页.保存进度:
                var 名称 = string.IsNullOrWhiteSpace(游戏内菜单.存档名称)
                    ? $"手动存档 {DateTime.Now:MM-dd HH:mm}"
                    : 游戏内菜单.存档名称.Trim();
                if (保存当前游戏("玩家手动保存", 名称))
                {
                    游戏内菜单.提示 = $"保存成功：{名称}";
                    游戏内菜单.存档名称 = "";
                    刷新存档目录();
                }
                else
                {
                    游戏内菜单.提示 = 存档提示;
                }
                break;
            case 游戏内菜单页.读取进度:
                if (游戏内菜单.存档.Count == 0) break;
                var 项 = 游戏内菜单.存档[Math.Clamp(游戏内菜单.选择位置, 0, 游戏内菜单.存档.Count - 1)];
                if (!项.可以读取)
                {
                    游戏内菜单.提示 = $"这个存档不能读取：{项.错误}";
                }
                else if (读取存档(项.文件路径))
                {
                    游戏内菜单.关闭();
                }
                else
                {
                    游戏内菜单.提示 = 存档提示;
                }
                break;
            case 游戏内菜单页.部队装备:
                执行部队装备确认();
                break;
            case 游戏内菜单页.退出确认:
                返回标题画面();
                break;
        }
    }

    private void 执行部队装备确认()
    {
        if (当前游戏 is null || 资源库 is null)
        {
            return;
        }

        var 队伍 = 当前游戏.当前状态.队伍与人物.当前队伍人物号;
        if (队伍.Count == 0)
        {
            游戏内菜单.提示 = "当前没有可以管理装备的队员。";
            return;
        }

        if (游戏内菜单.装备阶段 == 部队装备操作阶段.浏览人物)
        {
            游戏内菜单.装备阶段 = 部队装备操作阶段.选择槽位;
            游戏内菜单.选择位置 = 0;
            游戏内菜单.装备槽选择位置 = 0;
            游戏内菜单.提示 = "请选择武器、防具或辅助装备。";
            return;
        }

        if (游戏内菜单.装备阶段 == 部队装备操作阶段.选择槽位)
        {
            游戏内菜单.装备槽选择位置 = Math.Clamp(游戏内菜单.选择位置, 0, 2);
            游戏内菜单.装备阶段 = 部队装备操作阶段.选择仓库物品;
            游戏内菜单.选择位置 = 0;
            游戏内菜单.滚动位置 = 0;
            游戏内菜单.提示 = "选择仓库装备；第一项可以卸下当前装备。";
            return;
        }

        var 人物号 = 队伍[Math.Clamp(游戏内菜单.人物选择位置, 0, 队伍.Count - 1)];
        var 槽位 = (装备槽位)Math.Clamp(游戏内菜单.装备槽选择位置, 0, 2);
        装备事务结果 结果;
        if (游戏内菜单.选择位置 == 0)
        {
            结果 = 当前版本装备与商店规则.卸下装备(
                当前游戏.当前状态,
                资源库.模组包.DATA,
                人物号,
                槽位);
        }
        else
        {
            var 仓库 = 取得可装备仓库项();
            var 位置 = 游戏内菜单.选择位置 - 1;
            if (位置 < 0 || 位置 >= 仓库.Length)
            {
                游戏内菜单.提示 = "选择的仓库装备已经不存在，请重新选择。";
                return;
            }

            结果 = 当前版本装备与商店规则.装备仓库物品(
                当前游戏.当前状态,
                资源库.模组包.DATA,
                人物号,
                仓库[位置].实例ID);
        }

        if (结果.成功)
        {
            当前游戏.替换(结果.状态);
            游戏内菜单.装备阶段 = 部队装备操作阶段.选择槽位;
            游戏内菜单.选择位置 = 游戏内菜单.装备槽选择位置;
        }
        游戏内菜单.提示 = 结果.说明;
    }

    private 装备实例状态[] 取得可装备仓库项()
    {
        if (当前游戏 is null || 资源库 is null)
        {
            return [];
        }

        var 状态 = 当前游戏.当前状态;
        var 队伍 = 状态.队伍与人物.当前队伍人物号;
        if (队伍.Count == 0)
        {
            return [];
        }

        var 人物号 = 队伍[Math.Clamp(游戏内菜单.人物选择位置, 0, 队伍.Count - 1)];
        var 人物 = 状态.队伍与人物.人物[人物号];
        var 槽位 = (装备槽位)Math.Clamp(游戏内菜单.装备槽选择位置, 0, 2);
        return 状态.背包和金钱.装备实例
            .Where(项 => 项.物品号 >= 0
                && 项.物品号 < 资源库.模组包.DATA.基础物品.Count
                && 当前版本装备与商店规则.取得装备槽位(
                    资源库.模组包.DATA.基础物品[项.物品号]) == 槽位
                && 当前版本装备与商店规则.可以装备(
                    资源库.模组包.DATA,
                    人物.职业号,
                    项.物品号))
            .OrderBy(项 => 项.物品号)
            .ThenBy(项 => 项.等级)
            .ThenBy(项 => 项.经验)
            .ToArray();
    }

    private void 删除当前存档()
    {
        var 项 = 游戏内菜单.存档[Math.Clamp(游戏内菜单.选择位置, 0, 游戏内菜单.存档.Count - 1)];
        if (!游戏内菜单.确认删除)
        {
            游戏内菜单.确认删除 = true;
            游戏内菜单.提示 = $"准备删除：{项.文件名}";
            return;
        }

        try
        {
            新引擎存档目录.删除(取得存档目录(), 项.文件路径);
            游戏内菜单.提示 = "存档已经删除。";
            游戏内菜单.确认删除 = false;
            刷新存档目录();
        }
        catch (Exception 异常) when (异常 is IOException or UnauthorizedAccessException or InvalidDataException)
        {
            游戏内菜单.提示 = $"删除失败：{异常.Message}";
        }
    }

    private void 调整音量(int 增量)
    {
        if (当前游戏 is null)
        {
            return;
        }

        var 状态 = 当前游戏.当前状态;
        var 音频状态 = 状态.音频;
        if (游戏内菜单.选择位置 == 0)
        {
            音频状态 = 音频状态 with { 音乐音量 = Math.Clamp(音频状态.音乐音量 + 增量 / 10f, 0, 1) };
            已同步音乐 = null;
        }
        else
        {
            音频状态 = 音频状态 with { 音效音量 = Math.Clamp(音频状态.音效音量 + 增量 / 10f, 0, 1) };
            已同步音效 = null;
        }
        当前游戏.替换(状态 with { 音频 = 音频状态 });
        同步音频和背景();
    }

    private void 返回标题画面()
    {
        if (当前游戏 is not null)
        {
            最近完成状态 = 当前游戏.当前状态;
        }
        当前游戏 = null;
        剧本结果 = null;
        剧本解释器 = null;
        自由R派发器 = null;
        S战场派发器 = null;
        战斗控制器 = null;
        音频?.停止音乐();
        音频?.停止音效();
        游戏内菜单.关闭();
        启动流程.返回主菜单();
        已显示背景编号 = int.MinValue;
        R人物纹理签名 = "";
        战场人物纹理签名 = "";
        单挑纹理签名 = "";
    }

    private bool 保存当前游戏(string 原因, string 玩家备注 = "")
    {
        if (当前游戏 is null || 资源库 is null)
        {
            return false;
        }

        try
        {
            var 写出 = 新引擎存档写入器.保存(
                当前游戏.当前状态,
                资源库.模组包,
                取得存档目录(),
                当前父存档ID,
                原因,
                玩家备注,
                DateTimeOffset.UtcNow,
                Guid.NewGuid());
            当前父存档ID = 写出.头.存档ID;
            最后保存路径 = 写出.文件路径;
            存档提示 = $"保存成功：{Path.GetFileName(写出.文件路径)}";
            Window.Title = $"新金庸群侠传2 - {存档提示}";
            return true;
        }
        catch (Exception 异常) when (
            异常 is IOException
            or UnauthorizedAccessException
            or InvalidDataException
            or 游戏状态核对异常)
        {
            存档提示 = $"保存失败：{异常.Message}";
            Window.Title = $"新金庸群侠传2 - {存档提示}";
            return false;
        }
    }

    private bool 读取存档(string 路径)
    {
        if (资源库 is null)
        {
            启动流程.显示主菜单提示("没有MOD包，不能读取存档。");
            return false;
        }

        var 读取 = 新引擎存档读取器.尝试读取(Path.GetFullPath(路径), 资源库.模组包);
        if (!读取.成功)
        {
            启动流程.显示主菜单提示(
                $"读档失败：{读取.错误!.阶段}/{读取.错误.说明}");
            存档提示 = $"读档失败：{读取.错误.阶段}/{读取.错误.说明}";
            return false;
        }

        当前父存档ID = 读取.头!.存档ID;
        读档来源路径 = Path.GetFullPath(路径);
        存档提示 = $"读档成功：{Path.GetFileName(路径)}";
        接管已有状态(读取.状态!);
        启动流程.游戏已经载入();
        Window.Title = $"新金庸群侠传2 - {存档提示}";
        return true;
    }

    private void 接管已有状态(游戏状态 状态)
    {
        if (资源库 is null)
        {
            throw new InvalidOperationException("没有MOD包，不能接管存档状态。");
        }

        游戏状态核对器.核对(状态, 资源库.模组包);
        当前游戏 = new 游戏状态容器(状态);
        最近完成状态 = null;
        失败已经稳定返回主菜单 = false;
        剧本解释器 = new 第一阶段EEX解释器(资源库.模组包);
        自由R派发器 = new 自由R事件派发器(剧本解释器);
        S战场派发器 = new S战场事件派发器(剧本解释器);
        战斗控制器 = new 第一阶段战斗控制器(资源库.模组包);
        剧本结果 = 恢复剧本推进结果(状态);
        当前游戏.替换(剧本结果.状态);
        新游戏摘要 = 游戏状态比较器.生成摘要(状态);
        自由R等待输入 = 状态.R剧情场景.自由R取得控制权
            && !状态.R剧情场景.事件扫描中
            && !状态.剧本解释器.正在执行;
        已显示背景编号 = int.MinValue;
        已同步音乐 = null;
        已同步音效 = null;
        if (状态.战场.地图号 >= 0)
        {
            替换纹理(ref 战场底图, 资源库.读取战场底图(状态.战场.地图号));
            刷新战场画面();
        }

        同步音频和背景();
        刷新剧情画面();
    }

    private 剧本推进结果 恢复剧本推进结果(游戏状态 状态)
    {
        if (剧本解释器 is null)
        {
            throw new InvalidOperationException("剧本解释器没有初始化。");
        }

        if (!状态.错误与诊断.可以继续运行)
        {
            return new 剧本推进结果(状态, 剧本推进结果类型.错误, null, []);
        }

        if (状态.剧本解释器.等待类型 != 剧本等待类型.无
            || 状态.剧本解释器.正在执行)
        {
            return 剧本解释器.推进(状态);
        }

        if (状态.全局剧情.下一剧本 is not null)
        {
            return new 剧本推进结果(
                状态,
                剧本推进结果类型.请求切换剧本,
                null,
                []);
        }

        return new 剧本推进结果(
            状态,
            剧本推进结果类型.场景结束,
            null,
            []);
    }

    private void 更新剧情()
    {
        if (当前游戏 is null || 剧本解释器 is null || 剧本结果 is null)
        {
            return;
        }

        if (剧本结果.类型 == 剧本推进结果类型.等待)
        {
            var 等待 = 剧本结果.等待!;
            剧本输入? 输入 = null;
            switch (等待.类型)
            {
                case 剧本等待类型.延时:
                    输入 = new 剧本输入(
                        等待.任务ID,
                        经过兼容时间格: 配置.验收自动完整路线
                            ? long.MaxValue
                            : 游戏画面规格.每次逻辑更新推进兼容时间格);
                    break;
                case 剧本等待类型.文字
                    when 最近输入!.新按键.Contains(游戏输入键.确认)
                         || 最近输入.新鼠标左键
                         || 配置.验收自动完整路线 && 已更新帧数 % 2 == 0:
                    var 文字页 = 剧情文字分页器.拆分(等待.文字 ?? "");
                    var 当前文字页 = 剧本结果.状态.剧本解释器.等待数据?.当前页 ?? 0;
                    输入 = 当前文字页 + 1 < 文字页.Count
                        ? new 剧本输入(等待.任务ID, 翻到下一页: true)
                        : new 剧本输入(等待.任务ID, 已确认: true);
                    break;
                case 剧本等待类型.选择:
                    更新选择位置(等待.选项.Count);
                    if (最近输入!.新按键.Contains(游戏输入键.确认)
                        || 最近输入.新鼠标左键
                        || 配置.验收自动完整路线)
                    {
                        输入 = new 剧本输入(等待.任务ID, 选择位置: 剧情当前选择);
                    }

                    break;
                case 剧本等待类型.姓名输入
                    when 最近输入!.新按键.Contains(游戏输入键.确认)
                         && !string.IsNullOrWhiteSpace(姓名输入)
                         || 配置.验收自动完整路线:
                    if (配置.验收自动完整路线 && string.IsNullOrWhiteSpace(姓名输入))
                    {
                        姓名输入 = "金权";
                    }

                    输入 = new 剧本输入(等待.任务ID, 输入文字: 姓名输入);
                    break;
                case 剧本等待类型.R人物移动:
                    输入 = new 剧本输入(等待.任务ID, 外部任务已完成: true);
                    break;
                case 剧本等待类型.单挑:
                    if (剧本结果.状态.单挑.结果码 is null)
                    {
                        更新选择位置(等待.选项.Count);
                        var 鼠标选择 = 最近输入!.新鼠标左键 && 最近输入.鼠标在画布内
                            ? 单挑界面画面工厂.命中选项(
                                最近输入.鼠标逻辑X,
                                最近输入.鼠标逻辑Y)
                            : null;
                        if (鼠标选择 is int 选择位置)
                        {
                            剧情当前选择 = 选择位置;
                        }

                        if (最近输入!.新按键.Contains(游戏输入键.确认)
                            || 鼠标选择 is not null
                            || 配置.验收自动完整路线)
                        {
                            var 选择 = 配置.验收自动完整路线
                                ? 选择自动单挑招式(剧本结果.状态)
                                : 剧情当前选择;
                            var 新状态 = 第一阶段单挑系统.提交选择(剧本结果.状态, 选择);
                            剧本结果 = 剧本结果 with { 状态 = 新状态 };
                            当前游戏.替换(新状态);
                            刷新剧情画面();
                        }
                    }
                    else if (最近输入!.新按键.Contains(游戏输入键.确认)
                             || 最近输入.新鼠标左键
                             || 配置.验收自动完整路线)
                    {
                        输入 = new 剧本输入(等待.任务ID, 外部任务已完成: true);
                    }

                    break;
            }

            if (输入 is not null)
            {
                剧本结果 = 剧本结果.状态.R剧情场景.事件扫描中
                    ? 自由R派发器!.继续(剧本结果.状态, 输入)
                    : 剧本结果.状态.战场.事件扫描中
                        ? S战场派发器!.继续(剧本结果.状态, 输入)
                        : 剧本解释器.推进(剧本结果.状态, 输入);
                当前游戏.替换(剧本结果.状态);
                if (剧本结果.等待?.类型 != 剧本等待类型.选择)
                {
                    剧情当前选择 = 0;
                }

                刷新剧情画面();
            }
        }

        if (剧本结果.类型 == 剧本推进结果类型.请求切换剧本)
        {
            var 请求 = 剧本结果.状态.全局剧情.下一剧本
                ?? throw new InvalidOperationException("剧本请求切换，但没有保存目标剧本。");
            var 状态 = 剧本解释器.装入剧本(
                剧本结果.状态,
                请求,
                "执行真实0x11剧本跳转");
            剧本结果 = 剧本解释器.推进(状态);
            当前游戏.替换(剧本结果.状态);
            自由R等待输入 = false;
            刷新剧情画面();
        }

        if (剧本结果.类型 == 剧本推进结果类型.场景结束)
        {
            var 状态 = 剧本结果.状态;
            if (状态.剧本解释器.类别 == 剧本类别.R剧情
                && 状态.R剧情场景.自由R取得控制权)
            {
                更新自由R(状态);
            }
            else if (状态.剧本解释器.类别 == 剧本类别.R剧情
                && 状态.剧本解释器.场景号 < 剧本解释器.取得当前剧本(状态).场景.Count)
            {
                var 下一场景 = 状态.剧本解释器.场景号 + 1;
                状态 = 剧本解释器.开始场景(
                    状态,
                    下一场景,
                    触发来源: $"开场流程进入场景{下一场景}");
                剧本结果 = 剧本解释器.推进(状态);
                当前游戏.替换(剧本结果.状态);
                刷新剧情画面();
            }
            else if (状态.剧本解释器.类别 == 剧本类别.S战场
                     && 状态.剧本解释器.场景号 == 1)
            {
                建立当前战斗(状态);
            }
            else if (状态.剧本解释器.类别 == 剧本类别.S战场
                     && 状态.战场.结果 == 战斗结果.失败
                     && !状态.战场.进行中)
            {
                返回失败后的主菜单();
                return;
            }
        }

        同步音频和背景();
    }

    private void 返回失败后的主菜单()
    {
        音频?.停止音乐();
        音频?.停止音效();
        最近完成状态 = 当前游戏?.当前状态;
        失败已经稳定返回主菜单 = true;
        当前游戏 = null;
        剧本解释器 = null;
        自由R派发器 = null;
        S战场派发器 = null;
        剧本结果 = null;
        战斗控制器 = null;
        启动流程.返回主菜单();
        刷新菜单画面();
    }

    private bool 验收路线已经到达稳定结局()
    {
        if (失败已经稳定返回主菜单)
        {
            return true;
        }

        var 状态 = 当前游戏?.当前状态;
        return 状态 is not null
            && string.Equals(
                状态.剧本解释器.剧本文件,
                "R_01.EEX",
                StringComparison.OrdinalIgnoreCase)
            && 状态.战场.结果 == 战斗结果.胜利
            && !状态.战场.进行中
            && !状态.战场.事件扫描中;
    }

    private void 更新自由R(游戏状态 状态)
    {
        if (自由R派发器 is null || 当前游戏 is null)
        {
            throw new InvalidOperationException("自由R派发器没有初始化。");
        }

        if (自由R正在点击)
        {
            自由R正在点击 = false;
            自由R需要刷新 = true;
        }
        else if (自由R正在无点击刷新)
        {
            自由R正在无点击刷新 = false;
            自由R等待输入 = true;
        }
        else if (!自由R等待输入)
        {
            自由R需要刷新 = true;
        }

        if (自由R需要刷新)
        {
            自由R需要刷新 = false;
            自由R正在无点击刷新 = true;
            剧本结果 = 自由R派发器.开始刷新(状态);
            当前游戏.替换(剧本结果.状态);
            刷新剧情画面();
            return;
        }

        if (!自由R等待输入)
        {
            return;
        }

        var 对象 = 可点击R对象(状态);
        更新选择位置(对象.Length);
        int? 人物号 = null;
        if (配置.验收自动完整路线)
        {
            if (自动R路线位置 < 自动R路线.Length
                && 对象.Any(项 => 项.静态人物号 == 自动R路线[自动R路线位置]))
            {
                人物号 = 自动R路线[自动R路线位置];
                自动R路线位置 += 1;
            }
        }
        else if (最近输入!.新鼠标左键 && 最近输入.鼠标在画布内)
        {
            人物号 = 命中R对象(对象, 最近输入.鼠标逻辑X, 最近输入.鼠标逻辑Y)
                ?.静态人物号;
        }
        else if (最近输入!.新按键.Contains(游戏输入键.确认) && 对象.Length > 0)
        {
            人物号 = 对象[Math.Clamp(剧情当前选择, 0, 对象.Length - 1)].静态人物号;
        }

        if (人物号 is null)
        {
            return;
        }

        自由R等待输入 = false;
        自由R正在点击 = true;
        剧本结果 = 自由R派发器.开始点击(状态, 人物号.Value);
        当前游戏.替换(剧本结果.状态);
        刷新剧情画面();
    }

    private static R场景对象状态[] 可点击R对象(游戏状态 状态) =>
        状态.R剧情场景.对象
            .Where(项 => 项.可见 && 项.可点击)
            .OrderBy(项 => R场景投影.地图格转画布(项.坐标).Y)
            .ThenBy(项 => R场景投影.地图格转画布(项.坐标).X)
            .ToArray();

    private static R场景对象状态? 命中R对象(
        IReadOnlyList<R场景对象状态> 对象,
        int 画布X,
        int 画布Y) =>
        对象
            .Where(
                项 =>
                {
                    var 人物矩形 = R场景投影.R人物画布矩形(项.坐标);
                    return 人物矩形.Contains(画布X, 画布Y);
                })
            .LastOrDefault();

    private static int 选择自动单挑招式(游戏状态 状态)
    {
        // 固定验收路线只负责提供玩家输入，胜负仍完全由正式单挑规则计算。
        // 这六步是在固定种子下能通过田伯光单挑的合法选择。
        int[] 选择 = [0, 0, 0, 2, 0, 1];
        var 位置 = Math.Clamp(状态.单挑.当前回合 - 1, 0, 选择.Length - 1);
        return 选择[位置];
    }

    private void 建立当前战斗(游戏状态 状态)
    {
        if (资源库 is null || 战斗控制器 is null || 当前游戏 is null)
        {
            throw new InvalidOperationException("战斗资源没有初始化。");
        }

        var 战斗状态 = 战斗控制器.建立战斗(状态);
        当前游戏.替换(战斗状态);
        替换纹理(ref 战场底图, 资源库.读取战场底图(战斗状态.战场.地图号));
        刷新战场画面();
    }

    private void 更新战斗()
    {
        if (当前游戏 is null || 战斗控制器 is null)
        {
            return;
        }

        var 状态 = 当前游戏.当前状态;
        if (状态.战场.结果 != 战斗结果.未结束)
        {
            return;
        }

        var 新状态 = 状态;
        if (状态.战场.当前阵营 == 战场阵营.敌军 && 已更新帧数 % 6 == 0)
        {
            新状态 = 战斗控制器.执行下一名敌方行动(新状态);
        }
        else if (配置.验收自动完整路线 && 已更新帧数 % 3 == 0)
        {
            var 动作 = 战斗控制器.选择一次自动我方动作(新状态);
            if (动作 is not null)
            {
                新状态 = 执行一项验收战斗输入(新状态, 动作);
            }
        }
        else
        {
            var 菜单 = 建立战斗菜单(新状态);
            var 菜单显示 = 建立战斗菜单显示(新状态, 菜单);
            var 视口 = 当前战场视口(新状态);
            var 行动菜单已打开 = 菜单显示 is not null;
            if (行动菜单已打开)
            {
                战斗菜单选择 = Math.Clamp(战斗菜单选择, 0, 菜单.Count - 1);
                var 鼠标菜单位置 = 最近输入!.新鼠标左键 && 最近输入.鼠标在画布内
                    ? 战场界面画面工厂.命中菜单(
                        最近输入.鼠标逻辑X,
                        最近输入.鼠标逻辑Y,
                        新状态,
                        视口,
                        菜单显示)
                    : null;
                if (最近输入.新按键.Contains(游戏输入键.上))
                {
                    战斗菜单选择 = (战斗菜单选择 + 菜单.Count - 1) % 菜单.Count;
                    刷新战场画面();
                }
                else if (最近输入.新按键.Contains(游戏输入键.下))
                {
                    战斗菜单选择 = (战斗菜单选择 + 1) % 菜单.Count;
                    刷新战场画面();
                }
                else if (鼠标菜单位置 is int 鼠标位置)
                {
                    战斗菜单选择 = 鼠标位置;
                    刷新战场画面();
                    新状态 = 执行战斗菜单项(新状态, 菜单[鼠标位置]);
                }
                else if (最近输入.新按键.Contains(游戏输入键.确认))
                {
                    新状态 = 执行战斗菜单项(新状态, 菜单[战斗菜单选择]);
                }
                else if (最近输入.新按键.Contains(游戏输入键.普通攻击))
                {
                    新状态 = 执行战斗菜单项(新状态, 建立战斗主菜单(新状态)[0]);
                }
                else if (最近输入.新按键.Contains(游戏输入键.第一招式))
                {
                    新状态 = 打开战斗子菜单(新状态, 战场菜单页面.招式);
                }
                else if (最近输入.新按键.Contains(游戏输入键.物品))
                {
                    新状态 = 打开战斗子菜单(新状态, 战场菜单页面.道具);
                }
                else if (最近输入.新按键.Contains(游戏输入键.待命))
                {
                    新状态 = 执行战斗菜单项(新状态, 建立战斗主菜单(新状态)[6]);
                }
                else if (最近输入.新按键.Contains(游戏输入键.取消)
                         || 最近输入.新鼠标右键)
                {
                    新状态 = 取消当前战斗菜单(新状态);
                }
            }
            else
            {
                if (最近输入!.新按键.Contains(游戏输入键.上))
                {
                    新状态 = 战斗控制器.移动光标(新状态, 0, -1);
                }
                else if (最近输入.新按键.Contains(游戏输入键.下))
                {
                    新状态 = 战斗控制器.移动光标(新状态, 0, 1);
                }
                else if (最近输入.新按键.Contains(游戏输入键.左))
                {
                    新状态 = 战斗控制器.移动光标(新状态, -1, 0);
                }
                else if (最近输入.新按键.Contains(游戏输入键.右))
                {
                    新状态 = 战斗控制器.移动光标(新状态, 1, 0);
                }
                else if (最近输入.新鼠标左键 && 最近输入.鼠标在画布内)
                {
                    var 目标 = 视口.画布转地图格(
                        最近输入.鼠标逻辑X,
                        最近输入.鼠标逻辑Y,
                        视口.地图格宽,
                        视口.地图格高);
                    if (目标 is not null)
                    {
                        var 原光标 = 新状态.界面与输入.战场光标;
                        新状态 = 战斗控制器.移动光标(
                            新状态,
                            目标.X - 原光标.X,
                            目标.Y - 原光标.Y);
                        新状态 = 战斗控制器.确认(新状态);
                        重置战斗菜单();
                    }
                }
                else if (最近输入.新按键.Contains(游戏输入键.确认))
                {
                    新状态 = 战斗控制器.确认(新状态);
                    重置战斗菜单();
                }
                else if (最近输入.新按键.Contains(游戏输入键.取消)
                         || 最近输入.新鼠标右键)
                {
                    新状态 = 战斗控制器.取消选择(新状态);
                    重置战斗菜单();
                }
            }
        }

        if (!ReferenceEquals(新状态, 状态))
        {
            var 动作已经完成 = 战斗动作已经完成(状态, 新状态);
            if (动作已经完成)
            {
                记录战斗反馈(状态, 新状态);
            }
            当前游戏.替换(新状态);
            if (动作已经完成
                && S战场派发器 is not null
                && !新状态.战场.事件扫描中
                && !新状态.剧本解释器.正在执行)
            {
                剧本结果 = S战场派发器.开始动作后扫描(新状态);
                当前游戏.替换(剧本结果.状态);
                刷新剧情画面();
            }

            刷新战场画面();
        }
    }

    private 游戏状态 执行一项验收战斗输入(
        游戏状态 状态,
        玩家战斗动作 动作)
    {
        if (战斗控制器 is null)
        {
            return 状态;
        }

        var 行动者 = 状态.战场.单位.Single(项 => 项.记录号 == 动作.行动者记录号);
        var 当前 = 战斗控制器.移动光标(
            状态,
            行动者.坐标.X - 状态.界面与输入.战场光标.X,
            行动者.坐标.Y - 状态.界面与输入.战场光标.Y);
        当前 = 战斗控制器.确认(当前);
        if (动作.落点 != 行动者.坐标)
        {
            当前 = 战斗控制器.移动光标(
                当前,
                动作.落点.X - 当前.界面与输入.战场光标.X,
                动作.落点.Y - 当前.界面与输入.战场光标.Y);
        }

        // 原版流程无论是否移动，都要先确认落点，再打开行动菜单。
        当前 = 战斗控制器.确认(当前);

        try
        {
            当前 = 战斗控制器.选择待执行动作(
                当前,
                动作.类型,
                动作.招式号 ?? 动作.物品号 ?? 动作.装备槽号 ?? 动作.绝技号);
        }
        catch (InvalidOperationException 异常)
        {
            throw new InvalidOperationException(
                $"验收战斗输入选择动作失败：{动作}；"
                + $"当前选择={当前.战场.当前选择记录号}，"
                + $"光标={当前.界面与输入.战场光标}，"
                + $"可用招式={string.Join(',', 当前.战场.当前选择记录号 is null ? [] : 战斗控制器.取得当前行动者招式(当前))}",
                异常);
        }
        if (动作.类型 != 玩家战斗动作类型.待命)
        {
            var 目标 = 当前.战场.单位.Single(
                项 => 项.记录号 == 动作.目标记录号 && 项.参与战场);
            当前 = 战斗控制器.移动光标(
                当前,
                目标.坐标.X - 当前.界面与输入.战场光标.X,
                目标.坐标.Y - 当前.界面与输入.战场光标.Y);
            当前 = 战斗控制器.确认(当前);
        }

        return 当前;
    }

    private static bool 战斗动作已经完成(游戏状态 原状态, 游戏状态 新状态)
    {
        if (新状态.战场.敌方扫描位置 > 原状态.战场.敌方扫描位置)
        {
            return true;
        }

        var 新单位 = 新状态.战场.单位.ToDictionary(项 => 项.记录号);
        return 原状态.战场.单位.Any(
            原 => 原.可以行动
                && 新单位.TryGetValue(原.记录号, out var 新)
                && !新.可以行动);
    }

    private void 记录战斗反馈(游戏状态 原状态, 游戏状态 新状态)
    {
        var 新单位 = 新状态.战场.单位.ToDictionary(项 => 项.记录号);
        var 行动者 = 原状态.战场.当前选择记录号 is int 玩家记录号
            ? 原状态.战场.单位.FirstOrDefault(项 => 项.记录号 == 玩家记录号)
            : 原状态.战场.单位.FirstOrDefault(
                原 => 原.可以行动
                    && 战场阵营关系.属于敌方(原.阵营)
                    && 新单位.TryGetValue(原.记录号, out var 新)
                    && !新.可以行动);
        if (行动者 is null)
        {
            return;
        }

        var 姓名 = 原状态.队伍与人物.人物[行动者.静态人物号].姓名;
        var 受伤 = 原状态.战场.单位
            .Where(原 => 新单位.TryGetValue(原.记录号, out var 新) && 新.HP < 原.HP)
            .Select(原 =>
            {
                var 新 = 新单位[原.记录号];
                var 目标姓名 = 原状态.队伍与人物.人物[原.静态人物号].姓名;
                return $"{目标姓名}受到{原.HP - 新.HP}点伤害";
            })
            .ToArray();
        if (受伤.Length > 0)
        {
            战斗消息 = $"{姓名}出手，{string.Join("，", 受伤)}";
            战斗动画记录号 = 行动者.记录号;
            战斗动画开始帧 = 已更新帧数;
        }
        else
        {
            var 新行动者 = 新单位[行动者.记录号];
            战斗消息 = 新行动者.坐标 != 行动者.坐标
                ? $"{姓名}移动到（{新行动者.坐标.X},{新行动者.坐标.Y}）并结束行动"
                : $"{姓名}结束行动";
        }

        战斗消息截止帧 = 已更新帧数 + 90;
    }

    private List<战斗菜单项> 建立战斗菜单(游戏状态 状态)
    {
        if (资源库 is null
            || 战斗控制器 is null
            || 状态.战场.当前选择记录号 is null
            || 状态.战场.玩家待执行动作 is not null
            || 状态.战场.菜单层级 != 1)
        {
            return [];
        }

        return 战斗菜单页 switch
        {
            战场菜单页面.招式 => 建立招式菜单(状态),
            战场菜单页面.道具 => 建立道具菜单(状态),
            战场菜单页面.交换 => 建立交换菜单(状态),
            战场菜单页面.绝技 => 建立绝技菜单(状态),
            _ => 建立战斗主菜单(状态),
        };
    }

    private List<战斗菜单项> 建立战斗主菜单(游戏状态 状态)
    {
        if (战斗控制器 is null)
        {
            return [];
        }

        var 有普攻目标 = 存在合法战斗目标(状态, 玩家战斗动作类型.普通攻击);
        var 有招式 = 战斗控制器.取得当前行动者招式(状态)
            .Any(编号 => 存在合法战斗目标(状态, 玩家战斗动作类型.招式, 编号));
        var 有道具 = 战斗控制器.取得当前可用战斗物品(状态)
            .Any(编号 => 存在合法战斗目标(状态, 玩家战斗动作类型.物品, 编号));
        var 有交换 = 战斗控制器.取得当前可交换装备槽(状态)
            .Any(槽号 => 存在合法战斗目标(状态, 玩家战斗动作类型.交换, 槽号));
        var 有围攻 = 存在合法战斗目标(状态, 玩家战斗动作类型.围攻);
        var 职业绝技 = 战斗控制器.取得当前行动者职业绝技(状态);
        var 可用绝技 = 战斗控制器.取得当前行动者人物绝技(状态);
        var 有绝技 = 职业绝技 is not null
            || 可用绝技.Any(编号 => 存在合法战斗目标(状态, 玩家战斗动作类型.绝技, 编号));
        var 绝技直接编号 = 职业绝技 ?? (可用绝技.Count == 1 ? 可用绝技[0] : null);
        return
        [
            new(new 战场菜单显示项("攻击", "攻", 有普攻目标), 战斗菜单命令.普通攻击),
            new(new 战场菜单显示项("招式", "招", 有招式), 战斗菜单命令.打开招式),
            new(new 战场菜单显示项("道具", "具", 有道具), 战斗菜单命令.打开道具),
            new(new 战场菜单显示项("交换", "换", 有交换), 战斗菜单命令.打开交换),
            new(new 战场菜单显示项("围攻", "围", 有围攻), 战斗菜单命令.围攻),
            new(
                new 战场菜单显示项("绝技", "绝", 有绝技),
                绝技直接编号 is null ? 战斗菜单命令.打开绝技 : 战斗菜单命令.绝技,
                绝技直接编号),
            new(new 战场菜单显示项("待命", "待", true), 战斗菜单命令.待命),
            new(new 战场菜单显示项("取消", "返", true), 战斗菜单命令.取消),
        ];
    }

    private List<战斗菜单项> 建立招式菜单(游戏状态 状态)
    {
        if (资源库 is null || 战斗控制器 is null)
        {
            return [];
        }

        var 行动者 = 状态.战场.单位.Single(项 => 项.记录号 == 状态.战场.当前选择记录号);
        var 结果 = 战斗控制器.取得当前行动者已学招式(状态)
            .Select(编号 =>
            {
                var 招式 = 资源库.模组包.DATA.招式[编号];
                var 可用 = 招式.MP消耗 <= 行动者.MP
                    && 存在合法战斗目标(状态, 玩家战斗动作类型.招式, 编号);
                return new 战斗菜单项(
                    new 战场菜单显示项(
                        招式.名称,
                        "招",
                        可用,
                        取得招式效果摘要(招式.效果类别, 招式.效果范围模板号),
                        招式.MP消耗.ToString(System.Globalization.CultureInfo.InvariantCulture)),
                    战斗菜单命令.选择招式,
                    编号);
            })
            .ToList();
        结果.Add(new 战斗菜单项(
            new 战场菜单显示项("取消", "返", true),
            战斗菜单命令.取消));
        return 结果;
    }

    private List<战斗菜单项> 建立道具菜单(游戏状态 状态)
    {
        if (资源库 is null || 战斗控制器 is null)
        {
            return [];
        }

        var 结果 = 战斗控制器.取得当前可用战斗物品(状态)
            .Select(编号 =>
            {
                var 物品 = 资源库.模组包.物品[编号];
                var 数量 = 状态.背包和金钱.物品.First(项 => 项.物品号 == 编号).数量;
                return new 战斗菜单项(
                    new 战场菜单显示项(
                        物品.名称,
                        "具",
                        存在合法战斗目标(状态, 玩家战斗动作类型.物品, 编号),
                        取得战斗物品效果摘要(物品.类型, 物品.初始能力),
                        数量.ToString(System.Globalization.CultureInfo.InvariantCulture)),
                    战斗菜单命令.选择道具,
                    编号);
            })
            .ToList();
        结果.Add(new 战斗菜单项(
            new 战场菜单显示项("取消", "返", true),
            战斗菜单命令.取消));
        return 结果;
    }

    private static string 取得战斗物品效果摘要(int 类型, int 数值) => 类型 switch
    {
        71 => $"恢复{数值}HP",
        72 => $"恢复{数值}MP",
        73 => "解除混乱",
        74 => "解除中毒",
        75 => "解除麻痹",
        76 => "解除禁咒",
        77 => "解除全部核心异常",
        78 => "永久增加1点外功",
        79 => "永久增加1点内功",
        80 => "永久增加1点防御",
        81 => "永久增加1点灵巧",
        82 => "永久增加1点重击",
        83 => $"增加{数值}经验并补满HP、MP",
        84 => "职业提升一阶并补满HP、MP",
        _ => "当前不能在战斗中使用",
    };

    private List<战斗菜单项> 建立交换菜单(游戏状态 状态)
    {
        if (资源库 is null || 战斗控制器 is null)
        {
            return [];
        }

        var 行动者 = 状态.战场.单位.Single(
            项 => 项.记录号 == 状态.战场.当前选择记录号);
        var 装备号 = new[] { 行动者.武器号, 行动者.防具号, 行动者.辅助号 };
        string[] 槽名 = ["武器", "防具", "辅助"];
        var 结果 = 战斗控制器.取得当前可交换装备槽(状态)
            .Select(槽号 =>
            {
                var 物品号 = 装备号[槽号];
                var 名称 = 物品号 >= 0 && 物品号 < 资源库.模组包.物品.Count
                    ? 资源库.模组包.物品[物品号].名称
                    : "空";
                return new 战斗菜单项(
                    new 战场菜单显示项(
                        $"{槽名[槽号]}：{名称}",
                        "换",
                        存在合法战斗目标(状态, 玩家战斗动作类型.交换, 槽号),
                        "与另一名我方人物交换同一槽装备"),
                    战斗菜单命令.选择交换槽,
                    槽号);
            })
            .ToList();
        结果.Add(new 战斗菜单项(
            new 战场菜单显示项("取消", "返", true),
            战斗菜单命令.取消));
        return 结果;
    }

    private List<战斗菜单项> 建立绝技菜单(游戏状态 状态)
    {
        if (战斗控制器 is null)
        {
            return [];
        }

        var 结果 = 战斗控制器.取得当前行动者人物绝技(状态)
            .Select(编号 => new 战斗菜单项(
                new 战场菜单显示项(
                    取得人物绝技名称(编号),
                    "绝",
                    存在合法战斗目标(状态, 玩家战斗动作类型.绝技, 编号),
                    取得人物绝技效果摘要(编号),
                    "100"),
                战斗菜单命令.选择绝技,
                编号))
            .ToList();
        结果.Add(new 战斗菜单项(
            new 战场菜单显示项("取消", "返", true),
            战斗菜单命令.取消));
        return 结果;
    }

    private static string 取得人物绝技名称(int 编号) => 编号 switch
    {
        1 => "猛者", 2 => "铁壁", 3 => "沉着", 4 => "虚实", 5 => "昂扬", 6 => "疾走",
        7 => "混天功", 8 => "威压", 9 => "八卦刀", 10 => "毒言", 11 => "踏破", 12 => "奋战",
        13 => "捕缚", 14 => "厄运", 15 => "夺命剑", 16 => "摧心掌", 17 => "霹雳掌", 18 => "毒龙鞭",
        19 => "寒阴箭", 20 => "妖术", 21 => "韦陀掌", 22 => "断门刀", 23 => "游龙掌",
        24 => "逍遥扇", 25 => "柔云剑", 26 => "落雁剑", 27 => "神剑",
        _ => $"人物绝技{编号}",
    };

    private static string 取得人物绝技效果摘要(int 编号) => 编号 switch
    {
        >= 1 and <= 7 => "攻击后强化自己",
        >= 8 and <= 14 => "攻击后削弱敌人",
        >= 15 and <= 19 => "攻击并附加异常状态",
        20 => "按造成的伤害恢复生命",
        21 => "每次造成目标最大生命30%的伤害",
        22 => "击退目标；无法击退时伤害提高",
        23 => "攻击普通攻击范围内的全部敌人",
        >= 24 and <= 27 => "攻击指定范围内的全部敌人",
        _ => "消耗100点SP发动",
    };

    private 战场菜单显示状态? 建立战斗菜单显示(
        游戏状态 状态,
        IReadOnlyList<战斗菜单项> 菜单)
    {
        if (资源库 is null || 菜单.Count == 0 || 状态.战场.当前选择记录号 is not int 记录号)
        {
            return null;
        }

        var 行动者 = 状态.战场.单位.Single(项 => 项.记录号 == 记录号);
        var 人物 = 资源库.模组包.DATA.人物[行动者.静态人物号];
        var 职业 = 资源库.模组包.DATA.职业详细[行动者.职业号];
        var MP上限 = 人物.初始MP + 行动者.等级 * 职业.MP成长;
        return new 战场菜单显示状态(
            战斗菜单页,
            菜单.Select(项 => 项.显示).ToArray(),
            Math.Clamp(战斗菜单选择, 0, 菜单.Count - 1),
            行动者.MP,
            MP上限);
    }

    private bool 存在合法战斗目标(
        游戏状态 状态,
        玩家战斗动作类型 类型,
        int? 编号 = null)
    {
        if (战斗控制器 is null)
        {
            return false;
        }

        try
        {
            var 选择后 = 战斗控制器.选择待执行动作(状态, 类型, 编号);
            return 战斗控制器.取得当前可选目标格(选择后).Count > 0;
        }
        catch (InvalidOperationException)
        {
            return false;
        }
    }

    private 游戏状态 执行战斗菜单项(游戏状态 状态, 战斗菜单项 项)
    {
        if (战斗控制器 is null || !项.显示.可用)
        {
            return 状态;
        }

        return 项.命令 switch
        {
            战斗菜单命令.普通攻击 => 战斗控制器.选择待执行动作(状态, 玩家战斗动作类型.普通攻击),
            战斗菜单命令.打开招式 => 打开战斗子菜单(状态, 战场菜单页面.招式),
            战斗菜单命令.打开道具 => 打开战斗子菜单(状态, 战场菜单页面.道具),
            战斗菜单命令.打开交换 => 打开战斗子菜单(状态, 战场菜单页面.交换),
            战斗菜单命令.打开绝技 => 项.编号 is int 职业绝技
                ? 战斗控制器.选择待执行动作(状态, 玩家战斗动作类型.绝技, 职业绝技)
                : 打开战斗子菜单(状态, 战场菜单页面.绝技),
            战斗菜单命令.围攻 => 战斗控制器.选择待执行动作(状态, 玩家战斗动作类型.围攻),
            战斗菜单命令.绝技 => 战斗控制器.选择待执行动作(状态, 玩家战斗动作类型.绝技, 项.编号),
            战斗菜单命令.待命 => 战斗控制器.选择待执行动作(状态, 玩家战斗动作类型.待命),
            战斗菜单命令.取消 => 取消当前战斗菜单(状态),
            战斗菜单命令.选择招式 => 战斗控制器.选择待执行动作(状态, 玩家战斗动作类型.招式, 项.编号),
            战斗菜单命令.选择道具 => 战斗控制器.选择待执行动作(状态, 玩家战斗动作类型.物品, 项.编号),
            战斗菜单命令.选择交换槽 => 战斗控制器.选择待执行动作(状态, 玩家战斗动作类型.交换, 项.编号),
            战斗菜单命令.选择绝技 => 战斗控制器.选择待执行动作(状态, 玩家战斗动作类型.绝技, 项.编号),
            _ => 状态,
        };
    }

    private 游戏状态 打开战斗子菜单(游戏状态 状态, 战场菜单页面 页面)
    {
        var 主菜单 = 建立战斗主菜单(状态);
        var 命令 = 页面 switch
        {
            战场菜单页面.招式 => 战斗菜单命令.打开招式,
            战场菜单页面.道具 => 战斗菜单命令.打开道具,
            战场菜单页面.交换 => 战斗菜单命令.打开交换,
            战场菜单页面.绝技 => 战斗菜单命令.打开绝技,
            _ => throw new ArgumentOutOfRangeException(nameof(页面)),
        };
        if (!主菜单.Any(项 => 项.命令 == 命令 && 项.显示.可用))
        {
            return 状态;
        }

        战斗菜单页 = 页面;
        战斗菜单选择 = 0;
        刷新战场画面();
        return 状态;
    }

    private 游戏状态 取消当前战斗菜单(游戏状态 状态)
    {
        if (战斗菜单页 != 战场菜单页面.主菜单)
        {
            重置战斗菜单();
            刷新战场画面();
            return 状态;
        }

        重置战斗菜单();
        return 战斗控制器?.取消选择(状态) ?? 状态;
    }

    private void 重置战斗菜单()
    {
        战斗菜单页 = 战场菜单页面.主菜单;
        战斗菜单选择 = 0;
    }

    private static string 取得招式效果摘要(int 效果类别, int 范围模板号) =>
        效果类别 switch
        {
            0 or 1 => 范围模板号 == 0 ? "单体攻击" : "范围攻击",
            3 => "攻击并降能力",
            9 => "特殊攻击",
            _ => $"效果{效果类别}",
        };

    private void 更新选择位置(int 选项数)
    {
        if (选项数 <= 0)
        {
            剧情当前选择 = 0;
            return;
        }

        if (最近输入!.新按键.Contains(游戏输入键.上))
        {
            剧情当前选择 = (剧情当前选择 + 选项数 - 1) % 选项数;
            刷新剧情画面();
        }
        else if (最近输入.新按键.Contains(游戏输入键.下))
        {
            剧情当前选择 = (剧情当前选择 + 1) % 选项数;
            刷新剧情画面();
        }
    }

    private void 接收文字输入(char 字符)
    {
        if (游戏内菜单.当前页 == 游戏内菜单页.保存进度)
        {
            if (字符 == '\b')
            {
                if (游戏内菜单.存档名称.Length > 0)
                {
                    游戏内菜单.存档名称 = 游戏内菜单.存档名称[..^1];
                }
            }
            else if (!char.IsControl(字符) && 游戏内菜单.存档名称.Length < 30)
            {
                游戏内菜单.存档名称 += 字符;
            }
            return;
        }

        if (剧本结果?.等待?.类型 != 剧本等待类型.姓名输入)
        {
            return;
        }

        if (字符 == '\b')
        {
            if (姓名输入.Length > 0)
            {
                姓名输入 = 姓名输入[..^1];
            }
        }
        else if (!char.IsControl(字符))
        {
            姓名输入 += 字符;
        }

        刷新剧情画面();
    }

    private void 同步音频和背景()
    {
        var 状态 = 当前游戏?.当前状态;
        if (状态 is null)
        {
            return;
        }

        if (状态.音频.背景音乐Track号 != 已同步音乐)
        {
            已同步音乐 = 状态.音频.背景音乐Track号;
            if (已同步音乐 is null)
            {
                音频?.停止音乐();
            }
            else
            {
                音频?.播放音乐(已同步音乐.Value, 状态.音频.音乐音量);
            }
        }

        if (状态.音频.当前WAV编号 != 已同步音效)
        {
            已同步音效 = 状态.音频.当前WAV编号;
            if (已同步音效 is null)
            {
                音频?.停止音效();
            }
            else
            {
                音频?.播放音效(
                    已同步音效.Value,
                    状态.音频.WAV模式,
                    Math.Max(1, 状态.音频.WAV剩余重复次数 + 1),
                    状态.音频.音效音量);
            }
        }

        if (资源库 is null
            || 状态.R剧情场景.背景类别 == R背景类别.未设置
            || 状态.R剧情场景.背景原编号 == 已显示背景编号)
        {
            return;
        }

        已显示背景编号 = 状态.R剧情场景.背景原编号;
        替换纹理(ref 剧情背景, 资源库.读取R背景(已显示背景编号));
    }

    private void 刷新剧情画面()
    {
        if (图像批次 is null || 当前游戏 is null)
        {
            return;
        }

        刷新R人物纹理();
        var 可点击 = 当前游戏.当前状态.R剧情场景.自由R取得控制权
            ? 可点击R对象(当前游戏.当前状态)
            : [];
        var 选择提示 = 自由R等待输入 && 可点击.Length > 0
            ? $"方向键选择，Enter或鼠标点击：{当前游戏.当前状态.队伍与人物.人物[可点击[Math.Clamp(剧情当前选择, 0, 可点击.Length - 1)].静态人物号].姓名}"
            : null;
        var 提示 = 剧本结果?.类型 == 剧本推进结果类型.错误
            ? 剧本结果.状态.错误与诊断.最近错误说明
            : 剧本结果?.类型 == 剧本推进结果类型.场景结束
              && 当前游戏.当前状态.R剧情场景.自由R取得控制权
                ? 选择提示 ?? 当前游戏.当前状态.R剧情场景.场所名
                : 当前游戏.当前状态.R剧情场景.场所名;
        替换纹理(
            ref 剧情界面,
            剧情界面画面工厂.建立(
                剧本结果?.等待,
                剧情当前选择,
                姓名输入,
                提示,
                当前游戏.当前状态.剧本解释器.等待数据?.当前页 ?? 0));
        刷新单挑画面();
    }

    private void 刷新单挑画面()
    {
        if (资源库 is null || 当前游戏 is null || 剧本结果?.等待?.类型 != 剧本等待类型.单挑)
        {
            return;
        }

        var 状态 = 当前游戏.当前状态;
        if (状态.单挑.我方人物号 is not int 我方号 || 状态.单挑.敌方人物号 is not int 敌方号)
        {
            return;
        }

        var 我方姓名 = 状态.队伍与人物.人物[我方号].姓名;
        var 敌方姓名 = 状态.队伍与人物.人物[敌方号].姓名;
        替换纹理(
            ref 单挑界面,
            单挑界面画面工厂.建立(
                状态,
                我方姓名,
                敌方姓名,
                剧情当前选择,
                剧本结果.等待.文字));
        var 签名 = $"{我方号}/{敌方号}/{状态.R剧情场景.背景原编号}";
        if (签名 == 单挑纹理签名)
        {
            return;
        }

        单挑纹理签名 = 签名;
        var 调色板号 = Math.Clamp(状态.R剧情场景.背景原编号, 0, 231);
        替换纹理(ref 单挑我方人物, 资源库.读取R人物帧(我方号, 1, 0, 0, 调色板号));
        替换纹理(ref 单挑敌方人物, 资源库.读取R人物帧(敌方号, 3, 0, 0, 调色板号));
    }

    private void 刷新R人物纹理()
    {
        if (资源库 is null || 当前游戏 is null)
        {
            return;
        }

        var 状态 = 当前游戏.当前状态;
        var 可见 = 状态.R剧情场景.对象.Where(项 => 项.可见).ToArray();
        var 签名 = string.Join(
            ";",
            可见.Select(
                项 => $"{项.对象ID:N}/{项.静态人物号}/{项.朝向}/{项.动作}/{项.动画步}/{状态.R剧情场景.背景原编号}"));
        if (签名 == R人物纹理签名)
        {
            return;
        }

        foreach (var 纹理 in R人物纹理.Values)
        {
            纹理资源.Remove(纹理);
            纹理.Dispose();
        }

        R人物纹理.Clear();
        R人物纹理签名 = 签名;
        foreach (var 对象 in 可见)
        {
            R人物纹理[对象.对象ID] = 建立并登记(
                资源库.读取R人物帧(
                    对象.静态人物号,
                    对象.朝向,
                    对象.动作,
                    对象.动画步,
                    状态.R剧情场景.背景原编号));
        }
    }

    private void 刷新战场画面()
    {
        if (当前游戏 is null)
        {
            return;
        }

        if (资源库 is null || 战斗控制器 is null)
        {
            return;
        }

        var 状态 = 当前游戏.当前状态;
        var 菜单项 = 建立战斗菜单(状态);
        var 菜单显示 = 建立战斗菜单显示(状态, 菜单项);
        IReadOnlyList<坐标> 可移动格 = [];
        IReadOnlyList<坐标> 可选目标格 = [];
        if (状态.战场.当前选择记录号 is not null)
        {
            if (状态.战场.菜单层级 == 0)
            {
                可移动格 = 战斗控制器.取得当前行动者可移动格(状态);
                可选目标格 = 战斗控制器.取得当前动作范围格(状态);
            }
            else if (状态.战场.玩家待执行动作 is not null)
            {
                可选目标格 = 战斗控制器.取得当前动作范围格(状态);
            }
        }

        var 视口 = 当前战场视口(状态);
        刷新战场人物纹理();
        替换纹理(
            ref 战场界面,
            战场界面画面工厂.建立(
                状态,
                视口,
                资源库,
                菜单显示,
                可移动格,
                可选目标格,
                战斗消息));
    }

    private 战场视口布局 当前战场视口(游戏状态 状态)
    {
        var 地图格宽 = 战场底图?.Width / 战场视口布局.原始格边长 ?? 18;
        var 地图格高 = 战场底图?.Height / 战场视口布局.原始格边长 ?? 24;
        return 战场视口布局.原尺寸完整显示(地图格宽, 地图格高);
    }

    private void 同步逻辑画布和窗口()
    {
        if (基准画布 is null)
        {
            return;
        }

        var 显示战场 = 当前游戏?.当前状态.战场.进行中 == true
            && 当前游戏.当前状态.战场.阶段 != "战前剧本"
            && 战场底图 is not null;
        var 目标宽 = 游戏画面规格.基准宽;
        var 目标高 = 游戏画面规格.基准高;
        if (显示战场)
        {
            var 视口 = 当前战场视口(当前游戏!.当前状态);
            目标宽 = 视口.总画布宽;
            目标高 = 视口.总画布高;
        }

        if (基准画布.Width == 目标宽 && 基准画布.Height == 目标高)
        {
            return;
        }

        GraphicsDevice.SetRenderTarget(null);
        基准画布.Dispose();
        图形.PreferredBackBufferWidth = 目标宽;
        图形.PreferredBackBufferHeight = 目标高;
        图形.ApplyChanges();
        基准画布 = new RenderTarget2D(
            GraphicsDevice,
            目标宽,
            目标高,
            false,
            SurfaceFormat.Color,
            DepthFormat.None,
            0,
            RenderTargetUsage.PreserveContents);
        游戏内菜单画面签名 = "";
    }

    private void 刷新战场人物纹理()
    {
        if (资源库 is null || 当前游戏 is null)
        {
            return;
        }

        var 状态 = 当前游戏.当前状态;
        var 待机动画步 = (已更新帧数 / 18) % 2;
        var 攻击动画帧 = Math.Clamp((已更新帧数 - 战斗动画开始帧) / 4, 0, 3);
        var 在场 = 状态.战场.单位.Where(项 => 项.参与战场).OrderBy(项 => 项.记录号).ToArray();
        var 签名 = string.Join(
            ";",
            在场.Select(项 => $"{项.记录号}/{项.静态人物号}/{项.职业号}/{项.阵营}/{项.朝向}/"
                + (项.记录号 == 战斗动画记录号 ? $"攻击{攻击动画帧}" : $"待机{待机动画步}")));
        if (签名 == 战场人物纹理签名)
        {
            return;
        }

        foreach (var 纹理 in 战场人物纹理.Values)
        {
            纹理资源.Remove(纹理);
            纹理.Dispose();
        }

        战场人物纹理.Clear();
        战场人物纹理签名 = 签名;
        foreach (var 单位 in 在场)
        {
            var 阵营槽 = 单位.阵营 switch
            {
                战场阵营.我军 => 0,
                战场阵营.友军 => 1,
                _ => 2,
            };
            var 画面 = 单位.记录号 == 战斗动画记录号
                ? 资源库.读取战场人物攻击帧(
                    单位.静态人物号,
                    单位.职业号,
                    阵营槽,
                    单位.朝向,
                    攻击动画帧,
                    状态.战场.地图号)
                : 资源库.读取战场人物待机帧(
                    单位.静态人物号,
                    单位.职业号,
                    阵营槽,
                    单位.朝向,
                    待机动画步,
                    状态.战场.地图号);
            战场人物纹理[单位.记录号] = 建立并登记(画面);
        }
    }

    private void 替换纹理(ref Texture2D? 目标, 已解码画面 画面)
    {
        if (目标 is not null)
        {
            纹理资源.Remove(目标);
            目标.Dispose();
        }

        目标 = 建立并登记(画面);
    }

    protected override void Draw(GameTime gameTime)
    {
        if (图像批次 is null || 基准画布 is null)
        {
            return;
        }

        GraphicsDevice.SetRenderTarget(基准画布);
        GraphicsDevice.Clear(Color.Black);
        图像批次.Begin(samplerState: SamplerState.PointClamp);
        if (当前游戏 is null && 标题画面 is not null)
        {
            图像批次.Draw(
                标题画面,
                new Rectangle(
                    0,
                    游戏画面规格.R背景上边,
                    游戏画面规格.基准宽,
                    游戏画面规格.R背景高),
                Color.White);
        }

        if (当前游戏 is not null)
        {
            var 状态 = 当前游戏.当前状态;
            var 显示战场 = 状态.战场.进行中 && 状态.战场.阶段 != "战前剧本";
            var 显示单挑 = 状态.单挑.进行中
                && 剧本结果?.等待?.类型 == 剧本等待类型.单挑;
            if (显示战场)
            {
                if (战场底图 is not null)
                {
                    var 视口 = 当前战场视口(状态);
                    图像批次.Draw(
                        战场底图,
                        new Rectangle(视口.画布X, 视口.画布Y, 视口.画布宽, 视口.画布高),
                        new Rectangle(视口.地图像素X, 视口.地图像素Y, 视口.宽, 视口.高),
                        Color.White);
                    foreach (var 单位 in 状态.战场.单位
                                 .Where(项 => 项.参与战场 && 战场人物纹理.ContainsKey(项.记录号))
                                 .OrderBy(项 => 项.坐标.Y)
                                 .ThenBy(项 => 项.坐标.X))
                    {
                        var (x, y, 宽, 高) = 视口.地图格转画布矩形(单位.坐标);
                        var 正在攻击 = 单位.记录号 == 战斗动画记录号;
                        var 攻击外扩X = Math.Max(1, 宽 / 6);
                        var 攻击外扩Y = Math.Max(1, 高 / 6);
                        图像批次.Draw(
                            战场人物纹理[单位.记录号],
                            正在攻击
                                ? new Rectangle(
                                    x - 攻击外扩X,
                                    y - 攻击外扩Y,
                                    宽 + 攻击外扩X * 2,
                                    高 + 攻击外扩Y * 2)
                                : new Rectangle(x, y, 宽, 高),
                            单位.可以行动 ? Color.White : new Color(150, 150, 150));
                    }
                }

                if (战场界面 is not null)
                {
                    图像批次.Draw(战场界面, Vector2.Zero, Color.White);
                }
            }
            else if (剧情背景 is not null)
            {
                图像批次.Draw(
                    剧情背景,
                    new Rectangle(
                        0,
                        游戏画面规格.R背景上边,
                        游戏画面规格.基准宽,
                        游戏画面规格.R背景高),
                    Color.White);
                foreach (var 对象 in 当前游戏.当前状态.R剧情场景.对象
                             .Where(项 => !显示单挑
                                 && 项.可见
                                 && R人物纹理.ContainsKey(项.对象ID))
                             .OrderBy(项 => R场景投影.地图格转画布(项.坐标).Y)
                             .ThenBy(项 => R场景投影.地图格转画布(项.坐标).X))
                {
                    var 人物矩形 = R场景投影.R人物画布矩形(对象.坐标);
                    图像批次.Draw(
                        R人物纹理[对象.对象ID],
                        人物矩形,
                        Color.White);
                }
            }

            if (显示单挑)
            {
                if (单挑我方人物 is not null)
                {
                    图像批次.Draw(单挑我方人物, new Rectangle(74, 120, 144, 192), Color.White);
                }

                if (单挑敌方人物 is not null)
                {
                    图像批次.Draw(单挑敌方人物, new Rectangle(422, 120, 144, 192), Color.White);
                }

                if (单挑界面 is not null)
                {
                    图像批次.Draw(单挑界面, Vector2.Zero, Color.White);
                }
            }
            else if ((状态.战场.阶段 == "战前剧本"
                || 状态.战场.事件扫描中)
                && 剧情界面 is not null
                || !状态.战场.进行中 && 剧情界面 is not null)
            {
                图像批次.Draw(剧情界面, Vector2.Zero, Color.White);
            }

            if (游戏内菜单画面 is not null)
            {
                图像批次.Draw(游戏内菜单画面, Vector2.Zero, Color.White);
            }
        }
        else if (启动流程.阶段 == 启动画面阶段.主菜单 && 菜单画面 is not null)
        {
            图像批次.Draw(菜单画面, Vector2.Zero, Color.White);
            if (游戏内菜单画面 is not null)
            {
                图像批次.Draw(游戏内菜单画面, Vector2.Zero, Color.White);
            }
        }

        图像批次.End();

        保存当前验收画面(基准画布);

        if (!开场截图已写
            && 配置.验收开场截图路径 is not null
            && 当前游戏?.当前状态.R剧情场景.背景类别 == R背景类别.外场景
            && 当前游戏.当前状态.R剧情场景.背景原编号 == 9
            && 剧本结果?.等待?.文字?.StartsWith("南汉末年", StringComparison.Ordinal) == true)
        {
            写截图(基准画布, 配置.验收开场截图路径);
            开场截图已写 = true;
        }

        if (!截图已写
            && 配置.验收截图路径 is not null
            && (!配置.验收自动完整路线
                && 已更新帧数 >= (
                    配置.启动读档路径 is not null && 配置.自动退出帧 is not null
                        ? Math.Max(1, 配置.自动退出帧.Value - 3)
                        : 20)
                || 配置.验收自动完整路线
                && (验收路线已经到达稳定结局() || 验收菜单已打开)))
        {
            写截图(基准画布, 配置.验收截图路径);
            截图已写 = true;
        }

        GraphicsDevice.SetRenderTarget(null);
        GraphicsDevice.Clear(Color.Black);
        var 布局 = 逻辑画布.计算布局(
            GraphicsDevice.PresentationParameters.BackBufferWidth,
            GraphicsDevice.PresentationParameters.BackBufferHeight,
            基准画布.Width,
            基准画布.Height);
        图像批次.Begin(samplerState: SamplerState.PointClamp);
        图像批次.Draw(基准画布, 布局.窗口内画面, Color.White);
        图像批次.End();
        base.Draw(gameTime);
    }

    private 原始输入状态 读取输入()
    {
        var 键盘 = Keyboard.GetState();
        var 鼠标 = Mouse.GetState();
        var 布局 = 逻辑画布.计算布局(
            Math.Max(1, GraphicsDevice.PresentationParameters.BackBufferWidth),
            Math.Max(1, GraphicsDevice.PresentationParameters.BackBufferHeight),
            基准画布?.Width ?? 游戏画面规格.基准宽,
            基准画布?.Height ?? 游戏画面规格.基准高);
        var 逻辑位置 = 布局.换算鼠标(鼠标.X, 鼠标.Y);
        var 按键 = new HashSet<游戏输入键>();
        if (键盘.IsKeyDown(Keys.Up)) 按键.Add(游戏输入键.上);
        if (键盘.IsKeyDown(Keys.Down)) 按键.Add(游戏输入键.下);
        if (键盘.IsKeyDown(Keys.Left)) 按键.Add(游戏输入键.左);
        if (键盘.IsKeyDown(Keys.Right)) 按键.Add(游戏输入键.右);
        if (键盘.IsKeyDown(Keys.Enter) || 键盘.IsKeyDown(Keys.Space)) 按键.Add(游戏输入键.确认);
        if (键盘.IsKeyDown(Keys.Escape)) 按键.Add(游戏输入键.取消);
        if (键盘.IsKeyDown(Keys.A)) 按键.Add(游戏输入键.普通攻击);
        if (键盘.IsKeyDown(Keys.S)) 按键.Add(游戏输入键.第一招式);
        if (键盘.IsKeyDown(Keys.D)) 按键.Add(游戏输入键.第二招式);
        if (键盘.IsKeyDown(Keys.I)) 按键.Add(游戏输入键.物品);
        if (键盘.IsKeyDown(Keys.W)) 按键.Add(游戏输入键.待命);
        if (键盘.IsKeyDown(Keys.F5)) 按键.Add(游戏输入键.保存);
        if (键盘.IsKeyDown(Keys.Delete)) 按键.Add(游戏输入键.删除);
        return new 原始输入状态(
            按键,
            鼠标.LeftButton == ButtonState.Pressed,
            鼠标.RightButton == ButtonState.Pressed,
            逻辑位置?.X ?? 0,
            逻辑位置?.Y ?? 0,
            逻辑位置 is not null);
    }

    private void 刷新菜单画面()
    {
        if (启动流程.阶段 != 启动画面阶段.主菜单
            || (上次菜单项目 == 启动流程.当前项目
                && string.Equals(上次菜单提示, 启动流程.最近提示, StringComparison.Ordinal)))
        {
            return;
        }

        上次菜单项目 = 启动流程.当前项目;
        上次菜单提示 = 启动流程.最近提示;
        if (菜单画面 is not null)
        {
            纹理资源.Remove(菜单画面);
            菜单画面.Dispose();
        }

        菜单画面 = 建立并登记(
            系统主菜单画面工厂.建立(
                菜单布局,
                启动流程.当前项目,
                启动流程.最近提示));
    }

    private void 刷新游戏内菜单画面()
    {
        if (原版工具栏画面 is null || 资源库 is null)
        {
            return;
        }

        if (当前游戏 is null && !游戏内菜单.已打开)
        {
            if (游戏内菜单画面 is not null)
            {
                纹理资源.Remove(游戏内菜单画面);
                游戏内菜单画面.Dispose();
                游戏内菜单画面 = null;
            }
            游戏内菜单画面签名 = "";
            return;
        }

        var 状态 = 当前游戏?.当前状态;
        var 存档签名 = string.Join(';', 游戏内菜单.存档.Select(项 => $"{项.文件名}/{项.文件字节数}"));
        var 签名 = string.Join(
            '|',
            状态?.身份与版本.状态代次 ?? -1,
            状态?.R剧情场景.场所名 ?? "",
            状态?.全局剧情.红蓝条 ?? 0,
            状态?.音频.音乐音量 ?? 0,
            状态?.音频.音效音量 ?? 0,
            基准画布?.Width ?? 游戏画面规格.基准宽,
            基准画布?.Height ?? 游戏画面规格.基准高,
            工具栏功能可用(),
            保存功能可用(),
            游戏内菜单.当前页,
            游戏内菜单.选择位置,
            游戏内菜单.滚动位置,
            游戏内菜单.存档名称,
            游戏内菜单.提示,
            游戏内菜单.确认删除,
            存档签名);
        if (string.Equals(签名, 游戏内菜单画面签名, StringComparison.Ordinal))
        {
            return;
        }

        游戏内菜单画面签名 = 签名;
        替换纹理(
            ref 游戏内菜单画面,
            游戏内菜单画面工厂.建立(
                状态,
                资源库.模组包.DATA,
                资源库.模组包.物品,
                原版工具栏画面,
                当前游戏 is not null,
                工具栏功能可用(),
                保存功能可用(),
                游戏内菜单,
                基准画布?.Width ?? 游戏画面规格.基准宽,
                基准画布?.Height ?? 游戏画面规格.基准高));
    }

    private Texture2D 建立并登记(已解码画面 画面)
    {
        var 纹理 = MonoGame纹理工厂.建立纹理(GraphicsDevice, 画面);
        纹理资源.Add(纹理);
        return 纹理;
    }

    private void 关闭片头()
    {
        片头?.跳过并关闭();
        片头?.Dispose();
        片头 = null;
    }

    private static void 写截图(RenderTarget2D 画布, string 路径)
    {
        var 完整路径 = Path.GetFullPath(路径);
        Directory.CreateDirectory(Path.GetDirectoryName(完整路径)!);
        using var 输出 = File.Create(完整路径);
        画布.SaveAsPng(输出, 画布.Width, 画布.Height);
    }

    private void 保存当前验收画面(RenderTarget2D 画布)
    {
        if (配置.验收画面截图目录 is null)
        {
            return;
        }

        string? 文件名 = null;
        if (当前游戏?.当前状态.单挑.进行中 == true
            && 剧本结果?.等待?.类型 == 剧本等待类型.单挑)
        {
            文件名 = $"单挑_背景{当前游戏.当前状态.单挑.背景号:D2}.png";
        }
        else if (当前游戏 is null && 启动流程.阶段 == 启动画面阶段.主菜单)
        {
            文件名 = "主菜单.png";
        }
        else if (当前游戏?.当前状态.战场.进行中 == true
            && 当前游戏.当前状态.战场.阶段 != "战前剧本")
        {
            文件名 = $"战场_地图{当前游戏.当前状态.战场.地图号:D2}.png";
        }
        else if (当前游戏?.当前状态.R剧情场景.背景类别 is not null
            and not R背景类别.未设置)
        {
            文件名 = $"R_{当前游戏.当前状态.R剧情场景.背景类别}_{当前游戏.当前状态.R剧情场景.背景原编号:D3}.png";
        }

        if (文件名 is null || !已保存验收画面.Add(文件名))
        {
            return;
        }

        写截图(画布, Path.Combine(配置.验收画面截图目录, 文件名));
    }

    private void 写验收报告()
    {
        var 路径 = Path.GetFullPath(配置.验收报告路径!);
        Directory.CreateDirectory(Path.GetDirectoryName(路径)!);
        var 状态 = 当前游戏?.当前状态 ?? 最近完成状态;
        var 报告 = new
        {
            协议 = 配置.验收自动完整路线
                ? "第一项可玩成果完整路线验收/1"
                : "标题主菜单与新游戏验收/1",
            后端 = "WindowsDX",
            基准画布 = new { 宽 = 640, 高 = 480 },
            启动 = new
            {
                当前阶段 = 启动流程.阶段.ToString(),
                片头结束原因 = 启动流程.片头结束原因.ToString(),
                片头打开成功,
                片头确认播放,
                片头错误,
            },
            主菜单 = new
            {
                标题 = "新金庸群侠传",
                字体 = "9号宋体",
                当前项目 = 启动流程.当前项目,
                项目 = 启动流程状态机.菜单项目,
                对话框像素 = 菜单布局.对话框,
                按钮像素 = 菜单布局.按钮,
                启动流程.最近提示,
            },
            新游戏 = 状态 is null || 新游戏摘要 is null
                ? null
                : new
                {
                    已建立 = true,
                    新游戏摘要.状态SHA256,
                    新游戏摘要.状态字节数,
                    人物槽数 = 状态.队伍与人物.人物.Count,
                    布尔变量数 = 状态.全局剧情.布尔变量.Length,
                    整数变量数 = 状态.全局剧情.整数变量.Length,
                    随机数表长度 = 状态.随机数.当前回合概率表.Length,
                    剧本 = 状态.剧本解释器.剧本文件,
                    场景 = 状态.剧本解释器.场景号,
                    段 = 状态.剧本解释器.段号,
                    命令 = 状态.剧本解释器.当前命令全局序号,
                    状态音乐 = 状态.音频.背景音乐Track号,
                    状态音效 = 状态.音频.当前WAV编号,
                    实际播放音乐 = 音频?.当前音乐Track号,
                    实际播放音效 = 音频?.当前WAV编号,
                },
            输入 = new
            {
                键盘鼠标已采样 = 最近输入 is not null,
                最近事件序号 = 最近输入?.事件序号,
            },
            存档 = new
            {
                目录 = 取得存档目录(),
                最后保存路径,
                读档来源路径,
                当前父存档ID,
                存档提示,
            },
            剧本 = 状态 is null
                ? null
                : new
                {
                    状态.剧本解释器.剧本文件,
                    状态.剧本解释器.场景号,
                    状态.剧本解释器.段号,
                    状态.剧本解释器.当前命令全局序号,
                    等待 = 状态.剧本解释器.等待类型.ToString(),
                    错误 = 状态.错误与诊断.最近错误说明,
                },
            第一战 = 状态 is null || 状态.战场.地图号 < 0
                ? null
                : new
                {
                    状态.战场.地图号,
                    状态.战场.回合,
                    结果 = 状态.战场.结果.ToString(),
                    状态.战场.阶段,
                    我军在场 = 状态.战场.单位.Count(
                        项 => 项.参与战场 && 项.阵营 == 战场阵营.我军),
                    敌军在场 = 状态.战场.单位.Count(
                        项 => 项.参与战场 && 战场阵营关系.属于敌方(项.阵营)),
                },
            稳定结局 = new
            {
                失败已经稳定返回主菜单,
                胜利已经稳定进入R01 = 状态 is not null
                    && string.Equals(
                        状态.剧本解释器.剧本文件,
                        "R_01.EEX",
                        StringComparison.OrdinalIgnoreCase)
                    && !状态.战场.进行中,
            },
            截图已写,
            开场截图已写,
            帧数 = 已更新帧数,
        };
        File.WriteAllText(
            路径,
            JsonSerializer.Serialize(报告, 报告Json选项));
    }

    public static Rectangle 计算整数倍画面(int 窗口宽, int 窗口高) =>
        逻辑画布.计算布局(窗口宽, 窗口高).窗口内画面;

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            关闭片头();
            音频?.Dispose();
            foreach (var 纹理 in 纹理资源)
            {
                纹理.Dispose();
            }

            基准画布?.Dispose();
            图像批次?.Dispose();
        }

        base.Dispose(disposing);
    }
}
