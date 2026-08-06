using System.Globalization;
using System.Security.Cryptography;
using 引擎.核心.模组;
using 引擎.核心.状态;
using 引擎.数据.模组包;

namespace 引擎.战斗;

/// <summary>
/// 读取Hitarea.e5供画面显示，同时按原程序0x436511的写格逻辑判断
/// 真正可攻击目标。两者在当前版本并不总是相同，规则结算必须以后者为准。
/// </summary>
public sealed class 第一阶段攻击范围模板
{
    private const int 模板宽 = 64;
    private const int 模板高 = 64;
    private const int 单格像素 = 8;
    private readonly Dictionary<int, HashSet<坐标>> 范围;
    private readonly Dictionary<int, 坐标[]> 排序偏移;

    public 第一阶段攻击范围模板(只读模组包 模组)
    {
        ArgumentNullException.ThrowIfNull(模组);
        var 索引 = 模组.读取已核对Json<E5资源索引>("数据/E5资源索引.json");
        var 资源 = 索引.资源
            .Where(项 => string.Equals(
                项.来源文件,
                "Hitarea.e5",
                StringComparison.OrdinalIgnoreCase))
            .OrderBy(项 => 项.条目号)
            .ToArray();
        if (资源.Length == 0)
        {
            throw new InvalidDataException("模组包没有Hitarea.e5攻击范围资源。");
        }

        var 文件缓存 = new Dictionary<string, byte[]>(StringComparer.OrdinalIgnoreCase);
        var 结果 = new Dictionary<int, HashSet<坐标>>();
        var 排序结果 = new Dictionary<int, 坐标[]>();
        for (var 下标 = 0; 下标 < 资源.Length; 下标 += 1)
        {
            var 当前 = 资源[下标];
            if (当前.条目号 != 下标)
            {
                throw new InvalidDataException(
                    $"Hitarea.e5攻击范围条目不连续：应为{下标}，实际为{当前.条目号?.ToString(CultureInfo.InvariantCulture) ?? "空"}。");
            }

            核对尺寸(当前, 下标);
            var 片段 = 当前.二进制片段.Single(项 => 项.名称 == "帧像素");
            if (!文件缓存.TryGetValue(片段.相对路径, out var 汇总))
            {
                汇总 = 模组.读取已核对资源(片段.相对路径);
                文件缓存.Add(片段.相对路径, 汇总);
            }

            if (片段.文件内偏移 < 0
                || 片段.文件内偏移 > int.MaxValue
                || 片段.字节数 != 模板宽 * 模板高
                || 片段.文件内偏移 + 片段.字节数 > 汇总.LongLength)
            {
                throw new InvalidDataException($"Hitarea.e5攻击范围模板{下标}的像素片段越界或尺寸错误。");
            }

            var 像素 = 汇总.AsSpan((int)片段.文件内偏移, 片段.字节数);
            var 实际摘要 = Convert.ToHexStringLower(SHA256.HashData(像素));
            if (!string.Equals(实际摘要, 片段.SHA256, StringComparison.OrdinalIgnoreCase))
            {
                throw new InvalidDataException($"Hitarea.e5攻击范围模板{下标}的像素摘要不一致。");
            }

            var 偏移 = 解码单张模板(像素, 下标);
            结果.Add(下标, 偏移.ToHashSet());
            排序结果.Add(下标, 偏移);
        }

        范围 = 结果;
        排序偏移 = 排序结果;
    }

    public int 模板数 => 范围.Count;

    public bool 包含(int 模板号, 坐标 攻击点, 坐标 目标点)
    {
        if (!范围.ContainsKey(模板号))
        {
            throw new InvalidDataException($"Hitarea.e5没有攻击范围模板{模板号}。");
        }

        var 偏移 = new 坐标(目标点.X - 攻击点.X, 目标点.Y - 攻击点.Y);
        if (模板号 == 10)
        {
            return 偏移 != new 坐标(0, 0);
        }

        return 取得原生写格偏移(模板号).Contains(偏移);
    }

    public IReadOnlyList<坐标> 取得偏移(int 模板号)
    {
        if (!排序偏移.TryGetValue(模板号, out var 当前))
        {
            throw new InvalidDataException($"Hitarea.e5没有攻击范围模板{模板号}。");
        }

        return 当前;
    }

    /// <summary>
    /// 返回原程序0x436511把格子交给目标收集器的先后顺序。
    /// 这个顺序不能从Hitarea图片的像素扫描顺序推导；AI同分目标、引导攻击
    /// 和部分多目标效果都会保留先写入的目标。模板16至18、29、32故意保留
    /// 重复坐标，与原程序不去重的目标表一致。模板10依赖战场尺寸，单独由
    /// <see cref="按原生顺序枚举目标"/>处理。
    /// </summary>
    public static IReadOnlyList<坐标> 取得原生写格偏移(int 模板号) => 模板号 switch
    {
        0 => 轴向(1),
        1 => [.. 轴向(1), .. 对角(1)],
        2 => [.. 对角(1), .. 轴向(2)],
        3 => [.. 对角(1), .. 方框边(2, -1, 1), .. 轴向(3)],
        4 => [
            .. 对角(1),
            .. 方框边(2, -1, 1),
            .. 方框边(3, -1, 1),
            .. 对角(2),
            .. 轴向(4),
        ],
        5 => [.. 轴向(1), .. 轴向(2)],
        6 => [.. 对角(1), .. 轴向(1), .. 轴向(2)],
        7 => 曼哈顿环(4, 包含轴端: true),
        8 => [
            .. 曼哈顿环(4, 包含轴端: true),
            .. 曼哈顿环(5, 包含轴端: false),
            .. 轴向(5),
        ],
        9 => 轴向(2),
        10 => [],
        11 => [],
        12 => [.. 轴向(1), .. 对角(1), .. 方框边(2, -1, 1), .. 轴向(3)],
        13 => [
            .. 轴向(1),
            .. 对角(1),
            .. 方框边(2, -1, 1),
            .. 方框边(3, -1, 1),
            .. 对角(2),
            .. 轴向(4),
        ],
        14 => 方框边(3, -1, 1),
        15 => 方框边(3, -2, 2),
        16 => 专用组合环(1),
        17 => 专用组合环(2),
        18 => 专用组合环(3),
        19 => [.. 轴向(1), .. 轴向(2), .. 轴向(3)],
        20 => [.. 轴向(1), .. 对角(1), .. 方框边(2, -1, 1)],
        21 => [.. 方框边(4, -2, 2), .. 对角(3)],
        22 => [.. 方框边(4, -2, 2), .. 方框边(3, -2, 2), .. 对角(3)],
        23 => 对角(1),
        24 => [.. 对角(1), .. 对角(2)],
        25 => 方框边(2, -1, 1),
        26 => [.. 对角(1), .. 方框边(2, -1, 1)],
        27 => 对角(2),
        28 => [.. 对角(2), .. 轴向(2)],
        29 => 方框边(2, -2, 2),
        30 => 轴向(3),
        31 => [.. 轴向(2), .. 轴向(3)],
        32 => [.. 轴向(1), .. 对角(1), .. 对角(1), .. 对角(2)],
        _ => throw new InvalidDataException($"Hitarea.e5没有攻击范围模板{模板号}。"),
    };

    public static IReadOnlyList<战场单位状态> 按原生顺序枚举目标(
        int 模板号,
        坐标 中心,
        IEnumerable<战场单位状态> 候选)
    {
        ArgumentNullException.ThrowIfNull(候选);
        var 按坐标 = 候选
            .Where(项 => 项.参与战场 && 项.HP > 0)
            .GroupBy(项 => 项.坐标)
            .ToDictionary(组 => 组.Key, 组 => 组.First());
        if (模板号 == 10)
        {
            return 按坐标.Values
                .Where(项 => 项.坐标 != 中心)
                .OrderBy(项 => 项.坐标.Y)
                .ThenBy(项 => 项.坐标.X)
                .ToArray();
        }

        var 结果 = new List<战场单位状态>();
        foreach (var 偏移 in 取得原生写格偏移(模板号))
        {
            if (按坐标.TryGetValue(
                    new 坐标(中心.X + 偏移.X, 中心.Y + 偏移.Y),
                    out var 目标))
            {
                // 原程序的目标收集器不会去重。重复写格的模板必须允许同一
                // 单位重复进入候选表，否则后续同分选择和逐目标资源消耗会变。
                结果.Add(目标);
            }
        }

        return 结果;
    }

    private static 坐标[] 轴向(int 距离) =>
    [
        new 坐标(0, -距离),
        new 坐标(0, 距离),
        new 坐标(-距离, 0),
        new 坐标(距离, 0),
    ];

    private static 坐标[] 对角(int 距离) =>
    [
        new 坐标(-距离, -距离),
        new 坐标(-距离, 距离),
        new 坐标(距离, -距离),
        new 坐标(距离, 距离),
    ];

    private static 坐标[] 方框边(int 半径, int 起始偏移, int 结束偏移)
    {
        var 结果 = new List<坐标>();
        for (var 偏移 = 起始偏移; 偏移 <= 结束偏移; 偏移 += 1)
        {
            结果.Add(new 坐标(-半径, 偏移));
            结果.Add(new 坐标(半径, 偏移));
            结果.Add(new 坐标(偏移, -半径));
            结果.Add(new 坐标(偏移, 半径));
        }

        return 结果.ToArray();
    }

    private static 坐标[] 曼哈顿环(int 距离, bool 包含轴端)
    {
        var 结果 = new List<坐标>();
        for (var y = -距离; y <= 距离; y += 1)
        {
            for (var x = -距离; x <= 距离; x += 1)
            {
                if (Math.Abs(x) + Math.Abs(y) == 距离
                    && (包含轴端 || x != 0 && y != 0))
                {
                    结果.Add(new 坐标(x, y));
                }
            }
        }

        return 结果.ToArray();
    }

    private static 坐标[] 专用组合环(int 参数)
    {
        var 结果 = new List<坐标>();
        for (var 纵向 = 0; 纵向 <= 参数 + 2; 纵向 += 1)
        {
            var 横向 = 参数 + 2 - 纵向;
            var 已写组数 = 0;
            do
            {
                结果.Add(new 坐标(-纵向, -横向));
                结果.Add(new 坐标(纵向, 横向));
                结果.Add(new 坐标(纵向, -横向));
                结果.Add(new 坐标(-纵向, 横向));
                已写组数 += 1;
                横向 -= 1;
            }
            while (横向 != -1 && 已写组数 < 参数);
        }

        return 结果.ToArray();
    }

    private static 坐标[] 解码单张模板(ReadOnlySpan<byte> 像素, int 模板号)
    {
        var 原点 = new List<坐标>();
        var 范围格 = new List<坐标>();
        for (var y = 0; y < 模板高; y += 单格像素)
        {
            for (var x = 0; x < 模板宽; x += 单格像素)
            {
                var 颜色 = 像素[y * 模板宽 + x];
                if (颜色 == 58)
                {
                    原点.Add(new 坐标(x, y));
                }

                if (颜色 is 38 or 40)
                {
                    范围格.Add(new 坐标(x, y));
                }
            }
        }

        // 当前资源第10张把整张8×8格都标成范围色，因此没有单独留下
        // 原点色。原程序和既有静态解析均以中央(32,32)作为它的原点。
        if (原点.Count == 0 && 模板号 == 10)
        {
            原点.Add(new 坐标(32, 32));
        }

        if (原点.Count != 1)
        {
            throw new InvalidDataException(
                $"Hitarea.e5攻击范围模板{模板号}没有唯一原点，实际找到{原点.Count}个。");
        }

        var 中心 = 原点[0];
        return 范围格
            .Select(项 => new 坐标(
                (项.X - 中心.X) / 单格像素,
                (项.Y - 中心.Y) / 单格像素))
            .ToArray();
    }

    private static void 核对尺寸(E5资源索引项 资源, int 模板号)
    {
        if (!读取整数属性(资源, "帧宽", out var 宽)
            || !读取整数属性(资源, "帧高", out var 高)
            || !读取整数属性(资源, "帧数", out var 帧数)
            || 宽 != 模板宽
            || 高 != 模板高
            || 帧数 != 1)
        {
            throw new InvalidDataException(
                $"Hitarea.e5攻击范围模板{模板号}不是预期的64×64单帧资源。");
        }
    }

    private static bool 读取整数属性(E5资源索引项 资源, string 名称, out int 值)
    {
        值 = 0;
        return 资源.属性.TryGetValue(名称, out var 文本)
            && int.TryParse(文本, NumberStyles.Integer, CultureInfo.InvariantCulture, out 值);
    }
}
