using 引擎.核心.模组;
using 引擎.数据.当前版本;

namespace 引擎.核心.状态;

public static class 游戏状态核对器
{
    public static void 核对(游戏状态 状态, 只读模组包 模组)
    {
        ArgumentNullException.ThrowIfNull(状态);
        ArgumentNullException.ThrowIfNull(模组);
        核对身份(状态.身份与版本, 模组.身份);
        要求(
            状态.全局剧情.布尔变量.Length == 新游戏状态工厂.布尔变量数,
            "全局剧情.布尔变量",
            $"长度{新游戏状态工厂.布尔变量数}",
            $"长度{状态.全局剧情.布尔变量.Length}");
        要求(
            状态.全局剧情.整数变量.Length == 新游戏状态工厂.局部整数变量数,
            "全局剧情.整数变量",
            $"长度{新游戏状态工厂.局部整数变量数}",
            $"长度{状态.全局剧情.整数变量.Length}");
        核对人物(状态, 模组);
        核对背包(状态);
        核对剧本(状态.剧本解释器, 模组);
        核对等待(状态.剧本解释器);
        核对R场景(状态.R剧情场景, 模组);
        核对界面和音频(状态);
        核对单挑和战场(状态, 模组);
        核对随机数(状态.随机数);
        要求(
            状态.游戏时钟.累计兼容时间格 >= 0,
            "游戏时钟.累计兼容时间格",
            "大于等于0",
            状态.游戏时钟.累计兼容时间格.ToString(System.Globalization.CultureInfo.InvariantCulture));
        要求(
            状态.游戏时钟.当前帧剩余微秒 >= 0,
            "游戏时钟.当前帧剩余微秒",
            "大于等于0",
            状态.游戏时钟.当前帧剩余微秒.ToString(System.Globalization.CultureInfo.InvariantCulture));
        foreach (var 等待 in 状态.游戏时钟.等待任务)
        {
            要求(
                等待.任务ID != Guid.Empty && 等待.剩余兼容时间格 >= 0,
                $"游戏时钟.等待任务[{等待.任务ID}]",
                "非空任务ID且剩余时间非负",
                $"{等待.任务ID}/{等待.剩余兼容时间格}");
        }
    }

    public static void 核对可保存边界(游戏状态 状态)
    {
        要求(
            状态.错误与诊断.可以继续运行,
            "错误与诊断.可以继续运行",
            "true",
            "false");

        // 剧本等待、R人物移动、单挑回合、玩家动作选择、敌方两人之间
        // 和战中事件等待都已经是游戏核心状态的一部分。存档必须原样保存它们，
        // 不能因为旧版本只会保存“完全空闲”状态而拒绝这些正式恢复点。
    }

    private static void 核对身份(身份与版本状态 状态, 只读模组包身份 模组)
    {
        要求(
            状态.存档格式主版本 == 新游戏状态工厂.存档格式主版本,
            "身份与版本.存档格式主版本",
            新游戏状态工厂.存档格式主版本.ToString(System.Globalization.CultureInfo.InvariantCulture),
            状态.存档格式主版本.ToString(System.Globalization.CultureInfo.InvariantCulture));
        要求(
            状态.存档格式次版本 <= 新游戏状态工厂.存档格式次版本,
            "身份与版本.存档格式次版本",
            $"不大于{新游戏状态工厂.存档格式次版本}",
            状态.存档格式次版本.ToString(System.Globalization.CultureInfo.InvariantCulture));
        // 读档器会在确认兼容规则版本相同以后，把旧转换包的来源身份接管为
        // 当前转换包。这里不再把补收画面、音效造成的包摘要变化当成坏档。
        要求相等("身份与版本.兼容规则版本", 模组.兼容规则版本, 状态.兼容规则版本);
        要求(
            状态.本局ID != Guid.Empty,
            "身份与版本.本局ID",
            "非空GUID",
            状态.本局ID.ToString());
        要求(
            状态.状态代次 >= 0,
            "身份与版本.状态代次",
            "大于等于0",
            状态.状态代次.ToString(System.Globalization.CultureInfo.InvariantCulture));
    }

    private static void 核对人物(游戏状态 状态, 只读模组包 模组)
    {
        var 人物 = 状态.队伍与人物.人物;
        要求(
            人物.Count == 模组.DATA.人物.Count,
            "队伍与人物.人物",
            $"长度{模组.DATA.人物.Count}",
            $"长度{人物.Count}");
        要求(
            人物.Select(项 => 项.静态人物号).Distinct().Count() == 人物.Count,
            "队伍与人物.人物.静态人物号",
            "全部唯一",
            "存在重复");
        foreach (var 当前 in 人物)
        {
            要求范围(
                $"队伍与人物.人物[{当前.静态人物号}].静态人物号",
                当前.静态人物号,
                0,
                模组.DATA.人物.Count - 1);
            要求范围($"队伍与人物.人物[{当前.静态人物号}].等级", 当前.等级, 0, 255);
            要求范围($"队伍与人物.人物[{当前.静态人物号}].经验", 当前.经验, 0, int.MaxValue);
            要求范围($"队伍与人物.人物[{当前.静态人物号}].长期HP", 当前.长期HP, 0, uint.MaxValue);
            要求范围($"队伍与人物.人物[{当前.静态人物号}].长期MP", 当前.长期MP, 0, byte.MaxValue);
            要求范围($"队伍与人物.人物[{当前.静态人物号}].SP", 当前.SP, 0, byte.MaxValue);
            要求范围($"队伍与人物.人物[{当前.静态人物号}].撤退数", 当前.撤退数, 0, byte.MaxValue);
            要求(
                当前.五维功勋 is { Count: 5 },
                $"队伍与人物.人物[{当前.静态人物号}].五维功勋",
                "长度5",
                当前.五维功勋 is null ? "null" : $"长度{当前.五维功勋.Count}");
            if (当前.五维功勋 is not null)
            {
                for (var 位置 = 0; 位置 < 当前.五维功勋.Count; 位置 += 1)
                {
                    要求范围(
                        $"队伍与人物.人物[{当前.静态人物号}].五维功勋[{位置}]",
                        当前.五维功勋[位置],
                        0,
                        ushort.MaxValue);
                }
            }
            要求(
                当前.五维剧情修正WORD is { Count: 5 },
                $"队伍与人物.人物[{当前.静态人物号}].五维剧情修正WORD",
                "长度5",
                当前.五维剧情修正WORD is null ? "null" : $"长度{当前.五维剧情修正WORD.Count}");
            if (当前.五维剧情修正WORD is not null)
            {
                for (var 位置 = 0; 位置 < 当前.五维剧情修正WORD.Count; 位置 += 1)
                {
                    要求范围(
                        $"队伍与人物.人物[{当前.静态人物号}].五维剧情修正WORD[{位置}]",
                        当前.五维剧情修正WORD[位置],
                        0,
                        ushort.MaxValue);
                }
            }
            核对装备($"队伍与人物.人物[{当前.静态人物号}].武器", 当前.武器);
            核对装备($"队伍与人物.人物[{当前.静态人物号}].防具", 当前.防具);
            核对装备($"队伍与人物.人物[{当前.静态人物号}].辅助", 当前.辅助);
        }

        要求(
            状态.队伍与人物.当前队伍人物号.Distinct().Count()
            == 状态.队伍与人物.当前队伍人物号.Count,
            "队伍与人物.当前队伍人物号",
            "全部唯一",
            "存在重复");
        foreach (var 人物号 in 状态.队伍与人物.当前队伍人物号)
        {
            要求范围("队伍与人物.当前队伍人物号", 人物号, 0, 人物.Count - 1);
            要求(
                人物[人物号].加入状态 == 人物加入状态.已加入,
                $"队伍与人物.人物[{人物号}].加入状态",
                "已加入",
                人物[人物号].加入状态.ToString());
        }
    }

    private static void 核对装备(string 路径, 装备运行状态 装备)
    {
        if (装备.物品号 is not null)
        {
            要求范围($"{路径}.物品号", 装备.物品号.Value, 0, 511);
        }

        要求范围($"{路径}.等级", 装备.等级, 0, 255);
        要求范围($"{路径}.经验", 装备.经验, 0, int.MaxValue);
    }

    private static void 核对背包(游戏状态 状态)
    {
        要求范围("背包和金钱.金钱", 状态.背包和金钱.金钱, 0, int.MaxValue);
        要求(
            状态.背包和金钱.物品.Select(项 => 项.物品号).Distinct().Count()
            == 状态.背包和金钱.物品.Count,
            "背包和金钱.物品",
            "物品号唯一",
            "存在重复物品号");
        foreach (var 物品 in 状态.背包和金钱.物品)
        {
            要求范围($"背包和金钱.物品[{物品.物品号}].物品号", 物品.物品号, 0, 511);
            要求范围($"背包和金钱.物品[{物品.物品号}].数量", 物品.数量, 0, int.MaxValue);
        }

        要求(
            状态.背包和金钱.装备实例.Select(项 => 项.实例ID).Distinct().Count()
            == 状态.背包和金钱.装备实例.Count,
            "背包和金钱.装备实例",
            "实例ID唯一",
            "存在重复实例ID");
    }

    private static void 核对剧本(剧本解释器状态 状态, 只读模组包 模组)
    {
        var 剧本 = 模组.取得剧本(状态.剧本文件);
        var 原文件 = 模组.清单.原始文件.SingleOrDefault(
            项 => string.Equals(项.相对路径, 状态.剧本文件, StringComparison.OrdinalIgnoreCase));
        要求(
            原文件 is not null,
            "剧本解释器.剧本文件",
            "MOD包原始文件清单中存在",
            状态.剧本文件);
        要求相等("剧本解释器.原文件SHA256", 原文件!.SHA256, 状态.原文件SHA256);
        var 命令 = 遍历命令(剧本).SingleOrDefault(
            当前 => 当前.全局序号 == 状态.当前命令全局序号);
        要求(
            命令 is not null,
            "剧本解释器.当前命令全局序号",
            "剧本中存在",
            状态.当前命令全局序号.ToString(System.Globalization.CultureInfo.InvariantCulture));
        要求(
            命令!.文件内偏移 == 状态.当前命令原文件偏移,
            "剧本解释器.当前命令原文件偏移",
            命令.文件内偏移.ToString(System.Globalization.CultureInfo.InvariantCulture),
            状态.当前命令原文件偏移.ToString(System.Globalization.CultureInfo.InvariantCulture));
        要求范围("剧本解释器.场景号", 状态.场景号, 1, 剧本.场景.Count);
        var 场景 = 剧本.场景[状态.场景号 - 1];
        要求范围("剧本解释器.段号", 状态.段号, 1, 场景.段.Count);
        要求范围("剧本解释器.本轮命令保护计数", 状态.本轮命令保护计数, 0, 1_000_000);
    }

    private static void 核对等待(剧本解释器状态 状态)
    {
        if (状态.等待类型 == 剧本等待类型.无)
        {
            要求(
                状态.等待任务ID is null && 状态.等待数据 is null,
                "剧本解释器.等待任务",
                "等待类型为无时任务ID和数据均为空",
                $"{状态.等待任务ID}/{状态.等待数据 is not null}");
        }
        else
        {
            要求(
                状态.等待任务ID is not null
                && 状态.等待任务ID != Guid.Empty
                && 状态.等待数据 is not null,
                "剧本解释器.等待任务",
                "等待类型非无时有任务ID和等待数据",
                $"{状态.等待任务ID}/{状态.等待数据 is not null}");
            if (状态.等待数据 is { } 等待数据)
            {
                要求范围(
                    "剧本解释器.等待数据.路径位置",
                    等待数据.路径位置,
                    0,
                    Math.Max(0, 等待数据.路径.Count - 1));
                要求范围(
                    "剧本解释器.等待数据.路径子格像素",
                    等待数据.路径子格像素,
                    0,
                    47);
            }
        }
    }

    private static void 核对R场景(R剧情场景状态 状态, 只读模组包 模组)
    {
        要求范围(
            "R剧情场景.事件扫描下一段",
            状态.事件扫描下一段,
            1,
            int.MaxValue);
        要求(
            状态.事件扫描中 || 状态.事件扫描下一段 == 1,
            "R剧情场景.事件扫描",
            "没有扫描时下一段归一为1",
            $"{状态.事件扫描中}/{状态.事件扫描下一段}");
        要求(
            状态.对象.Select(对象 => 对象.对象ID).Distinct().Count() == 状态.对象.Count,
            "R剧情场景.对象",
            "对象ID唯一",
            "存在重复对象ID");
        foreach (var 对象 in 状态.对象)
        {
            要求范围(
                $"R剧情场景.对象[{对象.对象ID}].静态人物号",
                对象.静态人物号,
                0,
                模组.DATA.人物.Count - 1);
        }

        var 对象ID = 状态.对象.Select(对象 => 对象.对象ID).ToHashSet();
        foreach (var 任务 in 状态.移动任务)
        {
            要求(
                任务.任务ID != Guid.Empty && 对象ID.Contains(任务.对象ID),
                $"R剧情场景.移动任务[{任务.任务ID}]",
                "任务ID非空且对象存在",
                $"{任务.任务ID}/{任务.对象ID}");
            要求范围(
                $"R剧情场景.移动任务[{任务.任务ID}].当前路径位置",
                任务.当前路径位置,
                0,
                Math.Max(0, 任务.路径.Count));
        }
    }

    private static void 核对界面和音频(游戏状态 状态)
    {
        要求范围("界面与输入.菜单层级", 状态.界面与输入.菜单层级, 0, int.MaxValue);
        要求范围("界面与输入.逐字文字位置", 状态.界面与输入.逐字文字位置, 0, int.MaxValue);
        要求范围("音频.音乐音量", 状态.音频.音乐音量, 0, 1);
        要求范围("音频.音效音量", 状态.音频.音效音量, 0, 1);
        if (状态.音频.背景音乐Track号 is not null)
        {
            要求范围("音频.背景音乐Track号", 状态.音频.背景音乐Track号.Value, 2, 64);
        }

        if (状态.音频.当前WAV编号 is not null)
        {
            var 编号 = 状态.音频.当前WAV编号.Value;
            要求(
                编号 is >= 0 and <= 99 or >= 100 and <= 136 or >= 200 and <= 208,
                "音频.当前WAV编号",
                "0至99、100至136或200至208",
                编号.ToString(System.Globalization.CultureInfo.InvariantCulture));
        }
    }

    private static void 核对单挑和战场(游戏状态 状态, 只读模组包 模组)
    {
        if (状态.单挑.进行中)
        {
            要求(
                状态.单挑.实例ID is not null
                && 状态.单挑.实例ID != Guid.Empty
                && 状态.单挑.我方人物号 is not null
                && 状态.单挑.敌方人物号 is not null,
                "单挑",
                "进行中时实例和双方人物完整",
                "存在空字段");
            要求范围("单挑.当前回合", 状态.单挑.当前回合, 1, 10);
            要求范围("单挑.我方HP", 状态.单挑.我方HP, 0, 255);
            要求范围("单挑.敌方HP", 状态.单挑.敌方HP, 0, 255);
            要求范围("单挑.我方内力", 状态.单挑.我方内力, 0, 5);
            要求范围("单挑.敌方内力", 状态.单挑.敌方内力, 0, 5);
            要求范围("单挑.敌方连续防守次数", 状态.单挑.敌方连续防守次数, 0, 3);
            if (状态.单挑.上次我方选择 is not null)
            {
                要求范围("单挑.上次我方选择", 状态.单挑.上次我方选择.Value, 0, 3);
            }

            if (状态.单挑.上次敌方选择 is not null)
            {
                要求范围("单挑.上次敌方选择", 状态.单挑.上次敌方选择.Value, 0, 3);
            }

            if (状态.单挑.结果码 is not null)
            {
                要求范围("单挑.结果码", 状态.单挑.结果码.Value, 0, 2);
            }
        }

        if (!状态.战场.进行中)
        {
            要求(
                状态.战场.实例ID is null && 状态.战场.单位.Count == 0,
                "战场",
                "未进行时实例为空且没有单位",
                $"{状态.战场.实例ID}/{状态.战场.单位.Count}");
            要求(
                状态.战场.动作收尾 is null,
                "战场.动作收尾",
                "战场结束时没有未完成的动作收尾",
                状态.战场.动作收尾?.ToString() ?? "null");
            要求(
                状态.战场.原版地图占用表.Count == 0
                && 状态.战场.原版当前战场对象人物号 is null,
                "战场.原版占用状态",
                "战场结束时占用表为空且没有当前战场对象",
                $"占用{状态.战场.原版地图占用表.Count}/对象{状态.战场.原版当前战场对象人物号}");
            return;
        }

        要求(
            状态.战场.原版地图占用表.Count == 1600,
            "战场.原版地图占用表",
            "恰好1600字节",
            $"{状态.战场.原版地图占用表.Count}字节");
        要求(
            状态.战场.原版地图占用表.All(值 => 值 <= 114 || 值 == byte.MaxValue),
            "战场.原版地图占用表",
            "每格是记录号0至114或0xFF",
            "存在非法记录号");

        if (状态.战场.动作收尾 is { } 动作收尾)
        {
            要求(
                状态.战场.事件扫描中
                == (动作收尾.阶段 != 战场动作收尾阶段.等待自动离场表现),
                "战场.动作收尾",
                "只有等待自动离场表现时暂停S事件扫描",
                $"{动作收尾}/{状态.战场.事件扫描中}");
            要求范围(
                "战场.动作收尾.自动离场轮次",
                动作收尾.自动离场轮次,
                0,
                115);
            要求(
                动作收尾.阶段 != 战场动作收尾阶段.首次S事件扫描
                || 动作收尾.自动离场轮次 == 0,
                "战场.动作收尾.首次扫描",
                "首次S事件扫描尚未发生自动离场",
                动作收尾.ToString());
        }

        要求(
            状态.战场.实例ID is not null && 状态.战场.实例ID != Guid.Empty,
            "战场.实例ID",
            "非空GUID",
            状态.战场.实例ID?.ToString() ?? "null");
        要求(
            状态.战场.单位.Select(单位 => 单位.记录号).Distinct().Count()
            == 状态.战场.单位.Count,
            "战场.单位.记录号",
            "全部唯一",
            "存在重复");
        foreach (var 单位 in 状态.战场.单位)
        {
            要求范围($"战场.单位[{单位.记录号}].静态人物号", 单位.静态人物号, 0, 模组.DATA.人物.Count - 1);
            要求范围($"战场.单位[{单位.记录号}].MP", 单位.MP, 0, 65535);
            var 共享SP = 人物共享SP规则.读取(状态, 单位);
            要求(
                单位.SP == 共享SP,
                $"战场.单位[{单位.记录号}].SP",
                $"人物{单位.静态人物号}共享SP {共享SP}",
                单位.SP.ToString(System.Globalization.CultureInfo.InvariantCulture));
            if (单位.AI目标记录号 is int AI目标记录号)
            {
                要求范围(
                    $"战场.单位[{单位.记录号}].AI目标记录号",
                    AI目标记录号,
                    0,
                    114);
            }
            要求(
                单位.原版行动序号 <= 114
                || 单位.原版行动序号 is 0x75 or byte.MaxValue,
                $"战场.单位[{单位.记录号}].原版行动序号",
                "0至114、0x75或0xFF",
                单位.原版行动序号.ToString(System.Globalization.CultureInfo.InvariantCulture));
        }


        var 正常行动序号 = 状态.战场.单位
            .Where(项 => 项.原版行动序号 <= 114)
            .Select(项 => 项.原版行动序号)
            .ToArray();
        要求(
            正常行动序号.Distinct().Count() == 正常行动序号.Length,
            "战场.单位.原版行动序号",
            "正常行动序号全部唯一",
            "存在重复");
        要求范围(
            "战场.敌方行动调度.当前行动序号",
            状态.战场.敌方行动调度.当前行动序号,
            0,
            115);
        要求范围(
            "战场.敌方行动调度.扫描遍次",
            状态.战场.敌方行动调度.扫描遍次,
            0,
            1);
        if (状态.战场.敌方行动调度.已生成)
        {
            要求(
                状态.战场.当前阵营 == 战场阵营.敌军,
                "战场.敌方行动调度",
                "只在敌方阶段保持已生成状态",
                状态.战场.当前阵营.ToString());
        }
    }

    private static void 核对随机数(随机数状态 状态)
    {
        要求(
            状态.当前回合概率表.Length == 200,
            "随机数.当前回合概率表",
            "长度200",
            $"长度{状态.当前回合概率表.Length}");
        要求(
            状态.当前回合概率表.All(值 => 值 is >= 0 and <= 100),
            "随机数.当前回合概率表",
            "每项0至100",
            "存在越界值");
        要求范围("随机数.我方表位置", 状态.我方表位置, 0, 99);
        要求范围("随机数.敌方表位置", 状态.敌方表位置, 0, 99);
        要求(
            状态.随机消耗序号 >= 0,
            "随机数.随机消耗序号",
            "大于等于0",
            状态.随机消耗序号.ToString(System.Globalization.CultureInfo.InvariantCulture));
    }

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

    private static void 要求范围(string 路径, int 值, int 最小, int 最大) =>
        要求(
            值 >= 最小 && 值 <= 最大,
            路径,
            $"{最小}至{最大}",
            值.ToString(System.Globalization.CultureInfo.InvariantCulture));

    private static void 要求范围(string 路径, long 值, long 最小, long 最大) =>
        要求(
            值 >= 最小 && 值 <= 最大,
            路径,
            $"{最小}至{最大}",
            值.ToString(System.Globalization.CultureInfo.InvariantCulture));

    private static void 要求范围(string 路径, float 值, float 最小, float 最大) =>
        要求(
            值 >= 最小 && 值 <= 最大,
            路径,
            $"{最小}至{最大}",
            值.ToString(System.Globalization.CultureInfo.InvariantCulture));

    private static void 要求相等(string 路径, string 期望, string 实际) =>
        要求(string.Equals(期望, 实际, StringComparison.Ordinal), 路径, 期望, 实际);

    private static void 要求(bool 条件, string 路径, string 期望, string 实际)
    {
        if (!条件)
        {
            throw new 游戏状态核对异常(路径, 期望, 实际);
        }
    }
}

public sealed class 游戏状态核对异常(
    string 字段路径,
    string 期望值,
    string 实际值)
    : InvalidOperationException($"字段 {字段路径} = {实际值}；允许值是{期望值}。")
{
    public string 字段路径 { get; } = 字段路径;
    public string 期望值 { get; } = 期望值;
    public string 实际值 { get; } = 实际值;
}
