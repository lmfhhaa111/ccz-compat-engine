using 引擎.数据.模组包;

namespace 引擎.数据.当前版本;

public sealed record 新金庸DATA(
    string 文件SHA256,
    IReadOnlyList<新金庸DATA分区> 分区);

public sealed record 新金庸DATA分区(
    int 零基分区号,
    string 职责,
    int? 每条字节数,
    int? 记录数,
    原始来源 来源,
    byte[] 解码数据);
