using 引擎.核心.模组;
using 引擎.核心.状态;
using 引擎.数据.当前版本;
using 引擎.战斗;

namespace 引擎.剧本;

/// <summary>
/// 原版0x00492F90部署暂存区及0x0043BB06正式记录生成规则。
/// 剧本部署命令只写暂存区；正式单位、人物长期值和地图占用在实现化时一次建立。
/// </summary>
public static class 原版部署记录生成规则
{
    public const int 我军暂存起始槽 = 0;
    public const int 我军暂存结束槽 = 15;
    public const int 友军暂存起始槽 = 16;
    public const int 友军暂存结束槽 = 35;
    public const int 敌军暂存起始槽 = 35;
    public const int 敌军暂存结束槽 = 114;

    public static IReadOnlyList<原版战场部署暂存记录> 覆盖暂存槽(
        IReadOnlyList<原版战场部署暂存记录> 原表,
        int 暂存槽号,
        原版战场部署暂存记录? 新记录)
    {
        ArgumentNullException.ThrowIfNull(原表);
        if (暂存槽号 is < 我军暂存起始槽 or > 敌军暂存结束槽)
        {
            throw new ArgumentOutOfRangeException(nameof(暂存槽号));
        }

        var 新表 = 原表.Where(项 => 项.暂存槽号 != 暂存槽号).ToList();
        if (新记录 is not null)
        {
            if (新记录.暂存槽号 != 暂存槽号)
            {
                throw new InvalidOperationException(
                    $"部署暂存记录自报槽{新记录.暂存槽号}，不能写入槽{暂存槽号}。");
            }
            新表.Add(新记录);
        }

        return 新表.OrderBy(项 => 项.暂存槽号).ToArray();
    }

    public static 游戏状态 实现化(游戏状态 状态, 只读模组包 模组)
    {
        ArgumentNullException.ThrowIfNull(状态);
        ArgumentNullException.ThrowIfNull(模组);

        var 战斗常量 = 模组.读取已核对Json<当前版本战斗常量>(
            "数据/当前版本战斗常量.json");
        if (!string.Equals(
                战斗常量.协议,
                当前版本战斗常量表.协议,
                StringComparison.Ordinal))
        {
            throw new InvalidDataException("当前版本战斗常量协议不匹配。");
        }

        var 暂存 = 状态.战场.原版部署暂存表
            .OrderBy(项 => 项.暂存槽号)
            .ToArray();
        核对暂存表(暂存);
        var 单位 = new Dictionary<int, 战场单位状态>();
        var 人物 = 状态.队伍与人物.人物.ToArray();
        var 下一我军记录号 = 0;
        var 下一友军记录号 = 16;
        var 下一敌军记录号 = 35;
        var 地图 = 第一阶段战场地图.读取(模组, 状态.战场.地图号);
        IReadOnlyList<byte> 占用表 = 原版战场占用表规则.建立空表();

        foreach (var 记录 in 暂存)
        {
            if (记录.静态人物号 < 0 || 记录.静态人物号 >= 人物.Length)
            {
                throw new InvalidDataException(
                    $"部署暂存槽{记录.暂存槽号}引用了不存在的人物{记录.静态人物号}。");
            }
            var 正式记录号 = 记录.原版阵营分类 switch
            {
                0 => 下一我军记录号++,
                1 => 下一友军记录号++,
                _ => 下一敌军记录号++,
            };
            if (正式记录号 > 114)
            {
                throw new InvalidDataException(
                    $"部署暂存槽{记录.暂存槽号}生成了越界战场记录{正式记录号}。");
            }

            var 已加入友军 = 记录.原版阵营分类 == 1
                && 人物[记录.静态人物号].加入状态 == 人物加入状态.已加入;
            var 复用人物状态 = 记录.原版阵营分类 == 0 || 已加入友军;
            var 当前人物 = 复用人物状态
                ? 人物[记录.静态人物号]
                : 按部署完整重载人物(
                    人物[记录.静态人物号],
                    模组,
                    记录,
                    记录.原版冻结部署等级 ?? throw new InvalidDataException(
                        $"部署暂存槽{记录.暂存槽号}缺少命令时冻结的最终等级。"));

            var 新单位 = 建立单位(
                状态,
                模组,
                当前人物,
                记录,
                正式记录号,
                跳过部署AI: 复用人物状态);
            if (!复用人物状态)
            {
                var 覆盖后 = 应用部署装备(模组, 新单位, 记录);
                新单位 = 覆盖后.单位;
                当前人物 = 当前人物 with
                {
                    武器 = 覆盖后.武器,
                    防具 = 覆盖后.防具,
                    辅助 = 覆盖后.辅助,
                };
            }
            人物[记录.静态人物号] = 当前人物;

            // 友军与敌军使用独立的正式记录号计数器，极端脚本会让两者都
            // 写到记录35。原版正式数组后写覆盖，但前一条的人物初始化和占格
            // 已经发生；重置记录活动类型后不会清旧格，因此旧格仍残留记录35。
            if (记录.隐藏)
            {
                // 0x442B03的隐藏分支在写坐标以前返回；清零后的正式记录
                // 保持(0,0)，请求坐标只属于部署暂存记录。
                新单位 = 新单位 with { 坐标 = new 坐标(0, 0) };
            }
            else
            {
                var 落点 = new 原版最近可用格规则(模组).查找(
                    地图,
                    占用表,
                    记录.坐标,
                    新单位);
                if (落点 == new 坐标(byte.MaxValue, byte.MaxValue))
                {
                    throw new InvalidOperationException(
                        $"部署暂存槽{记录.暂存槽号}没有可用落点；原版将返回(255,255)，新引擎停止。 ");
                }
                新单位 = 新单位 with { 坐标 = 落点 };
                占用表 = 原版战场占用表规则.写入(
                    占用表,
                    地图.宽,
                    地图.高,
                    落点,
                    正式记录号,
                    新单位.原版活动类型);
            }

            // 0x43BB06每建立一条物理槽就立即调用0x459D8B。目标人物只在
            // 此刻已经存在且活动非0的正式记录中扫描，绝不回看后续部署槽。
            单位[正式记录号] = 新单位;
            if (!复用人物状态)
            {
                单位[正式记录号] = 应用逐槽部署AI(单位, 新单位, 记录);
            }
        }

        var 已解析单位 = 单位.Values.OrderBy(项 => 项.记录号).ToArray();

        var 临时 = 状态.战场.临时全局值.ToList();
        var 主将人物号 = 取命名值(临时, "敌方主将人物号", -1);
        var 主将 = 已解析单位.FirstOrDefault(项 => 项.静态人物号 == 主将人物号);
        if (主将 is not null)
        {
            写命名值(临时, "敌军主将记录号", 主将.记录号);
        }

        return 状态 with
        {
            队伍与人物 = 状态.队伍与人物 with { 人物 = 人物 },
            战场 = 状态.战场 with
            {
                单位 = 已解析单位,
                原版地图占用表 = 占用表,
                临时全局值 = 临时,
            },
        };
    }

    private static 战场单位状态 建立单位(
        游戏状态 状态,
        只读模组包 模组,
        人物运行状态 人物,
        原版战场部署暂存记录 部署,
        int 记录号,
        bool 跳过部署AI)
    {
        if (部署.静态人物号 < 0 || 部署.静态人物号 >= 状态.队伍与人物.人物.Count)
        {
            throw new InvalidDataException(
                $"部署暂存槽{部署.暂存槽号}引用了不存在的人物{部署.静态人物号}。");
        }

        var 规则阵营 = 战场阵营关系.取得规则阵营(
            部署.原版阵营分类,
            状态.全局剧情.敌军援军互相攻击值);
        var 是我军 = 部署.原版阵营分类 == 0;
        var 长期能力 = Enumerable.Range(0, 5)
            .Select(位置 => 人物长期能力计算器.读取人物长期值(人物, 位置))
            .Select((值, 位置) => new 命名整数状态(
                $"{人物长期能力计算器.状态名称前缀}{位置}",
                值))
            .Concat(Enumerable.Range(0, 5).Select(位置 =>
                new 命名整数状态(
                    $"{人物长期能力计算器.成长状态名称前缀}{位置}",
                    人物长期能力计算器.计算原版部署每级成长(
                        模组.DATA.人物[人物.静态人物号],
                        原版重复职业进阶与装备复核规则.读取运行时职业(
                            模组,
                            人物.职业号),
                        位置))))
            .ToArray();

        return new 战场单位状态(
            记录号,
            部署.静态人物号,
            规则阵营,
            部署.坐标,
            部署.朝向,
            true,
            unchecked((ushort)人物.长期HP),
            unchecked((byte)人物.长期MP),
            是我军,
            人物.职业号,
            人物.等级,
            人物.武器.物品号 ?? -1,
            人物.防具.物品号 ?? -1,
            人物.辅助.物品号 ?? -1,
            $"原脚本方针{部署.原版AI活动类型}",
            null,
            null,
            0,
            人物.SP,
            人物.经验,
            长期能力,
            人物.武器.等级,
            人物.武器.经验,
            人物.防具.等级,
            人物.防具.经验,
            人物.辅助.等级,
            人物.辅助.经验,
            部署.隐藏,
            人物.已学招式.Select(项 => 项.招式号).Distinct().ToArray(),
            原版活动类型: (byte)(部署.隐藏 ? 1 : 2),
            原版阵营分类: 部署.原版阵营分类,
            原版AI分类: (byte)(跳过部署AI ? 7 : 0),
            原版兵种级别: 部署.原版兵种级别);
    }

    public static int 计算部署命令等级基准(游戏状态 状态)
    {
        var 玩家平均等级 = 计算出战人物最高四名平均等级(状态);
        var 全局修正 = unchecked((sbyte)(byte)取命名值(
            状态.战场.临时全局值,
            "敌方等级加成",
            0));
        var 截断基准 = unchecked((sbyte)(byte)(玩家平均等级 + 全局修正));
        return 截断基准 <= 0 ? 1 : 截断基准;
    }

    public static byte 计算冻结部署等级(
        int 冻结等级基准,
        int 记录等级修正,
        byte 原版阵营分类) =>
        checked((byte)Math.Clamp(
            冻结等级基准 + 记录等级修正,
            1,
            原版阵营分类 == 1 ? 99 : 110));

    private static 人物运行状态 按部署完整重载人物(
        人物运行状态 原人物,
        只读模组包 模组,
        原版战场部署暂存记录 部署,
        int 等级)
    {
        var 静态人物 = 模组.DATA.人物[部署.静态人物号];
        var 最终职业号 = 计算部署最终职业号(
            模组,
            静态人物.职业号,
            部署.原版兵种级别,
            等级,
            部署.原始人物代码);
        var 最终职业 = 原版重复职业进阶与装备复核规则.读取运行时职业(
            模组,
            最终职业号);
        var 剧情状态 = 原人物.专属剧情状态
            .Where(项 => !项.名称.StartsWith("人物属性:", StringComparison.Ordinal))
            .Concat(Enumerable.Range(0, 5).Select(位置 => new 命名整数状态(
                $"人物属性:{位置}",
                Math.Min(
                    9999,
                    人物长期能力计算器.计算原版部署正常值(
                        静态人物,
                        最终职业,
                        等级,
                        位置)))))
            .ToArray();

        return 原人物 with
        {
            加入状态 = 人物加入状态.未加入,
            姓名 = 静态人物.姓名,
            等级 = 等级,
            经验 = 静态人物.初始经验,
            职业号 = 最终职业号,
            职业等级 = 0,
            武力 = 静态人物.武力,
            统帅 = 静态人物.统帅,
            智力 = 静态人物.智力,
            敏捷 = 静态人物.敏捷,
            士气 = 静态人物.士气,
            长期HP = 计算部署长期HP(静态人物.初始HP, 等级, 最终职业.HP成长),
            长期MP = 计算部署长期MP(静态人物.初始MP, 等级, 最终职业.MP成长),
            已学招式 = [],
            武器 = 建立DATA装备(
                模组,
                静态人物.初始武器号,
                静态人物.初始级别),
            防具 = 建立DATA装备(
                模组,
                静态人物.初始防具号,
                静态人物.初始级别),
            辅助 = 建立DATA装备(
                模组,
                静态人物.初始辅助物品号,
                静态人物.初始级别),
            专属剧情状态 = 剧情状态,
            撤退数 = 0,
        };
    }

    internal static int 计算部署长期HP(int 初始HP, int 等级, int 成长) =>
        Math.Min(ushort.MaxValue, Math.Min(500, 初始HP) + 等级 * 成长);

    internal static int 计算部署长期MP(int 初始MP, int 等级, int 成长) =>
        Math.Min(byte.MaxValue, Math.Min(250, 初始MP) + 等级 * 成长);

    internal static int 计算部署最终职业号(
        只读模组包 模组,
        int 初始职业号,
        byte 兵种级别,
        int 等级,
        int 原始人物代码)
    {
        var 进阶数 = 兵种级别 switch
        {
            1 when 等级 >= 60 => 1,
            2 when 等级 >= 120 => 2,
            2 when 等级 >= 60 => 1,
            _ => 0,
        };
        // 0x4428B5的短跳目标按机器码是0x4428E4：普通人物码(<0x400)
        // 直接保留部署记录里的兵种级别并进入进阶分派，并非跳过进阶。
        // >=0x400才会从扩展人物表覆盖兵种级别；当前导入格式尚无这类人物生产者。
        if (进阶数 == 0 || 初始职业号 > 59)
        {
            return 初始职业号;
        }

        var 初始兵种系 = 当前版本装备与商店规则.详细职业转兵种系(初始职业号);
        for (var 当前进阶数 = 进阶数; 当前进阶数 >= 1; 当前进阶数 -= 1)
        {
            var 候选 = 初始职业号 + 当前进阶数;
            if (候选 < 模组.DATA.职业详细.Count
                && 当前版本装备与商店规则.详细职业转兵种系(候选) == 初始兵种系)
            {
                return 候选;
            }
        }
        return 初始职业号;
    }

    private static 装备运行状态 建立DATA装备(
        只读模组包 模组,
        byte 物品号,
        int 人物等级) =>
        物品号 == byte.MaxValue
            ? 当前版本装备生成规则.空槽()
            : 当前版本装备生成规则.建立指定装备(
                模组.DATA.基础物品[物品号],
                人物等级,
                0);

    private static (战场单位状态 单位, 装备运行状态 武器, 装备运行状态 防具, 装备运行状态 辅助)
        应用部署装备(
            只读模组包 模组,
            战场单位状态 单位,
            原版战场部署暂存记录 部署)
    {
        var 武器原始 = 部署.武器覆盖 ?? new 原版部署装备原始覆盖(0, 1);
        var 防具原始 = 部署.防具覆盖 ?? new 原版部署装备原始覆盖(0, 1);
        var 辅助原始 = 部署.辅助覆盖 ?? new 原版部署装备原始覆盖(0, byte.MaxValue);
        var 武器 = 应用0x48槽位(
            模组,
            单位,
            装备槽位.武器,
            武器原始.装备代码,
            武器原始.等级代码);
        var 防具 = 应用0x48槽位(
            模组,
            单位,
            装备槽位.防具,
            防具原始.装备代码,
            防具原始.等级代码);
        var 辅助 = 应用0x48槽位(
            模组,
            单位,
            装备槽位.辅助,
            辅助原始.装备代码,
            辅助原始.等级代码);
        return (
            单位 with
            {
                武器号 = 武器.物品号 ?? -1,
                武器等级 = 武器.等级,
                武器经验 = 武器.经验,
                防具号 = 防具.物品号 ?? -1,
                防具等级 = 防具.等级,
                防具经验 = 防具.经验,
                辅助号 = 辅助.物品号 ?? -1,
                辅助等级 = 辅助.等级,
                辅助经验 = 辅助.经验,
            },
            武器,
            防具,
            辅助);
    }

    public static 装备运行状态 应用0x48槽位(
        只读模组包 模组,
        战场单位状态 单位,
        装备槽位 槽位,
        int 装备代码,
        int 等级编码)
    {
        var 原版装备代码 = unchecked((byte)装备代码);
        var 原槽位 = 槽位 switch
        {
            装备槽位.武器 => new 装备运行状态(
                单位.武器号 < 0 ? null : 单位.武器号,
                单位.武器等级,
                单位.武器经验),
            装备槽位.防具 => new 装备运行状态(
                单位.防具号 < 0 ? null : 单位.防具号,
                单位.防具等级,
                单位.防具经验),
            装备槽位.辅助 => new 装备运行状态(
                单位.辅助号 < 0 ? null : 单位.辅助号,
                单位.辅助等级,
                单位.辅助经验),
            _ => throw new ArgumentOutOfRangeException(nameof(槽位)),
        };
        // 0x4429A5..0x4429B9：raw FF或68以上直接返回，不能交给
        // EEX编号转换器猜测成另一件装备。
        if (原版装备代码 >= 0x68)
        {
            return 原槽位;
        }
        if (原版装备代码 == 0)
        {
            return 当前版本装备生成规则.生成默认装备(
                模组.DATA,
                原版重复职业进阶与装备复核规则.读取运行时职业(
                    模组,
                    单位.职业号),
                单位.等级,
                槽位,
                false,
                原槽位);
        }
        if (原版装备代码 == 1)
        {
            return 当前版本装备生成规则.空槽();
        }

        var 物品号 = 第一阶段EEX装备编号.转换(
            模组.物品,
            (int)槽位,
            原版装备代码,
            原槽位.物品号 ?? -1);
        return 当前版本装备生成规则.建立指定装备(
            模组.物品[物品号],
            单位.等级,
            等级编码 is -1 or ushort.MaxValue ? 0 : 等级编码);
    }

    private static 战场单位状态 应用逐槽部署AI(
        IReadOnlyDictionary<int, 战场单位状态> 已建立单位,
        战场单位状态 单位,
        原版战场部署暂存记录 部署)
    {
        if (部署.原版AI活动类型 > 6)
        {
            return 单位;
        }

        var 目标记录号 = 部署.原版AI活动类型 is 3 or 5
            && 部署.AI目标静态人物号 is ushort 目标人物
            ? 已建立单位.Values
                .Where(项 => 项.原版活动类型 != 0 && 项.静态人物号 == 目标人物)
                .OrderBy(项 => 项.记录号)
                .Select(项 => (int?)项.记录号)
                .FirstOrDefault()
            : null;
        return 单位 with
        {
            原版AI分类 = 部署.原版AI活动类型 switch
            {
                0 => 3,
                1 => 1,
                2 => 2,
                3 or 4 => 0,
                5 or 6 => 4,
                _ => 单位.原版AI分类,
            },
            AI目标记录号 = 目标记录号,
            AI目标坐标 = 部署.原版AI活动类型 is 4 or 6
                ? 部署.AI目标坐标
                : null,
        };
    }

    public static 原版战场部署暂存记录? 查找正式记录来源(
        IReadOnlyList<原版战场部署暂存记录> 暂存,
        int 正式记录号)
    {
        var 来源 = new Dictionary<int, 原版战场部署暂存记录>();
        var 下一我军 = 0;
        var 下一友军 = 16;
        var 下一敌军 = 35;
        foreach (var 记录 in 暂存.OrderBy(项 => 项.暂存槽号))
        {
            var 记录号 = 记录.原版阵营分类 switch
            {
                0 => 下一我军++,
                1 => 下一友军++,
                _ => 下一敌军++,
            };
            来源[记录号] = 记录;
        }
        return 来源.GetValueOrDefault(正式记录号);
    }

    private static int 计算出战人物最高四名平均等级(游戏状态 状态)
    {
        // 0x41885A读取完整出战选择结果，按等级降序后只平均最高四人。
        // 它不读取部署暂存槽，因此后排高等级人物同样参与基准计算。
        var 最高等级 = 状态.队伍与人物.当前队伍人物号
            .Select(编号 => 状态.队伍与人物.人物[编号].等级)
            .OrderByDescending(等级 => 等级)
            .Take(4)
            .ToArray();
        if (最高等级.Length == 0)
        {
            // 原版随后以人数为除数；空出战表不是可继续运行的合法输入。
            throw new InvalidDataException("当前出战人物为空，无法按0x41885A计算最高四人平均等级。");
        }

        return 最高等级.Sum() / 最高等级.Length;
    }

    private static void 核对暂存表(IReadOnlyList<原版战场部署暂存记录> 暂存)
    {
        var 重复 = 暂存.GroupBy(项 => 项.暂存槽号).FirstOrDefault(组 => 组.Count() != 1);
        if (重复 is not null)
        {
            throw new InvalidDataException($"原版部署暂存槽{重复.Key}存在{重复.Count()}条记录。");
        }
        foreach (var 记录 in 暂存)
        {
            if (记录.暂存槽号 is < 我军暂存起始槽 or > 敌军暂存结束槽)
            {
                throw new InvalidDataException($"原版部署暂存槽{记录.暂存槽号}越界。");
            }
            var 槽位阵营合法 = 记录.暂存槽号 switch
            {
                <= 我军暂存结束槽 => 记录.原版阵营分类 == 0,
                < 敌军暂存起始槽 => 记录.原版阵营分类 == 1,
                友军暂存结束槽 => 记录.原版阵营分类 >= 1,
                _ => 记录.原版阵营分类 >= 2,
            };
            if (!槽位阵营合法)
            {
                throw new InvalidDataException(
                    $"原版部署暂存槽{记录.暂存槽号}不能保存阵营分类{记录.原版阵营分类}。");
            }
        }
    }

    private static int 取命名值(IReadOnlyList<命名整数状态> 列表, string 名称, int 默认值) =>
        列表.LastOrDefault(项 => string.Equals(项.名称, 名称, StringComparison.Ordinal))?.值 ?? 默认值;

    private static void 写命名值(List<命名整数状态> 列表, string 名称, int 值)
    {
        列表.RemoveAll(项 => string.Equals(项.名称, 名称, StringComparison.Ordinal));
        列表.Add(new 命名整数状态(名称, 值));
    }
}
