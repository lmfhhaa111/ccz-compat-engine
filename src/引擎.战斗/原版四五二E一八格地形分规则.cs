namespace 引擎.战斗;

/// <summary>
/// 原版0x00452E18返回的格地形附加分，以及它传给0x0043F7C3的低BYTE参数。
/// </summary>
public sealed record 原版四五二E一八格地形分结果(
    byte 附加分,
    byte 据点分,
    byte 移动消耗索引参数,
    byte 地形发挥,
    uint 百分之二十阈值);

/// <summary>
/// 逐项翻译原版0x00452E18。规则只计算附加分，不判断AI方针；
/// 因此方针4跳过动作评分后也必须照常消费本规则的结果。
/// </summary>
public static class 原版四五二E一八格地形分规则
{
    private const uint 决斗模式二判定返回值 = 0x00500AA0u;

    public static 原版四五二E一八格地形分结果 计算(
        byte 地形号,
        uint 当前HP,
        uint 最大HP,
        byte 决斗内部模式,
        Func<byte, byte> 读取地形发挥)
    {
        ArgumentNullException.ThrowIfNull(读取地形发挥);

        var 是据点 = 地形号 is >= 0x12 and <= 0x16;
        var 百分之二十阈值 = 计算百分之二十阈值(最大HP);
        var 据点分 = (byte)0;
        var 移动消耗索引参数 = 地形号;
        if (是据点)
        {
            // 0x43DDB0在决斗内部模式2下返回全局对象地址0x00500AA0；调用者只以
            // 整个DWORD判断真假，却把它的低BYTE 0xA0交给0x43F7C3。
            // 普通模式命中阈值时返回的也不是布尔1，而是阈值本身。
            var 据点判定返回值 = 决斗内部模式 == 2
                ? 决斗模式二判定返回值
                : 当前HP >= 百分之二十阈值
                    ? 百分之二十阈值
                    : 0u;
            据点分 = 据点判定返回值 == 0 ? (byte)8 : (byte)1;
            移动消耗索引参数 = unchecked((byte)据点判定返回值);
        }

        var 地形发挥 = 读取地形发挥(移动消耗索引参数);
        var 附加分 = 据点分;
        if (地形发挥 > 10)
        {
            // 原函数的局部量是DWORD清零，但只有低BYTE会被add修改。
            附加分 = unchecked((byte)(附加分 + (byte)(地形发挥 - 10)));
        }

        return new 原版四五二E一八格地形分结果(
            附加分,
            据点分,
            移动消耗索引参数,
            地形发挥,
            百分之二十阈值);
    }

    public static uint 计算百分之二十阈值(uint 最大HP) =>
        unchecked(最大HP * 20u) / 100u;
}
