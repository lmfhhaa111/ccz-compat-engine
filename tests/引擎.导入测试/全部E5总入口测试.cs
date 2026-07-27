using 引擎.导入.当前版本;

namespace 引擎.导入测试;

public sealed class 全部E5总入口测试
{
    [Fact]
    [Trait("类别", "真实模组")]
    public void 当前五十七个E5一次导入全部成功()
    {
        var 模组目录 = Environment.GetEnvironmentVariable("E5_TEST_MOD_DIR");
        if (string.IsNullOrWhiteSpace(模组目录))
        {
            return;
        }

        var 结果 = 新金庸全部E5导入器.尝试从目录导入(模组目录);

        Assert.True(
            结果.成功,
            string.Join(Environment.NewLine, 结果.问题.Select(问题 => $"{问题.代码}: {问题.说明}")));
        var 数据 = 结果.值!;
        Assert.Equal(57, 数据.原始文件.Count);
        Assert.Equal(11, 数据.图片.LS图片.Count);
        Assert.Equal(22, 数据.地图.HM.Count);
        Assert.Equal(60, 数据.动画.Meff.Count);
        Assert.Equal(9, 数据.动画.Mcall.Count);
        Assert.Equal(1946, 数据.独立.IMSG.记录.Count);
        Assert.Equal(74, 数据.DATA.招式.Count);
    }
}
