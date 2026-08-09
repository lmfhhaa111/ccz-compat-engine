using System.Security.Cryptography;
using System.Globalization;
using 引擎.数据.当前版本;
using 引擎.数据.模组包;

namespace 引擎.核心.模组;

public sealed class 只读模组包
{
    private readonly IReadOnlyDictionary<string, EEX剧本> 剧本索引;

    private 只读模组包(
        string 根目录,
        模组包清单 清单,
        只读模组包身份 身份,
        DATA字段表 DATA,
        原版运行时职业兼容窗口 职业兼容窗口,
        IReadOnlyList<DATA基础物品> 物品,
        IReadOnlyDictionary<string, EEX剧本> 剧本索引)
    {
        this.根目录 = 根目录;
        this.清单 = 清单;
        this.身份 = 身份;
        this.DATA = DATA;
        this.职业兼容窗口 = 职业兼容窗口;
        this.物品 = 物品;
        this.剧本索引 = 剧本索引;
    }

    public string 根目录 { get; }
    public 模组包清单 清单 { get; }
    public 只读模组包身份 身份 { get; }
    public DATA字段表 DATA { get; }
    public 原版运行时职业兼容窗口 职业兼容窗口 { get; }
    public IReadOnlyList<DATA基础物品> 物品 { get; }
    public IReadOnlyList<string> 剧本文件 => 剧本索引.Keys
        .OrderBy(项 => 项, StringComparer.OrdinalIgnoreCase)
        .ToArray();

    public static 只读模组包 打开(string 目录)
    {
        var 根目录 = Path.GetFullPath(目录);
        if (!Directory.Exists(根目录))
        {
            throw new InvalidDataException($"MOD包目录不存在：{根目录}");
        }

        var 清单路径 = 安全路径(根目录, 模组包协议.清单文件名);
        var 清单 = 模组包Json.反序列化<模组包清单>(File.ReadAllBytes(清单路径));
        if (清单.协议 != 模组包协议.协议名称
            || 清单.格式版本 != 模组包协议.当前格式版本)
        {
            throw new InvalidDataException(
                $"不支持的MOD包协议或版本：{清单.协议}/{清单.格式版本}");
        }

        核对SHA256(清单.模组内容SHA256, "MOD内容摘要");
        var 转换索引 = 清单.转换数据.ToDictionary(
            项 => 项.相对路径,
            StringComparer.OrdinalIgnoreCase);
        var DATA = 读取Json<DATA字段表>(根目录, 转换索引, "数据/DATA字段.json");
        var 职业兼容窗口 = 读取Json<原版运行时职业兼容窗口>(
            根目录,
            转换索引,
            "数据/原版运行时职业兼容窗口.json");
        核对职业兼容窗口(职业兼容窗口, DATA, 清单.原始文件);
        var Star = 读取Json<Star扩展数据>(
            根目录,
            转换索引,
            "数据/star扩展数据.json");
        var 物品 = DATA.基础物品
            .Concat(Star.扩展物品.Select(项 => new DATA基础物品(
                项.物品号,
                项.名称,
                项.类型,
                项.装备特效号,
                项.价格字段,
                项.图标号,
                项.初始能力,
                项.特效效果值,
                项.升级成长,
                项.宝物图鉴标记,
                项.原始记录)))
            .OrderBy(项 => 项.物品号)
            .ToArray();
        if (物品.Select(项 => 项.物品号).Where((编号, 位置) => 编号 != 位置).Any())
        {
            throw new InvalidDataException("基础物品和star扩展物品合并后不是从0开始的连续物品表。");
        }
        var 剧本数据项 = 清单.转换数据
            .Where(项 => string.Equals(
                项.数据类型,
                "标准化EEX剧本",
                StringComparison.Ordinal))
            .OrderBy(项 => 项.相对路径, StringComparer.Ordinal)
            .ToArray();
        if (剧本数据项.Length == 0)
        {
            throw new InvalidDataException("MOD包没有任何标准化EEX剧本。");
        }

        var 剧本索引 = new Dictionary<string, EEX剧本>(StringComparer.OrdinalIgnoreCase);
        foreach (var 项 in 剧本数据项)
        {
            var 剧本 = 模组包Json.反序列化<EEX剧本>(读取并核对(根目录, 项));
            if (!剧本索引.TryAdd(剧本.文件, 剧本))
            {
                throw new InvalidDataException($"MOD包存在重复剧本：{剧本.文件}");
            }
        }
        var 原始清单摘要 = 计算原始文件清单摘要(清单.原始文件);
        var 身份 = new 只读模组包身份(
            清单.模组名称,
            清单.模组内容SHA256,
            原始清单摘要,
            清单.引擎规则版本,
            清单.格式适配器版本);
        return new 只读模组包(
            根目录,
            清单,
            身份,
            DATA,
            职业兼容窗口,
            物品,
            剧本索引);
    }

    public EEX剧本 取得剧本(string 文件名)
    {
        if (!剧本索引.TryGetValue(文件名, out var 剧本))
        {
            throw new KeyNotFoundException($"MOD包中没有剧本“{文件名}”。");
        }

        return 剧本;
    }

    public bool 包含剧本(string 文件名) => 剧本索引.ContainsKey(文件名);

    public (int 宽, int 高) 取得战场地图尺寸(int 地图号)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(地图号);
        var 索引 = 读取已核对Json<E5资源索引>("数据/E5资源索引.json");
        var 资源 = 索引.资源.Single(
            项 => string.Equals(项.来源文件, "Hexzmap.e5", StringComparison.OrdinalIgnoreCase)
                && 项.条目号 == 地图号);
        if (!资源.属性.TryGetValue("格宽", out var 宽文本)
            || !资源.属性.TryGetValue("格高", out var 高文本)
            || !int.TryParse(宽文本, NumberStyles.Integer, CultureInfo.InvariantCulture, out var 宽)
            || !int.TryParse(高文本, NumberStyles.Integer, CultureInfo.InvariantCulture, out var 高)
            || 宽 <= 0
            || 高 <= 0)
        {
            throw new InvalidDataException($"Hexzmap第{地图号}项缺少有效尺寸。");
        }

        return (宽, 高);
    }

    public byte[] 读取已核对资源(string 相对路径)
    {
        var 项 = 清单.转换数据.SingleOrDefault(
            当前 => string.Equals(当前.相对路径, 相对路径, StringComparison.OrdinalIgnoreCase))
            ?? throw new KeyNotFoundException($"MOD包清单中没有资源“{相对路径}”。");
        return 读取并核对(根目录, 项);
    }

    public T 读取已核对Json<T>(string 相对路径) =>
        模组包Json.反序列化<T>(读取已核对资源(相对路径));

    public string 取得已核对资源路径(string 相对路径)
    {
        _ = 读取已核对资源(相对路径);
        return 安全路径(根目录, 相对路径);
    }

    private static void 核对职业兼容窗口(
        原版运行时职业兼容窗口 窗口,
        DATA字段表 DATA,
        IReadOnlyList<原始文件清单项> 原始文件)
    {
        if (窗口.协议 != 原版运行时职业兼容窗口.当前协议
            || 窗口.适配器身份 != 原版运行时职业兼容窗口.当前适配器身份
            || 窗口.原版内存基址 != 原版运行时职业兼容窗口.当前原版内存基址
            || 窗口.职业详细偏移 != 原版运行时职业兼容窗口.当前职业详细偏移
            || 窗口.职业详细记录数 != 原版运行时职业兼容窗口.当前职业详细记录数
            || 窗口.职业详细记录字节数 != 原版运行时职业兼容窗口.当前职业详细记录字节数
            || 窗口.职业地形偏移 != 原版运行时职业兼容窗口.当前职业地形偏移
            || 窗口.职业地形记录数 != 原版运行时职业兼容窗口.当前职业地形记录数
            || 窗口.职业地形记录字节数 != 原版运行时职业兼容窗口.当前职业地形记录字节数
            || 窗口.运行招式偏移 != 原版运行时职业兼容窗口.当前运行招式偏移
            || 窗口.运行招式取用字节数 != 原版运行时职业兼容窗口.当前运行招式取用字节数
            || 窗口.窗口字节 is null
            || 窗口.窗口字节.Length != 原版运行时职业兼容窗口.当前窗口字节数)
        {
            throw new InvalidDataException("原版运行时职业兼容窗口的协议或固定布局不受支持。");
        }

        核对SHA256(窗口.DATA文件SHA256, "职业兼容窗口DATA摘要");
        核对SHA256(窗口.DATA招式分区SHA256, "职业兼容窗口招式分区摘要");
        核对SHA256(窗口.EXE文件SHA256, "职业兼容窗口EXE摘要");
        核对SHA256(窗口.窗口SHA256, "职业兼容窗口字节摘要");
        var 实际窗口摘要 = Convert.ToHexStringLower(SHA256.HashData(窗口.窗口字节));
        if (!string.Equals(实际窗口摘要, 窗口.窗口SHA256, StringComparison.Ordinal))
        {
            throw new InvalidDataException("原版运行时职业兼容窗口的内部字节摘要不一致。");
        }

        var DATA来源 = 取得唯一原始文件(原始文件, "DATA.E5");
        var EXE来源 = 取得唯一原始文件(原始文件, "Ekd5.exe");
        if (!string.Equals(DATA来源.SHA256, 窗口.DATA文件SHA256, StringComparison.OrdinalIgnoreCase)
            || !string.Equals(EXE来源.SHA256, 窗口.EXE文件SHA256, StringComparison.OrdinalIgnoreCase))
        {
            throw new InvalidDataException("职业兼容窗口的DATA或EXE身份与原始文件清单不一致。");
        }

        if (!原版运行时职业兼容窗口.是已审EXE(窗口.EXE文件SHA256.ToLowerInvariant()))
        {
            throw new InvalidDataException("职业兼容窗口引用的EXE没有已审加载语义适配器。");
        }

        var DATA招式分区SHA256 = Convert.ToHexStringLower(
            SHA256.HashData(DATA.招式.SelectMany(招式 => 招式.原始记录).ToArray()));
        if (!string.Equals(
            DATA招式分区SHA256,
            窗口.DATA招式分区SHA256,
            StringComparison.Ordinal))
        {
            throw new InvalidDataException("职业兼容窗口的招式分区摘要与DATA字段不一致。");
        }

        var 重建窗口 = 原版运行时职业兼容窗口规则.重建窗口(DATA);
        if (!重建窗口.AsSpan().SequenceEqual(窗口.窗口字节))
        {
            throw new InvalidDataException("职业兼容窗口字节不是由同包DATA按已审算法唯一重建的结果。");
        }
    }

    private static 原始文件清单项 取得唯一原始文件(
        IReadOnlyList<原始文件清单项> 原始文件,
        string 文件名)
    {
        var 匹配 = 原始文件
            .Where(文件 => string.Equals(
                文件.相对路径.Replace('\\', '/').Split('/')[^1],
                文件名,
                StringComparison.OrdinalIgnoreCase))
            .ToArray();
        return 匹配.Length == 1
            ? 匹配[0]
            : throw new InvalidDataException($"原始文件清单必须且只能包含一个{文件名}。");
    }

    private static T 读取Json<T>(
        string 根目录,
        Dictionary<string, 转换数据清单项> 索引,
        string 相对路径)
    {
        if (!索引.TryGetValue(相对路径, out var 项))
        {
            throw new InvalidDataException($"MOD包缺少必需数据：{相对路径}");
        }

        return 模组包Json.反序列化<T>(读取并核对(根目录, 项));
    }

    private static byte[] 读取并核对(string 根目录, 转换数据清单项 项)
    {
        var 路径 = 安全路径(根目录, 项.相对路径);
        if (!File.Exists(路径))
        {
            throw new InvalidDataException($"MOD包文件不存在：{项.相对路径}");
        }

        var 数据 = File.ReadAllBytes(路径);
        if (数据.LongLength != 项.字节数)
        {
            throw new InvalidDataException(
                $"MOD包文件长度不符：{项.相对路径}，实际{数据.LongLength}，清单{项.字节数}");
        }

        var 摘要 = Convert.ToHexStringLower(SHA256.HashData(数据));
        if (!string.Equals(摘要, 项.SHA256, StringComparison.Ordinal))
        {
            throw new InvalidDataException(
                $"MOD包文件摘要不符：{项.相对路径}，实际{摘要}，清单{项.SHA256}");
        }

        return 数据;
    }

    private static string 计算原始文件清单摘要(IReadOnlyList<原始文件清单项> 原始文件)
    {
        var 排序 = 原始文件
            .OrderBy(项 => 项.相对路径, StringComparer.Ordinal)
            .ToArray();
        return Convert.ToHexStringLower(SHA256.HashData(模组包Json.序列化(排序)));
    }

    private static string 安全路径(string 根目录, string 相对路径)
    {
        if (Path.IsPathRooted(相对路径)
            || 相对路径.Contains('\\', StringComparison.Ordinal)
            || 相对路径.Split('/').Any(段 => 段 is "" or "." or ".."))
        {
            throw new InvalidDataException($"MOD包清单包含不安全路径：{相对路径}");
        }

        var 根 = Path.GetFullPath(根目录);
        var 结果 = Path.GetFullPath(
            Path.Combine(根, 相对路径.Replace('/', Path.DirectorySeparatorChar)));
        if (!结果.StartsWith($"{根}{Path.DirectorySeparatorChar}", StringComparison.OrdinalIgnoreCase))
        {
            throw new InvalidDataException($"MOD包路径越过根目录：{相对路径}");
        }

        return 结果;
    }

    private static void 核对SHA256(string 值, string 字段)
    {
        if (值.Length != 64
            || 值.Any(字符 => !(字符 is >= '0' and <= '9' or >= 'a' and <= 'f')))
        {
            throw new InvalidDataException($"{字段}不是64位小写SHA256。");
        }
    }
}

public sealed record 只读模组包身份(
    string 模组名称,
    string MOD包摘要,
    string 原始文件清单摘要,
    string 兼容规则版本,
    string 格式适配器版本);
