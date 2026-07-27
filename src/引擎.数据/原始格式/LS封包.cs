namespace 引擎.数据.原始格式;

public sealed record LS封包(
    string 原文件相对路径,
    string 文件头,
    string 文件SHA256,
    byte[] 解码字典,
    IReadOnlyList<LS条目> 条目);

public sealed record LS条目(
    int 零基条目号,
    int 索引位置,
    int 存储字节数,
    int 解码字节数,
    int 数据位置,
    string 存储字节SHA256,
    string 解码字节SHA256,
    byte[] 解码数据)
{
    public bool 已压缩 => 存储字节数 != 解码字节数;
}
