using System.Runtime.CompilerServices;
using System.Security.Cryptography;
using 引擎.核心.模组;
using 引擎.核心.存档;
using 引擎.核心.状态;
using 引擎.导入.当前版本;
using 引擎.导入.模组包;
using 引擎.剧本;
using 引擎.数据.当前版本;
using 引擎.数据.模组包;
using 引擎.战斗;

namespace 引擎.导入测试;

public sealed class 原版高编号职业兵种改变跨宽度测试
{
    private const string 唯一产物祖先 = "D:/BL/个人工具/曹操_新金庸/TTTTTTTTTT";
    private static readonly Guid 固定本局ID = Guid.Parse("52524081-ffff-0000-0000-000000000001");
    private static readonly DateTimeOffset 固定时间 = DateTimeOffset.UnixEpoch;

    [Fact]
    [Trait("类别", "真实模组")]
    public void 正式写出的职业二五五窗口让兵种改变保留DWORD和BYTE宽度并可保存()
    {
        const int 人物号 = 0;
        const int 职业号 = byte.MaxValue;
        const int 等级 = 121;
        const uint 期望长期HP = 65790;
        const int 期望长期MP = 254;
        var 模组目录 = Environment.GetEnvironmentVariable("E5_TEST_MOD_DIR");
        Assert.False(string.IsNullOrWhiteSpace(模组目录));
        var 包目录 = 建立测试产物目录("career-eex-52-4081-width-package-r1-");
        try
        {
            var 导入 = 新金庸第一阶段导入器.尝试从目录导入(模组目录!);
            Assert.True(
                导入.成功,
                string.Join(Environment.NewLine, 导入.问题.Select(问题 => $"{问题.代码}: {问题.说明}")));
            var 写出 = 新金庸MOD包写入器.尝试写出(
                建立受控跨宽度数据集(导入.值!, 人物号),
                包目录,
                固定时间);
            Assert.True(
                写出.成功,
                string.Join(Environment.NewLine, 写出.问题.Select(问题 => $"{问题.代码}: {问题.说明}")));

            var 模组 = 只读模组包.打开(包目录);
            Assert.Equal(255, 模组.职业兼容窗口.窗口字节[8932]);
            Assert.Equal(255, 模组.职业兼容窗口.窗口字节[8933]);
            Assert.Equal(
                Convert.ToHexStringLower(SHA256.HashData(模组.职业兼容窗口.窗口字节)),
                模组.职业兼容窗口.窗口SHA256);
            Assert.Equal((ushort)34935, 模组.DATA.人物[人物号].初始HP);
            Assert.Equal(119, 模组.DATA.人物[人物号].初始MP);

            var (场景号, 段号, 命令) = 查找兵种改变命令(模组.取得剧本("R_00.EEX"));
            Assert.Equal((人物号, 职业号),
                (Assert.IsType<int>(命令.参数[0].数值), Assert.IsType<int>(命令.参数[1].数值)));
            var 解释器 = new 第一阶段EEX解释器(模组);
            var 状态 = 建立活动状态(模组, 人物号, 等级);
            状态 = 解释器.装入剧本(
                状态,
                new 剧本请求(剧本类别.R剧情, 0),
                "正式writer职业255跨宽度受控协议边界");
            状态 = 定位到命令(状态, 场景号, 段号, 命令);
            var 原随机 = 状态.随机数;

            var (存档路径, 存档目录, 期望JSON, 旧状态) = 正式执行断言并写出(
                解释器, 状态, 模组, 原随机, 人物号, 职业号, 等级, 期望长期HP, 期望长期MP);
            强制确认旧状态已释放(旧状态);
            try
            {
                var 读取 = 新引擎存档读取器.尝试读取(存档路径, 模组);
                Assert.True(读取.成功, 读取.错误?.说明);
                var 回读 = Assert.IsType<游戏状态>(读取.状态);
                Assert.False(旧状态.TryGetTarget(out var 旧根) && ReferenceEquals(旧根, 回读));
                var 期望 = 模组包Json.反序列化<游戏状态>(期望JSON);
                Assert.NotSame(期望, 回读);
                Assert.True(游戏状态比较器.比较(期望, 回读).完全一致);
                断言完整随机相等(期望.随机数, 回读.随机数);
            }
            finally
            {
                清理受限临时目录(存档目录, "career-eex-52-4081-width-save-r1-");
                Assert.False(Directory.Exists(Path.GetFullPath(存档目录)));
            }
        }
        finally
        {
            清理受限临时目录(包目录, "career-eex-52-4081-width-package-r1-");
        }
    }

    private static 新金庸第一阶段数据集 建立受控跨宽度数据集(
        新金庸第一阶段数据集 原数据集,
        int 人物号)
    {
        var 原人物 = 原数据集.E5.DATA.人物[人物号];
        var 人物原始 = 原人物.原始记录.ToArray();
        const ushort 初始HP = 34935;
        const byte 初始MP = 119;
        人物原始[0x17] = unchecked((byte)初始HP);
        人物原始[0x18] = unchecked((byte)(初始HP >> 8));
        人物原始[0x19] = 初始MP;
        var 人物 = 原数据集.E5.DATA.人物.ToArray();
        人物[人物号] = 原人物 with
        {
            初始HP = 初始HP,
            初始MP = 初始MP,
            原始记录 = 人物原始,
        };

        var 职业详细 = 原数据集.E5.DATA.职业详细.ToArray();
        foreach (var 职业号 in new[] { 0, 40 })
        {
            var 原职业 = 职业详细[职业号];
            var 职业原始 = 原职业.原始记录.ToArray();
            职业原始[7] = 0;
            职业原始[8] = 0;
            职业详细[职业号] = 原职业 with
            {
                HP成长 = 0,
                MP成长 = 0,
                原始记录 = 职业原始,
            };
        }

        var 招式 = 原数据集.E5.DATA.招式.ToArray();
        var 原招式 = 招式[38];
        var 招式原始 = 原招式.原始记录.ToArray();
        var 学习等级 = 原招式.八十职业学习等级.ToArray();
        招式原始[46] = byte.MaxValue;
        招式原始[47] = byte.MaxValue;
        学习等级[29] = byte.MaxValue;
        学习等级[30] = byte.MaxValue;
        招式[38] = 原招式 with
        {
            八十职业学习等级 = 学习等级,
            原始记录 = 招式原始,
        };

        var DATA = 原数据集.E5.DATA with
        {
            人物 = 人物,
            职业详细 = 职业详细,
            招式 = 招式,
        };
        var DATA来源SHA = 计算受控DATA来源SHA(DATA);
        var 数据集 = 原数据集 with
        {
            E5 = 原数据集.E5 with
            {
                DATA = DATA,
                原始文件 = 同步文件SHA(原数据集.E5.原始文件, "DATA.E5", DATA来源SHA),
            },
            原始文件 = 同步文件SHA(原数据集.原始文件, "DATA.E5", DATA来源SHA),
        };

        var 原R零零 = 数据集.剧本.文件.Single(项 => 项.文件 == "R_00.EEX");
        var 原位置 = 查找兵种改变命令(原R零零);
        var 受控命令 = 原位置.命令 with
        {
            参数 = 原位置.命令.参数.Select((参数, 位置) =>
                参数 with { 数值 = 位置 == 0 ? 人物号 : byte.MaxValue }).ToArray(),
        };
        var 受控R零零 = 原R零零 with
        {
            场景 = 原R零零.场景.Select(场景 => 场景 with
            {
                段 = 场景.段.Select(段 => 段 with
                {
                    命令 = 段.命令.Select(命令 =>
                        替换命令(命令, 受控命令.全局序号, 受控命令)).ToArray(),
                }).ToArray(),
            }).ToArray(),
        };
        var R零零来源 = 模组包Json.序列化(受控R零零);
        var R零零SHA = Convert.ToHexStringLower(SHA256.HashData(R零零来源));
        return 数据集 with
        {
            剧本 = 数据集.剧本 with
            {
                文件 = 数据集.剧本.文件.Select(项 =>
                    项.文件 == "R_00.EEX" ? 受控R零零 : 项).ToArray(),
            },
            原始文件 = 同步文件SHA(
                数据集.原始文件,
                "R_00.EEX",
                R零零SHA,
                R零零来源.Length,
                "真实0x52模板的受控typed跨宽度协议边界；不冒充原始EEX文件身份"),
        };
    }

    private static 游戏状态 建立活动状态(只读模组包 模组, int 人物号, int 等级)
    {
        var 状态 = 新游戏状态工厂.建立(模组, 固定本局ID, 固定时间);
        var 人物 = 状态.队伍与人物.人物.ToArray();
        var 原人物 = 人物[人物号] with
        {
            等级 = 等级,
            武器 = new 装备运行状态(null, 0, 0),
            防具 = new 装备运行状态(null, 0, 0),
            辅助 = new 装备运行状态(null, 0, 0),
        };
        人物[人物号] = 原人物;
        var 单位 = new 战场单位状态(
            0, 人物号, 战场阵营.我军, new 坐标(5, 5), 0, true, 1, 1, true,
            原人物.职业号, 等级, -1, -1, -1, "原脚本方针0", null, null, 0,
            原人物.SP, 原人物.经验, [], 原版活动类型: 2);
        var (地图宽, 地图高) = 模组.取得战场地图尺寸(状态.战场.地图号);
        var 占用表 = 原版战场占用表规则.写入(
            原版战场占用表规则.建立空表(),
            地图宽,
            地图高,
            单位.坐标,
            单位.记录号,
            单位.原版活动类型);
        return 写扩展整数(
            状态 with
            {
                队伍与人物 = 状态.队伍与人物 with { 人物 = 人物 },
                战场 = 状态.战场 with
                {
                    进行中 = true,
                    实例ID = Guid.Parse("52524081-ffff-0000-0000-000000000052"),
                    单位 = [单位],
                    原版地图占用表 = 占用表,
                    临时全局值 = [new 命名整数状态("天气类别", 0)],
                },
            },
            4081,
            1);
    }

    [MethodImpl(MethodImplOptions.NoInlining | MethodImplOptions.NoOptimization)]
    private static (string 文件路径, string 临时目录, byte[] 期望JSON, WeakReference<游戏状态> 旧状态)
        正式执行断言并写出(
            第一阶段EEX解释器 解释器,
            游戏状态 输入状态,
            只读模组包 模组,
            随机数状态 原随机,
            int 人物号,
            int 职业号,
            int 等级,
            uint 期望长期HP,
            int 期望长期MP)
    {
        var 结果 = 解释器.执行当前已装入命令(输入状态);
        Assert.Null(结果.错误);
        Assert.Equal(0x52, 结果.命令.指令号);
        var 新人物 = 结果.状态.队伍与人物.人物[人物号];
        var 新单位 = Assert.Single(结果.状态.战场.单位);
        Assert.Equal((职业号, 等级, 期望长期HP, 期望长期MP),
            (新人物.职业号, 新人物.等级, 新人物.长期HP, 新人物.长期MP));
        Assert.Equal((职业号, 等级, 254, 期望长期MP),
            (新单位.职业号, 新单位.等级, 新单位.HP, 新单位.MP));
        var 特殊效果 = new 当前版本特殊效果规则(模组);
        Assert.Equal(特殊效果.计算最大HP(新单位, 新人物), 新单位.HP);
        Assert.Equal(特殊效果.计算最大MP(新单位, 新人物), 新单位.MP);
        Assert.Equal((-1, -1, -1), (新单位.武器号, 新单位.防具号, 新单位.辅助号));
        Assert.Equal(
            Enumerable.Range(0, 5).Select(位置 => 人物长期能力计算器.读取人物长期值(新人物, 位置)),
            Enumerable.Range(0, 5).Select(位置 =>
                新单位.临时状态.Last(项 =>
                    项.名称 == $"{人物长期能力计算器.状态名称前缀}{位置}").值));
        断言完整随机相等(原随机, 结果.状态.随机数);
        var 期望JSON = 模组包Json.序列化(结果.状态);
        var 旧状态 = new WeakReference<游戏状态>(结果.状态);
        var 临时目录 = 建立测试产物目录("career-eex-52-4081-width-save-r1-");
        var 写出 = 新引擎存档写入器.保存(
            结果.状态,
            模组,
            临时目录,
            null,
            "0x52职业255跨宽度账本",
            "",
            固定时间,
            Guid.Parse("52524081-ffff-0000-0000-000000000053"));
        return (写出.文件路径, 临时目录, 期望JSON, 旧状态);
    }

    private static void 强制确认旧状态已释放(WeakReference<游戏状态> 旧状态)
    {
        GC.Collect(2, GCCollectionMode.Forced, blocking: true, compacting: true);
        GC.WaitForPendingFinalizers();
        GC.Collect(2, GCCollectionMode.Forced, blocking: true, compacting: true);
        Assert.False(旧状态.TryGetTarget(out _));
    }

    private static (int 场景号, int 段号, EEX命令 命令) 查找兵种改变命令(EEX剧本 剧本)
    {
        foreach (var 场景 in 剧本.场景)
        {
            foreach (var 段 in 场景.段)
            {
                var 命令 = 展平命令(段.命令).FirstOrDefault(项 =>
                    项.指令号 == 0x52 && 项.参数.Count == 2);
                if (命令 is not null)
                {
                    return (场景.场景号, 段.段号, 命令);
                }
            }
        }
        throw new Xunit.Sdk.XunitException("正式R_00.EEX没有两参数0x52模板。");
    }

    private static EEX命令 替换命令(EEX命令 命令, int 全局序号, EEX命令 受控命令) =>
        命令.全局序号 == 全局序号
            ? 受控命令
            : 命令.子块 is null
                ? 命令
                : 命令 with
                {
                    子块 = 命令.子块 with
                    {
                        命令 = 命令.子块.命令.Select(项 =>
                            替换命令(项, 全局序号, 受控命令)).ToArray(),
                    },
                };

    private static IEnumerable<EEX命令> 展平命令(IEnumerable<EEX命令> 命令)
    {
        foreach (var 当前 in 命令)
        {
            yield return 当前;
            if (当前.子块 is null)
            {
                continue;
            }
            foreach (var 子命令 in 展平命令(当前.子块.命令))
            {
                yield return 子命令;
            }
        }
    }

    private static 游戏状态 定位到命令(
        游戏状态 状态,
        int 场景号,
        int 段号,
        EEX命令 命令) =>
        状态 with
        {
            剧本解释器 = 状态.剧本解释器 with
            {
                场景号 = 场景号,
                段号 = 段号,
                事件路径 = [],
                栈 = [],
                当前命令全局序号 = 命令.全局序号,
                当前命令原文件偏移 = 命令.文件内偏移,
                等待类型 = 剧本等待类型.无,
                等待任务ID = null,
                等待数据 = null,
            },
        };

    private static 游戏状态 写扩展整数(游戏状态 状态, int 编号, int 值)
    {
        var 名称 = $"整数变量:{编号}";
        return 状态 with
        {
            全局剧情 = 状态.全局剧情 with
            {
                全局兼容状态 = 状态.全局剧情.全局兼容状态
                    .Where(项 => 项.名称 != 名称)
                    .Append(new 命名整数状态(名称, 值))
                    .ToArray(),
            },
        };
    }

    private static string 计算受控DATA来源SHA(DATA字段表 DATA) =>
        Convert.ToHexStringLower(SHA256.HashData(
            DATA.人物.SelectMany(项 => 项.原始记录)
                .Concat(DATA.职业详细.SelectMany(项 => 项.原始记录))
                .Concat(DATA.职业地形.SelectMany(项 => 项.原始记录))
                .Concat(DATA.招式.SelectMany(项 => 项.原始记录))
                .ToArray()));

    private static 原始文件清单项[] 同步文件SHA(
        IReadOnlyList<原始文件清单项> 原始文件,
        string 文件名,
        string SHA,
        int? 字节数 = null,
        string? 职责 = null) =>
        原始文件.Select(项 =>
            string.Equals(
                Path.GetFileName(项.相对路径.Replace('\\', '/')),
                文件名,
                StringComparison.OrdinalIgnoreCase)
                ? 项 with
                {
                    SHA256 = SHA,
                    字节数 = 字节数 ?? 项.字节数,
                    职责 = 职责 ?? 项.职责,
                }
                : 项).ToArray();

    private static void 断言完整随机相等(随机数状态 期望, 随机数状态 实际)
    {
        Assert.Equal(期望.全局随机状态, 实际.全局随机状态);
        Assert.Equal(期望.当前回合概率表, 实际.当前回合概率表);
        Assert.Equal(期望.我方表位置, 实际.我方表位置);
        Assert.Equal(期望.敌方表位置, 实际.敌方表位置);
        Assert.Equal(期望.当前使用方, 实际.当前使用方);
        Assert.Equal(期望.随机消耗序号, 实际.随机消耗序号);
        Assert.Equal(期望.当前动作, 实际.当前动作);
        Assert.Equal(期望.攻击轮次, 实际.攻击轮次);
        Assert.Equal(期望.目标位置, 实际.目标位置);
        Assert.Equal(期望.概率来源阶段, 实际.概率来源阶段);
    }

    private static void 清理受限临时目录(string 目录, string 前缀)
    {
        var 完整目录 = Path.GetFullPath(目录);
        var 临时根 = 取得测试产物根();
        var 父目录 = Path.GetDirectoryName(完整目录);
        var 目录名 = Path.GetFileName(完整目录);
        if (Directory.Exists(完整目录)
            && string.Equals(父目录, 临时根, StringComparison.OrdinalIgnoreCase)
            && 目录名.StartsWith(前缀, StringComparison.Ordinal))
        {
            Directory.Delete(完整目录, recursive: true);
        }
    }

    private static string 建立测试产物目录(string 前缀) =>
        Path.Combine(取得测试产物根(), $"{前缀}{Guid.NewGuid():N}");

    private static string 取得测试产物根()
    {
        var 原始根 = Environment.GetEnvironmentVariable("E5_TEST_ARTIFACT_DIR");
        if (string.IsNullOrWhiteSpace(原始根) || !Path.IsPathFullyQualified(原始根))
        {
            throw new InvalidOperationException("E5_TEST_ARTIFACT_DIR必须是唯一产物根内的绝对路径。");
        }

        var 完整根 = Path.TrimEndingDirectorySeparator(Path.GetFullPath(原始根));
        var 祖先 = Path.TrimEndingDirectorySeparator(Path.GetFullPath(唯一产物祖先));
        var 祖先前缀 = 祖先 + Path.DirectorySeparatorChar;
        if (!string.Equals(完整根, 祖先, StringComparison.OrdinalIgnoreCase)
            && !完整根.StartsWith(祖先前缀, StringComparison.OrdinalIgnoreCase))
        {
            throw new InvalidOperationException("E5_TEST_ARTIFACT_DIR越出唯一产物根。");
        }

        Directory.CreateDirectory(完整根);
        return 完整根;
    }
}
