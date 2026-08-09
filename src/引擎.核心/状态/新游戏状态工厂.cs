using 引擎.核心.模组;
using 引擎.数据;
using 引擎.数据.当前版本;

namespace 引擎.核心.状态;

public static class 新游戏状态工厂
{
    public const int 存档格式主版本 = 1;
    public const int 存档格式次版本 = 19;
    public const int 布尔变量数 = 2048;
    public const int 局部布尔变量数 = 256;
    public const int 局部整数变量数 = 320;

    public static 游戏状态 建立(
        只读模组包 模组,
        Guid 本局ID,
        DateTimeOffset 建立时间)
    {
        ArgumentNullException.ThrowIfNull(模组);
        if (本局ID == Guid.Empty)
        {
            throw new ArgumentException("本局ID不能是空GUID。", nameof(本局ID));
        }

        var R00 = 模组.取得剧本("R_00.EEX");
        var 第一条命令 = 遍历命令(R00).First();
        var R00摘要 = 模组.清单.原始文件.Single(
            项 => string.Equals(项.相对路径, "R_00.EEX", StringComparison.OrdinalIgnoreCase)).SHA256;
        var 战斗常量 = 模组.读取已核对Json<当前版本战斗常量>(
            "数据/当前版本战斗常量.json");
        if (!string.Equals(
                战斗常量.协议,
                当前版本战斗常量表.协议,
                StringComparison.Ordinal))
        {
            throw new InvalidDataException("当前版本战斗常量协议不匹配。");
        }
        var 五维修正 = 战斗常量.人物初始五维修正.ToDictionary(
            项 => 项.人物号,
            项 => 项.五项修正);
        var 人物 = 模组.DATA.人物
            .OrderBy(项 => 项.人物号)
            .Select(项 => 建立人物(
                项,
                模组.DATA.职业详细[项.职业号],
                模组.DATA,
                五维修正.GetValueOrDefault(项.人物号)))
            .ToArray();
        var 状态 = new 游戏状态(
            new 身份与版本状态(
                存档格式主版本,
                存档格式次版本,
                引擎版本.当前版本,
                模组.身份.MOD包摘要,
                模组.身份.原始文件清单摘要,
                模组.身份.兼容规则版本,
                本局ID,
                建立时间,
                0),
            new 游戏时钟状态(
                0,
                0,
                运行速度模式.正常,
                []),
            new 全局剧情状态(
                new bool[布尔变量数],
                new int[局部整数变量数],
                [],
                0,
                null,
                0,
                0,
                0,
                []),
            new 队伍与人物状态(
                [],
                人物),
            new 背包和金钱状态(
                0,
                [],
                []),
            new 剧本解释器状态(
                true,
                剧本类别.R剧情,
                R00.文件,
                R00摘要,
                1,
                1,
                [],
                第一条命令.全局序号,
                第一条命令.文件内偏移,
                [],
                0,
                "开始新游戏",
                剧本等待类型.无,
                null,
                null,
                null,
                0),
            new R剧情场景状态(
                R背景类别.未设置,
                0,
                0,
                "",
                [],
                false,
                0,
                [],
                [],
                false,
                1),
            new 界面与输入状态(
                [new 界面层状态("剧情", 0, 0, [])],
                new 坐标(0, 0),
                0,
                null,
                0,
                0,
                0,
                true),
            new 音频逻辑状态(
                null,
                0,
                false,
                null,
                音效播放模式.无,
                0,
                0,
                0,
                1,
                1),
            new 单挑状态(
                false,
                null,
                null,
                null,
                0,
                0,
                0,
                0,
                0,
                0,
                0,
                0,
                0,
                null,
                null,
                "未开始",
                null,
                0,
                0),
            new 战场状态(
                false,
                null,
                0,
                "",
                0,
                战场阵营.我军,
                "未开始",
                0,
                0,
                "",
                战斗结果.未结束,
                false,
                false,
                [],
                [],
                null,
                [],
                null,
                0,
                null,
                null,
                0,
                false,
                1,
                "无",
                0,
                []),
            new 随机数状态(
                0,
                new int[200],
                0,
                0,
                战场阵营.我军,
                0,
                null,
                0,
                null),
            new 错误与诊断状态(
                true,
                null,
                null,
                null,
                null,
                null,
                0));
        状态 = 状态 with
        {
            战场 = 状态.战场 with
            {
                原版回合阶段 = 0,
                战场回合阶段S = null,
                总循环继续点 = null,
                野球拳续执行状态 = null,
            },
        };
        游戏状态核对器.核对(状态, 模组);
        return 状态;
    }

    private static 人物运行状态 建立人物(
        DATA人物 人物,
        DATA职业详细 职业,
        DATA字段表 数据,
        IReadOnlyList<int>? 五维修正) =>
        new(
            人物.人物号,
            人物加入状态.未加入,
            人物.姓名,
            人物.初始级别,
            人物.初始经验,
            人物.职业号,
            0,
            人物.武力,
            人物.统帅,
            人物.智力,
            人物.敏捷,
            人物.士气,
            Math.Min(ushort.MaxValue, 人物.初始HP + 人物.初始级别 * 职业.HP成长),
            Math.Min(ushort.MaxValue, 人物.初始MP + 人物.初始级别 * 职业.MP成长),
            [],
            建立DATA装备(数据, 人物.初始武器号, 人物.初始级别),
            建立DATA装备(数据, 人物.初始防具号, 人物.初始级别),
            建立DATA装备(数据, 人物.初始辅助物品号, 人物.初始级别),
            Enumerable.Range(0, 5)
                .Select(位置 => new 命名整数状态(
                    $"人物属性:{位置}",
                    人物长期能力计算器.计算正常值(
                        人物,
                        职业,
                        人物.初始级别,
                        位置)
                    + (五维修正 is not null && 位置 < 五维修正.Count
                        ? 五维修正[位置]
                        : 0)))
                .ToArray())
        {
            // 0x0044EE89只允许人物号0..102读0x508000。
            // 大于102的常量项只用于还原初始最终值，不是可重建修正。
            五维剧情修正WORD = 人物.人物号 <= 102 && 五维修正 is not null
                ? 五维修正.Select(值 => (int)unchecked((ushort)值)).ToArray()
                : [0, 0, 0, 0, 0],
        };

    private static 装备运行状态 建立DATA装备(
        DATA字段表 数据,
        byte 物品号,
        int 人物等级) =>
        物品号 == byte.MaxValue
            ? 当前版本装备生成规则.空槽()
            : 当前版本装备生成规则.建立指定装备(
                数据.基础物品[物品号],
                人物等级,
                0);

    private static IEnumerable<EEX命令> 遍历命令(EEX剧本 剧本)
    {
        foreach (var 场景 in 剧本.场景)
        {
            foreach (var 段 in 场景.段)
            {
                foreach (var 命令 in 遍历命令(段.命令))
                {
                    yield return 命令;
                }
            }
        }
    }

    private static IEnumerable<EEX命令> 遍历命令(IEnumerable<EEX命令> 命令)
    {
        foreach (var 当前 in 命令)
        {
            yield return 当前;
            if (当前.子块 is null)
            {
                continue;
            }

            foreach (var 子命令 in 遍历命令(当前.子块.命令))
            {
                yield return 子命令;
            }
        }
    }
}
