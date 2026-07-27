using 引擎.导入.原始格式;
using 引擎.数据.导入诊断;
using 引擎.数据.原始格式;

namespace 引擎.导入.当前版本;

public static class 新金庸LS文件导入器
{
    private static readonly LS文件规格[] 规格表 =
    [
        new("DATA.E5", "627f0388abc84ab6c6e03600ca4f70b87b1e7ffec0c15ad4864c48abac07e989", 10, 0),
        new("ITEM.E5", "f792b677f50596be40e9e59ff25eeac3f045795e6a58e34bfd1447895c74458e", 129, 5),
        new("Face.e5", "4d00b3ac8f7f96051138a6563c04748f0dbb53e614d378566e13fe8025194527", 415, 0),
        new("PMAPOBJ.E5", "030600c15fb1ff60daa005b3752f103a3cbfbb540ec49578c8c5d2b0be2358e0", 460, 0),
        new("UNIT_MOV.E5", "ca1275fb827d2007456b89a57a2208bf1c24f78ee2653118a9640659b2364a60", 427, 0),
        new("UNIT_ATK.E5", "1fabb5825bf85ffbf1df903b46cf51c551050d5a3efd9a204b0968e32b7537da", 427, 0),
        new("UNIT_SPC.E5", "7075669f0d58a9b8ccb5665787c8f3244c1722a3e5e8c71f5eca08e88daa4033", 427, 0),
        new("MMAP.E5", "afd567dacf0dfdd52d59bbef38ba40b4cb71c7381371ad85cdfe3973b4f9ac98", 232, 0),
        new("Pmap.e5", "475aad77ac5815115fd3a9a9405a897fddc3d4362490515200d91865c7b9436f", 166, 0),
        new("Gate.e5", "0326267c6d4d6ef3f732f9beac96fba14340da1861f5921e9b425193516170fc", 186, 178),
        new("U_select.e5", "c3e17ecb52897c99fba93733a43764b29b450415f66abede5bc6658ef395816a", 9, 5),
        new("Weather.e5", "3ffb15d87c68525412ee92b8261a7a18382078ee178473b4ea286a4415e604d5", 5, 5),
        new("Logo.e5", "b341646fd88d5713f5a9eed193618281a8bfe982586778636e44af4930ef326a", 18, 5),
        new("Logo_p.e5", "27910bc19072fde113b7a891ae4cb8f0f185c59e23e9decea11cdd8172f5f546", 4, 2),
        new("Spalet.e5", "160aac66425d76148c42a991577fbf7469dc97505fd8d9f96e0e83be19dbe2e6", 58, 0),
        new("Pmpalet.e5", "7bd014231ae7486a5309b15ef73f3c91eb735d5613790a7f417cec5ceb4f7e9f", 237, 1),
        new("Hexzmap.e5", "e3d24828bb9e070ef1b179b8ebc81603aa99902537a0d0929a919022c38ab4b9", 58, 0),
        new("Smlmap.e5", "01a7dff5f9cbac7398f7e23c813d344c85522f3db5c7ca89be1073dd15bcf2ea", 58, 36),
        new("Hitarea.e5", "563c371fd607fe5c72f9b4d237d29e4f759275b69eb0cd0d65b017ed638dc4e1", 33, 14),
        new("Effarea.e5", "43970d5479ed196956f825d0df6254da3a84633da91dea915c702a48e28a4f9f", 10, 9),
        new("Meff.e5", "2ff4ccd17afa7ffc14a71e5b0ca14a9662f3656601d680144d3397c8c8333619", 60, 59),
    ];

    private static readonly Dictionary<string, LS文件规格> 按文件名 =
        规格表.ToDictionary(规格 => 规格.文件名, StringComparer.OrdinalIgnoreCase);

    public static IReadOnlyList<string> 预期文件名 { get; } =
        Array.AsReadOnly(规格表.Select(规格 => 规格.文件名).ToArray());

    public static 导入结果<LS封包> 尝试导入(
        string 原文件相对路径,
        ReadOnlySpan<byte> 文件数据)
    {
        var 文件名 = Path.GetFileName(原文件相对路径);
        if (!按文件名.TryGetValue(文件名, out var 规格))
        {
            return new 导入结果<LS封包>(
                null,
                [
                    new 导入问题(
                        导入问题代码.不支持的文件格式,
                        导入问题级别.错误,
                        "识别当前MOD的LS文件",
                        $"“{文件名}”不在当前《新金庸群侠传2》的21个LS文件中。",
                        new 导入位置(原文件相对路径),
                        文件名,
                        string.Join("、", 预期文件名),
                        处理建议: "先确认文件名和MOD版本；其他版本要建立单独适配器。"),
                ]);
        }

        var 读取结果 = LS封包读取器.尝试读取(原文件相对路径, 文件数据);
        if (!读取结果.成功)
        {
            return 读取结果;
        }

        var 封包 = 读取结果.值!;
        var 问题 = new List<导入问题>();
        if (!string.Equals(封包.文件SHA256, 规格.SHA256, StringComparison.Ordinal))
        {
            问题.Add(
                new 导入问题(
                    导入问题代码.文件摘要不符,
                    导入问题级别.错误,
                    "识别当前MOD的LS文件",
                    $"“{文件名}”不是已经核验的当前版本。",
                    new 导入位置(原文件相对路径),
                    封包.文件SHA256,
                    规格.SHA256,
                    处理建议: "禁止套用当前版本的条目含义；为这个文件版本建立独立适配器。"));
        }

        var 压缩条目数 = 封包.条目.Count(条目 => 条目.已压缩);
        if (封包.文件头 != "Ls12"
            || 封包.条目.Count != 规格.条目数
            || 压缩条目数 != 规格.压缩条目数)
        {
            问题.Add(
                new 导入问题(
                    导入问题代码.不支持的文件格式,
                    导入问题级别.错误,
                    "核对当前MOD的LS目录",
                    $"“{文件名}”的LS版本或目录统计不符合当前版本。",
                    new 导入位置(原文件相对路径),
                    $"文件头={封包.文件头}, 条目={封包.条目.Count}, 压缩={压缩条目数}",
                    $"文件头=Ls12, 条目={规格.条目数}, 压缩={规格.压缩条目数}",
                    处理建议: "保留原文件并核对版本，不能补条目、删条目或改压缩标记。"));
        }

        return 问题.Count == 0
            ? new 导入结果<LS封包>(封包, [])
            : new 导入结果<LS封包>(null, 问题);
    }

    private sealed record LS文件规格(
        string 文件名,
        string SHA256,
        int 条目数,
        int 压缩条目数);
}
