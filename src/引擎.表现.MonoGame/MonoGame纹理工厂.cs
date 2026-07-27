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
            纹理.SetData(
                画面.像素.Select(
                        像素 => new Color(像素.红, 像素.绿, 像素.蓝, 像素.透明度))
                    .ToArray());
            return 纹理;
        }
        catch
        {
            纹理.Dispose();
            throw;
        }
    }
}
