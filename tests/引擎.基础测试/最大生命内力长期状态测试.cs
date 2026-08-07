using 引擎.核心.模组;
using 引擎.核心.状态;
using 引擎.战斗;
using 引擎.数据.模组包;

namespace 引擎.基础测试;

public sealed class 最大生命内力长期状态测试
{
    [Fact]
    [Trait("类别", "真实模组")]
    public void 最大HP的最终基值读低WORD但百分比加成读完整DWORD()
    {
        var 模组 = 打开真实模组包();
        var 单位 = 建立单位() with { 防具号 = 73, 防具等级 = 1 };
        var 规则 = new 当前版本特殊效果规则(模组);

        const long 完整DWORD = 0x0001_0001;
        var 实际 = 规则.计算最大HP(单位, 完整DWORD);

        Assert.Equal(1 + (int)(完整DWORD * 30 / 100), 实际);
    }

    [Fact]
    [Trait("类别", "真实模组")]
    public void 最大MP只读长期字段的低BYTE并按BYTE封顶()
    {
        var 模组 = 打开真实模组包();
        var 单位 = 建立单位() with { 防具号 = 78, 防具等级 = 1 };
        var 规则 = new 当前版本特殊效果规则(模组);

        Assert.Equal(1, 规则.计算最大MP(单位, 0x101));
        Assert.Equal(byte.MaxValue, 规则.计算最大MP(单位, 0xFF));
    }

    [Fact]
    [Trait("类别", "真实模组")]
    public void 人物长期HP的uint32上限可以无损保存和回读()
    {
        var 模组 = 打开真实模组包();
        var 状态 = 新游戏状态工厂.建立(模组, Guid.NewGuid(), DateTimeOffset.UnixEpoch);
        var 人物 = 状态.队伍与人物.人物.ToArray();
        人物[0] = 人物[0] with { 长期HP = uint.MaxValue, 长期MP = byte.MaxValue };
        状态 = 状态 with { 队伍与人物 = 状态.队伍与人物 with { 人物 = 人物 } };

        游戏状态核对器.核对(状态, 模组);
        var 回读 = 模组包Json.反序列化<游戏状态>(模组包Json.序列化(状态));

        Assert.Equal(uint.MaxValue, 回读.队伍与人物.人物[0].长期HP);
        Assert.Equal(byte.MaxValue, 回读.队伍与人物.人物[0].长期MP);
    }

    private static 战场单位状态 建立单位() => new(
        0, 0, 战场阵营.我军, new 坐标(0, 0), 0, true,
        1, 1, true, 0, 1, -1, -1, -1, "默认AI", null, null,
        0, 0, 0, []);

    private static 只读模组包 打开真实模组包()
    {
        var 路径 = Environment.GetEnvironmentVariable("E5_TEST_PACKAGE_DIR");
        if (string.IsNullOrWhiteSpace(路径))
        {
            throw new InvalidOperationException("未设置E5_TEST_PACKAGE_DIR，真实模组测试没有执行。");
        }
        return 只读模组包.打开(路径);
    }
}
