using 引擎.数据.导入诊断;

namespace 引擎.数据.模组包;

public sealed record 模组包清单(
    string 协议,
    int 格式版本,
    string 模组名称,
    string 引擎规则版本,
    string 格式适配器版本,
    string 导入器版本,
    DateTimeOffset 导入时间,
    string 模组内容SHA256,
    IReadOnlyList<原始文件清单项> 原始文件,
    IReadOnlyList<转换数据清单项> 转换数据,
    IReadOnlyList<导入问题> 警告);

public sealed record 原始文件清单项(
    string 相对路径,
    long 字节数,
    string SHA256,
    string 职责);

public sealed record 转换数据清单项(
    string 相对路径,
    string 数据类型,
    int? 记录数,
    long 字节数,
    string SHA256);

public sealed record 原始来源(
    string 原文件相对路径,
    string 来源类型,
    string 格式适配器版本,
    int? 封包零基条目号,
    long 文件内存储偏移,
    int 存储字节数,
    int 解码字节数,
    string 存储字节SHA256,
    string 解码字节SHA256,
    原始编号? 编号,
    IReadOnlyList<未知字段片段> 未知字段);

public sealed record 原始编号(
    string 类型,
    int 值);

public sealed record 未知字段片段(
    string 名称,
    int 解码数据内偏移,
    int 字节数,
    string SHA256,
    string 包内原始数据相对路径);
