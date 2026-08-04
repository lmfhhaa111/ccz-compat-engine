using System.Buffers.Binary;
using System.Text;
using 引擎.数据.当前版本;
using 引擎.数据.导入诊断;

namespace 引擎.导入.当前版本;

public static class 新金庸EEX导入器
{
    private static readonly IReadOnlyDictionary<int, 指令规格> 第一阶段指令 = new Dictionary<int, 指令规格>
    {
        [0x00] = new("事件结束", false, []),
        [0x01] = new("子事件设定", false, []),
        [0x02] = new("内部信息", true, [0x05]),
        [0x03] = new("else", true, []),
        [0x04] = new("询问测试", true, [0x26]),
        [0x05] = new("变量测试", true, [0x35, 0x35]),
        [0x06] = new("我军出场限制", false, [0x2E, 0x04, 0x38, 0x38, 0x38, 0x38, 0x38, 0x39, 0x39, 0x39, 0x39, 0x39]),
        [0x07] = new("出战测试", true, []),
        [0x08] = new("菜单处理", false, [0x2E]),
        [0x09] = new("延时", false, [0x04]),
        [0x0A] = new("初始化局部变量", false, []),
        [0x0B] = new("变量赋值", false, [0x04, 0x27]),
        [0x0C] = new("结束Section", false, []),
        [0x0D] = new("结束Scene", false, []),
        [0x0E] = new("战斗失败", false, []),
        [0x11] = new("剧本跳转", false, [0x37]),
        [0x12] = new("选择框", true, [0x05, 0x02]),
        [0x13] = new("case", true, [0x04]),
        [0x14] = new("对话", false, [0x05]),
        [0x16] = new("信息", false, [0x05]),
        [0x17] = new("场所名", false, [0x05]),
        [0x18] = new("事件名称设定", false, [0x05]),
        [0x19] = new("胜利条件", false, [0x05]),
        [0x1A] = new("显示胜利条件", false, [0x05]),
        [0x1C] = new("绘图", false, []),
        [0x1D] = new("调色板设定", false, []),
        [0x1E] = new("武将重绘", false, []),
        [0x20] = new("武将头像状态设置", false, [0x4A]),
        [0x23] = new("音效", false, [0x1E, 0x04]),
        [0x24] = new("CD音轨", false, [0x09]),
        [0x25] = new("武将进入指定地点测试", true, [0x02, 0x04, 0x04]),
        [0x27] = new("背景显示", false, [0x2D, 0x0C, 0x1A, 0x1C, 0x15]),
        [0x28] = new("自由R启动指令", false, [0x36]),
        [0x2C] = new("地图文字显示", false, [0x05, 0x26, 0x26, 0x26]),
        [0x2D] = new("武将点击测试", true, [0x02]),
        [0x2E] = new("武将相邻测试", true, [0x02, 0x02, 0x26]),
        [0x2F] = new("清除人物", false, []),
        [0x30] = new("武将出现", false, [0x02, 0x04, 0x04, 0x2B, 0x0D]),
        [0x31] = new("武将消失", false, [0x2C, 0x02, 0x04, 0x04, 0x04, 0x04, 0x03]),
        [0x32] = new("武将移动", false, [0x40, 0x02, 0x04, 0x04, 0x04, 0x2B]),
        [0x33] = new("武将转向", false, [0x02, 0x0D, 0x2B]),
        [0x34] = new("武将动作", false, [0x02, 0x0D]),
        [0x36] = new("武将状态测试", true, [0x02, 0x23, 0x04, 0x24]),
        [0x37] = new("钱、章节编号、忠奸测试", true, [0x28, 0x04, 0x24]),
        [0x38] = new("武将能力设定", false, [0x02, 0x23, 0x34, 0x04]),
        [0x3A] = new("钱、章节编号、忠奸设置", false, [0x28, 0x34, 0x04]),
        [0x3B] = new("武将加入", false, [0x02, 0x0E, 0x3E]),
        [0x3C] = new("武将加入测试", true, [0x02, 0x0E, 0x3A]),
        [0x3D] = new("获得物品", false, [0x17, 0x49, 0x26, 0x02]),
        [0x3E] = new("加入装备设定", false, [0x02, 0x3B, 0x49, 0x3C, 0x49, 0x3D]),
        [0x41] = new("战场人数测试", true, [0x03, 0x04, 0x24, 0x3F, 0x04, 0x04, 0x04, 0x04]),
        [0x42] = new("战斗胜利测试", true, []),
        [0x43] = new("战斗失败测试", true, []),
        [0x44] = new("战斗初始化", false, []),
        [0x45] = new("战场全局变量", false, [0x26, 0x26, 0x04, 0x3E, 0x32, 0x02, 0x32, 0x02, 0x47, 0x22]),
        [0x46] = new("友军出场设定", false, [0x02, 0x26, 0x04, 0x04, 0x2B, 0x3E, 0x45, 0x07, 0x02, 0x04, 0x04], 20),
        [0x47] = new("敌军出场设定", false, [0x02, 0x26, 0x26, 0x04, 0x04, 0x2B, 0x3E, 0x45, 0x07, 0x02, 0x04, 0x04], 80),
        [0x48] = new("敌方装备设定", false, [0x02, 0x3B, 0x49, 0x3C, 0x49, 0x3D]),
        [0x49] = new("战斗结束", false, []),
        [0x4A] = new("我军出场强制设定", false, [0x04, 0x38, 0x38, 0x38, 0x38, 0x38, 0x39, 0x39, 0x39, 0x39, 0x39]),
        [0x4B] = new("我军出场设定", false, [0x04, 0x04, 0x04, 0x2B, 0x26]),
        [0x4D] = new("武将状态变更", false, [0x41, 0x02, 0x04, 0x04, 0x04, 0x04, 0x04, 0x03, 0x2F, 0x18, 0x30, 0x04, 0x04]),
        [0x4F] = new("战场转向设置", false, [0x02, 0x02, 0x2B, 0x26, 0x26, 0x26]),
        [0x50] = new("战场动作设定", false, [0x02, 0x46, 0x26, 0x26]),
        [0x51] = new("战场恢复行动权", false, []),
        [0x52] = new("兵种改变", false, [0x02, 0x03]),
        [0x53] = new("战场撤退", false, [0x2C, 0x02, 0x04, 0x04, 0x04, 0x04, 0x03, 0x26]),
        [0x59] = new("战利品", false, [0x04, 0x17, 0x49, 0x17, 0x49, 0x17, 0x49, 0x26]),
        [0x5A] = new("战场操作开始", false, []),
        [0x5C] = new("战场高亮人物", false, [0x02]),
        [0x60] = new("单挑武将出场", false, [0x26, 0x05, 0x4C]),
        [0x61] = new("单挑胜负显示", false, []),
        [0x67] = new("章名", false, [0x04, 0x05]),
        [0x68] = new("单挑开始", false, [0x02, 0x02, 0x4F]),
        [0x69] = new("旁白", false, [0x05]),
        [0x6E] = new("概率测试", true, [0x04]),
        [0x72] = new("信息传送", false, [0x04, 0x05]),
        [0x77] = new("变量运算", false, [0x51, 0x04, 0x53, 0x52, 0x04]),
        [0x78] = new("整型变量赋值", false, [0x04, 0x54, 0x02, 0x55]),
        [0x79] = new("变量测试", true, [0x52, 0x04, 0x56, 0x52, 0x04]),
        [0x0F] = new("结局设定", false, [0x12]),
        [0x10] = new("许子将指导", false, []),
        [0x15] = new("对话2", false, [0x02, 0x02, 0x05]),
        [0x1B] = new("撤退信息是否显示设定", false, [0x02, 0x27]),
        [0x1F] = new("地图视点切换", false, [0x04, 0x04]),
        [0x21] = new("战场物体添加", false, [0x04, 0x04, 0x10, 0x26, 0x26]),
        [0x22] = new("动画", false, [0x1B]),
        [0x26] = new("武将进入指定区域测试", true, [0x02, 0x04, 0x04, 0x04, 0x04]),
        [0x29] = new("地图头像显示", false, [0x02, 0x04, 0x04]),
        [0x2A] = new("地图头像移动", false, [0x02, 0x04, 0x04]),
        [0x2B] = new("地图头像消失", false, [0x02]),
        [0x35] = new("武将形象改变", false, [0x02, 0x13]),
        [0x39] = new("武将等级提升", false, [0x02, 0x04]),
        [0x3F] = new("回合测试", true, [0x04, 0x24]),
        [0x40] = new("行动方测试", true, [0x48]),
        [0x4C] = new("隐藏武将出现", false, [0x40, 0x02, 0x04]),
        [0x4E] = new("武将方针变更", false, [0x2C, 0x02, 0x04, 0x04, 0x04, 0x04, 0x03, 0x07, 0x02, 0x04, 0x04]),
        [0x54] = new("战场撤退确认", false, []),
        [0x55] = new("战场复活", false, [0x40, 0x02, 0x04, 0x04, 0x04, 0x2B]),
        [0x56] = new("天气类别设定", false, [0x47]),
        [0x57] = new("当前天气设定", false, [0x22]),
        [0x58] = new("战场障碍设定", false, [0x42, 0x43, 0x44, 0x04, 0x04, 0x26, 0x26]),
        [0x5B] = new("战场高亮区域", false, [0x04, 0x04, 0x04, 0x04, 0x26]),
        [0x5D] = new("回合上限设定", false, [0x34, 0x04]),
        [0x5E] = new("武将不同测试", true, [0x02, 0x02]),
        [0x5F] = new("单挑结束", false, []),
        [0x62] = new("单挑阵亡", false, [0x26]),
        [0x63] = new("单挑对话", false, [0x26, 0x05, 0x26]),
        [0x64] = new("单挑动作", false, [0x26, 0x4C]),
        [0x65] = new("单挑攻击1", false, [0x26, 0x4D, 0x26]),
        [0x66] = new("单挑攻击2", false, [0x26, 0x4E, 0x26]),
        [0x6A] = new("Game Over指令", false, []),
        [0x6B] = new("法术", false, [0x04, 0x04, 0x4B, 0x26]),
        [0x6C] = new("武将能力复制", false, [0x02, 0x02]),
        [0x6D] = new("相对复活或移动", false, [0x40, 0x02, 0x04, 0x02, 0x04, 0x04, 0x2B, 0x26]),
        [0x6F] = new("丢弃物品", true, [0x17]),
        [0x70] = new("能力选择复制", false, [0x02, 0x02, 0x04]),
        [0x71] = new("特效请求", false, [0x04]),
        [0x73] = new("人物五围和测试", true, [0x02, 0x04, 0x24, 0x26, 0x26, 0x26, 0x26, 0x26]),
        [0x74] = new("开/禁存档", true, [0x26]),
        [0x75] = new("S特殊形象指定", false, [0x02, 0x50]),
        [0x76] = new("无条件跳转", false, [0x04]),
        [0x7A] = new("对话3", true, [0x05]),
        [0x7B] = new("信息传送测试", false, [0x04, 0x05]),
    };

    private static readonly int[] 第一阶段指令号 = 第一阶段指令.Keys.Order().ToArray();

    static 新金庸EEX导入器()
    {
        Encoding.RegisterProvider(CodePagesEncodingProvider.Instance);
    }

    public static 导入结果<EEX剧本> 尝试导入(string 文件名, byte[] 数据)
    {
        ArgumentNullException.ThrowIfNull(数据);
        try
        {
            return new 导入结果<EEX剧本>(解析(文件名, 数据), []);
        }
        catch (EEX解析异常 异常)
        {
            return new 导入结果<EEX剧本>(
                null,
                [
                    new 导入问题(
                        异常.未知指令
                            ? 导入问题代码.未知EEX指令
                            : 导入问题代码.不支持的文件格式,
                        导入问题级别.错误,
                        "导入EEX剧本",
                        异常.Message,
                        new 导入位置(
                            文件相对路径: 文件名,
                            文件内偏移: 异常.偏移,
                            剧本命令位置: 异常.命令序号),
                        处理建议: "停止当前导入；核对原文件、指令参数布局和块长度，禁止跳过坏命令。"),
                ]);
        }
    }

    public static IReadOnlyCollection<int> 第一阶段已知指令号 => 第一阶段指令号;

    private static EEX剧本 解析(string 文件名, byte[] 数据)
    {
        if (数据.Length < 14 || !数据.AsSpan(0, 4).SequenceEqual("EEX\0"u8))
        {
            throw 错误("文件头不是EEX\\0。", 0);
        }

        var 第一场景偏移 = 读有符号32(数据, 10, -1);
        if (第一场景偏移 < 14
            || 第一场景偏移 > 数据.Length
            || (第一场景偏移 - 10) % 4 != 0)
        {
            throw 错误("场景偏移表长度不合法。", 10);
        }

        var 场景偏移 = new List<int>();
        for (var 偏移 = 10; 偏移 < 第一场景偏移; 偏移 += 4)
        {
            var 值 = 读有符号32(数据, 偏移, -1);
            if (值 < 第一场景偏移 || 值 >= 数据.Length)
            {
                throw 错误($"场景偏移0x{值:X}越过文件。", 偏移);
            }

            if (场景偏移.Count > 0 && 值 <= 场景偏移[^1])
            {
                throw 错误("场景偏移没有严格递增。", 偏移);
            }

            场景偏移.Add(值);
        }

        var 临时场景 = new List<临时场景>(场景偏移.Count);
        for (var 场景下标 = 0; 场景下标 < 场景偏移.Count; 场景下标 += 1)
        {
            var 起点 = 场景偏移[场景下标];
            var 场景边界 = 场景下标 + 1 < 场景偏移.Count
                ? 场景偏移[场景下标 + 1]
                : 数据.Length;
            var 段数量 = 读无符号16(数据, 起点, -1);
            var 游标 = 起点 + 2;
            var 段 = new List<临时段>(段数量);
            for (var 段下标 = 0; 段下标 < 段数量; 段下标 += 1)
            {
                var 段长度 = 读无符号16(数据, 游标, -1);
                游标 += 2;
                if ((long)游标 + 段长度 > 场景边界)
                {
                    throw 错误(
                        $"场景{场景下标 + 1}的第{段下标 + 1}段越过场景边界。",
                        游标 - 2);
                }

                var 段状态 = new 段解析状态();
                var 命令 = 解析命令块(
                    数据,
                    游标,
                    段长度,
                    段状态,
                    是段根: true,
                    "段");
                段.Add(new 临时段(段下标 + 1, 游标, 段长度, 命令));
                游标 += 段长度;
            }

            临时场景.Add(new 临时场景(场景下标 + 1, 起点, 段));
        }

        var 全局序号 = 0;
        var 场景 = 临时场景
            .Select(当前 => new EEX场景(
                当前.场景号,
                当前.偏移,
                当前.段.Select(段 => new EEX段(
                    段.段号,
                    段.偏移,
                    段.长度,
                    转换命令(文件名, 段.命令, ref 全局序号))).ToArray()))
            .ToArray();
        var 所有命令 = 遍历命令(场景).ToArray();
        return new EEX剧本(
            文件名,
            数据[4],
            数据[5],
            场景,
            所有命令.Length,
            所有命令.Select(命令 => 命令.指令号).Distinct().Order().ToArray());
    }

    private static List<临时命令> 解析命令块(
        byte[] 数据,
        int 块偏移,
        int 块长度,
        段解析状态 状态,
        bool 是段根,
        string 块类型)
    {
        if (块偏移 < 0 || 块长度 < 0 || (long)块偏移 + 块长度 > 数据.Length)
        {
            throw 错误("命令块越过文件边界。", 块偏移, 状态.段内序号);
        }

        var 结果 = new List<临时命令>();
        var 游标 = 块偏移;
        var 块结束 = 块偏移 + 块长度;
        var 仍在段头 = 是段根;
        var 等待子事件载体 = false;
        while (游标 < 块结束)
        {
            状态.段内序号 += 1;
            var 命令 = 解析命令(数据, 游标, 块结束, 状态.段内序号);
            游标 += 命令.长度;
            if (仍在段头 && 命令.指令号 == 0)
            {
                命令.结构 = "正文块入口";
                命令.子块 = 解析长度前缀子块(
                    数据,
                    ref 游标,
                    状态,
                    "正文块");
                仍在段头 = false;
                等待子事件载体 = false;
            }
            else if (等待子事件载体 && 第一阶段指令[命令.指令号].可开子事件块)
            {
                命令.结构 = "子事件入口";
                命令.子块 = 解析长度前缀子块(
                    数据,
                    ref 游标,
                    状态,
                    "子事件块");
                等待子事件载体 = false;
            }
            else if (命令.指令号 != 1)
            {
                等待子事件载体 = false;
            }

            if (命令.指令号 == 1)
            {
                命令.结构 = "子事件设定";
                等待子事件载体 = true;
            }
            else if (命令.指令号 == 0
                     && 命令.结构 != "正文块入口"
                     && 块类型 != "段")
            {
                命令.结构 = "事件结束";
            }

            结果.Add(命令);
        }

        if (游标 != 块结束)
        {
            throw 错误("命令块没有恰好读到声明边界。", 游标, 状态.段内序号);
        }

        return 结果;
    }

    private static 临时命令块 解析长度前缀子块(
        byte[] 数据,
        ref int 游标,
        段解析状态 状态,
        string 类型)
    {
        var 长度偏移 = 游标;
        var 长度 = 读无符号16(数据, 游标, 状态.段内序号);
        游标 += 2;
        var 子块偏移 = 游标;
        var 命令 = 解析命令块(数据, 子块偏移, 长度, 状态, false, 类型);
        游标 += 长度;
        return new 临时命令块(类型, 子块偏移, 长度, 命令);
    }

    private static 临时命令 解析命令(
        byte[] 数据,
        int 偏移,
        int 边界,
        int 命令序号)
    {
        var 指令号 = 读无符号16(数据, 偏移, 命令序号);
        if (!第一阶段指令.TryGetValue(指令号, out var 规格))
        {
            throw new EEX解析异常(
                $"发现第一阶段不认识的EEX指令0x{指令号:X2}。",
                偏移,
                命令序号,
                未知指令: true);
        }

        var 游标 = 偏移 + 2;
        var 参数 = new List<EEX参数>();
        var 参数数量 = 规格.重复次数 * 规格.布局.Length;
        for (var 参数序号 = 0; 参数序号 < 参数数量; 参数序号 += 1)
        {
            var 布局 = 规格.布局[参数序号 % 规格.布局.Length];
            要求范围(游标, 2, 边界, "参数标签", 命令序号);
            var 标签 = BinaryPrimitives.ReadUInt16LittleEndian(数据.AsSpan(游标, 2));
            游标 += 2;
            var 值偏移 = 游标;
            switch (布局)
            {
                case 0x05:
                {
                    var 结束 = Array.IndexOf(数据, (byte)0, 游标, 边界 - 游标);
                    if (结束 < 0)
                    {
                        throw 错误("文本参数没有结束零字节。", 游标, 命令序号);
                    }

                    var 文本 = 解码文本(数据.AsSpan(游标, 结束 - 游标));
                    游标 = 结束 + 1;
                    参数.Add(new EEX参数(
                        参数序号,
                        布局,
                        标签,
                        值偏移,
                        EEX参数类型.文本,
                        null,
                        文本,
                        null));
                    break;
                }
                case 0x35:
                {
                    要求范围(游标, 2, 边界, "变量数组数量", 命令序号);
                    var 数量 = BinaryPrimitives.ReadUInt16LittleEndian(数据.AsSpan(游标, 2));
                    游标 += 2;
                    要求范围(游标, checked(数量 * 2), 边界, "变量数组内容", 命令序号);
                    var 数组 = new int[数量];
                    for (var i = 0; i < 数量; i += 1)
                    {
                        数组[i] = 读旧式有符号16(数据, 游标, 命令序号);
                        游标 += 2;
                    }

                    参数.Add(new EEX参数(
                        参数序号,
                        布局,
                        标签,
                        值偏移,
                        EEX参数类型.变量数组,
                        数量,
                        null,
                        数组));
                    break;
                }
                case 0x04:
                {
                    var 值 = 读有符号32(数据, 游标, 命令序号, 边界);
                    游标 += 4;
                    参数.Add(new EEX参数(
                        参数序号,
                        布局,
                        标签,
                        值偏移,
                        EEX参数类型.双字,
                        值,
                        null,
                        null));
                    break;
                }
                default:
                {
                    var 值 = 读旧式有符号16(数据, 游标, 命令序号, 边界);
                    游标 += 2;
                    参数.Add(new EEX参数(
                        参数序号,
                        布局,
                        标签,
                        值偏移,
                        EEX参数类型.字,
                        值,
                        null,
                        null));
                    break;
                }
            }
        }

        return new 临时命令(
            命令序号,
            指令号,
            规格.名称,
            偏移,
            游标 - 偏移,
            参数);
    }

    private static List<EEX命令> 转换命令(
        string 文件名,
        IReadOnlyList<临时命令> 命令,
        ref int 全局序号)
    {
        var 结果 = new List<EEX命令>(命令.Count);
        foreach (var 当前 in 命令)
        {
            var 当前全局序号 = 全局序号;
            全局序号 += 1;
            EEX命令块? 子块 = null;
            if (当前.子块 is not null)
            {
                子块 = new EEX命令块(
                    当前.子块.类型,
                    当前.子块.偏移,
                    当前.子块.长度,
                    转换命令(文件名, 当前.子块.命令, ref 全局序号));
            }

            结果.Add(new EEX命令(
                文件名,
                当前全局序号,
                当前.段内序号,
                当前.指令号,
                当前.名称,
                当前.偏移,
                当前.长度,
                当前.参数,
                当前.结构,
                子块,
                null,
                null));
        }

        return 结果;
    }

    public static IEnumerable<EEX命令> 遍历命令(EEX剧本 剧本) =>
        遍历命令(剧本.场景);

    private static IEnumerable<EEX命令> 遍历命令(IEnumerable<EEX场景> 场景)
    {
        foreach (var 当前场景 in 场景)
        {
            foreach (var 段 in 当前场景.段)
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

    private static string 解码文本(ReadOnlySpan<byte> 数据)
    {
        try
        {
            return Encoding.GetEncoding("GB18030").GetString(数据)
                .Replace("\r\n", "\n", StringComparison.Ordinal)
                .Replace('\r', '\n');
        }
        catch (DecoderFallbackException 异常)
        {
            throw 错误($"GB18030文本无法解码：{异常.Message}", 0);
        }
    }

    private static int 读无符号16(byte[] 数据, int 偏移, int 命令序号, int? 边界 = null)
    {
        要求范围(偏移, 2, 边界 ?? 数据.Length, "16位整数", 命令序号);
        return BinaryPrimitives.ReadUInt16LittleEndian(数据.AsSpan(偏移, 2));
    }

    private static int 读旧式有符号16(byte[] 数据, int 偏移, int 命令序号, int? 边界 = null)
    {
        var 值 = 读无符号16(数据, 偏移, 命令序号, 边界);
        return 值 > 60000 ? 值 - 65536 : 值;
    }

    private static int 读有符号32(byte[] 数据, int 偏移, int 命令序号, int? 边界 = null)
    {
        要求范围(偏移, 4, 边界 ?? 数据.Length, "32位整数", 命令序号);
        return BinaryPrimitives.ReadInt32LittleEndian(数据.AsSpan(偏移, 4));
    }

    private static void 要求范围(
        int 偏移,
        int 字节数,
        int 边界,
        string 内容,
        int 命令序号)
    {
        if (偏移 < 0 || 字节数 < 0 || (long)偏移 + 字节数 > 边界)
        {
            throw 错误($"{内容}越过当前命令块边界。", 偏移, 命令序号);
        }
    }

    private static EEX解析异常 错误(string 说明, long 偏移, int 命令序号 = -1) =>
        new(说明, 偏移, 命令序号 >= 0 ? 命令序号 : null, 未知指令: false);

    private sealed record 指令规格(
        string 名称,
        bool 可开子事件块,
        int[] 布局,
        int 重复次数 = 1);

    private sealed record 临时场景(
        int 场景号,
        int 偏移,
        IReadOnlyList<临时段> 段);

    private sealed record 临时段(
        int 段号,
        int 偏移,
        int 长度,
        IReadOnlyList<临时命令> 命令);

    private sealed class 临时命令(
        int 段内序号,
        int 指令号,
        string 名称,
        int 偏移,
        int 长度,
        IReadOnlyList<EEX参数> 参数)
    {
        public int 段内序号 { get; } = 段内序号;
        public int 指令号 { get; } = 指令号;
        public string 名称 { get; } = 名称;
        public int 偏移 { get; } = 偏移;
        public int 长度 { get; } = 长度;
        public IReadOnlyList<EEX参数> 参数 { get; } = 参数;
        public string? 结构 { get; set; }
        public 临时命令块? 子块 { get; set; }
    }

    private sealed record 临时命令块(
        string 类型,
        int 偏移,
        int 长度,
        IReadOnlyList<临时命令> 命令);

    private sealed class 段解析状态
    {
        public int 段内序号 { get; set; }
    }

    private sealed class EEX解析异常(
        string message,
        long 偏移,
        int? 命令序号,
        bool 未知指令) : Exception(message)
    {
        public long 偏移 { get; } = 偏移;
        public int? 命令序号 { get; } = 命令序号;
        public bool 未知指令 { get; } = 未知指令;
    }
}
