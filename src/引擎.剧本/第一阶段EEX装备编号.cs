using 引擎.数据.当前版本;

namespace 引擎.剧本;

/// <summary>
/// 把EEX部署命令里的“某类装备第几件”换成游戏实际使用的物品号。
/// 原程序0x00407DEC使用的就是这组分段规则。
/// </summary>
public static class 第一阶段EEX装备编号
{
    public static int 转换(
        IReadOnlyList<DATA基础物品> 物品,
        int 槽位,
        int 剧本编号,
        int 默认物品号)
    {
        if (槽位 is < 0 or > 2)
        {
            throw new ArgumentOutOfRangeException(nameof(槽位));
        }

        if (剧本编号 <= 0)
        {
            return 默认物品号;
        }

        if (剧本编号 == 1)
        {
            return -1;
        }

        var 物品号 = 槽位 switch
        {
            0 => 剧本编号 - 2,
            1 => 剧本编号 - 2 + 57,
            2 => 转换辅助编号(剧本编号),
            _ => throw new ArgumentOutOfRangeException(nameof(槽位)),
        };
        if (物品号 < 0 || 物品号 >= 物品.Count)
        {
            throw new InvalidDataException(
                $"EEX装备槽{槽位}的相对编号{剧本编号}换算成物品{物品号}后越界。");
        }

        var 实际槽位 = 物品类别转槽位(物品[物品号].类型);
        if (实际槽位 != 槽位)
        {
            throw new InvalidDataException(
                $"EEX装备槽{槽位}的相对编号{剧本编号}换算成物品{物品号}，"
                + $"但该物品实际属于槽{实际槽位}。");
        }

        return 物品号;
    }

    private static int 转换辅助编号(int 剧本编号)
    {
        var 物品号 = 剧本编号 - 2 + 84;
        return 物品号 > 86 ? 物品号 + 43 : 物品号;
    }

    private static int 物品类别转槽位(byte 类别) =>
        类别 switch
        {
            < 20 => 0,
            < 26 => 1,
            < 71 => 2,
            < 89 => 3,
            _ => 2,
        };
}
