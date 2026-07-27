using 引擎.数据.当前版本;
using 引擎.数据.导入诊断;
using 引擎.数据.原始格式;

namespace 引擎.导入.当前版本;

public static class 新金庸LS图片导入器
{
    public static 导入结果<IReadOnlyList<分帧索引色资源>> 尝试导入ITEM(LS封包 封包) =>
        导入固定图片(
            封包,
            "ITEM.E5",
            "物品图标",
            32,
            32,
            1,
            129,
            [new 尾部分布(0, 106), new 尾部分布(2, 21), new 尾部分布(4, 2)]);

    public static 导入结果<IReadOnlyList<分帧索引色资源>> 尝试导入Face(LS封包 封包) =>
        导入固定图片(
            封包,
            "Face.e5",
            "人物头像",
            64,
            80,
            1,
            415,
            [new 尾部分布(0, 401), new 尾部分布(2, 14)]);

    public static 导入结果<IReadOnlyList<分帧索引色资源>> 尝试导入PMAPOBJ(LS封包 封包) =>
        导入固定图片(
            封包,
            "PMAPOBJ.E5",
            "R剧情人物动作",
            48,
            64,
            20,
            460,
            [new 尾部分布(0, 448), new 尾部分布(2, 12)]);

    public static 导入结果<IReadOnlyList<分帧索引色资源>> 尝试导入UNITMOV(LS封包 封包) =>
        导入UNITMOV核心(封包);

    public static 导入结果<IReadOnlyList<分帧索引色资源>> 尝试导入UNITATK(LS封包 封包) =>
        导入固定图片(
            封包,
            "UNIT_ATK.E5",
            "战场人物攻击动作",
            64,
            64,
            12,
            427,
            [new 尾部分布(0, 279), new 尾部分布(2, 148)]);

    public static 导入结果<IReadOnlyList<分帧索引色资源>> 尝试导入UNITSPC(LS封包 封包) =>
        导入固定图片(
            封包,
            "UNIT_SPC.E5",
            "战场人物特殊动作",
            48,
            48,
            5,
            427,
            [new 尾部分布(0, 287), new 尾部分布(2, 140)]);

    public static 导入结果<IReadOnlyList<分帧索引色资源>> 尝试导入Gate(LS封包 封包) =>
        导入固定图片(
            封包,
            "Gate.e5",
            "战场事件地块",
            144,
            144,
            1,
            186,
            [new 尾部分布(0, 186)]);

    public static 导入结果<IReadOnlyList<分帧索引色资源>> 尝试导入USelect(LS封包 封包)
    {
        int[] 宽 = [50, 50, 50, 400, 400, 288, 288, 288, 288];
        int[] 高 = [50, 50, 50, 296, 128, 144, 144, 144, 144];
        var 核对 = 核对封包(封包, "U_select.e5", 9);
        if (核对 is not null)
        {
            return new 导入结果<IReadOnlyList<分帧索引色资源>>(null, [核对]);
        }

        var 结果 = new List<分帧索引色资源>(9);
        for (var 条目号 = 0; 条目号 < 9; 条目号 += 1)
        {
            var 数据 = 封包.条目[条目号].解码数据;
            var 期望字节数 = 宽[条目号] * 高[条目号];
            if (数据.Length != 期望字节数)
            {
                return 长度失败(封包, 条目号, 数据.Length, 期望字节数);
            }

            结果.Add(new 分帧索引色资源(条目号, "单位选择界面", 宽[条目号], 高[条目号], 1, 数据.ToArray(), []));
        }

        return new 导入结果<IReadOnlyList<分帧索引色资源>>(结果, []);
    }

    public static 导入结果<IReadOnlyList<分帧索引色资源>> 尝试导入Weather(LS封包 封包) =>
        导入固定图片(
            封包,
            "Weather.e5",
            "战场天气动画",
            120,
            90,
            4,
            5,
            [new 尾部分布(0, 5)]);

    public static 导入结果<IReadOnlyList<分帧索引色资源>> 尝试导入Hitarea(LS封包 封包) =>
        导入固定图片(
            封包,
            "Hitarea.e5",
            "攻击与施法范围",
            64,
            64,
            1,
            33,
            [new 尾部分布(0, 33)]);

    public static 导入结果<IReadOnlyList<分帧索引色资源>> 尝试导入Effarea(LS封包 封包) =>
        导入固定图片(
            封包,
            "Effarea.e5",
            "效果与穿透范围",
            64,
            64,
            1,
            10,
            [new 尾部分布(0, 10)]);

    private static 导入结果<IReadOnlyList<分帧索引色资源>> 导入UNITMOV核心(LS封包 封包)
    {
        var 核对 = 核对封包(封包, "UNIT_MOV.E5", 427);
        if (核对 is not null)
        {
            return new 导入结果<IReadOnlyList<分帧索引色资源>>(null, [核对]);
        }

        var 结果 = new List<分帧索引色资源>(427);
        var 五帧数 = 0;
        var 十一帧数 = 0;
        var 两字节尾部数 = 0;
        foreach (var 条目 in 封包.条目)
        {
            var 数据 = 条目.解码数据;
            int 帧数;
            int 主体字节数;
            if (数据.Length == 5 * 48 * 48)
            {
                帧数 = 5;
                主体字节数 = 数据.Length;
                五帧数 += 1;
            }
            else if (数据.Length is 25344 or 25346)
            {
                帧数 = 11;
                主体字节数 = 25344;
                十一帧数 += 1;
                if (数据.Length == 25346)
                {
                    两字节尾部数 += 1;
                }
            }
            else
            {
                return 失败(
                    封包,
                    条目.零基条目号,
                    $"UNIT_MOV条目长度{数据.Length}不能解释为5帧或11帧48×48图。");
            }

            结果.Add(
                new 分帧索引色资源(
                    条目.零基条目号,
                    "战场人物移动与状态动作",
                    48,
                    48,
                    帧数,
                    数据[..主体字节数].ToArray(),
                    数据[主体字节数..].ToArray()));
        }

        if (五帧数 != 10 || 十一帧数 != 417 || 两字节尾部数 != 141)
        {
            return 失败(
                封包,
                null,
                $"UNIT_MOV长度分布不符合当前版本：5帧={五帧数}，11帧={十一帧数}，两字节尾部={两字节尾部数}。");
        }

        return new 导入结果<IReadOnlyList<分帧索引色资源>>(结果, []);
    }

    private static 导入结果<IReadOnlyList<分帧索引色资源>> 导入固定图片(
        LS封包 封包,
        string 期望文件名,
        string 用途,
        int 帧宽,
        int 帧高,
        int 帧数,
        int 期望条目数,
        IReadOnlyList<尾部分布> 期望尾部分布)
    {
        var 核对 = 核对封包(封包, 期望文件名, 期望条目数);
        if (核对 is not null)
        {
            return new 导入结果<IReadOnlyList<分帧索引色资源>>(null, [核对]);
        }

        var 主体字节数 = 帧宽 * 帧高 * 帧数;
        var 尾部统计 = new Dictionary<int, int>();
        var 结果 = new List<分帧索引色资源>(期望条目数);
        foreach (var 条目 in 封包.条目)
        {
            var 尾部字节数 = 条目.解码数据.Length - 主体字节数;
            if (尾部字节数 < 0 || !期望尾部分布.Any(分布 => 分布.字节数 == 尾部字节数))
            {
                return 失败(
                    封包,
                    条目.零基条目号,
                    $"条目长度{条目.解码数据.Length}不能解释为{帧数}帧{帧宽}×{帧高}图片和允许的原始尾部。");
            }

            尾部统计[尾部字节数] = 尾部统计.GetValueOrDefault(尾部字节数) + 1;
            结果.Add(
                new 分帧索引色资源(
                    条目.零基条目号,
                    用途,
                    帧宽,
                    帧高,
                    帧数,
                    条目.解码数据[..主体字节数].ToArray(),
                    条目.解码数据[主体字节数..].ToArray()));
        }

        foreach (var 期望 in 期望尾部分布)
        {
            if (尾部统计.GetValueOrDefault(期望.字节数) != 期望.条目数)
            {
                return 失败(
                    封包,
                    null,
                    $"{期望文件名}的{期望.字节数}字节尾部条目数应为{期望.条目数}，实际为{尾部统计.GetValueOrDefault(期望.字节数)}。");
            }
        }

        return new 导入结果<IReadOnlyList<分帧索引色资源>>(结果, []);
    }

    private static 导入问题? 核对封包(LS封包 封包, string 期望文件名, int 期望条目数)
    {
        ArgumentNullException.ThrowIfNull(封包);
        if (!string.Equals(Path.GetFileName(封包.原文件相对路径), 期望文件名, StringComparison.OrdinalIgnoreCase)
            || 封包.条目.Count != 期望条目数)
        {
            return new 导入问题(
                导入问题代码.不支持的文件格式,
                导入问题级别.错误,
                "转换LS图片",
                $"需要{期望文件名}的{期望条目数}个条目。",
                new 导入位置(封包.原文件相对路径),
                $"文件={Path.GetFileName(封包.原文件相对路径)}, 条目={封包.条目.Count}",
                $"文件={期望文件名}, 条目={期望条目数}",
                处理建议: "先通过当前MOD的LS版本门，再调用对应图片导入器。");
        }

        return null;
    }

    private static 导入结果<IReadOnlyList<分帧索引色资源>> 长度失败(
        LS封包 封包,
        int 条目号,
        int 实际字节数,
        int 期望字节数) =>
        失败(封包, 条目号, $"条目长度应为{期望字节数}字节，实际为{实际字节数}字节。");

    private static 导入结果<IReadOnlyList<分帧索引色资源>> 失败(
        LS封包 封包,
        int? 条目号,
        string 说明) =>
        new(
            null,
            [
                new 导入问题(
                    导入问题代码.已知记录长度不符,
                    导入问题级别.错误,
                    "转换LS图片",
                    说明,
                    new 导入位置(封包.原文件相对路径, 条目号),
                    处理建议: "停止转换当前文件；保留原条目，禁止裁切、补零或猜帧数。"),
            ]);

    private sealed record 尾部分布(int 字节数, int 条目数);
}
