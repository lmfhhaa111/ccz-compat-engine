using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace 引擎.表现.MonoGame;

public static class MonoGame纹理工厂
{
    public static Texture2D 建立纹理(GraphicsDevice 图形设备, 已解码画面 画面)
    {
        var 纹理 = new Texture2D(图形设备, 画面.宽, 画面.高, false, SurfaceFormat.Color);
        try
        {
            更新纹理(纹理, 画面);
            return 纹理;
        }
        catch
        {
            纹理.Dispose();
            throw;
        }
    }

    public static void 更新纹理(Texture2D 纹理, 已解码画面 画面)
    {
        ArgumentNullException.ThrowIfNull(纹理);
        ArgumentNullException.ThrowIfNull(画面);
        if (纹理.Width != 画面.宽 || 纹理.Height != 画面.高)
        {
            throw new ArgumentException("现有纹理尺寸与待更新画面不一致。", nameof(画面));
        }

        var 颜色 = new Color[画面.像素.Count];
        Parallel.For(0, 颜色.Length, i =>
        {
            var 像素 = 画面.像素[i];
            颜色[i] = new Color(像素.红, 像素.绿, 像素.蓝, 像素.透明度);
        });
        纹理.SetData(颜色);
    }
}
