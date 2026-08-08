using 引擎.核心.状态;

namespace 引擎.表现.MonoGame;

/// <summary>
/// 原版0x44201B把一个48像素战场格分成1、2、4或8次刷新。
/// 本规则只决定怎样显示已经算好的路径，不参与寻路、伤害、随机数或落点结算。
/// </summary>
public static class 战场移动表现规则
{
    public const int 原版战场格像素 = 48;

    public static int 取得每次前进像素(bool 移动显示速度表为零, int 原版速度档)
    {
        if (原版速度档 is < 0 or > 2)
        {
            throw new ArgumentOutOfRangeException(
                nameof(原版速度档),
                原版速度档,
                "原版战场移动速度档只能是0、1或2。");
        }

        // 0x44201B局部表：普通职业[48,12,6]，0x4D20E8表值为0的职业[48,24,12]。
        return 移动显示速度表为零
            ? new[] { 48, 24, 12 }[原版速度档]
            : new[] { 48, 12, 6 }[原版速度档];
    }

    public static (int 路径位置, int 子格像素, bool 已完成) 推进一格时间(
        IReadOnlyList<坐标> 路径,
        int 路径位置,
        int 子格像素,
        int 每次前进像素)
    {
        ArgumentNullException.ThrowIfNull(路径);
        if (路径.Count < 2 || 路径位置 >= 路径.Count - 1)
        {
            return (Math.Max(0, 路径.Count - 1), 0, true);
        }
        if (路径位置 < 0 || 子格像素 is < 0 or >= 原版战场格像素)
        {
            throw new ArgumentOutOfRangeException(nameof(路径位置), "移动表现进度已经损坏。");
        }
        if (每次前进像素 <= 0 || 原版战场格像素 % 每次前进像素 != 0)
        {
            throw new ArgumentOutOfRangeException(
                nameof(每次前进像素),
                "每次前进像素必须能整除48。");
        }

        子格像素 += 每次前进像素;
        while (子格像素 >= 原版战场格像素 && 路径位置 < 路径.Count - 1)
        {
            子格像素 -= 原版战场格像素;
            路径位置 += 1;
        }

        var 已完成 = 路径位置 >= 路径.Count - 1;
        return (路径位置, 已完成 ? 0 : 子格像素, 已完成);
    }

    public static int 取得朝向(坐标 起点, 坐标 终点) =>
        (终点.X - 起点.X, 终点.Y - 起点.Y) switch
        {
            (0, -1) => 0,
            (1, 0) => 1,
            (0, 1) => 2,
            (-1, 0) => 3,
            _ => throw new InvalidDataException(
                $"战场移动路径含有非相邻格：({起点.X},{起点.Y})->({终点.X},{终点.Y})。"),
        };

    public static (int 帧号, bool 水平翻转) 取得人物帧(int 朝向, int 子格像素)
    {
        var 动画步 = Math.Clamp((Math.Max(1, 子格像素) - 1) / 24, 0, 1);
        var 归一朝向 = ((朝向 % 4) + 4) % 4;
        return 归一朝向 switch
        {
            0 => (2 + 动画步, false),
            2 => (动画步, false),
            1 => (4 + 动画步, false),
            _ => (4 + 动画步, true),
        };
    }
}
