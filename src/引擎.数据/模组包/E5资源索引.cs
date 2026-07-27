namespace 引擎.数据.模组包;

public sealed record E5资源索引(
    string 协议,
    IReadOnlyList<E5资源索引项> 资源);

public sealed record E5资源索引项(
    string 来源文件,
    int? 条目号,
    string 数据类型,
    IReadOnlyDictionary<string, string> 属性,
    IReadOnlyList<E5二进制片段引用> 二进制片段);

public sealed record E5二进制片段引用(
    string 名称,
    string 相对路径,
    long 文件内偏移,
    int 字节数,
    string SHA256);
