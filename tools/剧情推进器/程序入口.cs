using System.Globalization;
using System.Text.Json;
using System.Text.Json.Serialization;
using 引擎.表现.MonoGame;
using 引擎.战斗;

namespace 剧情推进器;

internal static class 程序入口
{
    private static readonly JsonSerializerOptions 动作Json选项 = new()
    {
        PropertyNameCaseInsensitive = true,
        Converters = { new JsonStringEnumConverter() },
    };

    [STAThread]
    private static void Main(string[] args)
    {
        var 模组包 = 读取必填文本参数(args, "--模组包");
        var 输出目录 = Path.GetFullPath(
            读取文本参数(args, "--输出目录")
            ?? Path.Combine(
                Environment.CurrentDirectory,
                "运行分析",
                "剧情推进结果",
                DateTime.Now.ToString("yyyyMMdd-HHmmss", CultureInfo.InvariantCulture)));
        Directory.CreateDirectory(输出目录);

        var 停止条件 = 读取停止条件(args);
        var 报告路径 = Path.Combine(输出目录, "推进报告.json");
        var 存档目录 = Path.Combine(输出目录, "存档");
        var 战斗演出截图目录 = 停止条件.停止点 == 剧情推进停止点.完成战斗演出
            && !args.Contains("--不保存战斗截图", StringComparer.Ordinal)
            ? Path.Combine(输出目录, "战斗演出逐格画面")
            : null;
        var 指定战斗动作 = 读取指定战斗动作(args);
        var 战斗截图区域 = 读取截图区域(args, "--战斗截图区域");

        Console.WriteLine($"[剧情推进] 起点：{(读取文本参数(args, "--启动读档") ?? "新游戏")}");
        Console.WriteLine($"[剧情推进] 终点：{停止条件.说明()}");
        Console.WriteLine($"[剧情推进] 输出：{输出目录}");

        using var 游戏 = new 兼容引擎游戏(
            new 兼容引擎运行配置(
                模组包目录: 模组包,
                验收报告路径: 报告路径,
                跳过片头: true,
                验收自动完整路线: true,
                存档目录: 存档目录,
                启动读档路径: 读取文本参数(args, "--启动读档"),
                验收稳定后保存: true,
                推进停止条件: 停止条件,
                验收战斗演出截图目录: 战斗演出截图目录,
                验收战斗演出截图区域: 战斗截图区域,
                验收指定战斗动作: 指定战斗动作));
        游戏.Run();

        Console.WriteLine($"[剧情推进] 已结束。报告：{报告路径}");
        Console.WriteLine($"[剧情推进] 可继续游玩的存档目录：{存档目录}");
    }

    private static 剧情推进停止条件 读取停止条件(string[] args)
    {
        var 已给出的停止条件 = new List<剧情推进停止条件>();
        if (读取整数参数(args, "--进入战斗") is int 进入次数)
        {
            已给出的停止条件.Add(new 剧情推进停止条件(剧情推进停止点.进入战斗, 进入次数));
        }
        if (读取整数参数(args, "--完成战斗") is int 完成次数)
        {
            已给出的停止条件.Add(new 剧情推进停止条件(剧情推进停止点.完成战斗, 完成次数));
        }
        if (读取整数参数(args, "--完成战斗演出") is int 演出次数)
        {
            已给出的停止条件.Add(new 剧情推进停止条件(
                剧情推进停止点.完成战斗演出,
                演出次数));
        }
        if (读取文本参数(args, "--到达剧本") is string 剧本文件)
        {
            已给出的停止条件.Add(new 剧情推进停止条件(
                剧情推进停止点.到达剧本,
                剧本文件: 剧本文件));
        }
        if (args.Contains("--完整路线", StringComparer.Ordinal))
        {
            已给出的停止条件.Add(new 剧情推进停止条件(剧情推进停止点.完整路线));
        }

        if (已给出的停止条件.Count > 1)
        {
            throw new ArgumentException(
                "--进入战斗、--完成战斗、--完成战斗演出、--到达剧本和--完整路线只能选择一个。");
        }

        // 最常用的测试是先把新游戏送进第一场战斗，所以没有填写时采用这个终点。
        return 已给出的停止条件.SingleOrDefault()
            ?? new 剧情推进停止条件(剧情推进停止点.进入战斗, 1);
    }

    private static int? 读取整数参数(string[] args, string 名称)
    {
        var 文本 = 读取文本参数(args, 名称);
        if (文本 is null)
        {
            return null;
        }
        if (!int.TryParse(文本, out var 数值) || 数值 <= 0)
        {
            throw new ArgumentException($"{名称}必须是大于0的整数。");
        }
        return 数值;
    }

    private static 玩家战斗动作[]? 读取指定战斗动作(string[] args)
    {
        var 路径 = 读取文本参数(args, "--动作文件");
        if (路径 is null)
        {
            return null;
        }

        return JsonSerializer.Deserialize<玩家战斗动作[]>(File.ReadAllBytes(路径), 动作Json选项)
            ?? throw new InvalidDataException("动作文件没有可读取的动作数组。");
    }

    private static 验收截图区域? 读取截图区域(string[] args, string 名称)
    {
        var 文本 = 读取文本参数(args, 名称);
        if (文本 is null)
        {
            return null;
        }
        var 部分 = 文本.Split(',', StringSplitOptions.TrimEntries);
        if (部分.Length != 4
            || !int.TryParse(部分[0], out var x)
            || !int.TryParse(部分[1], out var y)
            || !int.TryParse(部分[2], out var 宽)
            || !int.TryParse(部分[3], out var 高)
            || x < 0 || y < 0 || 宽 <= 0 || 高 <= 0)
        {
            throw new ArgumentException($"{名称}必须写成非负X,非负Y,正宽,正高，例如200,170,240,140。");
        }
        return new 验收截图区域(x, y, 宽, 高);
    }

    private static string 读取必填文本参数(string[] args, string 名称) =>
        读取文本参数(args, 名称)
        ?? throw new ArgumentException($"缺少必填参数：{名称}。");

    private static string? 读取文本参数(string[] args, string 名称)
    {
        for (var i = 0; i + 1 < args.Length; i += 1)
        {
            if (args[i] == 名称)
            {
                return args[i + 1];
            }
        }
        return null;
    }
}
