using System.Security.Cryptography;
using 引擎.导入.导入诊断;
using 引擎.数据.当前版本;
using 引擎.数据.导入诊断;
using 引擎.数据.模组包;
using 引擎.数据.原始格式;

namespace 引擎.导入.当前版本;

public static class 新金庸全部E5导入器
{
    private static readonly string[] HM文件名 =
        Enumerable.Range(0, 22).Select(编号 => $"HM{编号:D2}.E5").ToArray();

    private static readonly string[] Mcall文件名 =
        Enumerable.Range(0, 9).Select(编号 => $"Mcall{编号:D2}.e5").ToArray();

    private static readonly string[] 全部文件名 =
    [
        .. 新金庸LS文件导入器.预期文件名,
        .. HM文件名,
        .. Mcall文件名,
        .. 新金庸独立E5导入器.预期文件名,
    ];

    public static 导入结果<新金庸E5数据集> 尝试从目录导入(string 模组目录)
    {
        if (string.IsNullOrWhiteSpace(模组目录) || !Directory.Exists(模组目录))
        {
            return 失败(导入问题工厂.原文件缺失(模组目录));
        }

        var 实际E5文件名 = Directory.EnumerateFiles(模组目录, "*", SearchOption.TopDirectoryOnly)
            .Where(路径 => string.Equals(Path.GetExtension(路径), ".e5", StringComparison.OrdinalIgnoreCase))
            .Select(Path.GetFileName)
            .OrderBy(文件名 => 文件名, StringComparer.OrdinalIgnoreCase)
            .ToArray();
        var 预期文件名 = 全部文件名
            .OrderBy(文件名 => 文件名, StringComparer.OrdinalIgnoreCase)
            .ToArray();
        if (!实际E5文件名.SequenceEqual(预期文件名, StringComparer.OrdinalIgnoreCase))
        {
            return 失败(
                new 导入问题(
                    导入问题代码.不支持的文件格式,
                    导入问题级别.错误,
                    "核对当前MOD的57个E5",
                    "模组目录里的E5文件集合不符合当前《新金庸群侠传2》。",
                    new 导入位置(),
                    string.Join("、", 实际E5文件名),
                    string.Join("、", 预期文件名),
                    处理建议: "确认目录没有缺文件、多文件或错版本；其他MOD必须建立自己的适配器。"));
        }

        try
        {
            var 原始文件 = new List<原始文件清单项>(57);
            var LS封包 = new Dictionary<string, LS封包>(StringComparer.OrdinalIgnoreCase);
            foreach (var 文件名 in 新金庸LS文件导入器.预期文件名)
            {
                var 数据 = 读取文件(模组目录, 文件名, 原始文件, "LS索引封包");
                LS封包[文件名] = 取得值(新金庸LS文件导入器.尝试导入(文件名, 数据));
            }

            var DATA原始 = 取得值(新金庸DATA导入器.尝试导入(LS封包["DATA.E5"]));
            var DATA = 取得值(新金庸DATA字段导入器.尝试转换(DATA原始));

            var 图片 = new Dictionary<string, IReadOnlyList<分帧索引色资源>>(StringComparer.OrdinalIgnoreCase)
            {
                ["ITEM.E5"] = 取得值(新金庸LS图片导入器.尝试导入ITEM(LS封包["ITEM.E5"])),
                ["Face.e5"] = 取得值(新金庸LS图片导入器.尝试导入Face(LS封包["Face.e5"])),
                ["PMAPOBJ.E5"] = 取得值(新金庸LS图片导入器.尝试导入PMAPOBJ(LS封包["PMAPOBJ.E5"])),
                ["UNIT_MOV.E5"] = 取得值(新金庸LS图片导入器.尝试导入UNITMOV(LS封包["UNIT_MOV.E5"])),
                ["UNIT_ATK.E5"] = 取得值(新金庸LS图片导入器.尝试导入UNITATK(LS封包["UNIT_ATK.E5"])),
                ["UNIT_SPC.E5"] = 取得值(新金庸LS图片导入器.尝试导入UNITSPC(LS封包["UNIT_SPC.E5"])),
                ["Gate.e5"] = 取得值(新金庸LS图片导入器.尝试导入Gate(LS封包["Gate.e5"])),
                ["U_select.e5"] = 取得值(新金庸LS图片导入器.尝试导入USelect(LS封包["U_select.e5"])),
                ["Weather.e5"] = 取得值(新金庸LS图片导入器.尝试导入Weather(LS封包["Weather.e5"])),
                ["Hitarea.e5"] = 取得值(新金庸LS图片导入器.尝试导入Hitarea(LS封包["Hitarea.e5"])),
                ["Effarea.e5"] = 取得值(新金庸LS图片导入器.尝试导入Effarea(LS封包["Effarea.e5"])),
            };

            var Hexzmap = 取得值(新金庸地图与调色板导入器.尝试导入Hexzmap(LS封包["Hexzmap.e5"]));
            var 地图 = new 新金庸地图资源集(
                导入HM(模组目录, 原始文件, LS封包["Hexzmap.e5"]),
                取得值(新金庸地图与调色板导入器.尝试导入MMAP(LS封包["MMAP.E5"])),
                取得值(新金庸地图与调色板导入器.尝试导入Pmap(LS封包["Pmap.e5"])),
                Hexzmap,
                取得值(新金庸地图与调色板导入器.尝试导入Smlmap(LS封包["Smlmap.e5"], Hexzmap)),
                取得值(新金庸地图与调色板导入器.尝试导入Spalet(LS封包["Spalet.e5"])),
                取得值(新金庸地图与调色板导入器.尝试导入Pmpalet(LS封包["Pmpalet.e5"])),
                取得值(新金庸地图与调色板导入器.尝试导入LogoP(LS封包["Logo_p.e5"])),
                取得值(新金庸地图与调色板导入器.尝试导入Logo(LS封包["Logo.e5"])));

            var 动画 = new 新金庸动画资源集(
                取得值(新金庸Meff导入器.尝试转换(LS封包["Meff.e5"])),
                导入Mcall(模组目录, 原始文件));

            var 独立 = new 新金庸独立资源集(
                取得值(新金庸独立E5导入器.尝试导入IMSG(
                    "IMSG.E5",
                    读取文件(模组目录, "IMSG.E5", 原始文件, "固定200字节文字表"))),
                取得值(新金庸独立E5导入器.尝试导入Star(
                    "star.e5",
                    读取文件(模组目录, "star.e5", 原始文件, "扩展物品与战场覆盖图"))),
                取得值(新金庸独立E5导入器.尝试导入PERSON(
                    "PERSON.E5",
                    读取文件(模组目录, "PERSON.E5", 原始文件, "旧人物形象旁表"))),
                取得值(新金庸独立E5导入器.尝试导入Font(
                    "Font.e5",
                    读取文件(模组目录, "Font.e5", 原始文件, "旧字模表"))),
                取得值(新金庸独立E5导入器.尝试导入Mark(
                    "Mark.e5",
                    读取文件(模组目录, "Mark.e5", 原始文件, "界面Mark图片"))));

            if (原始文件.Count != 57)
            {
                throw new 总导入失败异常(
                    new 导入问题(
                        导入问题代码.原文件缺失,
                        导入问题级别.错误,
                        "汇总57个E5",
                        $"总入口实际读取了{原始文件.Count}个文件，不是57个。",
                        new 导入位置(),
                        原始文件.Count.ToString(System.Globalization.CultureInfo.InvariantCulture),
                        "57"));
            }

            return new 导入结果<新金庸E5数据集>(
                new 新金庸E5数据集(
                    原始文件.OrderBy(项 => 项.相对路径, StringComparer.Ordinal).ToArray(),
                    DATA,
                    new 新金庸图片资源集(图片),
                    地图,
                    动画,
                    独立),
                []);
        }
        catch (总导入失败异常 异常)
        {
            return 失败(异常.问题);
        }
        catch (IOException 异常)
        {
            return 失败(
                new 导入问题(
                    导入问题代码.原文件缺失,
                    导入问题级别.错误,
                    "读取57个E5",
                    "读取原始E5时发生文件错误。",
                    new 导入位置(),
                    异常.Message,
                    "57个文件均可完整读取",
                    处理建议: "检查文件是否被删除、占用或读取中途发生变化。"));
        }
    }

    private static List<HM战场底图> 导入HM(
        string 模组目录,
        List<原始文件清单项> 原始文件,
        LS封包 Hexzmap)
    {
        var 结果 = new List<HM战场底图>(22);
        foreach (var 文件名 in HM文件名)
        {
            var 数据 = 读取文件(模组目录, 文件名, 原始文件, "HM战场底图");
            结果.Add(取得值(新金庸HM导入器.尝试导入(文件名, 数据, Hexzmap)));
        }

        return 结果;
    }

    private static List<E5动画> 导入Mcall(
        string 模组目录,
        List<原始文件清单项> 原始文件)
    {
        var 结果 = new List<E5动画>(9);
        foreach (var 文件名 in Mcall文件名)
        {
            var 数据 = 读取文件(模组目录, 文件名, 原始文件, "Mcall大动画");
            结果.Add(取得值(新金庸Mcall导入器.尝试导入(文件名, 数据)));
        }

        return 结果;
    }

    private static byte[] 读取文件(
        string 模组目录,
        string 文件名,
        List<原始文件清单项> 原始文件,
        string 职责)
    {
        var 路径 = Path.Combine(模组目录, 文件名);
        if (!File.Exists(路径))
        {
            throw new 总导入失败异常(导入问题工厂.原文件缺失(文件名));
        }

        var 数据 = File.ReadAllBytes(路径);
        原始文件.Add(
            new 原始文件清单项(
                文件名,
                数据.LongLength,
                Convert.ToHexStringLower(SHA256.HashData(数据)),
                职责));
        return 数据;
    }

    private static T 取得值<T>(导入结果<T> 结果)
    {
        if (!结果.成功)
        {
            throw new 总导入失败异常(结果.问题[0]);
        }

        return 结果.值!;
    }

    private static 导入结果<新金庸E5数据集> 失败(导入问题 问题) =>
        new(null, [问题]);

    private sealed class 总导入失败异常(导入问题 问题) : Exception(问题.说明)
    {
        public 导入问题 问题 { get; } = 问题;
    }
}
