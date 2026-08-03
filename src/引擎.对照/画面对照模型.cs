namespace 引擎.对照;

public sealed record 对照矩形(int X, int Y, int 宽, int 高)
{
    public bool 包含(int x, int y) =>
        x >= X && y >= Y && x < X + 宽 && y < Y + 高;
}

public sealed record 画面对照样本(
    string 编号,
    string 说明,
    string 原版截图,
    string 新引擎截图,
    string? 原版SHA256 = null,
    string? 新引擎SHA256 = null,
    对照矩形? 原版裁剪 = null,
    对照矩形? 新引擎裁剪 = null,
    int 自动位移半径 = 0,
    int 单通道容差 = 8,
    double 允许差异比例 = 0,
    bool 阻断构建 = true,
    对照矩形[]? 忽略区域 = null);

public sealed record 画面对照清单(
    string 协议,
    画面对照样本[] 样本);

public sealed record 画面差异区域(
    int X,
    int Y,
    int 宽,
    int 高,
    long 差异像素数);

public sealed record 画面对照结果(
    string 编号,
    string 说明,
    bool 通过,
    bool 阻断构建,
    string 原版截图,
    string 新引擎截图,
    string 原版SHA256,
    string 新引擎SHA256,
    int 对照宽,
    int 对照高,
    int 新引擎水平位移,
    int 新引擎垂直位移,
    long 可比较像素数,
    long 差异像素数,
    double 差异比例,
    double 平均颜色差,
    int 最大单通道颜色差,
    int 单通道容差,
    double 允许差异比例,
    IReadOnlyList<画面差异区域> 主要差异区域,
    string 差异标注图,
    string 并排对照图);

public sealed record 批量画面对照结果(
    string 协议,
    DateTimeOffset 生成时间,
    IReadOnlyList<画面对照结果> 样本)
{
    public bool 阻断样本全部通过 => 样本.All(项 => !项.阻断构建 || 项.通过);
}
