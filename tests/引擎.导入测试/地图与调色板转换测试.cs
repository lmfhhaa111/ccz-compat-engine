using 引擎.导入.当前版本;
using 引擎.数据.原始格式;

namespace 引擎.导入测试;

public sealed class 地图与调色板转换测试
{
    [Fact]
    [Trait("类别", "真实模组")]
    public void 当前八种地图和调色板全部转换()
    {
        var 模组目录 = Environment.GetEnvironmentVariable("E5_TEST_MOD_DIR");
        if (string.IsNullOrWhiteSpace(模组目录))
        {
            return;
        }

        var MMAP = 新金庸地图与调色板导入器.尝试导入MMAP(读取封包(模组目录, "MMAP.E5"));
        var Pmap = 新金庸地图与调色板导入器.尝试导入Pmap(读取封包(模组目录, "Pmap.e5"));
        var Hexzmap = 新金庸地图与调色板导入器.尝试导入Hexzmap(读取封包(模组目录, "Hexzmap.e5"));
        Assert.True(Hexzmap.成功);
        var Smlmap = 新金庸地图与调色板导入器.尝试导入Smlmap(
            读取封包(模组目录, "Smlmap.e5"),
            Hexzmap.值!);
        var Spalet = 新金庸地图与调色板导入器.尝试导入Spalet(读取封包(模组目录, "Spalet.e5"));
        var Pmpalet = 新金庸地图与调色板导入器.尝试导入Pmpalet(读取封包(模组目录, "Pmpalet.e5"));
        var LogoP = 新金庸地图与调色板导入器.尝试导入LogoP(读取封包(模组目录, "Logo_p.e5"));
        var Logo = 新金庸地图与调色板导入器.尝试导入Logo(读取封包(模组目录, "Logo.e5"));

        Assert.True(MMAP.成功);
        Assert.Equal(232, MMAP.值!.Count);
        Assert.Equal(2, MMAP.值.Count(画面 => 画面.缺少尾部字节数 == 2));
        Assert.Equal(197, MMAP.值.Count(画面 => 画面.多余原始尾部.Length == 2));
        Assert.All(MMAP.值.Take(40), 画面 => Assert.Equal("逐行", 画面.原始像素排列));
        Assert.All(MMAP.值.Skip(40), 画面 => Assert.Equal("8×8方块", 画面.原始像素排列));
        Assert.Equal("逐行", MMAP.值[9].原始像素排列);
        Assert.Equal("8×8方块", MMAP.值[48].原始像素排列);
        var 原始第48项 = 读取封包(模组目录, "MMAP.E5").条目[48].解码数据;
        Assert.Equal(原始第48项[64], MMAP.值[48].已存画面字节[8]);
        Assert.Equal(原始第48项[8], MMAP.值[48].已存画面字节[640]);

        Assert.True(Pmap.成功);
        Assert.Equal(166, Pmap.值!.Count);
        Assert.All(Pmap.值, 地图 => Assert.Equal(10000, 地图.格值.Length));

        Assert.Equal(2, Hexzmap.值!.Count(地图 => !地图.可作为标准地图运行));
        Assert.True(Smlmap.成功);
        Assert.Equal(58, Smlmap.值!.Count);
        Assert.Equal(2, Smlmap.值.Count(地图 => !地图.可作为标准地图运行));

        Assert.True(Spalet.成功);
        Assert.Equal(28, Spalet.值!.Count(调色板 => 调色板.已存颜色.Count == 246));
        Assert.True(Pmpalet.成功);
        Assert.All(Pmpalet.值!, 调色板 => Assert.Equal(256, 调色板.已存颜色.Count));
        Assert.True(LogoP.成功);
        Assert.Equal([246, 256, 246, 230], LogoP.值!.Select(调色板 => 调色板.已存颜色.Count));

        Assert.True(Logo.成功);
        Assert.Equal(8, Logo.值!.Count(资源 => 资源.当前程序读取));
        Assert.Equal(10, Logo.值!.Count(资源 => !资源.当前程序读取));
    }

    private static LS封包 读取封包(string 模组目录, string 文件名)
    {
        var 结果 = 新金庸LS文件导入器.尝试导入(
            文件名,
            File.ReadAllBytes(Path.Combine(模组目录, 文件名)));
        Assert.True(结果.成功);
        return 结果.值!;
    }
}
