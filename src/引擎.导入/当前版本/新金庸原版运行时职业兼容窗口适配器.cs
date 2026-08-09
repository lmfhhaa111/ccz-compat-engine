using System.Security.Cryptography;
using 引擎.数据.当前版本;
using 引擎.数据.导入诊断;
using 引擎.数据.模组包;

namespace 引擎.导入.当前版本;

public static class 新金庸原版运行时职业兼容窗口适配器
{
    public const string 适配器身份 = 原版运行时职业兼容窗口.当前适配器身份;

    public static 导入结果<原版运行时职业兼容窗口> 尝试建立(
        DATA字段表 DATA,
        IReadOnlyList<原始文件清单项> 原始文件)
    {
        ArgumentNullException.ThrowIfNull(DATA);
        ArgumentNullException.ThrowIfNull(原始文件);
        try
        {
            var DATA文件 = 取得唯一文件(原始文件, "DATA.E5");
            var EXE文件 = 取得唯一文件(原始文件, "Ekd5.exe");
            if (!原版运行时职业兼容窗口.是已审EXE(EXE文件.SHA256.ToLowerInvariant()))
            {
                throw new InvalidDataException(
                    $"Ekd5.exe摘要未登记到适配器“{适配器身份}”：{EXE文件.SHA256}");
            }

            var 窗口字节 = 原版运行时职业兼容窗口规则.重建窗口(DATA);
            var 招式原始分区 = DATA.招式.SelectMany(招式 => 招式.原始记录).ToArray();
            return new 导入结果<原版运行时职业兼容窗口>(
                new 原版运行时职业兼容窗口(
                    原版运行时职业兼容窗口.当前协议,
                    适配器身份,
                    DATA文件.SHA256,
                    Convert.ToHexStringLower(SHA256.HashData(招式原始分区)),
                    EXE文件.SHA256,
                    原版运行时职业兼容窗口.当前原版内存基址,
                    原版运行时职业兼容窗口.当前职业详细偏移,
                    原版运行时职业兼容窗口.当前职业详细记录数,
                    原版运行时职业兼容窗口.当前职业详细记录字节数,
                    原版运行时职业兼容窗口.当前职业地形偏移,
                    原版运行时职业兼容窗口.当前职业地形记录数,
                    原版运行时职业兼容窗口.当前职业地形记录字节数,
                    原版运行时职业兼容窗口.当前运行招式偏移,
                    原版运行时职业兼容窗口.当前运行招式取用字节数,
                    窗口字节,
                    Convert.ToHexStringLower(SHA256.HashData(窗口字节))),
                []);
        }
        catch (InvalidDataException 异常)
        {
            return 失败(异常.Message);
        }
    }

    private static 原始文件清单项 取得唯一文件(
        IReadOnlyList<原始文件清单项> 原始文件,
        string 文件名)
    {
        var 匹配 = 原始文件
            .Where(文件 => string.Equals(
                文件.相对路径.Replace('\\', '/').Split('/')[^1],
                文件名,
                StringComparison.OrdinalIgnoreCase))
            .ToArray();
        if (匹配.Length != 1)
        {
            throw new InvalidDataException(
                $"原始文件清单必须且只能包含一个{文件名}，实际{匹配.Length}个。");
        }

        return 匹配[0];
    }

    private static 导入结果<原版运行时职业兼容窗口> 失败(string 说明) =>
        new(
            null,
            [
                new 导入问题(
                    导入问题代码.不支持的文件格式,
                    导入问题级别.错误,
                    "建立原版运行时职业兼容窗口",
                    说明,
                    new 导入位置(),
                    处理建议: "只接受已证明具有相同DATA加载语义的EXE与74×97招式数据；未知版本先建立独立适配器证据。"),
            ]);
}
