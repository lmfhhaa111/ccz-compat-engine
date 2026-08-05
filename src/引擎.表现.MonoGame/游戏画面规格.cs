namespace 引擎.表现.MonoGame;

public static class 游戏画面规格
{
    public const int 基准宽 = 640;
    public const int 基准高 = 480;
    public const int R背景上边 = 40;
    public const int R背景高 = 400;
    public const long 每次逻辑更新推进兼容时间格 = 1;
    public static readonly TimeSpan 逻辑更新时间 = TimeSpan.FromMilliseconds(50);

    public static long 取得剧情延时推进格(
        bool 自动完整路线,
        bool 玩家主动点击R人物或地点) =>
        自动完整路线 || 玩家主动点击R人物或地点
            ? long.MaxValue
            : 每次逻辑更新推进兼容时间格;

    public static bool 应该启动战后剧情(
        bool 战斗进行中,
        bool 战斗已有结果,
        bool 战场事件扫描中,
        bool 剧本正在执行) =>
        战斗进行中
        && 战斗已有结果
        && !战场事件扫描中
        && !剧本正在执行;
}
