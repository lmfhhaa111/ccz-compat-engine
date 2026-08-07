using 引擎.核心.状态;

namespace 引擎.战斗;

/// <summary>原版战场单位+8目标记录及目标离场后的统一清理规则。</summary>
public static class 当前版本AI目标规则
{
    public static 战场单位状态[] 清理离场目标引用(
        IReadOnlyList<战场单位状态> 原单位,
        int 离场记录号,
        IReadOnlyList<int> 剧本方针转运行方针)
    {
        ArgumentNullException.ThrowIfNull(原单位);
        ArgumentNullException.ThrowIfNull(剧本方针转运行方针);

        var 单位 = 原单位.ToArray();
        for (var i = 0; i < 单位.Length; i += 1)
        {
            var 当前 = 单位[i];
            // 原版0x441744固定扫描战场记录0..114，不处理115及以后的槽。
            if (当前.记录号 is < 0 or > 114
                || 当前.AI目标记录号 != 离场记录号
                || 读取运行方针(当前.AI方针, 剧本方针转运行方针) is not (0 or 4))
            {
                continue;
            }

            单位[i] = 当前 with
            {
                // 原版写+8为255，并把运行方针直接改成1。当前状态以null
                // 表示255；脚本方针1在当前映射中也正好得到运行方针1。
                AI目标记录号 = null,
                AI方针 = "原脚本方针1",
            };
        }

        return 单位;
    }

    public static int 读取运行方针(
        string 方针,
        IReadOnlyList<int> 剧本方针转运行方针)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(方针);
        ArgumentNullException.ThrowIfNull(剧本方针转运行方针);
        if (string.Equals(方针, "默认AI", StringComparison.Ordinal))
        {
            return 1;
        }

        const string 前缀 = "原脚本方针";
        if (!方针.StartsWith(前缀, StringComparison.Ordinal)
            || !int.TryParse(方针.AsSpan(前缀.Length), out var 剧本方针)
            || 剧本方针 < 0
            || 剧本方针 >= 剧本方针转运行方针.Count)
        {
            throw new InvalidDataException($"不认识敌方AI方针“{方针}”。");
        }

        return 剧本方针转运行方针[剧本方针];
    }
}
