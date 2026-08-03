namespace 引擎.剧本;

public static class 剧情文字分页器
{
    public const int 每页最多行数 = 5;

    public static IReadOnlyList<string> 拆分(string 文字)
    {
        var 行 = 文字.Replace("\r", "", StringComparison.Ordinal).Split('\n');
        var 页 = new List<string>();
        var 当前 = new List<string>();
        foreach (var 一行 in 行)
        {
            if (一行.StartsWith('&') && 当前.Count > 0)
            {
                加入当前页(页, 当前);
            }

            当前.Add(一行);
            if (当前.Count == 每页最多行数)
            {
                加入当前页(页, 当前);
            }
        }

        while (当前.Count > 0 && string.IsNullOrEmpty(当前[^1]))
        {
            当前.RemoveAt(当前.Count - 1);
        }

        加入当前页(页, 当前);
        return 页.Count == 0 ? [""] : 页;
    }

    private static void 加入当前页(List<string> 页, List<string> 当前)
    {
        if (当前.Count == 0)
        {
            return;
        }

        页.Add(string.Join('\n', 当前));
        当前.Clear();
    }
}
