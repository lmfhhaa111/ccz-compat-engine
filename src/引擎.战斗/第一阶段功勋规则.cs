using System.Buffers.Binary;
using 引擎.核心.模组;
using 引擎.核心.状态;

namespace 引擎.战斗;

internal sealed record 原版功勋阈值兑换项(
    int 战场记录号,
    int 静态人物号,
    int 能力位置,
    byte 原能力,
    byte 新能力,
    ushort 原功勋,
    ushort 新功勋,
    ushort 新长期能力);

internal sealed record 原版功勋阈值扫描结果(
    IReadOnlyList<人物运行状态> 人物,
    IReadOnlyList<战场单位状态> 单位,
    IReadOnlyList<原版功勋阈值兑换项> 兑换项);

/// <summary>
/// 对应原版0x42AB32/0x42AC7F的战中功勋阈值兑换，以及
/// 0x44EEC5 -&gt; 0x44EBF9 -&gt; 0x42A9C4/0x42AB8E的胜利功勋累加。
/// 这里只落可序列化的功勋与能力结果，不负责胜利画面。
/// </summary>
public sealed class 第一阶段功勋规则
{
    private static readonly byte[] 功勋扫描映射 = [0, 3, 4, 1, 3];
    private const string 最大回合数名称 = "最大回合数";
    private const string 原版查找范围模式名称 = "原版模式505FDC";
    private const string 已结算实例前缀 = "胜利剩余回合功勋已结算实例";
    private readonly 只读模组包 模组;
    private readonly 当前版本特殊效果规则 特殊效果;

    public 第一阶段功勋规则(只读模组包 模组)
    {
        this.模组 = 模组 ?? throw new ArgumentNullException(nameof(模组));
        特殊效果 = new 当前版本特殊效果规则(模组);
    }

    public 游戏状态 结算胜利剩余回合功勋(游戏状态 状态)
    {
        ArgumentNullException.ThrowIfNull(状态);
        if (状态.战场.结果 != 战斗结果.胜利)
        {
            return 状态;
        }
        if (状态.战场.实例ID is not Guid 战场实例)
        {
            throw new InvalidOperationException("胜利功勋结算时战场实例ID已丢失。");
        }
        if (已结算过当前实例(状态.战场.临时全局值, 战场实例))
        {
            return 状态;
        }

        var 最大回合 = unchecked((byte)(状态.战场.临时全局值
            .FirstOrDefault(项 => 项.名称 == 最大回合数名称)?.值 ?? 20));
        // 战斗状态的回合就是原版显示回合R；胜利时不会先推进下一回合。
        // 原版在返回后直接用当前BYTE做减法，故这里也必须保留BYTE回绕。
        var 当前回合字节 = unchecked((byte)状态.战场.回合);
        var 剩余回合字节 = unchecked((byte)(最大回合 - 当前回合字节));
        var 基础功勋 = 4 * 剩余回合字节;

        var 人物 = 状态.队伍与人物.人物.ToArray();
        foreach (var 单位 in 状态.战场.单位
                     .Where(项 => 项.记录号 is >= 0 and < 35 && 项.原版活动类型 == 2)
                     .OrderBy(项 => 项.记录号))
        {
            var 人物号 = 单位.静态人物号;
            if (人物号 is < 0 or > 102
                || 人物号 >= 模组.DATA.人物.Count)
            {
                continue;
            }

            var 人物位置 = Array.FindIndex(人物, 项 => 项.静态人物号 == 人物号);
            if (人物位置 < 0)
            {
                continue;
            }
            // 0x4214AF读的是运行时人物记录+0x2A。原始DATA中该字节
            // 初始多为0xFF，人物加入后才变为0，因此必须看存档加入状态。
            if (人物[人物位置].加入状态 != 人物加入状态.已加入)
            {
                continue;
            }

            var 额外固定功勋 = 特殊效果.取得合并效果值(单位, 69, 103);
            var 双倍经验生效 = 查找双倍功勋状态(状态, 人物号);
            人物[人物位置] = 累加五维功勋(
                人物[人物位置],
                基础功勋,
                额外固定功勋,
                双倍经验生效);
        }

        return 状态 with
        {
            队伍与人物 = 状态.队伍与人物 with { 人物 = 人物 },
            战场 = 状态.战场 with
            {
                临时全局值 = 写入已结算实例(
                    状态.战场.临时全局值,
                    战场实例),
            },
        };
    }

    /// <summary>
    /// 原版0x42AB32/0x42AC7F。模式参数只看低BYTE：零扫描行动者
    /// [0,3,4]，非零扫描本轮当前目标[1,3]。调用者负责把记录号绑定到
    /// 0x4064F1上下文的行动者或0x405966当前目标，本规则不检查HP、活动
    /// 类型或离场状态，也不消费随机数。
    /// </summary>
    internal 原版功勋阈值扫描结果 结算战斗功勋阈值(
        IReadOnlyList<人物运行状态> 原人物,
        IReadOnlyList<战场单位状态> 原单位,
        int 战场记录号,
        int 模式参数,
        int 功勋兑换开关)
    {
        ArgumentNullException.ThrowIfNull(原人物);
        ArgumentNullException.ThrowIfNull(原单位);
        var 人物 = 原人物.ToArray();
        var 单位 = 原单位.ToArray();
        var 兑换项 = new List<原版功勋阈值兑换项>(3);
        if (unchecked((byte)功勋兑换开关) == 0)
        {
            return new 原版功勋阈值扫描结果(人物, 单位, 兑换项);
        }

        var 单位位置 = Array.FindIndex(单位, 项 => 项.记录号 == 战场记录号);
        if (单位位置 < 0)
        {
            return new 原版功勋阈值扫描结果(人物, 单位, 兑换项);
        }
        var 人物号 = 单位[单位位置].静态人物号;
        if (人物号 is < 0 or > 102)
        {
            return new 原版功勋阈值扫描结果(人物, 单位, 兑换项);
        }
        var 人物位置 = Array.FindIndex(人物, 项 => 项.静态人物号 == 人物号);
        if (人物位置 < 0 || 人物[人物位置].加入状态 != 人物加入状态.已加入)
        {
            return new 原版功勋阈值扫描结果(人物, 单位, 兑换项);
        }

        var 开始 = unchecked((byte)模式参数) == 0 ? 0 : 3;
        var 结束 = unchecked((byte)模式参数) == 0 ? 3 : 5;
        for (var 映射位置 = 开始; 映射位置 < 结束; 映射位置 += 1)
        {
            var 能力位置 = 功勋扫描映射[映射位置];
            var 当前人物 = 人物[人物位置];
            if (当前人物.五维功勋.Count != 5)
            {
                throw new InvalidDataException($"人物{人物号}的五维功勋不是5个WORD。");
            }
            var 原能力 = 读取基本能力BYTE(当前人物, 能力位置);
            if (原能力 >= 55)
            {
                continue;
            }
            var 原功勋 = unchecked((ushort)当前人物.五维功勋[能力位置]);
            var 阈值 = 原能力 < 40
                ? 100
                : 100 + 40 * (原能力 - 40);
            if (原功勋 < 阈值)
            {
                continue;
            }

            var 新能力 = unchecked((byte)(原能力 + 1));
            var 新功勋 = unchecked((ushort)(原功勋 - 阈值));
            var 功勋 = 当前人物.五维功勋.ToArray();
            功勋[能力位置] = 新功勋;
            当前人物 = 写入基本能力BYTE(当前人物, 能力位置, 新能力) with
            {
                五维功勋 = 功勋,
            };
            var 新长期能力 = 重新计算长期能力WORD(当前人物, 能力位置);
            当前人物 = 当前人物 with
            {
                专属剧情状态 = 写命名整数状态(
                    当前人物.专属剧情状态,
                    $"人物属性:{能力位置}",
                    新长期能力),
            };
            人物[人物位置] = 当前人物;
            单位[单位位置] = 单位[单位位置] with
            {
                临时状态 = 写命名整数状态(
                    单位[单位位置].临时状态,
                    $"{人物长期能力计算器.状态名称前缀}{能力位置}",
                    新长期能力),
            };
            兑换项.Add(new 原版功勋阈值兑换项(
                战场记录号,
                人物号,
                能力位置,
                原能力,
                新能力,
                原功勋,
                新功勋,
                新长期能力));
        }

        return new 原版功勋阈值扫描结果(人物, 单位, 兑换项);
    }

    private ushort 重新计算长期能力WORD(人物运行状态 人物, int 能力位置)
    {
        if (人物.五维剧情修正WORD.Count != 5)
        {
            throw new InvalidDataException($"人物{人物.静态人物号}缺少0x508000五维剧情修正WORD。");
        }
        var 基本值 = 读取基本能力BYTE(人物, 能力位置);
        var 修正 = unchecked((ushort)人物.五维剧情修正WORD[能力位置]);
        var 原版WORD = unchecked((ushort)(
            基本值
            + 计算累计成长(人物, 能力位置)
            + 修正));
        return (ushort)Math.Min(9999, (int)原版WORD);
    }

    private int 计算累计成长(人物运行状态 人物, int 能力位置)
    {
        var 职业号 = unchecked((byte)人物.职业号);
        var 等级 = unchecked((byte)人物.等级);
        if (unchecked((sbyte)职业号) > 0 || 职业号 % 3 == 0)
        {
            return 等级 * 计算每级成长(人物, 职业号, 能力位置);
        }

        if (职业号 % 3 == 1)
        {
            var 前段等级 = Math.Min((int)等级, 60);
            var 当前段等级 = Math.Max(0, 等级 - 60);
            return 前段等级 * 计算每级成长(
                    人物,
                    unchecked((byte)(职业号 - 1)),
                    能力位置)
                + 当前段等级 * 计算每级成长(人物, 职业号, 能力位置);
        }

        if (等级 < 60)
        {
            return 等级 * 计算每级成长(人物, 职业号, 能力位置);
        }
        if (等级 < 120)
        {
            return 60 * 计算每级成长(
                    人物,
                    unchecked((byte)(职业号 - 1)),
                    能力位置)
                + (等级 - 60) * 计算每级成长(人物, 职业号, 能力位置);
        }
        return 60 * 计算每级成长(
                人物,
                unchecked((byte)(职业号 - 1)),
                能力位置)
            + 60 * 计算每级成长(
                人物,
                unchecked((byte)(职业号 - 2)),
                能力位置)
            + (等级 - 120) * 计算每级成长(人物, 职业号, 能力位置);
    }

    private int 计算每级成长(人物运行状态 人物, int 职业号, int 能力位置)
    {
        var 基本值 = 读取基本能力BYTE(人物, 能力位置);
        // 0x4072F2以有符号BYTE选资质档；正常兑换值不超过55，但仍保留
        // 原版宽度，避免异常存档被按无符号最高档解释。
        var 有符号基本值 = unchecked((sbyte)基本值);
        var 资质档 = 有符号基本值 switch
        {
            < 35 => 1,
            < 40 => 2,
            < 45 => 3,
            < 50 => 4,
            _ => 5,
        };
        var 职业 = 原版重复职业进阶与装备复核规则.读取运行时职业(模组, 职业号);
        var 职业成长档 = 职业.五项能力成长等级[能力位置];
        return unchecked((byte)(职业成长档 + 资质档)) >> 1;
    }

    private static byte 读取基本能力BYTE(人物运行状态 人物, int 能力位置) =>
        unchecked((byte)(能力位置 switch
        {
            0 => 人物.武力,
            1 => 人物.统帅,
            2 => 人物.智力,
            3 => 人物.敏捷,
            4 => 人物.士气,
            _ => throw new ArgumentOutOfRangeException(nameof(能力位置)),
        }));

    private static 人物运行状态 写入基本能力BYTE(
        人物运行状态 人物,
        int 能力位置,
        byte 值) =>
        能力位置 switch
        {
            0 => 人物 with { 武力 = 值 },
            1 => 人物 with { 统帅 = 值 },
            2 => 人物 with { 智力 = 值 },
            3 => 人物 with { 敏捷 = 值 },
            4 => 人物 with { 士气 = 值 },
            _ => throw new ArgumentOutOfRangeException(nameof(能力位置)),
        };

    private static 命名整数状态[] 写命名整数状态(
        IReadOnlyList<命名整数状态> 原状态,
        string 名称,
        int 值)
    {
        var 状态 = 原状态.ToArray();
        var 位置 = Array.FindIndex(状态, 项 => 项.名称 == 名称);
        if (位置 >= 0)
        {
            状态[位置] = 状态[位置] with { 值 = 值 };
            return 状态;
        }
        return [.. 状态, new 命名整数状态(名称, 值)];
    }

    private static bool 已结算过当前实例(
        IReadOnlyList<命名整数状态> 临时全局值,
        Guid 战场实例)
    {
        Span<byte> 字节 = stackalloc byte[16];
        战场实例.TryWriteBytes(字节);
        for (var 位置 = 0; 位置 < 4; 位置 += 1)
        {
            var 名称 = $"{已结算实例前缀}:{位置}";
            var 实际 = 临时全局值.FirstOrDefault(项 => 项.名称 == 名称);
            var 期望 = BinaryPrimitives.ReadInt32LittleEndian(字节.Slice(位置 * 4, 4));
            if (实际?.值 != 期望)
            {
                return false;
            }
        }

        return true;
    }

    private static List<命名整数状态> 写入已结算实例(
        IReadOnlyList<命名整数状态> 临时全局值,
        Guid 战场实例)
    {
        var 结果 = 临时全局值
            .Where(项 => !项.名称.StartsWith(已结算实例前缀 + ":", StringComparison.Ordinal))
            .ToList();
        Span<byte> 字节 = stackalloc byte[16];
        战场实例.TryWriteBytes(字节);
        for (var 位置 = 0; 位置 < 4; 位置 += 1)
        {
            结果.Add(new 命名整数状态(
                $"{已结算实例前缀}:{位置}",
                BinaryPrimitives.ReadInt32LittleEndian(字节.Slice(位置 * 4, 4))));
        }

        return 结果;
    }

    internal static bool 查找双倍功勋状态(游戏状态 状态, int 人物号)
    {
        // sub_477ADC只在战斗界面状态为3时查找战场记录。新引擎用
        // “战场进行中”表示这个时机，因此功勋必须在清理战场前结算。
        if (!状态.战场.进行中)
        {
            return false;
        }

        var 原版查找范围模式 = 状态.战场.临时全局值
            .FirstOrDefault(项 => 项.名称 == 原版查找范围模式名称)?.值 ?? 0;
        var 找到的单位 = 状态.战场.单位
            .Where(项 => 项.记录号 is >= 0 and < 115
                && 项.原版活动类型 != 0
                && 项.静态人物号 == 人物号
                && (原版查找范围模式 == 0 || 项.记录号 == 0 || 项.记录号 >= 35))
            .OrderBy(项 => 项.记录号)
            .FirstOrDefault();

        // 0x42AB8E直接读取找到记录的0x501BD3字节，没有阵营过滤。
        return 找到的单位?.临时状态.Any(项 =>
            项.名称 == "双倍经验倒数" && unchecked((byte)项.值) != 0) == true;
    }

    internal static 人物运行状态 累加五维功勋(
        人物运行状态 人物,
        int 基础功勋,
        int 额外固定功勋,
        bool 双倍经验生效)
    {
        var 基本五维 = new[] { 人物.武力, 人物.统帅, 人物.智力, 人物.敏捷, 人物.士气 };
        var 功勋 = 人物.五维功勋.Count == 5
            ? 人物.五维功勋.ToArray()
            : throw new InvalidOperationException("人物五维功勋必须恰好包含5项。");
        var 增加量 = unchecked(额外固定功勋
            + 基础功勋
            + (双倍经验生效 ? 基础功勋 : 0));

        for (var 位置 = 0; 位置 < 5; 位置 += 1)
        {
            // 0x42AB97的无符号BYTE比较会在基本值达到55时连额外效果也一起跳过。
            if (unchecked((byte)基本五维[位置]) >= 55)
            {
                continue;
            }

            功勋[位置] = unchecked((ushort)(功勋[位置] + 增加量));
        }

        return 人物 with { 五维功勋 = 功勋 };
    }
}
