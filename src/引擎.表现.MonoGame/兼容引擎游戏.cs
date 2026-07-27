using System.Text.Json;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using 引擎.核心.存档;
using 引擎.核心.状态;

namespace 引擎.表现.MonoGame;

public sealed record 兼容引擎运行配置(
    int? 自动退出帧 = null,
    string? 模组包目录 = null,
    string? 验收截图路径 = null,
    string? 验收报告路径 = null,
    bool 跳过片头 = false,
    bool 验收自动开始新游戏 = false);

public sealed class 兼容引擎游戏 : Game
{
    private static readonly JsonSerializerOptions 报告Json选项 = new() { WriteIndented = true };
    private readonly GraphicsDeviceManager 图形;
    private readonly 兼容引擎运行配置 配置;
    private readonly 输入边沿服务 输入服务 = new();
    private readonly 主菜单像素布局 菜单布局 = 主菜单像素布局.建立();
    private readonly 启动流程状态机 启动流程;
    private readonly List<Texture2D> 纹理资源 = [];
    private SpriteBatch? 图像批次;
    private RenderTarget2D? 基准画布;
    private 模组表现资源库? 资源库;
    private 音频播放服务? 音频;
    private Windows片头播放器? 片头;
    private Texture2D? 标题画面;
    private Texture2D? 菜单画面;
    private 游戏状态容器? 当前游戏;
    private 游戏状态摘要? 新游戏摘要;
    private int 已更新帧数;
    private int 上次菜单项目 = -1;
    private string? 上次菜单提示;
    private bool 已尝试打开片头;
    private bool 自动新游戏已执行;
    private bool 截图已写;
    private bool 报告已写;
    private bool 片头打开成功;
    private bool 片头确认播放;
    private string? 片头错误;
    private 输入边沿事件? 最近输入;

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
            音频 = new 音频播放服务(资源库);
            音频.加载第一阶段全部资源();
        }

        刷新菜单画面();
        base.LoadContent();
    }

    protected override void Update(GameTime gameTime)
    {
        已更新帧数 += 1;
        最近输入 = 输入服务.更新(读取输入());
        音频?.每帧更新();

        if (启动流程.阶段 == 启动画面阶段.片头)
        {
            更新片头();
        }

        var 动作 = 启动流程.处理输入(最近输入, 菜单布局);
        if (启动流程.阶段 != 启动画面阶段.片头 && 片头 is not null)
        {
            关闭片头();
        }

        if (配置.验收自动开始新游戏
            && !自动新游戏已执行
            && 启动流程.阶段 == 启动画面阶段.主菜单
            && 已更新帧数 >= 5)
        {
            自动新游戏已执行 = true;
            动作 = 启动流程.执行当前项目();
        }

        执行动作(动作);
        刷新菜单画面();

        if (配置.验收报告路径 is not null
            && !报告已写
            && 已更新帧数 >= Math.Min(22, 配置.自动退出帧 ?? 22))
        {
            写验收报告();
            报告已写 = true;
        }

        if (Keyboard.GetState().IsKeyDown(Keys.Escape))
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
        新游戏摘要 = 游戏状态比较器.生成摘要(状态);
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
        if (标题画面 is not null)
        {
            图像批次.Draw(标题画面, new Rectangle(0, 40, 640, 400), Color.White);
        }

        if (启动流程.阶段 == 启动画面阶段.主菜单 && 菜单画面 is not null)
        {
            图像批次.Draw(菜单画面, Vector2.Zero, Color.White);
        }

        图像批次.End();

        if (!截图已写 && 配置.验收截图路径 is not null && 已更新帧数 >= 20)
        {
            写截图(基准画布, 配置.验收截图路径);
            截图已写 = true;
        }

        GraphicsDevice.SetRenderTarget(null);
        GraphicsDevice.Clear(Color.Black);
        var 布局 = 逻辑画布.计算布局(
            GraphicsDevice.PresentationParameters.BackBufferWidth,
            GraphicsDevice.PresentationParameters.BackBufferHeight);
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
            Math.Max(1, GraphicsDevice.PresentationParameters.BackBufferHeight));
        var 逻辑位置 = 布局.换算鼠标(鼠标.X, 鼠标.Y);
        var 按键 = new HashSet<游戏输入键>();
        if (键盘.IsKeyDown(Keys.Up)) 按键.Add(游戏输入键.上);
        if (键盘.IsKeyDown(Keys.Down)) 按键.Add(游戏输入键.下);
        if (键盘.IsKeyDown(Keys.Left)) 按键.Add(游戏输入键.左);
        if (键盘.IsKeyDown(Keys.Right)) 按键.Add(游戏输入键.右);
        if (键盘.IsKeyDown(Keys.Enter) || 键盘.IsKeyDown(Keys.Space)) 按键.Add(游戏输入键.确认);
        if (键盘.IsKeyDown(Keys.Escape)) 按键.Add(游戏输入键.取消);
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

    private void 写验收报告()
    {
        var 路径 = Path.GetFullPath(配置.验收报告路径!);
        Directory.CreateDirectory(Path.GetDirectoryName(路径)!);
        var 状态 = 当前游戏?.当前状态;
        var 报告 = new
        {
            协议 = "标题主菜单与新游戏验收/1",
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
            截图已写,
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
