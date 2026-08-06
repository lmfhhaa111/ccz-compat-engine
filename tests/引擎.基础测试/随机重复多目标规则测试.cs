using 引擎.核心.状态;
using 引擎.战斗;

namespace 引擎.基础测试;

public sealed class 随机重复多目标规则测试
{
    [Fact]
    public void 存活目标保留在候选表并允许连续重复选中()
    {
        var 随机 = 建立随机(0);
        var 候选 = new List<int> { 10, 11, 12 };

        var 第一次 = 第一阶段招式与物品规则.选择原版随机重复目标(
            候选,
            _ => true,
            随机);
        var 第二次 = 第一阶段招式与物品规则.选择原版随机重复目标(
            候选,
            _ => true,
            随机);

        Assert.Equal(10, 第一次);
        Assert.Equal(10, 第二次);
        Assert.Equal([10, 11, 12], 候选);
        Assert.Equal(2, 随机.导出().随机消耗序号);
    }

    [Fact]
    public void 无效目标交换末项删除并继续抽到有效目标()
    {
        var 随机 = 建立随机(0);
        var 候选 = new List<int> { 10, 11, 12 };

        var 实际 = 第一阶段招式与物品规则.选择原版随机重复目标(
            候选,
            位置 => 位置 != 10,
            随机);

        Assert.Equal(12, 实际);
        Assert.Equal([12, 11], 候选);
        Assert.Equal(2, 随机.导出().随机消耗序号);
    }

    [Fact]
    public void 只剩一个候选时仍选择但不推进共享随机状态()
    {
        var 随机 = 建立随机(0x12345678);
        var 候选 = new List<int> { 42 };

        var 第一次 = 第一阶段招式与物品规则.选择原版随机重复目标(
            候选,
            _ => true,
            随机);
        var 第二次 = 第一阶段招式与物品规则.选择原版随机重复目标(
            候选,
            _ => true,
            随机);

        Assert.Equal(42, 第一次);
        Assert.Equal(42, 第二次);
        Assert.Equal(0, 随机.导出().随机消耗序号);
        Assert.Equal(0x12345678U, 随机.导出().全局随机状态);
    }

    private static 兼容随机数 建立随机(uint 种子) =>
        new(new 随机数状态(
            种子,
            new int[200],
            0,
            0,
            战场阵营.我军,
            0,
            null,
            0,
            null));
}
