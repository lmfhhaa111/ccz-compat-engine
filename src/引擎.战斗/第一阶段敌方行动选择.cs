using 引擎.核心.模组;
using 引擎.核心.状态;
using 引擎.数据.当前版本;

namespace 引擎.战斗;

public sealed record 敌方行动选择(
    坐标 落点,
    IReadOnlyList<坐标> 移动路径,
    玩家战斗动作类型 动作类型,
    int? 目标记录号,
    int? 招式号,
    int 分数,
    string 原因);

/// <summary>
/// 第一阶段敌方的落点、普通攻击和目标一起枚举。这里不会消耗真实战斗随机数。
/// </summary>
public sealed class 第一阶段敌方行动选择
{
    private readonly 只读模组包 模组;
    private readonly 第一阶段战场地图 地图;
    private readonly 第一阶段普通物理规则 普通物理;
    private readonly 第一阶段招式与物品规则 招式规则;
    private readonly 第一阶段移动规则 移动规则;
    private readonly IReadOnlyList<int> 剧本方针转运行方针;

    public 第一阶段敌方行动选择(只读模组包 模组, 第一阶段战场地图 地图)
    {
        this.模组 = 模组 ?? throw new ArgumentNullException(nameof(模组));
        this.地图 = 地图 ?? throw new ArgumentNullException(nameof(地图));
        普通物理 = new 第一阶段普通物理规则(模组, 地图);
        招式规则 = new 第一阶段招式与物品规则(模组, 地图);
        移动规则 = new 第一阶段移动规则(模组);
        var 常量 = 模组.读取已核对Json<当前版本战斗常量>("数据/当前版本战斗常量.json");
        剧本方针转运行方针 = 常量.剧本方针转运行方针;
    }

    public 敌方行动选择 选择(
        游戏状态 状态,
        战场单位状态 行动者)
    {
        var 全部单位 = 状态.战场.单位;
        var 对手 = 全部单位
            .Where(项 => 项.参与战场 && 战场阵营关系.属于我方(项.阵营))
            .OrderBy(项 => 项.记录号)
            .ToArray();
        if (对手.Length == 0)
        {
            return new 敌方行动选择(
                行动者.坐标,
                [行动者.坐标],
                玩家战斗动作类型.待命,
                null,
                null,
                0,
                "没有存活对手");
        }

        var 运行方针 = 读取运行方针(行动者.AI方针);
        var 指定人物 = 行动者.AI目标人物号 is int 指定人物号
            ? 全部单位.FirstOrDefault(
                项 => 项.参与战场 && 项.静态人物号 == 指定人物号)
            : null;
        if (行动者.AI目标人物号 is not null && 指定人物 is null)
        {
            运行方针 = 1;
        }

        var 移动力 = 运行方针 == 2 ? 0 : 移动规则.取得最终移动力(行动者);
        if (运行方针 == 3 && !对手.Any(目标 => 当前移动预算能够摸到(全部单位, 行动者, 目标, 移动力)))
        {
            return new 敌方行动选择(
                行动者.坐标,
                [行动者.坐标],
                玩家战斗动作类型.待命,
                null,
                null,
                0,
                "被动开关没有打开");
        }

        var 移动图 = 取得当前移动图(状态, 行动者);
        var 落点顺序 = 移动图.发现顺序;
        if (运行方针 == 4)
        {
            return 选择纯移动(
                行动者,
                指定人物?.坐标 ?? 行动者.AI目标坐标,
                移动图);
        }

        var 指定目标记录号 = 指定人物?.记录号;
        敌方行动选择? 最佳落点 = null;
        var 可用招式 = 招式规则.取得职业已学招式(行动者)
            .Where(编号 => 模组.DATA.招式[编号].MP消耗 <= 行动者.MP)
            .Where(编号 => 编号 == 10)
            .ToArray();
        foreach (var 落点 in 落点顺序)
        {
            敌方行动选择? 本格普通 = null;
            foreach (var 目标 in 对手)
            {
                if (!在普通攻击范围(行动者.职业号, 落点, 目标.坐标))
                {
                    continue;
                }

                // sub_438917会把候选格临时写入0x005000CE，物理预览的
                // 方向修正会读取这个覆盖坐标；这里因此必须用候选落点。
                var 站位后的行动者 = 行动者 with { 坐标 = 落点 };
                var 预计伤害 = 普通物理.预览确定性伤害(站位后的行动者, 目标);
                var 分数 = 计算攻击目标分(
                    状态,
                    目标,
                    预计伤害,
                    指定目标记录号);
                // 原程序随后把目标的普通攻击范围铺到临时格表里。如果当前
                // 候选格会被目标反击，分数减1；分数为1时不再继续减。
                if (分数 > 1
                    && 在普通攻击范围(
                        目标.职业号,
                        目标.坐标,
                        落点))
                {
                    分数 -= 1;
                }
                var 候选 = new 敌方行动选择(
                    落点,
                    移动图.取得路径(行动者.坐标, 落点),
                    玩家战斗动作类型.普通攻击,
                    目标.记录号,
                    null,
                    分数,
                    "普通攻击候选");
                if (本格普通 is null || 候选.分数 > 本格普通.分数)
                {
                    本格普通 = 候选;
                }
            }

            敌方行动选择? 本格招式 = null;
            var 站位 = 行动者 with { 坐标 = 落点 };
            foreach (var 招式号 in 可用招式)
            {
                foreach (var 目标 in 对手)
                {
                    if (!招式规则.在招式施法范围(招式号, 落点, 目标.坐标))
                    {
                        continue;
                    }

                    var 预计伤害 = 招式规则.预览确定性招式伤害(
                        状态,
                        站位,
                        招式号,
                        目标);
                    var 分数 = 计算攻击目标分(
                        状态,
                        目标,
                        预计伤害,
                        指定目标记录号);
                    if (分数 <= 0)
                    {
                        continue;
                    }

                    var 候选 = new 敌方行动选择(
                        落点,
                        移动图.取得路径(行动者.坐标, 落点),
                        玩家战斗动作类型.招式,
                        目标.记录号,
                        招式号,
                        分数,
                        $"招式{招式号}候选");
                    if (本格招式 is null || 候选.分数 > 本格招式.分数)
                    {
                        本格招式 = 候选;
                    }
                }
            }

            var 本格动作 = 本格普通;
            if (本格招式 is not null
                && (本格动作 is null || 本格招式.分数 > 本格动作.分数))
            {
                本格动作 = 本格招式;
            }

            if (本格动作 is null)
            {
                continue;
            }

            var 普通分 = 本格普通?.分数 ?? 0;
            var 动作分 = 本格动作.分数;
            var 总分 = 计算落点总分(
                行动者,
                站位,
                运行方针,
                动作分,
                普通分);
            本格动作 = 本格动作 with
            {
                分数 = 总分,
                原因 = $"{本格动作.原因}，落点总分{总分}",
            };
            if (最佳落点 is null
                || 本格动作.分数 > 最佳落点.分数
                || 本格动作.分数 == 最佳落点.分数 && 运行方针 is 0 or 4)
            {
                最佳落点 = 本格动作;
            }
        }

        if (最佳落点 is not null)
        {
            return 最佳落点;
        }

        if (运行方针 is 2 or 3)
        {
            return new 敌方行动选择(
                行动者.坐标,
                [行动者.坐标],
                玩家战斗动作类型.待命,
                null,
                null,
                0,
                "当前没有合法攻击");
        }

        return 选择导航移动(
            全部单位,
            行动者,
            对手,
            指定人物?.坐标 ?? 行动者.AI目标坐标,
            移动图);
    }

    private static int 计算攻击目标分(
        游戏状态 状态,
        战场单位状态 目标,
        int 预计伤害,
        int? 指定目标记录号)
    {
        var 分数 = 目标.记录号 == 指定目标记录号 ? 98 : 0;
        分数 += Math.Max(预计伤害 * 100 / Math.Max(1, 目标.HP), 1);
        if ((取临时状态(目标, "异常状态位") & 0x08) != 0)
        {
            分数 += 8;
        }

        // 原程序读取的是当前战场“敌方主将”全局值，不是被敌军攻击的
        // 玩家主将。敌军挑玩家目标时，普通玩家人物因此只加4分。
        var 敌方主将人物号 = 状态.战场.临时全局值
            .FirstOrDefault(项 => 项.名称 == "敌方主将人物号")?.值;
        分数 += 目标.静态人物号 == 敌方主将人物号 || 目标.记录号 == 35 ? 8 : 4;

        // 动作分先保存在一个字节里，超过255会回绕；地形分稍后才饱和。
        return unchecked((byte)分数);
    }

    private int 计算落点总分(
        战场单位状态 行动者,
        战场单位状态 站位,
        int 运行方针,
        int 动作分,
        int 普通分)
    {
        var 最大HP = 计算最大HP(行动者);
        var 地形号 = 地图.取得地形(站位.坐标);
        var 是据点 = 地形号 is >= 0x12 and <= 0x16;
        var 低HP = 行动者.HP > 0 && 行动者.HP <= 最大HP * 2 / 5;
        var 分数 = 低HP && 运行方针 is not (2 or 4) && 是据点 ? 50 : 0;
        分数 = unchecked((byte)(分数 + 动作分));
        分数 = Math.Min(
            255,
            分数 + Math.Max(普通物理.取得当前地形发挥(站位) - 10, 0));
        if (是据点)
        {
            分数 = Math.Min(
                255,
                分数 + (行动者.HP * 5 >= 最大HP ? 1 : 8));
        }

        if (站位.坐标 == 行动者.坐标 && 普通分 == 0)
        {
            分数 = Math.Min(255, 分数 + 1);
        }

        return 分数;
    }

    private 敌方行动选择 选择纯移动(
        战场单位状态 行动者,
        坐标? 目标,
        第一阶段移动图 移动图)
    {
        if (目标 is null)
        {
            return new 敌方行动选择(
                行动者.坐标,
                [行动者.坐标],
                玩家战斗动作类型.待命,
                null,
                null,
                1,
                "纯移动方针没有有效目标");
        }

        敌方行动选择? 最佳 = null;
        foreach (var 落点 in 移动图.发现顺序)
        {
            var 距离 = 曼哈顿距离(落点, 目标);
            var 目标分 = 距离 == 0 ? 10 : 距离 == 1 ? 9 : 0;
            var 站位 = 行动者 with { 坐标 = 落点 };
            var 分数 = Math.Min(
                255,
                目标分 + Math.Max(普通物理.取得当前地形发挥(站位) - 10, 0));
            if (落点 == 行动者.坐标)
            {
                分数 = Math.Min(255, 分数 + 1);
            }

            var 候选 = new 敌方行动选择(
                落点,
                移动图.取得路径(行动者.坐标, 落点),
                玩家战斗动作类型.待命,
                null,
                null,
                分数,
                "跟随或逃跑只选择移动落点");
            if (最佳 is null || 候选.分数 >= 最佳.分数)
            {
                最佳 = 候选;
            }
        }

        return 最佳!;
    }

    private 敌方行动选择 选择导航移动(
        IReadOnlyList<战场单位状态> 全部单位,
        战场单位状态 行动者,
        IReadOnlyList<战场单位状态> 对手,
        坐标? 指定坐标,
        第一阶段移动图 当前移动图)
    {
        var 导航目标 = 指定坐标;
        var 最大预算 = checked(地图.宽 * 地图.高 * byte.MaxValue);
        var 导航图 = 建立移动图(全部单位, 行动者, 最大预算);
        if (导航目标 is null)
        {
            var 最佳代价 = int.MaxValue;
            foreach (var 目标 in 对手)
            {
                if (导航图.到达代价.TryGetValue(目标.坐标, out var 代价)
                    && 代价 < 最佳代价)
                {
                    最佳代价 = 代价;
                    导航目标 = 目标.坐标;
                }
            }
        }

        if (导航目标 is null)
        {
            return new 敌方行动选择(
                行动者.坐标,
                [行动者.坐标],
                玩家战斗动作类型.待命,
                null,
                null,
                0,
                "没有可到达的导航目标");
        }

        if (!导航图.到达代价.ContainsKey(导航目标))
        {
            return new 敌方行动选择(
                行动者.坐标,
                [行动者.坐标],
                玩家战斗动作类型.待命,
                null,
                null,
                0,
                "导航目标当前不可到达");
        }

        var 导航路径 = 导航图.取得路径(行动者.坐标, 导航目标);
        var 落点 = 导航路径.Last(点 => 当前移动图.可停留坐标.Contains(点));
        return new 敌方行动选择(
            落点,
            当前移动图.取得路径(行动者.坐标, 落点),
            玩家战斗动作类型.待命,
            null,
            null,
            1,
            "按原生距离图向接敌位置移动");
    }

    private int 计算最大HP(战场单位状态 单位)
    {
        var 人物 = 模组.DATA.人物[单位.静态人物号];
        var 职业 = 模组.DATA.职业详细[单位.职业号];
        return 人物.初始HP + 单位.等级 * 职业.HP成长;
    }

    private static int 取临时状态(战场单位状态 单位, string 名称) =>
        单位.临时状态.FirstOrDefault(项 => 项.名称 == 名称)?.值 ?? 0;

    public bool 在普通攻击范围(int 职业号, 坐标 攻击点, 坐标 目标点)
    {
        var 模板 = 模组.DATA.职业详细[职业号].攻击范围模板号;
        var dx = Math.Abs(攻击点.X - 目标点.X);
        var dy = Math.Abs(攻击点.Y - 目标点.Y);
        return 模板 switch
        {
            1 => Math.Max(dx, dy) == 1,
            5 => (dx == 0 && dy is 1 or 2) || (dy == 0 && dx is 1 or 2),
            _ => throw new NotSupportedException(
                $"第一项成果尚未核对普通攻击范围模板{模板}，不能把它当成相邻攻击。"),
        };
    }

    public 第一阶段移动图 取得当前移动图(
        游戏状态 状态,
        战场单位状态 行动者)
    {
        ArgumentNullException.ThrowIfNull(状态);
        ArgumentNullException.ThrowIfNull(行动者);
        var 运行方针 = 读取运行方针(行动者.AI方针);
        var 移动力 = 运行方针 == 2
            ? 0
            : 移动规则.取得最终移动力(行动者);
        return 建立移动图(状态.战场.单位, 行动者, 移动力);
    }

    private bool 当前移动预算能够摸到(
        IReadOnlyList<战场单位状态> 全部单位,
        战场单位状态 行动者,
        战场单位状态 目标,
        int 移动力) =>
        建立移动图(全部单位, 行动者, 移动力)
            .到达代价
            .ContainsKey(目标.坐标);

    private 第一阶段移动图 建立移动图(
        IReadOnlyList<战场单位状态> 全部单位,
        战场单位状态 行动者,
        int 移动力)
    {
        var 其他单位 = 全部单位
            .Where(项 => 项.参与战场 && 项.记录号 != 行动者.记录号)
            .ToArray();
        var 不可停留 = 其他单位
            .Select(项 => 项.坐标)
            .ToHashSet();
        var 不可经过 = 第一阶段移动规则.建立不可经过格(全部单位, 行动者);
        return 建立移动图(行动者, 移动力, 不可停留, 不可经过);
    }

    private 第一阶段移动图 建立移动图(
        战场单位状态 行动者,
        int 移动力,
        IReadOnlySet<坐标> 不可停留,
        IReadOnlySet<坐标>? 不可经过 = null)
    {
        return 第一阶段原生移动图.建立(
            地图,
            行动者.坐标,
            移动力,
            移动规则.取得地形移动消耗(行动者),
            不可停留,
            不可经过 ?? 不可停留);
    }

    private int 读取运行方针(string 方针)
    {
        const string 前缀 = "原脚本方针";
        if (!方针.StartsWith(前缀, StringComparison.Ordinal)
            || !int.TryParse(方针.AsSpan(前缀.Length), out var 剧本方针)
            || 剧本方针 < 0
            || 剧本方针 >= 剧本方针转运行方针.Count)
        {
            throw new InvalidDataException($"不认识敌方AI方针“{方针}”。");
        }

        return 剧本方针转运行方针[剧本方针];
    }

    private static int 曼哈顿距离(坐标 左, 坐标 右) =>
        Math.Abs(左.X - 右.X) + Math.Abs(左.Y - 右.Y);
}
