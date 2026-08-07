namespace 引擎.核心.状态;

/// <summary>
/// 原版按静态人物号保存的共享SP表。战场单位的SP只是显示投影，
/// 规则读写必须经过这里，并同步所有同人物战场记录。
/// </summary>
public static class 人物共享SP规则
{
    public static int 读取(队伍与人物状态 队伍与人物, int 静态人物号) =>
        取得人物(队伍与人物, 静态人物号).SP;

    public static int 读取(游戏状态 状态, 战场单位状态 单位) =>
        读取(状态.队伍与人物, 单位.静态人物号);

    public static 战场单位状态[] 投影到战场(
        队伍与人物状态 队伍与人物,
        IReadOnlyList<战场单位状态> 原单位) =>
        原单位.Select(单位 =>
        {
            var sp = 读取(队伍与人物, 单位.静态人物号);
            return 单位.SP == sp ? 单位 : 单位 with { SP = sp };
        }).ToArray();

    public static (队伍与人物状态 队伍与人物, 战场单位状态[] 单位) 写入(
        队伍与人物状态 队伍与人物,
        IReadOnlyList<战场单位状态> 原单位,
        int 静态人物号,
        int 新SP)
    {
        var 人物 = 队伍与人物.人物.ToArray();
        var 位置 = Array.FindIndex(人物, 项 => 项.静态人物号 == 静态人物号);
        if (位置 < 0)
        {
            throw new InvalidDataException($"静态人物号{静态人物号}不在人物运行状态中。");
        }

        var sp = unchecked((byte)新SP);
        人物[位置] = 人物[位置] with { SP = sp };
        var 单位 = 原单位
            .Select(项 => 项.静态人物号 == 静态人物号 ? 项 with { SP = sp } : 项)
            .ToArray();
        return (队伍与人物 with { 人物 = 人物 }, 单位);
    }

    public static void 写入(
        ref 人物运行状态[] 人物,
        战场单位状态[] 单位,
        int 静态人物号,
        int 新SP)
    {
        var 位置 = Array.FindIndex(人物, 项 => 项.静态人物号 == 静态人物号);
        if (位置 < 0)
        {
            throw new InvalidDataException($"静态人物号{静态人物号}不在人物运行状态中。");
        }

        var sp = unchecked((byte)新SP);
        人物[位置] = 人物[位置] with { SP = sp };
        for (var i = 0; i < 单位.Length; i += 1)
        {
            if (单位[i].静态人物号 == 静态人物号)
            {
                单位[i] = 单位[i] with { SP = sp };
            }
        }
    }

    public static 游戏状态 投影到战场(游戏状态 状态) =>
        状态 with
        {
            战场 = 状态.战场 with
            {
                单位 = 投影到战场(状态.队伍与人物, 状态.战场.单位),
            },
        };

    private static 人物运行状态 取得人物(队伍与人物状态 队伍与人物, int 静态人物号) =>
        队伍与人物.人物.FirstOrDefault(项 => 项.静态人物号 == 静态人物号)
        ?? throw new InvalidDataException($"静态人物号{静态人物号}不在人物运行状态中。");
}
