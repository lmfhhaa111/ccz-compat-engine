using 引擎.核心.状态;

namespace 引擎.战斗;

/// <summary>
/// 原版0x00438484使用的三种工作模式。
/// 数值必须保持0、1、2，调用点会直接把整数模式传给原函数。
/// </summary>
public enum 原版四三八四八四移动模式
{
    模式0 = 0,
    模式1 = 1,
    模式2 = 2,
}

/// <summary>
/// 原版距离图搜索需要从战场占用记录中读取的最小信息。
/// </summary>
public sealed record 原版四三八四八四占用者(
    byte 记录号,
    byte 归一化阵营组,
    byte 活动类型);

/// <summary>
/// 原版普通攻击目标平面中的一项。目标不一定站在当前格上；
/// 该格只表示移动到这里以后，普通攻击能够碰到这条记录。
/// </summary>
public sealed record 原版四三八四八四攻击门目标(
    byte 记录号,
    byte 活动类型);

/// <summary>
/// 0x00438484的纯规则结果。距离图按“Y * 宽 + X”排列，未写入的格为0xFF。
/// </summary>
public sealed record 原版四三八四八四移动图结果(
    int 宽,
    int 高,
    IReadOnlyList<byte> 距离图,
    IReadOnlyList<坐标> 全部首次写入顺序,
    IReadOnlyList<坐标> 标志4评分顺序,
    byte 返回值,
    bool 原版距离图已初始化)
{
    public byte 读取距离(坐标 坐标)
    {
        if (坐标.X < 0 || 坐标.X >= 宽 || 坐标.Y < 0 || 坐标.Y >= 高)
        {
            throw new ArgumentOutOfRangeException(nameof(坐标));
        }

        return 距离图[坐标.Y * 宽 + 坐标.X];
    }
}

/// <summary>
/// 逐项翻译原版0x00438484的距离图生成规则。
/// 这份规则故意不接现有移动消费者，先独立固定原版函数的输入、输出和历史行为。
/// </summary>
public static class 原版四三八四八四移动图规则
{
    private static readonly 坐标[] 四方向 =
    [
        new(0, -1),
        new(1, 0),
        new(0, 1),
        new(-1, 0),
    ];

    public static 原版四三八四八四移动图结果 建立(
        第一阶段战场地图 地图,
        坐标 起点,
        byte 移动预算,
        IReadOnlyList<byte> 地形移动消耗,
        原版四三八四八四移动模式 模式,
        bool 行动位80,
        bool 汗血宝马,
        byte 移动者归一化阵营组,
        Func<坐标, 原版四三八四八四占用者?> 读取物理占用者,
        Func<坐标, 原版四三八四八四攻击门目标?> 读取普通攻击目标,
        Func<坐标, bool> 判断B阻挡,
        byte 标志,
        坐标 目标)
    {
        ArgumentNullException.ThrowIfNull(地图);
        ArgumentNullException.ThrowIfNull(地形移动消耗);
        ArgumentNullException.ThrowIfNull(读取物理占用者);
        ArgumentNullException.ThrowIfNull(读取普通攻击目标);
        ArgumentNullException.ThrowIfNull(判断B阻挡);
        校验输入(地图, 起点, 地形移动消耗, 模式);

        var 距离 = new byte[地图.宽 * 地图.高];
        Array.Fill(距离, byte.MaxValue);
        var 写入顺序 = new List<坐标>();
        var 评分顺序 = new List<坐标>();

        // 原版在起点等于目标时直接返回，连共享距离图都不会清空。
        // 纯函数不能暴露上一次调用残留的数据，因此返回全FF，并用此字段明确说明
        // “原版距离图未初始化”，消费者不能把这张确定性占位图误当作原版写入结果。
        if (起点 == 目标)
        {
            return 建立结果(地图, 距离, 写入顺序, 评分顺序, byte.MaxValue, false);
        }

        距离[转索引(地图, 起点)] = 0;
        写入顺序.Add(起点);
        // 0x43853A..0x43859D：flag 4先初始化AI候选全局；普通单位立即
        // 对起点评分，状态位0x80的强制移动则明确跳过起点评分。
        if ((标志 & 4) != 0 && !行动位80)
        {
            评分顺序.Add(起点);
        }

        if (读取地形消耗(地图, 起点, 地形移动消耗) == byte.MaxValue)
        {
            return 建立结果(地图, 距离, 写入顺序, 评分顺序, byte.MaxValue, true);
        }

        var 仍有新写入 = true;
        var 当前代价 = 0;
        while (仍有新写入 && 当前代价 < 移动预算)
        {
            仍有新写入 = false;
            var 下一个已有代价 = byte.MaxValue;
            var 下一个新写入代价 = byte.MaxValue;

            for (var y = 0; y < 地图.高; y += 1)
            {
                for (var x = 0; x < 地图.宽; x += 1)
                {
                    var 当前坐标 = new 坐标(x, y);
                    var 当前距离 = 距离[转索引(地图, 当前坐标)];
                    if (当前距离 != byte.MaxValue
                        && 当前距离 > 当前代价
                        && 当前距离 < 下一个已有代价)
                    {
                        下一个已有代价 = 当前距离;
                    }

                    if (当前距离 != 当前代价
                        || (当前坐标 != 起点
                            && 模式 == 原版四三八四八四移动模式.模式1
                            && 判断B阻挡(当前坐标)))
                    {
                        continue;
                    }

                    foreach (var 偏移 in 四方向)
                    {
                        var 邻格 = new 坐标(x + 偏移.X, y + 偏移.Y);
                        if (!在地图内(地图, 邻格))
                        {
                            continue;
                        }

                        var 邻格索引 = 转索引(地图, 邻格);
                        if (距离[邻格索引] != byte.MaxValue)
                        {
                            continue;
                        }

                        var 地形消耗 = 读取地形消耗(地图, 邻格, 地形移动消耗);
                        if (地形消耗 == byte.MaxValue)
                        {
                            continue;
                        }

                        var 新距离 = 当前距离 + 地形消耗;
                        if (新距离 > 移动预算)
                        {
                            continue;
                        }

                        var 物理占用者 = 读取物理占用者(邻格);
                        if (物理占用者 is not null
                            && 模式 != 原版四三八四八四移动模式.模式2
                            && !汗血宝马
                            && 物理占用者.归一化阵营组 != 移动者归一化阵营组
                            && (模式 == 原版四三八四八四移动模式.模式1 || !行动位80))
                        {
                            continue;
                        }

                        var 新距离字节 = checked((byte)新距离);
                        距离[邻格索引] = 新距离字节;
                        写入顺序.Add(邻格);
                        仍有新写入 = true;

                        // 这里不能改成普通优先队列。模式1/2在B格上的处理会让
                        // “已经写入距离图”和“会进入下一代价桶”成为两件不同的事。
                        if (新距离字节 < 下一个新写入代价)
                        {
                            if (模式 == 原版四三八四八四移动模式.模式0 || 行动位80)
                            {
                                下一个新写入代价 = 新距离字节;
                            }
                            else if (!判断B阻挡(邻格))
                            {
                                下一个新写入代价 = 新距离字节;
                                if (下一个新写入代价 > 下一个已有代价)
                                {
                                    下一个新写入代价 = 下一个已有代价;
                                }
                            }
                        }

                        // 原版先从普通攻击目标平面检查flag 8，再检查flag 2。
                        // 这里不能读取物理占用者：目标本人通常站在攻击范围外，
                        // 当前格只表示“移动到这里后普通攻击能碰到哪条记录”。
                        var 攻击门目标 = (标志 & 8) != 0
                            ? 读取普通攻击目标(邻格)
                            : null;
                        if (攻击门目标 is { 记录号: not byte.MaxValue, 活动类型: 2 })
                        {
                            return 建立结果(
                                地图,
                                距离,
                                写入顺序,
                                评分顺序,
                                攻击门目标.记录号,
                                true);
                        }

                        if ((标志 & 2) != 0 && 邻格 == 目标)
                        {
                            return 建立结果(地图, 距离, 写入顺序, 评分顺序, 1, true);
                        }

                        // flag 4调用0x43A529写AI候选和落点评分。它位于flag 8、
                        // flag 2的提前返回之后，因此不能用全部写入顺序代替。
                        if ((标志 & 4) != 0)
                        {
                            评分顺序.Add(邻格);
                        }
                    }
                }
            }

            if (仍有新写入)
            {
                if (下一个新写入代价 > 下一个已有代价)
                {
                    下一个新写入代价 = 下一个已有代价;
                }
            }
            else if (下一个已有代价 != byte.MaxValue)
            {
                下一个新写入代价 = 下一个已有代价;
                仍有新写入 = true;
            }

            当前代价 = 下一个新写入代价;
        }

        return 建立结果(地图, 距离, 写入顺序, 评分顺序, byte.MaxValue, true);
    }

    private static void 校验输入(
        第一阶段战场地图 地图,
        坐标 起点,
        IReadOnlyList<byte> 地形移动消耗,
        原版四三八四八四移动模式 模式)
    {
        if (地图.宽 <= 0 || 地图.高 <= 0 || 地图.地形号.Count != 地图.宽 * 地图.高)
        {
            throw new InvalidDataException("战场地图尺寸与地形数据不一致。");
        }

        if (!在地图内(地图, 起点))
        {
            throw new ArgumentOutOfRangeException(nameof(起点));
        }

        if (地形移动消耗.Count != 30)
        {
            throw new InvalidDataException("职业地形移动消耗必须有30项。");
        }

        if (模式 is < 原版四三八四八四移动模式.模式0
            or > 原版四三八四八四移动模式.模式2)
        {
            throw new ArgumentOutOfRangeException(nameof(模式));
        }
    }

    private static byte 读取地形消耗(
        第一阶段战场地图 地图,
        坐标 坐标,
        IReadOnlyList<byte> 地形移动消耗)
    {
        var 地形号 = 地图.取得地形(坐标);
        if (地形号 >= 地形移动消耗.Count)
        {
            throw new InvalidDataException($"地图格({坐标.X},{坐标.Y})的地形号{地形号}越界。");
        }

        return 地形移动消耗[地形号];
    }

    private static 原版四三八四八四移动图结果 建立结果(
        第一阶段战场地图 地图,
        byte[] 距离,
        List<坐标> 写入顺序,
        List<坐标> 评分顺序,
        byte 返回值,
        bool 原版距离图已初始化) =>
        new(
            地图.宽,
            地图.高,
            Array.AsReadOnly(距离),
            写入顺序.AsReadOnly(),
            评分顺序.AsReadOnly(),
            返回值,
            原版距离图已初始化);

    private static bool 在地图内(第一阶段战场地图 地图, 坐标 坐标) =>
        坐标.X >= 0 && 坐标.X < 地图.宽 && 坐标.Y >= 0 && 坐标.Y < 地图.高;

    private static int 转索引(第一阶段战场地图 地图, 坐标 坐标) =>
        坐标.Y * 地图.宽 + 坐标.X;
}
