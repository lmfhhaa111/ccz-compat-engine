using 引擎.核心.模组;
using 引擎.核心.状态;
using 引擎.数据.当前版本;

namespace 引擎.战斗;

public enum 战斗能力
{
    外功,
    防御,
    内功,
    灵巧,
    重击,
}

public sealed record 普通物理计算过程(
    int 攻击灵巧,
    int 防守灵巧,
    int 命中率,
    bool 命中,
    int 攻击外功,
    int 防守防御,
    int 攻击地形发挥,
    int 防守地形发挥,
    int 地形后攻击,
    int 地形后防御,
    int 兵种相克倍率,
    int 随机波动,
    int 最终伤害);

public sealed class 第一阶段普通物理规则
{
    private readonly 只读模组包 模组;
    private readonly 第一阶段战场地图 地图;
    private readonly 当前版本战斗常量 常量;

    public 第一阶段普通物理规则(只读模组包 模组, 第一阶段战场地图 地图)
    {
        this.模组 = 模组 ?? throw new ArgumentNullException(nameof(模组));
        this.地图 = 地图 ?? throw new ArgumentNullException(nameof(地图));
        常量 = 模组.读取已核对Json<当前版本战斗常量>("数据/当前版本战斗常量.json");
        if (!string.Equals(常量.协议, 当前版本战斗常量表.协议, StringComparison.Ordinal)
            || 常量.普通物理兵种相克倍率.Count != 1600
            || 常量.目标兵种系招式承伤倍率.Count != 40)
        {
            throw new InvalidDataException("当前版本战斗常量的协议或尺寸不正确。");
        }
    }

    public int 计算有效能力(战场单位状态 单位, 战斗能力 能力)
    {
        var 人物 = 模组.DATA.人物[单位.静态人物号];
        var 职业 = 模组.DATA.职业详细[单位.职业号];
        var 位置 = (int)能力;
        var 基本值 = 位置 switch
        {
            0 => 人物.武力,
            1 => 人物.统帅,
            2 => 人物.智力,
            3 => 人物.敏捷,
            4 => 人物.士气,
            _ => throw new ArgumentOutOfRangeException(nameof(能力)),
        };
        var 人物资质档 = 基本值 switch
        {
            < 70 => 1,
            < 80 => 2,
            < 90 => 3,
            < 100 => 4,
            _ => 5,
        };
        var 职业成长档 = 职业.五项能力成长等级[位置];
        if (职业成长档 is < 1 or > 5)
        {
            throw new InvalidDataException(
                $"职业{单位.职业号}的{能力}成长档{职业成长档}不在1至5。");
        }

        var 结果 = 基本值 / 2
            + 单位.等级 * ((人物资质档 + 职业成长档) / 2)
            + 计算普通装备加成(单位, 能力);
        var 临时档 = 取临时状态(单位, $"能力档:{位置}", 3);
        结果 = 临时档 switch
        {
            >= 4 => Math.Min(9999, 结果 * 12 / 10),
            3 => 结果,
            <= 2 => 结果 * 7 / 10,
        };
        return Math.Max(1, Math.Min(9999, 结果));
    }

    public 普通物理计算过程 计算(
        战场单位状态 攻击者,
        战场单位状态 目标,
        兼容随机数 随机,
        bool 反击阶段 = false)
    {
        var 攻击灵巧 = 计算有效能力(攻击者, 战斗能力.灵巧);
        var 防守灵巧 = 计算有效能力(目标, 战斗能力.灵巧);
        var 命中率 = 计算基础命中率(攻击灵巧, 防守灵巧);
        var 命中 = 随机.概率判断(命中率);
        if (!命中 && 命中率 >= 85)
        {
            命中 = 随机.概率判断(命中率 - 10);
        }

        var 攻击外功 = 计算有效能力(攻击者, 战斗能力.外功);
        var 防守防御 = 计算有效能力(目标, 战斗能力.防御);
        var 攻击地形 = 取得地形发挥(攻击者);
        var 防守地形 = 取得地形发挥(目标);
        var A = 攻击外功 * 攻击地形 / 10;
        var D = 防守防御 * 防守地形 / 10;
        if (!命中)
        {
            return new 普通物理计算过程(
                攻击灵巧, 防守灵巧, 命中率, false,
                攻击外功, 防守防御, 攻击地形, 防守地形,
                A, D, 100, 0, 0);
        }

        var 伤害 = 攻击者.等级 + 25;
        伤害 = A >= D
            ? 伤害 + (A - D) / 2
            : Math.Max(1, 伤害 - (D - A) / 2);
        var 攻击系 = 职业转兵种系(攻击者.职业号);
        var 防守系 = 职业转兵种系(目标.职业号);
        var 相克倍率 = 常量.普通物理兵种相克倍率[攻击系 * 40 + 防守系];
        伤害 = 伤害 * 相克倍率 / 100;
        if (反击阶段)
        {
            伤害 = Math.Max(1, 伤害 * 3 / 4);
        }

        var 波动索引 = 随机.小于(7);
        var 波动 = 波动索引 switch
        {
            0 => 0,
            1 => -1,
            2 => -2,
            _ => 波动索引 - 2,
        };
        伤害 = Math.Max(1, 伤害 + 波动);
        return new 普通物理计算过程(
            攻击灵巧, 防守灵巧, 命中率, true,
            攻击外功, 防守防御, 攻击地形, 防守地形,
            A, D, 相克倍率, 波动, Math.Min(伤害, 目标.HP));
    }

    public int 预览确定性伤害(战场单位状态 攻击者, 战场单位状态 目标)
    {
        var A = 计算有效能力(攻击者, 战斗能力.外功) * 取得地形发挥(攻击者) / 10;
        var D = 计算有效能力(目标, 战斗能力.防御) * 取得地形发挥(目标) / 10;
        var 伤害 = 攻击者.等级 + 25;
        伤害 = A >= D
                ? 伤害 + (A - D) / 2
                : Math.Max(1, 伤害 - (D - A) / 2);
        var 攻击系 = 职业转兵种系(攻击者.职业号);
        var 防守系 = 职业转兵种系(目标.职业号);
        伤害 = 伤害 * 常量.普通物理兵种相克倍率[攻击系 * 40 + 防守系] / 100;
        return Math.Min(Math.Max(1, 伤害), 目标.HP);
    }

    public int 取得当前地形发挥(战场单位状态 单位) => 取得地形发挥(单位);

    public static int 计算基础命中率(int 攻击灵巧, int 防守灵巧)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(攻击灵巧, 1);
        ArgumentOutOfRangeException.ThrowIfLessThan(防守灵巧, 1);
        if (攻击灵巧 >= 2 * 防守灵巧)
        {
            return 100;
        }

        if (攻击灵巧 >= 防守灵巧)
        {
            return 90 + 10 * (攻击灵巧 - 防守灵巧) / 防守灵巧;
        }

        var 二分之一 = Math.Max(1, 防守灵巧 / 2);
        if (攻击灵巧 >= 二分之一)
        {
            return 60 + 30 * (攻击灵巧 - 二分之一) / 二分之一;
        }

        var 三分之一 = Math.Max(1, 防守灵巧 / 3);
        return 30 + 30 * Math.Max(攻击灵巧 - 三分之一, 0) / 三分之一;
    }

    public static int 计算连续或重击概率(int 攻击能力, int 防守能力)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(攻击能力, 1);
        ArgumentOutOfRangeException.ThrowIfLessThan(防守能力, 1);
        if (攻击能力 >= 3 * 防守能力)
        {
            return 100;
        }

        if (攻击能力 >= 2 * 防守能力)
        {
            return 20 + 80 * (攻击能力 - 2 * 防守能力) / 防守能力;
        }

        if (攻击能力 >= 防守能力)
        {
            return 2 + 18 * (攻击能力 - 防守能力) / 防守能力;
        }

        return 1;
    }

    private int 取得地形发挥(战场单位状态 单位)
    {
        var 职业系 = 职业转兵种系(单位.职业号);
        if (职业系 < 0 || 职业系 >= 模组.DATA.职业地形.Count)
        {
            throw new InvalidDataException($"职业{单位.职业号}的职业系{职业系}越界。");
        }

        var 地形号 = 地图.取得地形(单位.坐标);
        return 模组.DATA.职业地形[职业系].三十种地形表现[地形号];
    }

    private int 计算普通装备加成(战场单位状态 单位, 战斗能力 能力)
    {
        var 合计 = 0;
        foreach (var 物品号 in new[] { 单位.武器号, 单位.防具号, 单位.辅助号 })
        {
            if (物品号 < 0)
            {
                continue;
            }

            if (物品号 >= 模组.DATA.基础物品.Count)
            {
                throw new InvalidDataException($"装备物品号{物品号}越界。");
            }

            var 物品 = 模组.DATA.基础物品[物品号];
            if (能力 == 战斗能力.外功 && 物品.类型 <= 12)
            {
                合计 += 物品.初始能力;
            }
            else if (能力 == 战斗能力.防御 && 物品.类型 is >= 13 and <= 15)
            {
                合计 += 物品.初始能力;
            }
        }

        return 合计;
    }

    private static int 取临时状态(战场单位状态 单位, string 名称, int 默认值) =>
        单位.临时状态.FirstOrDefault(项 => 项.名称 == 名称)?.值 ?? 默认值;

    public static int 职业转兵种系(int 职业号) =>
        职业号 < 60 ? 职业号 / 3 : 职业号 - 40;
}
