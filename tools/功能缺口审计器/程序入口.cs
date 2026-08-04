using 引擎.对照;
using System.Text.Json;

try
{
    var 清单 = 读取参数(args, "--清单") ?? throw new ArgumentException("缺少--清单。");
    var 根目录 = 读取参数(args, "--项目根目录") ?? Directory.GetCurrentDirectory();
    var 输出 = 读取参数(args, "--输出") ?? Path.Combine(根目录, "运行报告", "功能缺口审计");
    var 结果 = 功能缺口审计器.审计(清单, 根目录);
    功能缺口审计器.写报告(结果, 输出);
    Console.WriteLine($"功能审计完成：{结果.功能.Count}项。");
    foreach (var 统计 in 结果.按状态统计)
    {
        Console.WriteLine($"{统计.Key}：{统计.Value}项");
    }
    Console.WriteLine($"报告：{Path.GetFullPath(Path.Combine(输出, "功能缺口报告.md"))}");
}
catch (Exception 异常) when (异常 is ArgumentException or IOException or InvalidDataException or JsonException)
{
    Console.Error.WriteLine($"功能审计失败：{异常.Message}");
    Environment.ExitCode = 1;
}

static string? 读取参数(string[] 参数, string 名称)
{
    for (var i = 0; i + 1 < 参数.Length; i += 1)
    {
        if (string.Equals(参数[i], 名称, StringComparison.Ordinal))
        {
            return 参数[i + 1];
        }
    }
    return null;
}
