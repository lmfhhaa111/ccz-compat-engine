using System.Text;
using System.Security.Cryptography;
using 引擎.核心.模组;
using 引擎.核心.状态;
using 引擎.数据.当前版本;

namespace 引擎.剧本;

#pragma warning disable CA1822 // 部分执行器会在后续任务中直接接入实例系统，先保持统一成员形状。

public enum 剧本推进结果类型
{
    等待,
    场景结束,
    段结束,
    请求切换剧本,
    文件执行完毕,
    错误,
}

public sealed record 剧本输入(
    Guid 任务ID,
    bool 已确认 = false,
    int? 选择位置 = null,
    string? 输入文字 = null,
    long 经过兼容时间格 = 0,
    bool 外部任务已完成 = false,
    bool 翻到下一页 = false);

public sealed record 剧本等待请求(
    Guid 任务ID,
    剧本等待类型 类型,
    string 用途,
    int 指令号,
    int 命令全局序号,
    string? 文字,
    IReadOnlyList<string> 选项);

public sealed record 剧本跟踪项(
    string 剧本文件,
    int 场景号,
    int 段号,
    int 命令全局序号,
    long 文件内偏移,
    int 指令号,
    string 名称,
    string 结果);

public sealed record 剧本推进结果(
    游戏状态 状态,
    剧本推进结果类型 类型,
    剧本等待请求? 等待,
    IReadOnlyList<剧本跟踪项> 跟踪);

public sealed record 剧本段条件结果(
    bool 成立,
    IReadOnlyList<剧本跟踪项> 跟踪);

public sealed partial class 第一阶段EEX解释器
{
    private readonly 只读模组包 模组;
    private readonly 当前版本战斗常量 战斗常量;

    public 第一阶段EEX解释器(只读模组包 模组)
    {
        this.模组 = 模组 ?? throw new ArgumentNullException(nameof(模组));
        战斗常量 = 模组.读取已核对Json<当前版本战斗常量>(
            "数据/当前版本战斗常量.json");
        if (!string.Equals(
                战斗常量.协议,
                当前版本战斗常量表.协议,
                StringComparison.Ordinal))
        {
            throw new InvalidDataException("当前版本战斗常量协议不匹配。");
        }
    }

    internal EEX剧本 取得当前剧本(游戏状态 状态) =>
        模组.取得剧本(状态.剧本解释器.剧本文件);

    /// <summary>
    /// 只检查一个自由R或S战场事件段最外层的触发条件，不进入正文块。
    /// 原引擎会先检查同一场景的全部段，再执行最后一个成立的段；
    /// 因此这里必须保证检查阶段没有剧情、奖励或战场动作副作用。
    /// </summary>
    public 剧本段条件结果 测试段条件(游戏状态 状态, int 场景号, int 段号)
    {
        ArgumentNullException.ThrowIfNull(状态);
        var 剧本 = 模组.取得剧本(状态.剧本解释器.剧本文件);
        var 场景 = 剧本.场景.SingleOrDefault(项 => 项.场景号 == 场景号)
            ?? throw new ArgumentOutOfRangeException(nameof(场景号));
        var 段 = 场景.段.SingleOrDefault(项 => 项.段号 == 段号)
            ?? throw new ArgumentOutOfRangeException(nameof(段号));
        var 临时状态 = 开始场景(状态, 场景号, 段号, "只检查事件段条件");
        var 跟踪 = new List<剧本跟踪项>();

        foreach (var 命令 in 段.命令)
        {
            if (命令.指令号 == 0x00 && 命令.子块 is not null)
            {
                var 成立 = 累计条件(临时状态) ?? 最近条件(临时状态) ?? true;
                跟踪.Add(建立跟踪(
                    临时状态,
                    命令,
                    成立 ? "本段条件成立，记为候选" : "本段条件不成立"));
                return new(成立, 跟踪);
            }

            var 单步 = 执行一条(临时状态, 命令);
            跟踪.Add(建立跟踪(临时状态, 命令, 单步.说明));
            if (单步.错误 is not null)
            {
                throw new InvalidDataException(
                    $"检查场景{场景号}段{段号}条件失败：{单步.错误}");
            }

            if (单步.类型 is not null || 单步.已经移动指针)
            {
                throw new InvalidDataException(
                    $"场景{场景号}段{段号}在正文块以前出现了不能用于纯条件扫描的"
                    + $"指令0x{命令.指令号:X2}。");
            }

            临时状态 = 单步.状态;
        }

        throw new InvalidDataException(
            $"场景{场景号}段{段号}没有带正文块的0x00事件入口。");
    }

    public 游戏状态 开始场景(
        游戏状态 状态,
        int 场景号,
        int 段号 = 1,
        string 触发来源 = "外层流程")
    {
        ArgumentNullException.ThrowIfNull(状态);
        var 剧本 = 模组.取得剧本(状态.剧本解释器.剧本文件);
        if (场景号 < 1 || 场景号 > 剧本.场景.Count)
        {
            throw new ArgumentOutOfRangeException(nameof(场景号));
        }

        var 场景 = 剧本.场景[场景号 - 1];
        if (段号 < 1 || 段号 > 场景.段.Count)
        {
            throw new ArgumentOutOfRangeException(nameof(段号));
        }

        var 当前段 = 场景.段[段号 - 1];
        if (当前段.命令.Count == 0)
        {
            throw new InvalidDataException($"场景{场景号}段{段号}没有命令。");
        }

        var 第一条 = 当前段.命令[0];
        var 新状态 = 设置当前位置(
            状态 with
            {
                剧本解释器 = 状态.剧本解释器 with
                {
                    正在执行 = true,
                    场景号 = 场景号,
                    段号 = 段号,
                    事件路径 = [],
                    栈 = [],
                    触发来源 = 触发来源,
                    等待类型 = 剧本等待类型.无,
                    等待任务ID = null,
                    等待数据 = null,
                    下一剧本 = null,
                    本轮命令保护计数 = 0,
                },
            },
            第一条);
        游戏状态核对器.核对(新状态, 模组);
        return 新状态;
    }

    public 游戏状态 装入剧本(游戏状态 状态, 剧本请求 请求, string 触发来源)
    {
        ArgumentNullException.ThrowIfNull(状态);
        ArgumentNullException.ThrowIfNull(请求);
        var 文件 = $"{(请求.类别 == 剧本类别.R剧情 ? 'R' : 'S')}_{请求.编号:D2}.EEX";
        var 剧本 = 模组.取得剧本(文件);
        var 原文件 = 模组.清单.原始文件.Single(
            项 => string.Equals(项.相对路径, 文件, StringComparison.OrdinalIgnoreCase));
        var 第一条 = 剧本.场景[0].段[0].命令[0];
        var 新状态 = 设置当前位置(
            状态 with
            {
                全局剧情 = 状态.全局剧情 with { 下一剧本 = null },
                剧本解释器 = 状态.剧本解释器 with
                {
                    正在执行 = true,
                    类别 = 请求.类别,
                    剧本文件 = 文件,
                    原文件SHA256 = 原文件.SHA256,
                    场景号 = 1,
                    段号 = 1,
                    事件路径 = [],
                    栈 = [],
                    触发来源 = 触发来源,
                    等待类型 = 剧本等待类型.无,
                    等待任务ID = null,
                    等待数据 = null,
                    下一剧本 = null,
                    本轮命令保护计数 = 0,
                },
            },
            第一条);
        游戏状态核对器.核对(新状态, 模组);
        return 新状态;
    }

    public 剧本推进结果 推进(
        游戏状态 初始状态,
        剧本输入? 输入 = null,
        int 最大命令数 = 10_000)
    {
        ArgumentNullException.ThrowIfNull(初始状态);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(最大命令数);
        if (!初始状态.错误与诊断.可以继续运行)
        {
            return new(初始状态, 剧本推进结果类型.错误, null, []);
        }

        var 状态 = 初始状态;
        var 跟踪 = new List<剧本跟踪项>();
        if (状态.剧本解释器.等待类型 != 剧本等待类型.无)
        {
            var 完成 = 完成等待(状态, 输入);
            if (完成.错误 is not null)
            {
                return 失败(状态, 当前命令(状态), 完成.错误, 跟踪);
            }

            状态 = 完成.状态;
            if (!完成.已经完成)
            {
                return new(
                    状态,
                    剧本推进结果类型.等待,
                    建立等待请求(状态),
                    跟踪);
            }

            var 已完成命令 = 当前命令(状态);
            var 等待后的下一条 = 找下一条(状态, 已完成命令);
            if (等待后的下一条 is null)
            {
                状态 = 状态 with
                {
                    剧本解释器 = 状态.剧本解释器 with { 正在执行 = false },
                };
                return new(状态, 剧本推进结果类型.场景结束, null, 跟踪);
            }

            状态 = 设置当前位置(状态, 等待后的下一条);
        }
        else if (输入 is not null)
        {
            return 失败(
                状态,
                当前命令(状态),
                "当前没有等待任务，不能提交输入。",
                跟踪);
        }

        for (var 已执行 = 0; 已执行 < 最大命令数; 已执行 += 1)
        {
            var 命令 = 当前命令(状态);
            if (!第一阶段命令目录.尝试取得(命令.指令号, out _))
            {
                return 失败(
                    状态,
                    命令,
                    $"第一阶段没有登记指令0x{命令.指令号:X2}。",
                    跟踪);
            }

            var 单步 = 执行一条(状态, 命令);
            跟踪.Add(建立跟踪(状态, 命令, 单步.说明));
            if (单步.错误 is not null)
            {
                return 失败(状态, 命令, 单步.错误, 跟踪);
            }

            状态 = 单步.状态 with
            {
                身份与版本 = 单步.状态.身份与版本 with
                {
                    状态代次 = checked(单步.状态.身份与版本.状态代次 + 1),
                },
                剧本解释器 = 单步.状态.剧本解释器 with
                {
                    本轮命令保护计数 = 已执行 + 1,
                },
            };
            游戏状态核对器.核对(状态, 模组);

            if (单步.类型 is not null)
            {
                return new(
                    状态,
                    单步.类型.Value,
                    单步.类型 == 剧本推进结果类型.等待
                        ? 建立等待请求(状态)
                        : null,
                    跟踪);
            }

            if (单步.已经移动指针)
            {
                continue;
            }

            var 下一条 = 找下一条(状态, 命令);
            if (下一条 is null)
            {
                状态 = 状态 with
                {
                    剧本解释器 = 状态.剧本解释器 with { 正在执行 = false },
                };
                return new(状态, 剧本推进结果类型.场景结束, null, 跟踪);
            }

            状态 = 设置当前位置(状态, 下一条);
        }

        return 失败(
            状态,
            当前命令(状态),
            $"单次推进超过{最大命令数}条命令，可能存在死循环。",
            跟踪);
    }

    private 单步结果 执行一条(游戏状态 状态, EEX命令 命令)
    {
        try
        {
            return 命令.指令号 switch
            {
                0x00 => 执行事件结束(状态, 命令),
                0x01 or 0x02 => 继续(状态, "结构或制作注释已经读取"),
                0x03 => 执行Else(状态, 命令),
                0x05 => 执行布尔变量测试(状态, 命令),
                0x08 => 设置命名全局值(状态, "R菜单许可", 数值(命令, 0), "菜单许可已更新"),
                0x09 => 开始等待(
                    状态,
                    命令,
                    剧本等待类型.延时,
                    checked((long)数值(命令, 0) * 2),
                    null,
                    []),
                0x0A => 初始化变量(状态),
                0x0B => 设置布尔变量(状态, 命令),
                0x0C => 终止(状态, 剧本推进结果类型.段结束, "当前段结束"),
                0x0D => 终止(状态, 剧本推进结果类型.场景结束, "当前场景结束"),
                0x0E => 继续(
                    状态 with
                    {
                        战场 = 状态.战场 with { 结果 = 战斗结果.失败 },
                    },
                    "战斗结果已写为失败"),
                0x11 => 请求切换剧本(状态, 命令),
                0x12 => 开始选择(状态, 命令),
                0x13 => 执行Case(状态, 命令),
                0x14 or 0x16 or 0x2C or 0x69 => 开始文字(状态, 命令),
                0x17 => 继续(
                    状态 with
                    {
                        R剧情场景 = 状态.R剧情场景 with { 场所名 = 文本(命令, 0) },
                    },
                    "场所名已更新"),
                0x18 => 设置命名全局值(
                    状态,
                    $"事件名称:{文本(命令, 0)}",
                    命令.全局序号,
                    "事件名称已记录"),
                0x19 => 继续(
                    状态 with
                    {
                        战场 = 状态.战场 with { 胜利条件 = 文本(命令, 0) },
                    },
                    "胜利条件已保存"),
                0x1A => 显示胜利条件(状态),
                0x1C => 请求重绘(状态),
                0x1D => 应用调色板(状态),
                0x20 => 设置头像状态(状态, 命令),
                0x1E => 开始等待(
                    状态,
                    命令,
                    剧本等待类型.延时,
                    1,
                    null,
                    []),
                0x23 => 设置音效(状态, 命令),
                0x24 => 设置音乐(状态, 命令),
                0x27 => 设置背景(状态, 命令),
                0x28 => 继续(
                    状态 with
                    {
                        R剧情场景 = 状态.R剧情场景 with
                        {
                            自由R取得控制权 = true,
                            当前地图号 = 数值(命令, 0),
                        },
                    },
                    "自由R控制权已经开启"),
                0x2F => 继续(
                    状态 with
                    {
                        R剧情场景 = 状态.R剧情场景 with { 对象 = [], 移动任务 = [] },
                    },
                    "R场景人物已经清空"),
                0x30 => 显示R人物(状态, 命令),
                0x31 => 隐藏R人物(状态, 命令),
                0x32 => 移动R人物(状态, 命令),
                0x33 or 0x34 => 改R人物动作(状态, 命令),
                0x37 => 执行全局值测试(状态, 命令),
                0x3A => 修改全局值(状态, 命令),
                0x3B => 修改加入状态(状态, 命令),
                0x3C => 测试加入状态(状态, 命令),
                0x3D => 获得物品(状态, 命令),
                0x3E => 设置人物装备(状态, 命令),
                0x42 => 记录条件(
                    状态,
                    命令,
                    状态.战场.结果 == 战斗结果.胜利,
                    "已检查战斗胜利"),
                0x43 => 记录条件(
                    状态,
                    命令,
                    状态.战场.结果 == 战斗结果.失败,
                    "已检查战斗失败"),
                0x44 => 初始化战场(状态),
                0x45 => 设置战场全局变量(状态, 命令),
                0x46 => 设置友军出场(状态, 命令),
                0x47 => 设置敌军出场(状态, 命令),
                0x48 => 设置敌方装备(状态, 命令),
                0x49 => 继续(
                    状态 with
                    {
                        战场 = 状态.战场 with
                        {
                            阶段 = "战斗结果已经成立，正在执行战利品和战后剧本",
                            动作阶段 = "无",
                        },
                    },
                    "战斗动作已经停止，战场将在战后剧本完成后清理"),
                0x4A => 累计我军出场名单(状态, 命令),
                0x4B => 设置我军出场位(状态, 命令),
                0x4D => 修改战场状态(状态, 命令),
                0x4F => 设置战场转向(状态, 命令),
                0x50 => 设置战场动作(状态, 命令),
                0x51 => 继续(
                    状态 with
                    {
                        战场 = 状态.战场 with { 动作阶段 = "无" },
                    },
                    "战场动作已经收尾"),
                0x52 => 修改兵种(状态, 命令),
                0x53 => 执行战场撤退(状态, 命令),
                0x59 => 发放战利品(状态, 命令),
                0x5A => 完成战场展示(状态),
                0x5C => 高亮战场人物(状态, 命令),
                0x60 => 设置单挑出场(状态, 命令),
                0x61 => 显示单挑胜负(状态, 命令),
                0x67 => 开始章名(状态, 命令),
                0x68 => 开始单挑(状态, 命令),
                0x72 => 执行扩展功能(状态, 命令),
                0x77 => 执行变量运算(状态, 命令),
                0x79 => 执行通用变量测试(状态, 命令),
                0x25 => 测试人物进入坐标(状态, 命令),
                0x2D => 测试R人物点击(状态, 命令),
                0x2E => 测试战场人物相邻(状态, 命令),
                0x36 => 测试人物属性(状态, 命令),
                0x38 => 修改人物属性(状态, 命令),
                0x41 => 测试战场人数(状态, 命令),
                0x78 => 执行人物字段赋值(状态, 命令),
                _ => new(状态, null, false, null, $"指令0x{命令.指令号:X2}虽已登记，但没有执行入口。", "错误"),
            };
        }
        catch (Exception 异常) when (异常 is ArgumentException or InvalidOperationException or OverflowException)
        {
            return new(状态, null, false, null, 异常.Message, "参数错误");
        }
    }

    private 单步结果 执行事件结束(游戏状态 状态, EEX命令 命令)
    {
        if (命令.子块 is null)
        {
            return 继续(状态, "当前事件块结束");
        }

        var 条件 = 累计条件(状态) ?? 最近条件(状态);
        状态 = 结束条件组(状态, 条件);
        if (条件 == false)
        {
            return 跳过子块(状态, 命令, "条件不成立，正文块已跳过");
        }

        return 进入子块(状态, 命令, "进入正文块");
    }

    private 单步结果 执行Else(游戏状态 状态, EEX命令 命令)
    {
        var 应执行 = 最近条件(状态) == false;
        return 应执行
            ? 进入子块(状态, 命令, "上一条件不成立，进入else")
            : 跳过子块(状态, 命令, "上一条件成立，跳过else");
    }

    private 单步结果 执行布尔变量测试(游戏状态 状态, EEX命令 命令)
    {
        要求参数数(命令, 2);
        var 必须为真 = 数组(命令, 0);
        var 必须为假 = 数组(命令, 1);
        var 结果 = 必须为真.All(编号 => 读取布尔变量(状态, 编号))
            && 必须为假.All(编号 => !读取布尔变量(状态, 编号));
        return 记录条件(状态, 命令, 结果, $"布尔变量条件为{结果}");
    }

    private 单步结果 执行Case(游戏状态 状态, EEX命令 命令)
    {
        var 结果 = 状态.剧本解释器.上次选择结果 == 数值(命令, 0);
        var 已记录 = 写最近条件(状态, 命令, 结果, false);
        return 结果
            ? 进入子块(已记录, 命令, "选择值相同，进入case")
            : 跳过子块(已记录, 命令, "选择值不同，跳过case");
    }

    private 单步结果 初始化变量(游戏状态 状态) =>
        继续(
            状态 with
            {
                全局剧情 = 状态.全局剧情 with
                {
                    布尔变量 = new bool[256],
                    整数变量 = new int[320],
                },
            },
            "局部兼容变量已经清空");

    private 单步结果 设置布尔变量(游戏状态 状态, EEX命令 命令)
    {
        var 编号 = 数值(命令, 0);
        var 值 = 数值(命令, 1);
        if (值 is not 0 and not 1)
        {
            throw new InvalidOperationException($"布尔变量值必须是0或1，实际是{值}。");
        }

        return 继续(写布尔变量(状态, 编号, 值 == 1), $"布尔变量{编号}已写入{值}");
    }

    private 单步结果 开始选择(游戏状态 状态, EEX命令 命令)
    {
        要求参数数(命令, 2);
        var 选项 = 文本(命令, 0)
            .Replace("\r", "", StringComparison.Ordinal)
            .Split('\n', StringSplitOptions.RemoveEmptyEntries);
        if (选项.Length == 0)
        {
            var 显示人物号 = 数值(命令, 1);
            if (显示人物号 == 1023
                && 状态.单挑.实例ID is not null
                && 状态.单挑.结果码 is not null)
            {
                return 继续(
                    状态 with
                    {
                        单挑 = 状态.单挑 with
                        {
                            进行中 = false,
                            阶段 = "单挑已经收尾",
                        },
                    },
                    "空选择文字和人物1023按原程序的单挑收尾分支处理");
            }

            throw new InvalidOperationException(
                $"选择框没有任何选项，且不符合原程序的单挑收尾条件。显示人物号={显示人物号}。");
        }

        return 开始等待(状态, 命令, 剧本等待类型.选择, 0, null, 选项);
    }

    private 单步结果 开始文字(游戏状态 状态, EEX命令 命令) =>
        开始等待(状态, 命令, 剧本等待类型.文字, 0, 文本(命令, 0), []);

    private 单步结果 设置音乐(游戏状态 状态, EEX命令 命令)
    {
        var 轨道 = 数值(命令, 0);
        return 继续(
            状态 with
            {
                音频 = 状态.音频 with
                {
                    背景音乐Track号 = 轨道 == 255 ? null : 轨道 + 2,
                    背景音乐位置毫秒 = 0,
                    背景音乐暂停 = false,
                },
            },
            轨道 == 255 ? "音乐已经停止" : $"音乐已切换为脚本编号{轨道}");
    }

    private 单步结果 设置音效(游戏状态 状态, EEX命令 命令)
    {
        var 编号 = 数值(命令, 0);
        var 次数 = 数值(命令, 1);
        var 停止 = 次数 == 255;
        var 模式 = 停止
            ? 音效播放模式.无
            : 次数 == 0
                ? 音效播放模式.持续循环
                : 次数 == 1
                    ? 音效播放模式.单次
                    : 音效播放模式.重复;
        return 继续(
            状态 with
            {
                音频 = 状态.音频 with
                {
                    当前WAV编号 = 停止 ? null : 编号,
                    WAV模式 = 模式,
                    WAV已经开始次数 = 停止 ? 0 : 1,
                    WAV播放位置毫秒 = 0,
                    WAV剩余重复次数 = 停止 ? 0 : Math.Max(0, 次数 - 1),
                },
            },
            停止 ? "音效已经停止" : $"音效{编号}已经开始");
    }

    private 单步结果 设置背景(游戏状态 状态, EEX命令 命令)
    {
        要求参数数(命令, 5);
        var 类别值 = 数值(命令, 0);
        var 类别 = 类别值 switch
        {
            0 => R背景类别.外场景,
            1 => R背景类别.中国地图,
            2 => R背景类别.内场景,
            3 => R背景类别.战场地图,
            _ => throw new InvalidOperationException($"未知背景类别{类别值}。"),
        };
        var 编号参数位置 = checked(类别值 + 1);
        if (编号参数位置 >= 命令.参数.Count)
        {
            throw new InvalidOperationException(
                $"背景类别{类别值}缺少对应的第{编号参数位置}号编号参数。");
        }

        var 原始索引 = 数值(命令, 编号参数位置);
        if (原始索引 < 0)
        {
            throw new InvalidOperationException($"背景索引不能是负数，实际为{原始索引}。");
        }

        var 编号 = 新金庸R背景编号.转为画面条目号(类别值, 原始索引);
        return 继续(
            状态 with
            {
                R剧情场景 = 状态.R剧情场景 with
                {
                    背景类别 = 类别,
                    背景原编号 = 编号,
                },
            },
            $"背景已经切换为{类别}/{编号}");
    }

    private 单步结果 显示R人物(游戏状态 状态, EEX命令 命令)
    {
        要求参数数(命令, 5);
        var 人物号 = 数值(命令, 0);
        检查人物(状态, 人物号);
        var 对象 = 状态.R剧情场景.对象.ToList();
        var 已有 = 对象.FindIndex(项 => 项.静态人物号 == 人物号);
        var 新对象 = new R场景对象状态(
            已有 >= 0 ? 对象[已有].对象ID : Guid.NewGuid(),
            人物号,
            new 坐标(数值(命令, 1), 数值(命令, 2)),
            数值(命令, 3),
            数值(命令, 4),
            0,
            true,
            true);
        if (已有 >= 0)
        {
            对象[已有] = 新对象;
        }
        else
        {
            对象.Add(新对象);
        }

        return 继续(
            状态 with
            {
                R剧情场景 = 状态.R剧情场景 with { 对象 = 对象 },
            },
            $"R人物{人物号}已经显示");
    }

    private 单步结果 隐藏R人物(游戏状态 状态, EEX命令 命令)
    {
        var 人物号 = 数值(命令, Math.Min(1, 命令.参数.Count - 1));
        return 继续(
            状态 with
            {
                R剧情场景 = 状态.R剧情场景 with
                {
                    对象 = 状态.R剧情场景.对象
                        .Where(对象 => 对象.静态人物号 != 人物号)
                        .ToArray(),
                },
            },
            $"R人物{人物号}已经隐藏");
    }

    private 单步结果 移动R人物(游戏状态 状态, EEX命令 命令)
    {
        要求参数数(命令, 6);
        var 人物号 = 数值(命令, 1);
        var 目标 = new 坐标(数值(命令, 3), 数值(命令, 4));
        return 开始等待(
            状态,
            命令,
            剧本等待类型.R人物移动,
            0,
            null,
            [],
            人物号,
            目标);
    }

    private 单步结果 改R人物动作(游戏状态 状态, EEX命令 命令)
    {
        var 人物号 = 数值(命令, 0);
        var 对象 = 状态.R剧情场景.对象.ToArray();
        var 位置 = Array.FindIndex(对象, 项 => 项.静态人物号 == 人物号);
        if (位置 < 0)
        {
            throw new InvalidOperationException($"R场景中没有人物{人物号}。");
        }

        var 动作 = 数值(命令, 1);
        var 朝向 = 命令.指令号 == 0x33 ? 数值(命令, 2) : 对象[位置].朝向;
        对象[位置] = 对象[位置] with { 动作 = 动作, 朝向 = 朝向 };
        return 继续(
            状态 with
            {
                R剧情场景 = 状态.R剧情场景 with { 对象 = 对象 },
            },
            $"R人物{人物号}动作已经更新");
    }

    private 单步结果 修改加入状态(游戏状态 状态, EEX命令 命令)
    {
        var 人物号 = 数值(命令, 0);
        检查人物(状态, 人物号);
        var 原值 = 数值(命令, 1);
        var 加入状态 = 原值 switch
        {
            0 => 人物加入状态.已加入,
            1 => 人物加入状态.未加入,
            2 => 人物加入状态.暂时离队,
            3 => 人物加入状态.永久离队,
            _ => throw new InvalidOperationException($"未知人物加入状态{原值}。"),
        };
        var 人物 = 状态.队伍与人物.人物.ToArray();
        人物[人物号] = 人物[人物号] with { 加入状态 = 加入状态 };
        var 队伍 = 状态.队伍与人物.当前队伍人物号.ToList();
        if (加入状态 == 人物加入状态.已加入 && !队伍.Contains(人物号))
        {
            队伍.Add(人物号);
        }
        else if (加入状态 != 人物加入状态.已加入)
        {
            队伍.Remove(人物号);
        }

        return 继续(
            状态 with
            {
                队伍与人物 = new 队伍与人物状态(队伍, 人物),
            },
            $"人物{人物号}加入状态已经更新");
    }

    private 单步结果 测试加入状态(游戏状态 状态, EEX命令 命令)
    {
        要求参数数(命令, 3);
        var 人物号 = 数值(命令, 0);
        检查人物(状态, 人物号);
        var 期望 = 数值(命令, 1);
        var 比较方式 = 数值(命令, 2);
        if (比较方式 is not 0 and not 1)
        {
            throw new InvalidOperationException(
                $"武将加入测试的比较方式必须是0（不等于）或1（等于），实际是{比较方式}。");
        }

        var 实际 = 状态.队伍与人物.人物[人物号].加入状态 switch
        {
            人物加入状态.已加入 => 0,
            人物加入状态.未加入 => 1,
            人物加入状态.暂时离队 => 2,
            人物加入状态.永久离队 => 3,
            _ => -1,
        };
        var 条件成立 = 比较方式 == 0 ? 实际 != 期望 : 实际 == 期望;
        return 记录条件(
            状态,
            命令,
            条件成立,
            $"人物{人物号}加入状态{实际}{(比较方式 == 0 ? "不等于" : "等于")}{期望}");
    }

    private 单步结果 获得物品(游戏状态 状态, EEX命令 命令)
    {
        var 物品号 = 数值(命令, 0);
        var 数量 = Math.Max(1, 数值(命令, 2));
        var 物品 = 状态.背包和金钱.物品.ToList();
        var 位置 = 物品.FindIndex(项 => 项.物品号 == 物品号);
        if (位置 >= 0)
        {
            物品[位置] = 物品[位置] with
            {
                数量 = checked(物品[位置].数量 + 数量),
            };
        }
        else
        {
            物品.Add(new 物品数量状态(物品号, 数量));
        }

        return 继续(
            状态 with
            {
                背包和金钱 = 状态.背包和金钱 with { 物品 = 物品 },
            },
            $"物品{物品号}增加{数量}");
    }

    private 单步结果 设置人物装备(游戏状态 状态, EEX命令 命令)
    {
        要求参数数(命令, 6);
        var 人物号 = 数值(命令, 0);
        检查人物(状态, 人物号);
        var 人物 = 状态.队伍与人物.人物.ToArray();
        人物[人物号] = 人物[人物号] with
        {
            武器 = 建立装备(数值(命令, 1), 数值(命令, 2)),
            防具 = 建立装备(数值(命令, 3), 数值(命令, 4)),
            辅助 = 建立装备(数值(命令, 5), 0),
        };
        return 继续(
            状态 with
            {
                队伍与人物 = 状态.队伍与人物 with { 人物 = 人物 },
            },
            $"人物{人物号}装备已经更新");
    }

    private 单步结果 初始化战场(游戏状态 状态) =>
        继续(
            状态 with
            {
                战场 = 状态.战场 with
                {
                    进行中 = true,
                    实例ID = Guid.NewGuid(),
                    回合 = 0,
                    当前阵营 = 战场阵营.我军,
                    阶段 = "战前剧本",
                    结果 = 战斗结果.未结束,
                    单位 = [],
                    动作阶段 = "无",
                },
            },
            "战场状态已经初始化");

    private 单步结果 修改兵种(游戏状态 状态, EEX命令 命令)
    {
        var 人物号 = 数值(命令, 0);
        检查人物(状态, 人物号);
        var 人物 = 状态.队伍与人物.人物.ToArray();
        人物[人物号] = 人物[人物号] with { 职业号 = 数值(命令, 1) };
        return 继续(
            状态 with
            {
                队伍与人物 = 状态.队伍与人物 with { 人物 = 人物 },
            },
            $"人物{人物号}兵种已经更新");
    }

    private 单步结果 开始章名(游戏状态 状态, EEX命令 命令)
    {
        var 章节 = 数值(命令, 0);
        var 已更新 = 状态 with
        {
            全局剧情 = 状态.全局剧情 with { 章节 = 章节 },
        };
        return 开始等待(
            已更新,
            命令,
            剧本等待类型.文字,
            0,
            文本(命令, 1),
            []);
    }

    private 单步结果 开始单挑(游戏状态 状态, EEX命令 命令)
    {
        要求参数数(命令, 3);
        var 我方人物号 = 数值(命令, 0);
        var 敌方人物号 = 数值(命令, 1);
        检查人物(状态, 我方人物号);
        检查人物(状态, 敌方人物号);
        if (我方人物号 == 敌方人物号)
        {
            throw new InvalidOperationException("单挑双方不能是同一个人物。");
        }

        var 模式 = 读取整数变量(状态, 4083);
        if (模式 != 2)
        {
            throw new InvalidOperationException(
                $"当前第一阶段只完成了玩家出招的单挑模式2，实际模式是{模式}，不能假装运行。");
        }

        var 敌方HP = 读取整数变量(状态, 4085) & 0xFF;
        if (敌方HP == 0)
        {
            throw new InvalidOperationException("单挑敌方HP是0，不能开始。");
        }

        var 实例 = Guid.NewGuid();
        var 已更新 = 状态 with
        {
            单挑 = 状态.单挑 with
            {
                进行中 = true,
                实例ID = 实例,
                我方人物号 = 我方人物号,
                敌方人物号 = 敌方人物号,
                背景号 = 数值(命令, 2),
                当前回合 = 1,
                我方HP = 5,
                敌方HP = 敌方HP,
                我方内力 = 5,
                敌方内力 = 5,
                我方四能力 = 0x0F553232,
                敌方四能力 = unchecked((uint)读取整数变量(状态, 4086)),
                敌方连续防守次数 = 0,
                上次我方选择 = null,
                上次敌方选择 = null,
                阶段 = "等待玩家选择",
                结果码 = null,
                表现进度 = 0,
                已消耗随机序号 = 状态.随机数.随机消耗序号,
            },
        };
        return 开始等待(
            已更新,
            命令,
            剧本等待类型.单挑,
            0,
            null,
            ["攻击", "突击", "防御", "回避"],
            关联实例ID: 实例);
    }

    private 单步结果 执行扩展功能(游戏状态 状态, EEX命令 命令)
    {
        var 功能 = 数值(命令, 0);
        return 功能 switch
        {
            1 => 复制主角姓名到扩展文字(状态, 命令),
            5 => 开始等待(
                状态,
                命令,
                剧本等待类型.文字,
                0,
                文本(命令, 1),
                []),
            7 => 设置人物称号(状态, 命令),
            10 => 开始等待(
                状态,
                命令,
                剧本等待类型.姓名输入,
                0,
                null,
                []),
            15 => 学习招式(状态, 命令),
            _ => throw new InvalidOperationException($"未知信息传送功能{功能}，不能跳过。"),
        };
    }

    private 单步结果 执行变量运算(游戏状态 状态, EEX命令 命令)
    {
        要求参数数(命令, 5);
        var 左类型 = 数值(命令, 0);
        var 左编号 = 数值(命令, 1);
        var 运算 = 数值(命令, 2);
        var 右类型 = 数值(命令, 3);
        var 右原值 = 数值(命令, 4);
        var 右值 = 读取变量值(状态, 右类型, 右原值);
        if (左类型 == 2)
        {
            var 新值 = 计算变量运算(读取整数变量(状态, 左编号), 运算, 右值);
            return 继续(写整数变量(状态, 左编号, 新值), $"整数变量{左编号}已经运算");
        }

        if (左类型 is 0 or 1)
        {
            var 原值 = 读取稳定引用(状态, 左编号);
            var 新值 = 计算变量运算(原值, 运算, 右值);
            return 继续(写稳定引用(状态, 左编号, 新值), $"指针兼容变量{左编号}已经运算");
        }

        throw new InvalidOperationException($"变量运算不认识左类型{左类型}。");
    }

    private 单步结果 执行通用变量测试(游戏状态 状态, EEX命令 命令)
    {
        要求参数数(命令, 5);
        var 左 = 读取变量值(状态, 数值(命令, 0), 数值(命令, 1));
        var 比较 = 数值(命令, 2);
        var 右 = 读取变量值(状态, 数值(命令, 3), 数值(命令, 4));
        return 记录条件(
            状态,
            命令,
            比较变量值(左, 比较, 右),
            $"通用变量条件{左}/{比较}/{右}");
    }

    private 单步结果 执行全局值测试(游戏状态 状态, EEX命令 命令)
    {
        var 实际 = 读取全局值(状态, 数值(命令, 0));
        var 比较 = 数值(命令, 2);
        var 期望 = 数值(命令, 1);
        return 记录条件(状态, 命令, 比较剧本值(实际, 比较, 期望), "全局值条件已经检查");
    }

    private 单步结果 修改全局值(游戏状态 状态, EEX命令 命令)
    {
        var 类别 = 数值(命令, 0);
        var 运算 = 数值(命令, 1);
        var 值 = 数值(命令, 2);
        var 新值 = 计算(读取全局值(状态, 类别), 运算, 值);
        return 类别 switch
        {
            0 => 继续(
                状态 with
                {
                    背包和金钱 = 状态.背包和金钱 with { 金钱 = Math.Max(0, 新值) },
                },
                "金钱已经更新"),
            1 => 继续(
                状态 with
                {
                    全局剧情 = 状态.全局剧情 with { 章节 = 新值 },
                },
                "章节已经更新"),
            2 => 继续(
                状态 with
                {
                    全局剧情 = 状态.全局剧情 with { 红蓝条 = 新值 },
                },
                "红蓝条已经更新"),
            _ => 设置命名全局值(状态, $"全局类别{类别}", 新值, "全局兼容值已经更新"),
        };
    }

    private 单步结果 请求切换剧本(游戏状态 状态, EEX命令 命令)
    {
        var 编号 = 数值(命令, 0);
        var 请求 = new 剧本请求(
            状态.剧本解释器.类别 == 剧本类别.R剧情
                ? 剧本类别.S战场
                : 剧本类别.R剧情,
            编号);
        var 新状态 = 状态 with
        {
            全局剧情 = 状态.全局剧情 with { 下一剧本 = 请求 },
            剧本解释器 = 状态.剧本解释器 with
            {
                正在执行 = false,
                下一剧本 = 请求,
            },
        };
        return 终止(新状态, 剧本推进结果类型.请求切换剧本, $"请求切换到{请求.类别}_{编号:D2}");
    }

    private 单步结果 开始等待(
        游戏状态 状态,
        EEX命令 命令,
        剧本等待类型 类型,
        long 剩余时间,
        string? 文字,
        IReadOnlyList<string> 选项,
        int? 人物号 = null,
        坐标? 目标 = null,
        Guid? 关联实例ID = null)
    {
        var 任务ID = 建立等待任务ID(状态, 命令, 类型);
        var 等待数据 = new 剧本等待数据(
            剩余时间,
            0,
            0,
            类型 is 剧本等待类型.文字 or 剧本等待类型.姓名输入,
            选项,
            0,
            false,
            文字 ?? "",
            false,
            人物号,
            [],
            0,
            目标,
            关联实例ID);
        return new(
            状态 with
            {
                剧本解释器 = 状态.剧本解释器 with
                {
                    等待类型 = 类型,
                    等待任务ID = 任务ID,
                    等待数据 = 等待数据,
                },
            },
            剧本推进结果类型.等待,
            false,
            null,
            null,
            $"开始等待{类型}");
    }

    private (游戏状态 状态, bool 已经完成, string? 错误) 完成等待(
        游戏状态 状态,
        剧本输入? 输入)
    {
        if (输入 is null)
        {
            return (状态, false, null);
        }

        if (输入.任务ID != 状态.剧本解释器.等待任务ID)
        {
            return (状态, false, "提交的等待任务ID与当前任务不一致。");
        }

        var 数据 = 状态.剧本解释器.等待数据!;
        switch (状态.剧本解释器.等待类型)
        {
            case 剧本等待类型.延时:
            {
                if (输入.经过兼容时间格 < 0)
                {
                    return (状态, false, "经过时间不能是负数。");
                }

                var 剩余 = Math.Max(0, 数据.剩余兼容时间格 - 输入.经过兼容时间格);
                if (剩余 > 0)
                {
                    return (
                        状态 with
                        {
                            剧本解释器 = 状态.剧本解释器 with
                            {
                                等待数据 = 数据 with { 剩余兼容时间格 = 剩余 },
                            },
                        },
                        false,
                        null);
                }

                break;
            }
            case 剧本等待类型.文字:
                if (输入.翻到下一页)
                {
                    var 页数 = 剧情文字分页器.拆分(数据.输入文本).Count;
                    if (数据.当前页 + 1 >= 页数)
                    {
                        return (状态, false, "当前已经是最后一页文字，不能继续翻页。");
                    }

                    return (
                        状态 with
                        {
                            剧本解释器 = 状态.剧本解释器 with
                            {
                                等待数据 = 数据 with { 当前页 = 数据.当前页 + 1 },
                            },
                        },
                        false,
                        null);
                }

                if (!输入.已确认)
                {
                    return (状态, false, null);
                }

                break;
            case 剧本等待类型.选择:
                if (输入.选择位置 is null
                    || 输入.选择位置 < 0
                    || 输入.选择位置 >= 数据.选项.Count)
                {
                    return (状态, false, $"选择位置必须在0至{数据.选项.Count - 1}之间。");
                }

                var 选择值 = 输入.选择位置.Value + 1;
                状态 = 状态 with
                {
                    全局剧情 = 状态.全局剧情 with { 上次选择结果 = 选择值 },
                    剧本解释器 = 状态.剧本解释器 with { 上次选择结果 = 选择值 },
                };
                break;
            case 剧本等待类型.姓名输入:
                if (输入.输入文字 is null)
                {
                    return (状态, false, "姓名输入不能为空。");
                }

                Encoding.RegisterProvider(CodePagesEncodingProvider.Instance);
                if (Encoding.GetEncoding(936).GetByteCount(输入.输入文字) > 44)
                {
                    return (状态, false, "姓名的CP936编码超过44字节。");
                }

                var 人物 = 状态.队伍与人物.人物.ToArray();
                人物[0] = 人物[0] with { 姓名 = 输入.输入文字 };
                状态 = 状态 with
                {
                    队伍与人物 = 状态.队伍与人物 with { 人物 = 人物 },
                };
                break;
            case 剧本等待类型.R人物移动:
            case 剧本等待类型.战场:
                if (!输入.外部任务已完成)
                {
                    return (状态, false, null);
                }

                break;
            case 剧本等待类型.单挑:
                if (!输入.外部任务已完成)
                {
                    return (状态, false, null);
                }

                if (状态.单挑.结果码 is null)
                {
                    return (状态, false, "单挑系统还没有给出胜负，不能提前完成等待。");
                }

                // 原引擎把单挑结果写回保留整数变量4084，后续EEX正是读取
                // 这个变量来分别执行失败、胜利和平手剧情。
                状态 = 写整数变量(状态, 4084, 状态.单挑.结果码.Value);
                break;
            default:
                return (状态, false, $"不能完成等待类型{状态.剧本解释器.等待类型}。");
        }

        return (
            状态 with
            {
                剧本解释器 = 状态.剧本解释器 with
                {
                    等待类型 = 剧本等待类型.无,
                    等待任务ID = null,
                    等待数据 = null,
                },
            },
            true,
            null);
    }

    private 剧本等待请求 建立等待请求(游戏状态 状态)
    {
        var 命令 = 当前命令(状态);
        var 数据 = 状态.剧本解释器.等待数据!;
        return new(
            状态.剧本解释器.等待任务ID!.Value,
            状态.剧本解释器.等待类型,
            命令.名称,
            命令.指令号,
            命令.全局序号,
            数据.输入文本,
            数据.选项);
    }

    private 单步结果 记录条件(
        游戏状态 状态,
        EEX命令 命令,
        bool 结果,
        string 说明)
    {
        var 新状态 = 写最近条件(状态, 命令, 结果, 命令.子块 is null);
        if (命令.子块 is null)
        {
            return 继续(新状态, 说明);
        }

        return 结果
            ? 进入子块(新状态, 命令, 说明)
            : 跳过子块(新状态, 命令, 说明);
    }

    private static 游戏状态 写最近条件(
        游戏状态 状态,
        EEX命令 命令,
        bool 结果,
        bool 累计 = true)
    {
        var 原累计 = 累计条件(状态) ?? true;
        var 栈 = 状态.剧本解释器.栈
            .Where(帧 => 帧.类型 is not ("最近条件" or "累计条件"))
            .Append(new 解释器栈帧("最近条件", 命令.全局序号, 0, 结果, null));
        if (累计)
        {
            栈 = 栈.Append(
                new 解释器栈帧(
                    "累计条件",
                    命令.全局序号,
                    0,
                    原累计 && 结果,
                    null));
        }

        return 状态 with
        {
            剧本解释器 = 状态.剧本解释器 with { 栈 = 栈.ToArray() },
        };
    }

    private static bool? 最近条件(游戏状态 状态) =>
        状态.剧本解释器.栈.LastOrDefault(帧 => 帧.类型 == "最近条件")?.条件结果;

    private static bool? 累计条件(游戏状态 状态) =>
        状态.剧本解释器.栈.LastOrDefault(帧 => 帧.类型 == "累计条件")?.条件结果;

    private static 游戏状态 结束条件组(游戏状态 状态, bool? 结果)
    {
        var 栈 = 状态.剧本解释器.栈
            .Where(帧 => 帧.类型 is not ("最近条件" or "累计条件"))
            .ToList();
        if (结果 is not null)
        {
            栈.Add(new 解释器栈帧("最近条件", -1, 0, 结果, null));
        }

        return 状态 with
        {
            剧本解释器 = 状态.剧本解释器 with { 栈 = 栈 },
        };
    }

    private 单步结果 进入子块(游戏状态 状态, EEX命令 命令, string 说明)
    {
        if (命令.子块 is null || 命令.子块.命令.Count == 0)
        {
            throw new InvalidOperationException($"命令{命令.全局序号}没有可进入的子块。");
        }

        return new(
            设置当前位置(状态, 命令.子块.命令[0]),
            null,
            true,
            null,
            null,
            说明);
    }

    private 单步结果 跳过子块(游戏状态 状态, EEX命令 命令, string 说明)
    {
        var 末尾 = 子树最后命令(命令);
        var 下一条 = 找下一条(状态, 末尾);
        return 下一条 is null
            ? 终止(状态, 剧本推进结果类型.场景结束, 说明)
            : new(设置当前位置(状态, 下一条), null, true, null, null, 说明);
    }

    private 游戏状态 移到下一条(游戏状态 状态, EEX命令 命令)
    {
        var 下一条 = 找下一条(状态, 命令);
        if (下一条 is null)
        {
            return 状态 with
            {
                剧本解释器 = 状态.剧本解释器 with { 正在执行 = false },
            };
        }

        return 设置当前位置(状态, 下一条);
    }

    private EEX命令? 找下一条(游戏状态 状态, EEX命令 命令)
    {
        var 剧本 = 模组.取得剧本(状态.剧本解释器.剧本文件);
        var 当前场景 = 剧本.场景[状态.剧本解释器.场景号 - 1];
        var 当前段 = 当前场景.段[状态.剧本解释器.段号 - 1];
        var 命令列表 = 展平(当前段.命令).ToArray();
        var 位置 = Array.FindIndex(命令列表, 项 => 项.全局序号 == 命令.全局序号);
        return 位置 >= 0 && 位置 + 1 < 命令列表.Length
            ? 命令列表[位置 + 1]
            : null;
    }

    private EEX命令 当前命令(游戏状态 状态)
    {
        var 剧本 = 模组.取得剧本(状态.剧本解释器.剧本文件);
        return 展平(剧本.场景[状态.剧本解释器.场景号 - 1]
                .段[状态.剧本解释器.段号 - 1].命令)
            .Single(命令 => 命令.全局序号 == 状态.剧本解释器.当前命令全局序号);
    }

    private static 游戏状态 设置当前位置(游戏状态 状态, EEX命令 命令) =>
        状态 with
        {
            剧本解释器 = 状态.剧本解释器 with
            {
                当前命令全局序号 = 命令.全局序号,
                当前命令原文件偏移 = 命令.文件内偏移,
            },
        };

    private 剧本推进结果 失败(
        游戏状态 状态,
        EEX命令 命令,
        string 说明,
        IReadOnlyList<剧本跟踪项> 跟踪)
    {
        var 错误状态 = 状态 with
        {
            错误与诊断 = 状态.错误与诊断 with
            {
                可以继续运行 = false,
                最近错误系统 = "EEX解释器",
                最近错误说明 =
                    $"{说明} 剧本={命令.剧本文件}，偏移=0x{命令.文件内偏移:X}，"
                    + $"命令={命令.全局序号}/0x{命令.指令号:X2}，参数数={命令.参数.Count}。",
                最近剧本文件 = 命令.剧本文件,
                最近命令全局序号 = 命令.全局序号,
                最近命令原文件偏移 = 命令.文件内偏移,
            },
        };
        return new(错误状态, 剧本推进结果类型.错误, null, 跟踪);
    }

    private static 剧本跟踪项 建立跟踪(
        游戏状态 状态,
        EEX命令 命令,
        string 结果) =>
        new(
            状态.剧本解释器.剧本文件,
            状态.剧本解释器.场景号,
            状态.剧本解释器.段号,
            命令.全局序号,
            命令.文件内偏移,
            命令.指令号,
            命令.名称,
            结果);

    private static 单步结果 继续(游戏状态 状态, string 说明) =>
        new(状态, null, false, null, null, 说明);

    private static 单步结果 终止(
        游戏状态 状态,
        剧本推进结果类型 类型,
        string 说明) =>
        new(
            状态 with
            {
                剧本解释器 = 状态.剧本解释器 with { 正在执行 = false },
            },
            类型,
            false,
            null,
            null,
            说明);

    private static int 数值(EEX命令 命令, int 位置)
    {
        if (位置 < 0 || 位置 >= 命令.参数.Count)
        {
            throw new InvalidOperationException($"参数{位置}不是数值。");
        }

        return 命令.参数[位置].数值
            ?? throw new InvalidOperationException($"参数{位置}不是数值。");
    }

    private static string 文本(EEX命令 命令, int 位置)
    {
        if (位置 < 0 || 位置 >= 命令.参数.Count)
        {
            throw new InvalidOperationException($"参数{位置}不是文字。");
        }

        return 命令.参数[位置].文本
            ?? throw new InvalidOperationException($"参数{位置}不是文字。");
    }

    private static IReadOnlyList<int> 数组(EEX命令 命令, int 位置)
    {
        if (位置 < 0 || 位置 >= 命令.参数.Count)
        {
            throw new InvalidOperationException($"参数{位置}不是变量数组。");
        }

        return 命令.参数[位置].数组
            ?? throw new InvalidOperationException($"参数{位置}不是变量数组。");
    }

    private static void 要求参数数(EEX命令 命令, int 数量)
    {
        if (命令.参数.Count < 数量)
        {
            throw new InvalidOperationException($"至少需要{数量}个参数，实际只有{命令.参数.Count}个。");
        }
    }

    private static void 检查人物(游戏状态 状态, int 人物号)
    {
        if (人物号 < 0 || 人物号 >= 状态.队伍与人物.人物.Count)
        {
            throw new InvalidOperationException($"人物号{人物号}越界。");
        }
    }

    private static void 检查索引<T>(T[] 数组, int 索引, string 名称)
    {
        if (索引 < 0 || 索引 >= 数组.Length)
        {
            throw new InvalidOperationException($"{名称}编号{索引}越界。");
        }
    }

    private static bool 读取布尔变量(游戏状态 状态, int 编号)
    {
        if (编号 < 0)
        {
            throw new InvalidOperationException($"布尔变量编号{编号}越界。");
        }

        return 编号 < 状态.全局剧情.布尔变量.Length
            ? 状态.全局剧情.布尔变量[编号]
            : 状态.全局剧情.全局兼容状态
                .LastOrDefault(项 => 项.名称 == $"布尔变量:{编号}")?.值 != 0;
    }

    private static 游戏状态 写布尔变量(游戏状态 状态, int 编号, bool 值)
    {
        if (编号 < 0)
        {
            throw new InvalidOperationException($"布尔变量编号{编号}越界。");
        }

        if (编号 < 状态.全局剧情.布尔变量.Length)
        {
            var 变量 = (bool[])状态.全局剧情.布尔变量.Clone();
            变量[编号] = 值;
            return 状态 with
            {
                全局剧情 = 状态.全局剧情 with { 布尔变量 = 变量 },
            };
        }

        var 名称 = $"布尔变量:{编号}";
        var 扩展 = 状态.全局剧情.全局兼容状态
            .Where(项 => 项.名称 != 名称)
            .Append(new 命名整数状态(名称, 值 ? 1 : 0))
            .ToArray();
        return 状态 with
        {
            全局剧情 = 状态.全局剧情 with { 全局兼容状态 = 扩展 },
        };
    }

    private static int 读取变量值(游戏状态 状态, int 类型, int 原值) =>
        类型 switch
        {
            0 => 原值,
            1 or 2 or 3 => 读取稳定引用(状态, 原值),
            4 or 5 => 读取整数变量(状态, 原值),
            _ => throw new InvalidOperationException($"不认识变量值类型{类型}。"),
        };

    private static int 读取整数变量(游戏状态 状态, int 编号)
    {
        if (编号 < 0)
        {
            throw new InvalidOperationException($"整数变量编号{编号}越界。");
        }

        return 编号 < 状态.全局剧情.整数变量.Length
            ? 状态.全局剧情.整数变量[编号]
            : 状态.全局剧情.全局兼容状态
                .LastOrDefault(项 => 项.名称 == $"整数变量:{编号}")?.值 ?? 0;
    }

    private static 游戏状态 写整数变量(游戏状态 状态, int 编号, int 值)
    {
        if (编号 < 0)
        {
            throw new InvalidOperationException($"整数变量编号{编号}越界。");
        }

        if (编号 < 状态.全局剧情.整数变量.Length)
        {
            var 变量 = (int[])状态.全局剧情.整数变量.Clone();
            变量[编号] = 值;
            return 状态 with
            {
                全局剧情 = 状态.全局剧情 with { 整数变量 = 变量 },
            };
        }

        var 名称 = $"整数变量:{编号}";
        var 扩展 = 状态.全局剧情.全局兼容状态
            .Where(项 => 项.名称 != 名称)
            .Append(new 命名整数状态(名称, 值))
            .ToArray();
        return 状态 with
        {
            全局剧情 = 状态.全局剧情 with { 全局兼容状态 = 扩展 },
        };
    }

    private static int 读取稳定引用(游戏状态 状态, int 编号)
    {
        if (编号 < 0)
        {
            throw new InvalidOperationException($"指针兼容变量编号{编号}越界。");
        }

        return 状态.全局剧情.稳定引用变量
            .LastOrDefault(项 => 项.变量号 == 编号)?.原始32位值 ?? 0;
    }

    private static 游戏状态 写稳定引用(游戏状态 状态, int 编号, int 值)
    {
        if (编号 < 0)
        {
            throw new InvalidOperationException($"指针兼容变量编号{编号}越界。");
        }

        var 引用 = 状态.全局剧情.稳定引用变量
            .Where(项 => 项.变量号 != 编号)
            .Append(new 稳定引用变量(编号, 稳定引用类型.原始整数, 值, null))
            .ToArray();
        return 状态 with
        {
            全局剧情 = 状态.全局剧情 with { 稳定引用变量 = 引用 },
        };
    }

    private static int 读取全局值(游戏状态 状态, int 类别) =>
        类别 switch
        {
            0 => 状态.背包和金钱.金钱,
            1 => 状态.全局剧情.章节,
            2 => 状态.全局剧情.红蓝条,
            _ => 状态.全局剧情.全局兼容状态
                .LastOrDefault(项 => 项.名称 == $"全局类别{类别}")?.值 ?? 0,
        };

    private static bool 比较剧本值(int 左, int 比较, int 右) =>
        比较 switch
        {
            0 => 左 >= 右,
            1 => 左 < 右,
            2 => 左 == 右,
            3 => 左 != 右,
            _ => throw new InvalidOperationException($"不认识比较方式{比较}。"),
        };

    private static bool 比较变量值(int 左, int 比较, int 右) =>
        比较 switch
        {
            0 => 左 == 右,
            1 => 左 >= 右,
            2 => 左 <= 右,
            3 => 左 != 右,
            _ => throw new InvalidOperationException($"不认识变量比较方式{比较}。"),
        };

    private static int 计算(int 左, int 运算, int 右) =>
        运算 switch
        {
            0 => 右,
            1 => checked(左 + 右),
            2 => checked(左 - 右),
            3 => checked(左 * 右),
            4 when 右 != 0 => 左 / 右,
            5 when 右 != 0 => 左 % 右,
            4 or 5 => throw new InvalidOperationException("除法或取余的右值不能为0。"),
            _ => throw new InvalidOperationException($"不认识变量运算{运算}。"),
        };

    private static int 计算变量运算(int 左, int 运算, int 右) =>
        运算 switch
        {
            0 => checked(左 + 右),
            1 => checked(左 - 右),
            2 => 右,
            3 => checked(左 * 右),
            4 when 右 != 0 => 左 / 右,
            5 when 右 != 0 => 左 % 右,
            6 => Math.Max(左, 右),
            4 or 5 => throw new InvalidOperationException("除法或取余的右值不能为0。"),
            _ => throw new InvalidOperationException($"不认识变量运算{运算}。"),
        };

    private static 单步结果 设置命名全局值(
        游戏状态 状态,
        string 名称,
        int 值,
        string 说明)
    {
        var 全局 = 状态.全局剧情.全局兼容状态
            .Where(项 => 项.名称 != 名称)
            .Append(new 命名整数状态(名称, 值))
            .ToArray();
        return 继续(
            状态 with
            {
                全局剧情 = 状态.全局剧情 with { 全局兼容状态 = 全局 },
            },
            说明);
    }

    private static 装备运行状态 建立装备(int 物品号, int 等级) =>
        new(物品号 < 0 ? null : 物品号, Math.Max(0, 等级), 0);

    private static Guid 建立等待任务ID(
        游戏状态 状态,
        EEX命令 命令,
        剧本等待类型 类型)
    {
        var 原文 = string.Join(
            "|",
            状态.身份与版本.本局ID,
            状态.身份与版本.状态代次,
            命令.剧本文件,
            命令.全局序号,
            (int)类型);
        var 摘要 = SHA256.HashData(Encoding.UTF8.GetBytes(原文));
        return new Guid(摘要.AsSpan(0, 16));
    }

    private static EEX命令 子树最后命令(EEX命令 命令) =>
        命令.子块 is null || 命令.子块.命令.Count == 0
            ? 命令
            : 子树最后命令(命令.子块.命令[^1]);

    private static IEnumerable<EEX命令> 展平(IEnumerable<EEX命令> 命令)
    {
        foreach (var 当前 in 命令)
        {
            yield return 当前;
            if (当前.子块 is not null)
            {
                foreach (var 子命令 in 展平(当前.子块.命令))
                {
                    yield return 子命令;
                }
            }
        }
    }

    private sealed record 单步结果(
        游戏状态 状态,
        剧本推进结果类型? 类型,
        bool 已经移动指针,
        剧本等待请求? 等待,
        string? 错误,
        string 说明);
}
