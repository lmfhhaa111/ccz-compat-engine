using 引擎.导入.导入诊断;
using 引擎.数据.当前版本;
using 引擎.数据.导入诊断;
using 引擎.数据.原始格式;
using 引擎.数据.模组包;

namespace 引擎.导入.当前版本;

public static class 新金庸DATA导入器
{
    public const string 当前文件SHA256 = "627f0388abc84ab6c6e03600ca4f70b87b1e7ffec0c15ad4864c48abac07e989";
    public const string 当前适配器版本 = "新金庸当前DATA/1";

    private static readonly DATA分区规格[] 分区规格 =
    [
        new(0, "人物基础表", 396, 32768, 32, 1024, "1a6b4ee5a6d6524357b26da94d0ac89ac230154dbc383e747104aefbe0135637"),
        new(1, "基础物品表", 33164, 2600, 25, 104, "3fcca4da4d5312fe1f395ac59dba7218580c8c738469463e17b8a71adc33fb6b"),
        new(2, "商店表", 35764, 4608, 36, 128, "35707f416ae29d2ba824db822af160688369fae9f8b1043ce38cec8fa9886c65"),
        new(3, "职业详细表", 40372, 2800, 35, 80, "390282091faf91e62d7fc81369599d056ad87c1372e454a17dad47bf6cfd84a3"),
        new(4, "职业地形表", 43172, 2400, 60, 40, "14a352edc5bdafc4fe4f9b0e4b04506566b739314f975e6c088eb49884bb83ed"),
        new(5, "招式表", 45572, 7178, 97, 74, "650a05f6aa46a586a5ff712ff438c1cf21f86d0bf8260b391053fbe69e147096"),
        new(6, "当前读取链未找到消费者", 52750, 3746, null, null, "5eaea1194b2dc2834375523158905ee68a582ef601f6c0cf7b3e63ca3f0584ee"),
        new(7, "当前读取链未找到消费者", 56496, 1768, null, null, "fc096e3ead4711e60c475d6b704fff96145f413a66af70c33d5de87d4df36390"),
        new(8, "当前读取链未找到消费者", 58264, 1156, null, null, "7c6f45d733b07d6278b017fa7138fcac0b791f7df9830f8c076fcd5f1f1572ca"),
        new(9, "当前读取链未找到消费者", 59420, 1218, null, null, "d4380ddd8042d7684c67993d2c4147ada9318630214c0dcdd2370ddba56ee77f"),
    ];

    public static 导入结果<新金庸DATA> 尝试导入(LS封包 封包)
    {
        ArgumentNullException.ThrowIfNull(封包);
        var 问题 = new List<导入问题>();
        if (封包.文件头 != "Ls12")
        {
            问题.Add(
                导入问题工厂.已知记录长度不符(
                    封包.原文件相对路径,
                    0,
                    0,
                    0) with
                {
                    代码 = 导入问题代码.引用冲突,
                    阶段 = "识别DATA版本",
                    说明 = $"当前DATA适配器要求Ls12，实际是{封包.文件头}。",
                    原值 = 封包.文件头,
                    期望值 = "Ls12",
                });
        }

        if (封包.文件SHA256 != 当前文件SHA256)
        {
            问题.Add(
                new 导入问题(
                    导入问题代码.文件摘要不符,
                    导入问题级别.错误,
                    "识别DATA版本",
                    "DATA.E5不是已经核验的当前版本。",
                    new 导入位置(封包.原文件相对路径),
                    封包.文件SHA256,
                    当前文件SHA256,
                    处理建议: "为新的DATA版本建立独立适配器，禁止继续套用当前字段。"));
        }

        if (封包.条目.Count != 分区规格.Length)
        {
            问题.Add(
                导入问题工厂.已知记录长度不符(
                    封包.原文件相对路径,
                    0,
                    封包.条目.Count,
                    分区规格.Length) with
                {
                    说明 = "DATA分区数量不符合当前版本。",
                });
        }

        if (问题.Any(项 => 项.阻止正式包发布))
        {
            return new 导入结果<新金庸DATA>(null, 问题);
        }

        var 分区 = new List<新金庸DATA分区>(分区规格.Length);
        foreach (var 规格 in 分区规格)
        {
            var 条目 = 封包.条目[规格.序号];
            if (条目.数据位置 != 规格.数据位置
                || 条目.解码字节数 != 规格.字节数
                || 条目.解码字节SHA256 != 规格.SHA256)
            {
                问题.Add(
                    导入问题工厂.已知记录长度不符(
                        封包.原文件相对路径,
                        规格.序号,
                        条目.解码字节数,
                        规格.字节数) with
                    {
                        说明 = $"DATA第{规格.序号}分区的位置、长度或摘要不符合当前版本。",
                        原值 = $"位置={条目.数据位置}, 长度={条目.解码字节数}, SHA256={条目.解码字节SHA256}",
                        期望值 = $"位置={规格.数据位置}, 长度={规格.字节数}, SHA256={规格.SHA256}",
                    });
                continue;
            }

            var 未知字段 = 规格.每条字节数 is null
                ? new[]
                {
                    new 未知字段片段(
                        "当前读取链未找到消费者的完整分区",
                        0,
                        规格.字节数,
                        规格.SHA256,
                        $"原始保留/DATA/分区{规格.序号:D2}.bin"),
                }
                : [];
            var 来源 = new 原始来源(
                封包.原文件相对路径,
                "LS条目",
                当前适配器版本,
                规格.序号,
                条目.数据位置,
                条目.存储字节数,
                条目.解码字节数,
                条目.存储字节SHA256,
                条目.解码字节SHA256,
                new 原始编号("DATA分区号", 规格.序号),
                未知字段);

            分区.Add(
                new 新金庸DATA分区(
                    规格.序号,
                    规格.职责,
                    规格.每条字节数,
                    规格.记录数,
                    来源,
                    条目.解码数据));
        }

        return 问题.Any(项 => 项.阻止正式包发布)
            ? new 导入结果<新金庸DATA>(null, 问题)
            : new 导入结果<新金庸DATA>(new 新金庸DATA(封包.文件SHA256, 分区), 问题);
    }

    private sealed record DATA分区规格(
        int 序号,
        string 职责,
        int 数据位置,
        int 字节数,
        int? 每条字节数,
        int? 记录数,
        string SHA256);
}
