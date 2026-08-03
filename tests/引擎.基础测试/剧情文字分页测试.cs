using 引擎.剧本;

namespace 引擎.基础测试;

public sealed class 剧情文字分页测试
{
    [Fact]
    public void 同一条命令里的多个说话人会分成多页()
    {
        const string 文字 = "&陈近南\n权儿，你自幼无父无母，为师将你\n带到在这飘渺居练武也已经十年了。\n&陈近南\n如今你已经长大成人，\n该是出去闯荡江湖的时候了。";

        var 页 = 剧情文字分页器.拆分(文字);

        Assert.Equal(2, 页.Count);
        Assert.StartsWith("&陈近南\n权儿", 页[0], StringComparison.Ordinal);
        Assert.StartsWith("&陈近南\n如今", 页[1], StringComparison.Ordinal);
        Assert.All(页, 项 => Assert.InRange(
            项.Count(字符 => 字符 == '\n') + 1,
            1,
            剧情文字分页器.每页最多行数));
    }

    [Fact]
    public void 单个说话人内容过长也会按五行分页()
    {
        var 页 = 剧情文字分页器.拆分("&甲\n一\n二\n三\n四\n五\n六");

        Assert.Equal(2, 页.Count);
        Assert.Equal("&甲\n一\n二\n三\n四", 页[0]);
        Assert.Equal("五\n六", 页[1]);
    }
}
