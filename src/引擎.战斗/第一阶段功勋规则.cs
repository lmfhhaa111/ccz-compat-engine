using System.Buffers.Binary;
using 引擎.核心.模组;
using 引擎.核心.状态;

namespace 引擎.战斗;

/// <summary>
/// 对应原版0x44EEC5 -&gt; 0x44EBF9 -&gt; 0x42A9C4/0x42AB8E。
/// 这里只落可序列化的功勋结果，不负责胜利画面和人物资料窗。
/// </summary>
public sealed class 第一阶段功勋规则
{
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
