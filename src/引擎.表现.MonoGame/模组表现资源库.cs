using System.Globalization;
using System.Security.Cryptography;
using 引擎.核心.模组;
using 引擎.数据.当前版本;
using 引擎.数据.模组包;
using 引擎.数据.原始格式;

namespace 引擎.表现.MonoGame;

public sealed record 战斗效果动画定义(
    int 动画值,
    string 来源文件,
    int 条目号,
    int 播放记录数,
    int 主画面层数,
    int 辅助遮罩层数,
    int 内置调色板数,
    uint 每步间隔毫秒,
    int 帧宽,
    int 帧高,
    uint 整段事件号,
    IReadOnlyList<E5动画播放记录> 播放记录);

public static class 当前版本招式动画声音规则
{
    public static bool 当前记录需要播放(int 记录号, uint 本步事件号)
    {
        var 低字节 = (int)(本步事件号 & 0xFF);
        return 记录号 == 0 ? 低字节 != 2 : 低字节 == 3;
    }

    public static int 取得音效号(uint 整段事件号) =>
        100 + (int)(整段事件号 & 0xFF);
}

internal sealed record E5动画播放元数据(
    int 编号,
    int 播放记录数,
    int 主画面层数,
    int 辅助遮罩层数,
    int 内置调色板数,
    uint 每步间隔毫秒,
    int 帧宽,
    int 帧高,
    uint 整段音效或事件号,
    IReadOnlyList<E5动画播放记录> 播放记录);

public sealed class 模组表现资源库
{
    private readonly List<E5动画播放元数据> Meff动画;
    private readonly List<E5动画播放元数据> Mcall动画;

    public 模组表现资源库(string 模组包目录)
    {
        模组包 = 只读模组包.打开(模组包目录);
        资源索引 = 模组包.读取已核对Json<E5资源索引>("数据/E5资源索引.json");
        if (资源索引.协议 != "新金庸E5资源索引/1")
        {
            throw new InvalidDataException($"不支持的E5资源索引：{资源索引.协议}");
        }

        音频视频 = 模组包.读取已核对Json<第一阶段音频视频资源清单>(
            "数据/音频视频资源清单.json");
        R人物显示 = 模组包.读取已核对Json<R人物显示规则>(
            "数据/当前版本R人物显示规则.json");
        if (R人物显示.协议 != 当前版本R人物显示规则.协议
            || R人物显示.人物R形象号.Count != 1024
            || R人物显示.动作.Count != 18)
        {
            throw new InvalidDataException("当前版本R人物显示规则不完整。");
        }

        S人物显示 = 模组包.读取已核对Json<S人物显示规则>(
            "数据/当前版本S人物显示规则.json");
        if (S人物显示.协议 != 当前版本S人物显示规则.协议
            || S人物显示.人物S特殊形象号.Count != 1024)
        {
            throw new InvalidDataException("当前版本S人物显示规则不完整。");
        }

        Meff动画 = 模组包.读取已核对Json<List<E5动画播放元数据>>(
            "数据/动画/Meff.json");
        Mcall动画 = 模组包.读取已核对Json<List<E5动画播放元数据>>(
            "数据/动画/Mcall.json");
        if (Meff动画.Count != 60 || Mcall动画.Count != 9)
        {
            throw new InvalidDataException("当前版本Meff或Mcall动画元数据不完整。");
        }
    }

    public 只读模组包 模组包 { get; }
    public E5资源索引 资源索引 { get; }
    public 第一阶段音频视频资源清单 音频视频 { get; }
    public R人物显示规则 R人物显示 { get; }
    public S人物显示规则 S人物显示 { get; }

    public 已解码画面 读取原版工具栏() =>
        WindowsDIB画面解码器.解码八位索引色(
            模组包.读取已核对资源("资源/界面/工具栏106.dib"));

    public E5资源索引项 取得资源(string 来源文件, int? 条目号)
    {
        var 结果 = 资源索引.资源.Where(
                项 => string.Equals(项.来源文件, 来源文件, StringComparison.OrdinalIgnoreCase)
                    && 项.条目号 == 条目号)
            .ToArray();
        return 结果.Length switch
        {
            1 => 结果[0],
            0 => throw new KeyNotFoundException($"没有找到资源：{来源文件}，条目{条目号?.ToString(CultureInfo.InvariantCulture) ?? "无"}。"),
            _ => throw new InvalidDataException($"资源索引重复：{来源文件}，条目{条目号?.ToString(CultureInfo.InvariantCulture) ?? "无"}。"),
        };
    }

    public byte[] 读取片段(E5资源索引项 资源, string 名称)
    {
        var 片段 = 资源.二进制片段.SingleOrDefault(
            项 => string.Equals(项.名称, 名称, StringComparison.Ordinal))
            ?? throw new KeyNotFoundException(
                $"资源{资源.来源文件}/{资源.条目号}没有片段“{名称}”。");
        var 文件 = 模组包.读取已核对资源(片段.相对路径);
        if (片段.文件内偏移 < 0
            || 片段.字节数 < 0
            || 片段.文件内偏移 + 片段.字节数 > 文件.LongLength)
        {
            throw new InvalidDataException(
                $"资源片段越界：{资源.来源文件}/{资源.条目号}/{名称}。");
        }

        var 结果 = 文件.AsSpan((int)片段.文件内偏移, 片段.字节数).ToArray();
        var 摘要 = Convert.ToHexStringLower(SHA256.HashData(结果));
        if (!string.Equals(摘要, 片段.SHA256, StringComparison.Ordinal))
        {
            throw new InvalidDataException(
                $"资源片段摘要不符：{资源.来源文件}/{资源.条目号}/{名称}。");
        }

        return 结果;
    }

    public static int 读取整数属性(E5资源索引项 资源, string 名称)
    {
        if (!资源.属性.TryGetValue(名称, out var 文本)
            || !int.TryParse(文本, NumberStyles.Integer, CultureInfo.InvariantCulture, out var 值))
        {
            throw new InvalidDataException(
                $"资源{资源.来源文件}/{资源.条目号}缺少整数属性“{名称}”。");
        }

        return 值;
    }

    public 已解码画面 读取战场底图(int 地图号)
    {
        var HM = 取得资源($"HM{地图号:D2}.E5", null);
        var 调色板资源 = 取得资源("Spalet.e5", 地图号);
        var 调色板 = 索引色画面解码器.解码调色板(
            读取片段(调色板资源, "B-R-G颜色"));
        return 索引色画面解码器.拼合战场图块(
            读取整数属性(HM, "格宽"),
            读取整数属性(HM, "格高"),
            读取整数属性(HM, "图块边长"),
            读取片段(HM, "图块像素"),
            调色板);
    }

    public 像素颜色 读取战场调色板颜色(int 地图号, int 颜色号)
    {
        var 调色板资源 = 取得资源("Spalet.e5", 地图号);
        var 调色板 = 索引色画面解码器.解码调色板(
            读取片段(调色板资源, "B-R-G颜色"));
        if (颜色号 < 0 || 颜色号 >= 调色板.Count)
        {
            throw new InvalidDataException(
                $"战场{地图号}的调色板没有颜色号{颜色号}。");
        }

        return 调色板[颜色号];
    }

    public 已解码画面 读取战斗人物头像(int 人物号, int 地图号)
    {
        if (人物号 < 0 || 人物号 >= 模组包.DATA.人物.Count)
        {
            throw new ArgumentOutOfRangeException(nameof(人物号));
        }

        var 头像号 = 模组包.DATA.人物[人物号].头像号;
        var Face条目号 = 头像号 == 0 ? 0 : 头像号 + 7;
        var 头像 = 取得资源("Face.e5", Face条目号);
        var 调色板资源 = 取得资源("Spalet.e5", 地图号);
        return 索引色画面解码器.解码普通画面(
            读取整数属性(头像, "帧宽"),
            读取整数属性(头像, "帧高"),
            读取片段(头像, "帧像素"),
            索引色画面解码器.解码调色板(读取片段(调色板资源, "B-R-G颜色")),
            true);
    }

    public 已解码画面 读取R背景(int 画面号)
    {
        var 背景 = 取得资源("MMAP.E5", 画面号);
        var 调色板资源 = 取得资源("Pmpalet.e5", 画面号);
        return 索引色画面解码器.解码普通画面(
            读取整数属性(背景, "宽"),
            读取整数属性(背景, "高"),
            读取片段(背景, "已存画面字节"),
            索引色画面解码器.解码调色板(读取片段(调色板资源, "B-R-G颜色")),
            false);
    }

    public bool[] 读取R场景阻挡(int 原场景号)
    {
        var 实际号 = 原场景号 is >= 0 and < 166 ? 原场景号 : 0;
        var 资源 = 取得资源("Pmap.e5", 实际号);
        var 字节 = 读取片段(资源, "头与格值");
        if (字节.Length != 20016)
        {
            throw new InvalidDataException($"Pmap第{实际号}项长度不是20016。");
        }

        var 结果 = new bool[10000];
        for (var i = 0; i < 结果.Length; i += 1)
        {
            var 值 = System.Buffers.Binary.BinaryPrimitives.ReadUInt16LittleEndian(
                字节.AsSpan(16 + i * 2, 2));
            结果[i] = (值 & 0xFF00) == 0xF000;
        }

        return 结果;
    }

    public 已解码画面 读取R人物帧(
        int 人物号,
        int 朝向,
        int 动作号,
        int 动画步,
        int 调色板号)
    {
        if (人物号 < 0 || 人物号 >= R人物显示.人物R形象号.Count)
        {
            throw new ArgumentOutOfRangeException(nameof(人物号));
        }

        var 动作 = R人物显示.动作.SingleOrDefault(项 => 项.动作号 == 动作号)
            ?? throw new InvalidDataException($"R人物动作{动作号}没有当前版本规则。");
        if (动作.物理帧序列.Count == 0)
        {
            throw new InvalidDataException($"R人物动作{动作号}没有物理帧。");
        }

        var 形象号 = R人物显示.人物R形象号[人物号];
        var 归一朝向 = ((朝向 % 4) + 4) % 4;
        var 使用原图A = 归一朝向 is 1 or 2;
        var 条目号 = checked(形象号 * 2 + (使用原图A ? 0 : 1));
        var 帧号 = 动作.物理帧序列[Math.Abs(动画步) % 动作.物理帧序列.Count];
        var 画面 = 读取分帧图片(
            "PMAPOBJ.E5",
            条目号,
            帧号,
            "Pmpalet.e5",
            调色板号,
            true);
        return 归一朝向 is 1 or 3 ? 水平翻转(画面) : 画面;
    }

    public 已解码画面 读取战场人物待机帧(
        int 人物号,
        int 职业号,
        int 阵营槽,
        int 朝向,
        int 动画步,
        int 调色板号)
    {
        if (人物号 < 0 || 人物号 >= S人物显示.人物S特殊形象号.Count)
        {
            throw new ArgumentOutOfRangeException(nameof(人物号));
        }

        var 条目号 = 当前版本S人物显示规则.计算UNIT条目号(
            S人物显示.人物S特殊形象号[人物号],
            职业号,
            阵营槽);
        var 归一朝向 = ((朝向 % 4) + 4) % 4;
        var 帧号 = 归一朝向 switch
        {
            0 => 2 + Math.Abs(动画步) % 2,
            2 => Math.Abs(动画步) % 2,
            _ => 4 + Math.Abs(动画步) % 2,
        };
        var 资源 = 取得资源("UNIT_MOV.E5", 条目号);
        var 帧数 = 读取整数属性(资源, "帧数");
        if (帧号 >= 帧数)
        {
            帧号 = Math.Min(帧数 - 1, 归一朝向 == 0 ? 2 : 0);
        }

        var 画面 = 读取分帧图片(
            "UNIT_MOV.E5",
            条目号,
            帧号,
            "Spalet.e5",
            调色板号,
            true);
        return 归一朝向 == 3 ? 水平翻转(画面) : 画面;
    }

    public 已解码画面 读取物品图标(int 物品号, int 调色板号) =>
        读取分帧图片(
            "ITEM.E5",
            物品号,
            0,
            "Spalet.e5",
            调色板号,
            true);

    public 已解码画面 读取战场人物攻击帧(
        int 人物号,
        int 职业号,
        int 阵营槽,
        int 朝向,
        int 动画步,
        int 调色板号)
    {
        if (人物号 < 0 || 人物号 >= S人物显示.人物S特殊形象号.Count)
        {
            throw new ArgumentOutOfRangeException(nameof(人物号));
        }

        var 条目号 = 当前版本S人物显示规则.计算UNIT条目号(
            S人物显示.人物S特殊形象号[人物号],
            职业号,
            阵营槽);
        var 归一朝向 = ((朝向 % 4) + 4) % 4;
        var 帧号 = 归一朝向 switch
        {
            0 => 4 + Math.Abs(动画步) % 4,
            2 => Math.Abs(动画步) % 4,
            _ => 8 + Math.Abs(动画步) % 4,
        };
        var 画面 = 读取分帧图片(
            "UNIT_ATK.E5",
            条目号,
            帧号,
            "Spalet.e5",
            调色板号,
            true);
        return 归一朝向 == 3 ? 水平翻转(画面) : 画面;
    }

    public 已解码画面 读取战场人物移动状态帧(
        int 人物号,
        int 职业号,
        int 阵营槽,
        int 帧号,
        int 调色板号,
        bool 需要水平翻转 = false)
    {
        if (人物号 < 0 || 人物号 >= S人物显示.人物S特殊形象号.Count)
        {
            throw new ArgumentOutOfRangeException(nameof(人物号));
        }

        var 条目号 = 当前版本S人物显示规则.计算UNIT条目号(
            S人物显示.人物S特殊形象号[人物号],
            职业号,
            阵营槽);
        var 资源 = 取得资源("UNIT_MOV.E5", 条目号);
        var 帧数 = 读取整数属性(资源, "帧数");
        if (帧号 < 0 || 帧号 >= 帧数)
        {
            throw new InvalidDataException($"UNIT_MOV条目{条目号}没有第{帧号}帧（共{帧数}帧）。");
        }

        var 画面 = 读取分帧图片(
            "UNIT_MOV.E5",
            条目号,
            帧号,
            "Spalet.e5",
            调色板号,
            true);
        return 需要水平翻转 ? 水平翻转(画面) : 画面;
    }

    public 已解码画面 读取战场人物特殊帧(
        int 人物号,
        int 职业号,
        int 阵营槽,
        int 朝向,
        int 帧号,
        int 调色板号,
        bool 需要水平翻转 = false)
    {
        if (人物号 < 0 || 人物号 >= S人物显示.人物S特殊形象号.Count)
        {
            throw new ArgumentOutOfRangeException(nameof(人物号));
        }

        var 条目号 = 当前版本S人物显示规则.计算UNIT条目号(
            S人物显示.人物S特殊形象号[人物号],
            职业号,
            阵营槽);
        var 画面 = 读取分帧图片(
            "UNIT_SPC.E5",
            条目号,
            帧号,
            "Spalet.e5",
            调色板号,
            true);
        return 需要水平翻转 ? 水平翻转(画面) : 画面;
    }

    private static 已解码画面 水平翻转(已解码画面 原图)
    {
        var 像素 = new 像素颜色[checked(原图.宽 * 原图.高)];
        for (var y = 0; y < 原图.高; y += 1)
        {
            for (var x = 0; x < 原图.宽; x += 1)
            {
                像素[y * 原图.宽 + x] = 原图.像素[y * 原图.宽 + 原图.宽 - 1 - x];
            }
        }

        return new 已解码画面(原图.宽, 原图.高, 像素);
    }

    public 已解码画面 读取Logo画面(int 画面号)
    {
        var 调色板号 = 画面号 switch
        {
            >= 0 and <= 4 => 0,
            6 => 1,
            7 => 2,
            12 => 3,
            _ => throw new InvalidDataException(
                $"Logo画面{画面号}没有经过当前程序读取链核对，不能猜调色板。"),
        };
        var 画面 = 取得资源("Logo.e5", 画面号);
        var 调色板 = 取得资源("Logo_p.e5", 调色板号);
        return 索引色画面解码器.解码普通画面(
            读取整数属性(画面, "绘制宽"),
            读取整数属性(画面, "绘制高"),
            读取片段(画面, "已存画面字节"),
            索引色画面解码器.解码调色板(读取片段(调色板, "B-R-G颜色")),
            false);
    }

    public 已解码画面 读取分帧图片(
        string 来源文件,
        int 条目号,
        int 帧号,
        string 调色板文件,
        int 调色板号,
        bool 零号透明)
    {
        var 资源 = 取得资源(来源文件, 条目号);
        var 宽 = 读取整数属性(资源, "帧宽");
        var 高 = 读取整数属性(资源, "帧高");
        var 帧数 = 读取整数属性(资源, "帧数");
        if (帧号 < 0 || 帧号 >= 帧数)
        {
            throw new ArgumentOutOfRangeException(nameof(帧号));
        }

        var 全部帧 = 读取片段(资源, "帧像素");
        var 单帧字节数 = checked(宽 * 高);
        var 当前帧 = 全部帧.AsSpan(帧号 * 单帧字节数, 单帧字节数).ToArray();
        var 调色板 = 取得资源(调色板文件, 调色板号);
        return 索引色画面解码器.解码普通画面(
            宽,
            高,
            当前帧,
            索引色画面解码器.解码调色板(读取片段(调色板, "B-R-G颜色")),
            零号透明);
    }

    public 已解码画面 读取动画主画面(
        string 来源文件,
        int 条目号,
        int 主画面层号,
        int 备用战场调色板号)
    {
        var 资源 = 取得资源(来源文件, 条目号);
        var 宽 = 读取整数属性(资源, "帧宽");
        var 高 = 读取整数属性(资源, "帧高");
        var 层数 = 读取整数属性(资源, "主画面层数");
        if (主画面层号 < 0 || 主画面层号 >= 层数)
        {
            throw new ArgumentOutOfRangeException(nameof(主画面层号));
        }

        var 全部层 = 读取片段(资源, "主画面像素");
        var 单层字节数 = checked(宽 * 高);
        var 当前层 = 全部层.AsSpan(主画面层号 * 单层字节数, 单层字节数).ToArray();
        var 内置调色板 = 读取片段(资源, "内置调色板");
        var 使用内置调色板 = 内置调色板.Length >= 768;
        var 调色板字节 = 使用内置调色板
            ? 内置调色板[..768]
            : 读取片段(取得资源("Spalet.e5", 备用战场调色板号), "B-R-G颜色");
        return 索引色画面解码器.解码普通画面(
            宽,
            高,
            当前层,
            索引色画面解码器.解码调色板(调色板字节, 使用内置调色板),
            true);
    }

    public 战斗效果动画定义 取得战斗效果动画(int 动画值)
    {
        E5动画播放元数据 元数据;
        string 来源文件;
        int 条目号;
        if (动画值 is >= 0 and <= 59)
        {
            元数据 = Meff动画[动画值];
            来源文件 = "Meff.e5";
            条目号 = 动画值;
        }
        else if (动画值 is >= 100 and <= 108)
        {
            条目号 = 动画值 - 100;
            元数据 = Mcall动画[条目号];
            来源文件 = $"Mcall{条目号:D2}.e5";
        }
        else
        {
            throw new InvalidDataException($"动画值{动画值}没有对应的Meff或Mcall资源。");
        }

        if (元数据.编号 != 条目号
            || 元数据.播放记录数 != 元数据.播放记录.Count
            || 元数据.每步间隔毫秒 == 0
            || 元数据.每步间隔毫秒 % 50 != 0)
        {
            throw new InvalidDataException($"动画值{动画值}的播放元数据不完整。");
        }

        return new 战斗效果动画定义(
            动画值,
            来源文件,
            条目号,
            元数据.播放记录数,
            元数据.主画面层数,
            元数据.辅助遮罩层数,
            元数据.内置调色板数,
            元数据.每步间隔毫秒,
            元数据.帧宽,
            元数据.帧高,
            元数据.整段音效或事件号,
            元数据.播放记录);
    }

    public 已解码画面 读取战斗效果帧(
        战斗效果动画定义 动画,
        E5动画播放记录 记录,
        int 战场调色板号)
    {
        var 主画面 = 读取动画主画面(
            动画.来源文件,
            动画.条目号,
            记录.主画面层号,
            战场调色板号);
        if (记录.使用遮罩混合)
        {
            if (记录.辅助遮罩层号 >= 动画.辅助遮罩层数)
            {
                throw new InvalidDataException(
                    $"动画值{动画.动画值}引用了不存在的辅助遮罩{记录.辅助遮罩层号}。");
            }

            var 资源 = 取得资源(动画.来源文件, 动画.条目号);
            var 全部遮罩 = 读取片段(资源, "辅助遮罩");
            var 单层字节数 = checked(动画.帧宽 * 动画.帧高);
            var 遮罩 = 全部遮罩.AsSpan(
                记录.辅助遮罩层号 * 单层字节数,
                单层字节数);
            return 应用独立遮罩混合(主画面, 遮罩, 记录.混合强度);
        }

        return 应用无独立遮罩混合(主画面, 记录.辅助遮罩层号, 记录.混合强度);
    }

    private static 已解码画面 应用无独立遮罩混合(
        已解码画面 主画面,
        int 混合基数,
        int 混合强度)
    {
        if (混合基数 == 16 && 混合强度 == 16)
        {
            return 主画面;
        }

        var 像素 = new 像素颜色[主画面.像素.Count];
        for (var i = 0; i < 像素.Length; i += 1)
        {
            var 当前 = 主画面.像素[i];
            if (当前.透明度 == 0)
            {
                像素[i] = 当前;
                continue;
            }

            var 平均四位亮度 = (当前.红 / 16 + 当前.绿 / 16 + 当前.蓝 / 16) / 3;
            var 背景权重 = Math.Clamp(
                ((256 - 混合强度 * 平均四位亮度) * 混合基数) >> 4,
                0,
                256);
            var 源透明度 = 256 - 背景权重;
            if (源透明度 <= 0)
            {
                像素[i] = 当前 with { 透明度 = 0 };
                continue;
            }

            var 主图权重 = 256 - (((16 - 混合强度) * 背景权重) >> 4);
            byte 调整(byte 分量) => (byte)Math.Clamp(
                分量 * 主图权重 / 源透明度,
                0,
                255);
            像素[i] = new 像素颜色(
                调整(当前.红),
                调整(当前.绿),
                调整(当前.蓝),
                (byte)Math.Clamp(源透明度 * 255 / 256, 0, 255));
        }

        return new 已解码画面(主画面.宽, 主画面.高, 像素);
    }

    private static 已解码画面 应用独立遮罩混合(
        已解码画面 主画面,
        ReadOnlySpan<byte> 遮罩,
        int 混合强度)
    {
        if (遮罩.Length != 主画面.像素.Count)
        {
            throw new InvalidDataException("招式动画辅助遮罩与主画面尺寸不同。");
        }

        var 像素 = new 像素颜色[主画面.像素.Count];
        for (var i = 0; i < 像素.Length; i += 1)
        {
            var 当前 = 主画面.像素[i];
            if (当前.透明度 == 0)
            {
                像素[i] = 当前;
                continue;
            }

            var 遮罩值 = 遮罩[i];
            if (遮罩值 == byte.MaxValue)
            {
                像素[i] = 当前;
                continue;
            }

            var 平均四位亮度 = (当前.红 / 16 + 当前.绿 / 16 + 当前.蓝 / 16) / 3;
            var 背景权重 = Math.Clamp(
                ((256 - 混合强度 * 平均四位亮度) * (256 - 遮罩值)) >> 8,
                0,
                256);
            var 源透明度 = 256 - 背景权重;
            if (源透明度 <= 0)
            {
                像素[i] = new 像素颜色(当前.红, 当前.绿, 当前.蓝, 0);
                continue;
            }

            var 主图权重 = 256 - (((16 - 混合强度) * 背景权重) >> 4);
            byte 调整(byte 分量) => (byte)Math.Clamp(
                分量 * 主图权重 / 源透明度,
                0,
                255);
            像素[i] = new 像素颜色(
                调整(当前.红),
                调整(当前.绿),
                调整(当前.蓝),
                (byte)Math.Clamp(源透明度 * 255 / 256, 0, 255));
        }

        return new 已解码画面(主画面.宽, 主画面.高, 像素);
    }

    public 已解码画面 读取归档Font字模(int 字模号)
    {
        var 表 = 模组包.读取已核对Json<Font字模表>("数据/Font字模.json");
        var 字模 = 表.字模.SingleOrDefault(项 => 项.字模号 == 字模号)
            ?? throw new KeyNotFoundException($"Font.e5没有字模{字模号}。");
        return 索引色画面解码器.解码单色字模(字模);
    }

    public string 取得已核对文件路径(string 相对路径) =>
        模组包.取得已核对资源路径(相对路径);
}
