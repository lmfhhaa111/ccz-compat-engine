using System.Drawing;
using System.Drawing.Imaging;
using System.Text;
using System.Text.Json;
using 引擎.对照;

namespace 引擎.基础测试;

public sealed class 画面自动对照测试
{
    private static readonly JsonSerializerOptions 写出Json选项 = new() { WriteIndented = true };

    [Fact]
    public void 自动对齐可以消除截图整体小位移()
    {
        var 目录 = 建立目录();
        try
        {
            var 原版路径 = Path.Combine(目录, "原版.png");
            var 新引擎路径 = Path.Combine(目录, "新引擎.png");
            写图(原版路径, 48, 40, (x, y) => Color.FromArgb(255, x * 5 % 256, y * 7 % 256, (x * 11 + y * 13) % 256));
            写图(
                新引擎路径,
                48,
                40,
                (x, y) => x >= 2 && y >= 1
                    ? Color.FromArgb(255, (x - 2) * 5 % 256, (y - 1) * 7 % 256, ((x - 2) * 11 + (y - 1) * 13) % 256)
                    : Color.Black);

            var 结果 = 画面对照器.比较(
                new 画面对照样本("T-01", "整体位移", 原版路径, 新引擎路径, 自动位移半径: 3),
                原版路径,
                新引擎路径,
                Path.Combine(目录, "输出"));

            Assert.True(结果.通过);
            Assert.Equal((2, 1), (结果.新引擎水平位移, 结果.新引擎垂直位移));
            Assert.Equal(0, 结果.差异像素数);
        }
        finally
        {
            Directory.Delete(目录, recursive: true);
        }
    }

    [Fact]
    public void 局部颜色错误会生成标注图和大白话报告()
    {
        var 目录 = 建立目录();
        try
        {
            var 原版路径 = Path.Combine(目录, "原版.png");
            var 新引擎路径 = Path.Combine(目录, "新引擎.png");
            写图(原版路径, 64, 48, (x, y) => Color.FromArgb(255, 30 + x, 40 + y, 80));
            写图(
                新引擎路径,
                64,
                48,
                (x, y) => x is >= 20 and < 30 && y is >= 12 and < 22
                    ? Color.Red
                    : Color.FromArgb(255, 30 + x, 40 + y, 80));
            var 清单路径 = Path.Combine(目录, "清单.json");
            var 清单 = new 画面对照清单(
                画面对照器.清单协议,
                [new 画面对照样本("T-02", "局部颜色错误", "原版.png", "新引擎.png")]);
            File.WriteAllText(
                清单路径,
                JsonSerializer.Serialize(清单, 写出Json选项),
                new UTF8Encoding(false));

            var 输出 = Path.Combine(目录, "报告");
            var 结果 = 画面对照器.执行清单(清单路径, 输出);
            var 样本 = Assert.Single(结果.样本);

            Assert.False(样本.通过);
            Assert.Equal(100, 样本.差异像素数);
            Assert.NotEmpty(样本.主要差异区域);
            Assert.True(File.Exists(样本.差异标注图));
            Assert.True(File.Exists(样本.并排对照图));
            Assert.Contains("不能当作已经对齐", File.ReadAllText(Path.Combine(输出, "画面对照报告.md")));
        }
        finally
        {
            Directory.Delete(目录, recursive: true);
        }
    }

    [Fact]
    public void 非阻断历史样本不会让整批报告失败()
    {
        var 目录 = 建立目录();
        try
        {
            var 原版路径 = Path.Combine(目录, "原版.png");
            var 新引擎路径 = Path.Combine(目录, "新引擎.png");
            写图(原版路径, 16, 16, (_, _) => Color.Blue);
            写图(新引擎路径, 16, 16, (_, _) => Color.Red);
            var 清单路径 = Path.Combine(目录, "清单.json");
            var 清单 = new 画面对照清单(
                画面对照器.清单协议,
                [new 画面对照样本("T-03", "已知历史差异", "原版.png", "新引擎.png", 阻断构建: false)]);
            File.WriteAllText(清单路径, JsonSerializer.Serialize(清单), new UTF8Encoding(false));

            var 结果 = 画面对照器.执行清单(清单路径, Path.Combine(目录, "报告"));

            Assert.False(结果.样本[0].通过);
            Assert.True(结果.阻断样本全部通过);
        }
        finally
        {
            Directory.Delete(目录, recursive: true);
        }
    }

    private static string 建立目录()
    {
        var 路径 = Path.Combine(Path.GetTempPath(), "曹操传兼容引擎画面对照测试", Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(路径);
        return 路径;
    }

    private static void 写图(string 路径, int 宽, int 高, Func<int, int, Color> 取色)
    {
        using var 位图 = new Bitmap(宽, 高, PixelFormat.Format32bppArgb);
        for (var y = 0; y < 高; y += 1)
        {
            for (var x = 0; x < 宽; x += 1)
            {
                位图.SetPixel(x, y, 取色(x, y));
            }
        }

        位图.Save(路径, ImageFormat.Png);
    }
}
