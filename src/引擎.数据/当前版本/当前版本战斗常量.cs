namespace 引擎.数据.当前版本;

public sealed record 当前版本战斗常量(
    string 协议,
    IReadOnlyList<int> 剧本方针转运行方针,
    IReadOnlyList<byte> 普通物理兵种相克倍率,
    IReadOnlyList<byte> 目标兵种系招式承伤倍率,
    IReadOnlyList<byte> 五类六段实际天气,
    IReadOnlyList<当前版本招式补充常量> 第一战招式);

public sealed record 当前版本招式补充常量(
    int 招式号,
    int 威力百分比,
    int 进攻能力,
    bool 受雨雪天气增伤);

public static class 当前版本战斗常量表
{
    public const string 协议 = "当前版本战斗常量/1";

    public static 当前版本战斗常量 建立()
    {
        var 普通物理 = Enumerable.Repeat((byte)100, 40 * 40).ToArray();
        byte[] 招式承伤 =
        [
            110, 110, 120, 130, 130, 120, 130, 130, 130, 130,
            130, 130, 130, 140, 110, 120, 120, 150, 100, 130,
            100, 100, 100, 100, 100, 150, 150, 110, 150, 140,
            120, 130, 140, 110, 130, 110, 130, 130, 150, 100,
        ];
        return new 当前版本战斗常量(
            协议,
            [3, 1, 2, 0, 0, 4, 4],
            普通物理,
            招式承伤,
            [
                0, 0, 0, 1, 2, 3,
                0, 0, 0, 0, 1, 2,
                0, 1, 2, 2, 3, 3,
                0, 0, 1, 1, 4, 4,
                0, 1, 4, 4, 4, 4,
            ],
            [
                new 当前版本招式补充常量(3, 60, (int)战斗招式进攻能力.重击一倍半, true),
                new 当前版本招式补充常量(5, 70, (int)战斗招式进攻能力.内功, true),
                new 当前版本招式补充常量(10, 40, (int)战斗招式进攻能力.灵巧一倍半, true),
                new 当前版本招式补充常量(23, 0, (int)战斗招式进攻能力.内功, false),
            ]);
    }
}

public enum 战斗招式进攻能力
{
    内功 = 0,
    灵巧一倍半 = 1,
    重击一倍半 = 2,
}
