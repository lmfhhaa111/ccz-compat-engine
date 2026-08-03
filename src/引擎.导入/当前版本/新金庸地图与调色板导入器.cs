using System.Buffers.Binary;
using 引擎.数据.当前版本;
using 引擎.数据.导入诊断;
using 引擎.数据.原始格式;

namespace 引擎.导入.当前版本;

public static class 新金庸地图与调色板导入器
{
    public static 导入结果<IReadOnlyList<变长索引画面>> 尝试导入MMAP(LS封包 封包)
    {
        var 核对 = 核对封包(封包, "MMAP.E5", 232);
        if (核对 is not null)
        {
            return new 导入结果<IReadOnlyList<变长索引画面>>(null, [核对]);
        }

        var 结果 = new List<变长索引画面>(232);
        var 长度统计 = new Dictionary<int, int>();
        foreach (var 条目 in 封包.条目)
        {
            var 长度 = 条目.解码数据.Length;
            if (长度 is not (255998 or 256000 or 256002))
            {
                return 失败<IReadOnlyList<变长索引画面>>(
                    封包,
                    条目.零基条目号,
                    $"MMAP条目长度{长度}不是当前允许的255998、256000或256002。");
            }

            长度统计[长度] = 长度统计.GetValueOrDefault(长度) + 1;
            var 主体长度 = Math.Min(长度, 256000);
            var 原始像素排列 = 条目.零基条目号 < 40 ? "逐行" : "8×8方块";
            var 逐行像素 = 条目.零基条目号 < 40
                ? 条目.解码数据[..主体长度].ToArray()
                : 把八像素方块还原成逐行像素(条目.解码数据);
            结果.Add(
                new 变长索引画面(
                    条目.零基条目号,
                    "R剧情场景背景",
                    640,
                    400,
                    逐行像素,
                    Math.Max(0, 256000 - 长度),
                    条目.解码数据[主体长度..].ToArray(),
                    原始像素排列));
        }

        if (长度统计.GetValueOrDefault(255998) != 2
            || 长度统计.GetValueOrDefault(256000) != 33
            || 长度统计.GetValueOrDefault(256002) != 197)
        {
            return 失败<IReadOnlyList<变长索引画面>>(
                封包,
                null,
                "MMAP三种长度的条目数量不符合当前版本。");
        }

        return new 导入结果<IReadOnlyList<变长索引画面>>(结果, []);
    }

    private static byte[] 把八像素方块还原成逐行像素(byte[] 原始字节)
    {
        const int 宽 = 640;
        const int 高 = 400;
        const int 方块边长 = 8;
        const int 横向方块数 = 宽 / 方块边长;
        const int 画面字节数 = 宽 * 高;
        if (原始字节.Length < 画面字节数)
        {
            throw new InvalidDataException(
                $"8×8方块排列的MMAP画面不足{画面字节数}字节，实际为{原始字节.Length}字节。");
        }

        var 逐行像素 = new byte[画面字节数];
        for (var y = 0; y < 高; y += 1)
        {
            for (var x = 0; x < 宽; x += 1)
            {
                var 方块号 = (y / 方块边长) * 横向方块数 + x / 方块边长;
                var 方块内位置 = (y % 方块边长) * 方块边长 + x % 方块边长;
                逐行像素[y * 宽 + x] = 原始字节[方块号 * 方块边长 * 方块边长 + 方块内位置];
            }
        }

        return 逐行像素;
    }

    public static 导入结果<IReadOnlyList<R场景逻辑图>> 尝试导入Pmap(LS封包 封包)
    {
        var 核对 = 核对封包(封包, "Pmap.e5", 166);
        if (核对 is not null)
        {
            return new 导入结果<IReadOnlyList<R场景逻辑图>>(null, [核对]);
        }

        var 结果 = new List<R场景逻辑图>(166);
        foreach (var 条目 in 封包.条目)
        {
            var 数据 = 条目.解码数据;
            if (数据.Length != 20016)
            {
                return 失败<IReadOnlyList<R场景逻辑图>>(
                    封包,
                    条目.零基条目号,
                    $"Pmap条目长度应为20016，实际为{数据.Length}。");
            }

            var 头 = new ushort[8];
            for (var i = 0; i < 头.Length; i += 1)
            {
                头[i] = BinaryPrimitives.ReadUInt16LittleEndian(数据.AsSpan(i * 2, 2));
            }

            if (头[1] != 100 || 头[2] != 100 || 头[3] != 1 || 头[4] != 200 || 头[5] != 100 || 头[6] != 1)
            {
                return 失败<IReadOnlyList<R场景逻辑图>>(
                    封包,
                    条目.零基条目号,
                    "Pmap头不能解释为100×100、1层的当前逻辑图。");
            }

            var 格值 = new ushort[10000];
            for (var i = 0; i < 格值.Length; i += 1)
            {
                格值[i] = BinaryPrimitives.ReadUInt16LittleEndian(数据.AsSpan(16 + i * 2, 2));
                if (格值[i] is not (0xf0ff or 0xffff))
                {
                    return 失败<IReadOnlyList<R场景逻辑图>>(
                        封包,
                        条目.零基条目号,
                        $"Pmap第{i}格出现当前版本未确认的值0x{格值[i]:X4}。");
                }
            }

            结果.Add(new R场景逻辑图(条目.零基条目号, 头, 100, 100, 格值));
        }

        return new 导入结果<IReadOnlyList<R场景逻辑图>>(结果, []);
    }

    public static 导入结果<IReadOnlyList<战场地形图>> 尝试导入Hexzmap(LS封包 封包)
    {
        var 核对 = 核对封包(封包, "Hexzmap.e5", 58);
        if (核对 is not null)
        {
            return new 导入结果<IReadOnlyList<战场地形图>>(null, [核对]);
        }

        var 结果 = new List<战场地形图>(58);
        foreach (var 条目 in 封包.条目)
        {
            var 数据 = 条目.解码数据;
            var 是已知异常 = 条目.零基条目号 is 53 or 54;
            var 是标准 = 数据.Length >= 2
                && 数据[0] % 3 == 0
                && 数据[1] % 3 == 0
                && 数据.Length == 2 + (数据[0] / 3) * (数据[1] / 3);
            if (!是标准 && !是已知异常)
            {
                return 失败<IReadOnlyList<战场地形图>>(
                    封包,
                    条目.零基条目号,
                    "Hexzmap尺寸头和地形格数不一致。");
            }

            if (是标准 && 数据[2..].Any(值 => 值 > 29))
            {
                return 失败<IReadOnlyList<战场地形图>>(
                    封包,
                    条目.零基条目号,
                    "Hexzmap使用了30以上的当前未知地形号。");
            }

            结果.Add(
                new 战场地形图(
                    条目.零基条目号,
                    是标准,
                    是标准 ? 数据[0] / 3 : null,
                    是标准 ? 数据[1] / 3 : null,
                    是标准 ? 数据[2..].ToArray() : [],
                    数据.ToArray()));
        }

        if (结果.Count(地图 => !地图.可作为标准地图运行) != 2)
        {
            return 失败<IReadOnlyList<战场地形图>>(封包, null, "Hexzmap应只有53和54号两个已知异常条目。");
        }

        return new 导入结果<IReadOnlyList<战场地形图>>(结果, []);
    }

    public static 导入结果<IReadOnlyList<战场小地图>> 尝试导入Smlmap(
        LS封包 封包,
        IReadOnlyList<战场地形图> 地形图)
    {
        var 核对 = 核对封包(封包, "Smlmap.e5", 58);
        if (核对 is not null)
        {
            return new 导入结果<IReadOnlyList<战场小地图>>(null, [核对]);
        }

        if (地形图.Count != 58)
        {
            return 失败<IReadOnlyList<战场小地图>>(封包, null, "Smlmap需要58条已经转换的同编号Hexzmap。");
        }

        var 结果 = new List<战场小地图>(58);
        foreach (var 条目 in 封包.条目)
        {
            var 地形 = 地形图[条目.零基条目号];
            if (!地形.可作为标准地图运行)
            {
                结果.Add(new 战场小地图(条目.零基条目号, false, null, null, 条目.解码数据.ToArray()));
                continue;
            }

            var 宽 = 地形.格宽!.Value * 6;
            var 高 = 地形.格高!.Value * 6;
            if (条目.解码数据.Length != 宽 * 高)
            {
                return 失败<IReadOnlyList<战场小地图>>(
                    封包,
                    条目.零基条目号,
                    $"Smlmap长度{条目.解码数据.Length}与同编号Hexzmap的{宽}×{高}像素不一致。");
            }

            结果.Add(new 战场小地图(条目.零基条目号, true, 宽, 高, 条目.解码数据.ToArray()));
        }

        return new 导入结果<IReadOnlyList<战场小地图>>(结果, []);
    }

    public static 导入结果<IReadOnlyList<E5调色板>> 尝试导入Spalet(LS封包 封包) =>
        导入调色板(封包, "Spalet.e5", "战场调色板", 58, [738, 768]);

    public static 导入结果<IReadOnlyList<E5调色板>> 尝试导入Pmpalet(LS封包 封包) =>
        导入调色板(封包, "Pmpalet.e5", "R剧情场景调色板", 237, [768]);

    public static 导入结果<IReadOnlyList<E5调色板>> 尝试导入LogoP(LS封包 封包)
    {
        var 结果 = 导入调色板(封包, "Logo_p.e5", "Logo专用调色板", 4, [690, 738, 768]);
        if (!结果.成功)
        {
            return 结果;
        }

        int[] 期望长度 = [738, 768, 738, 690];
        if (结果.值!.Where((调色板, i) => 调色板.原始字节.Length != 期望长度[i]).Any())
        {
            return 失败<IReadOnlyList<E5调色板>>(封包, null, "Logo_p四个条目的长度顺序不符合当前版本。");
        }

        return 结果;
    }

    public static 导入结果<IReadOnlyList<Logo资源>> 尝试导入Logo(LS封包 封包)
    {
        int[] 期望长度 =
        [
            256002, 4096, 4096, 4096, 256000, 239616, 256002, 256000, 2304,
            2304, 2304, 2304, 307200, 239616, 239616, 239616, 239616, 239578,
        ];
        var 核对 = 核对封包(封包, "Logo.e5", 18);
        if (核对 is not null)
        {
            return new 导入结果<IReadOnlyList<Logo资源>>(null, [核对]);
        }

        var 已知尺寸 = new Dictionary<int, (int 宽, int 高)>
        {
            [0] = (640, 400),
            [1] = (64, 64),
            [2] = (64, 64),
            [3] = (64, 64),
            [4] = (640, 400),
            [6] = (640, 400),
            [7] = (640, 400),
            [12] = (640, 480),
        };
        var 结果 = new List<Logo资源>(18);
        foreach (var 条目 in 封包.条目)
        {
            var 数据 = 条目.解码数据;
            if (数据.Length != 期望长度[条目.零基条目号])
            {
                return 失败<IReadOnlyList<Logo资源>>(
                    封包,
                    条目.零基条目号,
                    $"Logo条目长度应为{期望长度[条目.零基条目号]}，实际为{数据.Length}。");
            }

            if (!已知尺寸.TryGetValue(条目.零基条目号, out var 尺寸))
            {
                结果.Add(new Logo资源(条目.零基条目号, false, null, null, [], 0, [], 数据.ToArray()));
                continue;
            }

            var 期望画面字节数 = 尺寸.宽 * 尺寸.高;
            var 主体长度 = Math.Min(数据.Length, 期望画面字节数);
            结果.Add(
                new Logo资源(
                    条目.零基条目号,
                    true,
                    尺寸.宽,
                    尺寸.高,
                    数据[..主体长度].ToArray(),
                    Math.Max(0, 期望画面字节数 - 数据.Length),
                    数据[主体长度..].ToArray(),
                    []));
        }

        return new 导入结果<IReadOnlyList<Logo资源>>(结果, []);
    }

    private static 导入结果<IReadOnlyList<E5调色板>> 导入调色板(
        LS封包 封包,
        string 期望文件名,
        string 用途,
        int 期望条目数,
        IReadOnlyList<int> 允许长度)
    {
        var 核对 = 核对封包(封包, 期望文件名, 期望条目数);
        if (核对 is not null)
        {
            return new 导入结果<IReadOnlyList<E5调色板>>(null, [核对]);
        }

        var 结果 = new List<E5调色板>(期望条目数);
        foreach (var 条目 in 封包.条目)
        {
            var 数据 = 条目.解码数据;
            if (!允许长度.Contains(数据.Length) || 数据.Length % 3 != 0)
            {
                return 失败<IReadOnlyList<E5调色板>>(
                    封包,
                    条目.零基条目号,
                    $"调色板长度{数据.Length}不在当前允许范围内，或不能按每色3字节切分。");
            }

            var 颜色 = new List<E5颜色>(数据.Length / 3);
            for (var i = 0; i < 数据.Length; i += 3)
            {
                颜色.Add(new E5颜色(数据[i], 数据[i + 1], 数据[i + 2]));
            }

            结果.Add(
                new E5调色板(
                    条目.零基条目号,
                    用途,
                    颜色,
                    256 - 颜色.Count,
                    数据.ToArray()));
        }

        return new 导入结果<IReadOnlyList<E5调色板>>(结果, []);
    }

    private static 导入问题? 核对封包(LS封包 封包, string 文件名, int 条目数)
    {
        ArgumentNullException.ThrowIfNull(封包);
        return string.Equals(Path.GetFileName(封包.原文件相对路径), 文件名, StringComparison.OrdinalIgnoreCase)
            && 封包.条目.Count == 条目数
            ? null
            : new 导入问题(
                导入问题代码.不支持的文件格式,
                导入问题级别.错误,
                "转换地图与调色板",
                $"需要{文件名}的{条目数}个条目。",
                new 导入位置(封包.原文件相对路径),
                $"文件={Path.GetFileName(封包.原文件相对路径)}, 条目={封包.条目.Count}",
                $"文件={文件名}, 条目={条目数}",
                处理建议: "先通过当前MOD的LS版本门，再调用对应导入器。");
    }

    private static 导入结果<T> 失败<T>(
        LS封包 封包,
        int? 条目号,
        string 说明) =>
        new(
            default,
            [
                new 导入问题(
                    导入问题代码.已知记录长度不符,
                    导入问题级别.错误,
                    "转换地图与调色板",
                    说明,
                    new 导入位置(封包.原文件相对路径, 条目号),
                    处理建议: "停止转换当前文件；保留原条目和当前程序的真实兼容行为。"),
            ]);
}
