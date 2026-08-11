using 引擎.数据.当前版本;

namespace 引擎.核心.状态;

public static class 人物长期能力计算器
{
    public const string 状态名称前缀 = "长期能力:";
    public const string 成长状态名称前缀 = "长期成长:";

    public static int 计算每级成长(
        DATA人物 人物,
        DATA职业详细 职业,
        int 能力位置)
    {
        if (能力位置 is < 0 or > 4)
        {
            throw new ArgumentOutOfRangeException(nameof(能力位置));
        }

        var 基本值 = 能力位置 switch
        {
            0 => 人物.武力,
            1 => 人物.统帅,
            2 => 人物.智力,
            3 => 人物.敏捷,
            4 => 人物.士气,
            _ => throw new ArgumentOutOfRangeException(nameof(能力位置)),
        };
        var 人物资质档 = 基本值 switch
        {
            < 35 => 1,
            < 40 => 2,
            < 45 => 3,
            < 50 => 4,
            _ => 5,
        };
        var 职业成长档 = 职业.五项能力成长等级[能力位置];
        if (职业成长档 is < 1 or > 5)
        {
            throw new InvalidDataException(
                $"职业{职业.职业号}的第{能力位置}项成长档{职业成长档}不在1至5。");
        }

        return (人物资质档 + 职业成长档) / 2;
    }

    /// <summary>
    /// 按原版0x442890部署链计算每级成长。部署读取的是运行时职业记录中的
    /// 原始BYTE，不套用编辑数据的1至5校验；相加后同样按BYTE回绕再右移一位。
    /// </summary>
    public static int 计算原版部署每级成长(
        DATA人物 人物,
        DATA职业详细 职业,
        int 能力位置)
    {
        if (能力位置 is < 0 or > 4)
        {
            throw new ArgumentOutOfRangeException(nameof(能力位置));
        }

        var 基本值 = 能力位置 switch
        {
            0 => 人物.武力,
            1 => 人物.统帅,
            2 => 人物.智力,
            3 => 人物.敏捷,
            4 => 人物.士气,
            _ => throw new ArgumentOutOfRangeException(nameof(能力位置)),
        };
        var 人物资质档 = 基本值 switch
        {
            < 35 => 1,
            < 40 => 2,
            < 45 => 3,
            < 50 => 4,
            _ => 5,
        };
        var 职业成长字节 = 职业.五项能力成长等级[能力位置];
        return unchecked((byte)(人物资质档 + 职业成长字节)) >> 1;
    }

    public static int 计算正常值(
        DATA人物 人物,
        DATA职业详细 职业,
        int 等级,
        int 能力位置)
    {
        if (能力位置 is < 0 or > 4)
        {
            throw new ArgumentOutOfRangeException(nameof(能力位置));
        }

        var 基本值 = 能力位置 switch
        {
            0 => 人物.武力,
            1 => 人物.统帅,
            2 => 人物.智力,
            3 => 人物.敏捷,
            4 => 人物.士气,
            _ => throw new ArgumentOutOfRangeException(nameof(能力位置)),
        };

        return Math.Max(
            0,
            基本值 + Math.Max(0, 等级) * 计算每级成长(人物, 职业, 能力位置));
    }

    public static int 计算原版部署正常值(
        DATA人物 人物,
        DATA职业详细 职业,
        int 等级,
        int 能力位置)
    {
        if (能力位置 is < 0 or > 4)
        {
            throw new ArgumentOutOfRangeException(nameof(能力位置));
        }

        var 基本值 = 能力位置 switch
        {
            0 => 人物.武力,
            1 => 人物.统帅,
            2 => 人物.智力,
            3 => 人物.敏捷,
            4 => 人物.士气,
            _ => throw new ArgumentOutOfRangeException(nameof(能力位置)),
        };
        return Math.Max(
            0,
            基本值 + Math.Max(0, 等级) * 计算原版部署每级成长(人物, 职业, 能力位置));
    }

    public static int 读取人物长期值(人物运行状态 人物, int 能力位置)
    {
        var 名称 = $"人物属性:{能力位置}";
        return 人物.专属剧情状态.FirstOrDefault(项 => 项.名称 == 名称)?.值
            ?? throw new InvalidDataException($"人物{人物.静态人物号}缺少{nameof(人物运行状态)}中的{nameof(人物运行状态.专属剧情状态)}字段“{名称}”。");
    }
}
