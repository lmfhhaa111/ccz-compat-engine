using System.Security.Cryptography;
using 引擎.数据.当前版本;
using 引擎.数据.导入诊断;
using 引擎.数据.原始格式;

namespace 引擎.导入.当前版本;

public static class 新金庸HM导入器
{
    private const int 图块边长 = 48;
    private const int 尾部字节数 = 2;

    private static readonly HM规格[] 规格表 =
    [
        new(0, 18, 24, "01414843505836bdb5c5e0c8cf72eb41004055db3b4fc74f4ebe73b9c1892103"),
        new(1, 24, 20, "ee4b813f1cc1f849004f45e1a9cc5e36d7919c6533757a22c035799f31688128"),
        new(2, 32, 24, "a696503390bfffb9dc30b433f89a0d461bb463d40eca5ae82766316a414ceef3"),
        new(3, 24, 18, "ae5bc811449398a1043d90fb2847367ca58a52b770e3108817a5fd8970747873"),
        new(4, 26, 30, "61c7f4872c07fb836d8c0a8c099bf7b8753c5bbcd2c88840b69429548c1aa8c0"),
        new(5, 35, 24, "e63e4924b04788099fb4f2257c4b95099972f85069c419cfe12b80dab8d73f4f"),
        new(6, 20, 24, "447ca0ca3426d3de2ce9f3fd70a69b6d5f4b8e04df763b597acafa23cc4d3a84"),
        new(7, 30, 34, "d62b492cee9b45b817ceb3be7f2f3800fad82fb1e9aa7ba347240149ec704ee8"),
        new(8, 30, 34, "d62b492cee9b45b817ceb3be7f2f3800fad82fb1e9aa7ba347240149ec704ee8"),
        new(9, 24, 30, "cda7166562beca16e44b88f7428e963e516d01342d4a25f4c86e8420aae59347"),
        new(10, 34, 24, "13bdb9318915d8dfa7f588abd0073aed5b15472e00a3b57aab467bc9ec6c4a83"),
        new(11, 36, 36, "8194cc3bc6bbc30873f7722e62f26d59b75a68139d1ed8157ed75af1ee231731"),
        new(12, 15, 25, "970fb6254bd9f4b23ebbfe068c539c7cf38e9d166c469c5de0dc9e22b2d0d91c"),
        new(13, 30, 30, "68e053e3da5435d1f9bc938b55890babcf62e8f6cf64ad9821506951c58b035b"),
        new(14, 30, 25, "bd9ab73eca9a1c37a4a5ba68c7bafa312b529c69b1ffe1d86fcfec276d972e32"),
        new(15, 30, 30, "575cc9e6735826496c7b2db12b70fe39b717f1475c12d6a2f631017ada1ca3c8"),
        new(16, 20, 32, "a2f23249a60c0ce81d8954bdf8d0ffae53a9a6998fb57553737dcf429a283776"),
        new(17, 22, 32, "3b0f74a5f78953ba6b318422f62fa91a717016032227427941cf743af1a4d638"),
        new(18, 36, 20, "f87bdba6f0b7b60f37db608fd266c4603462db1f2f2770112ca17b79c4c4aa10"),
        new(19, 36, 36, "6588787159c42811b3bcfa7a434e8cb3a3f150434c593203a3ab03937af8f88f"),
        new(20, 39, 15, "92781c98c6523683ddc6a7ec1058d0a70a2ef2194a9df1fefbfee6cdbf5c1917"),
        new(21, 35, 35, "c72fc15667243602b4d5486e422b1ce9301e58f7519f63594061cc45f9d5ce2f"),
    ];

    private static readonly Dictionary<string, HM规格> 按文件名 =
        规格表.ToDictionary(规格 => 规格.文件名, StringComparer.OrdinalIgnoreCase);

    public static IReadOnlyList<string> 预期文件名 { get; } =
        Array.AsReadOnly(规格表.Select(规格 => 规格.文件名).ToArray());

    public static 导入结果<HM战场底图> 尝试导入(
        string 原文件相对路径,
        ReadOnlySpan<byte> 文件数据,
        LS封包 地形封包)
    {
        ArgumentNullException.ThrowIfNull(地形封包);
        var 文件名 = Path.GetFileName(原文件相对路径);
        if (!按文件名.TryGetValue(文件名, out var 规格))
        {
            return 失败(
                原文件相对路径,
                导入问题代码.不支持的文件格式,
                $"“{文件名}”不是当前MOD的HM00至HM21战场底图。",
                文件名,
                "HM00.E5至HM21.E5");
        }

        if (地形封包.条目.Count <= 规格.地图号)
        {
            return 失败(
                原文件相对路径,
                导入问题代码.编号越界,
                $"Hexzmap没有第{规格.地图号}号地形条目。",
                地形封包.条目.Count.ToString(System.Globalization.CultureInfo.InvariantCulture),
                $"至少{规格.地图号 + 1}条");
        }

        var 地形数据 = 地形封包.条目[规格.地图号].解码数据;
        if (地形数据.Length < 2
            || 地形数据[0] % 3 != 0
            || 地形数据[1] % 3 != 0
            || 地形数据[0] / 3 != 规格.格宽
            || 地形数据[1] / 3 != 规格.格高
            || 地形数据.Length != 2 + 规格.格宽 * 规格.格高)
        {
            return 失败(
                原文件相对路径,
                导入问题代码.引用冲突,
                $"HM{规格.地图号:D2}与同编号Hexzmap的宽高或格数不一致。",
                地形数据.Length >= 2
                    ? $"尺寸头={地形数据[0]},{地形数据[1]}, 长度={地形数据.Length}"
                    : $"长度={地形数据.Length}",
                $"尺寸头={规格.格宽 * 3},{规格.格高 * 3}, 长度={2 + 规格.格宽 * 规格.格高}");
        }

        var 像素字节数 = 规格.格宽 * 规格.格高 * 图块边长 * 图块边长;
        var 期望总字节数 = 像素字节数 + 尾部字节数;
        if (文件数据.Length != 期望总字节数)
        {
            return 失败(
                原文件相对路径,
                导入问题代码.已知记录长度不符,
                $"HM{规格.地图号:D2}长度不能按地图格数切成48×48图块和2字节尾部。",
                文件数据.Length.ToString(System.Globalization.CultureInfo.InvariantCulture),
                期望总字节数.ToString(System.Globalization.CultureInfo.InvariantCulture));
        }

        var 文件SHA256 = Convert.ToHexStringLower(SHA256.HashData(文件数据));
        if (文件SHA256 != 规格.SHA256)
        {
            return 失败(
                原文件相对路径,
                导入问题代码.文件摘要不符,
                $"HM{规格.地图号:D2}不是已经核验的当前版本。",
                文件SHA256,
                规格.SHA256);
        }

        var 尾部 = 文件数据[^尾部字节数..].ToArray();
        if (尾部.Any(字节 => 字节 != 0))
        {
            return 失败(
                原文件相对路径,
                导入问题代码.已知记录长度不符,
                $"HM{规格.地图号:D2}的2字节尾部不是当前版本的全零填充。",
                Convert.ToHexString(尾部),
                "0000");
        }

        return new 导入结果<HM战场底图>(
            new HM战场底图(
                规格.地图号,
                规格.格宽,
                规格.格高,
                图块边长,
                文件SHA256,
                文件数据[..像素字节数].ToArray(),
                尾部),
            []);
    }

    private static 导入结果<HM战场底图> 失败(
        string 相对路径,
        string 代码,
        string 说明,
        string? 原值 = null,
        string? 期望值 = null) =>
        new(
            null,
            [
                new 导入问题(
                    代码,
                    导入问题级别.错误,
                    "导入HM战场底图",
                    说明,
                    new 导入位置(相对路径),
                    原值,
                    期望值,
                    处理建议: "停止导入当前地图；核对HM与同编号Hexzmap，禁止裁切、补零或猜尺寸。"),
            ]);

    private sealed record HM规格(
        int 地图号,
        int 格宽,
        int 格高,
        string SHA256)
    {
        public string 文件名 => $"HM{地图号:D2}.E5";
    }
}
