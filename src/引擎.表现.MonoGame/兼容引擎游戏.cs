using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;

namespace 引擎.表现.MonoGame;

public sealed class 兼容引擎游戏 : Game
{
    private readonly GraphicsDeviceManager 图形;
    private readonly int? 自动退出帧;
    private SpriteBatch? 图像批次;
    private Texture2D? 黑色像素;
    private int 已更新帧数;

    public 兼容引擎游戏(int? 自动退出帧 = null)
    {
        if (自动退出帧 is not null)
        {
            ArgumentOutOfRangeException.ThrowIfNegativeOrZero(自动退出帧.Value);
        }

        this.自动退出帧 = 自动退出帧;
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
        黑色像素.SetData(new[] { Color.Black });
    }

    protected override void Update(GameTime gameTime)
    {
        已更新帧数 += 1;
        if (Keyboard.GetState().IsKeyDown(Keys.Escape))
        {
            Exit();
        }
        else if (自动退出帧 is not null && 已更新帧数 >= 自动退出帧.Value)
        {
            Exit();
        }

        base.Update(gameTime);
    }

    protected override void Draw(GameTime gameTime)
    {
        GraphicsDevice.Clear(Color.Black);
        if (图像批次 is not null && 黑色像素 is not null)
        {
            var 目标 = 计算整数倍画面(
                GraphicsDevice.PresentationParameters.BackBufferWidth,
                GraphicsDevice.PresentationParameters.BackBufferHeight);

            图像批次.Begin(samplerState: SamplerState.PointClamp);
            图像批次.Draw(黑色像素, 目标, Color.White);
            图像批次.End();
        }

        base.Draw(gameTime);
    }

    public static Rectangle 计算整数倍画面(int 窗口宽, int 窗口高)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(窗口宽);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(窗口高);

        var 倍率 = Math.Max(
            1,
            Math.Min(
                窗口宽 / 游戏画面规格.基准宽,
                窗口高 / 游戏画面规格.基准高));
        var 宽 = 游戏画面规格.基准宽 * 倍率;
        var 高 = 游戏画面规格.基准高 * 倍率;
        return new Rectangle((窗口宽 - 宽) / 2, (窗口高 - 高) / 2, 宽, 高);
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            黑色像素?.Dispose();
            图像批次?.Dispose();
        }

        base.Dispose(disposing);
    }
}
