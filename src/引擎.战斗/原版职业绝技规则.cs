using 引擎.核心.状态;

namespace 引擎.战斗;

/// <summary>
/// 0x00411221的九项职业绝技共用目标表与BYTE状态写入规则。
/// 目标顺序以原版1600字节占用表为准，不从战场单位数组或记录号重排。
/// </summary>
internal static class 原版职业绝技规则
{
    public static int[] 建立模板目标位置(
        IReadOnlyList<战场单位状态> 单位,
        int 施术位置,
        IReadOnlyList<byte> 原版地图占用表,
        int 地图宽,
        int 地图高,
        byte 敌军援军互相攻击值,
        bool 目标同方,
        bool 允许施术者,
        bool 限制目标等级,
        int 模板号)
    {
        ArgumentNullException.ThrowIfNull(单位);
        ArgumentNullException.ThrowIfNull(原版地图占用表);
        if ((uint)施术位置 >= (uint)单位.Count)
        {
            throw new ArgumentOutOfRangeException(nameof(施术位置));
        }
        if (模板号 is not (6 or 10))
        {
            throw new ArgumentOutOfRangeException(nameof(模板号));
        }

        var 施术者 = 单位[施术位置];
        var 施术者动态组 = 取得动态阵营组(施术者, 敌军援军互相攻击值);
        IEnumerable<坐标> 坐标顺序 = 模板号 == 10
            ? 枚举全图坐标(地图宽, 地图高, null)
            : 第一阶段攻击范围模板.取得原生写格偏移(6)
                .Select(偏移 => new 坐标(
                    施术者.坐标.X + 偏移.X,
                    施术者.坐标.Y + 偏移.Y));
        if (模板号 == 6 && 目标同方 && 允许施术者)
        {
            坐标顺序 = new[] { 施术者.坐标 }.Concat(坐标顺序);
        }
        var 结果 = new List<int>();
        foreach (var 当前坐标 in 坐标顺序)
        {
            var 位置 = 按占用表取得位置(
                单位,
                原版地图占用表,
                地图宽,
                地图高,
                当前坐标);
            if (位置 < 0)
            {
                continue;
            }

            var 目标 = 单位[位置];
            if (目标.原版活动类型 != 2
                || unchecked((uint)目标.HP) == 0
                || (!允许施术者 && 目标.记录号 == 施术者.记录号)
                || (取得动态阵营组(目标, 敌军援军互相攻击值) == 施术者动态组) != 目标同方
                || (限制目标等级
                    && unchecked((byte)目标.等级) > unchecked((byte)施术者.等级)))
            {
                continue;
            }

            结果.Add(位置);
        }

        return 结果.ToArray();
    }

    public static int[] 建立四号全图目标位置(
        IReadOnlyList<战场单位状态> 单位,
        int 施术位置,
        IReadOnlyList<byte> 原版地图占用表,
        int 地图宽,
        int 地图高)
    {
        var 选择我方原始分类 = unchecked((sbyte)单位[施术位置].原版阵营分类) >= 2;
        var 结果 = new List<int>();
        foreach (var 坐标 in 枚举全图坐标(地图宽, 地图高, null))
        {
            var 位置 = 按占用表取得位置(
                单位,
                原版地图占用表,
                地图宽,
                地图高,
                坐标);
            if (位置 < 0 || 单位[位置].原版活动类型 != 2)
            {
                continue;
            }

            // 0x43FC1A先把BYTE原始阵营分类大于5的值归一到0，
            // 再按施术者signed BYTE分支比较；不能把原始6以上当成独立阵营。
            var 分类 = 归一化四号阵营分类(单位[位置].原版阵营分类);
            if (选择我方原始分类 ? 分类 is 0 or 1 : 分类 == 2)
            {
                结果.Add(位置);
            }
        }

        return 结果.ToArray();
    }

    private static byte 归一化四号阵营分类(byte 原始分类) =>
        原始分类 > 5 ? (byte)0 : 原始分类;

    public static int[] 建立八号记录序目标位置(IReadOnlyList<战场单位状态> 单位)
    {
        ArgumentNullException.ThrowIfNull(单位);
        return 单位
            .Select((当前, 位置) => (当前, 位置))
            .Where(项 => 项.当前.记录号 is >= 0 and <= 114 && 项.当前.原版活动类型 == 2)
            .OrderBy(项 => 项.当前.记录号)
            .Select(项 => 项.位置)
            .ToArray();
    }

    public static bool 同动态阵营(
        战场单位状态 左,
        战场单位状态 右,
        byte 敌军援军互相攻击值) =>
        取得动态阵营组(左, 敌军援军互相攻击值)
        == 取得动态阵营组(右, 敌军援军互相攻击值);

    public static 战场单位状态 写入五项能力档(战场单位状态 单位, int 值)
    {
        var 临时 = 单位.临时状态.ToList();
        for (var 位置 = 0; 位置 < 5; 位置 += 1)
        {
            写入命名值(临时, $"能力档:{位置}", 值);
        }
        return 单位 with { 临时状态 = 临时 };
    }

    public static 战场单位状态 写入能力档(战场单位状态 单位, int 位置, int 值)
    {
        var 临时 = 单位.临时状态.ToList();
        写入命名值(临时, $"能力档:{位置}", 值);
        return 单位 with { 临时状态 = 临时 };
    }

    public static 战场单位状态 跃迁能力档(战场单位状态 单位, int 位置, bool 上升)
    {
        var 临时 = 单位.临时状态.ToList();
        var 名称 = $"能力档:{位置}";
        var 原值 = unchecked((byte)(临时.FirstOrDefault(项 => 项.名称 == 名称)?.值 ?? 3));
        var 新值 = 上升
            ? 原值 < 3 ? 3 : 6
            : 原值 <= 3 ? 0 : 3;
        写入命名值(临时, 名称, 新值);
        return 单位 with { 临时状态 = 临时 };
    }

    public static 战场单位状态 写入异常位低字节或(战场单位状态 单位, byte 位)
    {
        var 临时 = 单位.临时状态.ToList();
        var 原值 = 临时.FirstOrDefault(项 => 项.名称 == "异常状态位")?.值 ?? 0;
        var 新值 = (原值 & ~0xFF) | (unchecked((byte)原值) | 位);
        写入命名值(临时, "异常状态位", 新值);
        return 单位 with { 临时状态 = 临时 };
    }

    public static 战场单位状态 清空异常位低字节(战场单位状态 单位)
    {
        var 临时 = 单位.临时状态.ToList();
        var 原值 = 临时.FirstOrDefault(项 => 项.名称 == "异常状态位")?.值 ?? 0;
        写入命名值(临时, "异常状态位", 原值 & ~0xFF);
        return 单位 with { 临时状态 = 临时 };
    }

    public static 战场单位状态 清空异常位双字(战场单位状态 单位)
    {
        var 临时 = 单位.临时状态.ToList();
        写入命名值(临时, "异常状态位", 0);
        return 单位 with { 临时状态 = 临时 };
    }

    private static IEnumerable<坐标> 枚举全图坐标(int 地图宽, int 地图高, 坐标? 排除)
    {
        for (var y = 0; y < 地图高; y += 1)
        {
            for (var x = 0; x < 地图宽; x += 1)
            {
                var 坐标 = new 坐标(x, y);
                if (坐标 != 排除)
                {
                    yield return 坐标;
                }
            }
        }
    }

    private static int 按占用表取得位置(
        IReadOnlyList<战场单位状态> 单位,
        IReadOnlyList<byte> 原版地图占用表,
        int 地图宽,
        int 地图高,
        坐标 坐标)
    {
        var 记录号 = 原版战场占用表规则.读取(
            原版地图占用表,
            地图宽,
            地图高,
            坐标);
        if (记录号 == 原版战场占用表规则.空记录)
        {
            return -1;
        }

        var 位置 = -1;
        for (var i = 0; i < 单位.Count; i += 1)
        {
            if (单位[i].记录号 != 记录号)
            {
                continue;
            }
            if (位置 >= 0)
            {
                throw new InvalidDataException($"战场记录号{记录号}重复，无法建立职业绝技目标表。");
            }
            位置 = i;
        }
        if (位置 < 0)
        {
            throw new InvalidDataException($"原版占用表指向不存在的战场记录{记录号}。");
        }
        return 位置;
    }

    private static int 取得动态阵营组(战场单位状态 单位, byte 敌军援军互相攻击值) =>
        战场阵营关系.取得原版动态阵营组(单位.原版阵营分类, 敌军援军互相攻击值);

    private static void 写入命名值(List<命名整数状态> 状态, string 名称, int 值)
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
