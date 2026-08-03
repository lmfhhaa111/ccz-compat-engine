using System.Drawing;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

namespace 引擎.对照;

public static class 画面对照器
{
    public const string 清单协议 = "曹操传兼容引擎画面对照/1";
    private const int 差异分块边长 = 16;
    private static readonly JsonSerializerOptions 读取Json选项 = new()
    {
        PropertyNameCaseInsensitive = true,
    };
    private static readonly JsonSerializerOptions 写出Json选项 = new()
    {
        WriteIndented = true,
    };

    public static 批量画面对照结果 执行清单(string 清单路径, string 输出目录)
    {
        var 清单完整路径 = Path.GetFullPath(清单路径);
        var 清单目录 = Path.GetDirectoryName(清单完整路径)
            ?? throw new InvalidDataException("画面对照清单没有父目录。");
        var 清单 = JsonSerializer.Deserialize<画面对照清单>(
            File.ReadAllText(清单完整路径, Encoding.UTF8),
            读取Json选项)
            ?? throw new InvalidDataException("画面对照清单不是有效JSON。");
        if (!string.Equals(清单.协议, 清单协议, StringComparison.Ordinal))
        {
            throw new InvalidDataException($"不支持的画面对照清单协议：{清单.协议}");
        }

        if (清单.样本.Length == 0)
        {
            throw new InvalidDataException("画面对照清单没有样本。");
        }

        var 输出完整目录 = Path.GetFullPath(输出目录);
        Directory.CreateDirectory(输出完整目录);
        var 结果 = new List<画面对照结果>();
        foreach (var 样本 in 清单.样本)
        {
            var 原版路径 = 解析输入路径(清单目录, 样本.原版截图);
            var 新引擎路径 = 解析输入路径(清单目录, 样本.新引擎截图);
            var 样本目录 = Path.Combine(输出完整目录, 安全文件名(样本.编号));
            Directory.CreateDirectory(样本目录);
            结果.Add(比较(样本, 原版路径, 新引擎路径, 样本目录));
        }

        var 批量结果 = new 批量画面对照结果(清单协议, DateTimeOffset.Now, 结果);
        写报告(批量结果, 输出完整目录);
        return 批量结果;
    }

    public static 画面对照结果 比较(
        画面对照样本 样本,
        string 原版截图路径,
        string 新引擎截图路径,
        string 输出目录)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(样本.编号);
        ArgumentException.ThrowIfNullOrWhiteSpace(样本.说明);
        if (样本.自动位移半径 is < 0 or > 64)
        {
            throw new InvalidDataException("自动位移半径必须在0至64像素之间。");
        }

        if (样本.单通道容差 is < 0 or > 255)
        {
            throw new InvalidDataException("单通道容差必须在0至255之间。");
        }

        if (样本.允许差异比例 is < 0 or > 1)
        {
            throw new InvalidDataException("允许差异比例必须在0至1之间。");
        }

        var 原版完整路径 = Path.GetFullPath(原版截图路径);
        var 新引擎完整路径 = Path.GetFullPath(新引擎截图路径);
        var 原版摘要 = 计算SHA256(原版完整路径);
        var 新引擎摘要 = 计算SHA256(新引擎完整路径);
        核对输入摘要("原版截图", 样本.原版SHA256, 原版摘要);
        核对输入摘要("新引擎截图", 样本.新引擎SHA256, 新引擎摘要);
        var 原版 = 图片像素.读取(原版完整路径);
        var 新引擎 = 图片像素.读取(新引擎完整路径);
        var 原版裁剪 = 核对裁剪(样本.原版裁剪, 原版.宽, 原版.高, "原版");
        var 新引擎裁剪 = 核对裁剪(样本.新引擎裁剪, 新引擎.宽, 新引擎.高, "新引擎");
        if (原版裁剪.宽 != 新引擎裁剪.宽 || 原版裁剪.高 != 新引擎裁剪.高)
        {
            throw new InvalidDataException(
                $"两边裁剪尺寸必须相同：原版{原版裁剪.宽}×{原版裁剪.高}，新引擎{新引擎裁剪.宽}×{新引擎裁剪.高}。");
        }

        var 忽略区域 = 样本.忽略区域 ?? [];
        foreach (var 区域 in 忽略区域)
        {
            核对局部矩形(区域, 原版裁剪.宽, 原版裁剪.高, "忽略区域");
        }

        var (水平位移, 垂直位移) = 寻找最佳位移(
            原版,
            新引擎,
            原版裁剪,
            新引擎裁剪,
            样本.自动位移半径,
            忽略区域);
        var 宽 = 原版裁剪.宽;
        var 高 = 原版裁剪.高;
        var 差异 = new bool[checked(宽 * 高)];
        long 可比较 = 0;
        long 差异数 = 0;
        long 颜色差总和 = 0;
        var 最大颜色差 = 0;
        for (var y = 0; y < 高; y += 1)
        {
            for (var x = 0; x < 宽; x += 1)
            {
                if (忽略区域.Any(区域 => 区域.包含(x, y)))
                {
                    continue;
                }

                var 新X = x + 水平位移;
                var 新Y = y + 垂直位移;
                if (新X < 0 || 新Y < 0 || 新X >= 宽 || 新Y >= 高)
                {
                    continue;
                }

                var 原色 = 原版.取色(原版裁剪.X + x, 原版裁剪.Y + y);
                var 新色 = 新引擎.取色(新引擎裁剪.X + 新X, 新引擎裁剪.Y + 新Y);
                var 红差 = Math.Abs(原色.红 - 新色.红);
                var 绿差 = Math.Abs(原色.绿 - 新色.绿);
                var 蓝差 = Math.Abs(原色.蓝 - 新色.蓝);
                var 当前最大 = Math.Max(红差, Math.Max(绿差, 蓝差));
                可比较 += 1;
                颜色差总和 += (红差 + 绿差 + 蓝差) / 3;
                最大颜色差 = Math.Max(最大颜色差, 当前最大);
                if (当前最大 <= 样本.单通道容差)
                {
                    continue;
                }

                差异[y * 宽 + x] = true;
                差异数 += 1;
            }
        }

        if (可比较 == 0)
        {
            throw new InvalidDataException("裁剪、位移和忽略区域共同导致没有可比较像素。");
        }

        var 差异比例 = 差异数 / (double)可比较;
        var 差异区域 = 查找主要差异区域(差异, 宽, 高);
        Directory.CreateDirectory(输出目录);
        var 标注路径 = Path.Combine(输出目录, "差异标注.png");
        var 并排路径 = Path.Combine(输出目录, "并排对照.png");
        写差异图片(
            原版,
            新引擎,
            原版裁剪,
            新引擎裁剪,
            水平位移,
            垂直位移,
            差异,
            差异区域,
            标注路径,
            并排路径);

        return new 画面对照结果(
            样本.编号,
            样本.说明,
            差异比例 <= 样本.允许差异比例,
            样本.阻断构建,
            原版完整路径,
            新引擎完整路径,
            原版摘要,
            新引擎摘要,
            宽,
            高,
            水平位移,
            垂直位移,
            可比较,
            差异数,
            差异比例,
            颜色差总和 / (double)可比较,
            最大颜色差,
            样本.单通道容差,
            样本.允许差异比例,
            差异区域,
            标注路径,
            并排路径);
    }

    private static (int 水平, int 垂直) 寻找最佳位移(
        图片像素 原版,
        图片像素 新引擎,
        对照矩形 原版裁剪,
        对照矩形 新引擎裁剪,
        int 半径,
        IReadOnlyList<对照矩形> 忽略区域)
    {
        var 最佳分数 = double.MaxValue;
        var 最佳水平 = 0;
        var 最佳垂直 = 0;
        const int 步长 = 4;
        for (var 垂直 = -半径; 垂直 <= 半径; 垂直 += 1)
        {
            for (var 水平 = -半径; 水平 <= 半径; 水平 += 1)
            {
                long 总差 = 0;
                long 数量 = 0;
                for (var y = 0; y < 原版裁剪.高; y += 步长)
                {
                    var 新Y = y + 垂直;
                    if (新Y < 0 || 新Y >= 新引擎裁剪.高)
                    {
                        continue;
                    }

                    for (var x = 0; x < 原版裁剪.宽; x += 步长)
                    {
                        var 新X = x + 水平;
                        if (新X < 0 || 新X >= 新引擎裁剪.宽
                            || 忽略区域.Any(区域 => 区域.包含(x, y)))
                        {
                            continue;
                        }

                        var 原色 = 原版.取色(原版裁剪.X + x, 原版裁剪.Y + y);
                        var 新色 = 新引擎.取色(新引擎裁剪.X + 新X, 新引擎裁剪.Y + 新Y);
                        总差 += Math.Abs(原色.红 - 新色.红)
                            + Math.Abs(原色.绿 - 新色.绿)
                            + Math.Abs(原色.蓝 - 新色.蓝);
                        数量 += 1;
                    }
                }

                if (数量 == 0)
                {
                    continue;
                }

                var 分数 = 总差 / (double)数量;
                var 当前距离 = Math.Abs(水平) + Math.Abs(垂直);
                var 最佳距离 = Math.Abs(最佳水平) + Math.Abs(最佳垂直);
                if (分数 < 最佳分数
                    || Math.Abs(分数 - 最佳分数) < 0.0001 && 当前距离 < 最佳距离)
                {
                    最佳分数 = 分数;
                    最佳水平 = 水平;
                    最佳垂直 = 垂直;
                }
            }
        }

        return (最佳水平, 最佳垂直);
    }

    private static 画面差异区域[] 查找主要差异区域(bool[] 差异, int 宽, int 高)
    {
        var 块宽 = (宽 + 差异分块边长 - 1) / 差异分块边长;
        var 块高 = (高 + 差异分块边长 - 1) / 差异分块边长;
        var 坏块 = new bool[块宽 * 块高];
        var 块差异数 = new long[坏块.Length];
        for (var 块Y = 0; 块Y < 块高; 块Y += 1)
        {
            for (var 块X = 0; 块X < 块宽; 块X += 1)
            {
                var 起X = 块X * 差异分块边长;
                var 起Y = 块Y * 差异分块边长;
                var 终X = Math.Min(宽, 起X + 差异分块边长);
                var 终Y = Math.Min(高, 起Y + 差异分块边长);
                long 数量 = 0;
                for (var y = 起Y; y < 终Y; y += 1)
                {
                    for (var x = 起X; x < 终X; x += 1)
                    {
                        if (差异[y * 宽 + x]) 数量 += 1;
                    }
                }

                var 位置 = 块Y * 块宽 + 块X;
                块差异数[位置] = 数量;
                坏块[位置] = 数量 >= 2;
            }
        }

        var 已访问 = new bool[坏块.Length];
        var 结果 = new List<画面差异区域>();
        int[] 方向X = [1, -1, 0, 0];
        int[] 方向Y = [0, 0, 1, -1];
        for (var 块Y = 0; 块Y < 块高; 块Y += 1)
        {
            for (var 块X = 0; 块X < 块宽; 块X += 1)
            {
                var 起点 = 块Y * 块宽 + 块X;
                if (!坏块[起点] || 已访问[起点]) continue;
                var 队列 = new Queue<(int X, int Y)>();
                队列.Enqueue((块X, 块Y));
                已访问[起点] = true;
                var 最小X = 块X;
                var 最大X = 块X;
                var 最小Y = 块Y;
                var 最大Y = 块Y;
                long 数量 = 0;
                while (队列.Count > 0)
                {
                    var 当前 = 队列.Dequeue();
                    var 位置 = 当前.Y * 块宽 + 当前.X;
                    数量 += 块差异数[位置];
                    最小X = Math.Min(最小X, 当前.X);
                    最大X = Math.Max(最大X, 当前.X);
                    最小Y = Math.Min(最小Y, 当前.Y);
                    最大Y = Math.Max(最大Y, 当前.Y);
                    for (var i = 0; i < 方向X.Length; i += 1)
                    {
                        var 邻X = 当前.X + 方向X[i];
                        var 邻Y = 当前.Y + 方向Y[i];
                        if (邻X < 0 || 邻Y < 0 || 邻X >= 块宽 || 邻Y >= 块高)
                        {
                            continue;
                        }

                        var 邻位置 = 邻Y * 块宽 + 邻X;
                        if (坏块[邻位置] && !已访问[邻位置])
                        {
                            已访问[邻位置] = true;
                            队列.Enqueue((邻X, 邻Y));
                        }
                    }
                }

                var x = 最小X * 差异分块边长;
                var y = 最小Y * 差异分块边长;
                var 区域宽 = Math.Min(宽, (最大X + 1) * 差异分块边长) - x;
                var 区域高 = Math.Min(高, (最大Y + 1) * 差异分块边长) - y;
                结果.Add(new 画面差异区域(x, y, 区域宽, 区域高, 数量));
            }
        }

        return 结果.OrderByDescending(项 => 项.差异像素数).Take(20).ToArray();
    }

    private static void 写差异图片(
        图片像素 原版,
        图片像素 新引擎,
        对照矩形 原版裁剪,
        对照矩形 新引擎裁剪,
        int 水平位移,
        int 垂直位移,
        bool[] 差异,
        画面差异区域[] 差异区域,
        string 标注路径,
        string 并排路径)
    {
        var 宽 = 原版裁剪.宽;
        var 高 = 原版裁剪.高;
        var 原版图 = 原版.裁剪(原版裁剪);
        var 新图 = 新引擎.按位移裁剪(新引擎裁剪, 水平位移, 垂直位移);
        var 标注像素 = (byte[])新图.数据.Clone();
        for (var i = 0; i < 差异.Length; i += 1)
        {
            if (!差异[i]) continue;
            var 位置 = i * 4;
            标注像素[位置] = (byte)(标注像素[位置] / 3);
            标注像素[位置 + 1] = (byte)(标注像素[位置 + 1] / 3);
            标注像素[位置 + 2] = (byte)((标注像素[位置 + 2] + 255) / 2);
            标注像素[位置 + 3] = 255;
        }

        using var 原版位图 = 图片像素.转位图(原版图);
        using var 新位图 = 图片像素.转位图(new 图片像素(宽, 高, 标注像素));
        using var 标注位图 = new Bitmap(新位图);
        using (var 画笔 = Graphics.FromImage(标注位图))
        using (var 框笔 = new Pen(Color.Yellow, 3))
        using (var 字体 = new Font("SimSun", 11, FontStyle.Bold, GraphicsUnit.Point))
        {
            for (var i = 0; i < 差异区域.Length; i += 1)
            {
                var 区域 = 差异区域[i];
                画笔.DrawRectangle(框笔, 区域.X, 区域.Y, Math.Max(1, 区域.宽 - 1), Math.Max(1, 区域.高 - 1));
                画笔.DrawString((i + 1).ToString(System.Globalization.CultureInfo.InvariantCulture), 字体, Brushes.Yellow, 区域.X + 2, 区域.Y + 2);
            }
        }

        标注位图.Save(标注路径, ImageFormat.Png);
        const int 标题高 = 34;
        using var 并排 = new Bitmap(checked(宽 * 3), 高 + 标题高, PixelFormat.Format32bppArgb);
        using (var 画笔 = Graphics.FromImage(并排))
        using (var 字体 = new Font("SimSun", 11, FontStyle.Bold, GraphicsUnit.Point))
        {
            画笔.Clear(Color.FromArgb(28, 31, 36));
            画笔.DrawString("原版", 字体, Brushes.White, 8, 8);
            画笔.DrawString("新引擎（已对齐）", 字体, Brushes.White, 宽 + 8, 8);
            画笔.DrawString("差异标注", 字体, Brushes.White, 宽 * 2 + 8, 8);
            画笔.DrawImageUnscaled(原版位图, 0, 标题高);
            using var 对齐新位图 = 图片像素.转位图(新图);
            画笔.DrawImageUnscaled(对齐新位图, 宽, 标题高);
            画笔.DrawImageUnscaled(标注位图, 宽 * 2, 标题高);
        }

        并排.Save(并排路径, ImageFormat.Png);
    }

    private static void 写报告(批量画面对照结果 结果, string 输出目录)
    {
        File.WriteAllText(
            Path.Combine(输出目录, "画面对照报告.json"),
            JsonSerializer.Serialize(结果, 写出Json选项),
            new UTF8Encoding(false));

        var 文本 = new StringBuilder();
        文本.AppendLine("# 原版与新引擎画面对照报告");
        文本.AppendLine();
        文本.AppendLine(结果.样本.All(项 => 项.通过)
            ? "结论：全部样本都通过了。"
            : 结果.阻断样本全部通过
                ? "结论：没有阻断验收的差异，但仍发现了已经登记的历史差异。"
                : "结论：存在必须修复的画面差异，不能当作已经对齐。");
        文本.AppendLine();
        foreach (var 样本 in 结果.样本)
        {
            文本.AppendLine(FormattableString.Invariant($"## {样本.编号}：{样本.说明}"));
            文本.AppendLine();
            文本.AppendLine(样本.通过
                ? "结果：通过。"
                : 样本.阻断构建
                    ? "结果：不通过，会阻止正式验收。"
                    : "结果：发现差异，当前作为历史问题记录，不阻止工具继续生成其他报告。");
            文本.AppendLine();
            文本.AppendLine(FormattableString.Invariant($"- 自动对齐：新引擎水平移动{样本.新引擎水平位移}像素，垂直移动{样本.新引擎垂直位移}像素。"));
            文本.AppendLine(FormattableString.Invariant($"- 不同像素：{样本.差异像素数:N0}/{样本.可比较像素数:N0}，占{样本.差异比例 * 100:F3}%。"));
            文本.AppendLine(FormattableString.Invariant($"- 允许上限：{样本.允许差异比例 * 100:F3}%；单个颜色通道容差：{样本.单通道容差}。"));
            文本.AppendLine(FormattableString.Invariant($"- 平均颜色差：{样本.平均颜色差:F2}；最大单通道颜色差：{样本.最大单通道颜色差}。"));
            文本.AppendLine(FormattableString.Invariant($"- [查看并排对照]({安全文件名(样本.编号)}/并排对照.png)"));
            文本.AppendLine(FormattableString.Invariant($"- [查看差异标注]({安全文件名(样本.编号)}/差异标注.png)"));
            if (样本.主要差异区域.Count > 0)
            {
                文本.AppendLine("- 最大差异区域：");
                foreach (var 区域 in 样本.主要差异区域.Take(5))
                {
                    文本.AppendLine(FormattableString.Invariant($"  - ({区域.X},{区域.Y})，{区域.宽}×{区域.高}，差异像素{区域.差异像素数:N0}。 "));
                }
            }

            文本.AppendLine();
        }

        File.WriteAllText(
            Path.Combine(输出目录, "画面对照报告.md"),
            文本.ToString(),
            new UTF8Encoding(false));
    }

    private static 对照矩形 核对裁剪(对照矩形? 输入, int 图片宽, int 图片高, string 名称)
    {
        var 结果 = 输入 ?? new 对照矩形(0, 0, 图片宽, 图片高);
        核对局部矩形(结果, 图片宽, 图片高, $"{名称}裁剪");
        return 结果;
    }

    private static void 核对局部矩形(对照矩形 矩形, int 宽, int 高, string 名称)
    {
        if (矩形.X < 0 || 矩形.Y < 0 || 矩形.宽 <= 0 || 矩形.高 <= 0
            || 矩形.X + 矩形.宽 > 宽 || 矩形.Y + 矩形.高 > 高)
        {
            throw new InvalidDataException($"{名称}越界：({矩形.X},{矩形.Y},{矩形.宽},{矩形.高})，图片或裁剪为{宽}×{高}。");
        }
    }

    private static string 解析输入路径(string 清单目录, string 路径) =>
        Path.GetFullPath(Path.IsPathRooted(路径) ? 路径 : Path.Combine(清单目录, 路径));

    private static string 计算SHA256(string 路径) =>
        Convert.ToHexStringLower(SHA256.HashData(File.ReadAllBytes(路径)));

    private static void 核对输入摘要(string 名称, string? 预期, string 实际)
    {
        if (!string.IsNullOrWhiteSpace(预期)
            && !string.Equals(预期, 实际, StringComparison.OrdinalIgnoreCase))
        {
            throw new InvalidDataException($"{名称}SHA256已经变化：清单是{预期}，实际是{实际}。");
        }
    }

    private static string 安全文件名(string 文本)
    {
        var 非法 = Path.GetInvalidFileNameChars().ToHashSet();
        var 结果 = new string(文本.Select(字 => 非法.Contains(字) ? '_' : 字).ToArray()).Trim();
        return string.IsNullOrWhiteSpace(结果) ? "未命名样本" : 结果;
    }

    private sealed record 图片像素(int 宽, int 高, byte[] 数据)
    {
        public static 图片像素 读取(string 路径)
        {
            using var 来源 = new Bitmap(路径);
            using var 标准 = new Bitmap(来源.Width, 来源.Height, PixelFormat.Format32bppArgb);
            using (var 画笔 = Graphics.FromImage(标准))
            {
                画笔.DrawImageUnscaled(来源, 0, 0);
            }

            return 从位图(标准);
        }

        public (byte 红, byte 绿, byte 蓝) 取色(int x, int y)
        {
            var 位置 = checked((y * 宽 + x) * 4);
            return (数据[位置 + 2], 数据[位置 + 1], 数据[位置]);
        }

        public 图片像素 裁剪(对照矩形 区域)
        {
            var 结果 = new byte[checked(区域.宽 * 区域.高 * 4)];
            for (var y = 0; y < 区域.高; y += 1)
            {
                Buffer.BlockCopy(
                    数据,
                    ((区域.Y + y) * 宽 + 区域.X) * 4,
                    结果,
                    y * 区域.宽 * 4,
                    区域.宽 * 4);
            }

            return new 图片像素(区域.宽, 区域.高, 结果);
        }

        public 图片像素 按位移裁剪(对照矩形 区域, int 水平位移, int 垂直位移)
        {
            var 结果 = new byte[checked(区域.宽 * 区域.高 * 4)];
            for (var y = 0; y < 区域.高; y += 1)
            {
                for (var x = 0; x < 区域.宽; x += 1)
                {
                    var 来源X = x + 水平位移;
                    var 来源Y = y + 垂直位移;
                    var 目标位置 = (y * 区域.宽 + x) * 4;
                    if (来源X < 0 || 来源Y < 0 || 来源X >= 区域.宽 || 来源Y >= 区域.高)
                    {
                        结果[目标位置 + 3] = 255;
                        continue;
                    }

                    var 来源位置 = ((区域.Y + 来源Y) * 宽 + 区域.X + 来源X) * 4;
                    Buffer.BlockCopy(数据, 来源位置, 结果, 目标位置, 4);
                }
            }

            return new 图片像素(区域.宽, 区域.高, 结果);
        }

        public static Bitmap 转位图(图片像素 图片)
        {
            var 位图 = new Bitmap(图片.宽, 图片.高, PixelFormat.Format32bppArgb);
            var 锁定 = 位图.LockBits(
                new Rectangle(0, 0, 图片.宽, 图片.高),
                ImageLockMode.WriteOnly,
                PixelFormat.Format32bppArgb);
            try
            {
                if (锁定.Stride == 图片.宽 * 4)
                {
                    Marshal.Copy(图片.数据, 0, 锁定.Scan0, 图片.数据.Length);
                }
                else
                {
                    for (var y = 0; y < 图片.高; y += 1)
                    {
                        Marshal.Copy(
                            图片.数据,
                            y * 图片.宽 * 4,
                            IntPtr.Add(锁定.Scan0, y * 锁定.Stride),
                            图片.宽 * 4);
                    }
                }
            }
            finally
            {
                位图.UnlockBits(锁定);
            }

            return 位图;
        }

        private static 图片像素 从位图(Bitmap 位图)
        {
            var 数据 = new byte[checked(位图.Width * 位图.Height * 4)];
            var 锁定 = 位图.LockBits(
                new Rectangle(0, 0, 位图.Width, 位图.Height),
                ImageLockMode.ReadOnly,
                PixelFormat.Format32bppArgb);
            try
            {
                for (var y = 0; y < 位图.Height; y += 1)
                {
                    Marshal.Copy(
                        IntPtr.Add(锁定.Scan0, y * 锁定.Stride),
                        数据,
                        y * 位图.Width * 4,
                        位图.Width * 4);
                }
            }
            finally
            {
                位图.UnlockBits(锁定);
            }

            return new 图片像素(位图.Width, 位图.Height, 数据);
        }
    }
}
