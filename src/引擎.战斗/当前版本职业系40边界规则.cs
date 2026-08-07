namespace 引擎.战斗;

/// <summary>
/// 当前可执行程序把详细职业80至255折叠成兵种系40，但多数静态表只有40项。
/// 这里集中保存原程序在这个哨兵值上的真实读取边界，避免各调用者自行猜测。
/// </summary>
internal static class 当前版本职业系40边界规则
{
    public const int 哨兵兵种系 = 40;

    // 0x004D1A80的1600字节相克矩阵之后紧邻0x004D20C0静态表。
    // 原程序未检查相克矩阵索引，因此攻击系40时会继续读取这40字节；
    // 攻守双方都是40时再读到0x004D20E8的第一个字节1。
    private static ReadOnlySpan<byte> 普通物理相克越界尾部 =>
    [
        2, 2, 2, 2, 2, 2, 2, 2, 2, 2,
        2, 2, 2, 2, 2, 2, 2, 0, 2, 2,
        2, 2, 2, 2, 2, 2, 2, 2, 3, 2,
        2, 2, 2, 2, 2, 2, 2, 2, 2, 2,
        1,
    ];

    public static byte 读取普通物理相克倍率(
        IReadOnlyList<byte> 四十乘四十矩阵,
        int 攻击系,
        int 防守系)
    {
        ArgumentNullException.ThrowIfNull(四十乘四十矩阵);
        if (四十乘四十矩阵.Count != 40 * 40)
        {
            throw new InvalidDataException("普通物理兵种相克矩阵必须正好是40×40字节。");
        }
        if ((uint)攻击系 > 哨兵兵种系 || (uint)防守系 > 哨兵兵种系)
        {
            throw new InvalidDataException($"兵种相克索引超出原版BYTE职业归并边界：{攻击系} -> {防守系}。");
        }

        var 原版线性索引 = 攻击系 * 40 + 防守系;
        return 原版线性索引 < 四十乘四十矩阵.Count
            ? 四十乘四十矩阵[原版线性索引]
            : 普通物理相克越界尾部[原版线性索引 - 四十乘四十矩阵.Count];
    }

    public static int 应用招式兵种承伤倍率(
        int 当前伤害,
        IReadOnlyList<byte> 四十项承伤倍率,
        int 目标系)
    {
        ArgumentNullException.ThrowIfNull(四十项承伤倍率);
        if (四十项承伤倍率.Count != 40)
        {
            throw new InvalidDataException("招式兵种承伤倍率表必须正好是40字节。");
        }
        if ((uint)目标系 > 哨兵兵种系)
        {
            throw new InvalidDataException($"招式兵种承伤索引超出原版职业归并边界：{目标系}。");
        }

        // 0x43C150..0x43C179：系40跳过查表和乘除，保留当前伤害。
        return 目标系 == 哨兵兵种系
            ? 当前伤害
            : 当前伤害 * 四十项承伤倍率[目标系] / 100;
    }

    /// <summary>0x43F7C3的AL返回值；哨兵兵种系提前返回0xFF移动消耗。</summary>
    public static byte 读取哨兵移动消耗() => byte.MaxValue;

    public static IReadOnlyList<byte> 建立哨兵地形移动消耗() =>
        Enumerable.Repeat(读取哨兵移动消耗(), 30).ToArray();

    /// <summary>0x43F7C3的EDX返回值；规则模式标志为0时哨兵兵种系地形发挥为0。</summary>
    public static int 读取哨兵地形发挥() => 0;

    /// <summary>0x411221越过40项职业绝技表后读到下一函数首字节0x55。</summary>
    public static byte 读取哨兵职业绝技原始号() => 0x55;

    /// <summary>0x44DC5B越过40项模式2分组表后读到下一函数首字节0x55。</summary>
    public static byte 读取哨兵AI模式2分组() => 0x55;

    /// <summary>0x43FFB9对大于39的系号原样返回，故系40的攻击类型结果是40。</summary>
    public static byte 读取哨兵AI攻击类型() => 40;

    /// <summary>0x43FF9A对大于39的系号明确返回0。</summary>
    public static byte 读取哨兵AI远程标志() => 0;

    /// <summary>
    /// 0x43FF6E对大于39的系号明确返回0；该函数返回的是“表值是否为0”，
    /// 因此上层的移动速度为零优先条件必须为false。
    /// </summary>
    public static bool 哨兵AI移动显示速度为零() => false;
}
