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
    public void 首战保持四十八像素格并扩大画布显示完整地图()
    {
        var 视口 = 战场视口布局.原尺寸完整显示(18, 24);

        Assert.Equal((0, 0, 864, 1152), (视口.地图像素X, 视口.地图像素Y, 视口.宽, 视口.高));
        Assert.Equal((0, 68, 864, 1152), (视口.画布X, 视口.画布Y, 视口.画布宽, 视口.画布高));
        Assert.Equal((864, 1220), (视口.总画布宽, 视口.总画布高));
        Assert.Equal((336, 740, 48, 48), 视口.地图格转画布矩形(new 坐标(7, 14)));
        Assert.Equal(new 坐标(7, 14), 视口.画布转地图格(360, 764, 18, 24));
        Assert.Null(视口.画布转地图格(360, 67, 18, 24));
        Assert.Null(视口.画布转地图格(864, 764, 18, 24));
    }

    [Theory]
    [InlineData(7, 14, true, 24, 92, 148, 92)]
    [InlineData(7, 2, true, 24, 1036, 148, 1092)]
    [InlineData(7, 14, false, 712, 92, 24, 92)]
    [InlineData(7, 2, false, 712, 1036, 24, 1092)]
    public void 战斗台词按人物上下位置和左右方向避让说话人(
        int 人物X,
        int 人物Y,
        bool 头像在左,
        int 头像X,
        int 头像Y,
        int 文字框X,
        int 文字框Y)
    {
        var 视口 = 战场视口布局.原尺寸完整显示(18, 24);

        var 布局 = 战场界面画面工厂.计算原版战斗台词布局(
            视口,
            new 坐标(人物X, 人物Y),
            头像在左);

        Assert.Equal((头像X, 头像Y, 128, 160),
            (布局.头像框.X, 布局.头像框.Y, 布局.头像框.Width, 布局.头像框.Height));
        Assert.Equal((文字框X, 文字框Y, 104),
            (布局.文字框.X, 布局.文字框.Y, 布局.文字框.Height));
    }

    [Theory]
    [InlineData(30, 10, 0, 68, 1440, 480, 1440, 548)]
    [InlineData(10, 30, 80, 68, 480, 1440, 640, 1508)]
    public void 不同宽高的关卡都按原尺寸扩大画布完整显示(
        int 地图格宽,
        int 地图格高,
        int 画布X,
        int 画布Y,
        int 画布宽,
        int 画布高,
        int 总画布宽,
        int 总画布高)
    {
        var 视口 = 战场视口布局.原尺寸完整显示(地图格宽, 地图格高);

        Assert.Equal((画布X, 画布Y, 画布宽, 画布高),
            (视口.画布X, 视口.画布Y, 视口.画布宽, 视口.画布高));
        Assert.Equal((总画布宽, 总画布高), (视口.总画布宽, 视口.总画布高));
        Assert.Equal((地图格宽 * 48, 地图格高 * 48), (视口.宽, 视口.高));

        var 最后一格 = new 坐标(地图格宽 - 1, 地图格高 - 1);
        var 最后一格画面 = 视口.地图格转画布矩形(最后一格);
        Assert.Equal(视口.画布X + 视口.画布宽, 最后一格画面.X + 最后一格画面.宽);
        Assert.Equal(视口.画布Y + 视口.画布高, 最后一格画面.Y + 最后一格画面.高);
        Assert.Equal(
            最后一格,
            视口.画布转地图格(
                视口.画布X + 视口.画布宽 - 1,
                视口.画布Y + 视口.画布高 - 1,
                地图格宽,
                地图格高));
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
    public void 当前二十二张战场都按各自原尺寸扩大画布()
    {
        var 路径 = Environment.GetEnvironmentVariable("E5_TEST_PACKAGE_DIR");
        if (string.IsNullOrWhiteSpace(路径))
        {
            return;
        }

        var 资源 = new 模组表现资源库(路径);
        for (var 地图号 = 0; 地图号 < 22; 地图号 += 1)
        {
            var HM = 资源.取得资源($"HM{地图号:D2}.E5", null);
            var 格宽 = 模组表现资源库.读取整数属性(HM, "格宽");
            var 格高 = 模组表现资源库.读取整数属性(HM, "格高");
            var 视口 = 战场视口布局.原尺寸完整显示(格宽, 格高);

            Assert.Equal(格宽 * 48, 视口.画布宽);
            Assert.Equal(格高 * 48, 视口.画布高);
            Assert.Equal(视口.画布高 + 战场视口布局.战斗顶部界面高, 视口.总画布高);
            Assert.True(视口.总画布宽 >= 视口.画布宽);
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
