using System.Security.Cryptography;
using System.Text;
using 引擎.数据.当前版本;
using 引擎.数据.导入诊断;
using 引擎.数据.模组包;

namespace 引擎.导入.当前版本;

public static class 新金庸第一阶段导入器
{
    public const string 剧本协议 = "新金庸第一阶段EEX剧本/1";
    public const string 外部资源协议 = "新金庸第一阶段外部资源/1";
    public const string 引用报告协议 = "新金庸第一阶段跨文件引用/1";

    private static readonly string[] 全部剧本文件名 =
    [
        "R_00.EEX",
        "S_00.EEX",
        "R_01.EEX",
        .. Enumerable.Range(2, 14).Select(编号 => $"R_{编号:D2}.EEX"),
        .. Enumerable.Range(17, 5).Select(编号 => $"R_{编号:D2}.EEX"),
        .. Enumerable.Range(1, 21).Select(编号 => $"S_{编号:D2}.EEX"),
    ];

    private static readonly Dictionary<int, int[]> 人物参数位置 =
        new Dictionary<int, int[]>
        {
            [0x25] = [0],
            [0x2D] = [0],
            [0x2E] = [0, 1],
            [0x30] = [0],
            [0x31] = [1],
            [0x32] = [1],
            [0x33] = [0],
            [0x34] = [0],
            [0x36] = [0],
            [0x38] = [0],
            [0x3B] = [0],
            [0x3C] = [0],
            [0x3D] = [3],
            [0x3E] = [0],
            [0x48] = [0],
            [0x4F] = [0, 1],
            [0x50] = [0],
            [0x52] = [0],
            [0x53] = [1],
            [0x5C] = [0],
            [0x68] = [0, 1],
            [0x78] = [2],
        };

    static 新金庸第一阶段导入器()
    {
        Encoding.RegisterProvider(CodePagesEncodingProvider.Instance);
    }

    public static 导入结果<新金庸第一阶段数据集> 尝试从目录导入(string 模组目录)
    {
        var E5结果 = 新金庸全部E5导入器.尝试从目录导入(模组目录);
        if (!E5结果.成功)
        {
            return new 导入结果<新金庸第一阶段数据集>(null, E5结果.问题);
        }

        try
        {
            var 根目录 = Path.GetFullPath(模组目录);
            var 文件索引 = 建立文件索引(根目录);
            var 原始文件 = E5结果.值!.原始文件.ToDictionary(
                项 => 项.相对路径,
                StringComparer.OrdinalIgnoreCase);

            var 剧本文件 = new List<EEX剧本>(全部剧本文件名.Length);
            foreach (var 文件名 in 全部剧本文件名)
            {
                var 字节 = 读取并登记(
                    根目录,
                    文件索引,
                    原始文件,
                    文件名,
                    "完整R/S剧本");
                var 结果 = 新金庸EEX导入器.尝试导入(文件名, 字节);
                if (!结果.成功)
                {
                    return new 导入结果<新金庸第一阶段数据集>(null, 结果.问题);
                }

                剧本文件.Add(结果.值!);
            }

            核对当前第一阶段剧本(剧本文件);
            var 所有命令 = 剧本文件
                .SelectMany(新金庸EEX导入器.遍历命令)
                .ToArray();
            var 剧本 = new 第一阶段剧本集(
                剧本协议,
                剧本文件,
                所有命令.Length,
                所有命令.Select(命令 => 命令.指令号).Distinct().Count());

            var 清单字节 = 读取并登记(
                根目录,
                文件索引,
                原始文件,
                "mp3list.txt",
                "旧音轨编号到MP3路径清单");
            var 警告 = new List<导入问题>();
            var 引用 = new List<剧本资源引用>();
            var 音轨 = 读取音轨清单(清单字节, 文件索引, 所有命令, 警告, 引用);
            var 音乐 = 导入第一阶段音乐(
                根目录,
                文件索引,
                原始文件,
                音轨,
                所有命令);
            var 音效 = 导入第一阶段音效(
                根目录,
                文件索引,
                原始文件,
                所有命令,
                引用,
                E5结果.值!.动画);
            var 音效格式验收样本 = 导入音效格式验收样本(
                根目录,
                文件索引,
                原始文件);
            收集背景引用(E5结果.值, 剧本文件, 引用);
            收集人物引用(剧本文件, 引用);

            var 视频字节 = 读取并登记(
                根目录,
                文件索引,
                原始文件,
                "logo.avi",
                "原版片头视频");
            var 视频 = new 外部二进制资源(
                文件索引["logo.avi"],
                "资源/视频/logo.avi",
                "片头视频",
                视频字节);
            var 程序相对路径 = 文件索引.TryGetValue("Ekd5.exe", out var 实际程序相对路径)
                ? 实际程序相对路径
                : throw 失败异常(
                    导入问题代码.原文件缺失,
                    "没有找到Ekd5.exe，无法取得原版工具栏图标。",
                    "缺少Ekd5.exe",
                    "MOD目录中存在Ekd5.exe");
            var 程序路径 = Path.Combine(根目录, 程序相对路径.Replace('/', Path.DirectorySeparatorChar));
            var 程序字节 = File.ReadAllBytes(程序路径);
            原始文件[程序相对路径] = new 原始文件清单项(
                程序相对路径,
                程序字节.LongLength,
                Convert.ToHexStringLower(SHA256.HashData(程序字节)),
                "原版程序界面资源");
            var 工具栏 = new 外部二进制资源(
                程序相对路径,
                "资源/界面/工具栏106.dib",
                "原版R场景工具栏12枚图标",
                WindowsPE位图资源读取器.读取DIB(程序路径, 106));
            var 外部资源 = new 第一阶段外部资源(
                外部资源协议,
                音轨,
                音乐,
                音效,
                音效格式验收样本,
                视频,
                工具栏);
            var 引用报告 = new 跨文件引用报告(
                引用报告协议,
                剧本.命令总数,
                剧本.命令种类数,
                引用
                    .OrderBy(项 => 项.剧本文件, StringComparer.Ordinal)
                    .ThenBy(项 => 项.命令全局序号)
                    .ThenBy(项 => 项.引用类型, StringComparer.Ordinal)
                    .ToArray(),
                []);
            var 数据集 = new 新金庸第一阶段数据集(
                E5结果.值,
                原始文件.Values.OrderBy(项 => 项.相对路径, StringComparer.Ordinal).ToArray(),
                剧本,
                外部资源,
                引用报告,
                警告);
            return new 导入结果<新金庸第一阶段数据集>(数据集, 警告);
        }
        catch (第一阶段导入异常 异常)
        {
            return new 导入结果<新金庸第一阶段数据集>(null, [异常.问题]);
        }
        catch (Exception 异常) when (
            异常 is IOException
            or UnauthorizedAccessException
            or DecoderFallbackException)
        {
            return 失败(
                导入问题代码.不支持的文件格式,
                "读取第一阶段剧本和外部资源时失败。",
                异常.Message);
        }
    }

    private static void 核对当前第一阶段剧本(IReadOnlyList<EEX剧本> 剧本)
    {
        var R = 剧本.Single(文件 => 文件.文件 == "R_00.EEX");
        var S = 剧本.Single(文件 => 文件.文件 == "S_00.EEX");
        if (R.场景.Count != 5
            || R.命令总数 != 1473
            || R.命令种类.Count != 50
            || S.场景.Count != 3
            || S.命令总数 != 233
            || S.命令种类.Count != 50
            || R.命令种类.Concat(S.命令种类).Distinct().Count() != 76)
        {
            throw 失败异常(
                导入问题代码.不支持的文件格式,
                "R_00.EEX或S_00.EEX不再符合当前第一阶段基线。",
                $"R场景/命令/种类={R.场景.Count}/{R.命令总数}/{R.命令种类.Count}；"
                + $"S={S.场景.Count}/{S.命令总数}/{S.命令种类.Count}",
                "R=5/1473/50，S=3/233/50，合并76种");
        }
    }

    private static List<音轨清单项> 读取音轨清单(
        byte[] 数据,
        Dictionary<string, string> 文件索引,
        IReadOnlyList<EEX命令> 命令,
        List<导入问题> 警告,
        List<剧本资源引用> 引用)
    {
        var 编码 = Encoding.GetEncoding(
            "GB18030",
            EncoderFallback.ExceptionFallback,
            DecoderFallback.ExceptionFallback);
        var 文本 = 编码.GetString(数据)
            .Replace("\r\n", "\n", StringComparison.Ordinal)
            .Replace('\r', '\n');
        var 行 = 文本.Split('\n').ToList();
        if (行.Count > 0 && 行[^1].Length == 0)
        {
            行.RemoveAt(行.Count - 1);
        }

        if (行.Count != 64 || 行[0].Length != 0)
        {
            throw 失败异常(
                导入问题代码.不支持的文件格式,
                "mp3list.txt必须有保留空行和Track2至Track64共63项。",
                $"物理行数={行.Count}，第一行是否为空={行.Count > 0 && 行[0].Length == 0}",
                "64行且第一行为空");
        }

        var 使用音轨 = 命令
            .Where(当前 => 当前.指令号 == 0x24)
            .Select(当前 => (命令: 当前, 原始值: 数值参数(当前)[0]))
            .Where(当前 => 当前.原始值 != 255)
            .ToArray();
        var 使用音轨号 = 使用音轨.Select(当前 => 当前.原始值 + 2).ToHashSet();
        var 结果 = new List<音轨清单项>(63);
        for (var 音轨号 = 2; 音轨号 <= 64; 音轨号 += 1)
        {
            var 清单路径 = 规范相对路径(行[音轨号 - 1]);
            var 存在 = 文件索引.TryGetValue(清单路径, out var 实际路径);
            var 第一阶段使用 = 使用音轨号.Contains(音轨号);
            if (!存在)
            {
                警告.Add(
                    new 导入问题(
                        导入问题代码.可选资源缺失,
                        导入问题级别.警告,
                        "读取音轨清单",
                        第一阶段使用
                            ? $"Track{音轨号}列出的MP3不存在；相关剧情会继续运行，但该段没有音乐。"
                            : $"Track{音轨号}列出的MP3不存在；当前没有剧本命令使用它。",
                        new 导入位置("mp3list.txt", 字段: $"Track{音轨号}"),
                        清单路径,
                        "路径对应的MP3存在",
                        处理建议: "保留空缺和原音轨编号，不能把后续音轨前移或拿相似文件替换。"));
            }

            结果.Add(new 音轨清单项(
                音轨号,
                清单路径,
                存在,
                实际路径,
                第一阶段使用));
        }

        foreach (var 当前 in 使用音轨)
        {
            var 音轨号 = 当前.原始值 + 2;
            if (音轨号 is < 2 or > 64)
            {
                throw 失败异常(
                    导入问题代码.编号越界,
                    "EEX音乐命令引用了音轨清单以外的编号。",
                    当前.原始值.ToString(System.Globalization.CultureInfo.InvariantCulture),
                    "0至62或255");
            }

            引用.Add(new 剧本资源引用(
                剧本文件名(当前.命令),
                当前.命令.全局序号,
                当前.命令.文件内偏移,
                "背景音乐",
                当前.原始值,
                $"Track{音轨号} -> {结果[音轨号 - 2].实际相对路径}"));
        }

        foreach (var 停止 in 命令.Where(当前 => 当前.指令号 == 0x24 && 数值参数(当前)[0] == 255))
        {
            引用.Add(new 剧本资源引用(
                剧本文件名(停止),
                停止.全局序号,
                停止.文件内偏移,
                "背景音乐",
                255,
                "停止当前音乐"));
        }

        return 结果;
    }

    private static List<外部二进制资源> 导入第一阶段音乐(
        string 根目录,
        Dictionary<string, string> 文件索引,
        Dictionary<string, 原始文件清单项> 原始文件,
        List<音轨清单项> 音轨,
        IReadOnlyList<EEX命令> 命令)
    {
        var 使用音轨号 = 命令
            .Where(当前 => 当前.指令号 == 0x24)
            .Select(当前 => 数值参数(当前)[0])
            .Where(值 => 值 != 255)
            .Select(值 => 值 + 2)
            .Distinct()
            .Order()
            .ToArray();
        var 结果 = new List<外部二进制资源>(使用音轨号.Length);
        foreach (var 音轨号 in 使用音轨号)
        {
            var 项 = 音轨[音轨号 - 2];
            if (项.实际相对路径 is not string 实际路径)
            {
                continue;
            }
            var 数据 = 读取并登记(
                根目录,
                文件索引,
                原始文件,
                实际路径,
                $"第一阶段背景音乐Track{音轨号}");
            结果.Add(new 外部二进制资源(
                实际路径,
                $"资源/音频/音乐/Track{音轨号:D2}.mp3",
                $"背景音乐Track{音轨号}",
                数据));
        }

        return 结果;
    }

    private static 外部二进制资源[] 导入第一阶段音效(
        string 根目录,
        Dictionary<string, string> 文件索引,
        Dictionary<string, 原始文件清单项> 原始文件,
        IReadOnlyList<EEX命令> 命令,
        List<剧本资源引用> 引用,
        新金庸动画资源集 动画)
    {
        var 音效命令 = 命令
            .Where(当前 => 当前.指令号 == 0x23)
            .Select(当前 => (命令: 当前, 参数: 数值参数(当前)))
            .ToArray();
        var 使用文件 = new SortedDictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        foreach (var 当前 in 音效命令)
        {
            var 编号 = 当前.参数[0];
            var 模式 = 当前.参数[1];
            var 文件名 = 音效文件名(编号);
            if (!文件索引.TryGetValue(文件名, out var 实际路径))
            {
                throw 失败异常(
                    导入问题代码.原文件缺失,
                    $"EEX音效命令引用的{文件名}不存在。",
                    编号.ToString(System.Globalization.CultureInfo.InvariantCulture),
                    "对应WAV存在");
            }

            使用文件[文件名] = 实际路径;
            引用.Add(new 剧本资源引用(
                剧本文件名(当前.命令),
                当前.命令.全局序号,
                当前.命令.文件内偏移,
                "剧情音效",
                编号,
                模式 == 255
                    ? $"停止当前音效；命令内文件名{文件名}不参与停止判断"
                    : $"{文件名}，模式{模式}"));
        }

        // 战斗声音不是EEX命令引用，而是原版战斗程序直接调用。除了普通攻击，
        // 当前还包括人物/装备升级、招式施术、物品、死亡退场和职业绝技。
        // 如果只扫描EEX，会出现“剧情有声音、战斗表现静音”的假兼容。
        foreach (var 编号 in new[]
                 {
                     7, 11, 12, 13, 16, 22, 30, 31, 32, 33, 34, 35, 36, 37,
                     39, 41, 53, 58,
                 })
        {
            var 文件名 = 音效文件名(编号);
            if (文件索引.TryGetValue(文件名, out var 实际路径))
            {
                使用文件[文件名] = 实际路径;
            }
        }

        // 原版0x00402062把动画头+0x10的低字节加100，播放SE_M_XX。
        // 这些声音同样不会出现在EEX的0x23命令里，必须从真实动画头收集。
        foreach (var 编号 in 动画.Meff
                     .Concat(动画.Mcall)
                     .Select(当前 => 100 + (int)(当前.整段音效或事件号 & 0xFF))
                     .Distinct()
                     .Order())
        {
            var 文件名 = 音效文件名(编号);
            if (!文件索引.TryGetValue(文件名, out var 实际路径))
            {
                throw 失败异常(
                    导入问题代码.原文件缺失,
                    $"招式动画引用的{文件名}不存在。",
                    编号.ToString(System.Globalization.CultureInfo.InvariantCulture),
                    "对应SE_M音效存在");
            }

            使用文件[文件名] = 实际路径;
        }

        return 使用文件.Select(项 =>
        {
            var 数据 = 读取并登记(
                根目录,
                文件索引,
                原始文件,
                项.Value,
                $"第一阶段剧情音效{项.Key}");
            return new 外部二进制资源(
                项.Value,
                $"资源/音频/音效/{项.Key}",
                $"剧情音效{项.Key}",
                数据);
        }).ToArray();
    }

    private static 外部二进制资源[] 导入音效格式验收样本(
        string 根目录,
        Dictionary<string, string> 文件索引,
        Dictionary<string, 原始文件清单项> 原始文件)
    {
        var 文件名 = new[] { "Se38.wav", "Se43.wav", "Se60.wav" };
        return 文件名.Select(名称 =>
        {
            if (!文件索引.TryGetValue(名称, out var 实际路径))
            {
                throw 失败异常(
                    导入问题代码.原文件缺失,
                    $"五种WAV格式验收所需的{名称}不存在。",
                    名称,
                    "格式代表文件存在");
            }

            var 数据 = 读取并登记(
                根目录,
                文件索引,
                原始文件,
                实际路径,
                $"WAV格式验收样本{名称}");
            return new 外部二进制资源(
                实际路径,
                $"资源/音频/格式验收/{名称.ToUpperInvariant()}",
                $"WAV格式验收样本{名称}",
                数据);
        }).ToArray();
    }

    private static void 收集背景引用(
        新金庸E5数据集 E5,
        IReadOnlyList<EEX剧本> 剧本,
        List<剧本资源引用> 引用)
    {
        foreach (var 文件 in 剧本)
        {
            foreach (var 命令 in 新金庸EEX导入器.遍历命令(文件).Where(当前 => 当前.指令号 == 0x27))
            {
                var 参数 = 数值参数(命令);
                var 类别 = 参数[0];
                if (类别 is < 0 or > 3)
                {
                    throw 失败异常(
                        导入问题代码.编号越界,
                        "背景命令的类别超出0至3。",
                        类别.ToString(System.Globalization.CultureInfo.InvariantCulture),
                        "0至3");
                }

                var 原始索引 = 参数[类别 + 1];
                var 画面条目号 = 新金庸R背景编号.转为画面条目号(类别, 原始索引);
                var 结果 = 类别 switch
                {
                    0 => 核对R背景(E5, 原始索引, 画面条目号, "外场景"),
                    1 => 核对R背景(E5, 原始索引, 画面条目号, "中国地图"),
                    2 => 核对R背景(E5, 原始索引, 画面条目号, "内场景"),
                    3 => 核对战场背景(E5, 原始索引),
                    _ => throw new InvalidOperationException(),
                };
                引用.Add(new 剧本资源引用(
                    文件.文件,
                    命令.全局序号,
                    命令.文件内偏移,
                    "背景与地图",
                    画面条目号,
                    结果));
            }
        }
    }

    private static string 核对R背景(
        新金庸E5数据集 E5,
        int 逻辑图号,
        int 画面号,
        string 类别)
    {
        if (逻辑图号 < 0 || 画面号 < 0)
        {
            throw 失败异常(
                导入问题代码.编号越界,
                $"{类别}背景编号不能为负数。",
                $"{逻辑图号}/{画面号}",
                "非负数");
        }

        var 实际逻辑图 = 逻辑图号 < E5.地图.Pmap.Count ? 逻辑图号 : 0;
        if (画面号 >= E5.地图.MMAP.Count || 画面号 >= E5.地图.Pmpalet.Count)
        {
            throw 失败异常(
                导入问题代码.编号越界,
                $"{类别}背景的画面或调色板编号越界。",
                画面号.ToString(System.Globalization.CultureInfo.InvariantCulture),
                $"0至{Math.Min(E5.地图.MMAP.Count, E5.地图.Pmpalet.Count) - 1}");
        }

        var 回退说明 = 实际逻辑图 == 逻辑图号
            ? ""
            : $"；Pmap按原程序回退到0（原编号{逻辑图号}）";
        return $"{类别}：Pmap[{实际逻辑图}]，MMAP[{画面号}]，Pmpalet[{画面号}]{回退说明}";
    }

    private static string 核对战场背景(新金庸E5数据集 E5, int 地图号)
    {
        var 最大数量 = new[]
        {
            E5.地图.HM.Count,
            E5.地图.Hexzmap.Count,
            E5.地图.Spalet.Count,
            E5.地图.Smlmap.Count,
        }.Min();
        if (地图号 < 0 || 地图号 >= 最大数量)
        {
            throw 失败异常(
                导入问题代码.编号越界,
                "战场背景编号越过HM、Hexzmap、Spalet或Smlmap。",
                地图号.ToString(System.Globalization.CultureInfo.InvariantCulture),
                $"0至{最大数量 - 1}");
        }

        if (!E5.地图.Hexzmap[地图号].可作为标准地图运行
            || !E5.地图.Smlmap[地图号].可作为标准地图运行)
        {
            throw 失败异常(
                导入问题代码.引用冲突,
                $"战场地图{地图号}不是可运行的标准地图。",
                "不可运行",
                "地形图和小地图均可运行");
        }

        return $"HM{地图号:D2}.E5 + Hexzmap[{地图号}] + Spalet[{地图号}] + Smlmap[{地图号}]";
    }

    private static void 收集人物引用(
        IReadOnlyList<EEX剧本> 剧本,
        List<剧本资源引用> 引用)
    {
        foreach (var 文件 in 剧本)
        {
            foreach (var 命令 in 新金庸EEX导入器.遍历命令(文件))
            {
                var 参数 = 数值参数(命令);
                if (人物参数位置.TryGetValue(命令.指令号, out var 位置))
                {
                    foreach (var 参数位置 in 位置.Where(参数位置 => 参数位置 < 参数.Length))
                    {
                        添加人物引用(文件.文件, 命令, 参数[参数位置], 引用);
                    }
                }

                if (命令.指令号 == 0x46)
                {
                    for (var 起点 = 0; 起点 + 10 < 参数.Length; 起点 += 11)
                    {
                        添加人物引用(文件.文件, 命令, 参数[起点], 引用, 忽略空槽: true);
                        添加人物引用(文件.文件, 命令, 参数[起点 + 8], 引用, 忽略空槽: true);
                    }
                }
                else if (命令.指令号 == 0x47)
                {
                    for (var 起点 = 0; 起点 + 11 < 参数.Length; 起点 += 12)
                    {
                        添加人物引用(文件.文件, 命令, 参数[起点], 引用, 忽略空槽: true);
                        添加人物引用(文件.文件, 命令, 参数[起点 + 9], 引用, 忽略空槽: true);
                    }
                }
            }
        }
    }

    private static void 添加人物引用(
        string 文件,
        EEX命令 命令,
        int 编号,
        List<剧本资源引用> 引用,
        bool 忽略空槽 = false)
    {
        if (编号 == -1 && 忽略空槽)
        {
            return;
        }

        var 结果 = 编号 switch
        {
            -1 => "无人物",
            >= 0 and <= 1023 => $"DATA人物静态编号{编号}",
            >= 1024 and <= 1027 => $"特殊人物对象{编号}",
            >= 1028 and < 1278 => $"人物指针变量w{编号 - 1028}",
            < -1 => $"变量人物编码{编号}",
            _ => throw 失败异常(
                导入问题代码.编号越界,
                "EEX人物引用不是静态人物、特殊对象或变量人物。",
                编号.ToString(System.Globalization.CultureInfo.InvariantCulture),
                "-1、0至1023、1024至1277或负变量编码"),
        };
        引用.Add(new 剧本资源引用(
            文件,
            命令.全局序号,
            命令.文件内偏移,
            "人物",
            编号,
            结果));
    }

    private static int[] 数值参数(EEX命令 命令) =>
        命令.参数
            .Where(参数 => 参数.类型 is EEX参数类型.字 or EEX参数类型.双字)
            .Select(参数 => 参数.数值!.Value)
            .Concat(命令.参数
                .Where(参数 => 参数.类型 == EEX参数类型.变量数组)
                .SelectMany(参数 => 参数.数组!))
            .ToArray();

    private static string 音效文件名(int 编号)
    {
        return 编号 switch
        {
            >= 0 and <= 99 => $"SE{编号:D2}.WAV",
            >= 100 and <= 136 => $"SE_M_{编号 - 100:D2}.WAV",
            >= 200 and <= 208 => $"SE_E_{编号 - 200:D2}.WAV",
            _ => throw 失败异常(
                导入问题代码.编号越界,
                "EEX音效编号不属于三个合法范围。",
                编号.ToString(System.Globalization.CultureInfo.InvariantCulture),
                "0至99、100至136或200至208"),
        };
    }

    private static string 剧本文件名(EEX命令 命令) =>
        命令.剧本文件;

    private static Dictionary<string, string> 建立文件索引(string 根目录)
    {
        var 结果 = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        foreach (var 路径 in Directory.EnumerateFiles(根目录, "*", SearchOption.AllDirectories))
        {
            var 相对路径 = 规范相对路径(Path.GetRelativePath(根目录, 路径));
            if (!结果.TryAdd(相对路径, 相对路径))
            {
                throw 失败异常(
                    导入问题代码.引用冲突,
                    "模组目录存在忽略大小写后重名的文件。",
                    相对路径,
                    "每个相对路径唯一");
            }
        }

        return 结果;
    }

    private static byte[] 读取并登记(
        string 根目录,
        Dictionary<string, string> 文件索引,
        Dictionary<string, 原始文件清单项> 原始文件,
        string 请求相对路径,
        string 职责)
    {
        var 规范请求 = 规范相对路径(请求相对路径);
        if (!文件索引.TryGetValue(规范请求, out var 实际相对路径))
        {
            throw 失败异常(
                导入问题代码.原文件缺失,
                $"找不到必需文件“{规范请求}”。",
                null,
                "文件存在");
        }

        var 完整路径 = Path.Combine(
            根目录,
            实际相对路径.Replace('/', Path.DirectorySeparatorChar));
        var 数据 = File.ReadAllBytes(完整路径);
        if (!原始文件.ContainsKey(实际相对路径))
        {
            原始文件.Add(
                实际相对路径,
                new 原始文件清单项(
                    实际相对路径,
                    数据.LongLength,
                    Convert.ToHexStringLower(SHA256.HashData(数据)),
                    职责));
        }

        return 数据;
    }

    private static string 规范相对路径(string 路径)
    {
        var 结果 = 路径.Replace('\\', '/').Trim();
        while (结果.StartsWith("./", StringComparison.Ordinal))
        {
            结果 = 结果[2..];
        }

        if (结果.Length == 0
            || Path.IsPathRooted(结果)
            || 结果.Split('/').Any(段 => 段 is "" or "." or ".."))
        {
            throw 失败异常(
                导入问题代码.不支持的文件格式,
                "外部资源清单里出现不安全的相对路径。",
                路径,
                "不含空段、点段和上级目录的相对路径");
        }

        return 结果;
    }

    private static 第一阶段导入异常 失败异常(
        string 代码,
        string 说明,
        string? 原值,
        string? 期望值) =>
        new(
            new 导入问题(
                代码,
                导入问题级别.错误,
                "导入第一阶段剧本和外部资源",
                说明,
                new 导入位置(),
                原值,
                期望值,
                处理建议: "停止导入并核对真实文件与引用规则，不能补空文件、改号或按相似文件名替换。"));

    private static 导入结果<新金庸第一阶段数据集> 失败(
        string 代码,
        string 说明,
        string? 原值) =>
        new(
            null,
            [
                new 导入问题(
                    代码,
                    导入问题级别.错误,
                    "导入第一阶段剧本和外部资源",
                    说明,
                    new 导入位置(),
                    原值,
                    处理建议: "停止导入并核对原文件；不能忽略读取或解码错误。"),
            ]);

    private sealed class 第一阶段导入异常(导入问题 问题) : Exception(问题.说明)
    {
        public 导入问题 问题 { get; } = 问题;
    }
}
