namespace 引擎.数据.当前版本;

/// <summary>
/// 把EEX背景命令中的分类内编号，换成MMAP和Pmpalet共同使用的条目号。
/// 规则来自当前Ekd5.exe的0x0040BC37读取链。
/// </summary>
public static class 新金庸R背景编号
{
    public static int 转为画面条目号(int 类别, int 原始编号)
    {
        if (类别 is < 0 or > 3)
        {
            throw new ArgumentOutOfRangeException(nameof(类别), "R背景类别必须在0至3之间。");
        }

        ArgumentOutOfRangeException.ThrowIfNegative(原始编号);
        return 类别 switch
        {
            0 => 原始编号,
            1 => checked(原始编号 + 114),
            2 => checked(原始编号 + 40),
            3 => 原始编号,
            _ => throw new InvalidOperationException(),
        };
    }
}
