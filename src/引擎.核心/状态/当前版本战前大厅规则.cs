namespace 引擎.核心.状态;

public sealed record 战前出战人物项(
    int 人物号,
    bool 已选择,
    bool 强制出战,
    bool 禁止出战);

public sealed record 战前出战快照(
    bool 可以出战,
    int 人数上限,
    int 最低确认人数,
    IReadOnlyList<int> 强制人物号,
    IReadOnlyList<int> 禁止人物号,
    IReadOnlyList<战前出战人物项> 人物,
    string 说明);

public sealed record 战前出战事务结果(
    游戏状态 状态,
    bool 成功,
    string 说明);

/// <summary>
/// 当前版本战前大厅里的出战规则。
/// 剧本只负责写人数上限、强制名单和禁止名单；本类负责给玩家列人、切换和最终核对。
/// </summary>
public static class 当前版本战前大厅规则
{
    public static 战前出战快照 建立出战快照(
        游戏状态 状态,
        IReadOnlyCollection<int>? 玩家选择 = null)
    {
        ArgumentNullException.ThrowIfNull(状态);
        var 临时 = 状态.战场.临时全局值;
        var 启用 = 取命名值(临时, "出场限制:启用", 0) != 0;
        var 加入人物 = 状态.队伍与人物.人物
            .Where(项 => 项.加入状态 == 人物加入状态.已加入)
            .Select(项 => 项.静态人物号)
            .ToArray();
        var 人数上限 = 启用
            ? Math.Clamp(取命名值(临时, "出场限制:人数", 0), 1, Math.Max(1, 加入人物.Length))
            : 0;
        var 强制 = 读取名单(临时, "出场限制:强制:")
            .Where(加入人物.Contains)
            .Distinct()
            .Take(人数上限)
            .ToArray();
        var 禁止 = 读取名单(临时, "出场限制:禁止:")
            .Where(加入人物.Contains)
            .Except(强制)
            .Distinct()
            .ToArray();
        var 允许人物 = 加入人物.Except(禁止).ToArray();
        var 最低人数 = 人数上限 <= 0 ? 0 : Math.Max(1, 人数上限 * 2 / 3);

        var 选择 = 玩家选择 is null
            ? 建立默认选择(状态, 允许人物, 强制, 人数上限, 最低人数)
            : 玩家选择.Where(允许人物.Contains).Distinct().Take(人数上限).ToList();
        foreach (var 人物号 in 强制.Reverse())
        {
            if (!选择.Contains(人物号))
            {
                选择.Insert(0, 人物号);
            }
        }
        if (选择.Count > 人数上限)
        {
            选择 = 选择.Take(人数上限).ToList();
        }

        var 人物 = 加入人物
            .OrderBy(人物号 => Array.IndexOf(强制, 人物号) is var 位置 && 位置 >= 0 ? 位置 : int.MaxValue)
            .ThenBy(人物号 => 人物号)
            .Select(人物号 => new 战前出战人物项(
                人物号,
                选择.Contains(人物号),
                强制.Contains(人物号),
                禁止.Contains(人物号)))
            .ToArray();
        var 可以出战 = 启用
            && 强制.All(选择.Contains)
            && 选择.Count >= 最低人数
            && 选择.Count <= 人数上限;
        var 说明 = !启用
            ? "剧情还没有开放下一场战斗。"
            : 加入人物.Length == 0
                ? "当前没有已经加入的队员。"
                : 强制.Length > 人数上限
                    ? "剧情要求的强制人物超过了出战人数上限。"
                    : 可以出战
                        ? $"已选{选择.Count}人，可以出战。"
                        : $"至少选择{最低人数}人，最多选择{人数上限}人。";
        return new 战前出战快照(
            启用,
            人数上限,
            最低人数,
            强制,
            禁止,
            人物,
            说明);
    }

    public static IReadOnlyList<int> 切换人物(
        战前出战快照 快照,
        int 人物号)
    {
        ArgumentNullException.ThrowIfNull(快照);
        var 人物 = 快照.人物.SingleOrDefault(项 => 项.人物号 == 人物号)
            ?? throw new ArgumentOutOfRangeException(nameof(人物号));
        var 选择 = 快照.人物.Where(项 => 项.已选择).Select(项 => 项.人物号).ToList();
        if (人物.强制出战 || 人物.禁止出战)
        {
            return 选择;
        }
        if (人物.已选择)
        {
            选择.Remove(人物号);
        }
        else if (选择.Count < 快照.人数上限)
        {
            选择.Add(人物号);
        }
        return 选择;
    }

    public static 战前出战事务结果 确认出战(
        游戏状态 状态,
        IReadOnlyCollection<int> 玩家选择)
    {
        var 快照 = 建立出战快照(状态, 玩家选择);
        var 选择 = 快照.人物.Where(项 => 项.已选择).Select(项 => 项.人物号).ToArray();
        if (!快照.可以出战
            || 选择.Length < 快照.最低确认人数
            || 选择.Length > 快照.人数上限
            || 快照.强制人物号.Any(人物号 => !选择.Contains(人物号)))
        {
            return new 战前出战事务结果(状态, false, 快照.说明);
        }

        var 临时 = 状态.战场.临时全局值.ToList();
        写命名值(临时, "出战阵容已确认", 1);
        return new 战前出战事务结果(
            状态 with
            {
                队伍与人物 = 状态.队伍与人物 with { 当前队伍人物号 = 选择 },
                战场 = 状态.战场 with { 临时全局值 = 临时 },
            },
            true,
            $"已经确认{选择.Length}人出战。" );
    }

    private static List<int> 建立默认选择(
        游戏状态 状态,
        IReadOnlyList<int> 允许人物,
        IReadOnlyList<int> 强制,
        int 人数上限,
        int 最低人数)
    {
        var 结果 = new List<int>(强制);
        foreach (var 人物号 in 状态.队伍与人物.当前队伍人物号.Concat(允许人物))
        {
            if (结果.Count >= 人数上限)
            {
                break;
            }
            if (允许人物.Contains(人物号) && !结果.Contains(人物号))
            {
                结果.Add(人物号);
            }
        }
        if (结果.Count < 最低人数)
        {
            foreach (var 人物号 in 允许人物.Where(人物号 => !结果.Contains(人物号)))
            {
                结果.Add(人物号);
                if (结果.Count >= 最低人数)
                {
                    break;
                }
            }
        }
        return 结果;
    }

    private static IEnumerable<int> 读取名单(
        IReadOnlyList<命名整数状态> 值,
        string 前缀) =>
        值.Where(项 => 项.名称.StartsWith(前缀, StringComparison.Ordinal) && 项.值 >= 0)
            .OrderBy(项 => int.TryParse(项.名称.AsSpan(前缀.Length), out var 位置) ? 位置 : int.MaxValue)
            .Select(项 => 项.值);

    private static int 取命名值(
        IReadOnlyList<命名整数状态> 值,
        string 名称,
        int 默认值) =>
        值.LastOrDefault(项 => string.Equals(项.名称, 名称, StringComparison.Ordinal))?.值 ?? 默认值;

    private static void 写命名值(List<命名整数状态> 值, string 名称, int 新值)
    {
        var 位置 = 值.FindIndex(项 => string.Equals(项.名称, 名称, StringComparison.Ordinal));
        if (位置 < 0)
        {
            值.Add(new 命名整数状态(名称, 新值));
        }
        else
        {
            值[位置] = 值[位置] with { 值 = 新值 };
        }
    }
}
