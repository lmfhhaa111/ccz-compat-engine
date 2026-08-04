using System.Text;
using System.Text.Json;
using 引擎.对照;

namespace 引擎.基础测试;

public sealed class 功能缺口审计测试
{
    [Fact]
    public void 只有按钮没有执行器不能登记成已通过()
    {
        using var 目录 = new 测试目录();
        File.WriteAllText(Path.Combine(目录.路径, "按钮.cs"), "显示交换按钮", Encoding.UTF8);
        var 项 = 建立项目("已通过") with
        {
            入口证据 = [new 功能证据("按钮.cs", "显示交换按钮")],
            执行证据 = [],
            状态写回证据 = [],
            测试证据 = [],
            缺口 = [],
        };
        var 清单 = 写清单(目录.路径, 项);

        var 异常 = Assert.Throws<InvalidDataException>(() => 功能缺口审计器.审计(清单, 目录.路径));

        Assert.Contains("只有画面和按钮不能算完成", 异常.Message);
    }

    [Fact]
    public void 证据失效会阻止旧清单继续冒充真实状态()
    {
        using var 目录 = new 测试目录();
        File.WriteAllText(Path.Combine(目录.路径, "功能.cs"), "现在已经实现", Encoding.UTF8);
        var 项 = 建立项目("未实现") with
        {
            现状证据 = [new 功能证据("功能.cs", "仍然未实现")],
            缺口 = ["执行器没有写"],
        };
        var 清单 = 写清单(目录.路径, 项);

        var 异常 = Assert.Throws<InvalidDataException>(() => 功能缺口审计器.审计(清单, 目录.路径));

        Assert.Contains("证据已经失效", 异常.Message);
    }

    [Fact]
    public void 正式清单能生成按范围分开的缺口报告()
    {
        using var 目录 = new 测试目录();
        File.WriteAllText(Path.Combine(目录.路径, "功能.cs"), "入口 执行 写回 测试", Encoding.UTF8);
        var 已通过 = 建立项目("已通过") with
        {
            入口证据 = [new 功能证据("功能.cs", "入口")],
            执行证据 = [new 功能证据("功能.cs", "执行")],
            状态写回证据 = [new 功能证据("功能.cs", "写回")],
            测试证据 = [new 功能证据("功能.cs", "测试")],
            缺口 = [],
        };
        var 未实现 = 建立项目("未实现") with
        {
            编号 = "T-02",
            功能 = "交换装备",
            现状证据 = [new 功能证据("功能.cs", "入口")],
            缺口 = ["只有入口"],
        };
        var 清单 = 写清单(目录.路径, 已通过, 未实现);
        var 结果 = 功能缺口审计器.审计(清单, 目录.路径);
        var 输出 = Path.Combine(目录.路径, "报告");

        功能缺口审计器.写报告(结果, 输出);

        var 报告 = File.ReadAllText(Path.Combine(输出, "功能缺口报告.md"), Encoding.UTF8);
        Assert.Contains("当前试玩里必须先补的功能", 报告);
        Assert.Contains("T-02 交换装备（未实现）：只有入口", 报告);
    }

    [Fact]
    public void 源码新增尚未实现限制却没有登记时审计失败()
    {
        using var 目录 = new 测试目录();
        Directory.CreateDirectory(Path.Combine(目录.路径, "src"));
        File.WriteAllText(Path.Combine(目录.路径, "功能.cs"), "入口", Encoding.UTF8);
        File.WriteAllText(
            Path.Combine(目录.路径, "src", "新功能.cs"),
            "throw new Exception(\"这个功能尚未实现\");",
            Encoding.UTF8);
        var 项 = 建立项目("未实现") with
        {
            现状证据 = [new 功能证据("功能.cs", "入口")],
            缺口 = ["已经登记了别的缺口"],
        };
        var 清单 = 写清单(目录.路径, 项);

        var 异常 = Assert.Throws<InvalidDataException>(() => 功能缺口审计器.审计(清单, 目录.路径));

        Assert.Contains("不能等玩家发现", 异常.Message);
    }

    private static 功能审计项 建立项目(string 状态) => new(
        "T-01",
        "测试",
        "测试功能",
        "当前试玩",
        状态,
        ["测试里的原版依据"],
        [], [], [], [], [],
        状态 == "已通过" ? [] : ["尚未完成"]);

    private static string 写清单(string 目录, params 功能审计项[] 项)
    {
        var 路径 = Path.Combine(目录, "清单.json");
        var 清单 = new 功能审计清单(
            功能缺口审计器.清单协议,
            "测试功能审计",
            "测试说明",
            项);
        File.WriteAllText(路径, JsonSerializer.Serialize(清单), Encoding.UTF8);
        return 路径;
    }

    private sealed class 测试目录 : IDisposable
    {
        public 测试目录()
        {
            路径 = Path.Combine(Path.GetTempPath(), $"功能缺口审计-{Guid.NewGuid():N}");
            Directory.CreateDirectory(路径);
            Directory.CreateDirectory(Path.Combine(路径, "src"));
        }

        public string 路径 { get; }

        public void Dispose() => Directory.Delete(路径, true);
    }
}
