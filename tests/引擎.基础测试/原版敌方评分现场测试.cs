using 引擎.核心.状态;
using 引擎.战斗;

namespace 引擎.基础测试;

public sealed class 原版敌方评分现场测试
{
    [Fact]
    public void 构造时严格校验两张BYTE平面的长度()
    {
        Assert.Throws<ArgumentException>(() => new 原版敌方评分现场(
            2,
            2,
            [0, 1, 2],
            [3, 4, 5, 6],
            null));
        Assert.Throws<ArgumentException>(() => new 原版敌方评分现场(
            2,
            2,
            [0, 1, 2, 3],
            [4, 5, 6, 7, 8],
            null));
    }

    [Fact]
    public void 构造时复制输入并只暴露只读平面()
    {
        byte[] 普通攻击门 = [1, 2, 3, 4];
        byte[] 累计评分 = [5, 6, 7, 8];
        var 禁止落点 = new 坐标(1, 0);
        var 现场 = new 原版敌方评分现场(
            2,
            2,
            普通攻击门,
            累计评分,
            禁止落点);

        普通攻击门[0] = 90;
        累计评分[3] = 91;

        Assert.Equal([1, 2, 3, 4], 现场.普通攻击门平面);
        Assert.Equal([5, 6, 7, 8], 现场.累计评分平面);
        Assert.Equal(禁止落点, 现场.禁止落点);
        Assert.Throws<NotSupportedException>(() =>
            Assert.IsAssignableFrom<IList<byte>>(现场.普通攻击门平面)[0] = 99);
        Assert.Throws<NotSupportedException>(() =>
            Assert.IsAssignableFrom<IList<byte>>(现场.累计评分平面)[0] = 99);
    }

    [Theory]
    [InlineData(0, true)]
    [InlineData(4, true)]
    [InlineData(1, false)]
    [InlineData(2, false)]
    [InlineData(3, false)]
    [InlineData(255, false)]
    public void 零分同分只允许原始AI分类零和四写回(byte 原始AI分类, bool 期望写回) =>
        Assert.Equal(
            期望写回,
            原版最佳写回规则.应写回(0, 0, 原始AI分类));

    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    [InlineData(4)]
    [InlineData(255)]
    public void 候选一分高于当前零分时所有分类都写回(byte 原始AI分类) =>
        Assert.True(原版最佳写回规则.应写回(0, 1, 原始AI分类));

    [Fact]
    public void 导航核只写当前仍为零的格子()
    {
        var 工作区 = new 原版敌方评分工作区(
            3,
            1,
            [byte.MaxValue, 7, 9],
            [0, 50, 3],
            null);

        工作区.向零分格写入导航(坐标 => checked((byte)(20 - 坐标.X)));

        Assert.Equal([20, 50, 3], 工作区.快照().累计评分平面);
    }

    [Fact]
    public void 工作区的分数会跨多次评分保留()
    {
        var 工作区 = new 原版敌方评分工作区(
            2,
            1,
            [1, byte.MaxValue],
            [0, 50],
            null);

        工作区.写入累计分(new 坐标(0, 0), 17);
        工作区.写入累计分(new 坐标(0, 0), 39);

        Assert.Equal(39, 工作区.读取累计分(new 坐标(0, 0)));
        Assert.Equal(50, 工作区.读取累计分(new 坐标(1, 0)));
    }
}
