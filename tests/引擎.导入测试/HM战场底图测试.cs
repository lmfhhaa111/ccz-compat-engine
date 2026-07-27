using 引擎.导入.当前版本;

namespace 引擎.导入测试;

public sealed class HM战场底图测试
{
    [Fact]
    [Trait("类别", "真实模组")]
    public void 当前二十二张HM与Hexzmap逐项一致()
    {
        var 模组目录 = Environment.GetEnvironmentVariable("E5_TEST_MOD_DIR");
        if (string.IsNullOrWhiteSpace(模组目录))
        {
            return;
        }

        var 地形文件 = File.ReadAllBytes(Path.Combine(模组目录, "Hexzmap.e5"));
        var 地形结果 = 新金庸LS文件导入器.尝试导入("Hexzmap.e5", 地形文件);
        Assert.True(地形结果.成功);

        var 已通过 = 0;
        foreach (var 文件名 in 新金庸HM导入器.预期文件名)
        {
            var HM文件 = File.ReadAllBytes(Path.Combine(模组目录, 文件名));
            var 结果 = 新金庸HM导入器.尝试导入(文件名, HM文件, 地形结果.值!);

            Assert.True(
                结果.成功,
                string.Join(Environment.NewLine, 结果.问题.Select(问题 => $"{问题.代码}: {问题.说明}")));
            Assert.Equal(结果.值!.图块数 * 48 * 48, 结果.值.图块像素.Length);
            Assert.Equal(48 * 48, 结果.值.取得图块(0, 0).Length);
            Assert.Equal([0, 0], 结果.值.原始尾部);
            已通过 += 1;
        }

        Assert.Equal(22, 已通过);
    }
}
