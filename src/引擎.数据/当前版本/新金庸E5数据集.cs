using 引擎.数据.模组包;
using 引擎.数据.原始格式;

namespace 引擎.数据.当前版本;

public sealed record 新金庸E5数据集(
    IReadOnlyList<原始文件清单项> 原始文件,
    DATA字段表 DATA,
    新金庸图片资源集 图片,
    新金庸地图资源集 地图,
    新金庸动画资源集 动画,
    新金庸独立资源集 独立);

public sealed record 新金庸图片资源集(
    IReadOnlyDictionary<string, IReadOnlyList<分帧索引色资源>> LS图片);

public sealed record 新金庸地图资源集(
    IReadOnlyList<HM战场底图> HM,
    IReadOnlyList<变长索引画面> MMAP,
    IReadOnlyList<R场景逻辑图> Pmap,
    IReadOnlyList<战场地形图> Hexzmap,
    IReadOnlyList<战场小地图> Smlmap,
    IReadOnlyList<E5调色板> Spalet,
    IReadOnlyList<E5调色板> Pmpalet,
    IReadOnlyList<E5调色板> LogoP,
    IReadOnlyList<Logo资源> Logo);

public sealed record 新金庸动画资源集(
    IReadOnlyList<E5动画> Meff,
    IReadOnlyList<E5动画> Mcall);

public sealed record 新金庸独立资源集(
    IMSG文字表 IMSG,
    Star扩展数据 Star,
    PERSON旧形象旁表 PERSON,
    Font字模表 Font,
    Mark图片表 Mark);
