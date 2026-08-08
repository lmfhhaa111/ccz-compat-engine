using 引擎.核心.状态;

namespace 引擎.战斗;

/// <summary>
/// 原版敌方AI开始选择行动时使用的两张BYTE平面。
/// 输入数组会在构造时复制，外部后续修改不会污染本次评分现场。
/// </summary>
public sealed class 原版敌方评分现场
{
    public 原版敌方评分现场(
        int 宽,
        int 高,
        IReadOnlyList<byte> 普通攻击门平面,
        IReadOnlyList<byte> 累计评分平面,
        坐标? 禁止落点)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(宽);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(高);

        ArgumentNullException.ThrowIfNull(普通攻击门平面);
        ArgumentNullException.ThrowIfNull(累计评分平面);

        var 面积 = (long)宽 * 高;
        if (面积 > int.MaxValue)
        {
            throw new ArgumentOutOfRangeException(nameof(高), "评分平面面积不能超过Int32上限。");
        }

        var 期望长度 = (int)面积;
        核对长度(普通攻击门平面, 期望长度, nameof(普通攻击门平面));
        核对长度(累计评分平面, 期望长度, nameof(累计评分平面));

        this.宽 = 宽;
        this.高 = 高;
        this.普通攻击门平面 = Array.AsReadOnly(普通攻击门平面.ToArray());
        this.累计评分平面 = Array.AsReadOnly(累计评分平面.ToArray());
        this.禁止落点 = 禁止落点;
    }

    public int 宽 { get; }

    public int 高 { get; }

    public IReadOnlyList<byte> 普通攻击门平面 { get; }

    public IReadOnlyList<byte> 累计评分平面 { get; }

    public 坐标? 禁止落点 { get; }

    private static void 核对长度(
        IReadOnlyCollection<byte> 平面,
        int 期望长度,
        string 参数名)
    {
        if (平面.Count != 期望长度)
        {
            throw new ArgumentException(
                $"BYTE平面长度必须等于宽乘高（{期望长度}），实际为{平面.Count}。",
                参数名);
        }
    }
}

/// <summary>
/// 同一名AI单位从0x0043A28A初始化到行动完成之间共用的可变工作区。
/// 0x00438484每次只清移动距离图，不会清这两张平面。
/// </summary>
internal sealed class 原版敌方评分工作区
{
    private readonly byte[] 普通攻击目标平面;
    private readonly byte[] 累计评分平面;

    public 原版敌方评分工作区(
        int 宽,
        int 高,
        byte[] 普通攻击目标平面,
        byte[] 累计评分平面,
        坐标? 禁止落点)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(宽);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(高);
        ArgumentNullException.ThrowIfNull(普通攻击目标平面);
        ArgumentNullException.ThrowIfNull(累计评分平面);
        var 面积 = checked(宽 * 高);
        if (普通攻击目标平面.Length != 面积
            || 累计评分平面.Length != 面积)
        {
            throw new ArgumentException("评分工作区平面长度必须等于宽乘高。");
        }

        this.宽 = 宽;
        this.高 = 高;
        this.普通攻击目标平面 = 普通攻击目标平面.ToArray();
        this.累计评分平面 = 累计评分平面.ToArray();
        this.禁止落点 = 禁止落点;
    }

    public 原版敌方评分工作区(原版敌方评分现场 现场)
        : this(
            (现场 ?? throw new ArgumentNullException(nameof(现场))).宽,
            现场.高,
            现场.普通攻击门平面.ToArray(),
            现场.累计评分平面.ToArray(),
            现场.禁止落点)
    {
    }

    public int 宽 { get; }

    public int 高 { get; }

    public 坐标? 禁止落点 { get; private set; }

    public byte 读取普通攻击目标(坐标 坐标) =>
        普通攻击目标平面[取索引(坐标)];

    public void 写入普通攻击目标(坐标 坐标, byte 记录号) =>
        普通攻击目标平面[取索引(坐标)] = 记录号;

    public byte 读取累计分(坐标 坐标) =>
        累计评分平面[取索引(坐标)];

    public void 写入累计分(坐标 坐标, byte 分数) =>
        累计评分平面[取索引(坐标)] = 分数;

    public void 更新禁止落点(坐标? 坐标) =>
        禁止落点 = 坐标;

    /// <summary>
    /// 0x00438179只向当前仍为0的格子写导航分；先前的50分或首轮评分会阻止覆盖。
    /// </summary>
    public void 向零分格写入导航(Func<坐标, byte> 读取导航分)
    {
        ArgumentNullException.ThrowIfNull(读取导航分);
        for (var y = 0; y < 高; y += 1)
        {
            for (var x = 0; x < 宽; x += 1)
            {
                var 索引 = y * 宽 + x;
                if (累计评分平面[索引] == 0)
                {
                    累计评分平面[索引] = 读取导航分(new 坐标(x, y));
                }
            }
        }
    }

    public 原版敌方评分现场 快照() =>
        new(宽, 高, 普通攻击目标平面, 累计评分平面, 禁止落点);

    private int 取索引(坐标 坐标)
    {
        if (坐标.X < 0 || 坐标.X >= 宽 || 坐标.Y < 0 || 坐标.Y >= 高)
        {
            throw new ArgumentOutOfRangeException(nameof(坐标), $"坐标{坐标}超出评分平面。");
        }

        return 坐标.Y * 宽 + 坐标.X;
    }
}

/// <summary>
/// 原版0x0043A74E至0x0043A76D的最佳落点写回条件。
/// 比较双方都是无符号BYTE；同分时只有原始AI分类0和4覆盖旧结果。
/// </summary>
public static class 原版最佳写回规则
{
    public static bool 应写回(
        byte 当前最佳分,
        byte 候选分,
        byte 原始AI分类) =>
        候选分 > 当前最佳分
        || 候选分 == 当前最佳分 && 原始AI分类 is 0 or 4;
}
