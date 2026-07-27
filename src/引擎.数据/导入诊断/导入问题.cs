namespace 引擎.数据.导入诊断;

public enum 导入问题级别
{
    信息,
    警告,
    错误,
}

public sealed record 导入位置(
    string? 文件相对路径 = null,
    int? 封包零基条目号 = null,
    long? 文件内偏移 = null,
    string? 字段 = null,
    int? 剧本命令位置 = null);

public sealed record 导入问题(
    string 代码,
    导入问题级别 级别,
    string 阶段,
    string 说明,
    导入位置 位置,
    string? 原值 = null,
    string? 期望值 = null,
    IReadOnlyList<string>? 调用链 = null,
    string? 处理建议 = null)
{
    public bool 阻止正式包发布 => 级别 == 导入问题级别.错误;
}

public static class 导入问题代码
{
    public const string 原文件缺失 = "SOURCE-MISSING";
    public const string 文件摘要不符 = "SOURCE-HASH-MISMATCH";
    public const string 不支持的文件格式 = "SOURCE-FORMAT-UNSUPPORTED";
    public const string 封包目录越界 = "LS-DIRECTORY-OUT-OF-RANGE";
    public const string 解码长度不符 = "LS-DECODED-LENGTH-MISMATCH";
    public const string 已知记录长度不符 = "RECORD-LENGTH-MISMATCH";
    public const string 编号越界 = "REFERENCE-ID-OUT-OF-RANGE";
    public const string 引用冲突 = "REFERENCE-CONFLICT";
    public const string 未知EEX指令 = "EEX-UNKNOWN-COMMAND";
    public const string 可选资源缺失 = "OPTIONAL-RESOURCE-MISSING";
}

public sealed record 导入结果<T>(
    T? 值,
    IReadOnlyList<导入问题> 问题)
{
    public bool 成功 => 值 is not null && 问题.All(项 => !项.阻止正式包发布);
}

public sealed record 导入报告(
    string 协议,
    DateTimeOffset 开始时间,
    DateTimeOffset 结束时间,
    string 模组名称,
    string? 模组内容SHA256,
    IReadOnlyList<导入成功项> 成功项目,
    IReadOnlyList<导入问题> 问题)
{
    public const string 当前协议 = "曹操传兼容引擎导入报告/1";
    public bool 成功 => 问题.All(项 => !项.阻止正式包发布);
}

public sealed record 导入成功项(
    string 阶段,
    string 输入,
    string 产物,
    int? 记录数);
