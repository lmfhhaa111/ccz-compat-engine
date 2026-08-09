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
            核对原始状态摘要(头, 状态摘要, 状态字节.LongLength, 原始状态);

            // 1.13起才包含部署暂存表和正式单位兵种级别；1.14新增的可空
            // 冻结等级在旧档缺省时不参与JSON，因此1.13仍能通过严格摘要核对。
            // 当前版本存档仍要经过
            // “反序列化后按本版本规范重序列化”的严格核对；1.12及以前
            // 则已经用原始字节SHA和旧头部的完整摘要字段可信核对，不能再
            // 交给1.13模型重序列化，否则新增字段会把真实旧字节误判
            // 为损坏，导致永远到不了后面的兼容迁移。
            if (头.格式次版本 >= 13)
            {
                var 规范摘要 = 游戏状态比较器.生成摘要(原始状态);
                if (!string.Equals(规范摘要.状态SHA256, 状态摘要, StringComparison.Ordinal))
                {
                    throw 错误(
                        "状态摘要",
                        "运行状态规范SHA256",
                        状态摘要,
                        规范摘要.状态SHA256);
                }
            }

            var 状态 = 升级并接管存档状态(原始状态, 模组);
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
        只读模组包 模组)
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

        if (状态.身份与版本.存档格式次版本 < 11)
        {
            // 1.10及以前没有独立保存0x508000剧情修正WORD。旧存档
            // 已经把它烘焙在最终长期五维里，只能用“最终值-当前理论值”
            // 恢复。这会保住旧档数值，但旧档中无法区分剧情加点与成长药，
            // 所以同时写一条明确的迁移标记，不把反推结果冒充无损原始历史。
            var 人物 = 状态.队伍与人物.人物
                .Select(项 => 项 with
                {
                    五维剧情修正WORD = 恢复旧存档0x508000(项, 模组),
                })
                .ToArray();
            var 兼容状态 = 状态.全局剧情.全局兼容状态
                .Where(项 => 项.名称 != "存档迁移:0x508000由旧最终值反推")
                .Append(new 命名整数状态("存档迁移:0x508000由旧最终值反推", 1))
                .ToArray();
            状态 = 状态 with
            {
                队伍与人物 = 状态.队伍与人物 with { 人物 = 人物 },
                全局剧情 = 状态.全局剧情 with { 全局兼容状态 = 兼容状态 },
            };

            // 1.10及以前没有保存原版1600字节地图占用表。它记录的是逐次
            // 写表历史，不等于“把当前在场单位坐标重新扫一遍”。同格覆盖、
            // 后来离场者无条件清格等状态都无法从单位列表恢复，所以战中
            // 旧档必须明确拒绝；非战斗档可以安全补成空状态。
            if (状态.战场.进行中)
            {
                throw new InvalidDataException(
                    "1.10及以前的战中存档没有原版1600字节地图占用表，"
                    + "无法在不猜测写表历史的前提下迁移。请读取战斗外存档。");
            }

            状态 = 状态 with
            {
                战场 = 状态.战场 with
                {
                    原版地图占用表 = [],
                    原版当前战场对象人物号 = null,
                },
            };
        }

        if (状态.身份与版本.存档格式次版本 < 12)
        {
            // 1.11的动作收尾只有“最多115轮直到稳定”的轮次，既没有入口，
            // 也没有主行动者、协同倒序位置或敌方调度恢复点。稳定战中档
            // 可以无损补空；已经进入旧扫描、旧收尾或等待重排的档不能猜。
            var 有旧动作收尾 = 状态.战场.动作收尾 is not null;
            var 有旧动作后触发 = 状态.战场.旧版动作后触发 is not null;
            var 有扫描 = 状态.战场.事件扫描中 || 状态.战场.事件扫描下一段 != 1;
            var 有待消费重排 = 状态.战场.敌方行动调度.请求重排;
            if (状态.战场.进行中
                && (有旧动作收尾 || 有旧动作后触发 || 有扫描 || 有待消费重排))
            {
                throw new InvalidDataException(
                    "1.11及以前的战中存档正处于旧动作收尾、S扫描或待重排阶段，"
                    + "缺少入口与协同进度，不能安全迁移。请读取动作边界外的存档。");
            }

            状态 = 状态 with
            {
                战场 = 状态.战场 with
                {
                    动作收尾 = null,
                    旧版动作后触发 = null,
                    事件扫描中 = false,
                    事件扫描下一段 = 1,
                },
            };
        }

        if (状态.身份与版本.存档格式次版本 < 13)
        {
            // 1.12及以前的0x46/0x47/0x4B会立即建立正式单位，既没有保存
            // 16..35/35..114部署暂存槽的覆盖历史，也丢失兵种级别、AI原始
            // 活动类型与(0,0)目标坐标。已有单位的战中档无法无损反推，必须
            // 拒绝；战斗外或只完成0x44、尚无单位的战前档可以安全补空表。
            if (状态.战场.进行中 && 状态.战场.单位.Count != 0)
            {
                throw new InvalidDataException(
                    "1.12及以前的战中存档没有原版部署暂存表和兵种级别，"
                    + "已有正式单位无法无损反推部署覆盖历史。请读取战斗外存档。");
            }

            状态 = 状态 with
            {
                战场 = 状态.战场 with
                {
                    原版部署暂存表 = [],
                    单位 = 状态.战场.单位
                        .Select(项 => 项 with { 原版兵种级别 = 2 })
                        .ToArray(),
                },
            };
        }

        if (状态.身份与版本.存档格式次版本 < 14)
        {
            // 1.13保存了等级修正，却没有保存0x46/0x47执行当时已经结算好的
            // 最终等级。战中动态部署暂存无法从当前队伍或当前0x45值反推：
            // 两者可能在命令之后已经变化，因此明确拒绝，不制造追溯重算。
            var 有动态部署暂存 = 状态.战场.原版部署暂存表.Any(
                项 => 项.暂存槽号 >= 16);
            if (状态.战场.进行中 && 有动态部署暂存)
            {
                throw new InvalidDataException(
                    "1.13战中存档的0x46/0x47部署暂存没有保存命令时冻结等级，"
                    + "无法从当前队伍和0x45值无损反推。请读取战斗外存档。");
            }

            if (!状态.战场.进行中)
            {
                状态 = 状态 with
                {
                    战场 = 状态.战场 with { 原版部署暂存表 = [] },
                };
            }
        }

        if (状态.身份与版本.存档格式次版本 < 15)
        {
            // 1.14及以前没有保存原版回合阶段和首轮phase0的S扫描进度。
            // 战斗中的当前阵营、阶段文字和单位表不能无损推出这两个边界；
            // 只有明确仍停在战前剧本、尚未建立正式单位的状态可以补空。
            var 是明确战前 = 状态.战场.进行中
                && string.Equals(状态.战场.阶段, "战前剧本", StringComparison.Ordinal)
                && 状态.战场.单位.Count == 0
                && 状态.战场.动作收尾 is null
                && !状态.战场.事件扫描中
                && 状态.战场.事件扫描下一段 == 1;
            if (状态.战场.进行中 && !是明确战前)
            {
                throw new InvalidDataException(
                    "1.14及以前的进行中战斗没有原版回合阶段和phase0 S状态，"
                    + "无法从阶段文字、当前阵营或单位表安全推断；请读取战前或战斗外存档。");
            }

            状态 = 状态 with
            {
                战场 = 状态.战场 with
                {
                    原版回合阶段 = 0,
                    战场回合阶段S = null,
                    事件扫描中 = false,
                    事件扫描下一段 = 1,
                },
            };
        }

        if (状态.身份与版本.存档格式次版本 < 16)
        {
            // 1.15及以前虽然已经保存了敌方调度进度，但没有保存它属于
            // 哪个原版自动记录区。空调度可以明确补空；已生成调度只有在
            // 仍处于普通敌方链、动作收尾（若有）也是合法敌方普通动作时，
            // 才能无损补当前唯一支持的i1，不能从i0或显示阶段猜测。
            var 调度 = 状态.战场.敌方行动调度;
            if (!调度.已生成)
            {
                if (调度.原版自动记录区参数 is not null)
                {
                    throw new InvalidDataException(
                        "旧空敌方调度带有未知自动记录区参数，不能安全迁移。");
                }
            }
            else if (!可迁移旧普通敌方调度(状态, 调度, out var 原因))
            {
                throw new InvalidDataException(
                    $"旧已生成敌方调度不能安全迁移为i1：{原因}");
            }

            状态 = 状态 with
            {
                战场 = 状态.战场 with
                {
                    敌方行动调度 = 调度 with
                    {
                        原版自动记录区参数 = 调度.已生成
                            ? 原版自动记录区规则.普通敌方自动区参数
                            : null,
                    },
                },
            };
        }

        if (状态.身份与版本.存档格式次版本 < 17)
        {
            var 旧天气类别 = 状态.战场.临时全局值
                .Where(项 => string.Equals(项.名称, "天气类别", StringComparison.Ordinal))
                .ToArray();
            if (状态.战场.进行中)
            {
                if (状态.战场.天气 is < 0 or > 5)
                {
                    throw new InvalidDataException(
                        $"旧活动战天气六段序号{状态.战场.天气}不在0至5，不能迁移。");
                }
                if (旧天气类别.Length != 1 || 旧天气类别[0].值 is < 0 or > 4)
                {
                    throw new InvalidDataException(
                        $"旧活动战要求唯一命名天气类别0至4，实际{旧天气类别.Length}项。");
                }
                状态 = 状态 with
                {
                    战场 = 状态.战场 with { 天气序列位置 = 0 },
                };
            }
            else
            {
                状态 = 状态 with
                {
                    战场 = 状态.战场 with
                    {
                        天气 = 0,
                        天气序列位置 = 0,
                        临时全局值 = 状态.战场.临时全局值
                            .Where(项 => !string.Equals(项.名称, "天气类别", StringComparison.Ordinal))
                            .ToArray(),
                    },
                };
            }

            // 1.16尚未保存phase1/phase2之间的总循环继续点。战斗外可以补空；
            // 战中只有明确phase0、没有动作收尾且没有已生成自动调度的稳定边界
            // 能证明尚未进入i0/i1。任何旧自动链都可能已经执行过AC28、阶段S或
            // 阶段效果，不能由阵营或显示文字猜测恢复。
            if (状态.战场.进行中)
            {
                var 是安全Phase0 = 状态.战场.原版回合阶段 == 0
                    && 状态.战场.动作收尾 is null
                    && !状态.战场.敌方行动调度.已生成
                    && 状态.战场.敌方行动调度 == 敌方行动调度状态.空;
                if (!是安全Phase0)
                {
                    throw new InvalidDataException(
                        "1.16进行中战斗没有phase1/phase2总循环继续点；已生成自动调度、"
                        + "动作收尾或非phase0状态无法唯一判断AC28、阶段S和阶段效果是否执行，"
                        + "拒绝猜测迁移。请读取战斗外或明确phase0稳定边界的存档。");
                }
            }

            状态 = 状态 with
            {
                战场 = 状态.战场 with { 总循环继续点 = null },
            };
        }

        if (状态.身份与版本.存档格式次版本 < 18)
        {
            var 旧动作收尾 = 状态.战场.动作收尾;
            if (旧动作收尾 is not null)
            {
                if (旧动作收尾.阶段 == 战场动作收尾阶段.等待离场表现)
                {
                    throw new InvalidDataException(
                        "1.17等待离场表现旧态没有BarrierRef和完整不可变事件切片，"
                        + "无法证明恢复时只消费既有事件而不重跑零HP确认，拒绝迁移。");
                }
                if (旧动作收尾.入口 == 战场动作收尾入口.特殊包装四零六五D九)
                {
                    throw new InvalidDataException(
                        "1.17特殊4065D9旧态没有所属招式生产续点和调用序号，"
                        + "无法证明包装完成后交还同一生产者，拒绝迁移。");
                }
                if (旧动作收尾.阶段 == 战场动作收尾阶段.胜负与奖励)
                {
                    throw new InvalidDataException(
                        "1.17胜负与奖励旧态没有五类终局生产者游标和各自防重事实，"
                        + "不能用动作生命周期万能键猜测完成位置，拒绝迁移。");
                }
            }

            状态 = 状态 with
            {
                战场 = 状态.战场 with
                {
                    下一动作生命周期序号 = 旧动作收尾 is null ? 0 : 1,
                    离场表现屏障 = null,
                    动作收尾 = 旧动作收尾 is null
                        ? null
                        : 旧动作收尾 with { 生命周期ID = 0 },
                },
            };
        }

        if (状态.身份与版本.存档格式次版本 < 19)
        {
            if (状态.战场.野球拳续执行状态 is not null)
            {
                throw new InvalidDataException(
                    "1.18存档夹带1.19野球拳生产状态；版本与字段不匹配，拒绝猜测接管。");
            }
            if (状态.战场.动作收尾?.入口 == 战场动作收尾入口.特殊包装四零六五D九)
            {
                throw new InvalidDataException(
                    "1.18特殊4065D9动作尾没有所属野球拳生产状态和四续点，"
                    + "无法证明包装完成后交还同一生产者，拒绝迁移。");
            }

            状态 = 状态 with
            {
                战场 = 状态.战场 with { 野球拳续执行状态 = null },
            };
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
                MOD包摘要 = 模组.身份.MOD包摘要,
                原始文件清单摘要 = 模组.身份.原始文件清单摘要,
                兼容规则版本 = 模组.身份.兼容规则版本,
            },
        };
    }

    private static bool 可迁移旧普通敌方调度(
        游戏状态 状态,
        敌方行动调度状态 调度,
        out string 原因)
    {
        原因 = "未知";
        if (!状态.战场.进行中)
        {
            原因 = "战场已经结束";
            return false;
        }

        if (状态.战场.当前阵营 != 战场阵营.敌军)
        {
            原因 = "当前不是敌方阶段，不能证明是普通敌方链";
            return false;
        }

        if (状态.战场.战场回合阶段S is not null)
        {
            原因 = "阶段S状态与敌方自动调度同时存在";
            return false;
        }

        if (调度.原版自动记录区参数 is byte 旧参数
            && 旧参数 != 原版自动记录区规则.普通敌方自动区参数)
        {
            原因 = $"已有自动记录区参数{旧参数}不是唯一支持的i1";
            return false;
        }

        var 自动区 = 原版自动记录区规则.取得范围(
            原版自动记录区规则.普通敌方自动区参数);
        if (调度.当前行动序号 < 0
            || 调度.当前行动序号 > 原版自动记录区规则.行动序号终止哨兵)
        {
            原因 = $"当前行动序号{调度.当前行动序号}越过自动区边界";
            return false;
        }

        if (调度.扫描遍次 is < 0 or > 1)
        {
            原因 = $"扫描遍次{调度.扫描遍次}不是0或1";
            return false;
        }

        if (调度.请求重排)
        {
            原因 = "旧调度仍带待消费重排请求";
            return false;
        }

        if (状态.战场.动作收尾 is { } 收尾
            && (收尾.入口 != 战场动作收尾入口.敌方普通动作
                || 收尾.敌方本次行动序号 is not int 收尾序号
                || 收尾序号 < 0
                || 收尾序号
                    >= 原版自动记录区规则.行动序号终止哨兵))
        {
            原因 = "动作收尾不是合法敌方普通动作或序号越界";
            return false;
        }

        foreach (var 单位 in 状态.战场.单位.Where(
                     项 => 项.原版行动序号
                         < 原版自动记录区规则.行动序号终止哨兵))
        {
            if (单位.记录号 < 自动区.起点 || 单位.记录号 >= 自动区.终点)
            {
                原因 = $"单位{单位.记录号}的行动序号落在自动区外";
                return false;
            }

        }

        return true;
    }

    private static int[] 恢复旧存档0x508000(人物运行状态 人物, 只读模组包 模组)
    {
        if (人物.静态人物号 > 102)
        {
            return [0, 0, 0, 0, 0];
        }

        var 职业 = 模组.DATA.职业详细[人物.职业号];
        return Enumerable.Range(0, 5)
            .Select(位置 =>
            {
                var 基础值 = 位置 switch
                {
                    0 => 人物.武力,
                    1 => 人物.统帅,
                    2 => 人物.智力,
                    3 => 人物.敏捷,
                    4 => 人物.士气,
                    _ => throw new ArgumentOutOfRangeException(nameof(位置)),
                };
        var 资质档 = unchecked((sbyte)(byte)基础值) switch
                {
                    < 35 => 1,
                    < 40 => 2,
                    < 45 => 3,
                    < 50 => 4,
                    _ => 5,
                };
                var 每级成长 = unchecked((byte)(职业.五项能力成长等级[位置] + 资质档)) >> 1;
                var 理论值 = 基础值 + unchecked((byte)人物.等级) * 每级成长;
                return (int)unchecked((ushort)(人物长期能力计算器.读取人物长期值(人物, 位置) - 理论值));
            })
            .ToArray();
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

    private static void 核对原始状态摘要(
        新引擎存档头 头,
        string 原始状态SHA256,
        long 原始状态字节数,
        游戏状态 状态)
    {
        var 摘要 = 头.状态摘要;
        核对摘要字段("状态SHA256", 原始状态SHA256, 摘要.状态SHA256);
        核对摘要字段("状态字节数", 原始状态字节数, 摘要.状态字节数);
        核对摘要字段("本局ID", 状态.身份与版本.本局ID, 摘要.本局ID);
        核对摘要字段("状态代次", 状态.身份与版本.状态代次, 摘要.状态代次);
        核对摘要字段("游戏内时间格", 状态.游戏时钟.累计兼容时间格, 摘要.游戏内时间格);
        核对摘要字段("剧本文件", 状态.剧本解释器.剧本文件, 摘要.剧本文件);
        核对摘要字段("场景号", 状态.剧本解释器.场景号, 摘要.场景号);
        核对摘要字段("段号", 状态.剧本解释器.段号, 摘要.段号);
        核对摘要字段(
            "当前命令全局序号",
            状态.剧本解释器.当前命令全局序号,
            摘要.当前命令全局序号);
        核对摘要字段(
            "自由R取得控制权",
            状态.R剧情场景.自由R取得控制权,
            摘要.自由R取得控制权);
        核对摘要字段("战斗中", 状态.战场.进行中, 摘要.战斗中);
        核对摘要字段("战斗回合", 状态.战场.回合, 摘要.战斗回合);
        核对摘要字段(
            "当前战场记录号",
            状态.战场.当前选择记录号,
            摘要.当前战场记录号);

        核对摘要字段(
            "格式主版本",
            头.格式主版本,
            状态.身份与版本.存档格式主版本);
        核对摘要字段(
            "格式次版本",
            头.格式次版本,
            状态.身份与版本.存档格式次版本);
    }

    private static void 核对摘要字段<T>(string 字段, T 期望, T 实际)
    {
        if (!EqualityComparer<T>.Default.Equals(期望, 实际))
        {
            throw 错误(
                "状态摘要",
                $"头部.状态摘要.{字段}",
                期望?.ToString() ?? "null",
                实际?.ToString() ?? "null");
        }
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
