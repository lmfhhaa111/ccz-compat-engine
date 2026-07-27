using 引擎.核心.模组;
using 引擎.核心.状态;
using 引擎.数据.当前版本;
using System.Globalization;

namespace 引擎.战斗;

public sealed record 第一阶段招式结算(
    int 招式号,
    int MP消耗,
    IReadOnlyList<int> 命中目标记录号,
    IReadOnlyList<int> 未命中目标记录号,
    IReadOnlyList<命名整数状态> 目标伤害,
    战场单位状态[] 单位,
    随机数状态 随机数);

public sealed record 第一阶段物品结算(
    int 物品号,
    int 目标记录号,
    int 实际恢复HP,
    战场单位状态[] 单位,
    背包和金钱状态 背包和金钱);

/// <summary>
/// 第一场战斗实际会用到的招式和恢复药规则。
/// 当前MOD专属的招式威力、兵种承伤和天气表来自转换包，不写死在运行流程里。
/// </summary>
public sealed class 第一阶段招式与物品规则
{
    private readonly 只读模组包 模组;
    private readonly 第一阶段普通物理规则 普通物理;
    private readonly 当前版本战斗常量 常量;

    public 第一阶段招式与物品规则(只读模组包 模组, 第一阶段战场地图 地图)
    {
        this.模组 = 模组 ?? throw new ArgumentNullException(nameof(模组));
        普通物理 = new 第一阶段普通物理规则(模组, 地图);
        常量 = 模组.读取已核对Json<当前版本战斗常量>("数据/当前版本战斗常量.json");
        if (常量.五类六段实际天气.Count != 30)
        {
            throw new InvalidDataException("当前版本五类六段天气表必须正好有30项。");
        }
    }

    public IReadOnlyList<int> 取得职业已学招式(战场单位状态 单位) =>
        模组.DATA.招式
            .Where(招式 =>
                招式.招式号 >= 2
                && 单位.职业号 >= 0
                && 单位.职业号 < 招式.八十职业学习等级.Length
                && 招式.八十职业学习等级[单位.职业号] is > 0 and <= 99
                && 单位.等级 >= 招式.八十职业学习等级[单位.职业号])
            .Select(招式 => 招式.招式号)
            .ToArray();

    public bool 在招式施法范围(int 招式号, 坐标 施法者, 坐标 目标)
    {
        var 招式 = 取得招式(招式号);
        var 距离 = Math.Abs(施法者.X - 目标.X) + Math.Abs(施法者.Y - 目标.Y);
        return 招式.施法范围模板号 switch
        {
            6 => 距离 is >= 1 and <= 2,
            12 => 距离 is >= 1 and <= 3,
            13 => 距离 is >= 1 and <= 4,
            _ => throw new NotSupportedException(
                $"第一场战斗尚未核对施法范围模板{招式.施法范围模板号}。"),
        };
    }

    public 第一阶段招式结算 施放(
        游戏状态 状态,
        int 施法者记录号,
        int 招式号,
        int 首目标记录号)
    {
        var 单位 = 状态.战场.单位.ToArray();
        var 施法位置 = Array.FindIndex(单位, 项 => 项.记录号 == 施法者记录号 && 项.在场);
        var 首目标位置 = Array.FindIndex(单位, 项 => 项.记录号 == 首目标记录号 && 项.在场);
        if (施法位置 < 0 || 首目标位置 < 0)
        {
            throw new InvalidOperationException("施法者或首目标已经不在场。");
        }

        var 施法者 = 单位[施法位置];
        var 首目标 = 单位[首目标位置];
        var 招式 = 取得招式(招式号);
        if (!取得职业已学招式(施法者).Contains(招式号))
        {
            throw new InvalidOperationException(
                $"{施法者记录号}号单位当前职业和等级没有学会{招式.名称}。");
        }

        if (施法者.MP < 招式.MP消耗)
        {
            throw new InvalidOperationException($"{招式.名称}需要{招式.MP消耗}MP。");
        }

        if (战场阵营关系.同一方(施法者.阵营, 首目标.阵营)
            || !在招式施法范围(招式号, 施法者.坐标, 首目标.坐标))
        {
            throw new InvalidOperationException("招式首目标的阵营或距离不合法。");
        }

        施法者 = 施法者 with
        {
            朝向 = 计算朝向(施法者.坐标, 首目标.坐标),
        };
        单位[施法位置] = 施法者;
        var 补充 = 常量.第一战招式.SingleOrDefault(项 => 项.招式号 == 招式号)
            ?? throw new NotSupportedException($"第一场战斗尚未核对招式{招式号}的运行参数。");
        var 目标位置 = 取得效果目标位置(单位, 施法者, 首目标, 招式.效果范围模板号);
        var 随机 = new 兼容随机数(状态.随机数);
        var 命中 = new List<int>();
        var 未命中 = new List<int>();
        var 伤害 = new List<命名整数状态>();
        var 最高人物经验候选 = 0;
        foreach (var 位置 in 目标位置)
        {
            var 目标 = 单位[位置];
            var 命中率 = 计算招式命中率(施法者, 目标);
            var 本次命中 = 随机.概率判断(命中率);
            if (!本次命中 && 命中率 >= 85)
            {
                本次命中 = 随机.概率判断(命中率 - 10);
            }

            if (!本次命中)
            {
                未命中.Add(目标.记录号);
                最高人物经验候选 = Math.Max(
                    最高人物经验候选,
                    第一阶段行动效果规则.计算人物经验候选(
                        施法者,
                        目标,
                        false));
                continue;
            }

            命中.Add(目标.记录号);
            if (招式.效果类别 is 0 or 1 or 3)
            {
                var 本次伤害 = 计算招式伤害(
                    状态,
                    施法者,
                    目标,
                    补充,
                    随机);
                var HP = Math.Max(0, 目标.HP - 本次伤害);
                单位[位置] = 目标 with
                {
                    HP = HP,
                    在场 = HP > 0,
                    累计受击次数 = 目标.累计受击次数 + 1,
                };
                单位[位置] = 第一阶段行动效果规则.增加SP(
                    单位[位置],
                    本次伤害);
                最高人物经验候选 = Math.Max(
                    最高人物经验候选,
                    第一阶段行动效果规则.计算人物经验候选(
                        施法者,
                        目标,
                        HP == 0));
                伤害.Add(
                    new 命名整数状态(
                        目标.记录号.ToString(CultureInfo.InvariantCulture),
                        本次伤害));
            }
            else if (招式.效果类别 == 9 && 招式号 == 23)
            {
                var 状态表 = 目标.临时状态.ToList();
                var 原档 = 状态表.FirstOrDefault(项 => 项.名称 == "能力档:3")?.值 ?? 3;
                写命名值(状态表, "能力档:3", 原档 > 3 ? 3 : 0);
                单位[位置] = 目标 with { 临时状态 = 状态表 };
                最高人物经验候选 = Math.Max(
                    最高人物经验候选,
                    第一阶段行动效果规则.计算人物经验候选(
                        施法者,
                        目标,
                        false));
            }
            else
            {
                throw new NotSupportedException(
                    $"第一场战斗尚未核对招式{招式号}的效果类别{招式.效果类别}。");
            }
        }

        单位[施法位置] = 第一阶段行动效果规则.增加人物经验(
            单位[施法位置],
            最高人物经验候选);
        单位[施法位置] = 第一阶段行动效果规则.增加SP(
            单位[施法位置] with { MP = 单位[施法位置].MP - 招式.MP消耗 },
            招式.MP消耗 * 2);
        return new 第一阶段招式结算(
            招式号,
            招式.MP消耗,
            命中,
            未命中,
            伤害,
            单位,
            随机.导出($"施放招式:{招式号}"));
    }

    public int 预览确定性招式伤害(
        游戏状态 状态,
        战场单位状态 施法者,
        int 招式号,
        战场单位状态 目标)
    {
        var 招式 = 取得招式(招式号);
        if (招式.效果类别 is not (0 or 1 or 3))
        {
            return 0;
        }

        var 补充 = 常量.第一战招式.SingleOrDefault(项 => 项.招式号 == 招式号)
            ?? throw new NotSupportedException($"第一场战斗尚未核对招式{招式号}的运行参数。");
        return Math.Min(
            目标.HP,
            Math.Max(1, 计算招式基础伤害(状态, 施法者, 目标, 补充)));
    }

    public 第一阶段物品结算 使用恢复药(
        游戏状态 状态,
        int 使用者记录号,
        int 物品号,
        int 目标记录号)
    {
        var 单位 = 状态.战场.单位.ToArray();
        var 使用位置 = Array.FindIndex(单位, 项 => 项.记录号 == 使用者记录号 && 项.在场);
        var 目标位置 = Array.FindIndex(单位, 项 => 项.记录号 == 目标记录号 && 项.在场);
        if (使用位置 < 0 || 目标位置 < 0)
        {
            throw new InvalidOperationException("物品使用者或目标已经不在场。");
        }

        var 使用者 = 单位[使用位置];
        var 目标 = 单位[目标位置];
        var 物品 = 物品号 >= 0 && 物品号 < 模组.物品.Count
            ? 模组.物品[物品号]
            : throw new InvalidOperationException($"物品号{物品号}越界。");
        if (物品.类型 != 71)
        {
            throw new NotSupportedException($"第一场战斗只核对了71类恢复药，{物品.名称}不是该类型。");
        }

        if (!战场阵营关系.同一方(使用者.阵营, 目标.阵营)
            || Math.Abs(使用者.坐标.X - 目标.坐标.X)
                + Math.Abs(使用者.坐标.Y - 目标.坐标.Y) > 1)
        {
            throw new InvalidOperationException("恢复药只能给自己或相邻的同阵营人物使用。");
        }

        var 背包 = 状态.背包和金钱.物品.ToList();
        var 背包位置 = 背包.FindIndex(项 => 项.物品号 == 物品号);
        if (背包位置 < 0 || 背包[背包位置].数量 <= 0)
        {
            throw new InvalidOperationException($"背包里没有{物品.名称}。");
        }

        var 人物 = 模组.DATA.人物[目标.静态人物号];
        var 职业 = 模组.DATA.职业详细[目标.职业号];
        var HP上限 = 人物.初始HP + 目标.等级 * 职业.HP成长;
        var 实际恢复 = Math.Min(物品.初始能力, Math.Max(0, HP上限 - 目标.HP));
        单位[目标位置] = 第一阶段行动效果规则.增加SP(
            目标 with { HP = 目标.HP + 实际恢复 },
            实际恢复);
        var 剩余 = 背包[背包位置].数量 - 1;
        if (剩余 == 0)
        {
            背包.RemoveAt(背包位置);
        }
        else
        {
            背包[背包位置] = 背包[背包位置] with { 数量 = 剩余 };
        }

        return new 第一阶段物品结算(
            物品号,
            目标记录号,
            实际恢复,
            单位,
            状态.背包和金钱 with { 物品 = 背包 });
    }

    private int 计算招式命中率(战场单位状态 施法者, 战场单位状态 目标)
    {
        var 攻击 = 普通物理.计算有效能力(施法者, 战斗能力.内功)
            + 普通物理.计算有效能力(施法者, 战斗能力.重击);
        var 防守 = 普通物理.计算有效能力(目标, 战斗能力.内功)
            + 普通物理.计算有效能力(目标, 战斗能力.重击);
        return 第一阶段普通物理规则.计算基础命中率(攻击, 防守);
    }

    private int 计算招式伤害(
        游戏状态 状态,
        战场单位状态 施法者,
        战场单位状态 目标,
        当前版本招式补充常量 补充,
        兼容随机数 随机)
    {
        var 结果 = 计算招式基础伤害(状态, 施法者, 目标, 补充);
        var 波动索引 = 随机.小于(7);
        var 波动 = 波动索引 switch
        {
            0 => 0,
            1 => -1,
            2 => -2,
            _ => 波动索引 - 2,
        };
        return Math.Min(目标.HP, Math.Max(1, 结果 + 波动));
    }

    private int 计算招式基础伤害(
        游戏状态 状态,
        战场单位状态 施法者,
        战场单位状态 目标,
        当前版本招式补充常量 补充)
    {
        var 进攻 = (战斗招式进攻能力)补充.进攻能力 switch
        {
            战斗招式进攻能力.内功 =>
                普通物理.计算有效能力(施法者, 战斗能力.内功),
            战斗招式进攻能力.灵巧一倍半 =>
                普通物理.计算有效能力(施法者, 战斗能力.灵巧) * 3 / 2,
            战斗招式进攻能力.重击一倍半 =>
                普通物理.计算有效能力(施法者, 战斗能力.重击) * 3 / 2,
            _ => throw new InvalidDataException($"不认识招式进攻能力{补充.进攻能力}。"),
        };
        var 抵抗 = 普通物理.计算有效能力(
            目标,
            (战斗招式进攻能力)补充.进攻能力 == 战斗招式进攻能力.灵巧一倍半
                ? 战斗能力.灵巧
                : (战斗招式进攻能力)补充.进攻能力 == 战斗招式进攻能力.重击一倍半
                    ? 战斗能力.重击
                    : 战斗能力.内功);
        var 结果 = Math.Max(0, 施法者.等级 + 25 + (进攻 - 抵抗) / 3);
        结果 = 结果 * 补充.威力百分比 / 100;
        var 目标系 = 第一阶段普通物理规则.职业转兵种系(目标.职业号);
        结果 = 结果 * 常量.目标兵种系招式承伤倍率[目标系] / 100;
        if (补充.受雨雪天气增伤 && 取得实际天气(状态) >= 2)
        {
            结果 = 结果 * 125 / 100;
        }

        var 方向加成率 = 第一阶段普通物理规则.计算方向加成率(
            施法者.坐标,
            目标.坐标,
            目标.朝向);
        结果 += 结果 * 方向加成率 / 100;
        return 结果;
    }

    private int 取得实际天气(游戏状态 状态)
    {
        var 类别 = 状态.战场.临时全局值
            .FirstOrDefault(项 => 项.名称 == "天气类别")?.值
            ?? throw new InvalidOperationException("战场没有天气类别。");
        var 序号 = 状态.战场.天气;
        if (类别 is < 0 or > 4 || 序号 is < 0 or > 5)
        {
            throw new InvalidDataException($"天气类别{类别}或六段序号{序号}越界。");
        }

        return 常量.五类六段实际天气[类别 * 6 + 序号];
    }

    private DATA招式 取得招式(int 招式号) =>
        招式号 >= 0 && 招式号 < 模组.DATA.招式.Count
            ? 模组.DATA.招式[招式号]
            : throw new InvalidOperationException($"招式号{招式号}越界。");

    private static int[] 取得效果目标位置(
        IReadOnlyList<战场单位状态> 单位,
        战场单位状态 施法者,
        战场单位状态 首目标,
        int 效果模板)
    {
        var 目标格 = new HashSet<坐标> { 首目标.坐标 };
        if (效果模板 == 1)
        {
            目标格.Add(new 坐标(首目标.坐标.X, 首目标.坐标.Y - 1));
            目标格.Add(new 坐标(首目标.坐标.X + 1, 首目标.坐标.Y));
            目标格.Add(new 坐标(首目标.坐标.X, 首目标.坐标.Y + 1));
            目标格.Add(new 坐标(首目标.坐标.X - 1, 首目标.坐标.Y));
        }
        else if (效果模板 == 4)
        {
            目标格.Add(
                new 坐标(
                    首目标.坐标.X + Math.Sign(首目标.坐标.X - 施法者.坐标.X),
                    首目标.坐标.Y + Math.Sign(首目标.坐标.Y - 施法者.坐标.Y)));
        }
        else if (效果模板 != 0)
        {
            throw new NotSupportedException($"第一场战斗尚未核对招式效果范围模板{效果模板}。");
        }

        return 单位
            .Select((目标, 位置) => (目标, 位置))
            .Where(项 => 项.目标.在场
                && !战场阵营关系.同一方(项.目标.阵营, 施法者.阵营)
                && 目标格.Contains(项.目标.坐标))
            .Select(项 => 项.位置)
            .ToArray();
    }

    private static void 写命名值(List<命名整数状态> 状态, string 名称, int 值)
    {
        var 位置 = 状态.FindIndex(项 => 项.名称 == 名称);
        if (位置 >= 0)
        {
            状态[位置] = 状态[位置] with { 值 = 值 };
        }
        else
        {
            状态.Add(new 命名整数状态(名称, 值));
        }
    }

    private static int 计算朝向(坐标 起点, 坐标 目标)
    {
        var dx = 目标.X - 起点.X;
        var dy = 目标.Y - 起点.Y;
        return Math.Abs(dx) > Math.Abs(dy)
            ? dx >= 0 ? 1 : 3
            : dy >= 0 ? 2 : 0;
    }
}
