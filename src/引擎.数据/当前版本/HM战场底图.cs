namespace 引擎.数据.当前版本;

public sealed record HM战场底图(
    int 地图号,
    int 格宽,
    int 格高,
    int 图块边长,
    string 文件SHA256,
    byte[] 图块像素,
    byte[] 原始尾部)
{
    public int 图块数 => 格宽 * 格高;

    public ReadOnlyMemory<byte> 取得图块(int 横坐标, int 纵坐标)
    {
        if (横坐标 < 0 || 横坐标 >= 格宽)
        {
            throw new ArgumentOutOfRangeException(nameof(横坐标));
        }

        if (纵坐标 < 0 || 纵坐标 >= 格高)
        {
            throw new ArgumentOutOfRangeException(nameof(纵坐标));
        }

        var 每块字节数 = 图块边长 * 图块边长;
        var 图块号 = 纵坐标 * 格宽 + 横坐标;
        return 图块像素.AsMemory(图块号 * 每块字节数, 每块字节数);
    }
}
