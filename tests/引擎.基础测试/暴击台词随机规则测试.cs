using 引擎.核心.状态;
using 引擎.战斗;

namespace 引擎.基础测试;

public sealed class 暴击台词随机规则测试
{
    private static readonly int[] 特殊人物号 =
    [
        0, 1, 2, 3, 6, 7, 9, 13, 15, 16, 17,
        33, 34, 36, 57, 84, 95, 108, 109, 119, 32,
    ];

    [Fact]
    public void 原版二十一项特殊人物表按命中位置取台词且零随机消费()
    {
        for (var i = 0; i < 特殊人物号.Length; i += 1)
        {
            var 随机 = 建立随机(0x12345678);

            var 相对号 = 第一阶段战斗控制器.计算原版暴击台词相对号(
                特殊人物号[i],
                99,
                随机);

            Assert.Equal(i, 相对号);
            Assert.Equal(0, 随机.导出().随机消耗序号);
        }
    }

    [Fact]
    public void 普通人物按三句一组恰好消费一次rand3()
    {
        for (uint 种子 = 0; 种子 < 256; 种子 += 1)
        {
            var 初始 = 建立随机状态(种子);
            var 预期随机 = new 兼容随机数(初始);
            var 预期 = 21 + 3 * 4 + 预期随机.小于(3);
            var 实际随机 = new 兼容随机数(初始);

            var 实际 = 第一阶段战斗控制器.计算原版暴击台词相对号(
                500,
                4,
                实际随机);

            Assert.Equal(预期, 实际);
            Assert.Equal(1, 实际随机.导出().随机消耗序号);
            Assert.Equal(预期随机.导出().全局随机状态, 实际随机.导出().全局随机状态);
        }
    }

    private static 兼容随机数 建立随机(uint 种子) =>
        new(建立随机状态(种子));

    private static 随机数状态 建立随机状态(uint 种子) =>
        new(种子, new int[200], 0, 0, 战场阵营.我军, 0, null, 0, null);
}
