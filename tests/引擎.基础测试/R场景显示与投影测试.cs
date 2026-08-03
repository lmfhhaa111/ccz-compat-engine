using 引擎.核心.状态;
using 引擎.表现.MonoGame;

namespace 引擎.基础测试;

public sealed class R场景显示与投影测试
{
    [Theory]
    [InlineData(53, 48, 352, 252)]
    [InlineData(39, 45, 264, 184)]
    [InlineData(39, 26, 416, 108)]
    public void 当前版本等距投影和反向换算逐格一致(
        int 地图X,
        int 地图Y,
        int 画布X,
        int 画布Y)
    {
        var 地图 = new 坐标(地图X, 地图Y);
        var 画布 = R场景投影.地图格转画布(地图);

        Assert.Equal(new R画布坐标(画布X, 画布Y), 画布);
        Assert.Equal(地图, R场景投影.画布转最近地图格(画布.X, 画布.Y));
    }

    [Fact]
    public void R人物按原程序从投影横坐标开始并落在背景内()
    {
        var 矩形 = R场景投影.R人物画布矩形(new 坐标(53, 48));

        Assert.Equal(new Microsoft.Xna.Framework.Rectangle(352, 188, 48, 64), 矩形);
    }

    [Fact]
    [Trait("类别", "真实模组")]
    public void 转换包带有完整人物形象表并能读取福威镖局人物帧()
    {
        var 路径 = Environment.GetEnvironmentVariable("E5_TEST_PACKAGE_DIR");
        if (string.IsNullOrWhiteSpace(路径))
        {
            return;
        }

        var 资源 = new 模组表现资源库(路径);
        Assert.Equal(1024, 资源.R人物显示.人物R形象号.Count);
        Assert.Equal(174, 资源.R人物显示.人物R形象号[1001]);

        var 向右 = 资源.读取R人物帧(1001, 1, 17, 0, 42);
        var 向下 = 资源.读取R人物帧(1001, 2, 17, 0, 42);
        Assert.Equal((48, 64), (向右.宽, 向右.高));
        for (var y = 0; y < 64; y += 1)
        {
            for (var x = 0; x < 48; x += 1)
            {
                Assert.Equal(
                    向下.像素[y * 48 + x],
                    向右.像素[y * 48 + 47 - x]);
            }
        }
    }

    [Fact]
    [Trait("类别", "真实模组")]
    public void R场景阻挡表严格返回一万格()
    {
        var 路径 = Environment.GetEnvironmentVariable("E5_TEST_PACKAGE_DIR");
        if (string.IsNullOrWhiteSpace(路径))
        {
            return;
        }

        var 资源 = new 模组表现资源库(路径);
        var 阻挡 = 资源.读取R场景阻挡(1);

        Assert.Equal(10000, 阻挡.Length);
        Assert.Contains(true, 阻挡);
        Assert.Contains(false, 阻挡);
    }
}
