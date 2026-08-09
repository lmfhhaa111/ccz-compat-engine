namespace 引擎.数据.当前版本;

public sealed record DATA字段表(
    IReadOnlyList<DATA人物> 人物,
    IReadOnlyList<DATA基础物品> 基础物品,
    IReadOnlyList<DATA商店> 商店,
    IReadOnlyList<DATA职业详细> 职业详细,
    IReadOnlyList<DATA职业地形> 职业地形,
    IReadOnlyList<DATA招式> 招式,
    IReadOnlyList<新金庸DATA分区> 原始保留分区);

public sealed record DATA人物(
    int 人物号,
    string 姓名,
    ushort 头像号,
    byte 撤退台词号,
    byte 暴击台词号,
    byte Army原值,
    byte 武力,
    byte 统帅,
    byte 智力,
    byte 敏捷,
    byte 士气,
    ushort 初始HP,
    byte 初始MP,
    byte 职业号,
    byte 初始级别,
    byte 初始经验,
    byte 初始武器号,
    byte 初始防具号,
    byte 初始辅助物品号,
    byte[] 原始记录);

public sealed record DATA基础物品(
    int 物品号,
    string 名称,
    byte 类型,
    byte 类型参数,
    byte 价格除以一百,
    byte 图标号,
    byte 初始能力,
    byte 特效效果值,
    byte 升级成长,
    byte 宝物图鉴标记,
    byte[] 原始记录);

public sealed record DATA商店(
    int 商店号,
    ushort 开关仓库人物号,
    ushort 买卖物品人物号,
    byte[] 可售装备物品号,
    byte[] 可售消耗物品号,
    bool 当前程序启动时装入,
    byte[] 原始记录);

public sealed record DATA职业详细(
    int 职业号,
    byte 移动力,
    byte 攻击范围模板号,
    byte[] 五项能力成长等级,
    byte HP成长,
    byte MP成长,
    byte[] 装备许可,
    byte[] 原始记录);

public sealed record DATA职业地形(
    int 职业系号,
    byte[] 三十种地形表现,
    byte[] 三十种地形移动消耗,
    byte[] 原始记录);

public sealed record DATA招式(
    int 招式号,
    string 名称,
    byte 效果类别,
    byte 控制参数,
    byte 施法范围模板号,
    byte 效果范围模板号,
    byte MP消耗,
    byte 图标号,
    byte[] 八十职业学习等级,
    byte[] 原始记录);

public sealed record 原版运行时职业兼容窗口(
    string 协议,
    string 适配器身份,
    string DATA文件SHA256,
    string DATA招式分区SHA256,
    string EXE文件SHA256,
    int 原版内存基址,
    int 职业详细偏移,
    int 职业详细记录数,
    int 职业详细记录字节数,
    int 职业地形偏移,
    int 职业地形记录数,
    int 职业地形记录字节数,
    int 运行招式偏移,
    int 运行招式取用字节数,
    byte[] 窗口字节,
    string 窗口SHA256)
{
    public const string 当前协议 = "原版运行时职业兼容窗口/1";
    public const string 当前适配器身份 = "曹操传旧引擎DATA招式97字节运行重排/1";
    public const int 当前原版内存基址 = 0x004A7B0E;
    public const int 当前职业详细偏移 = 0;
    public const int 当前职业详细记录数 = 80;
    public const int 当前职业详细记录字节数 = 35;
    public const int 当前职业地形偏移 = 2800;
    public const int 当前职业地形记录数 = 40;
    public const int 当前职业地形记录字节数 = 60;
    public const int 当前运行招式偏移 = 5200;
    public const int 当前运行招式取用字节数 = 3760;
    public const int 当前窗口字节数 = 8960;

    public static bool 是已审EXE(string SHA256) => SHA256 is
        "fe92ec20fa0e835dfc166da9075adc2bea6cebbd69a8c4b874a540ad6d160144"
        or "2190b2f5a89ec231c1e55a5a1c11c4413587b6ced1e9e0e954502d5d10d502f1";
}

public static class 原版运行时职业兼容窗口规则
{
    public static byte[] 重建窗口(DATA字段表 DATA)
    {
        ArgumentNullException.ThrowIfNull(DATA);
        核对记录布局(DATA);
        var 完整运行招式表 = 重建完整运行招式表(DATA.招式);
        var 窗口字节 = new byte[原版运行时职业兼容窗口.当前窗口字节数];
        var 写入偏移 = 0;
        foreach (var 职业 in DATA.职业详细)
        {
            职业.原始记录.CopyTo(窗口字节, 写入偏移);
            写入偏移 += 职业.原始记录.Length;
        }

        foreach (var 地形 in DATA.职业地形)
        {
            地形.原始记录.CopyTo(窗口字节, 写入偏移);
            写入偏移 += 地形.原始记录.Length;
        }

        完整运行招式表.AsSpan(0, 原版运行时职业兼容窗口.当前运行招式取用字节数)
            .CopyTo(窗口字节.AsSpan(写入偏移));
        return 窗口字节;
    }

    public static byte[] 重建完整运行招式表(IReadOnlyList<DATA招式> 招式)
    {
        ArgumentNullException.ThrowIfNull(招式);
        if (招式.Count != 74)
        {
            throw new InvalidDataException($"原版运行招式适配器要求74条招式，实际{招式.Count}条。");
        }

        var 结果 = new byte[74 * 97];
        for (var 招式号 = 0; 招式号 < 招式.Count; 招式号 += 1)
        {
            var 原始 = 招式[招式号].原始记录;
            if (原始.Length != 97)
            {
                throw new InvalidDataException(
                    $"DATA分区5第{招式号}条记录应为97字节，实际{原始.Length}字节。");
            }

            var 运行 = 结果.AsSpan(招式号 * 97, 97);
            原始.AsSpan(0, 10).CopyTo(运行);
            运行[10] = 0;
            运行[11] = 原始[12];
            运行[12] = 原始[13];
            运行[13] = 原始[14];
            运行[14] = 原始[15];
            运行[15] = 原始[11];
            运行[16] = 原始[16];
            原始.AsSpan(17, 80).CopyTo(运行[17..]);
        }

        return 结果;
    }

    private static void 核对记录布局(DATA字段表 DATA)
    {
        if (DATA.职业详细.Count != 原版运行时职业兼容窗口.当前职业详细记录数
            || DATA.职业详细.Any(记录 =>
                记录.原始记录.Length != 原版运行时职业兼容窗口.当前职业详细记录字节数))
        {
            throw new InvalidDataException("职业详细必须为80条、每条35字节。");
        }

        if (DATA.职业地形.Count != 原版运行时职业兼容窗口.当前职业地形记录数
            || DATA.职业地形.Any(记录 =>
                记录.原始记录.Length != 原版运行时职业兼容窗口.当前职业地形记录字节数))
        {
            throw new InvalidDataException("职业地形必须为40条、每条60字节。");
        }

        if (DATA.招式.Count != 74 || DATA.招式.Any(记录 => 记录.原始记录.Length != 97))
        {
            throw new InvalidDataException("DATA分区5必须为74条、每条97字节。");
        }
    }
}
