using 引擎.核心.状态;

namespace 引擎.剧本;

public sealed record 战场人数条件结果(
    byte 数量,
    bool 条件成立);

/// <summary>
/// EEX 0x41对应0x0041149D/0x0044C8E6的战场记录计数规则。
/// 这里保留原版WORD、DWORD和BYTE宽度，不使用界面层的“是否可见”判断。
/// </summary>
public static class 原版EEX战场人数规则
{
    public static 战场人数条件结果 判断(
        IReadOnlyList<战场单位状态> 单位,
        int 阵营原值,
        int 阈值原值,
        int 比较模式原值,
        int 范围模式原值,
        int 起点X原值,
        int 起点Y原值,
        int 终点X原值,
        int 终点Y原值)
    {
        ArgumentNullException.ThrowIfNull(单位);

        var 阵营WORD = unchecked((ushort)阵营原值);
        var 阵营 = 阵营WORD == ushort.MaxValue ? (byte)6 : unchecked((byte)阵营WORD);
        var 阈值 = unchecked((uint)阈值原值);
        var 比较模式 = unchecked((ushort)比较模式原值);
        var 范围WORD = unchecked((ushort)范围模式原值);
        var 范围模式 = 范围WORD == ushort.MaxValue ? (byte)0 : unchecked((byte)范围WORD);
        var 起点X = unchecked((byte)起点X原值);
        var 起点Y = unchecked((byte)起点Y原值);
        var 终点X = unchecked((byte)终点X原值);
        var 终点Y = unchecked((byte)终点Y原值);

        byte 数量 = 0;
        foreach (var 当前 in 单位
                     .Where(项 => 项.记录号 is >= 0 and < 115)
                     .OrderBy(项 => 项.记录号))
        {
            if (当前.原版活动类型 != 2)
            {
                continue;
            }

            if (范围模式 == 1
                && !(当前.坐标.X >= 起点X && 当前.坐标.X <= 终点X
                    && 当前.坐标.Y >= 起点Y && 当前.坐标.Y <= 终点Y))
            {
                continue;
            }

            var 归一分类 = 当前.原版阵营分类 <= 5 ? 当前.原版阵营分类 : (byte)0;
            var 匹配 = 阵营 switch
            {
                <= 3 => 归一分类 == 阵营,
                4 => 归一分类 is 0 or 1,
                5 => 归一分类 is 2 or 3,
                6 => true,
                _ => false,
            };
            if (匹配)
            {
                数量 = unchecked((byte)(数量 + 1));
            }
        }

        var 条件成立 = 比较模式 switch
        {
            0 => (uint)数量 >= 阈值,
            1 => (uint)数量 < 阈值,
            _ => (uint)数量 == 阈值,
        };
        return new 战场人数条件结果(数量, 条件成立);
    }
}
