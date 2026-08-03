using 引擎.核心.状态;
using 引擎.数据.当前版本;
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
    public void 战场视口使用原始四十八像素格并跟随光标()
    {
        var 视口 = 战场视口布局.以光标为中心(new 坐标(7, 14), 18, 24);

        Assert.Equal((40, 456, 640, 480), (视口.地图像素X, 视口.地图像素Y, 视口.宽, 视口.高));
        Assert.Equal(new 坐标(7, 14), 视口.画布转地图格(320, 240, 18, 24));
        Assert.Equal((296, 216), 视口.地图格转画布(new 坐标(7, 14)));
    }

    [Fact]
    public void 当前程序S形象表和Unit条目换算固定()
    {
        var 规则 = 当前版本S人物显示规则.建立();

        Assert.Equal(1024, 规则.人物S特殊形象号.Count);
        Assert.Equal(0, 规则.人物S特殊形象号[0]);
        Assert.Equal(35, 规则.人物S特殊形象号[202]);
        Assert.Equal(34, 规则.人物S特殊形象号[204]);
        Assert.Equal(338, 当前版本S人物显示规则.计算UNIT条目号(35, 0, 2));
        Assert.Equal(337, 当前版本S人物显示规则.计算UNIT条目号(34, 0, 2));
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
    public void 转换包能按当前程序形象表读取首战真实人物()
    {
        var 路径 = Environment.GetEnvironmentVariable("E5_TEST_PACKAGE_DIR");
        if (string.IsNullOrWhiteSpace(路径))
        {
            return;
        }

        var 资源 = new 模组表现资源库(路径);
        var 主角 = 资源.读取战场人物待机帧(0, 18, 0, 0, 0, 0);
        var 镖师 = 资源.读取战场人物待机帧(204, 16, 2, 2, 1, 0);

        Assert.Equal((48, 48), (主角.宽, 主角.高));
        Assert.Equal((48, 48), (镖师.宽, 镖师.高));
        Assert.Contains(主角.像素, 项 => 项.透明度 > 0);
        Assert.Contains(镖师.像素, 项 => 项.透明度 > 0);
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
