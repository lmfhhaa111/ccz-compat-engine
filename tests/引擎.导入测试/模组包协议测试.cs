using System.Text;
using 引擎.导入.导入诊断;
using 引擎.导入.模组包;
using 引擎.数据.导入诊断;
using 引擎.数据.模组包;

namespace 引擎.导入测试;

public sealed class 模组包协议测试
{
    private const string A摘要 = "aaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa";
    private const string B摘要 = "bbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbb";

    [Fact]
    public void 格式二拒绝按格式一清单静默读取()
    {
        var 清单 = 创建清单(
            [new 原始文件清单项("DATA.E5", 61379, A摘要, "人物和规则数据")],
            DateTimeOffset.UnixEpoch);

        Assert.Equal(2, 模组包协议.当前格式版本);
        Assert.Equal(2, 清单.格式版本);
        Assert.Throws<InvalidDataException>(
            () => 模组包清单验证器.核对(清单 with { 格式版本 = 1 }));
    }

    [Fact]
    public void 相同输入顺序不同仍得到相同内容摘要()
    {
        var 文件甲 = new 原始文件清单项("DATA.E5", 61379, A摘要, "人物和规则数据");
        var 文件乙 = new 原始文件清单项("R_00.EEX", 100, B摘要, "开场剧本");

        var 清单甲 = 创建清单([文件甲, 文件乙], DateTimeOffset.UnixEpoch);
        var 清单乙 = 创建清单([文件乙, 文件甲], DateTimeOffset.UnixEpoch.AddDays(1));

        Assert.Equal(清单甲.模组内容SHA256, 清单乙.模组内容SHA256);
        Assert.Equal(["DATA.E5", "R_00.EEX"], 清单甲.原始文件.Select(项 => 项.相对路径));
    }

    [Fact]
    public void 清单写出的是无BOM中文Utf8()
    {
        var 清单 = 创建清单(
            [new 原始文件清单项("DATA.E5", 61379, A摘要, "人物和规则数据")],
            DateTimeOffset.UnixEpoch);

        var 字节 = 模组包清单写入器.写成Utf8(清单);
        var 文字 = Encoding.UTF8.GetString(字节);

        Assert.False(字节.AsSpan().StartsWith(Encoding.UTF8.Preamble));
        Assert.Contains("\"模组名称\": \"新金庸群侠传2\"", 文字, StringComparison.Ordinal);
        Assert.EndsWith("\n", 文字, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("../DATA.E5")]
    [InlineData("D:/游戏/DATA.E5")]
    [InlineData("资源\\地图.bin")]
    [InlineData("资源//地图.bin")]
    public void 不安全路径不能进入正式包(string 路径)
    {
        var 清单 = 创建清单(
            [new 原始文件清单项("DATA.E5", 61379, A摘要, "人物和规则数据")],
            DateTimeOffset.UnixEpoch);
        var 坏清单 = 清单 with
        {
            转换数据 =
            [
                new 转换数据清单项(路径, "地图", 1, 10, B摘要),
            ],
        };

        Assert.Throws<InvalidDataException>(() => 模组包清单验证器.核对(坏清单));
    }

    [Fact]
    public void 重复原始路径不能进入正式包()
    {
        var 文件 = new 原始文件清单项("DATA.E5", 61379, A摘要, "人物和规则数据");

        Assert.Throws<InvalidDataException>(
            () => 创建清单([文件, 文件], DateTimeOffset.UnixEpoch));
    }

    [Fact]
    public void 错误级别问题不能写入正式清单()
    {
        var 清单 = 创建清单(
            [new 原始文件清单项("DATA.E5", 61379, A摘要, "人物和规则数据")],
            DateTimeOffset.UnixEpoch);
        var 坏清单 = 清单 with
        {
            警告 = [导入问题工厂.原文件缺失("R_00.EEX")],
        };

        Assert.Throws<InvalidDataException>(() => 模组包清单验证器.核对(坏清单));
    }

    [Fact]
    public void 四类典型问题有不同代码和发布边界()
    {
        var 缺文件 = 导入问题工厂.原文件缺失("R_00.EEX");
        var 坏长度 = 导入问题工厂.已知记录长度不符("DATA.E5", 0, 31, 32);
        var 坏编号 = 导入问题工厂.编号越界("S_00.EEX", "人物静态编号", 1024, "0到1023");
        var 未知命令 = 导入问题工厂.未知EEX指令("R_00.EEX", 12, 0xFE);

        Assert.Equal(
            4,
            new[] { 缺文件.代码, 坏长度.代码, 坏编号.代码, 未知命令.代码 }
                .Distinct(StringComparer.Ordinal)
                .Count());
        Assert.True(缺文件.阻止正式包发布);
        Assert.True(坏长度.阻止正式包发布);
        Assert.True(坏编号.阻止正式包发布);
        Assert.False(未知命令.阻止正式包发布);
        Assert.Equal(12, 未知命令.位置.剧本命令位置);
    }

    [Fact]
    public void 未知字段片段能保留来源和原始数据引用()
    {
        var 来源 = new 原始来源(
            "DATA.E5",
            "LS条目",
            "新金庸当前版本/1",
            6,
            52750,
            3746,
            3746,
            A摘要,
            A摘要,
            new 原始编号("DATA分区号", 6),
            [
                new 未知字段片段(
                    "当前消费者未知的完整分区",
                    0,
                    3746,
                    A摘要,
                    "原始保留/DATA/分区06.bin"),
            ]);

        模组包清单验证器.核对(来源);
        var Utf8 = 模组包Json.序列化(来源);
        var 读回 = 模组包Json.反序列化<原始来源>(Utf8);

        Assert.Equal(来源 with { 未知字段 = [] }, 读回 with { 未知字段 = [] });
        Assert.True(来源.未知字段.SequenceEqual(读回.未知字段));
        Assert.Equal(6, 读回.封包零基条目号);
        Assert.Equal("DATA分区号", 读回.编号?.类型);
        Assert.Equal("原始保留/DATA/分区06.bin", 读回.未知字段.Single().包内原始数据相对路径);
    }

    [Fact]
    public void 未知字段不能越过解码数据边界()
    {
        var 来源 = new 原始来源(
            "DATA.E5",
            "LS条目",
            "新金庸当前版本/1",
            6,
            52750,
            10,
            10,
            A摘要,
            A摘要,
            null,
            [new 未知字段片段("坏片段", 8, 3, A摘要, "原始保留/DATA/坏片段.bin")]);

        Assert.Throws<InvalidDataException>(() => 模组包清单验证器.核对(来源));
    }

    [Fact]
    public void 导入报告明确区分警告和失败()
    {
        var 警告报告 = new 导入报告(
            导入报告.当前协议,
            DateTimeOffset.UnixEpoch,
            DateTimeOffset.UnixEpoch.AddSeconds(1),
            "新金庸群侠传2",
            A摘要,
            [new 导入成功项("读取文件", "DATA.E5", "数据/人物.json", 1024)],
            [导入问题工厂.未知EEX指令("R_00.EEX", 12, 0xFE)]);
        var 失败报告 = 警告报告 with
        {
            模组内容SHA256 = null,
            问题 = [导入问题工厂.原文件缺失("S_00.EEX")],
        };

        Assert.True(警告报告.成功);
        Assert.False(失败报告.成功);
        Assert.Contains("\"成功\": true", Encoding.UTF8.GetString(模组包Json.序列化(警告报告)));
        Assert.Contains("\"成功\": false", Encoding.UTF8.GetString(模组包Json.序列化(失败报告)));
    }

    private static 模组包清单 创建清单(
        IEnumerable<原始文件清单项> 文件,
        DateTimeOffset 时间) =>
        模组包清单写入器.创建并核对(
            "新金庸群侠传2",
            "新金庸当前引擎规则/1",
            "新金庸当前文件格式/1",
            "0.1.0-dev",
            时间,
            文件,
            [
                new 转换数据清单项(
                    "数据/人物.json",
                    "人物表",
                    1024,
                    100,
                    B摘要),
            ],
            []);
}
