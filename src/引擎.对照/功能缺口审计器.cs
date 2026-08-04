using System.Globalization;
using System.Text;
using System.Text.Json;

namespace 引擎.对照;

public static class 功能缺口审计器
{
    public const string 清单协议 = "曹操传兼容引擎功能缺口审计/1";
    private static readonly HashSet<string> 合法范围 = ["当前试玩", "完整新金庸", "以后扩展"];
    private static readonly HashSet<string> 合法状态 = ["已通过", "半成品", "未实现", "暂不做"];
    private static readonly JsonSerializerOptions 读取选项 = new()
    {
        PropertyNameCaseInsensitive = true,
    };
    private static readonly JsonSerializerOptions 写出选项 = new()
    {
        WriteIndented = true,
    };

    public static 功能审计结果 审计(string 清单路径, string 项目根目录)
    {
        var 根目录 = Path.GetFullPath(项目根目录);
        var 清单 = JsonSerializer.Deserialize<功能审计清单>(
            File.ReadAllText(Path.GetFullPath(清单路径), Encoding.UTF8),
            读取选项)
            ?? throw new InvalidDataException("功能清单不是有效JSON。");
        if (!string.Equals(清单.协议, 清单协议, StringComparison.Ordinal))
        {
            throw new InvalidDataException($"不支持的功能清单协议：{清单.协议}");
        }

        if (清单.功能.Length == 0)
        {
            throw new InvalidDataException("功能清单是空的。");
        }

        var 重复编号 = 清单.功能
            .GroupBy(项 => 项.编号, StringComparer.Ordinal)
            .FirstOrDefault(组 => 组.Count() > 1);
        if (重复编号 is not null)
        {
            throw new InvalidDataException($"功能编号重复：{重复编号.Key}");
        }

        foreach (var 项 in 清单.功能)
        {
            核对项目(项, 根目录);
        }
        核对源码里的限制都已登记(清单.功能, 根目录);

        return new 功能审计结果(
            清单协议,
            清单.名称,
            清单.说明,
            DateTimeOffset.Now,
            清单.功能);
    }

    public static void 写报告(功能审计结果 结果, string 输出目录)
    {
        var 目录 = Path.GetFullPath(输出目录);
        Directory.CreateDirectory(目录);
        File.WriteAllText(
            Path.Combine(目录, "功能缺口报告.json"),
            JsonSerializer.Serialize(结果, 写出选项),
            new UTF8Encoding(false));
        File.WriteAllText(
            Path.Combine(目录, "功能缺口报告.md"),
            建立大白话报告(结果),
            new UTF8Encoding(false));
    }

    private static void 核对项目(功能审计项 项, string 根目录)
    {
        if (string.IsNullOrWhiteSpace(项.编号)
            || string.IsNullOrWhiteSpace(项.分类)
            || string.IsNullOrWhiteSpace(项.功能))
        {
            throw new InvalidDataException("功能编号、分类和功能名称都不能为空。");
        }
        if (!合法范围.Contains(项.范围))
        {
            throw new InvalidDataException($"{项.编号}的范围不认识：{项.范围}");
        }
        if (!合法状态.Contains(项.状态))
        {
            throw new InvalidDataException($"{项.编号}的状态不认识：{项.状态}");
        }
        if (项.原版依据.Length == 0 || 项.原版依据.Any(string.IsNullOrWhiteSpace))
        {
            throw new InvalidDataException($"{项.编号}没有写原版依据。");
        }

        foreach (var 证据 in 项.入口证据
            .Concat(项.执行证据)
            .Concat(项.状态写回证据)
            .Concat(项.测试证据)
            .Concat(项.现状证据))
        {
            核对证据(项.编号, 证据, 根目录);
        }

        if (项.状态 == "已通过")
        {
            if (项.入口证据.Length == 0
                || 项.执行证据.Length == 0
                || 项.状态写回证据.Length == 0
                || 项.测试证据.Length == 0)
            {
                throw new InvalidDataException(
                    $"{项.编号}被写成已通过，但缺少入口、执行、状态写回或测试证据。只有画面和按钮不能算完成。");
            }
            if (项.缺口.Length != 0)
            {
                throw new InvalidDataException($"{项.编号}既写已通过又保留缺口，状态互相矛盾。");
            }
        }
        else if (项.缺口.Length == 0 || 项.缺口.Any(string.IsNullOrWhiteSpace))
        {
            throw new InvalidDataException($"{项.编号}不是已通过，必须把没做完的地方说清楚。");
        }

        if (项.状态 == "半成品"
            && 项.入口证据.Length + 项.执行证据.Length + 项.现状证据.Length == 0)
        {
            throw new InvalidDataException($"{项.编号}没有任何已实现证据，不能写成半成品，应写未实现。");
        }
    }

    private static void 核对证据(string 编号, 功能证据 证据, string 根目录)
    {
        if (string.IsNullOrWhiteSpace(证据.文件) || string.IsNullOrWhiteSpace(证据.包含))
        {
            throw new InvalidDataException($"{编号}有空的代码证据。");
        }

        var 路径 = Path.GetFullPath(Path.Combine(根目录, 证据.文件.Replace('/', Path.DirectorySeparatorChar)));
        var 根前缀 = 根目录.TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar)
            + Path.DirectorySeparatorChar;
        if (!路径.StartsWith(根前缀, StringComparison.OrdinalIgnoreCase))
        {
            throw new InvalidDataException($"{编号}的证据跑到项目目录外：{证据.文件}");
        }
        if (!File.Exists(路径))
        {
            throw new InvalidDataException($"{编号}的证据文件不存在：{证据.文件}");
        }
        if (!File.ReadAllText(路径, Encoding.UTF8).Contains(证据.包含, StringComparison.Ordinal))
        {
            throw new InvalidDataException($"{编号}的证据已经失效：{证据.文件}中找不到“{证据.包含}”。");
        }
    }

    private static void 核对源码里的限制都已登记(IReadOnlyList<功能审计项> 功能, string 根目录)
    {
        string[] 限制标记 = ["尚未实现", "尚未核对", "只核对了", "只完成了", "战斗菜单命令.未实现"];
        var 已登记 = 功能
            .SelectMany(项 => 项.现状证据)
            .Select(证据 => (
                文件: 统一相对路径(证据.文件),
                证据.包含))
            .ToArray();
        var 源码目录 = Path.Combine(根目录, "src");
        foreach (var 路径 in Directory.EnumerateFiles(源码目录, "*.cs", SearchOption.AllDirectories))
        {
            var 相对路径 = 统一相对路径(Path.GetRelativePath(根目录, 路径));
            if (string.Equals(
                    相对路径,
                    "src/引擎.对照/功能缺口审计器.cs",
                    StringComparison.OrdinalIgnoreCase))
            {
                continue;
            }
            var 行号 = 0;
            foreach (var 行 in File.ReadLines(路径, Encoding.UTF8))
            {
                行号 += 1;
                if (!限制标记.Any(标记 => 行.Contains(标记, StringComparison.Ordinal)))
                {
                    continue;
                }

                var 已覆盖 = 已登记.Any(证据 =>
                    string.Equals(证据.文件, 相对路径, StringComparison.OrdinalIgnoreCase)
                    && 行.Contains(证据.包含, StringComparison.Ordinal));
                if (!已覆盖)
                {
                    throw new InvalidDataException(
                        $"发现没有登记的功能限制：{相对路径}:{行号} “{行.Trim()}”。请先把它加入功能清单，不能等玩家发现。");
                }
            }
        }
    }

    private static string 统一相对路径(string 路径) => 路径.Replace('\\', '/');

    private static string 建立大白话报告(功能审计结果 结果)
    {
        var 文本 = new StringBuilder();
        文本.AppendLine(CultureInfo.InvariantCulture, $"# {结果.名称}");
        文本.AppendLine();
        文本.AppendLine(结果.说明);
        文本.AppendLine();
        文本.AppendLine(CultureInfo.InvariantCulture, $"生成时间：{结果.生成时间:yyyy-MM-dd HH:mm:ss zzz}");
        文本.AppendLine();
        文本.AppendLine("## 先看结论");
        文本.AppendLine();
        foreach (var 组 in 结果.功能.GroupBy(项 => 项.范围))
        {
            var 统计 = string.Join("，", 组.GroupBy(项 => 项.状态).Select(状态组 => $"{状态组.Key}{状态组.Count()}项"));
            文本.AppendLine(CultureInfo.InvariantCulture, $"- {组.Key}：{统计}。");
        }

        写缺口组(文本, 结果.功能, "当前试玩里必须先补的功能", "当前试玩");
        写缺口组(文本, 结果.功能, "完整《新金庸群侠传2》还没做完的功能", "完整新金庸");
        写缺口组(文本, 结果.功能, "已经明确推迟的功能", "以后扩展");

        文本.AppendLine("## 全部功能逐项核对");
        文本.AppendLine();
        文本.AppendLine("| 编号 | 分类 | 功能 | 范围 | 真实状态 | 没做完的地方 |");
        文本.AppendLine("| --- | --- | --- | --- | --- | --- |");
        foreach (var 项 in 结果.功能)
        {
            var 缺口 = 项.缺口.Length == 0 ? "无" : string.Join("；", 项.缺口);
            文本.AppendLine(CultureInfo.InvariantCulture, $"| {项.编号} | {项.分类} | {转义(项.功能)} | {项.范围} | {项.状态} | {转义(缺口)} |");
        }

        文本.AppendLine();
        文本.AppendLine("## 判定规矩");
        文本.AppendLine();
        文本.AppendLine("- 只有图标、按钮或窗口，没有能走到的执行代码：算未实现。");
        文本.AppendLine("- 有执行代码，但玩家入口走不到，或结果没有写回游戏状态：算未实现。");
        文本.AppendLine("- 只做了部分人物、招式、物品、关卡或分支：算半成品。");
        文本.AppendLine("- 入口、执行、状态写回和自动测试四样都存在，而且没有已知缺口：才算已通过。");
        return 文本.ToString();
    }

    private static void 写缺口组(StringBuilder 文本, IReadOnlyList<功能审计项> 全部, string 标题, string 范围)
    {
        文本.AppendLine();
        文本.AppendLine(CultureInfo.InvariantCulture, $"## {标题}");
        文本.AppendLine();
        var 项目 = 全部.Where(项 => 项.范围 == 范围 && 项.状态 != "已通过").ToArray();
        if (项目.Length == 0)
        {
            文本.AppendLine("这一组目前没有登记缺口。");
            return;
        }
        foreach (var 项 in 项目)
        {
            文本.AppendLine(CultureInfo.InvariantCulture, $"- {项.编号} {项.功能}（{项.状态}）：{string.Join("；", 项.缺口)}");
        }
    }

    private static string 转义(string 文字) => 文字.Replace("|", "\\|", StringComparison.Ordinal);
}
