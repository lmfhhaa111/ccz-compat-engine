using 引擎.对照;

try
{
    var 清单 = 读取必填参数(args, "--清单");
    var 输出 = 读取必填参数(args, "--输出");
    var 不因差异失败 = args.Contains("--不因差异失败", StringComparer.Ordinal);
    var 结果 = 画面对照器.执行清单(清单, 输出);
    Console.WriteLine($"画面对照完成：{结果.样本.Count}个样本。");
    foreach (var 样本 in 结果.样本)
    {
        Console.WriteLine(
            $"{样本.编号}：{(样本.通过 ? "通过" : "有差异")}，不同像素{样本.差异比例:P3}，位移({样本.新引擎水平位移},{样本.新引擎垂直位移})。");
    }

    Console.WriteLine($"报告：{Path.GetFullPath(Path.Combine(输出, "画面对照报告.md"))}");
    if (!不因差异失败 && !结果.阻断样本全部通过)
    {
        Environment.ExitCode = 2;
    }
}
catch (Exception 异常) when (异常 is ArgumentException or IOException or InvalidDataException)
{
    Console.Error.WriteLine($"画面对照失败：{异常.Message}");
    Environment.ExitCode = 1;
}

static string 读取必填参数(string[] 参数, string 名称)
{
    for (var i = 0; i + 1 < 参数.Length; i += 1)
    {
        if (string.Equals(参数[i], 名称, StringComparison.Ordinal))
        {
            return 参数[i + 1];
        }
    }

    throw new ArgumentException($"缺少必填参数：{名称}");
}
