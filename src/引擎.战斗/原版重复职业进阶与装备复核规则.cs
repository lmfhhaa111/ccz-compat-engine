using 引擎.核心.模组;
using 引擎.核心.状态;
using 引擎.数据.当前版本;

namespace 引擎.战斗;

internal sealed record 原版逐级人物经验结算(
    战场单位状态 单位,
    人物运行状态 人物);

internal sealed record 原版七项长期状态重建(
    人物运行状态 人物,
    IReadOnlyList<int> 五维);

/// <summary>
/// 0x00408950逐级调用0x00465EFE，并由后者按条件进入0x004D02F0。
/// 职业128至255必须从正式运行时兼容窗口读取，不能拼接托管DATA分区。
/// </summary>
internal static class 原版重复职业进阶与装备复核规则
{
    private const int 职业记录字节数 = 35;

    public static 原版逐级人物经验结算 增加经验(
        只读模组包 模组,
        人物运行状态 原人物,
        战场单位状态 原单位,
        int 经验增量,
        bool 最终重建)
    {
        ArgumentNullException.ThrowIfNull(模组);
        ArgumentNullException.ThrowIfNull(原人物);
        ArgumentNullException.ThrowIfNull(原单位);
        if (经验增量 <= 0 || unchecked((byte)原单位.等级) >= 99)
        {
            return new 原版逐级人物经验结算(原单位, 原人物);
        }

        var 单位 = 原单位;
        var 人物 = 原人物;
        var 总经验 = unchecked((uint)(byte)单位.经验 + (uint)经验增量);
        var 执行过职业进阶 = false;
        while (unchecked((byte)单位.等级) < 99 && 总经验 >= 150)
        {
            总经验 -= 150;
            (单位, 人物) = 升一级(模组, 单位, 人物);
            var 进阶次数 = 计算职业进阶次数(单位.职业号, 单位.等级);
            if (进阶次数 > 0)
            {
                执行过职业进阶 = true;
                (单位, 人物) = 重复职业进阶(模组, 单位, 人物, 进阶次数);
            }
        }

        var 最终经验 = unchecked((byte)单位.等级) >= 99
            ? byte.MaxValue
            : unchecked((byte)总经验);
        单位 = 单位 with { 经验 = 最终经验 };
        人物 = 人物 with { 等级 = 单位.等级, 经验 = 最终经验, 职业号 = 单位.职业号 };
        if (执行过职业进阶 && 最终重建)
        {
            (单位, 人物) = 重建最终长期属性(模组, 单位, 人物);
        }

        (单位, 人物) = 同步长期五维与成长缓存(模组, 单位, 人物);
        return new 原版逐级人物经验结算(单位, 人物);
    }

    internal static DATA职业详细 读取运行时职业(只读模组包 模组, int 职业号)
    {
        var 原版职业号 = unchecked((byte)职业号);
        var 偏移 = 原版职业号 * 职业记录字节数;
        var 窗口 = 模组.职业兼容窗口.窗口字节;
        if (偏移 < 0 || 偏移 + 职业记录字节数 > 窗口.Length)
        {
            throw new InvalidDataException($"运行时职业{原版职业号}的35字节记录超出正式兼容窗口。");
        }

        var 原始 = 窗口.AsSpan(偏移, 职业记录字节数).ToArray();
        return new DATA职业详细(
            原版职业号,
            原始[0],
            原始[1],
            原始[2..7],
            原始[7],
            原始[8],
            原始[9..35],
            原始);
    }

    internal static 装备运行状态 复核单槽(
        只读模组包 模组,
        int 职业号,
        int 人物等级,
        装备槽位 槽位,
        装备运行状态 原槽位)
    {
        ArgumentNullException.ThrowIfNull(模组);
        ArgumentNullException.ThrowIfNull(原槽位);
        // 0x407FE7对槽2直接返回；不读取物品号、职业许可或默认组。
        if (槽位 == 装备槽位.辅助)
        {
            return 原槽位;
        }
        if (原槽位.物品号 is not int 物品号)
        {
            return 原槽位;
        }
        if (物品号 < 0 || 物品号 >= 模组.物品.Count)
        {
            throw new InvalidDataException($"装备物品号{物品号}超出正式物品表。");
        }

        var 职业 = 读取运行时职业(模组, 职业号);
        if (当前版本装备与商店规则.可以装备(职业, 模组.物品[物品号]))
        {
            return 原槽位;
        }

        return 当前版本装备生成规则.生成默认装备(
            模组.DATA,
            职业,
            人物等级,
            槽位,
            降低一小级: true,
            原槽位);
    }

    internal static 原版逐级人物经验结算 执行独立四D零二F零(
        只读模组包 模组,
        人物运行状态 人物,
        战场单位状态 单位,
        int 进阶次数,
        bool 最终重建)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(进阶次数);

        (单位, 人物) = 重复职业进阶(模组, 单位, 人物, 进阶次数);
        if (最终重建)
        {
            (单位, 人物) = 重建最终长期属性(模组, 单位, 人物);
        }
        (单位, 人物) = 同步长期五维与成长缓存(模组, 单位, 人物);
        var 特殊效果 = new 当前版本特殊效果规则(模组);
        单位 = 单位 with
        {
            HP = 特殊效果.计算最大HP(单位, 人物),
            MP = 特殊效果.计算最大MP(单位, 人物),
        };
        return new 原版逐级人物经验结算(单位, 人物);
    }

    internal static int 计算重建累计成长(
        只读模组包 模组,
        DATA人物 人物,
        int 职业号,
        int 人物等级,
        int 位置) =>
        计算重建累计成长(
            模组,
            [人物.武力, 人物.统帅, 人物.智力, 人物.敏捷, 人物.士气],
            职业号,
            人物等级,
            位置,
            基础BYTE按有符号解释: false);

    internal static int 计算重建累计成长(
        只读模组包 模组,
        IReadOnlyList<int> 当前基础五维BYTE,
        int 职业号,
        int 人物等级,
        int 位置,
        bool 基础BYTE按有符号解释)
    {
        if (当前基础五维BYTE.Count != 5)
        {
            throw new ArgumentException("原版重建累计成长需要五个当前基础BYTE。", nameof(当前基础五维BYTE));
        }
        var 原版职业号 = unchecked((byte)职业号);
        var 原版等级 = unchecked((byte)人物等级);
        if (unchecked((sbyte)原版职业号) > 0 || 原版职业号 % 3 == 0)
        {
            return 原版等级 * 计算每级成长(
                当前基础五维BYTE[位置],
                读取运行时职业(模组, 原版职业号),
                位置,
                基础BYTE按有符号解释);
        }

        if (原版职业号 % 3 == 1)
        {
            var 前段等级 = Math.Min((int)原版等级, 60);
            var 后段等级 = Math.Max(0, 原版等级 - 60);
            return 前段等级 * 计算每级成长(
                    当前基础五维BYTE[位置],
                    读取运行时职业(模组, unchecked((byte)(原版职业号 - 1))),
                    位置,
                    基础BYTE按有符号解释)
                + 后段等级 * 计算每级成长(
                    当前基础五维BYTE[位置],
                    读取运行时职业(模组, 原版职业号),
                    位置,
                    基础BYTE按有符号解释);
        }

        if (原版等级 < 60)
        {
            return 原版等级 * 计算每级成长(
                当前基础五维BYTE[位置],
                读取运行时职业(模组, 原版职业号),
                位置,
                基础BYTE按有符号解释);
        }

        if (原版等级 < 120)
        {
            return 60 * 计算每级成长(
                    当前基础五维BYTE[位置],
                    读取运行时职业(模组, unchecked((byte)(原版职业号 - 1))),
                    位置,
                    基础BYTE按有符号解释)
                + (原版等级 - 60) * 计算每级成长(
                    当前基础五维BYTE[位置],
                    读取运行时职业(模组, 原版职业号),
                    位置,
                    基础BYTE按有符号解释);
        }

        return 60 * 计算每级成长(
                当前基础五维BYTE[位置],
                读取运行时职业(模组, unchecked((byte)(原版职业号 - 1))),
                位置,
                基础BYTE按有符号解释)
            + 60 * 计算每级成长(
                当前基础五维BYTE[位置],
                读取运行时职业(模组, unchecked((byte)(原版职业号 - 2))),
                位置,
                基础BYTE按有符号解释)
            + (原版等级 - 120) * 计算每级成长(
                当前基础五维BYTE[位置],
                读取运行时职业(模组, 原版职业号),
                位置,
                基础BYTE按有符号解释);
    }

    /// <summary>
    /// 原版0x00414E1F和职业进阶最终重建共用的纯长期状态生产者。
    /// 调用者决定五个基础BYTE的来源与有符号解释；60/120分段只在
    /// <see cref="计算重建累计成长(只读模组包, IReadOnlyList{int}, int, int, int, bool)"/>
    /// 中实现一次。
    /// </summary>
    internal static 原版七项长期状态重建 重建七项长期状态(
        只读模组包 模组,
        人物运行状态 人物,
        int 职业号,
        int 人物等级,
        IReadOnlyList<int> 当前基础五维BYTE,
        bool 基础BYTE按有符号解释)
    {
        ArgumentNullException.ThrowIfNull(模组);
        ArgumentNullException.ThrowIfNull(人物);
        if (当前基础五维BYTE.Count != 5)
        {
            throw new ArgumentException("原版七项长期状态重建需要五个当前基础BYTE。", nameof(当前基础五维BYTE));
        }

        var 原版职业号 = unchecked((byte)职业号);
        var 原版等级 = unchecked((byte)人物等级);
        var 静态人物 = 读取静态人物(模组, 人物.静态人物号);
        var 职业 = 读取运行时职业(模组, 原版职业号);
        var 专属状态 = 人物.专属剧情状态.ToArray();
        var 五维 = new int[5];
        for (var 位置 = 0; 位置 < 五维.Length; 位置 += 1)
        {
            var 修正 = 人物.静态人物号 <= 102 && 位置 < 人物.五维剧情修正WORD.Count
                ? 人物.五维剧情修正WORD[位置]
                : 0;
            var 长期 = unchecked((ushort)(
                当前基础五维BYTE[位置]
                + 计算重建累计成长(
                    模组,
                    当前基础五维BYTE,
                    原版职业号,
                    原版等级,
                    位置,
                    基础BYTE按有符号解释)
                + 修正));
            五维[位置] = 长期;
            专属状态 = 写命名状态(专属状态, $"人物属性:{位置}", 长期);
        }

        return new 原版七项长期状态重建(
            人物 with
            {
                长期HP = unchecked((uint)(静态人物.初始HP + 原版等级 * 职业.HP成长)),
                长期MP = unchecked((byte)(静态人物.初始MP + 原版等级 * 职业.MP成长)),
                专属剧情状态 = 专属状态,
            },
            五维);
    }

    private static (战场单位状态 单位, 人物运行状态 人物) 升一级(
        只读模组包 模组,
        战场单位状态 单位,
        人物运行状态 人物)
    {
        var 职业 = 读取运行时职业(模组, 单位.职业号);
        var 新等级 = unchecked((byte)(单位.等级 + 1));
        var 临时状态 = 单位.临时状态.ToArray();
        var 专属状态 = 人物.专属剧情状态.ToArray();
        var 静态人物 = 读取静态人物(模组, 人物.静态人物号);
        for (var 位置 = 0; 位置 < 5; 位置 += 1)
        {
            var 原长期 = 读取长期五维(单位, 人物, 位置);
            var 新长期 = unchecked((ushort)(原长期 + 计算每级成长(静态人物, 职业, 位置)));
            临时状态 = 写命名状态(
                临时状态,
                $"{人物长期能力计算器.状态名称前缀}{位置}",
                新长期);
            专属状态 = 写命名状态(专属状态, $"人物属性:{位置}", 新长期);
        }

        人物 = 人物 with
        {
            等级 = 新等级,
            长期HP = unchecked((uint)(人物.长期HP + 职业.HP成长)),
            长期MP = unchecked((byte)(人物.长期MP + 职业.MP成长)),
            专属剧情状态 = 专属状态,
        };
        单位 = 单位 with { 等级 = 新等级, 临时状态 = 临时状态 };
        return (单位, 人物);
    }

    internal static int 计算职业进阶次数(int 职业号, int 等级)
    {
        var 原版职业号 = unchecked((byte)职业号);
        if (unchecked((sbyte)原版职业号) > -1)
        {
            return 0;
        }

        var 当前阶数 = 原版职业号 % 3;
        if (当前阶数 == 2)
        {
            return 0;
        }
        var 目标阶数 = Math.Min(unchecked((byte)等级) / 20, 2);
        return Math.Max(0, 目标阶数 - 当前阶数);
    }

    private static (战场单位状态 单位, 人物运行状态 人物) 重复职业进阶(
        只读模组包 模组,
        战场单位状态 单位,
        人物运行状态 人物,
        int 次数)
    {
        for (var 次数位置 = 0; 次数位置 < 次数; 次数位置 += 1)
        {
            var 旧职业 = 读取运行时职业(模组, 单位.职业号);
            人物 = 人物 with
            {
                长期HP = 饱和到WORD(人物.长期HP + 2L * 旧职业.HP成长),
                长期MP = Math.Min(byte.MaxValue, 人物.长期MP + 2 * 旧职业.MP成长),
            };
            // 0x41D517在写新职业BYTE以前先按追加后的长期值补满一次。
            // type83外层还会在全部装备复核完成后最终刷新，这里仍保留逐次状态顺序。
            var 特殊效果 = new 当前版本特殊效果规则(模组);
            单位 = 单位 with
            {
                HP = 特殊效果.计算最大HP(单位, 人物),
                MP = 特殊效果.计算最大MP(单位, 人物),
            };
            var 新职业号 = unchecked((byte)(单位.职业号 + 1));
            单位 = 单位 with { 职业号 = 新职业号 };
            人物 = 人物 with { 职业号 = 新职业号 };

            var 武器 = 复核单槽(
                模组,
                新职业号,
                单位.等级,
                装备槽位.武器,
                new 装备运行状态(
                    单位.武器号 < 0 ? null : 单位.武器号,
                    单位.武器等级,
                    单位.武器经验));
            var 防具 = 复核单槽(
                模组,
                新职业号,
                单位.等级,
                装备槽位.防具,
                new 装备运行状态(
                    单位.防具号 < 0 ? null : 单位.防具号,
                    单位.防具等级,
                    单位.防具经验));
            var 辅助 = 复核单槽(
                模组,
                新职业号,
                单位.等级,
                装备槽位.辅助,
                new 装备运行状态(
                    单位.辅助号 < 0 ? null : 单位.辅助号,
                    单位.辅助等级,
                    单位.辅助经验));
            单位 = 单位 with
            {
                武器号 = 武器.物品号 ?? -1,
                武器等级 = 武器.等级,
                武器经验 = 武器.经验,
                防具号 = 防具.物品号 ?? -1,
                防具等级 = 防具.等级,
                防具经验 = 防具.经验,
                辅助号 = 辅助.物品号 ?? -1,
                辅助等级 = 辅助.等级,
                辅助经验 = 辅助.经验,
            };
            人物 = 人物 with { 武器 = 武器, 防具 = 防具, 辅助 = 辅助 };
        }
        return (单位, 人物);
    }

    private static (战场单位状态 单位, 人物运行状态 人物) 重建最终长期属性(
        只读模组包 模组,
        战场单位状态 单位,
        人物运行状态 人物)
    {
        var 静态人物 = 读取静态人物(模组, 人物.静态人物号);
        var 重建 = 重建七项长期状态(
            模组,
            人物,
            单位.职业号,
            单位.等级,
            [静态人物.武力, 静态人物.统帅, 静态人物.智力, 静态人物.敏捷, 静态人物.士气],
            基础BYTE按有符号解释: false);
        var 临时状态 = 单位.临时状态.ToArray();
        for (var 位置 = 0; 位置 < 重建.五维.Count; 位置 += 1)
        {
            临时状态 = 写命名状态(
                临时状态,
                $"{人物长期能力计算器.状态名称前缀}{位置}",
                重建.五维[位置]);
        }

        单位 = 单位 with { 临时状态 = 临时状态 };
        return (单位, 重建.人物);
    }

    private static (战场单位状态 单位, 人物运行状态 人物) 同步长期五维与成长缓存(
        只读模组包 模组,
        战场单位状态 单位,
        人物运行状态 人物)
    {
        var 静态人物 = 读取静态人物(模组, 人物.静态人物号);
        var 职业 = 读取运行时职业(模组, 单位.职业号);
        var 临时状态 = 单位.临时状态.ToArray();
        var 专属状态 = 人物.专属剧情状态.ToArray();
        for (var 位置 = 0; 位置 < 5; 位置 += 1)
        {
            var 长期 = 读取长期五维(单位, 人物, 位置);
            临时状态 = 写命名状态(
                临时状态,
                $"{人物长期能力计算器.状态名称前缀}{位置}",
                长期);
            临时状态 = 写命名状态(
                临时状态,
                $"{人物长期能力计算器.成长状态名称前缀}{位置}",
                计算每级成长(静态人物, 职业, 位置));
            专属状态 = 写命名状态(专属状态, $"人物属性:{位置}", 长期);
        }
        单位 = 单位 with { 临时状态 = 临时状态 };
        人物 = 人物 with { 专属剧情状态 = 专属状态 };
        return (单位, 人物);
    }

    private static DATA人物 读取静态人物(只读模组包 模组, int 人物号) =>
        模组.DATA.人物.FirstOrDefault(项 => 项.人物号 == 人物号)
        ?? throw new InvalidDataException($"人物{人物号}没有DATA静态记录。");

    private static int 计算每级成长(DATA人物 人物, DATA职业详细 职业, int 位置)
        => 计算每级成长(读取静态五维(人物, 位置), 职业, 位置);

    private static int 计算每级成长(
        int 基础BYTE,
        DATA职业详细 职业,
        int 位置,
        bool 基础BYTE按有符号解释 = false)
    {
        var 资质值 = 基础BYTE按有符号解释
            ? unchecked((sbyte)(byte)基础BYTE)
            : 基础BYTE;
        var 资质档 = 资质值 switch
        {
            < 35 => 1,
            < 40 => 2,
            < 45 => 3,
            < 50 => 4,
            _ => 5,
        };
        return unchecked((byte)(职业.五项能力成长等级[位置] + 资质档)) >> 1;
    }

    private static int 读取静态五维(DATA人物 人物, int 位置) => 位置 switch
    {
        0 => 人物.武力,
        1 => 人物.统帅,
        2 => 人物.智力,
        3 => 人物.敏捷,
        4 => 人物.士气,
        _ => throw new ArgumentOutOfRangeException(nameof(位置)),
    };

    private static int 读取长期五维(
        战场单位状态 单位,
        人物运行状态 人物,
        int 位置) =>
        单位.临时状态.LastOrDefault(
            项 => 项.名称 == $"{人物长期能力计算器.状态名称前缀}{位置}")?.值
        ?? 人物.专属剧情状态.LastOrDefault(项 => 项.名称 == $"人物属性:{位置}")?.值
        ?? throw new InvalidDataException($"人物{人物.静态人物号}缺少第{位置}项长期能力。");

    private static 命名整数状态[] 写命名状态(
        IReadOnlyList<命名整数状态> 状态,
        string 名称,
        int 值)
    {
        var 结果 = 状态.ToArray();
        var 位置 = Array.FindLastIndex(结果, 项 => 项.名称 == 名称);
        if (位置 >= 0)
        {
            结果[位置] = 结果[位置] with { 值 = 值 };
            return 结果;
        }
        return [.. 结果, new 命名整数状态(名称, 值)];
    }

    private static long 饱和到WORD(long 值) => Math.Clamp(值, 0, ushort.MaxValue);
}
