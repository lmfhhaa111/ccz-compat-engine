using 引擎.剧本;

namespace 引擎.基础测试;

public sealed class EEX回合上限规则测试
{
    [Theory]
    [InlineData(5, 5, 0)]
    [InlineData(5, 6, 1)]
    [InlineData(0, 1, 0)]
    [InlineData(0, 2, 1)]
    public void 赋值只接受严格大于当前显示回合的低BYTE(int 当前回合, int 候选, int 返回码)
    {
        var 结果 = 第一阶段EEX解释器.计算原版回合上限修改(
            true,
            当前回合,
            20,
            0,
            候选);

        Assert.Equal(返回码, 结果.返回码);
        Assert.Equal(返回码 == 1 ? (byte)候选 : (byte)20, 结果.新上限);
    }

    [Theory]
    [InlineData(250, 10, 4)]
    [InlineData(250, 258, 252)]
    [InlineData(300, 1, 45)]
    public void 加法把旧值和右值都按BYTE并自然回绕(int 旧值, int 增量, int 期望)
    {
        var 结果 = 第一阶段EEX解释器.计算原版回合上限修改(
            true,
            1,
            旧值,
            1,
            增量);

        Assert.Equal(1, 结果.返回码);
        Assert.True(结果.刷新显示);
        Assert.Equal((byte)期望, 结果.新上限);
    }

    [Theory]
    [InlineData(2, 0, false)]
    [InlineData(-1, 0, false)]
    [InlineData(3, 1, true)]
    public void 特殊和未知操作码保留原版返回语义(int 操作, int 返回码, bool 刷新)
    {
        var 结果 = 第一阶段EEX解释器.计算原版回合上限修改(
            true,
            1,
            20,
            操作,
            9);

        Assert.Equal(20, 结果.新上限);
        Assert.Equal(返回码, 结果.返回码);
        Assert.Equal(刷新, 结果.刷新显示);
    }

    [Fact]
    public void 战斗外和两个读参哨兵都按原版停止()
    {
        var 战斗外 = 第一阶段EEX解释器.计算原版回合上限修改(false, 1, 20, 1, 5);
        var 操作哨兵 = 第一阶段EEX解释器.计算原版回合上限修改(true, 1, 20, 0x8000, 5);
        var 数值哨兵 = 第一阶段EEX解释器.计算原版回合上限修改(true, 1, 20, 1, int.MinValue);

        Assert.Equal(0, 战斗外.返回码);
        Assert.Equal(5, 操作哨兵.返回码);
        Assert.Equal(5, 数值哨兵.返回码);
        Assert.False(操作哨兵.刷新显示);
        Assert.False(数值哨兵.刷新显示);
    }
}
