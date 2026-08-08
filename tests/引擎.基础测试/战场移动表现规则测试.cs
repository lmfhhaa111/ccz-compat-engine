using 引擎.核心.状态;
using 引擎.表现.MonoGame;

namespace 引擎.基础测试;

public sealed class 战场移动表现规则测试
{
    [Theory]
    [InlineData(false, 0, 48)]
    [InlineData(false, 1, 12)]
    [InlineData(false, 2, 6)]
    [InlineData(true, 0, 48)]
    [InlineData(true, 1, 24)]
    [InlineData(true, 2, 12)]
    public void 原版两张速度表逐项固定(bool 表值为零, int 速度档, int 期望像素) =>
        Assert.Equal(
            期望像素,
            战场移动表现规则.取得每次前进像素(表值为零, 速度档));

    [Fact]
    public void 四次十二像素推进一格并保留下一段恢复点()
    {
        坐标[] 路径 = [new(2, 3), new(3, 3), new(3, 4)];
        var 位置 = 0;
        var 子格 = 0;
        for (var i = 0; i < 3; i += 1)
        {
            var 结果 = 战场移动表现规则.推进一格时间(
                路径,
                位置,
                子格,
                12);
            位置 = 结果.路径位置;
            子格 = 结果.子格像素;
            Assert.False(结果.已完成);
        }

        Assert.Equal(0, 位置);
        Assert.Equal(36, 子格);
        var 第四次 = 战场移动表现规则.推进一格时间(
            路径,
            位置,
            子格,
            12);
        Assert.False(第四次.已完成);
        Assert.Equal(1, 第四次.路径位置);
        Assert.Equal(0, 第四次.子格像素);
    }

    [Fact]
    public void 最后一段结束后停在终点且没有残留子格()
    {
        坐标[] 路径 = [new(2, 3), new(3, 3)];
        var 结果 = 战场移动表现规则.推进一格时间(路径, 0, 36, 12);
        Assert.True(结果.已完成);
        Assert.Equal(1, 结果.路径位置);
        Assert.Equal(0, 结果.子格像素);
    }

    [Theory]
    [InlineData(0, 2, false)]
    [InlineData(1, 4, false)]
    [InlineData(2, 0, false)]
    [InlineData(3, 4, true)]
    public void 第一半格使用各朝向第一张走路帧(int 朝向, int 帧号, bool 翻转)
    {
        var 结果 = 战场移动表现规则.取得人物帧(朝向, 12);
        Assert.Equal(帧号, 结果.帧号);
        Assert.Equal(翻转, 结果.水平翻转);
    }

    [Theory]
    [InlineData(0, 0, -1)]
    [InlineData(1, 1, 0)]
    [InlineData(2, 0, 1)]
    [InlineData(3, -1, 0)]
    public void 路径相邻格精确转换朝向(int 期望, int 差X, int 差Y) =>
        Assert.Equal(
            期望,
            战场移动表现规则.取得朝向(new 坐标(5, 5), new 坐标(5 + 差X, 5 + 差Y)));
}
