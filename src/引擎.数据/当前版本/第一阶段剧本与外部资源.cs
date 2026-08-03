using 引擎.数据.导入诊断;
using 引擎.数据.模组包;

namespace 引擎.数据.当前版本;

public sealed record 新金庸第一阶段数据集(
    新金庸E5数据集 E5,
    IReadOnlyList<原始文件清单项> 原始文件,
    第一阶段剧本集 剧本,
    第一阶段外部资源 外部资源,
    跨文件引用报告 引用报告,
    IReadOnlyList<导入问题> 警告);

public sealed record 第一阶段剧本集(
    string 协议,
    IReadOnlyList<EEX剧本> 文件,
    int 命令总数,
    int 命令种类数);

public sealed record EEX剧本(
    string 文件,
    int 格式版本,
    int 次版本,
    IReadOnlyList<EEX场景> 场景,
    int 命令总数,
    IReadOnlyList<int> 命令种类);

public sealed record EEX场景(
    int 场景号,
    long 文件内偏移,
    IReadOnlyList<EEX段> 段);

public sealed record EEX段(
    int 段号,
    long 文件内偏移,
    int 存储字节数,
    IReadOnlyList<EEX命令> 命令);

public sealed record EEX命令(
    string 剧本文件,
    int 全局序号,
    int 段内序号,
    int 指令号,
    string 名称,
    long 文件内偏移,
    int 存储字节数,
    IReadOnlyList<EEX参数> 参数,
    string? 结构,
    EEX命令块? 子块,
    int? 跳转目标全局序号,
    int? 跳转原始位移);

public sealed record EEX命令块(
    string 类型,
    long 文件内偏移,
    int 存储字节数,
    IReadOnlyList<EEX命令> 命令);

public sealed record EEX参数(
    int 序号,
    int 布局码,
    int 原始标签,
    long 文件内值偏移,
    EEX参数类型 类型,
    int? 数值,
    string? 文本,
    IReadOnlyList<int>? 数组);

public enum EEX参数类型
{
    字,
    双字,
    文本,
    变量数组,
}

public sealed record 第一阶段外部资源(
    string 协议,
    IReadOnlyList<音轨清单项> 音轨,
    IReadOnlyList<外部二进制资源> 第一阶段音乐,
    IReadOnlyList<外部二进制资源> 第一阶段音效,
    IReadOnlyList<外部二进制资源> 音效格式验收样本,
    外部二进制资源 片头视频,
    外部二进制资源 原版工具栏位图);

public sealed record 音轨清单项(
    int 音轨号,
    string 清单路径,
    bool 文件存在,
    string? 实际相对路径,
    bool 第一阶段使用);

public sealed record 外部二进制资源(
    string 来源相对路径,
    string 包内相对路径,
    string 用途,
    byte[] 数据);

public sealed record 第一阶段音频视频资源清单(
    string 协议,
    IReadOnlyList<音轨清单项> 音轨,
    IReadOnlyList<外部资源元数据> 第一阶段音乐,
    IReadOnlyList<外部资源元数据> 第一阶段音效,
    IReadOnlyList<外部资源元数据> 音效格式验收样本,
    外部资源元数据 片头视频);

public sealed record 外部资源元数据(
    string 来源相对路径,
    string 包内相对路径,
    string 用途,
    long 字节数,
    string SHA256);

public sealed record 跨文件引用报告(
    string 协议,
    int 剧本命令总数,
    int 剧本命令种类数,
    IReadOnlyList<剧本资源引用> 引用,
    IReadOnlyList<string> 未解决引用);

public sealed record 剧本资源引用(
    string 剧本文件,
    int 命令全局序号,
    long 文件内偏移,
    string 引用类型,
    int 原始编号,
    string 解析结果);
