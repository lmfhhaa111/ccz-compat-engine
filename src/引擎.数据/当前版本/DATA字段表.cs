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
