using 引擎.核心.状态;
using 引擎.剧本;

namespace 引擎.基础测试;

public sealed class 原版EEX战场人数规则测试
{
    [Fact]
    public void 默认阵营和默认范围只统计活动类型2()
    {
        var 单位 = new[]
        {
            建立单位(0, 2, 0, 5, 5) with { HP = 0, 隐藏 = true },
            建立单位(1, 1, 2, 6, 5),
        };

        var 结果 = 判断(单位, -1, 1, 0, -1, 0, 0, 0, 0);

        Assert.Equal(1, 结果.数量);
        Assert.True(结果.条件成立);
    }

    [Fact]
    public void 只有范围低字节为1才扫矩形且不交换反向边界()
    {
        var 单位 = new[] { 建立单位(0, 2, 0, 5, 5) };

        var 模式2 = 判断(单位, 6, 1, 0, 2, 9, 9, 1, 1);
        var 反向矩形 = 判断(单位, 6, 0, 2, 1, 9, 9, 1, 1);
        var 高位被丢弃 = 判断(单位, 6, 1, 0, 0x101, 0x105, 0x105, 0x105, 0x105);

        Assert.Equal(1, 模式2.数量);
        Assert.Equal(0, 反向矩形.数量);
        Assert.Equal(1, 高位被丢弃.数量);
    }

    [Fact]
    public void 阵营分类折叠和合并条件按原版字节执行()
    {
        var 单位 = new[]
        {
            建立单位(0, 2, 0, 0, 0),
            建立单位(1, 2, 1, 1, 0),
            建立单位(2, 2, 2, 2, 0),
            建立单位(3, 2, 3, 3, 0),
            建立单位(4, 2, 7, 4, 0),
        };

        Assert.Equal(2, 判断(单位, 0x100, 2, 2, 0, 0, 0, 0, 0).数量);
        Assert.Equal(3, 判断(单位, 4, 3, 2, 0, 0, 0, 0, 0).数量);
        Assert.Equal(2, 判断(单位, 5, 2, 2, 0, 0, 0, 0, 0).数量);
        Assert.Equal(5, 判断(单位, 6, 5, 2, 0, 0, 0, 0, 0).数量);
        Assert.Equal(0, 判断(单位, 7, 0, 2, 0, 0, 0, 0, 0).数量);
    }

    [Fact]
    public void 阈值用无符号DWORD而未知比较码都表示相等()
    {
        var 单位 = new[] { 建立单位(0, 2, 0, 0, 0) };

        Assert.False(判断(单位, 6, -1, 0, 0, 0, 0, 0, 0).条件成立);
        Assert.True(判断(单位, 6, -1, 1, 0, 0, 0, 0, 0).条件成立);
        Assert.True(判断(单位, 6, 1, 3, 0, 0, 0, 0, 0).条件成立);
        Assert.True(判断(单位, 6, 1, ushort.MaxValue, 0, 0, 0, 0, 0).条件成立);
    }

    private static 战场人数条件结果 判断(
        IReadOnlyList<战场单位状态> 单位,
        int 阵营,
        int 阈值,
        int 比较,
        int 范围,
        int 起点X,
        int 起点Y,
        int 终点X,
        int 终点Y) =>
        原版EEX战场人数规则.判断(
            单位,
            阵营,
            阈值,
            比较,
            范围,
            起点X,
            起点Y,
            终点X,
            终点Y);

    private static 战场单位状态 建立单位(
        int 记录号,
        byte 活动类型,
        byte 原版阵营分类,
        int x,
        int y) =>
        new(
            记录号,
            记录号,
            战场阵营.我军,
            new 坐标(x, y),
            0,
            true,
            100,
            20,
            true,
            0,
            1,
            -1,
            -1,
            -1,
            "",
            null,
            null,
            0,
            0,
            0,
            [],
            原版活动类型: 活动类型,
            原版阵营分类: 原版阵营分类);
}
