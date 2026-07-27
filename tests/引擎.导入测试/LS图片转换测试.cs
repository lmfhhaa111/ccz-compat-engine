using 引擎.导入.当前版本;
using 引擎.数据.当前版本;
using 引擎.数据.导入诊断;
using 引擎.数据.原始格式;

namespace 引擎.导入测试;

public sealed class LS图片转换测试
{
    [Fact]
    [Trait("类别", "真实模组")]
    public void 当前十一种LS图片全部转换成分帧资源()
    {
        var 模组目录 = Environment.GetEnvironmentVariable("E5_TEST_MOD_DIR");
        if (string.IsNullOrWhiteSpace(模组目录))
        {
            return;
        }

        var 结果 = new[]
        {
            转换(模组目录, "ITEM.E5", 新金庸LS图片导入器.尝试导入ITEM),
            转换(模组目录, "Face.e5", 新金庸LS图片导入器.尝试导入Face),
            转换(模组目录, "PMAPOBJ.E5", 新金庸LS图片导入器.尝试导入PMAPOBJ),
            转换(模组目录, "UNIT_MOV.E5", 新金庸LS图片导入器.尝试导入UNITMOV),
            转换(模组目录, "UNIT_ATK.E5", 新金庸LS图片导入器.尝试导入UNITATK),
            转换(模组目录, "UNIT_SPC.E5", 新金庸LS图片导入器.尝试导入UNITSPC),
            转换(模组目录, "Gate.e5", 新金庸LS图片导入器.尝试导入Gate),
            转换(模组目录, "U_select.e5", 新金庸LS图片导入器.尝试导入USelect),
            转换(模组目录, "Weather.e5", 新金庸LS图片导入器.尝试导入Weather),
            转换(模组目录, "Hitarea.e5", 新金庸LS图片导入器.尝试导入Hitarea),
            转换(模组目录, "Effarea.e5", 新金庸LS图片导入器.尝试导入Effarea),
        };

        Assert.All(结果, 当前 => Assert.True(
            当前.成功,
            string.Join(Environment.NewLine, 当前.问题.Select(问题 => $"{问题.代码}: {问题.说明}"))));
        Assert.Equal(129, 结果[0].值!.Count);
        Assert.Equal(415, 结果[1].值!.Count);
        Assert.Equal(10, 结果[3].值!.Count(资源 => 资源.帧数 == 5));
        Assert.Equal(141, 结果[3].值!.Count(资源 => 资源.原始尾部.Length == 2));
        Assert.Equal(5, 结果[8].值!.Count);
        Assert.All(结果.SelectMany(当前 => 当前.值!), 核对帧资源);
    }

    private static 导入结果<IReadOnlyList<分帧索引色资源>> 转换(
        string 模组目录,
        string 文件名,
        Func<LS封包, 导入结果<IReadOnlyList<分帧索引色资源>>> 转换器)
    {
        var 文件数据 = File.ReadAllBytes(Path.Combine(模组目录, 文件名));
        var 封包 = 新金庸LS文件导入器.尝试导入(文件名, 文件数据);
        Assert.True(封包.成功);
        return 转换器(封包.值!);
    }

    private static void 核对帧资源(分帧索引色资源 资源)
    {
        Assert.Equal(资源.帧数 * 资源.帧宽 * 资源.帧高, 资源.帧像素.Length);
        Assert.Equal(资源.帧宽 * 资源.帧高, 资源.取得帧(0).Length);
    }
}
