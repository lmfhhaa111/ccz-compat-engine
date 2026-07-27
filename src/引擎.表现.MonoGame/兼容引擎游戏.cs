using System.Text.Json;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using 引擎.核心.状态;

namespace 引擎.表现.MonoGame;

public sealed record 兼容引擎运行配置(
    int? 自动退出帧 = null,
    string? 模组包目录 = null,
    string? 验收截图路径 = null,
    string? 验收报告路径 = null,
    bool 执行片头实播 = false);

public sealed class 兼容引擎游戏 : Game
{
    private static readonly JsonSerializerOptions 报告Json选项 = new() { WriteIndented = true };
    private readonly GraphicsDeviceManager 图形;
    private readonly 兼容引擎运行配置 配置;
    private readonly 输入边沿服务 输入服务 = new();
    private readonly List<Texture2D> 纹理资源 = [];
    private SpriteBatch? 图像批次;
    private Texture2D? 黑色像素;
    private RenderTarget2D? 基准画布;
    private 模组表现资源库? 资源库;
    private 音频播放服务? 音频;
    private Windows片头播放器? 片头;
    private Texture2D? R背景;
    private Texture2D? 战场底图;
    private Texture2D? R人物;
    private Texture2D? 战场人物;
    private readonly List<Texture2D> 招式动画帧 = [];
    private readonly List<Texture2D> 召唤动画帧 = [];
    private readonly 定时帧播放器 招式动画播放 = new(19, 100, true);
    private readonly 定时帧播放器 召唤动画播放 = new(25, 100, true);
    private Texture2D? 归档字模;
    private int 已更新帧数;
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
        Window.Title = "曹操传兼容引擎";
    }

    protected override void LoadContent()
    {
        图像批次 = new SpriteBatch(GraphicsDevice);
        黑色像素 = new Texture2D(GraphicsDevice, 1, 1);
        黑色像素.SetData([Color.Black]);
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
            R背景 = 建立并登记(资源库.读取R背景(0));
            战场底图 = 建立并登记(资源库.读取战场底图(0));
            R人物 = 建立并登记(
                资源库.读取分帧图片("PMAPOBJ.e5", 0, 0, "Pmpalet.e5", 0, true));
            战场人物 = 建立并登记(
                资源库.读取分帧图片("UNIT_MOV.E5", 0, 0, "Spalet.e5", 0, true));
            for (var i = 0; i < 19; i += 1)
            {
                招式动画帧.Add(建立并登记(资源库.读取动画主画面("Meff.e5", 3, i, 0)));
            }

            for (var i = 0; i < 25; i += 1)
            {
                召唤动画帧.Add(建立并登记(资源库.读取动画主画面("Mcall00.e5", 0, i, 0)));
            }
            归档字模 = 建立并登记(资源库.读取归档Font字模(0));

            音频 = new 音频播放服务(资源库);
            音频.加载第一阶段全部资源();
            音频.播放音乐(2);
            音频.播放音效(0, 音效播放模式.单次);
        }

        base.LoadContent();
    }

    protected override void Update(GameTime gameTime)
    {
        已更新帧数 += 1;
        最近输入 = 输入服务.更新(读取输入());
        音频?.每帧更新();
        招式动画播放.更新(gameTime.ElapsedGameTime);
        召唤动画播放.更新(gameTime.ElapsedGameTime);

        if (配置.执行片头实播
            && 已更新帧数 == 10
            && 资源库 is not null)
        {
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
            }
        }
        else if (已更新帧数 == 12 && 片头 is not null)
        {
            try
            {
                片头确认播放 = 片头.正在播放;
            }
            catch (Exception 异常)
            {
                片头错误 = $"{异常.GetType().Name}: {异常.Message}";
            }
        }
        else if (已更新帧数 == 15 && 片头 is not null)
        {
            片头.跳过并关闭();
            片头.Dispose();
            片头 = null;
        }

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

    protected override void Draw(GameTime gameTime)
    {
        if (图像批次 is null || 黑色像素 is null || 基准画布 is null)
        {
            return;
        }

        GraphicsDevice.SetRenderTarget(基准画布);
        GraphicsDevice.Clear(Color.Black);
        图像批次.Begin(samplerState: SamplerState.PointClamp);
        if (R背景 is not null)
        {
            图像批次.Draw(R背景, new Rectangle(0, 0, 640, 400), Color.White);
        }

        if (战场底图 is not null)
        {
            图像批次.Draw(
                战场底图,
                new Rectangle(320, 200, 320, 240),
                new Rectangle(0, 0, 320, 240),
                Color.White);
        }

        if (R人物 is not null)
        {
            图像批次.Draw(R人物, new Vector2(72, 300), Color.White);
        }

        if (战场人物 is not null)
        {
            图像批次.Draw(战场人物, new Vector2(360, 330), Color.White);
        }

        if (招式动画帧.Count > 0)
        {
            图像批次.Draw(招式动画帧[招式动画播放.当前帧], new Vector2(430, 300), Color.White);
        }

        if (召唤动画帧.Count > 0)
        {
            图像批次.Draw(
                召唤动画帧[召唤动画播放.当前帧],
                new Rectangle(500, 245, 120, 120),
                Color.White);
        }

        图像批次.Draw(黑色像素, new Rectangle(0, 440, 640, 40), Color.White);
        if (归档字模 is not null)
        {
            图像批次.Draw(归档字模, new Rectangle(16, 444, 32, 32), Color.White);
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

    private Texture2D 建立并登记(已解码画面 画面)
    {
        var 纹理 = MonoGame纹理工厂.建立纹理(GraphicsDevice, 画面);
        纹理资源.Add(纹理);
        return 纹理;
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
        var 报告 = new
        {
            协议 = "MonoGame正式运行外壳验收/1",
            后端 = "WindowsDX",
            基准画布 = new { 宽 = 640, 高 = 480, 常规画面高 = 440 },
            固定逻辑毫秒 = 游戏画面规格.逻辑更新时间.TotalMilliseconds,
            资源 = new
            {
                R背景 = R背景 is null ? null : new { R背景.Width, R背景.Height },
                HM00 = 战场底图 is null ? null : new { 战场底图.Width, 战场底图.Height },
                R人物 = R人物 is null ? null : new { R人物.Width, R人物.Height },
                战场人物 = 战场人物 is null ? null : new { 战场人物.Width, 战场人物.Height },
                招式动画 = 招式动画帧.Count == 0
                    ? null
                    : new { 招式动画帧[0].Width, 招式动画帧[0].Height, 帧数 = 招式动画帧.Count },
                召唤动画 = 召唤动画帧.Count == 0
                    ? null
                    : new { 召唤动画帧[0].Width, 召唤动画帧[0].Height, 帧数 = 召唤动画帧.Count },
                归档字模 = 归档字模 is null ? null : new { 归档字模.Width, 归档字模.Height },
            },
            音频 = new
            {
                已加载音乐 = 音频?.已加载音乐数 ?? 0,
                已加载音效 = 音频?.已加载音效数 ?? 0,
                已加载WAV格式 = 音频?.已加载WAV格式数 ?? 0,
                当前音乐 = 音频?.当前音乐Track号,
                当前音效 = 音频?.当前WAV编号,
            },
            片头 = new
            {
                打开成功 = 片头打开成功,
                确认进入播放状态 = 片头确认播放,
                错误 = 片头错误,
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
            片头?.Dispose();
            音频?.Dispose();
            foreach (var 纹理 in 纹理资源)
            {
                纹理.Dispose();
            }

            基准画布?.Dispose();
            黑色像素?.Dispose();
            图像批次?.Dispose();
        }

        base.Dispose(disposing);
    }
}
