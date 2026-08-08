using 引擎.核心.状态;

namespace 引擎.战斗;

/// <summary>
/// 原版0x00437E23失败后要求0x00438179写入的导航核。
/// </summary>
public enum 原版四三七E二三导航核
{
    十 = 10,
    二十 = 20,
}

/// <summary>
/// 0x00437E23的纯规则结果。
/// </summary>
public sealed record 原版四三七E二三路径结果(
    bool 成功,
    IReadOnlyList<坐标> 正向坐标路径,
    IReadOnlyList<byte> 正向方向,
    IReadOnlyList<byte?> 原始方向缓冲,
    byte 原版报告步数字节,
    int 实际步数,
    IReadOnlyList<坐标> 删除过的距离格,
    坐标? 卡点,
    原版四三七E二三导航核? 应写导航核,
    坐标? 导航核中心,
    int 尝试次数,
    IReadOnlyList<byte> 重试后距离图);

/// <summary>
/// 逐项翻译原版0x00437E23：从0x00438484距离图反向恢复实际路线。
/// 0x00459487剧本强制移动已经消费这份规则；失败时必须先检查“成功”，
/// 不能把原版污染缓冲当路线。
/// </summary>
public static class 原版四三七E二三路径恢复规则
{
    private static readonly 坐标[] 四方向 =
    [
        new(0, -1),
        new(1, 0),
        new(0, 1),
        new(-1, 0),
    ];

    public static 原版四三七E二三路径结果 恢复(
        原版四三八四八四移动图结果 移动图,
        坐标 起点,
        坐标 终点,
        byte 移动预算,
        bool 行动位80,
        Func<坐标, bool> 判断四三七D五九阻挡,
        Func<坐标, byte> 读取地形费,
        Func<坐标, byte> 读取占用记录号,
        byte AI方针,
        bool 允许重试)
    {
        ArgumentNullException.ThrowIfNull(移动图);
        ArgumentNullException.ThrowIfNull(判断四三七D五九阻挡);
        ArgumentNullException.ThrowIfNull(读取地形费);
        ArgumentNullException.ThrowIfNull(读取占用记录号);
        校验输入(移动图, 起点, 终点);

        var 工作距离图 = 移动图.距离图.ToArray();
        var 原版共享方向缓冲 = new List<byte?>();
        var 删除过的距离格 = new List<坐标>();
        var 剩余重试删除次数 = 4;
        var 尝试次数 = 0;
        var 最终成功 = false;
        var 最终卡点 = (坐标?)null;
        var 应写导航核 = (原版四三七E二三导航核?)null;
        var 导航核中心 = (坐标?)null;
        var 最终反向方向 = new List<byte>();
        var 最终循环次数 = 0;

        while (true)
        {
            尝试次数 += 1;
            var 当前 = 终点;
            var 路线仍成立 = true;
            var 剩余预算 = 移动预算;
            var 本次反向方向 = new List<byte>();
            var 本次循环次数 = 0;
            var 起始方向 = 剩余重试删除次数 == 4 ? 0 : 剩余重试删除次数;

            while (当前 != 起点 && 路线仍成立)
            {
                var 当前距离 = 读取距离(移动图, 工作距离图, 当前);
                var 选中方向 = byte.MaxValue;
                var 选中地形费 = (byte)0;
                for (var 方向 = 起始方向; 方向 < 4; 方向 += 1)
                {
                    var 邻格 = 偏移坐标(当前, 四方向[方向]);
                    if (!在地图内(移动图, 邻格))
                    {
                        continue;
                    }

                    if (判断四三七D五九阻挡(邻格)
                        && 邻格 != 起点
                        && !行动位80)
                    {
                        continue;
                    }

                    var 邻格距离 = 读取距离(移动图, 工作距离图, 邻格);
                    if (当前距离 <= 邻格距离)
                    {
                        continue;
                    }

                    var 地形费 = 读取地形费(邻格);
                    if (剩余预算 < 地形费)
                    {
                        continue;
                    }

                    // 原版不是“找到第一个下降格就停”，而是继续寻找更低距离；
                    // 距离相同不会覆盖，所以平局保留上、右、下、左中的先到者。
                    当前距离 = 邻格距离;
                    选中方向 = checked((byte)方向);
                    选中地形费 = 地形费;
                }

                if (选中方向 == byte.MaxValue)
                {
                    路线仍成立 = false;
                }
                else
                {
                    当前 = 偏移坐标(当前, 四方向[选中方向]);
                    剩余预算 = unchecked((byte)(剩余预算 - 选中地形费));
                    写方向字节(原版共享方向缓冲, 本次循环次数, 选中方向);
                    本次反向方向.Add(选中方向);
                }

                // 原版失败的这一轮也会把计数加一，这是污染边界的来源。
                本次循环次数 += 1;
            }

            最终成功 = 路线仍成立;
            最终卡点 = 路线仍成立 ? null : 当前;
            最终反向方向 = 本次反向方向;
            最终循环次数 = 本次循环次数;
            if (路线仍成立 || !允许重试)
            {
                break;
            }

            if (读取占用记录号(当前) == byte.MaxValue
                && !存在可负担的下降邻格(
                    移动图,
                    工作距离图,
                    当前,
                    剩余预算,
                    读取地形费))
            {
                应写导航核 = 原版四三七E二三导航核.十;
                导航核中心 = 当前;
                break;
            }

            if ((AI方针 != 0 && AI方针 != 4) || 剩余重试删除次数 == 0)
            {
                应写导航核 = 原版四三七E二三导航核.二十;
                导航核中心 = 当前;
                break;
            }

            工作距离图[转索引(移动图, 当前)] = byte.MaxValue;
            删除过的距离格.Add(当前);
            剩余重试删除次数 -= 1;
        }

        var 原版报告步数字节 = unchecked((byte)最终循环次数);
        IReadOnlyList<byte?> 原始方向缓冲;
        if (最终循环次数 == 0)
        {
            // 起点等于终点时，原版明确把缓冲第0字节写成FF。
            写方向字节(原版共享方向缓冲, 0, byte.MaxValue);
            原始方向缓冲 = Array.AsReadOnly(new byte?[] { byte.MaxValue });
        }
        else
        {
            // 失败轮没有写最后一个方向字节。若本次调用的更早重试也没写过它，
            // null表示原版会读取调用前共享内存残值，不能伪装成确定方向。
            确保方向缓冲长度(原版共享方向缓冲, 最终循环次数);
            原版原地反转并取反方向(原版共享方向缓冲, 最终循环次数);
            原始方向缓冲 = 原版共享方向缓冲
                .Take(最终循环次数)
                .ToArray();
        }

        IReadOnlyList<byte> 正向方向;
        IReadOnlyList<坐标> 正向坐标路径;
        if (最终成功)
        {
            var 方向 = 最终反向方向
                .AsEnumerable()
                .Reverse()
                .Select(取反方向)
                .ToArray();
            var 坐标路径 = new List<坐标> { 起点 };
            var 当前 = 起点;
            foreach (var 项 in 方向)
            {
                当前 = 偏移坐标(当前, 四方向[项]);
                坐标路径.Add(当前);
            }

            if (当前 != 终点)
            {
                throw new InvalidDataException("0x437E23正向路线没有回到终点。");
            }

            正向方向 = Array.AsReadOnly(方向);
            正向坐标路径 = 坐标路径.AsReadOnly();
        }
        else
        {
            // 失败时，已走的反向片段只连接“卡点到终点”，并不从正式起点出发。
            // 对正式消费者返回空正向路线，防止把原版污染缓冲误当成成功移动。
            正向方向 = Array.Empty<byte>();
            正向坐标路径 = Array.Empty<坐标>();
        }

        return new 原版四三七E二三路径结果(
            最终成功,
            正向坐标路径,
            正向方向,
            原始方向缓冲,
            原版报告步数字节,
            最终反向方向.Count,
            删除过的距离格.AsReadOnly(),
            最终卡点,
            应写导航核,
            导航核中心,
            尝试次数,
            Array.AsReadOnly(工作距离图));
    }

    private static bool 存在可负担的下降邻格(
        原版四三八四八四移动图结果 移动图,
        IReadOnlyList<byte> 距离图,
        坐标 当前,
        byte 剩余预算,
        Func<坐标, byte> 读取地形费)
    {
        // 0x00440027先用CL是否为0短路，然后以有符号BYTE比较剩余预算和地形费。
        if (剩余预算 == 0)
        {
            return false;
        }

        var 当前距离 = 读取距离(移动图, 距离图, 当前);
        foreach (var 偏移 in 四方向)
        {
            var 邻格 = 偏移坐标(当前, 偏移);
            if (!在地图内(移动图, 邻格)
                || 当前距离 <= 读取距离(移动图, 距离图, 邻格))
            {
                continue;
            }

            if ((sbyte)剩余预算 >= (sbyte)读取地形费(邻格))
            {
                return true;
            }
        }

        return false;
    }

    private static void 原版原地反转并取反方向(List<byte?> 缓冲, int 长度)
    {
        var 左 = 0;
        var 右 = 长度 - 1;
        while (右 >= 0 && 左 <= 右)
        {
            var 左原值 = 缓冲[左];
            缓冲[左] = 取反方向(缓冲[右]);
            缓冲[右] = 取反方向(左原值);
            左 += 1;
            右 -= 1;
        }
    }

    private static byte 取反方向(byte 方向) =>
        unchecked((byte)((方向 + 2) % 4));

    private static byte? 取反方向(byte? 方向) =>
        方向.HasValue ? 取反方向(方向.Value) : null;

    private static void 写方向字节(List<byte?> 缓冲, int 索引, byte 值)
    {
        确保方向缓冲长度(缓冲, 索引 + 1);
        缓冲[索引] = 值;
    }

    private static void 确保方向缓冲长度(List<byte?> 缓冲, int 长度)
    {
        while (缓冲.Count < 长度)
        {
            缓冲.Add(null);
        }
    }

    private static byte 读取距离(
        原版四三八四八四移动图结果 移动图,
        IReadOnlyList<byte> 距离图,
        坐标 坐标) =>
        距离图[转索引(移动图, 坐标)];

    private static void 校验输入(
        原版四三八四八四移动图结果 移动图,
        坐标 起点,
        坐标 终点)
    {
        if (!移动图.原版距离图已初始化)
        {
            throw new InvalidDataException("不能用原版未初始化的0x438484距离图恢复路线。");
        }

        if (移动图.宽 <= 0
            || 移动图.高 <= 0
            || 移动图.距离图.Count != 移动图.宽 * 移动图.高)
        {
            throw new InvalidDataException("0x438484距离图尺寸不一致。");
        }

        if (!在地图内(移动图, 起点))
        {
            throw new ArgumentOutOfRangeException(nameof(起点));
        }

        if (!在地图内(移动图, 终点))
        {
            throw new ArgumentOutOfRangeException(nameof(终点));
        }
    }

    private static bool 在地图内(原版四三八四八四移动图结果 移动图, 坐标 坐标) =>
        坐标.X >= 0 && 坐标.X < 移动图.宽 && 坐标.Y >= 0 && 坐标.Y < 移动图.高;

    private static int 转索引(原版四三八四八四移动图结果 移动图, 坐标 坐标) =>
        坐标.Y * 移动图.宽 + 坐标.X;

    private static 坐标 偏移坐标(坐标 原坐标, 坐标 偏移) =>
        new(原坐标.X + 偏移.X, 原坐标.Y + 偏移.Y);
}
