using 引擎.核心.模组;
using 引擎.核心.状态;
using 引擎.数据.当前版本;
using System.Globalization;

namespace 引擎.战斗;

public sealed record 第一阶段招式结算(
    int 招式号,
    int MP消耗,
    IReadOnlyList<int> 目标记录号,
    IReadOnlyList<int> 命中目标记录号,
    IReadOnlyList<int> 未命中目标记录号,
    IReadOnlyList<命名整数状态> 目标伤害,
    战场单位状态[] 单位,
    随机数状态 随机数,
    背包和金钱状态 背包和金钱,
    int? 新天气序号 = null,
    IReadOnlyList<战斗目标效果动画状态>? 目标后续动画 = null,
    坐标? 表现中心坐标 = null);

public sealed record 第一阶段物品结算(
    int 物品号,
    int 目标记录号,
    int 实际恢复HP,
    int 实际恢复MP,
    string 效果说明,
    战场单位状态[] 单位,
    背包和金钱状态 背包和金钱,
    队伍与人物状态 队伍与人物);

/// <summary>
/// 第一场战斗实际会用到的招式和恢复药规则。
/// 当前MOD专属的招式威力、兵种承伤和天气表来自转换包，不写死在运行流程里。
/// </summary>
public sealed class 第一阶段招式与物品规则
{
    private static readonly int[] 四神终极招式号 = [66, 67, 68, 69];
    private readonly 只读模组包 模组;
    private readonly 第一阶段战场地图 地图;
    private readonly 第一阶段普通物理规则 普通物理;
    private readonly 当前版本战斗常量 常量;
    private readonly 当前版本特殊效果规则 特殊效果;

    public 第一阶段招式与物品规则(只读模组包 模组, 第一阶段战场地图 地图)
    {
        this.模组 = 模组 ?? throw new ArgumentNullException(nameof(模组));
        this.地图 = 地图 ?? throw new ArgumentNullException(nameof(地图));
        普通物理 = new 第一阶段普通物理规则(模组, 地图);
        特殊效果 = new 当前版本特殊效果规则(模组);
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
            .Concat(单位.剧情已学招式号 ?? Array.Empty<int>())
            .Where(招式号 => 模组.DATA.招式.Any(招式 => 招式.招式号 == 招式号))
            .Distinct()
            .Order()
            .ToArray();

    public IReadOnlyList<int> 取得战场可用招式(
        战场单位状态 单位,
        IReadOnlyList<战场单位状态> 全部单位)
    {
        var 结果 = 取得职业已学招式(单位).ToHashSet();
        // 大燕国玉玺不是“已经学会”这四招，而是补上原程序的第七类
        // 四神招式资格。加入菜单以后仍照常检查MP、目标和天气。
        if (特殊效果.取得装备效果值(单位, 0x3A) != 0)
        {
            结果.UnionWith(四神终极招式号);
        }
        if (特殊效果.取得人物或职业词条值(单位, 45) == 0
            && 特殊效果.取得装备效果值(单位, 0x3B) == 0)
        {
            return 结果.Order().ToArray();
        }

        foreach (var 邻居 in 全部单位.Where(项 => 项.参与战场 && 项.记录号 != 单位.记录号
                     && Math.Abs(项.坐标.X - 单位.坐标.X) + Math.Abs(项.坐标.Y - 单位.坐标.Y) == 1))
        {
            结果.UnionWith(取得职业已学招式(邻居));
        }
        return 结果.Order().ToArray();
    }

    public bool 在招式施法范围(int 招式号, 坐标 施法者, 坐标 目标)
    {
        var 招式 = 取得招式(招式号);
        var 距离 = Math.Abs(施法者.X - 目标.X) + Math.Abs(施法者.Y - 目标.Y);
        return 招式.施法范围模板号 switch
        {
            1 => Math.Max(Math.Abs(施法者.X - 目标.X), Math.Abs(施法者.Y - 目标.Y)) == 1,
            5 => (施法者.X == 目标.X || 施法者.Y == 目标.Y) && 距离 is >= 1 and <= 2,
            6 => 距离 is >= 1 and <= 2,
            10 => 距离 > 0,
            11 => 距离 == 0,
            12 => 距离 is >= 1 and <= 3,
            13 => 距离 is >= 1 and <= 4,
            _ => false,
        };
    }

    public bool 招式目标同阵营(int 招式号)
    {
        var 分派 = 取得招式补充(招式号).执行分派;
        return 分派 is >= 13 and <= 25 or 29 or 31 or 33;
    }

    public bool 招式直接作用自己(int 招式号)
    {
        var 分派 = 取得招式补充(招式号).执行分派;
        return 分派 is 22 or 23 or 24 or 25 or 31;
    }

    public bool 招式进入额外移动(int 招式号) =>
        取得招式补充(招式号).执行分派 == 31;

    public int 取得招式MP消耗(int 招式号) =>
        取得招式(招式号).MP消耗;

    public int 预览招式命中率(
        游戏状态 状态,
        战场单位状态 施法者,
        int 招式号,
        战场单位状态 目标,
        IReadOnlyList<战场单位状态>? 全部单位 = null) =>
        计算招式命中率(状态, 施法者, 招式号, 目标, 全部单位);

    public IReadOnlyList<int> 预览招式目标记录号(
        IReadOnlyList<战场单位状态> 单位,
        战场单位状态 施法者,
        int 招式号,
        战场单位状态 首目标)
    {
        var 招式 = 取得招式(招式号);
        var 补充 = 取得招式补充(招式号);
        return 取得效果目标位置(
                单位,
                施法者,
                首目标,
                招式.效果范围模板号,
                招式目标同阵营(招式号),
                补充.执行分派)
            .Select(位置 => 单位[位置].记录号)
            .ToArray();
    }

    public bool 招式天气允许(游戏状态 状态, int 招式号)
    {
        var 实际天气 = 取得实际天气(状态);
        return 招式号 switch
        {
            66 => 实际天气 is 2 or 3 or 4,
            67 => 实际天气 == 0,
            68 => 实际天气 == 1,
            _ => true,
        };
    }

    public 第一阶段招式结算 施放(
        游戏状态 状态,
        int 施法者记录号,
        int 招式号,
        int 首目标记录号,
        bool 延后额外移动结算 = false,
        bool 免费追加施放 = false)
    {
        var 单位 = 状态.战场.单位.ToArray();
        var 自动用药背包 = 状态.背包和金钱.物品.ToList();
        var 施法位置 = Array.FindIndex(单位, 项 => 项.记录号 == 施法者记录号 && 项.参与战场);
        var 首目标位置 = Array.FindIndex(单位, 项 => 项.记录号 == 首目标记录号 && 项.参与战场);
        if (施法位置 < 0 || 首目标位置 < 0)
        {
            throw new InvalidOperationException("施法者或首目标已经不在场。");
        }

        var 施法者 = 单位[施法位置];
        var 首目标 = 单位[首目标位置];
        var 招式 = 取得招式(招式号);
        var 补充 = 取得招式补充(招式号);
        if (((施法者.临时状态.FirstOrDefault(项 => 项.名称 == "异常状态位")?.值 ?? 0) & 0x04) != 0)
        {
            throw new InvalidOperationException("施法者处于禁咒状态，不能使用招式。");
        }
        if (!招式天气允许(状态, 招式号))
        {
            throw new InvalidOperationException($"当前天气不能使用{招式.名称}。");
        }
        if (!取得战场可用招式(施法者, 单位).Contains(招式号))
        {
            throw new InvalidOperationException(
                $"{施法者记录号}号单位当前职业和等级没有学会{招式.名称}。");
        }

        var 实际MP消耗 = 免费追加施放 ? 0 : 计算实际MP消耗(施法者, 招式.MP消耗);
        if (!免费追加施放 && 施法者.MP < 招式.MP消耗)
        {
            throw new InvalidOperationException($"{招式.名称}需要{招式.MP消耗}MP。");
        }

        var 目标应同方 = 招式目标同阵营(招式号);
        if (战场阵营关系.同一方(施法者.阵营, 首目标.阵营) != 目标应同方
            || !在招式施法范围(招式号, 施法者.坐标, 首目标.坐标))
        {
            throw new InvalidOperationException("招式首目标的阵营或距离不合法。");
        }

        施法者 = 施法者 with
        {
            朝向 = 计算朝向(施法者.坐标, 首目标.坐标),
        };
        单位[施法位置] = 施法者;
        var 目标位置 = 取得效果目标位置(
            单位,
            施法者,
            首目标,
            招式.效果范围模板号,
            目标应同方,
            补充.执行分派);
        var 随机 = new 兼容随机数(状态.随机数);
        var 命中 = new List<int>();
        var 未命中 = new List<int>();
        var 伤害 = new List<命名整数状态>();
        var 目标后续动画 = new List<战斗目标效果动画状态>();
        var 实际结算目标位置 = new List<int>();
        var 最高人物经验候选 = 0;
        var 武器经验增量 = 0;
        var 吸收HP = 0;
        var 吸收MP = 0;
        IEnumerable<int> 枚举结算目标()
        {
            if (补充.执行分派 != 26)
            {
                foreach (var 位置 in 目标位置)
                {
                    yield return 位置;
                }
                yield break;
            }

            // 原版0x00424E9E最多完成5次有效攻击。存活目标留在候选表里，
            // 所以能连续命中同一个人；已经退场的目标被交换到末尾后删除。
            var 候选 = 目标位置.ToList();
            for (var 已完成 = 0; 已完成 < 5; 已完成 += 1)
            {
                var 位置 = 选择原版随机重复目标(
                    候选,
                    位置 => 单位[位置].参与战场,
                    随机);
                if (位置 is null)
                {
                    yield break;
                }
                yield return 位置.Value;
            }
        }

        foreach (var 位置 in 枚举结算目标())
        {
            实际结算目标位置.Add(位置);
            var 目标 = 单位[位置];
            武器经验增量 = Math.Max(
                武器经验增量,
                计算招式武器经验(施法者, 目标, 招式.效果类别));
            // 0x00424E9E选中有效候选后直接进入0x43C00F，不走普通招式命中表。
            var 需要攻击命中 = 补充.执行分派 is <= 11 or 27 or 30 or 34;
            var 本次命中 = true;
            if (需要攻击命中)
            {
                var 命中率 = 计算招式命中率(状态, 施法者, 招式号, 目标, 单位);
                本次命中 = 随机.概率判断(命中率);
                if (!本次命中 && 命中率 >= 85)
                {
                    本次命中 = 随机.概率判断(命中率 - 10);
                }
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
            var 本次伤害 = 0;
            switch (补充.执行分派)
            {
                case 0:
                case 1:
                case 27:
                    本次伤害 = 计算招式伤害(状态, 施法者, 目标, 补充, 随机, 单位);
                    单位[位置] = 扣除HP并记录受击(目标, 本次伤害);
                    if (招式号 == 20)
                    {
                        吸收HP += 本次伤害;
                    }
                    break;
                case 2:
                {
                    var 临时 = 目标.临时状态.ToList();
                    写命名值(临时, "受控倒数", 2);
                    var 控制写入模式 = 读取全局整数变量(状态, 4078);
                    单位[位置] = 目标 with
                    {
                        阵营 = 战场阵营关系.属于我方(施法者.阵营) ? 战场阵营.我军 : 战场阵营.敌军,
                        临时状态 = 临时,
                        // 0x505FB8就是EEX整数变量4078。0x4D028E按它决定
                        // 写+5、+0x0E还是两者都写；当前MOD正常新游戏值为1，
                        // 所以通常只改阵营分类，保留原AI方针。
                        原版阵营分类 = 控制写入模式 is 0 or 1 ? (byte)5 : 目标.原版阵营分类,
                        原版AI分类 = 控制写入模式 == 1 ? 目标.原版AI分类 : (byte)7,
                    };
                    break;
                }
                case 3:
                {
                    var 预计 = 计算招式伤害(状态, 施法者, 目标, 补充, 随机, 单位);
                    var 扣除 = Math.Min(目标.MP, 预计);
                    单位[位置] = 目标 with { MP = 目标.MP - 扣除 };
                    吸收MP += 扣除;
                    break;
                }
                case 4:
                    单位[位置] = 改变单项能力档(目标, 3, false);
                    break;
                case 5:
                    单位[位置] = 改变单项能力档(目标, 4, false);
                    break;
                case 6:
                    单位[位置] = 改变职业攻击能力档(目标, false, false);
                    break;
                case 7:
                    单位[位置] = 改变单项能力档(目标, 1, false);
                    break;
                case 8:
                    单位[位置] = 写异常状态(目标, 0x08);
                    break;
                case 9:
                    单位[位置] = 写异常状态(目标, 0x10);
                    break;
                case 10:
                    单位[位置] = 写异常状态(目标, 0x02);
                    break;
                case 11:
                    单位[位置] = 写异常状态(目标, 0x04);
                    break;
                case 12:
                    单位[位置] = 执行六脉随机分支(
                        状态,
                        施法者,
                        目标,
                        随机,
                        out 本次伤害,
                        out var 后续动画值);
                    目标后续动画.Add(new 战斗目标效果动画状态(目标.记录号, 后续动画值));
                    break;
                case 13:
                    单位[位置] = 恢复HP(目标, 施法者, 招式号, 招式.MP消耗, 单位, 随机);
                    break;
                case 14:
                    单位[位置] = 恢复MP(目标, 招式号, 招式.MP消耗, 随机);
                    break;
                case 15:
                    单位[位置] = 清除异常状态(目标);
                    break;
                case 16:
                    单位[位置] = 改变单项能力档(目标, 5, true);
                    break;
                case 17:
                    单位[位置] = 改变单项能力档(目标, 3, true);
                    break;
                case 18:
                    单位[位置] = 改变单项能力档(目标, 4, true);
                    break;
                case 19:
                    单位[位置] = 改变职业攻击能力档(目标, true, false);
                    break;
                case 20:
                    单位[位置] = 改变单项能力档(目标, 1, true);
                    break;
                case 21:
                    单位[位置] = 目标 with { 可以行动 = true };
                    break;
                case 22:
                    break;
                case 23:
                    单位[位置] = 改变职业攻击能力档(目标, true, false);
                    break;
                case 24:
                {
                    var 消耗HP = 目标.HP > 50 ? 50 : Math.Max(0, 目标.HP - 1);
                    单位[位置] = 目标 with
                    {
                        HP = 目标.HP - 消耗HP,
                        MP = Math.Min(取得MP上限(目标), 目标.MP + 消耗HP / 2),
                    };
                    break;
                }
                case 25:
                    单位[位置] = 改变全部战斗能力档(目标, true);
                    break;
                case 26:
                    本次伤害 = 计算招式伤害(状态, 施法者, 目标, 补充, 随机, 单位);
                    单位[位置] = 扣除HP并记录受击(目标, 本次伤害);
                    break;
                case 28:
                    单位[位置] = 执行玄武随机分支(目标, 随机);
                    break;
                case 29:
                    单位[位置] = 恢复HP(
                        清除异常状态(目标),
                        施法者,
                        0x43,
                        0,
                        单位,
                        随机);
                    break;
                case 30:
                    单位[位置] = 改变全部战斗能力档(目标, false);
                    break;
                case 31:
                    if (!延后额外移动结算)
                    {
                        throw new InvalidOperationException(
                            $"{招式.名称}必须进入额外移动选点，不能当成普通招式直接结算。");
                    }
                    break;
                case 32:
                {
                    var 差值 = 目标.HP - 单位[施法位置].HP;
                    单位[位置] = 目标 with
                    {
                        HP = Math.Clamp(
                            目标.HP - 差值,
                            1,
                            取得HP上限(目标)),
                    };
                    吸收HP += 差值;
                    break;
                }
                case 33:
                {
                    var 临时 = 目标.临时状态.ToList();
                    写命名值(临时, "双倍经验倒数", 3);
                    单位[位置] = 目标 with { 临时状态 = 临时 };
                    break;
                }
                case 34:
                {
                    var 次数 = 2 + 随机.小于(3);
                    var 当前 = 目标;
                    for (var 轮 = 0; 轮 < 次数 && 当前.参与战场; 轮 += 1)
                    {
                        var 规则 = 普通物理.计算(施法者, 当前, 随机);
                        本次伤害 += 规则.最终伤害;
                        当前 = 扣除HP并记录受击(当前, 规则.最终伤害);
                    }
                    单位[位置] = 当前;
                    break;
                }
                default:
                    throw new InvalidDataException($"不认识招式{招式号}的执行分派{补充.执行分派}。");
            }

            if (本次伤害 > 0)
            {
                var 实际HP伤害 = Math.Max(0, 目标.HP - 单位[位置].HP);
                if (招式.效果类别 == 0 && 实际HP伤害 > 0)
                {
                    单位[位置] = 增加指定装备经验(
                        单位[位置],
                        1,
                        计算招式防具经验(目标, 施法者));
                }
                单位[位置] = 受伤后自动使用玉真散(单位[位置], 自动用药背包);
                最高人物经验候选 = Math.Max(
                    最高人物经验候选,
                    第一阶段行动效果规则.计算人物经验候选(
                        施法者,
                        目标,
                        !单位[位置].参与战场));
                伤害.Add(new 命名整数状态(
                    目标.记录号.ToString(CultureInfo.InvariantCulture),
                    本次伤害));
            }
        }

        var 最终施法者 = 单位[施法位置];
        if (吸收HP != 0)
        {
            最终施法者 = 最终施法者 with
            {
                HP = Math.Clamp(最终施法者.HP + 吸收HP, 1, 取得HP上限(最终施法者)),
            };
        }
        if (吸收MP > 0)
        {
            最终施法者 = 最终施法者 with
            {
                MP = Math.Min(取得MP上限(最终施法者), 最终施法者.MP + 吸收MP),
            };
        }
        单位[施法位置] = 最终施法者;
        if (!(延后额外移动结算 && 补充.执行分派 == 31))
        {
            if (!免费追加施放)
            {
                单位[施法位置] = 增加指定装备经验(
                    单位[施法位置],
                    0,
                    武器经验增量);
                单位[施法位置] = 第一阶段行动效果规则.增加人物经验(
                    单位[施法位置],
                    最高人物经验候选,
                    特殊效果.取得装备效果值(单位[施法位置], 0x27));
                单位[施法位置] = 第一阶段行动效果规则.增加SP(
                    单位[施法位置] with { MP = 单位[施法位置].MP - 实际MP消耗 },
                    实际MP消耗 * 2,
                    SP获取加倍(单位[施法位置]));
            }
        }
        int? 新天气序号 = 补充.执行分派 == 22
            ? 计算主动天气序号(状态, 招式号, 随机)
            : null;
        return new 第一阶段招式结算(
            招式号,
            实际MP消耗,
            实际结算目标位置.Select(位置 => 单位[位置].记录号).ToArray(),
            命中,
            未命中,
            伤害,
            单位,
            随机.导出($"施放招式:{招式号}"),
            状态.背包和金钱 with { 物品 = 自动用药背包 },
            新天气序号,
            目标后续动画,
            首目标.坐标);
    }

    private static int 计算主动天气序号(
        游戏状态 状态,
        int 招式号,
        兼容随机数 随机)
    {
        var 类别 = 状态.战场.临时全局值
            .FirstOrDefault(项 => 项.名称 == "天气类别")?.值
            ?? throw new InvalidOperationException("战场没有天气类别。");
        var 目标序号 = 招式号 switch
        {
            58 => 5,
            59 => 0,
            60 => 类别 switch
            {
                0 => 3,
                1 => 4,
                2 => 1,
                3 => 2,
                4 => 1,
                _ => throw new InvalidDataException($"天气类别{类别}越界。"),
            },
            _ => throw new InvalidDataException($"执行天气分派的招式{招式号}不是祈雨、晴明或变天术。"),
        };
        return 当前版本天气切换规则.切换六段序号(
            状态.战场.天气,
            checked((byte)目标序号),
            随机);
    }

    public int 预览确定性招式伤害(
        游戏状态 状态,
        战场单位状态 施法者,
        int 招式号,
        战场单位状态 目标)
    {
        var 招式 = 取得招式(招式号);
        if (招式.效果类别 is not (0 or 1 or 2 or 3) && 招式号 != 22)
        {
            return 0;
        }

        var 补充 = 取得招式补充(招式号);
        return Math.Min(
            招式号 == 22 ? 目标.MP : 目标.HP,
            Math.Max(1, 计算招式基础伤害(状态, 施法者, 目标, 补充, 状态.战场.单位)));
    }

    internal int 计算AI评分招式伤害(
        游戏状态 状态,
        IReadOnlyList<战场单位状态> 全部单位,
        战场单位状态 施法者,
        int 招式号,
        战场单位状态 目标,
        兼容随机数 随机)
    {
        var 命中率 = 计算招式命中率(状态, 施法者, 招式号, 目标, 全部单位);
        var 命中 = 随机.概率判断(命中率);
        if (!命中 && 命中率 >= 85)
        {
            命中 = 随机.概率判断(命中率 - 10);
        }
        if (!命中)
        {
            return 0;
        }

        var 伤害 = 计算招式伤害(
            状态,
            施法者,
            目标,
            取得招式补充(招式号),
            随机,
            全部单位);
        return Math.Min(招式号 == 22 ? 目标.MP : 目标.HP, Math.Max(1, 伤害));
    }

    public 第一阶段物品结算 使用物品(
        游戏状态 状态,
        int 使用者记录号,
        int 物品号,
        int 目标记录号)
    {
        var 单位 = 状态.战场.单位.ToArray();
        var 使用位置 = Array.FindIndex(单位, 项 => 项.记录号 == 使用者记录号 && 项.参与战场);
        var 目标位置 = Array.FindIndex(单位, 项 => 项.记录号 == 目标记录号 && 项.参与战场);
        if (使用位置 < 0 || 目标位置 < 0)
        {
            throw new InvalidOperationException("物品使用者或目标已经不在场。");
        }

        var 使用者 = 单位[使用位置];
        var 目标 = 单位[目标位置];
        var 物品 = 物品号 >= 0 && 物品号 < 模组.物品.Count
            ? 模组.物品[物品号]
            : throw new InvalidOperationException($"物品号{物品号}越界。");
        if (!战场阵营关系.同一方(使用者.阵营, 目标.阵营)
            || Math.Max(
                Math.Abs(使用者.坐标.X - 目标.坐标.X),
                Math.Abs(使用者.坐标.Y - 目标.坐标.Y)) > 1)
        {
            throw new InvalidOperationException("战斗药品只能给自己或周围八格内的同阵营人物使用。");
        }

        var 背包 = 状态.背包和金钱.物品.ToList();
        var 背包位置 = 背包.FindIndex(项 => 项.物品号 == 物品号);
        if (背包位置 < 0 || 背包[背包位置].数量 <= 0)
        {
            throw new InvalidOperationException($"背包里没有{物品.名称}。");
        }

        if (物品.类型 == 83 && 目标.等级 >= 99)
        {
            throw new InvalidOperationException("天王保命丹不能给99级人物使用，物品没有消耗。");
        }

        if (物品.类型 == 84 && !可以使用九转还魂丹(目标))
        {
            throw new InvalidOperationException("目标当前职业和等级不能使用九转还魂丹，物品没有消耗。");
        }

        var 原目标 = 目标;
        var 实际恢复HP = 0;
        var 实际恢复MP = 0;
        var 效果说明 = 物品.名称;
        switch (物品.类型)
        {
            case 71:
                实际恢复HP = Math.Min(物品.初始能力, Math.Max(0, 取得HP上限(目标) - 目标.HP));
                目标 = 第一阶段行动效果规则.增加SP(
                    目标 with { HP = 目标.HP + 实际恢复HP },
                    实际恢复HP,
                    SP获取加倍(目标));
                效果说明 = $"恢复HP {实际恢复HP}";
                break;
            case 72:
                实际恢复MP = Math.Min(物品.初始能力, Math.Max(0, 取得MP上限(目标) - 目标.MP));
                目标 = 目标 with { MP = 目标.MP + 实际恢复MP };
                效果说明 = $"恢复MP {实际恢复MP}";
                break;
            case 73:
                目标 = 清除指定异常状态(目标, 0x08);
                效果说明 = "解除混乱";
                break;
            case 74:
                目标 = 清除指定异常状态(目标, 0x10);
                效果说明 = "解除中毒";
                break;
            case 75:
                目标 = 清除指定异常状态(目标, 0x02);
                效果说明 = "解除麻痹";
                break;
            case 76:
                目标 = 清除指定异常状态(目标, 0x04);
                效果说明 = "解除禁咒";
                break;
            case 77:
                目标 = 清除异常状态(目标);
                效果说明 = "解除混乱、麻痹、禁咒和中毒";
                break;
            case >= 78 and <= 82:
                var 能力位置 = 物品.类型 - 78;
                var 永久增量 = 计算永久成长物品增量(物品.初始能力);
                目标 = 永久增加战斗能力(目标, 能力位置, 物品.初始能力);
                效果说明 = $"第{能力位置 + 1}项长期战斗能力增加{永久增量}";
                break;
            case 83:
                目标 = 第一阶段行动效果规则.增加人物经验(
                    目标,
                    物品.初始能力,
                    特殊效果.取得装备效果值(目标, 0x27));
                目标 = 目标 with { HP = 取得HP上限(目标), MP = 取得MP上限(目标) };
                实际恢复HP = Math.Max(0, 目标.HP - 原目标.HP);
                实际恢复MP = Math.Max(0, 目标.MP - 原目标.MP);
                效果说明 = $"增加{物品.初始能力}经验并补满HP、MP";
                break;
            case 84:
                var 旧职业 = 模组.DATA.职业详细[目标.职业号];
                目标 = 目标 with
                {
                    职业号 = 目标.职业号 + 1,
                    HP = Math.Min(ushort.MaxValue, 取得HP上限(目标) + 2 * 旧职业.HP成长),
                    MP = Math.Min(byte.MaxValue, 取得MP上限(目标) + 2 * 旧职业.MP成长),
                };
                实际恢复HP = Math.Max(0, 目标.HP - 原目标.HP);
                实际恢复MP = Math.Max(0, 目标.MP - 原目标.MP);
                效果说明 = "职业提升一阶并补满HP、MP";
                break;
            default:
                throw new NotSupportedException($"{物品.名称}的战斗效果类型{物品.类型}不在当前MOD的71至84类药品内。");
        }

        单位[目标位置] = 目标;
        var 队伍与人物 = 同步药品造成的永久成长(状态.队伍与人物, 原目标, 目标, 物品.类型);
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
            实际恢复HP,
            实际恢复MP,
            效果说明,
            单位,
            状态.背包和金钱 with { 物品 = 背包 },
            队伍与人物);
    }

    public bool 可以使用战斗物品(
        游戏状态 状态,
        战场单位状态 使用者,
        int 物品号,
        战场单位状态 目标)
    {
        if (!使用者.参与战场
            || !目标.参与战场
            || 物品号 < 0
            || 物品号 >= 模组.物品.Count
            || !战场阵营关系.同一方(使用者.阵营, 目标.阵营)
            || 使用者.记录号 != 目标.记录号
                && Math.Max(
                    Math.Abs(使用者.坐标.X - 目标.坐标.X),
                    Math.Abs(使用者.坐标.Y - 目标.坐标.Y)) > 1
            || !状态.背包和金钱.物品.Any(项 => 项.物品号 == 物品号 && 项.数量 > 0))
        {
            return false;
        }

        var 类型 = 模组.物品[物品号].类型;
        return 类型 switch
        {
            >= 71 and <= 82 => true,
            83 => 目标.等级 < 99,
            84 => 可以使用九转还魂丹(目标),
            _ => false,
        };
    }

    public 第一阶段物品结算 使用恢复药(
        游戏状态 状态,
        int 使用者记录号,
        int 物品号,
        int 目标记录号) => 使用物品(状态, 使用者记录号, 物品号, 目标记录号);

    private int 计算招式命中率(
        游戏状态 状态,
        战场单位状态 施法者,
        int 招式号,
        战场单位状态 目标,
        IReadOnlyList<战场单位状态>? 全部单位 = null)
    {
        var 异常状态位 = 目标.临时状态
            .FirstOrDefault(项 => 项.名称 == "异常状态位")?.值 ?? 0;
        if ((异常状态位 & 0x08) != 0 && 招式号 is not (9 or 21 or 73))
        {
            return 100;
        }
        if (特殊效果.取得人物或职业词条值(施法者, 27) != 0
            || 特殊效果.取得装备效果值(施法者, 0x62) != 0)
        {
            return 100;
        }

        var 攻击 = 普通物理.计算有效能力(施法者, 战斗能力.内功, 全部单位)
            + 普通物理.计算有效能力(施法者, 战斗能力.重击, 全部单位);
        var 防守 = 普通物理.计算有效能力(目标, 战斗能力.内功, 全部单位)
            + 普通物理.计算有效能力(目标, 战斗能力.重击, 全部单位);
        var 命中率 = 第一阶段普通物理规则.计算基础命中率(攻击, 防守);
        命中率 = Math.Min(
            100,
            命中率 + 特殊效果.取得合并效果值(施法者, 28, 0x3C));
        命中率 = Math.Max(
            0,
            命中率 - 特殊效果.取得合并效果值(目标, 29, 0x3E));
        if (目标.职业号 == 67)
        {
            命中率 = 0;
        }
        if (读取全局整数变量(状态, 4066) != 0)
        {
            var 方向加成率 = 第一阶段普通物理规则.计算方向加成率(
                施法者.坐标,
                目标.坐标,
                目标.朝向);
            命中率 += 命中率 * 方向加成率 / 100;
        }
        命中率 = Math.Min(100, 命中率);
        命中率 = Math.Max(
            1,
            命中率 - 特殊效果.取得合并效果值(目标, 33, 0x3F));
        if (招式号 == 21)
        {
            // 原版类型4专用分支只允许本关敌方主将，而且明确排除战场
            // 记录0。该门位于招式必中之后，所以必中已经在上面提前返回。
            var 敌方主将人物号 = 状态.战场.临时全局值
                .FirstOrDefault(项 => 项.名称 == "敌方主将人物号")?.值 ?? -1;
            if (目标.记录号 == 0 || 目标.静态人物号 != 敌方主将人物号)
            {
                return 0;
            }
        }
        命中率 = 命中率 * 取得当前版本招式命中倍率(招式号) / 100;
        if (招式号 == 20
            && 第一阶段普通物理规则.职业转兵种系(施法者.职业号) == 12)
        {
            命中率 = 命中率 * 3 / 2;
        }
        return Math.Min(100, 命中率);
    }

    private static int 取得当前版本招式命中倍率(int 招式号) => 招式号 switch
    {
        20 or 21 or 32 or 73 => 50,
        28 or 30 or 36 or 68 or 70 => 60,
        3 or 4 or 8 or 9 or 13 or 14 or 18 or 19 or 24 or 26 or 27
            or 29 or 31 or 34 or 35 or 37 => 80,
        2 or 6 or 7 or 11 or 12 or 16 or 17 or 22 or 23 or 25 or 33
            or 50 or 52 => 90,
        _ => 100,
    };

    private static int 读取全局整数变量(游戏状态 状态, int 编号) =>
        编号 < 状态.全局剧情.整数变量.Length
            ? 状态.全局剧情.整数变量[编号]
            : 状态.全局剧情.全局兼容状态
                .LastOrDefault(项 => 项.名称 == $"整数变量:{编号}")?.值 ?? 0;

    private int 计算招式伤害(
        游戏状态 状态,
        战场单位状态 施法者,
        战场单位状态 目标,
        当前版本招式补充常量 补充,
        兼容随机数 随机,
        IReadOnlyList<战场单位状态>? 全部单位 = null)
    {
        var 结果 = 计算招式基础伤害(状态, 施法者, 目标, 补充, 全部单位);
        var 波动索引 = 随机.小于(7);
        var 波动 = 波动索引 switch
        {
            0 => 0,
            1 => -1,
            2 => -2,
            _ => 波动索引 - 2,
        };
        var 可扣资源 = 补充.招式号 == 22 ? 目标.MP : 目标.HP;
        return Math.Min(可扣资源, Math.Max(1, 结果 + 波动));
    }

    private int 计算招式基础伤害(
        游戏状态 状态,
        战场单位状态 施法者,
        战场单位状态 目标,
        当前版本招式补充常量 补充,
        IReadOnlyList<战场单位状态>? 全部单位 = null)
    {
        var 进攻 = (战斗招式进攻能力)补充.进攻能力 switch
        {
            战斗招式进攻能力.内功 =>
                普通物理.计算有效能力(施法者, 战斗能力.内功, 全部单位),
            战斗招式进攻能力.灵巧一倍半 =>
                普通物理.计算有效能力(施法者, 战斗能力.灵巧, 全部单位) * 3 / 2,
            战斗招式进攻能力.重击一倍半 =>
                普通物理.计算有效能力(施法者, 战斗能力.重击, 全部单位) * 3 / 2,
            _ => throw new InvalidDataException($"不认识招式进攻能力{补充.进攻能力}。"),
        };
        var 抵抗 = 普通物理.计算有效能力(
            目标,
            (战斗招式进攻能力)补充.进攻能力 == 战斗招式进攻能力.灵巧一倍半
                ? 战斗能力.灵巧
                : (战斗招式进攻能力)补充.进攻能力 == 战斗招式进攻能力.重击一倍半
                    ? 战斗能力.重击
                    : 战斗能力.内功,
            全部单位);
        var 结果 = Math.Max(0, 施法者.等级 + 25 + (进攻 - 抵抗) / 3);
        结果 = 结果 * 补充.威力百分比 / 100;
        var 目标系 = 第一阶段普通物理规则.职业转兵种系(目标.职业号);
        结果 = 结果 * 常量.目标兵种系招式承伤倍率[目标系] / 100;
        var 招式类别 = 取得招式(补充.招式号).效果类别;
        var 环境增伤 = 招式类别 switch
        {
            0 => 地图.取得地形(目标.坐标) is 2 or 23,
            1 or 3 => 取得实际天气(状态) >= 2,
            2 => 第一阶段普通物理规则.职业转兵种系(施法者.职业号) == 7,
            _ => false,
        };
        if (环境增伤)
        {
            结果 = 结果 * 125 / 100;
        }

        if (补充.招式号 == 20
            && 第一阶段普通物理规则.职业转兵种系(施法者.职业号) == 12)
        {
            结果 *= 2;
        }

        var 增伤 = 招式类别 >= 4
            ? 特殊效果.取得合并效果值(施法者, 39, 0x37)
            : 特殊效果.取得合并效果值(施法者, 40, 0x38);
        结果 += 结果 * 增伤 / 100;
        var 减伤 = 特殊效果.取得合并效果值(目标, 41, 0x43);
        结果 = Math.Max(0, 结果 - 结果 * 减伤 / 100);
        if (读取全局整数变量(状态, 4066) != 0)
        {
            var 方向加成率 = 第一阶段普通物理规则.计算方向加成率(
                施法者.坐标,
                目标.坐标,
                目标.朝向);
            结果 += 结果 * 方向加成率 / 100;
        }
        return 结果;
    }

    private int 计算实际MP消耗(战场单位状态 施法者, int 基础消耗)
    {
        var 节约 = 特殊效果.取得合并效果值(施法者, 46, 0x39);
        return Math.Max(0, 基础消耗 * (100 - Math.Clamp(节约, 0, 100)) / 100);
    }

    private 战场单位状态 受伤后自动使用玉真散(
        战场单位状态 目标,
        List<物品数量状态> 背包)
    {
        if (!目标.参与战场 || 特殊效果.取得装备效果值(目标, 0x46) == 0)
        {
            return 目标;
        }

        var 最大HP = 取得HP上限(目标);
        if (!战场阵营关系.属于我方(目标.阵营))
        {
            return 目标 with { HP = Math.Min(最大HP, 目标.HP + 80) };
        }

        if (最大HP - 目标.HP < 80)
        {
            return 目标;
        }
        var 位置 = 背包.FindIndex(项 => 项.物品号 == 87 && 项.数量 > 0);
        if (位置 < 0)
        {
            return 目标;
        }
        if (背包[位置].数量 == 1)
        {
            背包.RemoveAt(位置);
        }
        else
        {
            背包[位置] = 背包[位置] with { 数量 = 背包[位置].数量 - 1 };
        }
        return 目标 with { HP = Math.Min(最大HP, 目标.HP + 80) };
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
        int 效果模板,
        bool 目标同方,
        int 执行分派)
    {
        if (执行分派 is 1 or 28 or 29)
        {
            return 单位
                .Select((目标, 位置) => (目标, 位置))
                .Where(项 => 项.目标.参与战场
                    && (执行分派 == 28
                        || 战场阵营关系.同一方(项.目标.阵营, 施法者.阵营) == 目标同方))
                .Select(项 => 项.位置)
                .ToArray();
        }

        var 目标格 = new List<坐标> { 首目标.坐标 };
        void 加相对格(int dx, int dy) =>
            目标格.Add(new 坐标(首目标.坐标.X + dx, 首目标.坐标.Y + dy));

        if (效果模板 is 1 or 2 or 3 or 6 or 8)
        {
            加相对格(0, -1);
            加相对格(1, 0);
            加相对格(0, 1);
            加相对格(-1, 0);
        }
        if (效果模板 is 2 or 3 or 6 or 8)
        {
            加相对格(1, -1);
            加相对格(1, 1);
            加相对格(-1, 1);
            加相对格(-1, -1);
        }
        if (效果模板 == 3)
        {
            加相对格(2, 0);
            加相对格(-2, 0);
            加相对格(0, -2);
            加相对格(0, 2);
        }
        if (效果模板 is 6 or 8)
        {
            for (var dx = -1; dx <= 1; dx += 1)
            {
                加相对格(dx, -2);
                加相对格(dx, 2);
            }
            for (var dy = -1; dy <= 1; dy += 1)
            {
                加相对格(-2, dy);
                加相对格(2, dy);
            }
        }
        if (效果模板 == 6)
        {
            加相对格(3, 0);
            加相对格(-3, 0);
            加相对格(0, -3);
            加相对格(0, 3);
        }
        if (效果模板 is 4 or 5 or 7)
        {
            var dx = Math.Sign(首目标.坐标.X - 施法者.坐标.X);
            var dy = Math.Sign(首目标.坐标.Y - 施法者.坐标.Y);
            var 格数 = 效果模板 switch { 4 => 1, 5 => 5, _ => 2 };
            for (var 距离 = 1; 距离 <= 格数; 距离 += 1)
            {
                加相对格(dx * 距离, dy * 距离);
            }
        }
        if (效果模板 is < 0 or > 9)
        {
            throw new InvalidDataException($"不认识效果范围模板{效果模板}。");
        }

        var 结果 = new List<int>();
        foreach (var 坐标 in 目标格)
        {
            for (var 位置 = 0; 位置 < 单位.Count; 位置 += 1)
            {
                var 目标 = 单位[位置];
                if (目标.参与战场
                    && 目标.坐标 == 坐标
                    && 战场阵营关系.同一方(目标.阵营, 施法者.阵营) == 目标同方)
                {
                    结果.Add(位置);
                    break;
                }
            }
        }
        return [.. 结果];
    }

    internal static int? 选择原版随机重复目标(
        List<int> 候选,
        Func<int, bool> 当前有效,
        兼容随机数 随机)
    {
        ArgumentNullException.ThrowIfNull(候选);
        ArgumentNullException.ThrowIfNull(当前有效);
        ArgumentNullException.ThrowIfNull(随机);
        while (候选.Count > 0)
        {
            // 兼容随机数.小于(1)返回0且不推进种子，保持0x47FB13的边界。
            var 候选位置 = 随机.小于(候选.Count);
            var 目标位置 = 候选[候选位置];
            if (当前有效(目标位置))
            {
                return 目标位置;
            }

            var 末项位置 = 候选.Count - 1;
            候选[候选位置] = 候选[末项位置];
            候选.RemoveAt(末项位置);
        }
        return null;
    }

    private 当前版本招式补充常量 取得招式补充(int 招式号) =>
        常量.第一战招式.SingleOrDefault(项 => 项.招式号 == 招式号)
        ?? throw new InvalidDataException($"当前版本招式{招式号}缺少运行参数。");

    private int 计算招式武器经验(
        战场单位状态 施法者,
        战场单位状态 目标,
        int 效果类别)
    {
        if (施法者.武器号 < 0 || 效果类别 is < 0 or > 2)
        {
            return 0;
        }

        var 基础增量 = 效果类别 == 2
            ? 3
            : 3 - (施法者.等级 > 目标.等级 ? 1 : 0);
        return 第一阶段行动效果规则.计算装备经验增量(
            施法者,
            基础增量,
            特殊效果.取得装备效果值(施法者, 0x27));
    }

    private int 计算招式防具经验(战场单位状态 目标, 战场单位状态 施法者)
    {
        if (目标.防具号 < 0)
        {
            return 0;
        }

        var 基础增量 = 4 - (施法者.等级 > 目标.等级 ? 1 : 0);
        return 第一阶段行动效果规则.计算装备经验增量(
            目标,
            基础增量,
            特殊效果.取得装备效果值(目标, 0x27));
    }

    private 战场单位状态 增加指定装备经验(战场单位状态 单位, int 槽号, int 经验增量)
    {
        var 物品号 = 槽号 == 0 ? 单位.武器号 : 单位.防具号;
        if (物品号 < 0 || 物品号 >= 模组.物品.Count)
        {
            return 单位;
        }

        return 第一阶段行动效果规则.增加装备经验(
            单位,
            槽号,
            经验增量,
            模组.物品[物品号].宝物图鉴标记 != 0);
    }

    private 战场单位状态 扣除HP并记录受击(战场单位状态 目标, int 伤害)
    {
        var HP = Math.Max(0, 目标.HP - Math.Max(0, 伤害));
        return 第一阶段行动效果规则.增加SP(
            目标 with
            {
                HP = HP,
                可以行动 = 目标.可以行动 && HP > 0,
                累计受击次数 = 目标.累计受击次数 + 1,
            },
            Math.Max(0, 伤害),
            SP获取加倍(目标));
    }

    private bool SP获取加倍(战场单位状态 单位) =>
        特殊效果.取得人物或职业词条值(单位, 36) != 0
        || 特殊效果.取得装备效果值(单位, 0x24) != 0;

    private 战场单位状态 恢复HP(
        战场单位状态 目标,
        战场单位状态 施法者,
        int 原版效果码,
        int 固定恢复参数,
        IReadOnlyList<战场单位状态> 全部单位,
        兼容随机数 随机)
    {
        var 恢复 = 计算原版招式恢复量(
            checked((byte)原版效果码),
            checked((uint)普通物理.计算有效能力(施法者, 战斗能力.内功, 全部单位)),
            checked((uint)普通物理.计算有效能力(目标, 战斗能力.重击, 全部单位)),
            checked((uint)目标.HP),
            checked((uint)取得HP上限(目标)),
            checked((byte)固定恢复参数),
            跳过随机额外恢复: false,
            随机);
        return 目标 with { HP = checked(目标.HP + (int)恢复) };
    }

    private 战场单位状态 恢复MP(
        战场单位状态 目标,
        int 原版效果码,
        int 固定恢复参数,
        兼容随机数 随机)
    {
        var 恢复 = 计算原版招式恢复量(
            checked((byte)原版效果码),
            0,
            0,
            checked((uint)目标.MP),
            checked((uint)取得MP上限(目标)),
            checked((byte)固定恢复参数),
            跳过随机额外恢复: false,
            随机);
        return 目标 with { MP = checked(目标.MP + (int)恢复) };
    }

    internal static uint 计算原版招式恢复量(
        byte 效果码,
        uint 施法者有效内功,
        uint 目标有效重击,
        uint 当前值,
        uint 上限,
        byte 固定恢复参数,
        bool 跳过随机额外恢复,
        兼容随机数 随机)
    {
        ArgumentNullException.ThrowIfNull(随机);

        // 0x43C714的30项BYTE分派表：0x26..0x43被重映射到5种公式。
        // 中间20个非恢复效果全部是分支4，不能擅自套治疗公式。
        var 分支 = 效果码 switch
        {
            0x26 or 0x42 => 0,
            0x27 or 0x29 => 1,
            0x28 or 0x2A or 0x2B or 0x43 => 2,
            0x2C or 0x2D => 3,
            >= 0x2E and <= 0x41 => 4,
            _ => 4,
        };

        uint 恢复量 = 分支 switch
        {
            0 => unchecked(上限 - 当前值),
            1 => unchecked(40U + 施法者有效内功 / 10U),
            2 => unchecked(70U + 施法者有效内功 / 2U),
            3 => 固定恢复参数,
            _ => 0,
        };

        if (分支 is 1 or 2 && !跳过随机额外恢复)
        {
            // 原版先抽rand(200)，只有目标有效重击严格大于结果时，
            // 才继续抽rand(6)。第二次随机不能预取。
            if (目标有效重击 > unchecked((uint)随机.小于(200)))
            {
                恢复量 = unchecked(恢复量 + (uint)随机.小于(6) + 5U);
            }
        }

        var 恢复后 = unchecked(当前值 + 恢复量);
        return 恢复后 > 上限
            ? unchecked(上限 - 当前值)
            : 恢复量;
    }

    private 战场单位状态 执行六脉随机分支(
        游戏状态 状态,
        战场单位状态 施法者,
        战场单位状态 目标,
        兼容随机数 随机,
        out int 伤害,
        out int 后续动画值)
    {
        伤害 = 0;
        switch (随机.小于(8))
        {
            case 0:
                后续动画值 = 8;
                伤害 = 计算招式伤害(状态, 施法者, 目标, 取得招式补充(38), 随机, 状态.战场.单位);
                return 扣除HP并记录受击(目标, 伤害);
            case 1:
                后续动画值 = 27;
                return 写异常状态(目标, 0x08);
            case 2:
                后续动画值 = 23;
                return 写异常状态(目标, 0x02);
            case 3:
                后续动画值 = 33;
                return 写异常状态(目标, 0x04);
            case 4:
                后续动画值 = 26;
                伤害 = 计算招式伤害(状态, 施法者, 目标, 取得招式补充(33), 随机, 状态.战场.单位);
                var 中毒目标 = 扣除HP并记录受击(目标, 伤害);
                return 中毒目标.参与战场 ? 写异常状态(中毒目标, 0x10) : 中毒目标;
            case 5:
                后续动画值 = 25;
                return 改变全部战斗能力档(目标, false);
            case 6:
                后续动画值 = 10;
                return 改变全部战斗能力档(目标, true);
            default:
                后续动画值 = 17;
                return 目标 with { HP = 取得HP上限(目标) };
        }
    }

    private 战场单位状态 执行玄武随机分支(战场单位状态 目标, 兼容随机数 随机) =>
        随机.小于(7) switch
        {
            0 => 写异常状态(目标, 0x08),
            1 => 写异常状态(目标, 0x02),
            2 => 写异常状态(目标, 0x04),
            3 => 写异常状态(目标, 0x10),
            4 => 改变全部战斗能力档(目标, false),
            5 => 改变全部战斗能力档(目标, true),
            _ => 目标 with { HP = 取得HP上限(目标) },
        };

    private static 战场单位状态 写异常状态(战场单位状态 目标, int 位)
    {
        var 临时 = 目标.临时状态.ToList();
        var 原值 = 临时.FirstOrDefault(项 => 项.名称 == "异常状态位")?.值 ?? 0;
        写命名值(临时, "异常状态位", 原值 | 位);
        写命名值(临时, $"异常倒数:{位}", 3);
        return 目标 with { 临时状态 = 临时 };
    }

    private static 战场单位状态 清除异常状态(战场单位状态 目标)
    {
        var 临时 = 目标.临时状态
            .Where(项 => 项.名称 != "异常状态位"
                && !项.名称.StartsWith("异常倒数:", StringComparison.Ordinal))
            .ToList();
        写命名值(临时, "异常状态位", 0);
        return 目标 with { 临时状态 = 临时 };
    }

    private static 战场单位状态 清除指定异常状态(战场单位状态 目标, int 位)
    {
        var 临时 = 目标.临时状态
            .Where(项 => 项.名称 != $"异常倒数:{位}")
            .ToList();
        var 原值 = 临时.FirstOrDefault(项 => 项.名称 == "异常状态位")?.值 ?? 0;
        写命名值(临时, "异常状态位", 原值 & ~位);
        return 目标 with { 临时状态 = 临时 };
    }

    internal static byte 计算永久成长物品增量(byte 原始效果值) =>
        unchecked((byte)(原始效果值 / 2));

    internal static int 计算永久成长物品长期值(int 原值, byte 原始效果值)
    {
        // 原版人物长期五维是WORD。加法写回前也只比较AX，因此这里先把
        // 可保存状态核对为WORD，再保留WORD加法的截断顺序，最后按9999封顶。
        var 原WORD值 = checked((ushort)原值);
        var 增量 = 计算永久成长物品增量(原始效果值);
        var 相加后WORD值 = unchecked((ushort)(原WORD值 + 增量));
        return Math.Min(9999, (int)相加后WORD值);
    }

    private static 战场单位状态 永久增加战斗能力(
        战场单位状态 目标,
        int 位置,
        byte 原始效果值)
    {
        var 临时 = 目标.临时状态.ToList();
        var 名称 = $"{人物长期能力计算器.状态名称前缀}{位置}";
        var 原值 = 临时.FirstOrDefault(项 => 项.名称 == 名称)?.值
            ?? throw new InvalidDataException($"目标缺少{nameof(人物长期能力计算器)}第{位置}项长期值。");
        写命名值(临时, 名称, 计算永久成长物品长期值(原值, 原始效果值));
        var 结果 = 目标 with { 临时状态 = 临时 };
        return 改变单项能力档(结果, 位置, true);
    }

    private static bool 可以使用九转还魂丹(战场单位状态 目标) =>
        目标.职业号 < 60
        && 目标.职业号 % 3 != 2
        && 目标.等级 >= 60 * (目标.职业号 % 3 + 1);

    private static 队伍与人物状态 同步药品造成的永久成长(
        队伍与人物状态 队伍,
        战场单位状态 原目标,
        战场单位状态 新目标,
        int 物品类型)
    {
        if (物品类型 is < 78 or > 84
            || 新目标.静态人物号 < 0
            || 新目标.静态人物号 >= 队伍.人物.Count)
        {
            return 队伍;
        }

        var 人物 = 队伍.人物.ToArray();
        var 原人物 = 人物[新目标.静态人物号];
        var 专属 = 原人物.专属剧情状态.ToList();
        for (var 位置 = 0; 位置 < 5; 位置 += 1)
        {
            var 新值 = 新目标.临时状态.FirstOrDefault(
                项 => 项.名称 == $"{人物长期能力计算器.状态名称前缀}{位置}")?.值;
            if (新值 is not null)
            {
                写命名值(专属, $"人物属性:{位置}", 新值.Value);
            }
        }

        人物[新目标.静态人物号] = 原人物 with
        {
            等级 = 新目标.等级,
            经验 = 新目标.经验,
            职业号 = 新目标.职业号,
            长期HP = 物品类型 is 83 or 84 ? 新目标.HP : 原人物.长期HP,
            长期MP = 物品类型 is 83 or 84 ? 新目标.MP : 原人物.长期MP,
            专属剧情状态 = 专属,
        };
        return 队伍 with { 人物 = 人物 };
    }

    private static 战场单位状态 改变单项能力档(战场单位状态 目标, int 位置, bool 上升)
    {
        var 临时 = 目标.临时状态.ToList();
        var 名称 = $"能力档:{位置}";
        var 原值 = 临时.FirstOrDefault(项 => 项.名称 == 名称)?.值 ?? 3;
        var 新值 = 上升
            ? 原值 < 3 ? 3 : 6
            : 原值 > 3 ? 3 : 0;
        写命名值(临时, 名称, 新值);
        写命名值(临时, $"能力倒数:{位置}", 3);
        return 目标 with { 临时状态 = 临时 };
    }

    private static 战场单位状态 改变职业攻击能力档(
        战场单位状态 目标,
        bool 上升,
        bool 强制)
    {
        var 系 = 第一阶段普通物理规则.职业转兵种系(目标.职业号);
        var 类型 = 系 switch
        {
            0 or 1 or 14 or 18 or 20 or 21 or 22 or 23 or 24 or 29 or 31 or 35 or 39 => 0,
            10 or 11 or 25 or 34 or 37 => 1,
            _ => 2,
        };
        var 结果 = 目标;
        if (类型 is 0 or 2)
        {
            结果 = 强制 ? 强制写能力档(结果, 0, 上升) : 改变单项能力档(结果, 0, 上升);
        }
        if (类型 is 0 or 1)
        {
            结果 = 强制 ? 强制写能力档(结果, 2, 上升) : 改变单项能力档(结果, 2, 上升);
        }
        return 结果;
    }

    private static 战场单位状态 改变全部战斗能力档(战场单位状态 目标, bool 上升)
    {
        var 结果 = 改变职业攻击能力档(目标, 上升, true);
        foreach (var 位置 in new[] { 1, 3, 4 })
        {
            结果 = 强制写能力档(结果, 位置, 上升);
        }
        return 结果;
    }

    private static 战场单位状态 强制写能力档(战场单位状态 目标, int 位置, bool 上升)
    {
        var 临时 = 目标.临时状态.ToList();
        写命名值(临时, $"能力档:{位置}", 上升 ? 6 : 0);
        写命名值(临时, $"能力倒数:{位置}", 3);
        return 目标 with { 临时状态 = 临时 };
    }

    private int 取得HP上限(战场单位状态 单位)
        => 特殊效果.计算最大HP(单位);

    private int 取得MP上限(战场单位状态 单位)
        => 特殊效果.计算最大MP(单位);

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
