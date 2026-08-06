using System.Text.Json;
using 引擎.核心.状态;
using 引擎.战斗;
using 引擎.数据.当前版本;

namespace 引擎.基础测试;

public sealed class 绝技基础规则测试
{
    [Fact]
    public void 当前版本职业绝技表逐字节与原程序一致()
    {
        var 表 = 当前版本战斗常量表.职业绝技号表;

        Assert.Equal(40, 表.Count);
        Assert.Equal([10, 11, 34], 表
            .Select((值, 索引) => (值, 索引))
            .Where(项 => 项.值 == 7)
            .Select(项 => 项.索引));
        Assert.Equal([37], 表
            .Select((值, 索引) => (值, 索引))
            .Where(项 => 项.值 == 5)
            .Select(项 => 项.索引));
        Assert.All(表.Select((值, 索引) => (值, 索引))
            .Where(项 => 项.索引 is not (10 or 11 or 34 or 37)), 项 => Assert.Equal(0, 项.值));
    }

    [Fact]
    public void 非零非法职业绝技号精确消费一次rand8并只回退到一至八()
    {
        for (uint 种子 = 0; 种子 < 256; 种子 += 1)
        {
            var 初始 = 建立随机状态(种子);
            var 预期随机 = new 兼容随机数(初始);
            var 预期 = 预期随机.小于(8) + 1;
            var 实际随机 = new 兼容随机数(初始);

            var 实际 = 当前版本绝技基础规则.解析职业绝技执行号(10, 实际随机)
                ?? throw new InvalidOperationException("非零非法号不应解析为空分派。");

            Assert.Equal(预期, 实际);
            Assert.InRange(实际, 1, 8);
            Assert.Equal(预期随机.导出().全局随机状态, 实际随机.导出().全局随机状态);
            Assert.Equal(1, 实际随机.导出().随机消耗序号);
        }
    }

    [Theory]
    [InlineData(1)]
    [InlineData(5)]
    [InlineData(9)]
    public void 合法职业绝技号直接分派且不消费随机(int 原始号)
    {
        var 随机 = new 兼容随机数(建立随机状态(0x12345678));

        Assert.Equal(原始号, 当前版本绝技基础规则.解析职业绝技执行号(原始号, 随机));
        Assert.Equal(0, 随机.导出().随机消耗序号);
    }

    [Fact]
    public void 职业表值为零直接返回无绝技且不消费随机()
    {
        var 随机 = new 兼容随机数(建立随机状态(0x10203040));
        IReadOnlyList<byte> 职业表 = [0];

        Assert.Null(当前版本绝技基础规则.取得职业绝技原始号(0, 职业表));
        Assert.Null(当前版本绝技基础规则.解析职业绝技执行号(0, 随机));
        Assert.Equal(0, 随机.导出().随机消耗序号);
    }

    [Theory]
    [InlineData(120, 100, 20)]
    [InlineData(3, 5, 254)]
    [InlineData(255, 0, 255)]
    public void SP扣除按低字节回写并保留BYTE回绕(int 当前SP, byte 费用, int 预期)
    {
        Assert.Equal(预期, 当前版本绝技基础规则.扣除SP(当前SP, 费用));
    }

    [Fact]
    public void 绝技SP费用和职业表能随常量包序列化回读()
    {
        var 原值 = 当前版本战斗常量表.建立() with { 绝技SP费用 = 260 };
        var 回读 = JsonSerializer.Deserialize<当前版本战斗常量>(JsonSerializer.Serialize(原值));

        Assert.NotNull(回读);
        Assert.Equal(260, 回读.绝技SP费用);
        Assert.Equal(当前版本战斗常量表.职业绝技号表, 回读.职业绝技号表);
        Assert.Equal(4, unchecked((byte)回读.绝技SP费用));
        Assert.Equal(20, 当前版本绝技基础规则.扣除SP(24, unchecked((byte)回读.绝技SP费用)));
    }

    private static 随机数状态 建立随机状态(uint 种子) => new(
        种子,
        new int[200],
        0,
        0,
        战场阵营.我军,
        0,
        null,
        0,
        null);
}
