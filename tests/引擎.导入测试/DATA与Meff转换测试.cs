using 引擎.导入.当前版本;

namespace 引擎.导入测试;

public sealed class DATA与Meff转换测试
{
    [Fact]
    [Trait("类别", "真实模组")]
    public void 当前DATA前六区全部转成字段记录()
    {
        var 模组目录 = Environment.GetEnvironmentVariable("E5_TEST_MOD_DIR");
        if (string.IsNullOrWhiteSpace(模组目录))
        {
            return;
        }

        var DATA封包 = 新金庸LS文件导入器.尝试导入(
            "DATA.E5",
            File.ReadAllBytes(Path.Combine(模组目录, "DATA.E5")));
        Assert.True(DATA封包.成功);
        var 原始DATA = 新金庸DATA导入器.尝试导入(DATA封包.值!);
        Assert.True(原始DATA.成功);
        var 字段 = 新金庸DATA字段导入器.尝试转换(原始DATA.值!);

        Assert.True(
            字段.成功,
            string.Join(Environment.NewLine, 字段.问题.Select(问题 => $"{问题.代码}: {问题.说明}")));
        Assert.Equal(1024, 字段.值!.人物.Count);
        Assert.Equal(104, 字段.值.基础物品.Count);
        Assert.Equal(128, 字段.值.商店.Count);
        Assert.Equal(80, 字段.值.职业详细.Count);
        Assert.Equal(40, 字段.值.职业地形.Count);
        Assert.Equal(74, 字段.值.招式.Count);
        Assert.Equal(4, 字段.值.原始保留分区.Count);
        Assert.Equal(80, 字段.值.招式[0].八十职业学习等级.Length);
        Assert.False(字段.值.商店[127].当前程序启动时装入);
    }

    [Fact]
    [Trait("类别", "真实模组")]
    public void 当前Meff六十个条目全部转成动画()
    {
        var 模组目录 = Environment.GetEnvironmentVariable("E5_TEST_MOD_DIR");
        if (string.IsNullOrWhiteSpace(模组目录))
        {
            return;
        }

        var 封包 = 新金庸LS文件导入器.尝试导入(
            "Meff.e5",
            File.ReadAllBytes(Path.Combine(模组目录, "Meff.e5")));
        Assert.True(封包.成功);
        var 结果 = 新金庸Meff导入器.尝试转换(封包.值!);

        Assert.True(
            结果.成功,
            string.Join(Environment.NewLine, 结果.问题.Select(问题 => $"{问题.代码}: {问题.说明}")));
        Assert.Equal(60, 结果.值!.Count);
        Assert.All(结果.值, 动画 => Assert.Equal(动画.播放记录数, 动画.播放记录.Count));
        Assert.NotEmpty(结果.值[3].主画面像素);
        Assert.NotEmpty(结果.值[4].主画面像素);
        Assert.NotEmpty(结果.值[24].主画面像素);
    }
}
