using 引擎.数据;
using 引擎.表现.MonoGame;

namespace 引擎.基础测试;

public sealed class 基础工程测试
{
    [Fact]
    public void 正式技术版本已经固定()
    {
        Assert.Equal("0.1.0-dev", 引擎版本.当前版本);
        Assert.Equal(640, 游戏画面规格.基准宽);
        Assert.Equal(480, 游戏画面规格.基准高);
        Assert.Equal(40, 游戏画面规格.R背景上边);
        Assert.Equal(400, 游戏画面规格.R背景高);
        Assert.Equal(TimeSpan.FromMilliseconds(50), 游戏画面规格.逻辑更新时间);
    }

    [Theory]
    [InlineData(640, 480, 0, 0, 640, 480)]
    [InlineData(1280, 960, 0, 0, 1280, 960)]
    [InlineData(1366, 768, 363, 144, 640, 480)]
    public void 窗口只做整数倍放大并保留黑边(
        int 窗口宽,
        int 窗口高,
        int 预期X,
        int 预期Y,
        int 预期宽,
        int 预期高)
    {
        var 结果 = 兼容引擎游戏.计算整数倍画面(窗口宽, 窗口高);

        Assert.Equal(预期X, 结果.X);
        Assert.Equal(预期Y, 结果.Y);
        Assert.Equal(预期宽, 结果.Width);
        Assert.Equal(预期高, 结果.Height);
    }

    [Fact]
    public void 自动退出帧不能是零()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => new 兼容引擎游戏(0));
    }
}
