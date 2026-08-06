using 引擎.核心.模组;
using 引擎.核心.状态;
using 引擎.剧本;

namespace 引擎.基础测试;

public sealed class EEX变量DWORD算术测试
{
    private static readonly Guid 固定本局ID =
        Guid.Parse("ce6b8000-0000-0000-0000-000000000001");
    private static readonly DateTimeOffset 固定时间 =
        new(2026, 8, 7, 20, 0, 0, TimeSpan.Zero);

    [Fact]
    public void 加减乘和赋值保留DWORD低32位()
    {
        Assert.Equal(0U, 第一阶段EEX解释器.计算变量运算DWORD(uint.MaxValue, 0, 1));
        Assert.Equal(uint.MaxValue, 第一阶段EEX解释器.计算变量运算DWORD(0, 1, 1));
        Assert.Equal(0U, 第一阶段EEX解释器.计算变量运算DWORD(0x80000000U, 3, 2));
        Assert.Equal(0xFFFFFFFFU, 第一阶段EEX解释器.计算变量运算DWORD(0, 2, uint.MaxValue));
    }

    [Fact]
    public void 除法和余数按无符号DWORD计算并拒绝除零()
    {
        Assert.Equal(0x40000000U, 第一阶段EEX解释器.计算变量运算DWORD(0x80000000U, 4, 2));
        Assert.Equal(1U, 第一阶段EEX解释器.计算变量运算DWORD(uint.MaxValue, 5, 2));
        var 异常 = Assert.Throws<InvalidOperationException>(
            () => 第一阶段EEX解释器.计算变量运算DWORD(10, 4, 0));
        Assert.Contains("不能为0", 异常.Message, StringComparison.Ordinal);
        Assert.Throws<InvalidOperationException>(
            () => 第一阶段EEX解释器.计算变量运算DWORD(10, 6, 2));
    }

    [Fact]
    public void 正式状态槽按原始DWORD位模式读写()
    {
        var 状态 = 建立状态();
        var 整数变量 = 状态.全局剧情.整数变量.ToArray();
        整数变量[10] = -1;
        整数变量[11] = 1;
        状态 = 状态 with
        {
            全局剧情 = 状态.全局剧情 with
            {
                整数变量 = 整数变量,
                稳定引用变量 =
                [
                    new 稳定引用变量(5, 稳定引用类型.人物, int.MaxValue, "人物:5"),
                    new 稳定引用变量(6, 稳定引用类型.原始整数, 1, null),
                ],
            },
        };

        状态 = 第一阶段EEX解释器.执行变量运算核心(状态, 2, 10, 0, 4, 11);
        Assert.Equal(0, 状态.全局剧情.整数变量[10]);

        状态 = 第一阶段EEX解释器.执行变量运算核心(状态, 1, 5, 0, 2, 6);
        var 引用 = Assert.Single(状态.全局剧情.稳定引用变量, 项 => 项.变量号 == 5);
        Assert.Equal(int.MinValue, 引用.原始32位值);
        Assert.Equal(稳定引用类型.原始整数, 引用.类型);
        Assert.Null(引用.稳定ID);
    }

    [Theory]
    [InlineData(0, 0, 0, 0)]
    [InlineData(1, 0, 1, 0)]
    [InlineData(1, 0, 3, 0)]
    [InlineData(2, 0, 5, 0)]
    public void 没有稳定别名的裸地址寻址明确失败(
        int 左类型,
        int 左编号,
        int 右类型,
        int 右原值)
    {
        var 异常 = Assert.Throws<InvalidOperationException>(
            () => 第一阶段EEX解释器.执行变量运算核心(
                建立状态(),
                左类型,
                左编号,
                2,
                右类型,
                右原值));
        Assert.True(
            异常.Message.Contains("不能猜测", StringComparison.Ordinal)
            || 异常.Message.Contains("无法安全表示", StringComparison.Ordinal),
            异常.Message);
    }

    [Theory]
    [InlineData(1, -1, 0, 0)]
    [InlineData(1, 2048, 0, 0)]
    [InlineData(2, 4096, 0, 0)]
    [InlineData(2, 0, 4, 4096)]
    public void 原版两张变量表边界使用无符号索引(
        int 左类型,
        int 左编号,
        int 右类型,
        int 右原值)
    {
        var 异常 = Assert.Throws<InvalidOperationException>(
            () => 第一阶段EEX解释器.执行变量运算核心(
                建立状态(),
                左类型,
                左编号,
                2,
                右类型,
                右原值));
        Assert.Contains("越界", 异常.Message, StringComparison.Ordinal);
    }

    private static 游戏状态 建立状态()
    {
        var 路径 = Environment.GetEnvironmentVariable("E5_TEST_PACKAGE_DIR");
        if (string.IsNullOrWhiteSpace(路径))
        {
            throw new InvalidOperationException(
                "未设置E5_TEST_PACKAGE_DIR，无法建立EEX变量算术定向测试状态。");
        }

        return 新游戏状态工厂.建立(
            只读模组包.打开(路径),
            固定本局ID,
            固定时间);
    }
}
