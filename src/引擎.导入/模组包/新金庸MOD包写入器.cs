using System.Buffers.Binary;
using System.Security.Cryptography;
using 引擎.导入.当前版本;
using 引擎.数据.当前版本;
using 引擎.数据.导入诊断;
using 引擎.数据.模组包;
using 引擎.数据.原始格式;

namespace 引擎.导入.模组包;

public static class 新金庸MOD包写入器
{
    public const string 资源索引协议 = "新金庸E5资源索引/1";
    public const string 引擎规则版本 = "新金庸当前引擎规则/1";
    public const string 格式适配器版本 = "新金庸当前57个E5/1";
    public const string 第一阶段格式适配器版本 = "新金庸第一阶段输入/1";
    public const string 导入器版本 = "0.1.0-dev";

    public static 导入结果<模组包清单> 尝试写出(
        新金庸E5数据集 数据集,
        string 输出目录,
        DateTimeOffset 导入时间) =>
        尝试写出内部(
            数据集,
            数据集.原始文件,
            null,
            [],
            格式适配器版本,
            输出目录,
            导入时间);

    public static 导入结果<模组包清单> 尝试写出(
        新金庸第一阶段数据集 数据集,
        string 输出目录,
        DateTimeOffset 导入时间)
    {
        ArgumentNullException.ThrowIfNull(数据集);
        return 尝试写出内部(
            数据集.E5,
            数据集.原始文件,
            数据集,
            数据集.警告,
            第一阶段格式适配器版本,
            输出目录,
            导入时间);
    }

    private static 导入结果<模组包清单> 尝试写出内部(
        新金庸E5数据集 数据集,
        IReadOnlyList<原始文件清单项> 原始文件,
        新金庸第一阶段数据集? 第一阶段,
        IReadOnlyList<导入问题> 警告,
        string 当前格式适配器版本,
        string 输出目录,
        DateTimeOffset 导入时间)
    {
        ArgumentNullException.ThrowIfNull(数据集);
        var 窗口结果 = 新金庸原版运行时职业兼容窗口适配器.尝试建立(
            数据集.DATA,
            原始文件);
        if (!窗口结果.成功)
        {
            return new 导入结果<模组包清单>(null, 窗口结果.问题);
        }

        if (string.IsNullOrWhiteSpace(输出目录))
        {
            return 失败("输出目录不能为空。");
        }

        var 最终目录 = Path.GetFullPath(输出目录);
        if (Directory.Exists(最终目录) || File.Exists(最终目录))
        {
            return 失败($"输出目录已经存在，拒绝覆盖：{最终目录}");
        }

        var 父目录 = Path.GetDirectoryName(最终目录);
        if (string.IsNullOrWhiteSpace(父目录))
        {
            return 失败($"无法确定输出目录的父目录：{最终目录}");
        }

        Directory.CreateDirectory(父目录);
        var 构建目录 = Path.Combine(
            父目录,
            $".{Path.GetFileName(最终目录)}.构建-{Guid.NewGuid():N}");
        var 转换数据 = new List<转换数据清单项>();
        try
        {
            Directory.CreateDirectory(构建目录);
            var 索引项 = new List<E5资源索引项>();

            写Json(构建目录, "数据/DATA字段.json", "DATA字段表", 数据集.DATA.人物.Count, 数据集.DATA, 转换数据);
            写Json(
                构建目录,
                "数据/原版运行时职业兼容窗口.json",
                "原版运行时职业兼容窗口",
                1,
                窗口结果.值!,
                转换数据);
            写Json(构建目录, "数据/IMSG文字.json", "IMSG文字表", 数据集.独立.IMSG.记录.Count, 数据集.独立.IMSG, 转换数据);
            写Json(构建目录, "数据/star扩展数据.json", "star扩展数据", 数据集.独立.Star.扩展物品.Count, 数据集.独立.Star, 转换数据);
            写Json(构建目录, "数据/PERSON旧旁表.json", "PERSON旧形象旁表", 1024, 数据集.独立.PERSON, 转换数据);
            写Json(构建目录, "数据/Font字模.json", "Font字模表", 数据集.独立.Font.字模.Count, 数据集.独立.Font, 转换数据);
            写Json(构建目录, "数据/Mark图片.json", "Mark图片表", 数据集.独立.Mark.图片.Count, 数据集.独立.Mark, 转换数据);
            var R人物显示 = 当前版本R人物显示规则.建立();
            写Json(
                构建目录,
                "数据/当前版本R人物显示规则.json",
                "当前版本R人物显示规则",
                R人物显示.人物R形象号.Count,
                R人物显示,
                转换数据);
            var S人物显示 = 当前版本S人物显示规则.建立();
            写Json(
                构建目录,
                "数据/当前版本S人物显示规则.json",
                "当前版本S人物显示规则",
                S人物显示.人物S特殊形象号.Count,
                S人物显示,
                转换数据);
            var 战斗常量 = 当前版本战斗常量表.建立();
            写Json(
                构建目录,
                "数据/当前版本战斗常量.json",
                "当前版本战斗常量",
                战斗常量.普通物理兵种相克倍率.Count
                    + 战斗常量.目标兵种系招式承伤倍率.Count,
                战斗常量,
                转换数据);

            foreach (var 分类 in 数据集.图片.LS图片.OrderBy(项 => 项.Key, StringComparer.Ordinal))
            {
                写分帧图片(构建目录, 分类.Key, 分类.Value, 索引项, 转换数据);
            }

            写HM(构建目录, 数据集.地图.HM, 索引项, 转换数据);
            写MMAP(构建目录, 数据集.地图.MMAP, 索引项, 转换数据);
            写Pmap(构建目录, 数据集.地图.Pmap, 索引项, 转换数据);
            写Hexzmap(构建目录, 数据集.地图.Hexzmap, 索引项, 转换数据);
            写Smlmap(构建目录, 数据集.地图.Smlmap, 索引项, 转换数据);
            写调色板(构建目录, "Spalet.e5", 数据集.地图.Spalet, 索引项, 转换数据);
            写调色板(构建目录, "Pmpalet.e5", 数据集.地图.Pmpalet, 索引项, 转换数据);
            写调色板(构建目录, "Logo_p.e5", 数据集.地图.LogoP, 索引项, 转换数据);
            写Logo(构建目录, 数据集.地图.Logo, 索引项, 转换数据);
            写动画(构建目录, "Meff.e5", 数据集.动画.Meff, 索引项, 转换数据);
            写动画(构建目录, "Mcall", 数据集.动画.Mcall, 索引项, 转换数据);
            if (第一阶段 is not null)
            {
                写第一阶段内容(构建目录, 第一阶段, 转换数据);
            }

            foreach (var 分区 in 数据集.DATA.原始保留分区)
            {
                写字节(
                    构建目录,
                    $"原始保留/DATA/分区{分区.零基分区号:D2}.bin",
                    "DATA未知分区原始字节",
                    null,
                    分区.解码数据,
                    转换数据);
            }

            写字节(
                构建目录,
                "原始保留/star/用途未确认区.bin",
                "star未知原始区",
                null,
                数据集.独立.Star.用途未确认原始区,
                转换数据);

            var 资源索引 = new E5资源索引(
                资源索引协议,
                索引项
                    .OrderBy(项 => 项.来源文件, StringComparer.Ordinal)
                    .ThenBy(项 => 项.条目号)
                    .ToArray());
            写Json(构建目录, "数据/E5资源索引.json", "E5资源索引", 索引项.Count, 资源索引, 转换数据);

            var 清单 = 模组包清单写入器.创建并核对(
                "新金庸群侠传2",
                引擎规则版本,
                当前格式适配器版本,
                导入器版本,
                导入时间,
                原始文件,
                转换数据,
                警告);
            File.WriteAllBytes(
                Path.Combine(构建目录, 模组包协议.清单文件名),
                模组包清单写入器.写成Utf8(清单));

            var 报告 = new 导入报告(
                导入报告.当前协议,
                导入时间,
                DateTimeOffset.UtcNow,
                "新金庸群侠传2",
                清单.模组内容SHA256,
                转换数据
                    .Select(项 => new 导入成功项("写出MOD包", 项.数据类型, 项.相对路径, 项.记录数))
                    .ToArray(),
                警告);
            File.WriteAllBytes(
                Path.Combine(构建目录, 模组包协议.导入报告文件名),
                模组包Json.序列化(报告));

            Directory.Move(构建目录, 最终目录);
            return new 导入结果<模组包清单>(清单, []);
        }
        catch (Exception 异常) when (异常 is IOException or InvalidDataException or UnauthorizedAccessException)
        {
            安全清理构建目录(构建目录, 父目录);
            return 失败($"写出MOD包失败：{异常.Message}");
        }
    }

    private static void 写第一阶段内容(
        string 根目录,
        新金庸第一阶段数据集 数据集,
        List<转换数据清单项> 清单)
    {
        foreach (var 剧本 in 数据集.剧本.文件)
        {
            写Json(
                根目录,
                $"数据/剧本/{Path.GetFileNameWithoutExtension(剧本.文件)}.json",
                "标准化EEX剧本",
                剧本.命令总数,
                剧本,
                清单);
        }

        写Json(
            根目录,
            "数据/剧本/第一阶段剧本索引.json",
            "第一阶段剧本索引",
            数据集.剧本.文件.Count,
            new
            {
                数据集.剧本.协议,
                文件 = 数据集.剧本.文件.Select(剧本 => new
                {
                    剧本.文件,
                    场景数 = 剧本.场景.Count,
                    剧本.命令总数,
                    剧本.命令种类,
                }),
                数据集.剧本.命令总数,
                数据集.剧本.命令种类数,
            },
            清单);
        写Json(
            根目录,
            "数据/剧本/跨文件引用报告.json",
            "第一阶段跨文件引用报告",
            数据集.引用报告.引用.Count,
            数据集.引用报告,
            清单);

        foreach (var 资源 in 数据集.外部资源.第一阶段音乐
                     .Concat(数据集.外部资源.第一阶段音效)
                     .Concat(数据集.外部资源.音效格式验收样本)
                     .Append(数据集.外部资源.片头视频)
                     .Append(数据集.外部资源.原版工具栏位图))
        {
            写字节(
                根目录,
                资源.包内相对路径,
                资源.用途,
                1,
                资源.数据,
                清单);
        }

        var 外部资源元数据 = new
        {
            数据集.外部资源.协议,
            数据集.外部资源.音轨,
            第一阶段音乐 = 数据集.外部资源.第一阶段音乐.Select(资源 => 资源元数据(资源)),
            第一阶段音效 = 数据集.外部资源.第一阶段音效.Select(资源 => 资源元数据(资源)),
            音效格式验收样本 = 数据集.外部资源.音效格式验收样本.Select(资源 => 资源元数据(资源)),
            片头视频 = 资源元数据(数据集.外部资源.片头视频),
        };
        写Json(
            根目录,
            "数据/音频视频资源清单.json",
            "第一阶段音频视频资源清单",
            数据集.外部资源.音轨.Count
            + 数据集.外部资源.第一阶段音乐.Count
            + 数据集.外部资源.第一阶段音效.Count
            + 数据集.外部资源.音效格式验收样本.Count
            + 1,
            外部资源元数据,
            清单);
    }

    private static object 资源元数据(外部二进制资源 资源) =>
        new
        {
            资源.来源相对路径,
            资源.包内相对路径,
            资源.用途,
            字节数 = 资源.数据.LongLength,
            SHA256 = Convert.ToHexStringLower(SHA256.HashData(资源.数据)),
        };

    private static void 写分帧图片(
        string 根目录,
        string 来源文件,
        IReadOnlyList<分帧索引色资源> 资源,
        List<E5资源索引项> 索引,
        List<转换数据清单项> 清单)
    {
        var 基名 = Path.GetFileNameWithoutExtension(来源文件);
        var 相对路径 = $"资源/图片/{基名}.bin";
        using var 汇总 = new 二进制汇总器(相对路径);
        foreach (var 当前 in 资源)
        {
            var 片段 = new List<E5二进制片段引用>
            {
                汇总.添加("帧像素", 当前.帧像素),
            };
            if (当前.原始尾部.Length > 0)
            {
                片段.Add(汇总.添加("原始尾部", 当前.原始尾部));
            }

            索引.Add(
                new E5资源索引项(
                    来源文件,
                    当前.条目号,
                    "分帧索引色资源",
                    new Dictionary<string, string>
                    {
                        ["用途"] = 当前.用途,
                        ["帧宽"] = 当前.帧宽.ToString(System.Globalization.CultureInfo.InvariantCulture),
                        ["帧高"] = 当前.帧高.ToString(System.Globalization.CultureInfo.InvariantCulture),
                        ["帧数"] = 当前.帧数.ToString(System.Globalization.CultureInfo.InvariantCulture),
                    },
                    片段));
        }

        汇总.写出(根目录, "分帧索引色资源", 资源.Count, 清单);
    }

    private static void 写HM(
        string 根目录,
        IReadOnlyList<HM战场底图> 资源,
        List<E5资源索引项> 索引,
        List<转换数据清单项> 清单)
    {
        const string 相对路径 = "资源/地图/HM.bin";
        using var 汇总 = new 二进制汇总器(相对路径);
        foreach (var 当前 in 资源)
        {
            var 片段 = new List<E5二进制片段引用>
            {
                汇总.添加("图块像素", 当前.图块像素),
                汇总.添加("原始尾部", 当前.原始尾部),
            };
            索引.Add(
                new E5资源索引项(
                    $"HM{当前.地图号:D2}.E5",
                    null,
                    "HM战场底图",
                    属性(
                        ("格宽", 当前.格宽),
                        ("格高", 当前.格高),
                        ("图块边长", 当前.图块边长)),
                    片段));
        }

        汇总.写出(根目录, "HM战场底图", 资源.Count, 清单);
    }

    private static void 写MMAP(
        string 根目录,
        IReadOnlyList<变长索引画面> 资源,
        List<E5资源索引项> 索引,
        List<转换数据清单项> 清单)
    {
        const string 相对路径 = "资源/地图/MMAP.bin";
        using var 汇总 = new 二进制汇总器(相对路径);
        foreach (var 当前 in 资源)
        {
            var 片段 = new List<E5二进制片段引用>
            {
                汇总.添加("已存画面字节", 当前.已存画面字节),
            };
            if (当前.多余原始尾部.Length > 0)
            {
                片段.Add(汇总.添加("多余原始尾部", 当前.多余原始尾部));
            }

            索引.Add(
                new E5资源索引项(
                    "MMAP.E5",
                    当前.画面号,
                    "变长索引画面",
                    属性(
                        ("宽", 当前.宽),
                        ("高", 当前.高),
                        ("缺少尾部字节数", 当前.缺少尾部字节数),
                        ("原始像素排列", 当前.原始像素排列)),
                    片段));
        }

        汇总.写出(根目录, "R剧情背景", 资源.Count, 清单);
    }

    private static void 写Pmap(
        string 根目录,
        IReadOnlyList<R场景逻辑图> 资源,
        List<E5资源索引项> 索引,
        List<转换数据清单项> 清单)
    {
        const string 相对路径 = "资源/地图/Pmap.bin";
        using var 汇总 = new 二进制汇总器(相对路径);
        foreach (var 当前 in 资源)
        {
            var 字节 = new byte[当前.原始头字段.Length * 2 + 当前.格值.Length * 2];
            for (var i = 0; i < 当前.原始头字段.Length; i += 1)
            {
                BinaryPrimitives.WriteUInt16LittleEndian(字节.AsSpan(i * 2, 2), 当前.原始头字段[i]);
            }

            var 格起点 = 当前.原始头字段.Length * 2;
            for (var i = 0; i < 当前.格值.Length; i += 1)
            {
                BinaryPrimitives.WriteUInt16LittleEndian(字节.AsSpan(格起点 + i * 2, 2), 当前.格值[i]);
            }

            索引.Add(
                new E5资源索引项(
                    "Pmap.e5",
                    当前.逻辑图号,
                    "R场景逻辑图",
                    属性(("格宽", 当前.格宽), ("格高", 当前.格高)),
                    [汇总.添加("头与格值", 字节)]));
        }

        汇总.写出(根目录, "R场景逻辑图", 资源.Count, 清单);
    }

    private static void 写Hexzmap(
        string 根目录,
        IReadOnlyList<战场地形图> 资源,
        List<E5资源索引项> 索引,
        List<转换数据清单项> 清单)
    {
        const string 相对路径 = "资源/地图/Hexzmap.bin";
        using var 汇总 = new 二进制汇总器(相对路径);
        foreach (var 当前 in 资源)
        {
            索引.Add(
                new E5资源索引项(
                    "Hexzmap.e5",
                    当前.地图号,
                    "战场地形图",
                    new Dictionary<string, string>
                    {
                        ["可运行"] = 当前.可作为标准地图运行.ToString(),
                        ["格宽"] = 当前.格宽?.ToString(System.Globalization.CultureInfo.InvariantCulture) ?? "",
                        ["格高"] = 当前.格高?.ToString(System.Globalization.CultureInfo.InvariantCulture) ?? "",
                    },
                    [汇总.添加("原始条目", 当前.原始条目)]));
        }

        汇总.写出(根目录, "战场地形图", 资源.Count, 清单);
    }

    private static void 写Smlmap(
        string 根目录,
        IReadOnlyList<战场小地图> 资源,
        List<E5资源索引项> 索引,
        List<转换数据清单项> 清单)
    {
        const string 相对路径 = "资源/地图/Smlmap.bin";
        using var 汇总 = new 二进制汇总器(相对路径);
        foreach (var 当前 in 资源)
        {
            索引.Add(
                new E5资源索引项(
                    "Smlmap.e5",
                    当前.地图号,
                    "战场小地图",
                    new Dictionary<string, string>
                    {
                        ["可运行"] = 当前.可作为标准地图运行.ToString(),
                        ["像素宽"] = 当前.像素宽?.ToString(System.Globalization.CultureInfo.InvariantCulture) ?? "",
                        ["像素高"] = 当前.像素高?.ToString(System.Globalization.CultureInfo.InvariantCulture) ?? "",
                    },
                    [汇总.添加("像素", 当前.像素)]));
        }

        汇总.写出(根目录, "战场小地图", 资源.Count, 清单);
    }

    private static void 写调色板(
        string 根目录,
        string 来源文件,
        IReadOnlyList<E5调色板> 资源,
        List<E5资源索引项> 索引,
        List<转换数据清单项> 清单)
    {
        var 相对路径 = $"资源/调色板/{Path.GetFileNameWithoutExtension(来源文件)}.bin";
        using var 汇总 = new 二进制汇总器(相对路径);
        foreach (var 当前 in 资源)
        {
            索引.Add(
                new E5资源索引项(
                    来源文件,
                    当前.调色板号,
                    "E5调色板",
                    属性(
                        ("已存颜色数", 当前.已存颜色.Count),
                        ("缺少颜色数", 当前.当前程序还会读取的缺少颜色数)),
                    [汇总.添加("B-R-G颜色", 当前.原始字节)]));
        }

        汇总.写出(根目录, "E5调色板", 资源.Count, 清单);
    }

    private static void 写Logo(
        string 根目录,
        IReadOnlyList<Logo资源> 资源,
        List<E5资源索引项> 索引,
        List<转换数据清单项> 清单)
    {
        const string 相对路径 = "资源/图片/Logo.bin";
        using var 汇总 = new 二进制汇总器(相对路径);
        foreach (var 当前 in 资源)
        {
            var 片段 = new List<E5二进制片段引用>();
            if (当前.当前程序读取)
            {
                片段.Add(汇总.添加("已存画面字节", 当前.已存画面字节));
                if (当前.多余原始尾部.Length > 0)
                {
                    片段.Add(汇总.添加("多余原始尾部", 当前.多余原始尾部));
                }
            }
            else
            {
                片段.Add(汇总.添加("当前未解释原始条目", 当前.当前未解释的完整原始条目));
            }

            索引.Add(
                new E5资源索引项(
                    "Logo.e5",
                    当前.条目号,
                    "Logo资源",
                    new Dictionary<string, string>
                    {
                        ["当前程序读取"] = 当前.当前程序读取.ToString(),
                        ["绘制宽"] = 当前.绘制宽?.ToString(System.Globalization.CultureInfo.InvariantCulture) ?? "",
                        ["绘制高"] = 当前.绘制高?.ToString(System.Globalization.CultureInfo.InvariantCulture) ?? "",
                        ["缺少尾部字节数"] = 当前.缺少尾部字节数.ToString(System.Globalization.CultureInfo.InvariantCulture),
                    },
                    片段));
        }

        汇总.写出(根目录, "Logo资源", 资源.Count, 清单);
    }

    private static void 写动画(
        string 根目录,
        string 来源文件,
        IReadOnlyList<E5动画> 资源,
        List<E5资源索引项> 索引,
        List<转换数据清单项> 清单)
    {
        var 相对路径 = $"资源/动画/{Path.GetFileNameWithoutExtension(来源文件)}.bin";
        using var 汇总 = new 二进制汇总器(相对路径);
        var 元数据 = new List<object>(资源.Count);
        for (var 编号 = 0; 编号 < 资源.Count; 编号 += 1)
        {
            var 当前 = 资源[编号];
            var 实际来源文件 = 来源文件 == "Mcall"
                ? $"Mcall{编号:D2}.e5"
                : 来源文件;
            var 片段 = new List<E5二进制片段引用>
            {
                汇总.添加("主画面像素", 当前.主画面像素),
                汇总.添加("辅助遮罩", 当前.辅助遮罩),
                汇总.添加("内置调色板", 当前.内置调色板),
            };
            索引.Add(
                new E5资源索引项(
                    实际来源文件,
                    编号,
                    "E5动画",
                    属性(
                        ("播放记录数", 当前.播放记录数),
                        ("主画面层数", 当前.主画面层数),
                        ("辅助遮罩层数", 当前.辅助遮罩层数),
                        ("内置调色板数", 当前.内置调色板数),
                        ("每步间隔毫秒", 当前.每步间隔毫秒),
                        ("帧宽", 当前.帧宽),
                        ("帧高", 当前.帧高),
                        ("整段事件号", 当前.整段音效或事件号)),
                    片段));
            元数据.Add(new
            {
                编号,
                当前.播放记录数,
                当前.主画面层数,
                当前.辅助遮罩层数,
                当前.内置调色板数,
                当前.每步间隔毫秒,
                当前.帧宽,
                当前.帧高,
                当前.整段音效或事件号,
                当前.播放记录,
            });
        }

        汇总.写出(根目录, "E5动画像素", 资源.Count, 清单);
        写Json(
            根目录,
            $"数据/动画/{Path.GetFileNameWithoutExtension(来源文件)}.json",
            "E5动画播放记录",
            资源.Count,
            元数据,
            清单);
    }

    private static Dictionary<string, string> 属性(params (string 名称, object 值)[] 属性) =>
        属性.ToDictionary(
            当前 => 当前.名称,
            当前 => Convert.ToString(当前.值, System.Globalization.CultureInfo.InvariantCulture) ?? "",
            StringComparer.Ordinal);

    private static void 写Json<T>(
        string 根目录,
        string 相对路径,
        string 数据类型,
        int? 记录数,
        T 值,
        List<转换数据清单项> 清单)
    {
        var 字节 = 模组包Json.序列化(值);
        写字节(根目录, 相对路径, 数据类型, 记录数, 字节, 清单);
    }

    private static void 写字节(
        string 根目录,
        string 相对路径,
        string 数据类型,
        int? 记录数,
        byte[] 字节,
        List<转换数据清单项> 清单)
    {
        var 完整路径 = 安全目标路径(根目录, 相对路径);
        Directory.CreateDirectory(Path.GetDirectoryName(完整路径)!);
        File.WriteAllBytes(完整路径, 字节);
        清单.Add(
            new 转换数据清单项(
                相对路径,
                数据类型,
                记录数,
                字节.LongLength,
                Convert.ToHexStringLower(SHA256.HashData(字节))));
    }

    private static string 安全目标路径(string 根目录, string 相对路径)
    {
        if (Path.IsPathRooted(相对路径)
            || 相对路径.Contains('\\', StringComparison.Ordinal)
            || 相对路径.Split('/').Any(段 => 段 is "" or "." or ".."))
        {
            throw new InvalidDataException($"不安全的MOD包相对路径：{相对路径}");
        }

        var 根 = Path.GetFullPath(根目录);
        var 目标 = Path.GetFullPath(Path.Combine(根, 相对路径.Replace('/', Path.DirectorySeparatorChar)));
        if (!目标.StartsWith($"{根}{Path.DirectorySeparatorChar}", StringComparison.OrdinalIgnoreCase))
        {
            throw new InvalidDataException($"MOD包路径越过构建目录：{相对路径}");
        }

        return 目标;
    }

    private static void 安全清理构建目录(string 构建目录, string 父目录)
    {
        var 构建 = Path.GetFullPath(构建目录);
        var 父 = Path.GetFullPath(父目录);
        if (Directory.Exists(构建)
            && 构建.StartsWith($"{父}{Path.DirectorySeparatorChar}.", StringComparison.OrdinalIgnoreCase)
            && Path.GetFileName(构建).Contains(".构建-", StringComparison.Ordinal))
        {
            Directory.Delete(构建, recursive: true);
        }
    }

    private static 导入结果<模组包清单> 失败(string 说明) =>
        new(
            null,
            [
                new 导入问题(
                    导入问题代码.引用冲突,
                    导入问题级别.错误,
                    "写出正式MOD包",
                    说明,
                    new 导入位置(),
                    处理建议: "修正输出目录或写出错误后重新生成一个新目录；禁止覆盖现有MOD包。"),
            ]);

    private sealed class 二进制汇总器(string 相对路径) : IDisposable
    {
        private readonly MemoryStream 数据 = new();

        public E5二进制片段引用 添加(string 名称, byte[] 字节)
        {
            var 偏移 = 数据.Position;
            数据.Write(字节);
            return new E5二进制片段引用(
                名称,
                相对路径,
                偏移,
                字节.Length,
                Convert.ToHexStringLower(SHA256.HashData(字节)));
        }

        public void 写出(
            string 根目录,
            string 数据类型,
            int 记录数,
            List<转换数据清单项> 清单)
        {
            写字节(根目录, 相对路径, 数据类型, 记录数, 数据.ToArray(), 清单);
        }

        public void Dispose() => 数据.Dispose();
    }
}
