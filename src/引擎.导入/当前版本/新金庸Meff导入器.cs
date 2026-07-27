using 引擎.导入.原始格式;
using 引擎.数据.导入诊断;
using 引擎.数据.原始格式;

namespace 引擎.导入.当前版本;

public static class 新金庸Meff导入器
{
    public static 导入结果<IReadOnlyList<E5动画>> 尝试转换(LS封包 封包)
    {
        ArgumentNullException.ThrowIfNull(封包);
        if (!string.Equals(Path.GetFileName(封包.原文件相对路径), "Meff.e5", StringComparison.OrdinalIgnoreCase)
            || 封包.条目.Count != 60)
        {
            return 失败(封包, null, "Meff转换需要当前版本的60个LS条目。");
        }

        var 动画 = new List<E5动画>(60);
        foreach (var 条目 in 封包.条目)
        {
            var 结果 = E5动画读取器.尝试读取(
                封包.原文件相对路径,
                条目.解码数据,
                条目.零基条目号);
            if (!结果.成功)
            {
                return new 导入结果<IReadOnlyList<E5动画>>(null, 结果.问题);
            }

            动画.Add(结果.值!);
        }

        return new 导入结果<IReadOnlyList<E5动画>>(动画, []);
    }

    private static 导入结果<IReadOnlyList<E5动画>> 失败(
        LS封包 封包,
        int? 条目号,
        string 说明) =>
        new(
            null,
            [
                new 导入问题(
                    导入问题代码.不支持的文件格式,
                    导入问题级别.错误,
                    "转换Meff动画",
                    说明,
                    new 导入位置(封包.原文件相对路径, 条目号),
                    处理建议: "先通过当前MOD的LS版本门，再逐条使用公共动画读取器。"),
            ]);
}
