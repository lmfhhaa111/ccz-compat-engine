namespace 引擎.数据.当前版本;

public sealed record 变长索引画面(
    int 画面号,
    string 用途,
    int 宽,
    int 高,
    byte[] 已存画面字节,
    int 缺少尾部字节数,
    byte[] 多余原始尾部,
    string 原始像素排列);

public sealed record R场景逻辑图(
    int 逻辑图号,
    ushort[] 原始头字段,
    int 格宽,
    int 格高,
    ushort[] 格值);

public sealed record 战场地形图(
    int 地图号,
    bool 可作为标准地图运行,
    int? 格宽,
    int? 格高,
    byte[] 地形号,
    byte[] 原始条目);

public sealed record 战场小地图(
    int 地图号,
    bool 可作为标准地图运行,
    int? 像素宽,
    int? 像素高,
    byte[] 像素);

public sealed record E5调色板(
    int 调色板号,
    string 用途,
    IReadOnlyList<E5颜色> 已存颜色,
    int 当前程序还会读取的缺少颜色数,
    byte[] 原始字节);

public sealed record E5颜色(
    byte 蓝,
    byte 红,
    byte 绿);

public sealed record Logo资源(
    int 条目号,
    bool 当前程序读取,
    int? 绘制宽,
    int? 绘制高,
    byte[] 已存画面字节,
    int 缺少尾部字节数,
    byte[] 多余原始尾部,
    byte[] 当前未解释的完整原始条目);
