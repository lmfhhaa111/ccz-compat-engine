using 引擎.核心.状态;
using 引擎.核心.模组;

namespace 引擎.战斗;

/// <summary>当前版本原程序的绝技公共门槛、分派和SP扣除规则。</summary>
internal static class 当前版本绝技基础规则
{
    public const string SP费用状态名 = "绝技SP费用";
    public const string 规则模式状态名 = "规则模式切换标志";

    public static byte 读取SP费用(游戏状态 状态, int 默认值) =>
        unchecked((byte)(状态.战场.临时全局值
            .FirstOrDefault(项 => 项.名称 == SP费用状态名)?.值 ?? 默认值));

    public static byte 读取职业绝技成长控制参数(
        只读模组包 模组,
        int 执行绝技号)
    {
        ArgumentNullException.ThrowIfNull(模组);
        if (执行绝技号 is < 1 or > 9)
        {
            throw new ArgumentOutOfRangeException(nameof(执行绝技号));
        }

        const int 预期招式表长度 = 74;
        if (模组.DATA.招式.Count != 预期招式表长度)
        {
            throw new InvalidDataException(
                $"DATA招式表长度应为{预期招式表长度}，实际为{模组.DATA.招式.Count}。");
        }

        var 招式号 = 执行绝技号 == 8 ? 0x25 : 0x43;
        if ((uint)招式号 >= (uint)模组.DATA.招式.Count)
        {
            throw new InvalidDataException(
                $"DATA招式表缺少职业绝技成长控制记录0x{招式号:X2}。");
        }

        var 记录 = 模组.DATA.招式[招式号];
        if (记录.招式号 != 招式号)
        {
            throw new InvalidDataException(
                $"DATA招式表第{招式号}行的招式号应为{招式号}，实际为{记录.招式号}。");
        }

        return unchecked((byte)记录.控制参数);
    }

    public static bool 职业绝技被禁用(游戏状态 状态)
    {
        const int 变量号 = 4087;
        var 值 = 变量号 < 状态.全局剧情.整数变量.Length
            ? 状态.全局剧情.整数变量[变量号]
            : 状态.全局剧情.全局兼容状态
                .LastOrDefault(项 => 项.名称 == $"整数变量:{变量号}")?.值 ?? 0;
        return unchecked((byte)值) != 0;
    }

    public static int? 取得职业绝技原始号(
        int 兵种系,
        IReadOnlyList<byte> 职业绝技号表)
    {
        ArgumentNullException.ThrowIfNull(职业绝技号表);
        if (兵种系 == 当前版本职业系40边界规则.哨兵兵种系)
        {
            var 越界原始号 = 当前版本职业系40边界规则.读取哨兵职业绝技原始号();
            return 越界原始号 == 0 ? null : 越界原始号;
        }
        if ((uint)兵种系 >= (uint)职业绝技号表.Count)
        {
            throw new InvalidDataException($"兵种系{兵种系}超出职业绝技号表。");
        }

        var 原始号 = 职业绝技号表[兵种系];
        return 原始号 == 0 ? null : 原始号;
    }

    public static int? 解析职业绝技执行号(int 原始号, 兼容随机数 随机)
    {
        ArgumentNullException.ThrowIfNull(随机);
        var 原始字节 = unchecked((byte)原始号);
        if (原始字节 == 0)
        {
            return null;
        }

        if (原始字节 <= 9)
        {
            return 原始字节;
        }

        // 0x00411255-0x00411261：非零非法号只消费一次rand(8)，
        // 跳转表索引0..7对应执行号1..8，不会随机到第9项。
        return 随机.小于(8) + 1;
    }

    public static int 扣除SP(int 当前SP, byte 费用) =>
        unchecked((byte)(当前SP - 费用));
}
