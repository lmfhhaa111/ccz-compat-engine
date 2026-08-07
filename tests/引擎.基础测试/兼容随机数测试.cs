using 引擎.核心.状态;
using 引擎.战斗;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

namespace 引擎.基础测试;

public sealed class 兼容随机数测试
{
    [Fact]
    public void 种子零的前十个原始值与原引擎一致()
    {
        var 随机 = new 兼容随机数(建立状态());
        var 结果 = Enumerable.Range(0, 10).Select(_ => 随机.下一个十五位()).ToArray();

        Assert.Equal(
            [0, 21468, 9988, 22117, 3498, 16927, 16045, 19741, 12122, 8410],
            结果);
        Assert.Equal(10, 随机.导出().随机消耗序号);
    }

    [Fact]
    public void 上界零和一都不消耗状态()
    {
        var 随机 = new 兼容随机数(建立状态() with { 全局随机状态 = 123U });

        Assert.Equal(0, 随机.小于(0));
        Assert.Equal(0, 随机.小于(1));

        Assert.Equal(123U, 随机.导出().全局随机状态);
        Assert.Equal(0, 随机.导出().随机消耗序号);
    }

    [Fact]
    public void 回合表分成双方各一百项并独立循环()
    {
        var 表 = Enumerable.Range(1, 200).Select(项 => (项 - 1) % 100 + 1).ToArray();
        var 随机 = new 兼容随机数(建立状态() with { 当前回合概率表 = 表 });

        Assert.True(随机.概率判断(1));
        var 我方后 = 随机.导出();
        Assert.Equal(1, 我方后.我方表位置);
        Assert.Equal(0, 我方后.敌方表位置);

        随机 = new 兼容随机数(我方后 with
        {
            当前使用方 = 战场阵营.敌军,
            概率来源阶段 = 1,
        });
        Assert.True(随机.概率判断(1));
        Assert.Equal(1, 随机.导出().我方表位置);
        Assert.Equal(1, 随机.导出().敌方表位置);
    }

    [Fact]
    public void 生成回合表恰好消耗两百次且保留两个读表位置()
    {
        var 随机 = new 兼容随机数(
            建立状态() with { 我方表位置 = 9, 敌方表位置 = 13 });

        随机.生成回合概率表();

        var 状态 = 随机.导出();
        Assert.Equal(200, 状态.随机消耗序号);
        Assert.Equal(9, 状态.我方表位置);
        Assert.Equal(13, 状态.敌方表位置);
        Assert.All(状态.当前回合概率表, 值 => Assert.InRange(值, 1, 100));
    }

    [Fact]
    public void 概率来源二和比较模式二都直接消耗全局随机而不动表游标()
    {
        var 来源二 = new 兼容随机数(
            建立状态() with { 全局随机状态 = 1, 我方表位置 = 9, 敌方表位置 = 13, 概率来源阶段 = 2 });
        _ = 来源二.概率判断(0, 模式: 1);
        var 来源二后 = 来源二.导出();
        Assert.Equal(1, 来源二后.随机消耗序号);
        Assert.Equal(9, 来源二后.我方表位置);
        Assert.Equal(13, 来源二后.敌方表位置);

        var 模式二 = new 兼容随机数(
            建立状态() with { 全局随机状态 = 1, 我方表位置 = 7, 敌方表位置 = 11 });
        _ = 模式二.概率判断(100, 模式: 2);
        var 模式二后 = 模式二.导出();
        Assert.Equal(1, 模式二后.随机消耗序号);
        Assert.Equal(7, 模式二后.我方表位置);
        Assert.Equal(11, 模式二后.敌方表位置);
    }

    [Fact]
    public void 表判定保留反向零概率的一百分之一边界和原版字节截断()
    {
        var 表 = Enumerable.Repeat(50, 200).ToArray();
        表[0] = 100;
        表[1] = 99;
        表[2] = 1;
        var 随机 = new 兼容随机数(建立状态() with { 当前回合概率表 = 表 });

        Assert.True(随机.概率判断(0, 模式: 1));
        Assert.False(随机.概率判断(0, 模式: 1));
        Assert.False(随机.概率判断(256));
        Assert.True(随机.概率判断(-1));
        Assert.Equal(4, 随机.导出().我方表位置);
        Assert.Equal(0, 随机.导出().随机消耗序号);
    }

    [Fact]
    public void 除模式一和二外其他模式都按普通表比较()
    {
        var 表 = Enumerable.Repeat(50, 200).ToArray();
        var 随机 = new 兼容随机数(建立状态() with { 当前回合概率表 = 表 });

        Assert.True(随机.概率判断(50, 模式: -1));
        Assert.False(随机.概率判断(49, 模式: 3));
        Assert.Equal(2, 随机.导出().我方表位置);
    }

    [Fact]
    public void G01种子零的二百项回合表与固定向量一致()
    {
        var 随机 = new 兼容随机数(建立状态());

        随机.生成回合概率表();

        var 状态 = 随机.导出();
        Assert.Equal(
            [1, 69, 89, 18, 99, 28, 46, 42, 23, 11, 62, 53, 60, 59, 88, 76, 69, 34, 13, 62],
            状态.当前回合概率表.Take(20));
        Assert.Equal(3970538840U, 状态.全局随机状态);
        var 字节 = Encoding.UTF8.GetBytes(
            JsonSerializer.Serialize(状态.当前回合概率表));
        Assert.Equal(
            "dfa79f9b2aff54beecdb557cce9102f051469e8c847fbde3b50b4a494ec969ec",
            Convert.ToHexString(SHA256.HashData(字节)).ToLowerInvariant());
    }

    [Fact]
    public void 当前版本第一回合内置概率表与原镜像一致()
    {
        var 表 = 兼容随机数.读取当前版本内置概率表();

        Assert.Equal(200, 表.Length);
        Assert.Equal([68, 22, 38, 1, 31, 54, 45, 13], 表.Take(8));
        Assert.All(表, 值 => Assert.InRange(值, 1, 100));
        Assert.Equal(
            "df89ec1909fad5baf102b13618dd664f36012579adafbfff87bab990dd0687b6",
            Convert.ToHexString(SHA256.HashData(表.Select(值 => (byte)值).ToArray())).ToLowerInvariant());
    }

    private static 随机数状态 建立状态() =>
        new(0, new int[200], 0, 0, 战场阵营.我军, 0, null, 0, null);
}
