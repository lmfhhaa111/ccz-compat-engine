using 引擎.核心.模组;
using 引擎.核心.状态;

namespace 引擎.战斗;

/// <summary>
/// 普通物理攻击的穿透模板与副目标顺序。
/// 评分和真实结算必须共用这里的模板来源，避免AI以为会打到
/// 某个人，真正执行时却使用另一组范围。
/// </summary>
public sealed class 第一阶段物理目标规则
{
    private readonly 当前版本特殊效果规则 特殊效果;

    public 第一阶段物理目标规则(只读模组包 模组)
    {
        ArgumentNullException.ThrowIfNull(模组);
        特殊效果 = new 当前版本特殊效果规则(模组);
    }

    /// <summary>
    /// 对应原程序0x407826在普通AI评分期间的有效分支。
    /// 人物绝技24至27的上下文只在正式执行时建立，不能提前混入AI评分。
    /// </summary>
    public int 取得AI评分穿透模板(战场单位状态 单位, int 规则模式4087)
    {
        var 含沙射影 = 特殊效果.取得装备效果值(单位, 0x33);
        return 取得穿透模板(
            规则模式4087,
            人物绝技模板: 0,
            装备模板: 含沙射影,
            职业模板: 取得职业穿透模板(单位.职业号));
    }

    internal static int 取得穿透模板(
        int 规则模式4087,
        int 人物绝技模板,
        int 装备模板,
        int 职业模板)
    {
        if (unchecked((byte)规则模式4087) != 0)
        {
            return 0;
        }

        return 人物绝技模板 != 0
            ? 人物绝技模板
            : 装备模板 != 0
                ? 装备模板
                : 职业模板;
    }

    /// <summary>
    /// 当前镜像0x407881的80字节详细职业穿透表。
    /// 未列出的职业表项全部是0。
    /// </summary>
    internal static int 取得职业穿透模板(int 职业号) => 职业号 switch
    {
        27 => 4,
        41 or 72 or 78 => 1,
        _ => 0,
    };

    /// <summary>
    /// 只生成0x4389C9会交给0x438C05评分的附加目标，不包含主目标。
    /// 模板1和4的顺序分别来自0x42398A的四邻域表和0x435E37的方向分支。
    /// </summary>
    public static IReadOnlyList<战场单位状态> 按原版顺序枚举穿透副目标(
        战场单位状态 攻击者,
        战场单位状态 主目标,
        int 模板号,
        IEnumerable<战场单位状态> 候选)
    {
        ArgumentNullException.ThrowIfNull(候选);
        if (模板号 == 0)
        {
            return [];
        }

        // 含沙射影的装备参数为20。AI评分调用0x435CE6时只接受0..8，
        // 20会走默认空列表，随后由0x438C05把主分扣4。这是原版AI行为，
        // 不能拿真实执行时的20格扩展代替它。
        if (模板号 > 8)
        {
            return [];
        }

        IReadOnlyList<坐标> 坐标顺序 = 模板号 switch
        {
            1 =>
            [
                new 坐标(主目标.坐标.X, 主目标.坐标.Y - 1),
                new 坐标(主目标.坐标.X + 1, 主目标.坐标.Y),
                new 坐标(主目标.坐标.X, 主目标.坐标.Y + 1),
                new 坐标(主目标.坐标.X - 1, 主目标.坐标.Y),
            ],
            4 => [取得主目标后一格(攻击者.坐标, 主目标.坐标)],
            _ => throw new InvalidDataException(
                $"当前职业穿透表不会产生模板{模板号}，尚未为该模板证明AI目标生成顺序。"),
        };

        var 按坐标 = 候选
            .Where(项 => 项.参与战场
                && 项.HP > 0
                && !战场阵营关系.同一方(项.阵营, 攻击者.阵营))
            .GroupBy(项 => 项.坐标)
            .ToDictionary(组 => 组.Key, 组 => 组.First());
        var 结果 = new List<战场单位状态>();
        foreach (var 坐标 in 坐标顺序)
        {
            if (按坐标.TryGetValue(坐标, out var 目标))
            {
                结果.Add(目标);
            }
        }

        return 结果;
    }

    public static IReadOnlyList<战场单位状态> 按AI原版顺序枚举穿透副目标(
        战场单位状态 攻击者,
        战场单位状态 主目标,
        int 模板号,
        IEnumerable<战场单位状态> 候选) =>
        按原版顺序枚举穿透副目标(攻击者, 主目标, 模板号, 候选);

    internal static uint 追加穿透评分(
        uint 主分,
        IReadOnlyList<(uint 伤害, int 当前HP)> 副目标)
    {
        if (副目标.Count == 0)
        {
            return 主分 > 4 ? 主分 - 4 : 0;
        }

        foreach (var (伤害, 当前HP) in 副目标)
        {
            主分 = unchecked(主分 + (伤害 >= 当前HP ? 100u : 3u));
        }

        return 主分;
    }

    internal static byte 应用反击修正并截断(uint 原始分, bool 候选格会被反击)
    {
        if (候选格会被反击 && 原始分 > 1)
        {
            原始分 -= 1;
        }

        // 0x438917在0x4389A0只保存0x4389C9返回值的AL。
        return unchecked((byte)原始分);
    }

    private static 坐标 取得主目标后一格(坐标 攻击点, 坐标 主目标)
    {
        var dx = Math.Sign(主目标.X - 攻击点.X);
        var dy = Math.Sign(主目标.Y - 攻击点.Y);
        return new 坐标(主目标.X + dx, 主目标.Y + dy);
    }
}
