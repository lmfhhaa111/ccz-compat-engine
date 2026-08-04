using 引擎.核心.状态;
using 引擎.核心.模组;

namespace 引擎.战斗;

/// <summary>
/// 战斗动作共同使用的资源变化。这里保存的是原游戏的整数折算顺序，
/// 不能在普通攻击、招式和物品里各写一套近似算法。
/// </summary>
public static class 第一阶段行动效果规则
{
    public static 战场单位状态 增加SP(战场单位状态 单位, int 输入量)
    {
        if (输入量 <= 0 || 单位.SP >= byte.MaxValue)
        {
            return 单位;
        }

        var 除数 = 战场阵营关系.属于我方(单位.阵营) ? 4 : 2;
        var 增量 = Math.Max(1, 输入量 / 除数);
        return 单位 with { SP = Math.Min(byte.MaxValue, 单位.SP + 增量) };
    }

    public static int 计算人物经验候选(
        战场单位状态 行动者,
        战场单位状态 目标,
        bool 击倒)
    {
        var 等级差 = Math.Clamp(目标.等级 - 行动者.等级, -1, 47);
        var 候选 = 2 * 等级差 + 6;
        if (!击倒)
        {
            return 候选;
        }

        var 特殊目标 = 目标.临时状态
            .Any(项 => 项.名称 == "特殊经验目标" && 项.值 != 0);
        return 候选 + (特殊目标
            ? 48
            : 64 / (Math.Max(行动者.等级 - 目标.等级, 0) + 2));
    }

    public static 战场单位状态 增加人物经验(
        战场单位状态 单位,
        int 经验增量)
    {
        if (经验增量 > 0
            && 单位.临时状态.Any(项 => 项.名称 == "双倍经验倒数" && 项.值 > 0))
        {
            经验增量 = checked(经验增量 * 2);
        }

        if (经验增量 <= 0 || 单位.等级 >= 99)
        {
            return 单位.等级 >= 99
                ? 单位 with { 经验 = byte.MaxValue }
                : 单位;
        }

        var 等级 = 单位.等级;
        var 经验 = checked(单位.经验 + 经验增量);
        while (等级 < 99 && 经验 >= 150)
        {
            经验 -= 150;
            等级 += 1;
        }

        var 增加等级 = 等级 - 单位.等级;
        var 临时状态 = 单位.临时状态.ToArray();
        if (增加等级 > 0)
        {
            for (var 位置 = 0; 位置 < 5; 位置 += 1)
            {
                var 长期名称 = $"{人物长期能力计算器.状态名称前缀}{位置}";
                var 成长名称 = $"{人物长期能力计算器.成长状态名称前缀}{位置}";
                var 长期位置 = Array.FindIndex(
                    临时状态,
                    项 => 项.名称 == 长期名称);
                var 每级成长 = 临时状态.FirstOrDefault(
                    项 => 项.名称 == 成长名称)?.值;
                if (长期位置 >= 0 && 每级成长 is not null)
                {
                    临时状态[长期位置] = 临时状态[长期位置] with
                    {
                        值 = checked(
                            临时状态[长期位置].值 + 增加等级 * 每级成长.Value),
                    };
                }
            }
        }

        return 单位 with
        {
            等级 = 等级,
            经验 = 等级 >= 99 ? byte.MaxValue : 经验,
            临时状态 = 增加等级 > 0 ? 临时状态 : 单位.临时状态,
        };
    }

    public static (战场单位状态[] 单位, 随机数状态 随机数) 处理阵营阶段开始(
        只读模组包 模组,
        IReadOnlyList<战场单位状态> 原单位,
        随机数状态 原随机数,
        bool 处理我方)
    {
        ArgumentNullException.ThrowIfNull(模组);
        var 单位 = 原单位.ToArray();
        var 随机 = new 兼容随机数(原随机数);
        for (var i = 0; i < 单位.Length; i += 1)
        {
            var 当前 = 单位[i];
            if (!当前.参与战场
                || 战场阵营关系.属于我方(当前.阵营) != 处理我方)
            {
                continue;
            }

            当前 = 处理控制和计数(当前);
            当前 = 处理自然异常解除(模组, 单位, 当前, 随机);
            当前 = 处理能力档恢复(模组, 当前, 随机);
            单位[i] = 当前;
        }

        return (单位, 随机.导出(处理我方 ? "我方阶段开始恢复" : "敌方阶段开始恢复"));
    }

    private static 战场单位状态 处理控制和计数(战场单位状态 单位)
    {
        var 临时 = 单位.临时状态.ToList();
        var 控制 = 取值(临时, "受控倒数");
        if (控制 > 1)
        {
            写值(临时, "受控倒数", 控制 - 1);
        }
        else if (控制 == 1)
        {
            var 原阵营 = 取值(临时, "受控原阵营");
            临时.RemoveAll(项 => 项.名称 is "受控倒数" or "受控原阵营");
            单位 = 单位 with { 阵营 = Enum.IsDefined(typeof(战场阵营), 原阵营) ? (战场阵营)原阵营 : 战场阵营.敌军 };
        }

        var 双倍经验 = 取值(临时, "双倍经验倒数");
        if (双倍经验 > 1)
        {
            写值(临时, "双倍经验倒数", 双倍经验 - 1);
        }
        else if (双倍经验 == 1)
        {
            临时.RemoveAll(项 => 项.名称 == "双倍经验倒数");
        }

        return 单位 with { 临时状态 = 临时 };
    }

    private static 战场单位状态 处理自然异常解除(
        只读模组包 模组,
        IReadOnlyList<战场单位状态> 全部单位,
        战场单位状态 单位,
        兼容随机数 随机)
    {
        var 临时 = 单位.临时状态.ToList();
        var 状态位 = 取值(临时, "异常状态位");
        if ((状态位 & 0x1E) == 0)
        {
            return 单位;
        }

        var 邻接净化 = 全部单位.Any(邻居 =>
            邻居.参与战场
            && 邻居.记录号 != 单位.记录号
            && 战场阵营关系.同一方(邻居.阵营, 单位.阵营)
            && 第一阶段普通物理规则.职业转兵种系(邻居.职业号) == 37
            && Math.Max(Math.Abs(邻居.坐标.X - 单位.坐标.X), Math.Abs(邻居.坐标.Y - 单位.坐标.Y)) == 1);
        var 必定净化 = 单位.辅助号 == 151 || 邻接净化;
        var 霸气原值 = 模组.DATA.人物[单位.静态人物号].士气;
        foreach (var 位 in new[] { 0x02, 0x04, 0x08, 0x10 })
        {
            if ((状态位 & 位) == 0)
            {
                continue;
            }

            var 概率 = 必定净化
                ? 100
                : 位 == 0x08
                    ? 霸气原值 == 100 ? 100 : Math.Clamp(霸气原值 - 15, 10, 100)
                    : Math.Min((int)霸气原值, 100);
            if (随机.概率判断(概率))
            {
                状态位 &= ~位;
            }
        }

        写值(临时, "异常状态位", 状态位);
        临时.RemoveAll(项 => 项.名称.StartsWith("异常倒数:", StringComparison.Ordinal));
        return 单位 with { 临时状态 = 临时 };
    }

    private static 战场单位状态 处理能力档恢复(
        只读模组包 模组,
        战场单位状态 单位,
        兼容随机数 随机)
    {
        var 临时 = 单位.临时状态.ToList();
        var 霸气原值 = 模组.DATA.人物[单位.静态人物号].士气;
        for (var 位置 = 0; 位置 < 6; 位置 += 1)
        {
            var 名称 = $"能力档:{位置}";
            var 档位 = 临时.FirstOrDefault(项 => 项.名称 == 名称)?.值 ?? 3;
            var 新档位 = 单位.辅助号 == 151 && 档位 < 3
                ? 3
                : 档位 switch
            {
                0 or 1 => 档位 + 1,
                2 when 随机.概率判断(Math.Min((int)霸气原值, 100)) => 3,
                4 when 随机.概率判断(霸气原值 > 50 ? 10 : 60 - 霸气原值) => 3,
                5 or 6 => 档位 - 1,
                _ => 档位,
            };
            if (新档位 != 3 || 临时.Any(项 => 项.名称 == 名称))
            {
                写值(临时, 名称, 新档位);
            }
        }

        临时.RemoveAll(项 => 项.名称.StartsWith("能力倒数:", StringComparison.Ordinal));
        return 单位 with { 临时状态 = 临时 };
    }

    private static int 取值(List<命名整数状态> 状态, string 名称) =>
        状态.FirstOrDefault(项 => 项.名称 == 名称)?.值 ?? 0;

    private static void 写值(List<命名整数状态> 状态, string 名称, int 值)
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
}
