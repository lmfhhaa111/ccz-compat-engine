using 引擎.导入.当前版本;

namespace 引擎.导入测试;

public sealed class 独立E5文件测试
{
    [Fact]
    [Trait("类别", "真实模组")]
    public void 当前五个独立文件逐项导入()
    {
        var 模组目录 = Environment.GetEnvironmentVariable("E5_TEST_MOD_DIR");
        if (string.IsNullOrWhiteSpace(模组目录))
        {
            return;
        }

        var IMSG = 新金庸独立E5导入器.尝试导入IMSG(
            "IMSG.E5",
            File.ReadAllBytes(Path.Combine(模组目录, "IMSG.E5")));
        Assert.True(IMSG.成功);
        Assert.Equal(1946, IMSG.值!.记录.Count);
        Assert.Equal("物品说明", IMSG.值.记录[0].分区);
        Assert.Equal("人物列传", IMSG.值.记录[1945].分区);

        var Star = 新金庸独立E5导入器.尝试导入Star(
            "star.e5",
            File.ReadAllBytes(Path.Combine(模组目录, "star.e5")));
        Assert.True(Star.成功);
        Assert.Equal(50, Star.值!.扩展物品.Count);
        Assert.Equal(104, Star.值.扩展物品[0].物品号);
        Assert.Equal(153, Star.值.扩展物品[^1].物品号);
        Assert.Equal(501, Star.值.用途未确认原始区.Length);
        Assert.Equal(48 * 48, Star.值.覆盖图甲.像素.Length);
        Assert.All(Star.值.覆盖图乙.像素, 字节 => Assert.Equal(0, 字节));

        var PERSON = 新金庸独立E5导入器.尝试导入PERSON(
            "PERSON.E5",
            File.ReadAllBytes(Path.Combine(模组目录, "PERSON.E5")));
        Assert.True(PERSON.成功);
        Assert.Equal(1024, PERSON.值!.人物旧特殊形象号.Length);
        Assert.Equal(48, PERSON.值.人物旧特殊形象号.Count(值 => 值 != 0));

        var Font = 新金庸独立E5导入器.尝试导入Font(
            "Font.e5",
            File.ReadAllBytes(Path.Combine(模组目录, "Font.e5")));
        Assert.True(Font.成功);
        Assert.Equal(50, Font.值!.字模.Count);
        Assert.All(Font.值.字模, 字模 => Assert.Equal(32, 字模.大端逐行位图.Length));

        var Mark = 新金庸独立E5导入器.尝试导入Mark(
            "Mark.e5",
            File.ReadAllBytes(Path.Combine(模组目录, "Mark.e5")));
        Assert.True(Mark.成功);
        Assert.Equal(121, Mark.值!.图片.Count);
        Assert.Equal(117280, Mark.值.图片.Sum(图片 => 图片.像素.Length));
    }
}
