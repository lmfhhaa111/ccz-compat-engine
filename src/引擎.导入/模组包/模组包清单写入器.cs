using 引擎.数据.导入诊断;
using 引擎.数据.模组包;

namespace 引擎.导入.模组包;

public static class 模组包清单写入器
{
    public static 模组包清单 创建并核对(
        string 模组名称,
        string 引擎规则版本,
        string 格式适配器版本,
        string 导入器版本,
        DateTimeOffset 导入时间,
        IEnumerable<原始文件清单项> 原始文件,
        IEnumerable<转换数据清单项> 转换数据,
        IEnumerable<导入问题> 警告)
    {
        var 排序原文件 = 原始文件
            .OrderBy(项 => 项.相对路径, StringComparer.Ordinal)
            .ToArray();
        var 排序转换数据 = 转换数据
            .OrderBy(项 => 项.相对路径, StringComparer.Ordinal)
            .ToArray();
        var 排序警告 = 警告
            .OrderBy(项 => 项.代码, StringComparer.Ordinal)
            .ThenBy(项 => 项.位置.文件相对路径, StringComparer.Ordinal)
            .ThenBy(项 => 项.位置.文件内偏移)
            .ToArray();

        var 清单 = new 模组包清单(
            模组包协议.协议名称,
            模组包协议.当前格式版本,
            模组名称,
            引擎规则版本,
            格式适配器版本,
            导入器版本,
            导入时间,
            模组内容摘要计算器.计算(
                引擎规则版本,
                格式适配器版本,
                导入器版本,
                排序原文件),
            排序原文件,
            排序转换数据,
            排序警告);

        模组包清单验证器.核对(清单);
        return 清单;
    }

    public static byte[] 写成Utf8(模组包清单 清单)
    {
        模组包清单验证器.核对(清单);
        return 模组包Json.序列化(清单);
    }
}

public static class 模组包清单验证器
{
    private static readonly string[] 转换数据允许目录 =
    [
        $"{模组包协议.数据目录}/",
        $"{模组包协议.资源目录}/",
        $"{模组包协议.原始保留目录}/",
    ];

    public static void 核对(模组包清单 清单)
    {
        ArgumentNullException.ThrowIfNull(清单);
        if (清单.协议 != 模组包协议.协议名称)
        {
            throw new InvalidDataException($"不支持的MOD包协议：{清单.协议}");
        }

        if (清单.格式版本 != 模组包协议.当前格式版本)
        {
            throw new InvalidDataException($"不支持的MOD包格式版本：{清单.格式版本}");
        }

        ArgumentException.ThrowIfNullOrWhiteSpace(清单.模组名称);
        ArgumentException.ThrowIfNullOrWhiteSpace(清单.引擎规则版本);
        ArgumentException.ThrowIfNullOrWhiteSpace(清单.格式适配器版本);
        ArgumentException.ThrowIfNullOrWhiteSpace(清单.导入器版本);
        核对SHA256(清单.模组内容SHA256, nameof(清单.模组内容SHA256));
        核对原始文件(清单.原始文件);
        核对转换数据(清单.转换数据);

        ArgumentNullException.ThrowIfNull(清单.警告);
        if (清单.警告.Any(项 => 项.级别 == 导入问题级别.错误))
        {
            throw new InvalidDataException("正式MOD包清单不能包含错误级别的问题。");
        }

        var 预期摘要 = 模组内容摘要计算器.计算(
            清单.引擎规则版本,
            清单.格式适配器版本,
            清单.导入器版本,
            清单.原始文件);
        if (!string.Equals(清单.模组内容SHA256, 预期摘要, StringComparison.Ordinal))
        {
            throw new InvalidDataException("MOD内容摘要与原始文件清单不一致。");
        }
    }

    public static void 核对(原始来源 来源)
    {
        ArgumentNullException.ThrowIfNull(来源);
        核对相对路径(来源.原文件相对路径, nameof(来源.原文件相对路径));
        ArgumentException.ThrowIfNullOrWhiteSpace(来源.来源类型);
        ArgumentException.ThrowIfNullOrWhiteSpace(来源.格式适配器版本);
        if (来源.封包零基条目号 is < 0)
        {
            throw new InvalidDataException("封包零基条目号不能为负数。");
        }

        ArgumentOutOfRangeException.ThrowIfNegative(来源.文件内存储偏移);
        ArgumentOutOfRangeException.ThrowIfNegative(来源.存储字节数);
        ArgumentOutOfRangeException.ThrowIfNegative(来源.解码字节数);
        核对SHA256(来源.存储字节SHA256, nameof(来源.存储字节SHA256));
        核对SHA256(来源.解码字节SHA256, nameof(来源.解码字节SHA256));

        if (来源.编号 is not null)
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(来源.编号.类型);
        }

        ArgumentNullException.ThrowIfNull(来源.未知字段);
        foreach (var 片段 in 来源.未知字段)
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(片段.名称);
            ArgumentOutOfRangeException.ThrowIfNegative(片段.解码数据内偏移);
            ArgumentOutOfRangeException.ThrowIfNegative(片段.字节数);
            if ((long)片段.解码数据内偏移 + 片段.字节数 > 来源.解码字节数)
            {
                throw new InvalidDataException($"未知字段“{片段.名称}”越过解码数据边界。");
            }

            核对SHA256(片段.SHA256, $"{片段.名称}的SHA256");
            核对相对路径(片段.包内原始数据相对路径, nameof(片段.包内原始数据相对路径));
            if (!片段.包内原始数据相对路径.StartsWith(
                $"{模组包协议.原始保留目录}/",
                StringComparison.Ordinal))
            {
                throw new InvalidDataException(
                    $"未知字段原始片段不在{模组包协议.原始保留目录}目录：{片段.包内原始数据相对路径}");
            }
        }
    }

    private static void 核对原始文件(IReadOnlyList<原始文件清单项> 文件)
    {
        ArgumentNullException.ThrowIfNull(文件);
        var 路径 = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var 项 in 文件)
        {
            核对相对路径(项.相对路径, nameof(项.相对路径));
            if (!路径.Add(项.相对路径))
            {
                throw new InvalidDataException($"原始文件路径重复：{项.相对路径}");
            }

            ArgumentOutOfRangeException.ThrowIfNegative(项.字节数);
            核对SHA256(项.SHA256, $"{项.相对路径}的SHA256");
            ArgumentException.ThrowIfNullOrWhiteSpace(项.职责);
        }
    }

    private static void 核对转换数据(IReadOnlyList<转换数据清单项> 数据)
    {
        ArgumentNullException.ThrowIfNull(数据);
        var 路径 = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var 项 in 数据)
        {
            核对相对路径(项.相对路径, nameof(项.相对路径));
            if (!转换数据允许目录.Any(
                前缀 => 项.相对路径.StartsWith(前缀, StringComparison.Ordinal)))
            {
                throw new InvalidDataException($"转换数据不在允许目录：{项.相对路径}");
            }

            if (!路径.Add(项.相对路径))
            {
                throw new InvalidDataException($"转换数据路径重复：{项.相对路径}");
            }

            ArgumentException.ThrowIfNullOrWhiteSpace(项.数据类型);
            if (项.记录数 is < 0)
            {
                throw new InvalidDataException($"{项.相对路径}的记录数不能为负数。");
            }

            ArgumentOutOfRangeException.ThrowIfNegative(项.字节数);
            核对SHA256(项.SHA256, $"{项.相对路径}的SHA256");
        }
    }

    private static void 核对相对路径(string 路径, string 字段)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(路径);
        if (Path.IsPathRooted(路径)
            || 路径.Contains('\\', StringComparison.Ordinal)
            || 路径.Split('/').Any(段 => 段 is "" or "." or ".."))
        {
            throw new InvalidDataException($"{字段}不是安全的正斜杠相对路径：{路径}");
        }
    }

    private static void 核对SHA256(string 摘要, string 字段)
    {
        if (摘要.Length != 64
            || 摘要.Any(字符 => !(字符 is >= '0' and <= '9' or >= 'a' and <= 'f')))
        {
            throw new InvalidDataException($"{字段}不是64位小写十六进制SHA256。");
        }
    }
}
