using 引擎.核心.模组;
using 引擎.核心.状态;
using 引擎.数据.当前版本;

namespace 引擎.战斗;

/// <summary>
/// 把当前版本写在程序里的“人物/职业词条”和物品表里的装备效果接到同一处。
/// 这里只负责回答单位拥有什么效果；具体效果仍由攻击、回合或招式流程执行。
/// </summary>
public sealed class 当前版本特殊效果规则
{
    private readonly 只读模组包 模组;
    private readonly 当前版本战斗常量 常量;

    public 当前版本特殊效果规则(只读模组包 模组)
    {
        this.模组 = 模组 ?? throw new ArgumentNullException(nameof(模组));
        常量 = 模组.读取已核对Json<当前版本战斗常量>("数据/当前版本战斗常量.json");
    }

    public int 取得人物或职业词条值(战场单位状态 单位, int 词条号) =>
        取得人物或职业词条值(单位, 词条号, 合并模式: 1);

    public int 取得人物或职业词条值(
        战场单位状态 单位,
        int 词条号,
        int 合并模式)
    {
        var 分配 = 常量.当前版本人物词条?.SingleOrDefault(项 => 项.词条号 == 词条号);
        if (分配 is null)
        {
            return 0;
        }

        var 职业值 = 分配.职业号 == 单位.职业号 ? 分配.效果值 : 0;
        var 人物值 = 分配.人物号.Contains(单位.静态人物号) ? 分配.效果值 : 0;
        return checked((int)合并原版规则值((uint)职业值, (uint)人物值, 合并模式));
    }

    public int 取得装备效果值(战场单位状态 单位, int 装备效果号) =>
        取得装备效果值(单位, 装备效果号, 合并模式: 1, 取值模式: 0);

    public int 取得装备效果值(
        战场单位状态 单位,
        int 装备效果号,
        int 合并模式,
        int 取值模式)
    {
        uint 结果 = 0;
        foreach (var (槽位号, 原值) in 取得各槽装备效果值及槽位(单位, 装备效果号))
        {
            var 当前值 = 取值模式 == 0 ? (uint)原值 : 100U;
            结果 = 合并原版装备槽值(结果, 当前值, 合并模式, 槽位号);
        }

        return checked((int)结果);
    }

    public int 计算最大HP(战场单位状态 单位, 人物运行状态 人物)
        => 计算最大HP(单位, 人物.长期HP);

    public int 计算最大HP(战场单位状态 单位, long 长期HP)
    {
        // 0x0042B8E7只读长期HP的低WORD作为最终基值；
        // 但百分比装备的0x00452815会读完整DWORD。两个宽度不能合并。
        var 完整长期值 = unchecked((uint)长期HP);
        var 基础 = unchecked((ushort)长期HP);
        var 加成 = 计算原版七项装备加成(单位, 5, 完整长期值);
        return (int)Math.Min(ushort.MaxValue, unchecked((uint)基础 + 加成));
    }

    public int 计算最大MP(战场单位状态 单位, 人物运行状态 人物)
        => 计算最大MP(单位, 人物.长期MP);

    public int 计算最大MP(战场单位状态 单位, int 长期MP)
    {
        // 0x0042B93F从人物长期MP的BYTE字段取值，最终也按BYTE封顶。
        var 基础 = unchecked((byte)长期MP);
        var 加成 = 计算原版七项装备加成(单位, 6, 基础);
        return (int)Math.Min(byte.MaxValue, unchecked((uint)基础 + 加成));
    }

    /// <summary>
    /// 翻译0x00407C35对外功、内功、防御、灵巧、重击、HP和MP的统一三槽扫描。
    /// 项目号保留原程序顺序：0外功、1防御、2内功、3灵巧、4重击、5 HP、6 MP。
    /// </summary>
    internal uint 计算原版七项装备加成(
        战场单位状态 单位,
        int 原版项目号,
        uint 人物长期基值)
    {
        if (unchecked((uint)原版项目号) > 6u)
        {
            throw new ArgumentOutOfRangeException(nameof(原版项目号));
        }

        uint 结果 = 0;
        var 主槽 = new[]
        {
            (单位.武器号, 单位.武器等级),
            (单位.防具号, 单位.防具等级),
        };
        foreach (var (物品号, 等级) in 主槽)
        {
            if (物品号 < 0 || 物品号 >= 模组.物品.Count)
            {
                continue;
            }

            var 物品 = 模组.物品[物品号];
            // 主槽的0x40C674基础值只接受运行类型0..25；26以上的值
            // 即使被异常状态放进武器/防具槽，也不能当作固定基础能力。
            var 基础项目 = 映射主槽基础项目(物品.类型);
            if (基础项目 == 原版项目号
                || 基础项目 == 10 && 原版项目号 is 0 or 2)
            {
                var 基础加成 = 计算原版装备基础能力(
                    物品.初始能力,
                    物品.类型 < 26 ? 物品.升级成长 : 0,
                    等级);
                结果 = unchecked(结果 + (uint)基础加成);
            }

            // 类型<26的奇数记录才有第二效果。效果号来自
            // DATA.类型参数，值来自特效效果值，等级缩放继续共用0x420119。
            if (物品.类型 < 26
                && (物品.类型 & 1) != 0
                && 映射主槽效果项目(物品.类型参数) == 原版项目号)
            {
                var 效果值 = 按原版装备等级缩放(
                    物品.类型参数,
                    物品.特效效果值,
                    等级,
                    常量.装备效果满10级覆盖表);
                结果 = unchecked(结果 + 按原版百分比(人物长期基值, 效果值));
            }
        }

        if (单位.辅助号 >= 0 && 单位.辅助号 < 模组.物品.Count)
        {
            var 辅助 = 模组.物品[单位.辅助号];
            if (映射辅助槽效果项目(辅助.类型) == 原版项目号)
            {
                // 辅助槽只读初始值，不读等级；0就是0，不转换为开关值1。
                结果 = unchecked(
                    结果 + 按原版百分比(人物长期基值, 辅助.初始能力));
            }
        }

        return 结果;
    }

    internal static int 计算原版装备基础能力(int 初始能力, int 升级成长, int 等级)
    {
        var 原版等级 = unchecked((byte)等级);
        var 数值 = (long)初始能力 + (long)Math.Max(0, 原版等级 - 1) * 升级成长;
        return (int)Math.Min(byte.MaxValue, 数值);
    }

    private static int 映射主槽基础项目(byte 物品类型) =>
        物品类型 switch
        {
            <= 13 => 0,
            <= 17 => 2,
            <= 19 => 10,
            <= 25 => 1,
            _ => -1,
        };

    private static int 映射主槽效果项目(byte 效果号) =>
        效果号 switch
        {
            0x20 => 0,
            0x21 => 1,
            0x22 => 2,
            0x23 => 3,
            0x24 => 4,
            0x25 => 5,
            0x26 => 6,
            0x27 => 8,
            0x28 => 7,
            0x5C => 9,
            0xFE => 10,
            _ => -1,
        };

    private static int 映射辅助槽效果项目(byte 物品类型) =>
        物品类型 < 26
            ? 映射主槽基础项目(物品类型)
            : 映射主槽效果项目(物品类型);

    private static uint 按原版百分比(uint 基值, int 百分比) =>
        unchecked(基值 * (uint)百分比) / 100u;

    public static 人物运行状态 取得人物运行状态(
        游戏状态 状态,
        战场单位状态 单位)
    {
        if (单位.静态人物号 < 0 || 单位.静态人物号 >= 状态.队伍与人物.人物.Count)
        {
            throw new InvalidDataException(
                $"战场记录{单位.记录号}的静态人物号{单位.静态人物号}越界，无法读取长期HP/MP。");
        }

        return 状态.队伍与人物.人物[单位.静态人物号];
    }

    private IEnumerable<int> 取得各槽装备效果值(战场单位状态 单位, int 装备效果号) =>
        取得各槽装备效果值及槽位(单位, 装备效果号).Select(项 => 项.效果值);

    private IEnumerable<(int 槽位号, int 效果值)> 取得各槽装备效果值及槽位(
        战场单位状态 单位,
        int 装备效果号)
    {
        var 槽位 = new[]
        {
            (单位.武器号, 单位.武器等级),
            (单位.防具号, 单位.防具等级),
            (单位.辅助号, 单位.辅助等级),
        };
        for (var 槽位号 = 0; 槽位号 < 槽位.Length; 槽位号++)
        {
            var (物品号, 等级) = 槽位[槽位号];
            if (物品号 < 0 || 物品号 >= 模组.物品.Count)
            {
                continue;
            }

            var 物品 = 模组.物品[物品号];
            if (物品.宝物图鉴标记 == 0)
            {
                continue;
            }
            // 普通武器、防具把宝物效果号放在“类型参数”里；84号起的专用
            // 宝物以及Star扩展宝物则把效果号直接放在“类型”里。两类记录
            // 都是当前版本真实会装备的物品，不能只认其中一个字段。
            var 是专用宝物 = 物品号 >= 84;
            if ((!是专用宝物 && 物品.类型参数 == 装备效果号)
                || (是专用宝物 && 物品.类型 == 装备效果号))
            {
                // 普通装备的数值在特效效果值；专用宝物的效果参数在初始能力。
                // 参数为0的专用宝物仍代表效果已启用，因此用1保留开关语义。
                var 原效果值 = 是专用宝物
                    ? (int)物品.初始能力
                    : 物品.特效效果值;
                var 效果值 = 是专用宝物
                    ? 原效果值 == 0 ? 1 : 原效果值
                    : 按原版装备等级缩放(
                        装备效果号,
                        原效果值,
                        等级,
                        常量.装备效果满10级覆盖表);
                yield return (槽位号, 效果值);
            }
        }
    }

    /// <summary>
    /// 逐条翻译0x00420119。输入和原版一样先截成BYTE；
    /// 返回值保留该函数内部算出的32位整数，只有表覆盖值是BYTE。
    /// </summary>
    internal static int 按原版装备等级缩放(
        int 效果号,
        int 原效果值,
        int 装备等级,
        IReadOnlyList<byte> 满10级覆盖表)
    {
        var 号 = unchecked((byte)效果号);
        var 值 = (uint)unchecked((byte)原效果值);
        var 等级 = (uint)unchecked((byte)装备等级);

        if (号 is not 0x66 and not 0x6C)
        {
            if (号 == 0x1F)
            {
                等级 = unchecked(等级 + 1);
                值 = unchecked(值 * 等级);
                if (等级 < 11)
                {
                    return unchecked((int)值);
                }
            }
            else
            {
                if (等级 < 7)
                {
                    return unchecked((int)值);
                }

                值 = 号 switch
                {
                    0x33 when unchecked((byte)值) == 4 => unchecked(值 + 3),
                    0x33 => 值,
                    0x32 => unchecked(值 * 2),
                    0x36 or 0x42 or 0x46 => unchecked(值 + 1),
                    _ => unchecked(值 * 3) >> 1,
                };
            }
        }

        if (等级 < 10)
        {
            return unchecked((int)值);
        }

        var 索引 = 号 < 0x59 ? 号 - 0x1A : 号 - 0x2C;
        if (索引 < 0 || 索引 >= 满10级覆盖表.Count)
        {
            throw new InvalidDataException(
                $"装备效果号0x{号:X2}无法索引0x00462364的满10级覆盖表。");
        }

        var 覆盖值 = 满10级覆盖表[索引];
        return 覆盖值 == 0xFE ? unchecked((int)值) : 覆盖值;
    }

    public int 取得合并效果值(战场单位状态 单位, int 人物词条号, int 装备效果号) =>
        取得合并效果值(单位, 人物词条号, 装备效果号, 合并模式: 1, 装备取值模式: 0);

    public int 取得合并效果值(
        战场单位状态 单位,
        int 人物词条号,
        int 装备效果号,
        int 合并模式,
        int 装备取值模式 = 0)
    {
        var 人物职业值 = (uint)取得人物或职业词条值(单位, 人物词条号, 合并模式);
        var 装备值 = (uint)取得装备效果值(单位, 装备效果号, 合并模式, 装备取值模式);
        var 右值 = 合并模式 == 2 && 人物职业值 == 0 ? 装备值 : 人物职业值;
        return checked((int)合并原版规则值(装备值, 右值, 合并模式));
    }

    internal static uint 合并原版规则值(uint 左值, uint 右值, int 合并模式) =>
        合并模式 switch
        {
            0 => unchecked(左值 + 右值),
            1 => 左值 >= 右值 ? 左值 : 右值,
            3 => 左值 | 右值,
            _ => (左值 & 0xFF) == 7 ? 左值 : 右值,
        };

    internal static uint 合并原版装备槽值(
        uint 已合并,
        uint 当前值,
        int 合并模式,
        int 槽位号)
    {
        var 结果 = 合并模式 switch
        {
            0 or 1 => unchecked(已合并 + 当前值),
            2 => 已合并 == 7 ? 已合并 : 当前值,
            3 => 已合并 | 当前值,
            4 => 当前值,
            >= 5 => 合并模式 - 5 == 槽位号 || 已合并 == 0 ? 当前值 : 已合并,
            _ => 已合并,
        };
        return Math.Min(0xFFU, 结果);
    }

    public int 取得装备效果位并集(战场单位状态 单位, int 装备效果号) =>
        取得各槽装备效果值(单位, 装备效果号)
            .Aggregate(0, (结果, 当前) => 结果 | 当前);

    public int 计算装备百分比加成(
        战场单位状态 单位,
        int 装备效果号,
        int 人物长期基值) =>
        取得各槽装备效果值(单位, 装备效果号)
            .Sum(百分比 => 人物长期基值 * 百分比 / 100);

    public bool 有效果(战场单位状态 单位, int 人物词条号, int 装备效果号) =>
        取得合并效果值(单位, 人物词条号, 装备效果号) != 0;

    public bool 有同仇敌忾(战场单位状态 单位) =>
        取得人物或职业词条值(单位, 59) != 0
        || 取得装备效果值(单位, 0x63) != 0;
}
