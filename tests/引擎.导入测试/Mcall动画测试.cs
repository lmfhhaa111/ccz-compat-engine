using 引擎.导入.当前版本;

namespace 引擎.导入测试;

public sealed class Mcall动画测试
{
    [Fact]
    [Trait("类别", "真实模组")]
    public void 当前九个Mcall完整覆盖到文件结尾()
    {
        var 模组目录 = Environment.GetEnvironmentVariable("E5_TEST_MOD_DIR");
        if (string.IsNullOrWhiteSpace(模组目录))
        {
            return;
        }

        var 已通过 = 0;
        foreach (var 文件名 in 新金庸Mcall导入器.预期文件名)
        {
            var 文件数据 = File.ReadAllBytes(Path.Combine(模组目录, 文件名));
            var 结果 = 新金庸Mcall导入器.尝试导入(文件名, 文件数据);

            Assert.True(
                结果.成功,
                string.Join(Environment.NewLine, 结果.问题.Select(问题 => $"{问题.代码}: {问题.说明}")));
            var 动画 = 结果.值!;
            Assert.Equal(动画.帧宽 * 动画.帧高, 动画.取得主画面层(0).Length);
            Assert.Equal(动画.播放记录数, 动画.播放记录.Count);
            Assert.All(动画.播放记录, 记录 => Assert.InRange(记录.主画面层号, 0, 动画.主画面层数 - 1));
            已通过 += 1;
        }

        Assert.Equal(9, 已通过);
    }
}
