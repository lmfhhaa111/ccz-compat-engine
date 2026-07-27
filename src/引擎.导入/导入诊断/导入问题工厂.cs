using 引擎.数据.导入诊断;

namespace 引擎.导入.导入诊断;

public static class 导入问题工厂
{
    public static 导入问题 原文件缺失(string 相对路径) =>
        new(
            导入问题代码.原文件缺失,
            导入问题级别.错误,
            "读取原始文件",
            $"找不到必需文件“{相对路径}”。",
            new 导入位置(文件相对路径: 相对路径),
            期望值: "文件存在并且是普通文件",
            处理建议: "补齐同一份MOD中的原文件后重新导入。");

    public static 导入问题 已知记录长度不符(
        string 相对路径,
        int 条目号,
        int 实际字节数,
        int 预期字节数) =>
        new(
            导入问题代码.已知记录长度不符,
            导入问题级别.错误,
            "解析已知记录",
            $"第{条目号}条记录长度不符合当前格式。",
            new 导入位置(相对路径, 条目号),
            实际字节数.ToString(System.Globalization.CultureInfo.InvariantCulture),
            预期字节数.ToString(System.Globalization.CultureInfo.InvariantCulture),
            处理建议: "确认文件版本；禁止补零、裁切或继续套用当前格式。");

    public static 导入问题 编号越界(
        string 相对路径,
        string 字段,
        int 实际编号,
        string 合法范围) =>
        new(
            导入问题代码.编号越界,
            导入问题级别.错误,
            "核对跨文件引用",
            $"字段“{字段}”引用了不存在的编号。",
            new 导入位置(文件相对路径: 相对路径, 字段: 字段),
            实际编号.ToString(System.Globalization.CultureInfo.InvariantCulture),
            合法范围,
            处理建议: "先核对编号类型和原始消费者，禁止自动改号。");

    public static 导入问题 未知EEX指令(
        string 相对路径,
        int 命令位置,
        int 指令号) =>
        new(
            导入问题代码.未知EEX指令,
            导入问题级别.警告,
            "导入EEX剧本",
            $"发现尚未实现的EEX指令0x{指令号:X2}，原命令会保留。",
            new 导入位置(文件相对路径: 相对路径, 剧本命令位置: 命令位置),
            $"0x{指令号:X2}",
            "当前解释器已经实现的指令",
            处理建议: "允许生成带警告的MOD包；游戏运行到该命令时必须停止并显示此位置。");

    public static 导入问题 LS目录错误(
        string 相对路径,
        long 文件内偏移,
        string 说明,
        string? 原值 = null,
        string? 期望值 = null) =>
        new(
            导入问题代码.封包目录越界,
            导入问题级别.错误,
            "读取LS封包目录",
            说明,
            new 导入位置(文件相对路径: 相对路径, 文件内偏移: 文件内偏移),
            原值,
            期望值,
            处理建议: "停止读取当前文件；核对文件版本、目录项和实际文件边界。");

    public static 导入问题 LS解码错误(
        string 相对路径,
        int 条目号,
        string 说明,
        string? 原值 = null,
        string? 期望值 = null) =>
        new(
            导入问题代码.解码长度不符,
            导入问题级别.错误,
            "解码LS条目",
            说明,
            new 导入位置(相对路径, 条目号),
            原值,
            期望值,
            处理建议: "禁止补零或裁切；保留原文件并核对压缩算法和目录声明。");
}
