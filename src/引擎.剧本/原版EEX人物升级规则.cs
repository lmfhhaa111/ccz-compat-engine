using 引擎.核心.模组;
using 引擎.核心.状态;
using 引擎.数据.当前版本;
using 引擎.战斗;

namespace 引擎.剧本;

/// <summary>
/// EEX 0x39、0x00414B62和0x004073BC的规则投影。
/// 静态人物记录是长期成长真相，战场单位只同步它在当前战斗中可见的投影。
/// </summary>
public static class 原版EEX人物升级规则
{
    public static 游戏状态 执行(
        游戏状态 状态,
        只读模组包 模组,
        int 人物号,
        int 升级数原值,
        int 规则模式4087,
        int 成长重建模式4094)
    {
        if (人物号 < 0 || 人物号 >= 状态.队伍与人物.人物.Count)
        {
            throw new InvalidOperationException(
                $"EEX 0x39得到人物号{人物号}，原版会直接越界寻址，新引擎已停止以避免伪造结果。");
        }

        var 人物 = 状态.队伍与人物.人物.ToArray();
        var 原人物 = 人物[人物号];
        var 静态人物 = 模组.DATA.人物[人物号];
        var 目标内部人物号 = 取得内部人物号(静态人物);
        var 单位 = 状态.战场.单位.ToArray();
        var 战场记录位置 = 状态.战场.进行中
            ? 查找第一条战场记录(
                单位,
                模组.DATA,
                目标内部人物号,
                unchecked((byte)规则模式4087) != 0)
            : -1;

        var 原特殊效果 = new 当前版本特殊效果规则(模组);
        var 升级前满HP = 战场记录位置 >= 0
            && 单位[战场记录位置].HP
                == 原特殊效果.计算最大HP(单位[战场记录位置], 原人物);

        var 新人物 = 执行长期成长(
            原人物,
            静态人物,
            原版重复职业进阶与装备复核规则.读取运行时职业(模组, 原人物.职业号),
            unchecked((byte)升级数原值),
            unchecked((byte)成长重建模式4094) != 0);
        人物[人物号] = 新人物;

        for (var i = 0; i < 单位.Length; i += 1)
        {
            if (单位[i].静态人物号 != 人物号)
            {
                continue;
            }

            var 临时 = 单位[i].临时状态.ToList();
            for (var 位置 = 0; 位置 < 5; 位置 += 1)
            {
                写命名值(
                    临时,
                    $"{人物长期能力计算器.状态名称前缀}{位置}",
                    人物长期能力计算器.读取人物长期值(新人物, 位置));
            }

            单位[i] = 单位[i] with
            {
                等级 = 新人物.等级,
                经验 = 新人物.经验,
                临时状态 = 临时,
            };
        }

        if (战场记录位置 >= 0 && 升级前满HP)
        {
            var 目标 = 单位[战场记录位置];
            单位[战场记录位置] = 目标 with
            {
                HP = 原特殊效果.计算最大HP(目标, 新人物),
                MP = 原特殊效果.计算最大MP(目标, 新人物),
            };
        }

        return 状态 with
        {
            队伍与人物 = 状态.队伍与人物 with { 人物 = 人物 },
            战场 = 状态.战场 with { 单位 = 单位 },
        };
    }

    internal static 人物运行状态 执行长期成长(
        人物运行状态 原人物,
        DATA人物 静态人物,
        DATA职业详细 职业,
        byte 原版升级数,
        bool 重建前五项)
    {
        var 内部人物号 = unchecked((uint)取得内部人物号(静态人物));
        var 残留升级数 = (内部人物号 & 0xFFFF_FF00U) | 原版升级数;
        var 残留原等级 = (内部人物号 & 0xFFFF_FF00U) | unchecked((byte)原人物.等级);
        var 实际升级数 = 原版升级数;
        if (unchecked(255U - 残留升级数) < 残留原等级)
        {
            实际升级数 = unchecked((byte)(255U - 残留原等级));
        }

        var 新等级 = unchecked((byte)(unchecked((byte)原人物.等级) + 实际升级数));
        var 循环次数 = unchecked((sbyte)实际升级数) > 0 ? 实际升级数 : 0;
        var 专属 = 原人物.专属剧情状态.ToList();

        for (var 位置 = 0; 位置 < 5; 位置 += 1)
        {
            var 原值 = 人物长期能力计算器.读取人物长期值(原人物, 位置);
            if (循环次数 == 0)
            {
                continue;
            }

            var 每级成长 = 计算每级成长(原人物, 职业, 位置);
            var 新值 = 重建前五项
                ? 计算重建长期值(原人物, 职业, 位置, 新等级)
                : Math.Min(9999, checked(原值 + 循环次数 * 每级成长));
            写命名值(专属, $"人物属性:{位置}", 新值);
        }

        var 新HP = 循环次数 == 0
            ? unchecked((uint)原人物.长期HP)
            : Math.Min(
                ushort.MaxValue,
                unchecked((uint)原人物.长期HP + (uint)循环次数 * 职业.HP成长));
        var 新MP = 循环次数 == 0
            ? unchecked((byte)原人物.长期MP)
            : Math.Min(
                byte.MaxValue,
                unchecked((byte)原人物.长期MP + 循环次数 * 职业.MP成长));

        return 原人物 with
        {
            等级 = 新等级,
            经验 = 新等级 >= 99 ? byte.MaxValue : 原人物.经验,
            长期HP = 新HP,
            长期MP = 新MP,
            专属剧情状态 = 专属,
        };
    }

    private static int 查找第一条战场记录(
        战场单位状态[] 单位,
        DATA字段表 数据,
        int 内部人物号,
        bool 跳过我军记录区)
    {
        for (var 当前记录号 = 0; 当前记录号 < 115; 当前记录号 += 1)
        {
            if (跳过我军记录区 && 当前记录号 == 1)
            {
                当前记录号 = 35;
            }

            var 位置 = Array.FindIndex(单位, 项 => 项.记录号 == 当前记录号);
            if (位置 < 0 || 单位[位置].原版活动类型 == 0)
            {
                continue;
            }

            var 人物号 = 单位[位置].静态人物号;
            if (人物号 >= 0
                && 人物号 < 数据.人物.Count
                && 取得内部人物号(数据.人物[人物号]) == 内部人物号)
            {
                return 位置;
            }
        }

        return -1;
    }

    private static int 计算重建长期值(
        人物运行状态 人物,
        DATA职业详细 职业,
        int 位置,
        int 新等级)
    {
        var 当前基础值 = 读取当前基础值(人物, 位置);
        var 每级成长 = 计算每级成长(人物, 职业, 位置);
        var 修正WORD = 人物.五维剧情修正WORD.Count == 5
            ? 人物.五维剧情修正WORD[位置]
            : throw new InvalidDataException("人物缺少0x508000五维剧情修正WORD。");
        var 原版WORD相加 = unchecked((ushort)(
            当前基础值
            + 新等级 * 每级成长
            + 修正WORD));
        return Math.Min(9999, (int)原版WORD相加);
    }

    private static int 计算每级成长(
        人物运行状态 人物,
        DATA职业详细 职业,
        int 位置)
    {
        // 0x4072F2用JL对基础BYTE做有符号档位比较；0x80..0xFF
        // 会当成负数并落在最低资质档，不是最高档。
        var 基础值 = unchecked((sbyte)(byte)读取当前基础值(人物, 位置));
        var 资质档 = 基础值 switch
        {
            < 35 => 1,
            < 40 => 2,
            < 45 => 3,
            < 50 => 4,
            _ => 5,
        };
        return unchecked((byte)(职业.五项能力成长等级[位置] + 资质档)) >> 1;
    }

    private static int 读取当前基础值(人物运行状态 人物, int 位置) =>
        位置 switch
        {
            0 => 人物.武力,
            1 => 人物.统帅,
            2 => 人物.智力,
            3 => 人物.敏捷,
            4 => 人物.士气,
            _ => throw new ArgumentOutOfRangeException(nameof(位置)),
        };

    private static int 取得内部人物号(DATA人物 人物)
        // DATA.E5的32字节记录从姓名开始，不是运行时0x4CEA00的72字节人物记录。
        // 运行记录word0的低12位由人物表索引建立，因此这里必须用人物号，
        // 不能把DATA姓名前两字节误当成内部ID。
        => 人物.人物号 & 0x0FFF;

    private static void 写命名值(List<命名整数状态> 列表, string 名称, int 值)
    {
        var 位置 = 列表.FindIndex(项 => 项.名称 == 名称);
        if (位置 >= 0)
        {
            列表[位置] = 列表[位置] with { 值 = 值 };
        }
        else
        {
            列表.Add(new 命名整数状态(名称, 值));
        }
    }
}
