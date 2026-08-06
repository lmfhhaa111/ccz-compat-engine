namespace 引擎.表现.MonoGame;

/// <summary>
/// 独立剧情推进器到哪里停。推进过程仍然只走正式剧本、正式点击和正式战斗动作。
/// </summary>
public enum 剧情推进停止点
{
    完整路线,
    进入战斗,
    完成战斗,
    完成战斗演出,
    到达剧本,
}

public sealed record 剧情推进停止条件(
    剧情推进停止点 停止点,
    int 次数 = 1,
    string? 剧本文件 = null)
{
    public void 核对()
    {
        if (停止点 is 剧情推进停止点.进入战斗
                or 剧情推进停止点.完成战斗
                or 剧情推进停止点.完成战斗演出
            && 次数 <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(次数), "战斗次数必须大于0。");
        }

        if (停止点 == 剧情推进停止点.到达剧本
            && string.IsNullOrWhiteSpace(剧本文件))
        {
            throw new ArgumentException("按剧本停止时必须给出R_00、S_00这类剧本文件名。", nameof(剧本文件));
        }
    }

    public string 说明() => 停止点 switch
    {
        剧情推进停止点.完整路线 => "完整路线正式结束",
        剧情推进停止点.进入战斗 => $"进入第{次数}场战斗",
        剧情推进停止点.完成战斗 => $"完成第{次数}场战斗",
        剧情推进停止点.完成战斗演出 => $"完成第{次数}组战斗演出",
        剧情推进停止点.到达剧本 => $"到达{规范剧本文件名(剧本文件!)}",
        _ => throw new InvalidOperationException($"未知剧情推进停止点：{停止点}"),
    };

    public static string 规范剧本文件名(string 文件)
    {
        var 结果 = Path.GetFileName(文件.Trim()).ToUpperInvariant();
        return 结果.EndsWith(".EEX", StringComparison.Ordinal) ? 结果 : $"{结果}.EEX";
    }
}
