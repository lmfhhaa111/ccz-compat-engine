using System.Buffers.Binary;
using System.Security.Cryptography;
using System.Text;
using 引擎.核心.模组;
using 引擎.核心.状态;
using 引擎.数据;
using 引擎.数据.模组包;

namespace 引擎.核心.存档;

public static class 新引擎存档协议
{
    public const string 协议 = "曹操传兼容引擎存档/1";
    public const string 扩展名 = ".cczsave";
    public static ReadOnlySpan<byte> 文件头 => "CCZSAVE1"u8;
    public const int 完整性摘要字节数 = 32;
}

public sealed record 新引擎存档头(
    string 协议,
    int 格式主版本,
    int 格式次版本,
    string 引擎版本,
    string MOD包摘要,
    string 原始文件清单摘要,
    string 兼容规则版本,
    Guid 本局ID,
    Guid 存档ID,
    Guid? 父存档ID,
    DateTimeOffset 创建时间,
    long 游戏内时间格,
    string 保存原因,
    string 玩家备注,
    long 运行状态字节数,
    string 运行状态SHA256,
    游戏状态摘要 状态摘要);

public static class 新引擎存档写入器
{
    public static 存档写出结果 保存(
        游戏状态 当前状态,
        只读模组包 模组,
        string 存档目录,
        Guid? 父存档ID,
        string 保存原因,
        string 玩家备注,
        DateTimeOffset 创建时间,
        Guid 存档ID)
    {
        ArgumentNullException.ThrowIfNull(当前状态);
        ArgumentNullException.ThrowIfNull(模组);
        ArgumentException.ThrowIfNullOrWhiteSpace(保存原因);
        if (存档ID == Guid.Empty)
        {
            throw new ArgumentException("存档ID不能是空GUID。", nameof(存档ID));
        }

        游戏状态核对器.核对(当前状态, 模组);
        游戏状态核对器.核对可保存边界(当前状态);
        var 状态字节 = 模组包Json.序列化(当前状态);
        var 快照 = 模组包Json.反序列化<游戏状态>(状态字节);
        游戏状态核对器.核对(快照, 模组);
        var 快照差异 = 游戏状态比较器.比较(当前状态, 快照);
        if (!快照差异.完全一致)
        {
            throw new InvalidDataException(
                $"运行状态无法无损序列化，第一处差异：{快照差异.差异[0].字段路径}");
        }

        var 状态摘要 = 游戏状态比较器.生成摘要(快照);
        var 头 = new 新引擎存档头(
            新引擎存档协议.协议,
            快照.身份与版本.存档格式主版本,
            快照.身份与版本.存档格式次版本,
            快照.身份与版本.引擎版本,
            快照.身份与版本.MOD包摘要,
            快照.身份与版本.原始文件清单摘要,
            快照.身份与版本.兼容规则版本,
            快照.身份与版本.本局ID,
            存档ID,
            父存档ID,
            创建时间,
            快照.游戏时钟.累计兼容时间格,
            保存原因,
            玩家备注 ?? "",
            状态字节.LongLength,
            状态摘要.状态SHA256,
            状态摘要);
        var 完整存档 = 组成存档(头, 状态字节);
        var 目录 = Path.GetFullPath(存档目录);
        Directory.CreateDirectory(目录);
        var 文件名 = $"{创建时间.UtcDateTime:yyyyMMddTHHmmssfffZ}_{存档ID:N}{新引擎存档协议.扩展名}";
        var 最终路径 = 安全文件路径(目录, 文件名);
        var 未完成路径 = $"{最终路径}.未完成";
        if (File.Exists(最终路径) || File.Exists(未完成路径))
        {
            throw new IOException($"存档目标已经存在，拒绝覆盖：{文件名}");
        }

        using (var 文件 = new FileStream(
                   未完成路径,
                   FileMode.CreateNew,
                   FileAccess.Write,
                   FileShare.None,
                   64 * 1024,
                   FileOptions.WriteThrough))
        {
            文件.Write(完整存档);
            文件.Flush(flushToDisk: true);
        }

        var 回读 = 新引擎存档读取器.尝试读取(未完成路径, 模组);
        if (!回读.成功)
        {
            throw new IOException(
                $"存档回读核对失败，未完成文件已保留：{回读.错误!.阶段}/{回读.错误.说明}");
        }

        if (!string.Equals(
                回读.头!.运行状态SHA256,
                头.运行状态SHA256,
                StringComparison.Ordinal))
        {
            throw new IOException("存档回读摘要与写入前摘要不一致，未完成文件已保留。");
        }

        File.Move(未完成路径, 最终路径);
        return new 存档写出结果(最终路径, 头, new FileInfo(最终路径).Length);
    }

    private static byte[] 组成存档(新引擎存档头 头, byte[] 状态字节)
    {
        var 头字节 = 模组包Json.序列化(头);
        using var 流 = new MemoryStream(
            新引擎存档协议.文件头.Length
            + sizeof(int)
            + 头字节.Length
            + sizeof(long)
            + 状态字节.Length
            + 新引擎存档协议.完整性摘要字节数);
        流.Write(新引擎存档协议.文件头);
        Span<byte> 整数 = stackalloc byte[sizeof(long)];
        BinaryPrimitives.WriteInt32LittleEndian(整数[..sizeof(int)], 头字节.Length);
        流.Write(整数[..sizeof(int)]);
        流.Write(头字节);
        BinaryPrimitives.WriteInt64LittleEndian(整数, 状态字节.LongLength);
        流.Write(整数);
        流.Write(状态字节);
        var 正文 = 流.ToArray();
        流.Write(SHA256.HashData(正文));
        return 流.ToArray();
    }

    private static string 安全文件路径(string 目录, string 文件名)
    {
        if (文件名.IndexOfAny(Path.GetInvalidFileNameChars()) >= 0
            || 文件名.Contains(Path.DirectorySeparatorChar)
            || 文件名.Contains(Path.AltDirectorySeparatorChar))
        {
            throw new InvalidDataException($"不安全的存档文件名：{文件名}");
        }

        var 目标 = Path.GetFullPath(Path.Combine(目录, 文件名));
        if (!目标.StartsWith($"{目录}{Path.DirectorySeparatorChar}", StringComparison.OrdinalIgnoreCase))
        {
            throw new InvalidDataException($"存档文件越过目标目录：{文件名}");
        }

        return 目标;
    }
}

public static class 新引擎存档读取器
{
    private const int 最大头部字节数 = 1024 * 1024;

    public static 新引擎存档头 读取头部(string 存档路径)
    {
        using var 文件 = File.OpenRead(存档路径);
        Span<byte> 固定头 = stackalloc byte[新引擎存档协议.文件头.Length + sizeof(int)];
        文件.ReadExactly(固定头);
        if (!固定头[..新引擎存档协议.文件头.Length].SequenceEqual(新引擎存档协议.文件头))
        {
            throw new InvalidDataException("文件头不是CCZSAVE1。");
        }

        var 头长度 = BinaryPrimitives.ReadInt32LittleEndian(
            固定头[新引擎存档协议.文件头.Length..]);
        if (头长度 is <= 0 or > 最大头部字节数)
        {
            throw new InvalidDataException($"存档头部长度不合法：{头长度}");
        }

        var 头字节 = new byte[头长度];
        文件.ReadExactly(头字节);
        return 模组包Json.反序列化<新引擎存档头>(头字节);
    }

    public static 存档读取结果 尝试读取(string 存档路径, 只读模组包 模组)
    {
        try
        {
            var 数据 = File.ReadAllBytes(存档路径);
            var (头, 状态字节) = 拆开并核对容器(数据);
            核对头部身份(头, 模组.身份);
            var 状态摘要 = Convert.ToHexStringLower(SHA256.HashData(状态字节));
            if (状态字节.LongLength != 头.运行状态字节数)
            {
                throw 错误(
                    "完整性",
                    "头部.运行状态字节数",
                    头.运行状态字节数.ToString(System.Globalization.CultureInfo.InvariantCulture),
                    状态字节.LongLength.ToString(System.Globalization.CultureInfo.InvariantCulture));
            }

            if (!string.Equals(状态摘要, 头.运行状态SHA256, StringComparison.Ordinal))
            {
                throw 错误("完整性", "头部.运行状态SHA256", 头.运行状态SHA256, 状态摘要);
            }

            var 原始状态 = 模组包Json.反序列化<游戏状态>(状态字节);
            var 实际摘要 = 游戏状态比较器.生成摘要(原始状态);
            if (!string.Equals(实际摘要.状态SHA256, 头.状态摘要.状态SHA256, StringComparison.Ordinal))
            {
                throw 错误(
                    "状态摘要",
                    "头部.状态摘要.状态SHA256",
                    头.状态摘要.状态SHA256,
                    实际摘要.状态SHA256);
            }

            var 状态 = 升级并接管存档状态(原始状态, 模组.身份);
            游戏状态核对器.核对(状态, 模组);
            return new 存档读取结果(头, 状态, null);
        }
        catch (存档核对异常 异常)
        {
            return 失败(存档路径, 异常.阶段, 异常.Message, 异常.字段路径, 异常.期望值, 异常.实际值);
        }
        catch (游戏状态核对异常 异常)
        {
            return 失败(
                存档路径,
                "运行状态一致性",
                异常.Message,
                异常.字段路径,
                异常.期望值,
                异常.实际值);
        }
        catch (Exception 异常) when (
            异常 is IOException
            or UnauthorizedAccessException
            or InvalidDataException
            or System.Text.Json.JsonException
            or EndOfStreamException)
        {
            return 失败(存档路径, "读取或解码", 异常.Message);
        }
    }

    private static 游戏状态 升级并接管存档状态(
        游戏状态 状态,
        只读模组包身份 当前模组)
    {
        if (状态.身份与版本.存档格式次版本 < 3)
        {
            if (状态.全局剧情.布尔变量.Length != 新游戏状态工厂.局部布尔变量数)
            {
                throw new InvalidDataException(
                    $"旧存档布尔变量长度应为{新游戏状态工厂.局部布尔变量数}，"
                    + $"实际为{状态.全局剧情.布尔变量.Length}。");
            }

            var 布尔变量 = new bool[新游戏状态工厂.布尔变量数];
            状态.全局剧情.布尔变量.CopyTo(布尔变量, 0);
            var 保留兼容状态 = new List<命名整数状态>();
            foreach (var 项 in 状态.全局剧情.全局兼容状态)
            {
                if (尝试读取旧布尔变量编号(项.名称, out var 编号)
                    && 编号 >= 0
                    && 编号 < 布尔变量.Length)
                {
                    布尔变量[编号] = 项.值 != 0;
                    continue;
                }

                保留兼容状态.Add(项);
            }

            状态 = 状态 with
            {
                全局剧情 = 状态.全局剧情 with
                {
                    布尔变量 = 布尔变量,
                    全局兼容状态 = 保留兼容状态,
                },
            };
        }

        if (状态.身份与版本.存档格式次版本 < 4)
        {
            状态 = 状态 with
            {
                战场 = 状态.战场 with
                {
                    单位 = 状态.战场.单位
                        .Select(项 => 项 with { 原版行动序号 = byte.MaxValue })
                        .ToArray(),
                    敌方行动调度 = 敌方行动调度状态.空,
                },
            };
        }

        if (状态.身份与版本.存档格式次版本 < 5)
        {
            // 1.4及以前虽然JSON字段名叫“AI目标人物号”，保存的也确实是
            // 0x4E参数中的静态人物号；原版单位+8实际需要战场记录号。
            // 这里利用存档内完整战场单位表做一次明确转换，不靠数值碰巧相等。
            var 原单位 = 状态.战场.单位.ToArray();
            var 新单位 = new 战场单位状态[原单位.Length];
            for (var i = 0; i < 原单位.Length; i += 1)
            {
                var 当前 = 原单位[i];
                if (当前.AI目标记录号 is not int 旧静态人物号)
                {
                    新单位[i] = 当前;
                    continue;
                }

                var 匹配记录 = 原单位
                    .Where(项 => 项.静态人物号 == 旧静态人物号)
                    .Select(项 => 项.记录号)
                    .Distinct()
                    .ToArray();
                if (匹配记录.Length != 1)
                {
                    throw new InvalidDataException(
                        $"旧存档战场记录{当前.记录号}的AI目标人物{旧静态人物号}"
                        + $"对应{匹配记录.Length}条战场记录，不能安全迁移为原版+8目标记录号。");
                }

                新单位[i] = 当前 with { AI目标记录号 = 匹配记录[0] };
            }

            状态 = 状态 with
            {
                战场 = 状态.战场 with { 单位 = 新单位 },
            };
        }

        if (状态.身份与版本.存档格式次版本 < 6)
        {
            // 1.5及以前没有序列化人物的五维WORD功勋。这里明确补0，
            // 不依赖JSON反序列化对新增init属性的默认行为。
            状态 = 状态 with
            {
                队伍与人物 = 状态.队伍与人物 with
                {
                    人物 = 状态.队伍与人物.人物
                        .Select(项 => 项 with { 五维功勋 = [0, 0, 0, 0, 0] })
                        .ToArray(),
                },
            };
        }

        if (状态.身份与版本.存档格式次版本 < 7)
        {
            // 1.6及以前把原版BYTE宽度的长期MP误当成WORD，
            // 且把长期HP限制到65535。HP的旧数值可以无损扩展为long；
            // MP必须按原版写BYTE语义保留低八位。
            状态 = 状态 with
            {
                队伍与人物 = 状态.队伍与人物 with
                {
                    人物 = 状态.队伍与人物.人物
                        .Select(项 => 项 with { 长期MP = unchecked((byte)项.长期MP) })
                        .ToArray(),
                },
            };
        }

        if (状态.身份与版本.存档格式次版本 < 8)
        {
            // 1.7及以前把SP保存在战场记录上。同一静态人物的
            // 多条记录只有数值完全一致时才能无损升级；冲突时不猜任何一条。
            var 人物 = 状态.队伍与人物.人物.ToArray();
            foreach (var 分组 in 状态.战场.单位.GroupBy(项 => 项.静态人物号))
            {
                var 值 = 分组.Select(项 => 项.SP).Distinct().ToArray();
                if (值.Length != 1)
                {
                    var 明细 = string.Join(", ", 分组.Select(项 => $"记录{项.记录号}={项.SP}"));
                    throw new InvalidDataException(
                        $"旧存档人物{分组.Key}的多条战场记录SP冲突（{明细}），"
                        + "不能安全迁移为原版共享SP。");
                }

                var 位置 = Array.FindIndex(人物, 项 => 项.静态人物号 == 分组.Key);
                if (位置 < 0)
                {
                    throw new InvalidDataException($"旧存档战场记录引用了不存在的人物{分组.Key}。");
                }
                人物[位置] = 人物[位置] with { SP = unchecked((byte)值[0]) };
            }

            var 队伍与人物 = 状态.队伍与人物 with { 人物 = 人物 };
            状态 = 状态 with
            {
                队伍与人物 = 队伍与人物,
                战场 = 状态.战场 with
                {
                    单位 = 人物共享SP规则.投影到战场(队伍与人物, 状态.战场.单位),
                },
            };
        }

        if (状态.身份与版本.存档格式次版本 < 9)
        {
            // 1.8及以前把原始阵营3始终存成“援军”，再由二分阵营函数
            // 固定与敌军合并。新状态明确保存0x004DBF80开关；旧存档没有该字段，
            // 原版默认值为0，因此要把所有现有单位按原始分类重新归并。
            状态 = 战场阵营关系.写入敌军援军互相攻击值(状态, 0);
        }

        // MOD包摘要会随着重新导入、补收画面或音效而变化。只要兼容规则版本
        // 已经确认相同，运行状态就可以交给当前转换包继续使用。接管以后更新
        // 身份来源，使下一份存档自然记录当前包，而不是永远携带旧包摘要。
        return 状态 with
        {
            身份与版本 = 状态.身份与版本 with
            {
                存档格式次版本 = 新游戏状态工厂.存档格式次版本,
                引擎版本 = 引擎版本.当前版本,
                MOD包摘要 = 当前模组.MOD包摘要,
                原始文件清单摘要 = 当前模组.原始文件清单摘要,
                兼容规则版本 = 当前模组.兼容规则版本,
            },
        };
    }

    private static bool 尝试读取旧布尔变量编号(string 名称, out int 编号)
    {
        const string 前缀 = "布尔变量:";
        编号 = -1;
        return 名称.StartsWith(前缀, StringComparison.Ordinal)
            && int.TryParse(
                名称.AsSpan(前缀.Length),
                System.Globalization.NumberStyles.None,
                System.Globalization.CultureInfo.InvariantCulture,
                out 编号);
    }

    private static (新引擎存档头 头, byte[] 状态字节) 拆开并核对容器(byte[] 数据)
    {
        var 最小长度 = 新引擎存档协议.文件头.Length
            + sizeof(int)
            + 1
            + sizeof(long)
            + 新引擎存档协议.完整性摘要字节数;
        if (数据.Length < 最小长度)
        {
            throw 错误(
                "容器",
                "文件长度",
                $"至少{最小长度}",
                数据.Length.ToString(System.Globalization.CultureInfo.InvariantCulture));
        }

        var 正文长度 = 数据.Length - 新引擎存档协议.完整性摘要字节数;
        var 实际容器摘要 = SHA256.HashData(数据.AsSpan(0, 正文长度));
        if (!实际容器摘要.AsSpan().SequenceEqual(数据.AsSpan(正文长度)))
        {
            throw 错误("容器", "整个存档SHA256", "与正文匹配", "不匹配");
        }

        var 游标 = 0;
        if (!数据.AsSpan(游标, 新引擎存档协议.文件头.Length).SequenceEqual(新引擎存档协议.文件头))
        {
            throw 错误("容器", "文件头", "CCZSAVE1", Encoding.ASCII.GetString(
                数据.AsSpan(游标, 新引擎存档协议.文件头.Length)));
        }

        游标 += 新引擎存档协议.文件头.Length;
        var 头长度 = BinaryPrimitives.ReadInt32LittleEndian(数据.AsSpan(游标, sizeof(int)));
        游标 += sizeof(int);
        if (头长度 is <= 0 or > 最大头部字节数 || (long)游标 + 头长度 + sizeof(long) > 正文长度)
        {
            throw 错误(
                "容器",
                "头部长度",
                $"1至{最大头部字节数}",
                头长度.ToString(System.Globalization.CultureInfo.InvariantCulture));
        }

        var 头 = 模组包Json.反序列化<新引擎存档头>(数据.AsSpan(游标, 头长度));
        游标 += 头长度;
        var 状态长度 = BinaryPrimitives.ReadInt64LittleEndian(数据.AsSpan(游标, sizeof(long)));
        游标 += sizeof(long);
        if (状态长度 < 0 || 状态长度 > int.MaxValue || 游标 + 状态长度 != 正文长度)
        {
            throw 错误(
                "容器",
                "状态长度",
                $"使正文恰好结束于{正文长度}",
                状态长度.ToString(System.Globalization.CultureInfo.InvariantCulture));
        }

        return (头, 数据.AsSpan(游标, (int)状态长度).ToArray());
    }

    private static void 核对头部身份(新引擎存档头 头, 只读模组包身份 模组)
    {
        if (头.协议 != 新引擎存档协议.协议)
        {
            throw 错误("头部", "协议", 新引擎存档协议.协议, 头.协议);
        }

        if (头.格式主版本 != 新游戏状态工厂.存档格式主版本)
        {
            throw 错误(
                "头部",
                "格式主版本",
                新游戏状态工厂.存档格式主版本.ToString(System.Globalization.CultureInfo.InvariantCulture),
                头.格式主版本.ToString(System.Globalization.CultureInfo.InvariantCulture));
        }

        if (头.格式次版本 > 新游戏状态工厂.存档格式次版本)
        {
            throw 错误(
                "头部",
                "格式次版本",
                $"不大于{新游戏状态工厂.存档格式次版本}",
                头.格式次版本.ToString(System.Globalization.CultureInfo.InvariantCulture));
        }

        if (!string.Equals(头.兼容规则版本, 模组.兼容规则版本, StringComparison.Ordinal))
        {
            throw 错误("MOD身份", "兼容规则版本", 模组.兼容规则版本, 头.兼容规则版本);
        }

        // MOD包摘要和原始文件清单摘要仍保留在存档头里，用来追查这份存档
        // 当时由哪个转换包产生，但不再作为拒绝读档的条件。重新导入同一MOD、
        // 新增画面、声音或其他不改变运行状态结构的资源，都会合理地改变这两项。
        // 是否可以继续运行由兼容规则版本、存档格式版本和后续完整状态核对决定。
    }

    private static 存档核对异常 错误(
        string 阶段,
        string 字段,
        string 期望,
        string 实际) =>
        new(阶段, 字段, 期望, 实际);

    private static 存档读取结果 失败(
        string 文件,
        string 阶段,
        string 说明,
        string? 字段 = null,
        string? 期望 = null,
        string? 实际 = null) =>
        new(
            null,
            null,
            new 存档错误(
                Path.GetFullPath(文件),
                阶段,
                说明,
                字段,
                期望,
                实际));

    private sealed class 存档核对异常(
        string 阶段,
        string 字段路径,
        string 期望值,
        string 实际值)
        : Exception($"字段 {字段路径} = {实际值}；预期{期望值}。")
    {
        public string 阶段 { get; } = 阶段;
        public string 字段路径 { get; } = 字段路径;
        public string 期望值 { get; } = 期望值;
        public string 实际值 { get; } = 实际值;
    }
}

public sealed class 游戏状态容器(游戏状态 初始状态)
{
    public 游戏状态 当前状态 { get; private set; } = 初始状态;

    public void 替换(游戏状态 新状态)
    {
        ArgumentNullException.ThrowIfNull(新状态);
        当前状态 = 新状态;
    }

    public 存档错误? 尝试载入(string 存档路径, 只读模组包 模组)
    {
        var 结果 = 新引擎存档读取器.尝试读取(存档路径, 模组);
        if (!结果.成功)
        {
            return 结果.错误;
        }

        当前状态 = 结果.状态!;
        return null;
    }
}

public sealed record 存档写出结果(
    string 文件路径,
    新引擎存档头 头,
    long 文件字节数);

public sealed record 存档读取结果(
    新引擎存档头? 头,
    游戏状态? 状态,
    存档错误? 错误)
{
    public bool 成功 => 头 is not null && 状态 is not null && 错误 is null;
}

public sealed record 存档错误(
    string 文件,
    string 阶段,
    string 说明,
    string? 字段路径,
    string? 期望值,
    string? 实际值);

public sealed record 存档目录项(
    string 文件路径,
    string 文件名,
    long 文件字节数,
    新引擎存档头? 头,
    string? 错误)
{
    public bool 可以读取 => 头 is not null && 错误 is null;
}

public static class 新引擎存档目录
{
    public static IReadOnlyList<存档目录项> 列出(string 存档目录)
    {
        var 目录 = Path.GetFullPath(存档目录);
        if (!Directory.Exists(目录))
        {
            return [];
        }

        var 结果 = new List<存档目录项>();
        foreach (var 路径 in Directory.EnumerateFiles(
                     目录,
                     $"*{新引擎存档协议.扩展名}",
                     SearchOption.TopDirectoryOnly))
        {
            var 完整路径 = Path.GetFullPath(路径);
            try
            {
                var 头 = 新引擎存档读取器.读取头部(完整路径);
                结果.Add(new 存档目录项(
                    完整路径,
                    Path.GetFileName(完整路径),
                    new FileInfo(完整路径).Length,
                    头,
                    null));
            }
            catch (Exception 异常) when (
                异常 is IOException
                or UnauthorizedAccessException
                or InvalidDataException
                or System.Text.Json.JsonException
                or EndOfStreamException)
            {
                结果.Add(new 存档目录项(
                    完整路径,
                    Path.GetFileName(完整路径),
                    new FileInfo(完整路径).Length,
                    null,
                    异常.Message));
            }
        }

        return 结果
            .OrderByDescending(项 => 项.头?.创建时间 ?? File.GetLastWriteTimeUtc(项.文件路径))
            .ThenBy(项 => 项.文件名, StringComparer.Ordinal)
            .ToArray();
    }

    public static void 删除(string 存档目录, string 存档路径)
    {
        var 目录 = Path.GetFullPath(存档目录);
        var 路径 = Path.GetFullPath(存档路径);
        if (!路径.StartsWith($"{目录}{Path.DirectorySeparatorChar}", StringComparison.OrdinalIgnoreCase)
            || !string.Equals(Path.GetExtension(路径), 新引擎存档协议.扩展名, StringComparison.OrdinalIgnoreCase))
        {
            throw new InvalidDataException("拒绝删除存档目录以外或扩展名不正确的文件。");
        }

        File.Delete(路径);
    }
}
