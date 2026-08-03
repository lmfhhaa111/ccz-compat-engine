namespace 引擎.表现.MonoGame;

public static class 游戏画面规格
{
    public const int 基准宽 = 640;
    public const int 基准高 = 480;
    public const int R背景上边 = 40;
    public const int R背景高 = 400;
    public const long 每次逻辑更新推进兼容时间格 = 1;
    public static readonly TimeSpan 逻辑更新时间 = TimeSpan.FromMilliseconds(50);
}
