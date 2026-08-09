using System.Security.Cryptography;
using 引擎.导入.当前版本;
using 引擎.数据.当前版本;
using 引擎.数据.模组包;

namespace 引擎.导入测试;

public sealed class 原版运行时职业兼容窗口测试
{
    private const string 当前EXESHA256 =
        "fe92ec20fa0e835dfc166da9075adc2bea6cebbd69a8c4b874a540ad6d160144";
    private const string 第二已审EXESHA256 =
        "2190b2f5a89ec231c1e55a5a1c11c4413587b6ced1e9e0e954502d5d10d502f1";

    [Fact]
    public void 招式原始记录按原版运行布局重排并强制名称终止字节为零()
    {
        var 原始 = Enumerable.Range(0, 97).Select(值 => (byte)值).ToArray();
        原始[10] = 0xee;
        var DATA = 建立DATA(74, _ => 原始);

        var 结果 = 新金庸原版运行时职业兼容窗口适配器.尝试建立(
            DATA,
            建立来源文件(当前EXESHA256));

        Assert.True(结果.成功, 说明问题(结果.问题));
        var 运行记录 = 结果.值!.窗口字节.AsSpan(5200, 97);
        Assert.Equal(原始.AsSpan(0, 10).ToArray(), 运行记录[..10].ToArray());
        Assert.Equal(0, 运行记录[10]);
        Assert.Equal(原始[12], 运行记录[11]);
        Assert.Equal(原始[13], 运行记录[12]);
        Assert.Equal(原始[14], 运行记录[13]);
        Assert.Equal(原始[15], 运行记录[14]);
        Assert.Equal(原始[11], 运行记录[15]);
        Assert.Equal(原始[16], 运行记录[16]);
        Assert.Equal(原始.AsSpan(17).ToArray(), 运行记录[17..].ToArray());
    }

    [Fact]
    [Trait("类别", "真实模组")]
    public void 当前DATA能重建完整招式表和职业兼容窗口()
    {
        var 模组目录 = Environment.GetEnvironmentVariable("E5_TEST_MOD_DIR");
        if (string.IsNullOrWhiteSpace(模组目录))
        {
            return;
        }

        var 导入 = 新金庸全部E5导入器.尝试从目录导入(模组目录);
        Assert.True(导入.成功, 说明问题(导入.问题));
        var DATA = 导入.值!.DATA;
        var 完整招式表 = 原版运行时职业兼容窗口规则.重建完整运行招式表(DATA.招式);
        Assert.Equal(7178, 完整招式表.Length);
        Assert.Equal(
            "6e9301c7552cae4c6bec6369bdeaf487bd0a0045ac6b7c30f24b401ebab5e1ab",
            Convert.ToHexStringLower(SHA256.HashData(完整招式表)));
        Assert.Equal(
            "2f2a51689c5a3416bbb476a3efe8318c61bcb161449d9548565dea92afb323d7",
            Convert.ToHexStringLower(SHA256.HashData(完整招式表.AsSpan(0, 3760))));
        var 朴素原始前缀 = DATA.招式.SelectMany(招式 => 招式.原始记录).Take(3760).ToArray();
        var 差异分类 = Enumerable.Range(0, 3760)
            .Where(偏移 => 朴素原始前缀[偏移] != 完整招式表[偏移])
            .GroupBy(偏移 => 偏移 % 97)
            .ToDictionary(组 => 组.Key, 组 => 组.Count());
        Assert.Equal(186, 差异分类.Values.Sum());
        Assert.Equal([11, 12, 13, 14, 15], 差异分类.Keys.Order().ToArray());
        Assert.Equal(34, 差异分类[11]);
        Assert.Equal(39, 差异分类[12]);
        Assert.Equal(36, 差异分类[13]);
        Assert.Equal(39, 差异分类[14]);
        Assert.Equal(38, 差异分类[15]);

        var EXE路径 = Path.Combine(模组目录, "Ekd5.exe");
        var EXE字节 = File.ReadAllBytes(EXE路径);
        var 来源文件 = 导入.值.原始文件
            .Append(new 原始文件清单项(
                "Ekd5.exe",
                EXE字节.LongLength,
                Convert.ToHexStringLower(SHA256.HashData(EXE字节)),
                "原版程序加载语义身份"))
            .ToArray();
        var 窗口 = 新金庸原版运行时职业兼容窗口适配器.尝试建立(DATA, 来源文件);

        Assert.True(窗口.成功, 说明问题(窗口.问题));
        Assert.Equal(8960, 窗口.值!.窗口字节.Length);
        Assert.Equal(
            "c5e7642f2f277f043d0dee40d10367843a71b817424869f3509c690feef2da1f",
            窗口.值.窗口SHA256);
        Assert.Equal(
            "650a05f6aa46a586a5ff712ff438c1cf21f86d0bf8260b391053fbe69e147096",
            窗口.值.DATA招式分区SHA256);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("aaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa")]
    public void 缺少或未经审查的EXE身份不能生产窗口(string? EXESHA256)
    {
        var DATA = 建立DATA();
        var 来源文件 = EXESHA256 is null
            ? 建立来源文件(null)
            : 建立来源文件(EXESHA256);

        var 结果 = 新金庸原版运行时职业兼容窗口适配器.尝试建立(DATA, 来源文件);

        Assert.False(结果.成功);
        Assert.Contains(结果.问题, 问题 => 问题.阻止正式包发布);
    }

    [Fact]
    public void 相同加载算法的第二已审EXE可以选择同一适配器()
    {
        var 结果 = 新金庸原版运行时职业兼容窗口适配器.尝试建立(
            建立DATA(),
            建立来源文件(第二已审EXESHA256));

        Assert.True(结果.成功, 说明问题(结果.问题));
        Assert.Equal(
            新金庸原版运行时职业兼容窗口适配器.适配器身份,
            结果.值!.适配器身份);
    }

    [Fact]
    public void 一百六十条招式的新版布局不能套用七十四条适配器()
    {
        var 结果 = 新金庸原版运行时职业兼容窗口适配器.尝试建立(
            建立DATA(160),
            建立来源文件(当前EXESHA256));

        Assert.False(结果.成功);
        Assert.Contains(结果.问题, 问题 => 问题.说明.Contains("74", StringComparison.Ordinal));
    }

    private static DATA字段表 建立DATA(
        int 招式数 = 74,
        Func<int, byte[]>? 建立招式原始记录 = null)
    {
        建立招式原始记录 ??= 编号 => Enumerable.Repeat((byte)编号, 97).ToArray();
        var 职业 = Enumerable.Range(0, 80)
            .Select(编号 => new DATA职业详细(
                编号,
                0,
                0,
                new byte[5],
                0,
                0,
                new byte[16],
                Enumerable.Repeat((byte)编号, 35).ToArray()))
            .ToArray();
        var 地形 = Enumerable.Range(0, 40)
            .Select(编号 => new DATA职业地形(
                编号,
                new byte[30],
                new byte[30],
                Enumerable.Repeat((byte)(编号 + 80), 60).ToArray()))
            .ToArray();
        var 招式 = Enumerable.Range(0, 招式数)
            .Select(编号 => new DATA招式(
                编号,
                $"招式{编号}",
                0,
                0,
                0,
                0,
                0,
                0,
                new byte[80],
                建立招式原始记录(编号).ToArray()))
            .ToArray();
        return new DATA字段表([], [], [], 职业, 地形, 招式, []);
    }

    private static List<原始文件清单项> 建立来源文件(string? EXESHA256)
    {
        var 文件 = new List<原始文件清单项>
        {
            new(
                "DATA.E5",
                0,
                "627f0388abc84ab6c6e03600ca4f70b87b1e7ffec0c15ad4864c48abac07e989",
                "人物和规则数据"),
        };
        if (EXESHA256 is not null)
        {
            文件.Add(new 原始文件清单项("Ekd5.exe", 0, EXESHA256, "原版程序加载语义身份"));
        }

        return 文件;
    }

    private static string 说明问题(IEnumerable<引擎.数据.导入诊断.导入问题> 问题) =>
        string.Join(Environment.NewLine, 问题.Select(项 => $"{项.代码}: {项.说明}"));
}
