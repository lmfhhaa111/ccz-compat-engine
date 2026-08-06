using 引擎.导入.当前版本;
using 引擎.数据.导入诊断;
using 引擎.数据.当前版本;

namespace 引擎.导入测试;

public sealed class 第一阶段总入口测试
{
    [Fact]
    [Trait("类别", "真实模组")]
    public void 全部四十三份剧本和所需外部资源能一次导入()
    {
        var 模组目录 = Environment.GetEnvironmentVariable("E5_TEST_MOD_DIR");
        if (string.IsNullOrWhiteSpace(模组目录))
        {
            return;
        }

        var 结果 = 新金庸第一阶段导入器.尝试从目录导入(模组目录);

        Assert.True(
            结果.成功,
            string.Join(Environment.NewLine, 结果.问题.Select(问题 => $"{问题.代码}: {问题.说明}")));
        var 数据 = 结果.值!;
        Assert.Equal(167, 数据.原始文件.Count);
        Assert.Equal(43, 数据.剧本.文件.Count);
        Assert.Equal(101915, 数据.剧本.命令总数);
        Assert.Equal(99, 数据.剧本.命令种类数);
        Assert.Equal(63, 数据.外部资源.音轨.Count);
        Assert.Equal(35, 数据.外部资源.第一阶段音乐.Count);
        Assert.True(数据.外部资源.第一阶段音效.Count >= 27);
        Assert.Contains(
            数据.外部资源.第一阶段音效,
            资源 => string.Equals(
                Path.GetFileName(资源.包内相对路径),
                "SE39.WAV",
                StringComparison.OrdinalIgnoreCase));
        Assert.Equal(3, 数据.外部资源.音效格式验收样本.Count);
        Assert.Equal("资源/界面/工具栏106.dib", 数据.外部资源.原版工具栏位图.包内相对路径);
        Assert.Equal(9128, 数据.外部资源.原版工具栏位图.数据.Length);
        Assert.Equal(26, 数据.警告.Count);
        Assert.All(
            数据.警告,
            问题 => Assert.Equal(导入问题代码.可选资源缺失, 问题.代码));
        Assert.Empty(数据.引用报告.未解决引用);
        Assert.Contains(数据.引用报告.引用, 项 => 项.引用类型 == "背景与地图");
        Assert.Contains(数据.引用报告.引用, 项 => 项.引用类型 == "人物");
        Assert.Contains(数据.引用报告.引用, 项 => 项.引用类型 == "背景音乐");
        Assert.Contains(数据.引用报告.引用, 项 => 项.引用类型 == "剧情音效");
        var 开场骑兵背景 = Assert.Single(
            数据.引用报告.引用,
            项 => string.Equals(项.剧本文件, "R_00.EEX", StringComparison.OrdinalIgnoreCase)
                && 项.命令全局序号 == 84);
        Assert.Equal(9, 开场骑兵背景.原始编号);
        Assert.Contains("MMAP[9]", 开场骑兵背景.解析结果, StringComparison.Ordinal);
    }

    [Fact]
    [Trait("类别", "真实模组")]
    public void 全部八十四处单挑开始都有合法双方人物和背景参数()
    {
        var 模组目录 = Environment.GetEnvironmentVariable("E5_TEST_MOD_DIR");
        if (string.IsNullOrWhiteSpace(模组目录)) return;

        var 结果 = 新金庸第一阶段导入器.尝试从目录导入(模组目录);
        Assert.True(结果.成功);
        var 单挑 = 结果.值!.剧本.文件
            .SelectMany(文件 => 文件.场景)
            .SelectMany(场景 => 场景.段)
            .SelectMany(段 => 展开命令(段.命令))
            .Where(命令 => 命令.指令号 == 0x68)
            .ToArray();

        Assert.Equal(84, 单挑.Length);
        Assert.All(单挑, 命令 =>
        {
            Assert.Equal(3, 命令.参数.Count);
            var 我方 = 命令.参数[0].数值;
            var 敌方 = 命令.参数[1].数值;
            var 背景 = 命令.参数[2].数值;
            Assert.NotNull(我方);
            Assert.NotNull(敌方);
            Assert.NotNull(背景);
            Assert.InRange(我方!.Value, 0, 1023);
            Assert.InRange(敌方!.Value, 0, 1023);
            Assert.NotEqual(我方, 敌方);
            Assert.InRange(背景!.Value, 0, 255);
        });
    }

    private static IEnumerable<EEX命令> 展开命令(IEnumerable<EEX命令> 命令)
    {
        foreach (var 当前 in 命令)
        {
            yield return 当前;
            if (当前.子块 is not null)
            {
                foreach (var 子命令 in 展开命令(当前.子块.命令))
                {
                    yield return 子命令;
                }
            }
        }
    }
}
