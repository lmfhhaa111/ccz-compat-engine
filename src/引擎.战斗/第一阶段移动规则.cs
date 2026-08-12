using 引擎.核心.模组;
using 引擎.核心.状态;

namespace 引擎.战斗;

/// <summary>
/// 第一阶段共用的移动预算、地形消耗和“走到敌人身边就停”规则。
/// </summary>
public sealed class 第一阶段移动规则
{
    private const byte 移动与恶路效果 = 0x28;
    private readonly 只读模组包 模组;
    private readonly 当前版本特殊效果规则 特殊效果;

    public 第一阶段移动规则(只读模组包 模组)
    {
        this.模组 = 模组 ?? throw new ArgumentNullException(nameof(模组));
        特殊效果 = new 当前版本特殊效果规则(模组);
    }

    public int 取得最终移动力(战场单位状态 单位)
    {
        if ((取临时状态(单位, "异常状态位", 0) & 0x02) != 0)
        {
            return 0;
        }

        var 移动力 = (int)原版重复职业进阶与装备复核规则
            .读取运行时职业(模组, 单位.职业号)
            .移动力;
        移动力 += 特殊效果.取得装备效果值(单位, 0x28);

        return 取临时状态(单位, "能力档:5", 3) switch
        {
            <= 2 => Math.Max(0, 移动力 - 2),
            >= 4 => Math.Min(byte.MaxValue, 移动力 + 2),
            _ => 移动力,
        };
    }

    public IReadOnlyList<byte> 取得地形移动消耗(战场单位状态 单位)
    {
        var 职业系 = 第一阶段普通物理规则.职业转兵种系(单位.职业号);
        if (职业系 == 当前版本职业系40边界规则.哨兵兵种系)
        {
            // 0x43F7C3在进入地形表和装备修正前就返回AL=0xFF。
            // 因此三十种地形全部不可通行，黑玫瑰和汗血宝马也不能改写。
            return 当前版本职业系40边界规则.建立哨兵地形移动消耗();
        }
        if (职业系 < 0 || 职业系 >= 模组.DATA.职业地形.Count)
        {
            throw new InvalidDataException(
                $"职业{单位.职业号}换算出的职业系{职业系}越界。");
        }

        var 原消耗 = 模组.DATA.职业地形[职业系].三十种地形移动消耗;
        var 黑玫瑰或恶路 = 特殊效果.取得装备效果值(单位, 0x2A) != 0
            || 装备号(单位).Any(
                物品号 => 物品号 >= 0 && 取得物品(物品号).类型 == 移动与恶路效果);
        if (黑玫瑰或恶路)
        {
            return 原消耗
                .Select(消耗 => 消耗 == byte.MaxValue ? 消耗 : (byte)1)
                .ToArray();
        }

        if (特殊效果.取得装备效果值(单位, 0x5D) == 0)
        {
            return 原消耗;
        }

        // 汗血宝马保留逐格成本：高成本减1，原本绝对不可通行改为1。
        return 原消耗
            .Select(消耗 => 消耗 == byte.MaxValue
                ? (byte)1
                : (byte)Math.Max(1, 消耗 - 1))
            .ToArray();
    }

    public HashSet<坐标> 建立不可经过格(
        IReadOnlyList<战场单位状态> 全部单位,
        战场单位状态 行动者,
        bool 原版全局强制忽略异阵营占用 = false)
    {
        var 无视异阵营占用 = 应忽略异阵营占用(
            原版全局强制忽略异阵营占用,
            特殊效果.取得人物或职业词条值(行动者, 54),
            特殊效果.取得装备效果值(行动者, 0x5D));
        if (无视异阵营占用)
        {
            return [];
        }

        var 对手 = 全部单位
            .Where(项 => 项.参与战场
                && 项.记录号 != 行动者.记录号
                && !战场阵营关系.同一方(项.阵营, 行动者.阵营))
            .ToArray();
        var 结果 = 对手.Select(项 => 项.坐标).ToHashSet();
        if (应忽略敌方控制区(
            无视异阵营占用,
            特殊效果.取得人物或职业词条值(行动者, 55),
            特殊效果.取得装备效果值(行动者, 0x2A)))
        {
            return 结果;
        }
        foreach (var 对手单位 in 对手)
        {
            结果.Add(new 坐标(对手单位.坐标.X, 对手单位.坐标.Y - 1));
            结果.Add(new 坐标(对手单位.坐标.X + 1, 对手单位.坐标.Y));
            结果.Add(new 坐标(对手单位.坐标.X, 对手单位.坐标.Y + 1));
            结果.Add(new 坐标(对手单位.坐标.X - 1, 对手单位.坐标.Y));
        }

        return 结果;
    }

    public byte 读取雷具触发方式(byte 雷具物品号)
    {
        if (雷具物品号 == 0)
        {
            return byte.MaxValue;
        }
        if (雷具物品号 >= 模组.物品.Count
            || 模组.物品[雷具物品号].原始记录.Length <= 16)
        {
            throw new InvalidDataException($"雷具物品{雷具物品号}缺少25字节原始记录。");
        }
        return 模组.物品[雷具物品号].原始记录[16];
    }

    public HashSet<坐标> 建立不可经过格(
        IReadOnlyList<战场单位状态> 全部单位,
        IReadOnlyList<byte> 地图占用表,
        int 地图宽,
        int 地图高,
        战场单位状态 行动者,
        bool 原版全局强制忽略异阵营占用 = false)
    {
        var 无视异阵营占用 = 应忽略异阵营占用(
            原版全局强制忽略异阵营占用,
            特殊效果.取得人物或职业词条值(行动者, 54),
            特殊效果.取得装备效果值(行动者, 0x5D));
        if (无视异阵营占用)
        {
            return [];
        }

        var 按记录号 = 全部单位
            .Where(项 => 项.记录号 is >= 0 and <= 114)
            .ToDictionary(项 => 项.记录号);
        var 对手坐标 = new List<坐标>();
        for (var y = 0; y < 地图高; y += 1)
        {
            for (var x = 0; x < 地图宽; x += 1)
            {
                var 坐标 = new 坐标(x, y);
                var 记录号 = 原版战场占用表规则.读取(
                    地图占用表,
                    地图宽,
                    地图高,
                    坐标);
                if (记录号 == 原版战场占用表规则.空记录
                    || 记录号 == 行动者.记录号
                    || !按记录号.TryGetValue(记录号, out var 占用单位)
                    || 战场阵营关系.同一方(占用单位.阵营, 行动者.阵营))
                {
                    continue;
                }

                对手坐标.Add(坐标);
            }
        }

        var 结果 = 对手坐标.ToHashSet();
        if (应忽略敌方控制区(
            无视异阵营占用,
            特殊效果.取得人物或职业词条值(行动者, 55),
            特殊效果.取得装备效果值(行动者, 0x2A)))
        {
            return 结果;
        }
        foreach (var 坐标 in 对手坐标)
        {
            结果.Add(new 坐标(坐标.X, 坐标.Y - 1));
            结果.Add(new 坐标(坐标.X + 1, 坐标.Y));
            结果.Add(new 坐标(坐标.X, 坐标.Y + 1));
            结果.Add(new 坐标(坐标.X - 1, 坐标.Y));
        }

        return 结果;
    }

    /// <summary>
    /// 对应0x00403A6F。0x005000BF只在0x00411049调用强制移动的短暂期间置1；
    /// 否则合并人物/职业词条54和装备效果0x5D。
    /// </summary>
    internal static bool 应忽略异阵营占用(
        bool 原版全局强制忽略异阵营占用,
        int 人物职业词条54,
        int 装备效果5D) =>
        原版全局强制忽略异阵营占用
        || 人物职业词条54 != 0
        || 装备效果5D != 0;

    /// <summary>
    /// 对应0x00437D59在0x00403A6F之后的第二层门禁。
    /// 第一层已经放行时不会再建立控制区；否则词条55或装备效果0x2A
    /// 只放行敌人周围四格，敌人实际占用格仍不可经过。
    /// </summary>
    internal static bool 应忽略敌方控制区(
        bool 已忽略异阵营占用,
        int 人物职业词条55,
        int 装备效果2A) =>
        已忽略异阵营占用
        || 人物职业词条55 != 0
        || 装备效果2A != 0;

    private static IEnumerable<int> 装备号(战场单位状态 单位)
    {
        yield return 单位.武器号;
        yield return 单位.防具号;
        yield return 单位.辅助号;
    }

    private 引擎.数据.当前版本.DATA基础物品 取得物品(int 物品号)
    {
        if (物品号 < 0 || 物品号 >= 模组.物品.Count)
        {
            throw new InvalidDataException($"装备物品号{物品号}越界。");
        }

        return 模组.物品[物品号];
    }

    private static int 取临时状态(
        战场单位状态 单位,
        string 名称,
        int 默认值) =>
        单位.临时状态.FirstOrDefault(项 => 项.名称 == 名称)?.值 ?? 默认值;
}
