using System.Buffers.Binary;
using System.Reflection;
using System.Security.Cryptography;
using 引擎.核心.存档;
using 引擎.核心.模组;
using 引擎.核心.状态;
using 引擎.剧本;
using 引擎.表现.MonoGame;
using 引擎.数据.当前版本;
using 引擎.数据.模组包;
using 引擎.战斗;

namespace 引擎.基础测试;

public sealed class MonoGame运行外壳测试
{
    private const string 唯一产物根 = "D:/BL/个人工具/曹操_新金庸/TTTTTTTTTT";

    [Fact]
    [Trait("类别", "真实模组")]
    public void State5旧4065扫描读档只确认候选零HP并保留候选持久Barrier()
    {
        var (模组, _, 原候选) = 建立正式离场屏障();
        var 原Barrier = Assert.IsType<战场离场表现屏障状态>(原候选.战场.离场表现屏障);
        var 新零HP = 建立单位(90, 9, 战场阵营.敌军, 2, 0, new 坐标(8, 3));
        var (宽, 高) = 模组.取得战场地图尺寸(原候选.战场.地图号);
        var 候选 = 原候选 with
        {
            战场 = 原候选.战场 with
            {
                单位 = 原候选.战场.单位.Append(新零HP).ToArray(),
                原版地图占用表 = 原版战场占用表规则.写入(
                    原候选.战场.原版地图占用表,
                    宽,
                    高,
                    新零HP.坐标,
                    新零HP.记录号,
                    新零HP.原版活动类型),
            },
        };
        var 候选FIFO = 模组包Json.序列化(候选.战场.表现事件);
        var 候选随机 = 模组包Json.序列化(候选.随机数);
        var 旧扫描 = 建立State5旧4065扫描状态(模组, 原候选);
        var 目录 = Path.Combine(
            Path.GetTempPath(),
            $"曹操传兼容引擎正式读档测试-{Guid.NewGuid():N}");
        try
        {
            var 写出 = 新引擎存档写入器.保存(
                候选,
                模组,
                目录,
                null,
                "state5候选批量确认",
                "",
                new DateTimeOffset(2026, 8, 10, 11, 0, 0, TimeSpan.Zero),
                Guid.Parse("9eeeeeee-eeee-eeee-eeee-eeeeeeeeeeee"));
            using var 宿主 = 建立完整表现正式回读宿主(模组, 旧扫描);

            Assert.True(调用正式读取存档(宿主, 写出.文件路径));

            var 接管后 = 宿主.取得无画面宿主当前可保存规则状态();
            Assert.Equal(3, 接管后.战场.单位.Single(项 => 项.记录号 == 90).原版活动类型);
            Assert.Equal(原Barrier.引用, 接管后.战场.离场表现屏障?.引用);
            Assert.Equal(候选FIFO, 模组包Json.序列化(接管后.战场.表现事件));
            Assert.Equal(候选随机, 模组包Json.序列化(接管后.随机数));
            Assert.NotNull(取得私有字段值(宿主, "State5扫描事务"));
        }
        finally
        {
            安全删除正式读档测试目录(目录);
        }
    }

    [Fact]
    [Trait("类别", "真实模组")]
    public void State5旧状态HP0而候选无新离场时不建立瞬态事务()
    {
        var (模组, _, 来源) = 建立正式离场屏障();
        var 旧扫描 = 建立State5旧4065扫描状态(模组, 来源, 旧目标HP: 0);
        var 候选 = 建立State5清洁战斗状态(模组, 来源, 目标HP: 100);
        候选 = 候选 with
        {
            战场 = 候选.战场 with
            {
                野球拳续执行状态 = null,
                当前选择记录号 = null,
                当前目标记录号 = null,
                玩家待执行动作 = null,
                玩家待执行编号 = null,
            },
        };
        var 候选JSON = 模组包Json.序列化(候选);
        var 目录 = Path.Combine(
            Path.GetTempPath(),
            $"曹操传兼容引擎正式读档测试-{Guid.NewGuid():N}");
        try
        {
            var 写出 = 新引擎存档写入器.保存(
                候选,
                模组,
                目录,
                null,
                "state5丢弃旧零HP",
                "",
                new DateTimeOffset(2026, 8, 10, 11, 1, 0, TimeSpan.Zero),
                Guid.Parse("9fffffff-ffff-ffff-ffff-ffffffffffff"));
            using var 宿主 = 建立完整表现正式回读宿主(模组, 旧扫描);

            Assert.True(调用正式读取存档(宿主, 写出.文件路径));

            Assert.Equal(候选JSON, 模组包Json.序列化(
                宿主.取得无画面宿主当前可保存规则状态()));
            Assert.Null(取得私有字段值(宿主, "State5扫描事务"));
        }
        finally
        {
            安全删除正式读档测试目录(目录);
        }
    }

    [Fact]
    [Trait("类别", "真实模组")]
    public void State5三模式瞬态确认等价且每步严格先于候选双FIFO()
    {
        var (模组, _, 原候选) = 建立正式离场屏障();
        var 候选 = 追加State5零HP单位(模组, 原候选, 90, 9, new 坐标(8, 3));
        候选 = 追加State5零HP单位(模组, 候选, 114, 10, new 坐标(9, 3));
        候选 = 候选 with
        {
            战场 = 候选.战场 with
            {
                雷具表现事件 = [建立雷具表现(候选, 9301)],
            },
        };
        var 旧扫描 = 建立State5旧4065扫描状态(模组, 原候选);
        var 原Barrier = Assert.IsType<战场离场表现屏障状态>(候选.战场.离场表现屏障);
        var 原动作尾 = Assert.IsType<战场动作收尾状态>(候选.战场.动作收尾);
        var 目录 = Path.Combine(
            Path.GetTempPath(),
            $"曹操传兼容引擎正式读档测试-{Guid.NewGuid():N}");
        try
        {
            var 写出 = 新引擎存档写入器.保存(
                候选,
                模组,
                目录,
                null,
                "state5三模式瞬态确认",
                "",
                new DateTimeOffset(2026, 8, 10, 11, 2, 0, TimeSpan.Zero),
                Guid.Parse("91111111-aaaa-bbbb-cccc-111111111111"));
            using var 完整宿主 = 建立完整表现正式回读宿主(模组, 旧扫描);
            using var 快速宿主 = 建立快速表现正式回读宿主(模组, 旧扫描);
            using var 无画面宿主 = 兼容引擎游戏.建立无画面正式回读宿主(
                模组,
                旧扫描,
                out _);
            Assert.True(调用正式读取存档(完整宿主, 写出.文件路径));
            Assert.True(调用正式读取存档(快速宿主, 写出.文件路径));
            Assert.True(调用正式读取存档(无画面宿主, 写出.文件路径));

            // 错Ref、乱序和重复身份必须在任何宿主/规则变化前拒绝。
            var 事务 = 取得私有字段<State5扫描事务>(无画面宿主, "State5扫描事务");
            var 拒绝前 = 模组包Json.序列化(
                无画面宿主.取得无画面宿主当前可保存规则状态());
            Assert.Throws<InvalidOperationException>(() => 无画面宿主.确认State5瞬态表现(
                事务.BarrierRef with { 宿主事务序号 = 事务.BarrierRef.宿主事务序号 + 1 },
                离场表现屏障确认方式.明确快跳,
                事务.完整身份表));
            Assert.Throws<InvalidOperationException>(() => 无画面宿主.确认State5瞬态表现(
                事务.BarrierRef,
                离场表现屏障确认方式.明确快跳,
                事务.完整身份表.Reverse().ToArray()));
            Assert.Throws<InvalidOperationException>(() => 无画面宿主.确认State5瞬态表现(
                事务.BarrierRef,
                离场表现屏障确认方式.明确快跳,
                [事务.完整身份表[0], 事务.完整身份表[0]]));
            Assert.Throws<ArgumentOutOfRangeException>(() => 无画面宿主.确认State5瞬态表现(
                事务.BarrierRef,
                (离场表现屏障确认方式)999,
                事务.完整身份表));
            Assert.Equal(拒绝前, 模组包Json.序列化(
                无画面宿主.取得无画面宿主当前可保存规则状态()));
            Assert.Same(事务, 取得私有字段<State5扫描事务>(无画面宿主, "State5扫描事务"));

            // 瞬态期间手存、自动快照和二次读档必须在文件与父ID变化前拒绝。
            var 文件数 = Directory.GetFiles(目录, "*", SearchOption.AllDirectories).Length;
            var 父ID = 取得私有字段值(无画面宿主, "当前父存档ID");
            Assert.False(调用保存当前游戏(无画面宿主, "state5应拒绝手存"));
            Assert.False(调用保存自动快照(
                无画面宿主,
                无画面宿主.取得无画面宿主当前可保存规则状态(),
                "state5应拒绝自动快照"));
            Assert.False(调用正式读取存档(无画面宿主, 写出.文件路径));
            Assert.Equal(文件数, Directory.GetFiles(目录, "*", SearchOption.AllDirectories).Length);
            Assert.Equal(父ID, 取得私有字段值(无画面宿主, "当前父存档ID"));

            // 完整模式以已播放确认；快速和无画面以明确快跳确认。
            var 完整事务 = 取得私有字段<State5扫描事务>(完整宿主, "State5扫描事务");
            调用私有方法(
                完整宿主,
                "开始播放State5瞬态表现",
                完整宿主.取得无画面宿主当前可保存规则状态(),
                完整事务);
            完整宿主.确认State5瞬态表现(
                完整事务.BarrierRef,
                离场表现屏障确认方式.已播放,
                完整事务.完整身份表);

            var 快速事务 = 取得私有字段<State5扫描事务>(快速宿主, "State5扫描事务");
            快速宿主.确认State5瞬态表现(
                快速事务.BarrierRef,
                离场表现屏障确认方式.明确快跳,
                快速事务.完整身份表);

            var 无画面读档帧 = 无画面宿主.执行一次无画面宿主原子步();
            Assert.False(无画面读档帧.本次消费表现批次);
            var 无画面State5步 = 无画面宿主.执行一次无画面宿主原子步();
            Assert.True(无画面State5步.本次消费表现批次);

            var 完整 = 完整宿主.取得无画面宿主当前可保存规则状态();
            var 快速 = 快速宿主.取得无画面宿主当前可保存规则状态();
            var 无画面 = 无画面宿主.取得无画面宿主当前可保存规则状态();
            Assert.True(游戏状态比较器.比较(完整, 快速).完全一致);
            Assert.True(游戏状态比较器.比较(完整, 无画面).完全一致);
            Assert.Equal(原Barrier.引用, 无画面.战场.离场表现屏障?.引用);
            Assert.Equal(
                模组包Json.序列化(原动作尾),
                模组包Json.序列化(无画面.战场.动作收尾));
            Assert.Single(无画面.战场.雷具表现事件);
            Assert.NotEmpty(无画面.战场.表现事件);
            Assert.Null(取得私有字段值(无画面宿主, "State5扫描事务"));
            Assert.Throws<InvalidOperationException>(() => 无画面宿主.确认State5瞬态表现(
                事务.BarrierRef,
                离场表现屏障确认方式.明确快跳,
                事务.完整身份表));

            var 雷具步 = 无画面宿主.执行一次无画面宿主原子步();
            Assert.True(雷具步.本次消费表现批次);
            Assert.Empty(雷具步.步后可保存规则状态!.战场.雷具表现事件);
            Assert.Equal(原Barrier.引用, 雷具步.步后可保存规则状态.战场.离场表现屏障?.引用);
            var 持久Barrier步 = 无画面宿主.执行一次无画面宿主原子步();
            Assert.True(持久Barrier步.本次消费表现批次);
        }
        finally
        {
            安全删除正式读档测试目录(目录);
        }
    }

    [Theory]
    [InlineData("完整")]
    [InlineData("快速")]
    [InlineData("无画面")]
    [Trait("类别", "真实模组")]
    public void State5确认方式必须匹配完整快速与无画面宿主模式(string 模式)
    {
        var (模组, _, 原候选) = 建立正式离场屏障();
        var 候选 = 追加State5零HP单位(模组, 原候选, 90, 9, new 坐标(8, 3));
        var 旧扫描 = 建立State5旧4065扫描状态(模组, 原候选);
        var 目录 = Path.Combine(
            Path.GetTempPath(),
            $"曹操传兼容引擎正式读档测试-{Guid.NewGuid():N}");
        try
        {
            var 写出 = 新引擎存档写入器.保存(
                候选,
                模组,
                目录,
                null,
                $"state5-{模式}-确认方式门禁",
                "",
                new DateTimeOffset(2026, 8, 10, 11, 2, 30, TimeSpan.Zero),
                Guid.Parse("92222222-aaaa-bbbb-cccc-222222222222"));
            using var 宿主 = 模式 switch
            {
                "完整" => 建立完整表现正式回读宿主(模组, 旧扫描),
                "快速" => 建立快速表现正式回读宿主(模组, 旧扫描),
                _ => 兼容引擎游戏.建立无画面正式回读宿主(模组, 旧扫描, out _),
            };
            Assert.True(调用正式读取存档(宿主, 写出.文件路径));
            var 事务 = 取得私有字段<State5扫描事务>(宿主, "State5扫描事务");

            // 快速/无画面即使内部错误地进入了播放态，也不能伪报“已播放”；
            // 这使测试真正约束宿主模式，而不只命中“尚未开始播放”门。
            if (模式 != "完整")
            {
                调用私有方法(
                    宿主,
                    "开始播放State5瞬态表现",
                    宿主.取得无画面宿主当前可保存规则状态(),
                    事务);
            }

            var 拒绝前状态 = 宿主.取得无画面宿主当前可保存规则状态();
            var 拒绝前JSON = 模组包Json.序列化(拒绝前状态);
            var 拒绝前摘要 = 游戏状态比较器.生成摘要(拒绝前状态).状态SHA256;
            var 错误方式 = 模式 == "完整"
                ? 离场表现屏障确认方式.明确快跳
                : 离场表现屏障确认方式.已播放;

            Assert.Throws<InvalidOperationException>(() => 宿主.确认State5瞬态表现(
                事务.BarrierRef,
                错误方式,
                事务.完整身份表));

            var 拒绝后状态 = 宿主.取得无画面宿主当前可保存规则状态();
            Assert.Equal(拒绝前JSON, 模组包Json.序列化(拒绝后状态));
            Assert.Equal(拒绝前摘要, 游戏状态比较器.生成摘要(拒绝后状态).状态SHA256);
            Assert.Same(事务, 取得私有字段<State5扫描事务>(宿主, "State5扫描事务"));

            if (模式 == "完整")
            {
                调用私有方法(宿主, "开始播放State5瞬态表现", 拒绝后状态, 事务);
                宿主.确认State5瞬态表现(
                    事务.BarrierRef,
                    离场表现屏障确认方式.已播放,
                    事务.完整身份表);
                Assert.Null(取得私有字段值(宿主, "State5扫描事务"));
                Assert.Throws<InvalidOperationException>(() => 宿主.确认State5瞬态表现(
                    事务.BarrierRef,
                    离场表现屏障确认方式.已播放,
                    事务.完整身份表));
            }
        }
        finally
        {
            安全删除正式读档测试目录(目录);
        }
    }

    [Fact]
    [Trait("类别", "真实模组")]
    public void State5新离场与候选持久Barrier同记录时提交前拒绝且旧宿主不变()
    {
        var (模组, _, 原候选) = 建立正式离场屏障();
        var 旧扫描 = 建立State5旧4065扫描状态(模组, 原候选);
        using var 宿主 = 建立完整表现正式回读宿主(模组, 旧扫描);
        var 旧规则 = 模组包Json.序列化(
            宿主.取得无画面宿主当前可保存规则状态());
        var 旧状态机 = 取得私有字段<战斗表现批次状态机>(宿主, "战斗表现批次状态机");
        var 冲突单位 = 原候选.战场.单位.Single(项 => 项.记录号 == 36) with
        {
            HP = 0,
            在场 = true,
            可以行动 = false,
            原版活动类型 = 2,
        };
        var (宽, 高) = 模组.取得战场地图尺寸(原候选.战场.地图号);
        var 冲突候选 = 原候选 with
        {
            战场 = 原候选.战场 with
            {
                单位 = 原候选.战场.单位.Select(项 => 项.记录号 == 36 ? 冲突单位 : 项).ToArray(),
                原版地图占用表 = 原版战场占用表规则.写入(
                    原候选.战场.原版地图占用表,
                    宽,
                    高,
                    冲突单位.坐标,
                    冲突单位.记录号,
                    冲突单位.原版活动类型),
            },
        };
        var 冲突输入 = 模组包Json.序列化(冲突候选);
        var 旧收尾 = Assert.IsType<战场动作收尾状态>(旧扫描.战场.动作收尾);
        var 来源 = new State5扫描来源(
            Assert.IsType<Guid>(旧扫描.战场.实例ID),
            旧收尾.生命周期ID);

        var 异常 = Assert.Throws<InvalidDataException>(() => 调用私有方法(
            宿主,
            "建立State5读档交接计划",
            冲突候选,
            来源));

        Assert.Contains("来源冲突", 异常.Message, StringComparison.Ordinal);
        Assert.Equal(冲突输入, 模组包Json.序列化(冲突候选));
        Assert.Equal(旧规则, 模组包Json.序列化(
            宿主.取得无画面宿主当前可保存规则状态()));
        Assert.Same(旧状态机, 取得私有字段<战斗表现批次状态机>(宿主, "战斗表现批次状态机"));
        Assert.Null(取得私有字段值(宿主, "State5扫描事务"));
    }

    [Fact]
    [Trait("类别", "真实模组")]
    public void State5瞬态结清后下一宿主步才按候选D19续点重派一次()
    {
        var (模组, _, 来源) = 建立正式离场屏障();
        var 旧扫描 = 建立State5旧4065扫描状态(模组, 来源);
        var 候选 = 建立State5清洁战斗状态(模组, 来源, 目标HP: 0);
        候选 = 战场动作收尾器.发布特殊包装四零六五D九(候选);
        var 候选D19 = 模组包Json.序列化(候选.战场.野球拳续执行状态);
        var 候选动作尾 = 模组包Json.序列化(候选.战场.动作收尾);
        var 目录 = Path.Combine(
            Path.GetTempPath(),
            $"曹操传兼容引擎正式读档测试-{Guid.NewGuid():N}");
        try
        {
            var 写出 = 新引擎存档写入器.保存(
                候选,
                模组,
                目录,
                null,
                "state5候选D19重派",
                "",
                new DateTimeOffset(2026, 8, 10, 11, 3, 0, TimeSpan.Zero),
                Guid.Parse("92222222-aaaa-bbbb-cccc-222222222222"));
            using var 宿主 = 兼容引擎游戏.建立无画面正式回读宿主(
                模组,
                旧扫描,
                out _);
            Assert.True(调用正式读取存档(宿主, 写出.文件路径));

            _ = 宿主.执行一次无画面宿主原子步();
            var State5步 = 宿主.执行一次无画面宿主原子步();
            var 结清后 = Assert.IsType<游戏状态>(State5步.步后可保存规则状态);
            Assert.True(State5步.本次消费表现批次);
            Assert.Equal(候选D19, 模组包Json.序列化(结清后.战场.野球拳续执行状态));
            Assert.Equal(候选动作尾, 模组包Json.序列化(结清后.战场.动作收尾));
            Assert.Equal(战斗结果.未结束, 结清后.战场.结果);
            Assert.False(结清后.战场.胜利事件已发布);
            Assert.False(结清后.战场.失败事件已发布);

            var 重派步 = 宿主.执行一次无画面宿主原子步();
            var 重派后 = Assert.IsType<游戏状态>(重派步.步后可保存规则状态);
            Assert.False(重派步.本次消费表现批次);
            Assert.True(重派步.必须结束当前宿主批次);
            Assert.Equal(候选D19, 模组包Json.序列化(重派后.战场.野球拳续执行状态));
            Assert.Equal(战场动作收尾入口.特殊包装四零六五D九, 重派后.战场.动作收尾?.入口);
            Assert.Equal(战场动作收尾阶段.首次S事件扫描, 重派后.战场.动作收尾?.阶段);
            Assert.True(重派后.战场.事件扫描中);
            Assert.True(
                重派后.剧本解释器.正在执行
                || 重派后.剧本解释器.等待类型 != 剧本等待类型.无);
        }
        finally
        {
            安全删除正式读档测试目录(目录);
        }
    }

    [Fact]
    [Trait("类别", "真实模组")]
    public void 旧完整普通批次播放中正式读入新Barrier必须原子替换表现任务()
    {
        var (模组, _, 旧规则真相) = 建立正式离场屏障();
        var 屏障 = Assert.IsType<战场离场表现屏障状态>(旧规则真相.战场.离场表现屏障);
        var 新前缀事件 = 屏障.事件切片[0].事件 with
        {
            序号 = 998,
            类型 = 战斗表现事件类型.战场动作,
        };
        var 新规则真相 = 旧规则真相 with
        {
            战场 = 旧规则真相.战场 with
            {
                回合 = 旧规则真相.战场.回合 + 1,
                表现事件 = [新前缀事件, .. 旧规则真相.战场.表现事件],
            },
        };
        var 目录 = Path.Combine(
            Path.GetTempPath(),
            $"曹操传兼容引擎正式读档测试-{Guid.NewGuid():N}");
        try
        {
            var 写出 = 新引擎存档写入器.保存(
                新规则真相,
                模组,
                目录,
                null,
                "旧完整批次中原子读档",
                "",
                new DateTimeOffset(2026, 8, 10, 10, 4, 0, TimeSpan.Zero),
                Guid.Parse("99999999-9999-9999-9999-999999999999"));
            using var 宿主 = 建立完整表现正式回读宿主(模组, 旧规则真相);

            Assert.True(调用正式读取存档(宿主, 写出.文件路径));

            Assert.Equal(
                模组包Json.序列化(新规则真相),
                模组包Json.序列化(宿主.取得无画面宿主当前可保存规则状态()));
            var 新批次 = 取得私有字段<战斗表现事件状态[]>(宿主, "战斗表现队列");
            Assert.Single(新批次);
            Assert.Equal(998, 新批次[0].序号);
            Assert.Equal(
                模组包Json.序列化(新规则真相),
                模组包Json.序列化(取得私有字段<游戏状态>(宿主, "战斗表现最终状态")));

            // 接管后完成入口持有的是新批次状态机和新最终状态。
            // 它必须消费新前缀，而不能产出旧播放任务的规则真相。
            var 新回调后 = 取得私有字段<战斗表现批次状态机>(
                    宿主,
                    "战斗表现批次状态机")
                .完成(
                    null,
                    取得私有字段<游戏状态>(宿主, "战斗表现最终状态"))
                .状态;
            Assert.Equal(新规则真相.战场.回合, 新回调后.战场.回合);
            Assert.NotNull(新回调后.战场.离场表现屏障);
            Assert.DoesNotContain(新回调后.战场.表现事件, 事件 => 事件.序号 == 998);
            Assert.NotEqual(
                模组包Json.序列化(旧规则真相),
                模组包Json.序列化(新回调后));
        }
        finally
        {
            安全删除正式读档测试目录(目录);
        }
    }

    [Theory]
    [Trait("类别", "真实模组")]
    [InlineData(false)]
    [InlineData(true)]
    public void 旧完整雷具播放中读入新普通或双队列必须清除旧回写(bool 新档含雷具)
    {
        var (模组, _, 普通状态) = 建立正式离场屏障();
        var 雷具 = 建立雷具表现(普通状态, 9101);
        var 旧双队列 = 普通状态 with
        {
            战场 = 普通状态.战场 with { 雷具表现事件 = [雷具] },
        };
        var 新普通状态 = 普通状态 with
        {
            战场 = 普通状态.战场 with
            {
                回合 = 普通状态.战场.回合 + 1,
                雷具表现事件 = 新档含雷具
                    ? [建立雷具表现(普通状态, 9102)]
                    : [],
            },
        };
        var 目录 = Path.Combine(
            Path.GetTempPath(),
            $"曹操传兼容引擎正式读档测试-{Guid.NewGuid():N}");
        try
        {
            var 写出 = 新引擎存档写入器.保存(
                新普通状态,
                模组,
                目录,
                null,
                "旧雷具任务原子替换",
                "",
                new DateTimeOffset(2026, 8, 10, 10, 5, 0, TimeSpan.Zero),
                Guid.Parse("9aaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa"));
            using var 宿主 = 建立完整表现正式回读宿主(模组, 旧双队列);
            var 旧状态机 = 取得私有字段<战斗表现批次状态机>(宿主, "战斗表现批次状态机");

            Assert.True(调用正式读取存档(宿主, 写出.文件路径));

            Assert.Equal(
                模组包Json.序列化(新普通状态),
                模组包Json.序列化(宿主.取得无画面宿主当前可保存规则状态()));
            Assert.NotSame(旧状态机, 取得私有字段<战斗表现批次状态机>(
                宿主,
                "战斗表现批次状态机"));
            if (新档含雷具)
            {
                Assert.Single(取得私有字段<雷具爆炸表现状态[]>(宿主, "雷具表现队列"));
                Assert.Equal(
                    模组包Json.序列化(新普通状态),
                    模组包Json.序列化(取得私有字段<游戏状态>(宿主, "雷具表现最终状态")));
                Assert.Empty(取得私有字段<战斗表现事件状态[]>(宿主, "战斗表现队列"));
            }
            else
            {
                Assert.Empty(取得私有字段<雷具爆炸表现状态[]>(宿主, "雷具表现队列"));
                Assert.Null(取得私有字段值(宿主, "雷具表现最终状态"));
                Assert.NotEmpty(取得私有字段<战斗表现事件状态[]>(宿主, "战斗表现队列"));
            }
        }
        finally
        {
            安全删除正式读档测试目录(目录);
        }
    }

    [Fact]
    [Trait("类别", "真实模组")]
    public void 无画面正式读入双FIFO后每个宿主步只消费一个优先批次()
    {
        var (模组, _, 普通状态) = 建立正式离场屏障();
        var 双队列 = 普通状态 with
        {
            战场 = 普通状态.战场 with
            {
                雷具表现事件 = [建立雷具表现(普通状态, 9201)],
            },
        };
        var 当前 = 新游戏状态工厂.建立(
            模组,
            Guid.Parse("9bbbbbbb-bbbb-bbbb-bbbb-bbbbbbbbbbbb"),
            new DateTimeOffset(2026, 8, 10, 10, 6, 0, TimeSpan.Zero));
        var 目录 = Path.Combine(
            Path.GetTempPath(),
            $"曹操传兼容引擎正式读档测试-{Guid.NewGuid():N}");
        try
        {
            var 写出 = 新引擎存档写入器.保存(
                双队列,
                模组,
                目录,
                null,
                "无画面双FIFO读档优先级",
                "",
                new DateTimeOffset(2026, 8, 10, 10, 7, 0, TimeSpan.Zero),
                Guid.Parse("9ccccccc-cccc-cccc-cccc-cccccccccccc"));
            using var 宿主 = 兼容引擎游戏.建立无画面正式回读宿主(模组, 当前, out _);

            Assert.True(调用正式读取存档(宿主, 写出.文件路径));
            Assert.Equal(
                模组包Json.序列化(双队列),
                模组包Json.序列化(宿主.取得无画面宿主当前可保存规则状态()));

            var 读档当帧 = 宿主.执行一次无画面宿主原子步();
            Assert.False(读档当帧.本次消费表现批次);
            Assert.Null(读档当帧.本次P1轨迹);
            var 雷具步 = 宿主.执行一次无画面宿主原子步();
            var 雷具后 = Assert.IsType<游戏状态>(雷具步.步后可保存规则状态);
            Assert.True(雷具步.本次消费表现批次);
            Assert.Equal(战斗表现消费队列类型.雷具, 雷具步.本次P1轨迹?.队列);
            Assert.Empty(雷具后.战场.雷具表现事件);
            Assert.NotEmpty(雷具后.战场.表现事件);
            Assert.NotNull(雷具后.战场.离场表现屏障);

            var 普通步 = 宿主.执行一次无画面宿主原子步();
            Assert.True(普通步.本次消费表现批次);
            Assert.Equal(战斗表现消费队列类型.普通, 普通步.本次P1轨迹?.队列);
            Assert.Null(普通步.步后可保存规则状态?.战场.离场表现屏障);
        }
        finally
        {
            安全删除正式读档测试目录(目录);
        }
    }

    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    [InlineData(2)]
    [Trait("类别", "真实模组")]
    public void 正式存档销毁新宿主读档当帧不消费且下一原子步给出具体P1轨迹(
        int 模式值)
    {
        var 模式 = (战斗表现宿主模式)模式值;
        var (模组, _, 状态) = 建立正式离场屏障();
        var 目录 = Path.Combine(
            Path.GetTempPath(),
            $"曹操传兼容引擎正式读档测试-{Guid.NewGuid():N}");
        try
        {
            string 存档路径;
            using (var 旧宿主 = 兼容引擎游戏.建立模式中立规则状态宿主(
                       模组,
                       状态,
                       模式,
                       目录,
                       out _))
            {
                Assert.True(旧宿主.正式保存当前规则状态(
                    "PERF-P2正式生命周期",
                    out var 保存路径));
                存档路径 = Assert.IsType<string>(保存路径);
            }

            using var 新宿主 = 兼容引擎游戏.建立正式存档回读宿主(
                模组,
                存档路径,
                模式,
                out var 读档成功);
            Assert.True(读档成功);

            var 读档帧 = 新宿主.执行一次模式中立战斗宿主原子步();
            Assert.True(读档帧.是正式读档接管帧);
            Assert.Null(读档帧.本次P1轨迹);
            Assert.True(读档帧.必须结束当前宿主原子步);

            战斗表现宿主原子步结果? 消费步 = null;
            for (var i = 0; i < 2_048 && 消费步?.本次P1轨迹 is null; i += 1)
            {
                消费步 = 新宿主.执行一次模式中立战斗宿主原子步();
            }
            var 已消费 = Assert.IsType<战斗表现宿主原子步结果>(消费步);
            Assert.NotNull(已消费.本次P1轨迹);
            Assert.True(已消费.必须结束当前宿主原子步);
        }
        finally
        {
            安全删除正式读档测试目录(目录);
        }
    }

    [Fact]
    [Trait("类别", "真实模组")]
    public void S00战利品产生的持久R01请求经正式宿主存读后只装入一次并与直线全等()
    {
        var 模组 = 打开本切片真实格式二模组();
        var 战利品等待 = 建立S00段九战利品等待状态(模组);
        var 请求态结果 = 推进S00胜利终局到剧本请求(模组, 战利品等待);
        var 原始请求态 = 请求态结果.状态;
        var 请求态 = 结清请求态的持久表现队列(模组, 原始请求态);
        var 期望请求 = new 剧本请求(剧本类别.R剧情, 1);
        Assert.Equal(剧本推进结果类型.请求切换剧本, 请求态结果.类型);
        Assert.Equal(期望请求, 请求态.全局剧情.下一剧本);
        Assert.Equal(期望请求, 请求态.剧本解释器.下一剧本);
        Assert.False(请求态.战场.进行中);
        Assert.Empty(请求态.战场.表现事件);
        Assert.Empty(请求态.战场.雷具表现事件);
        Assert.Null(请求态.战场.离场表现屏障);
        断言随机十字段与二百项表全等(原始请求态.随机数, 请求态.随机数);

        var 存档目录 = Path.Combine(
            取得本切片产物根(),
            $"postbattle-r-host-e2e-r1-{Guid.NewGuid():N}");
        try
        {
            游戏状态 直线状态;
            using (var 直线宿主 = 兼容引擎游戏.建立模式中立规则状态宿主(
                       模组,
                       请求态,
                       战斗表现宿主模式.完整,
                       null,
                       out var 直线接管))
            {
                Assert.Equal(剧本推进结果类型.请求切换剧本, 直线接管.类型);
                Assert.Equal(期望请求, 直线接管.状态.全局剧情.下一剧本);
                直线状态 = 推进宿主到R01首个稳定边界(直线宿主);
            }

            string 存档路径;
            using (var 旧宿主 = 兼容引擎游戏.建立模式中立规则状态宿主(
                       模组,
                       请求态,
                       战斗表现宿主模式.完整,
                       存档目录,
                       out var 旧宿主接管))
            {
                Assert.Equal(剧本推进结果类型.请求切换剧本, 旧宿主接管.类型);
                Assert.Equal(期望请求, 旧宿主接管.状态.全局剧情.下一剧本);
                Assert.True(旧宿主.正式保存当前规则状态(
                    "S00战利品后持久R01请求",
                    out var 正式路径));
                存档路径 = Assert.IsType<string>(正式路径);
                Assert.True(游戏状态比较器.比较(
                    请求态,
                    旧宿主.取得无画面宿主当前可保存规则状态()).完全一致);
            }

            using var 新宿主 = 兼容引擎游戏.建立正式存档回读宿主(
                模组,
                存档路径,
                战斗表现宿主模式.完整,
                out var 读档成功);
            Assert.True(读档成功);
            Assert.True(游戏状态比较器.比较(
                请求态,
                新宿主.取得无画面宿主当前可保存规则状态()).完全一致);

            var 读档帧 = 新宿主.执行一次模式中立战斗宿主原子步();
            Assert.True(读档帧.是正式读档接管帧);
            Assert.True(读档帧.必须结束当前宿主原子步);
            Assert.True(游戏状态比较器.比较(
                请求态,
                Assert.IsType<游戏状态>(读档帧.步后可保存规则状态)).完全一致);

            var 恢复状态 = 推进宿主到R01首个稳定边界(新宿主);

            var 差异 = 游戏状态比较器.比较(直线状态, 恢复状态);
            Assert.True(
                差异.完全一致,
                string.Join(
                    Environment.NewLine,
                    差异.差异.Take(20).Select(项 => $"{项.字段路径}: {项.甲值} -> {项.乙值}")));
            断言随机十字段与二百项表全等(直线状态.随机数, 恢复状态.随机数);
        }
        finally
        {
            安全删除本切片目录(存档目录);
        }
    }

    [Fact]
    [Trait("类别", "真实模组")]
    public void 战中正式读档接管当帧不消费表现或改写规则状态()
    {
        var (模组, _, 待读回) = 建立正式离场屏障();
        var 当前 = 新游戏状态工厂.建立(
            模组,
            Guid.Parse("95555555-5555-5555-5555-555555555555"),
            new DateTimeOffset(2026, 8, 10, 10, 0, 0, TimeSpan.Zero));
        var 目录 = Path.Combine(
            Path.GetTempPath(),
            $"曹操传兼容引擎正式读档测试-{Guid.NewGuid():N}");
        try
        {
            var 写出 = 新引擎存档写入器.保存(
                待读回,
                模组,
                目录,
                null,
                "state5外层检查点正式读回",
                "",
                new DateTimeOffset(2026, 8, 10, 10, 1, 0, TimeSpan.Zero),
                Guid.Parse("96666666-6666-6666-6666-666666666666"));
            using var 宿主 = 兼容引擎游戏.建立无画面正式回读宿主(
                模组,
                当前,
                out _);
            var 期望 = 模组包Json.序列化(待读回);

            Assert.True(调用正式读取存档(宿主, 写出.文件路径));

            Assert.Equal(期望, 模组包Json.序列化(
                宿主.取得无画面宿主当前可保存规则状态()));
            var 当帧边界 = 宿主.执行一次无画面宿主原子步();
            Assert.True(当帧边界.必须结束当前宿主批次);
            Assert.False(当帧边界.本次消费表现批次);
            Assert.Equal(期望, 模组包Json.序列化(
                宿主.取得无画面宿主当前可保存规则状态()));

            var 下一宿主步 = 宿主.执行一次无画面宿主原子步();
            Assert.True(下一宿主步.本次消费表现批次);
            Assert.True(下一宿主步.必须结束当前宿主批次);
        }
        finally
        {
            安全删除正式读档测试目录(目录);
        }
    }

    [Fact]
    [Trait("类别", "真实模组")]
    public void 战中正式读档取消容器损坏或核对失败都不替换旧规则状态()
    {
        var (模组, _, 当前) = 建立正式离场屏障();
        var 目录 = Path.Combine(
            Path.GetTempPath(),
            $"曹操传兼容引擎正式读档测试-{Guid.NewGuid():N}");
        try
        {
            var 写出 = 新引擎存档写入器.保存(
                当前,
                模组,
                目录,
                null,
                "正式读档失败不变性",
                "",
                new DateTimeOffset(2026, 8, 10, 10, 2, 0, TimeSpan.Zero),
                Guid.Parse("97777777-7777-7777-7777-777777777777"));
            var 损坏路径 = Path.Combine(目录, "损坏.cczsave");
            var 损坏数据 = File.ReadAllBytes(写出.文件路径);
            损坏数据[^33] ^= 0x01;
            File.WriteAllBytes(损坏路径, 损坏数据);
            var 核对失败路径 = Path.Combine(目录, "核对失败.cczsave");
            var 核对失败状态 = 当前 with
            {
                随机数 = 当前.随机数 with { 我方表位置 = 104 },
            };
            File.WriteAllBytes(
                核对失败路径,
                组成未核对正式存档(核对失败状态));
            var 规划失败状态 = 当前 with
            {
                战场 = 当前.战场 with
                {
                    表现事件 = [.. 当前.战场.表现事件, 当前.战场.表现事件[0]],
                },
            };
            var 规划失败写出 = 新引擎存档写入器.保存(
                规划失败状态,
                模组,
                目录,
                null,
                "Barrier队列候选规划失败",
                "",
                new DateTimeOffset(2026, 8, 10, 10, 8, 0, TimeSpan.Zero),
                Guid.Parse("9ddddddd-dddd-dddd-dddd-dddddddddddd"));
            using var 宿主 = 建立完整表现正式回读宿主(模组, 当前);
            var 旧快照 = 模组包Json.序列化(
                宿主.取得无画面宿主当前可保存规则状态());
            var 旧状态机 = 取得私有字段<战斗表现批次状态机>(宿主, "战斗表现批次状态机");
            var 旧最终状态 = 取得私有字段<游戏状态>(宿主, "战斗表现最终状态");
            var 旧队列 = 模组包Json.序列化(
                取得私有字段<战斗表现事件状态[]>(宿主, "战斗表现队列"));

            Assert.False(调用正式读取存档(宿主, null));
            Assert.Equal(旧快照, 模组包Json.序列化(
                宿主.取得无画面宿主当前可保存规则状态()));
            断言旧完整表现任务未变(宿主, 旧状态机, 旧最终状态, 旧队列);

            Assert.False(调用正式读取存档(宿主, 损坏路径));
            Assert.Equal(旧快照, 模组包Json.序列化(
                宿主.取得无画面宿主当前可保存规则状态()));
            断言旧完整表现任务未变(宿主, 旧状态机, 旧最终状态, 旧队列);

            Assert.False(调用正式读取存档(宿主, 核对失败路径));
            Assert.Equal(旧快照, 模组包Json.序列化(
                宿主.取得无画面宿主当前可保存规则状态()));
            断言旧完整表现任务未变(宿主, 旧状态机, 旧最终状态, 旧队列);

            Assert.False(调用正式读取存档(宿主, 规划失败写出.文件路径));
            Assert.Equal(旧快照, 模组包Json.序列化(
                宿主.取得无画面宿主当前可保存规则状态()));
            断言旧完整表现任务未变(宿主, 旧状态机, 旧最终状态, 旧队列);
        }
        finally
        {
            安全删除正式读档测试目录(目录);
        }
    }

    [Fact]
    [Trait("类别", "真实模组")]
    public void M5双队列必须先消费雷具而普通Barrier协调次数保持零()
    {
        var (_, 派发器, 状态) = 建立正式离场屏障();
        var 双队列 = 状态 with
        {
            战场 = 状态.战场 with { 雷具表现事件 = [null!] },
        };
        var 输入快照 = 模组包Json.序列化(状态);

        Assert.Throws<InvalidOperationException>(() =>
            离场表现屏障消费器.确认并推进(
                派发器,
                双队列,
                离场表现屏障确认方式.明确快跳));

        Assert.Single(双队列.战场.雷具表现事件);
        Assert.NotNull(双队列.战场.离场表现屏障);
        Assert.Equal(输入快照, 模组包Json.序列化(双队列 with
        {
            战场 = 双队列.战场 with { 雷具表现事件 = [] },
        }));
    }

    [Fact]
    [Trait("类别", "真实模组")]
    public void M6屏障确认只删除持久切片并保留无关普通事件()
    {
        var (_, 派发器, 状态) = 建立正式离场屏障();
        var 屏障 = Assert.IsType<战场离场表现屏障状态>(状态.战场.离场表现屏障);
        var 无关事件 = 屏障.事件切片[0].事件 with
        {
            序号 = 999,
            类型 = 战斗表现事件类型.战场动作,
        };
        var 输入 = 状态 with
        {
            战场 = 状态.战场 with
            {
                表现事件 = 状态.战场.表现事件.Append(无关事件).ToArray(),
            },
        };
        var 随机前 = 模组包Json.序列化(输入.随机数);

        var 结果 = 离场表现屏障消费器.确认并推进(
            派发器,
            输入,
            离场表现屏障确认方式.已播放);

        Assert.Null(结果.状态.战场.离场表现屏障);
        Assert.Single(结果.状态.战场.表现事件, 项 => 项.序号 == 999);
        Assert.DoesNotContain(
            结果.状态.战场.表现事件,
            项 => 项.类型 == 战斗表现事件类型.退场);
        Assert.Equal(随机前, 模组包Json.序列化(结果.状态.随机数));
    }

    [Fact]
    [Trait("类别", "真实模组")]
    public void M1普通推进协调零次而完整回调只推进一次()
    {
        var (_, 派发器, 状态) = 建立正式离场屏障();
        var 屏障前 = 模组包Json.序列化(状态);

        var 普通推进 = 派发器.推进动作收尾(状态);

        Assert.Equal(屏障前, 模组包Json.序列化(普通推进.状态));
        Assert.Equal([战场动作收尾阶段.等待离场表现], 普通推进.阶段轨迹);
        Assert.Equal(0, 普通推进.本次S事件扫描次数);
        Assert.Equal(0, 普通推进.本次零HP确认次数);

        var 完成 = 离场表现屏障消费器.确认并推进(
            派发器,
            状态,
            离场表现屏障确认方式.已播放);
        Assert.Null(完成.状态.战场.离场表现屏障);
        Assert.DoesNotContain(战场动作收尾阶段.等待离场表现, 完成.阶段轨迹);
        var 完成快照 = 模组包Json.序列化(完成.状态);
        Assert.Throws<InvalidOperationException>(() =>
            离场表现屏障消费器.确认并推进(
                派发器,
                完成.状态,
                离场表现屏障确认方式.已播放));
        Assert.Equal(完成快照, 模组包Json.序列化(完成.状态));
    }

    [Fact]
    [Trait("类别", "真实模组")]
    public void M2完整快速无画面确认后的规则与RNG全等()
    {
        var (_, 派发器, 状态) = 建立正式离场屏障();
        var 完整 = 离场表现屏障消费器.确认并推进(
            派发器,
            状态,
            离场表现屏障确认方式.已播放).状态;
        var 快速 = 离场表现屏障消费器.确认并推进(
            派发器,
            状态,
            离场表现屏障确认方式.明确快跳).状态;
        var 无画面 = 离场表现屏障消费器.确认并推进(
            派发器,
            状态,
            离场表现屏障确认方式.明确快跳).状态;

        Assert.True(游戏状态比较器.比较(完整, 快速).完全一致);
        Assert.True(游戏状态比较器.比较(快速, 无画面).完全一致);
        Assert.Equal(
            模组包Json.序列化(完整.随机数),
            模组包Json.序列化(快速.随机数));
    }

    [Fact]
    [Trait("类别", "真实模组")]
    public void M3Barrier读档完整停住而快速无画面不重扫()
    {
        var (模组, 派发器, 状态) = 建立正式离场屏障();
        var 原屏障 = Assert.IsType<战场离场表现屏障状态>(状态.战场.离场表现屏障);
        var 回读 = 存档回归工具.写出销毁并读回(状态, 模组, "MonoGame离场Barrier恢复");

        var 完整恢复 = 派发器.推进动作收尾(回读);
        Assert.Equal(战场动作收尾阶段.等待离场表现, 完整恢复.状态.战场.动作收尾?.阶段);
        Assert.Equal(0, 完整恢复.本次零HP确认次数);
        Assert.Equal(
            模组包Json.序列化(原屏障),
            模组包Json.序列化(完整恢复.状态.战场.离场表现屏障));

        var 快速恢复 = 离场表现屏障消费器.确认并推进(
            派发器,
            回读,
            离场表现屏障确认方式.明确快跳);
        var 无画面恢复 = 离场表现屏障消费器.确认并推进(
            派发器,
            回读,
            离场表现屏障确认方式.明确快跳);
        Assert.Equal(0, 快速恢复.本次零HP确认次数);
        Assert.Equal(0, 无画面恢复.本次零HP确认次数);
        Assert.True(游戏状态比较器.比较(快速恢复.状态, 无画面恢复.状态).完全一致);
    }

    [Fact]
    [Trait("类别", "真实模组")]
    public void M7显示投影不同仍保存普通或雷具规则真相()
    {
        var (_, _, 规则状态) = 建立正式离场屏障();
        var 显示投影 = 规则状态 with
        {
            战场 = 规则状态.战场 with { 阶段 = "仅供显示的中间投影" },
        };
        var 雷具规则真相 = 规则状态 with
        {
            战场 = 规则状态.战场 with { 阶段 = "雷具规则真相" },
        };

        Assert.Same(
            规则状态,
            离场表现屏障消费器.取得可保存规则状态(
                显示投影,
                规则状态,
                null));
        Assert.Same(
            雷具规则真相,
            离场表现屏障消费器.取得可保存规则状态(
                显示投影,
                规则状态,
                雷具规则真相));
        Assert.Same(
            显示投影,
            离场表现屏障消费器.取得可保存规则状态(
                显示投影,
                null,
                null));
    }

    [Fact]
    [Trait("类别", "真实模组")]
    public void M5雷具加普通非Barrier时快跳后协调器调用仍为零()
    {
        var (_, _, 状态) = 建立正式离场屏障();
        var 普通非Barrier = 状态 with
        {
            战场 = 状态.战场 with
            {
                动作收尾 = null,
                离场表现屏障 = null,
                雷具表现事件 = [null!],
            },
        };
        var 雷具后 = 战斗表现模式规则.消费雷具表现队列(
            普通非Barrier,
            战斗表现模式.快速);

        Assert.True(战斗表现模式规则.雷具快跳后必须等待普通FIFO(雷具后));
        Assert.Empty(雷具后.战场.雷具表现事件);
        Assert.NotEmpty(雷具后.战场.表现事件);
    }

    [Fact]
    [Trait("类别", "真实模组")]
    public void M6正式完整回调先消费Barrier前缀再播放切片并确认一次()
    {
        var (_, 派发器, 状态) = 建立正式离场屏障();
        var 屏障 = Assert.IsType<战场离场表现屏障状态>(状态.战场.离场表现屏障);
        var 前缀 = 屏障.事件切片[0].事件 with
        {
            序号 = 998,
            类型 = 战斗表现事件类型.战场动作,
        };
        状态 = 状态 with
        {
            战场 = 状态.战场 with
            {
                表现事件 = new[] { 前缀 }.Concat(状态.战场.表现事件).ToArray(),
            },
        };
        var 状态机 = new 战斗表现批次状态机();

        var 第一批 = 状态机.开始(状态);
        Assert.Equal(战斗表现批次类型.Barrier前普通前缀, 第一批.类型);
        Assert.Equal([998], 第一批.事件.Select(项 => 项.序号));
        var 第一批完成 = 状态机.完成(派发器, 状态);
        Assert.False(第一批完成.已确认离场屏障);
        Assert.NotNull(第一批完成.状态.战场.离场表现屏障);
        Assert.DoesNotContain(第一批完成.状态.战场.表现事件, 项 => 项.序号 == 998);

        var 第二批 = 状态机.开始(第一批完成.状态);
        Assert.Equal(战斗表现批次类型.Barrier切片, 第二批.类型);
        Assert.Equal(
            屏障.事件切片.Select(项 => 项.事件.序号),
            第二批.事件.Select(项 => 项.序号));
        var 第二批完成 = 状态机.完成(派发器, 第一批完成.状态);
        Assert.True(第二批完成.已确认离场屏障);
        Assert.Null(第二批完成.状态.战场.离场表现屏障);
        Assert.DoesNotContain(
            第二批完成.状态.战场.表现事件,
            项 => 项.序号 == 998 || 项.类型 == 战斗表现事件类型.退场);
    }

    [Fact]
    [Trait("类别", "真实模组")]
    public void M6Barrier切片不连续或后置旧事件必须拒绝完整播放()
    {
        var (_, _, 状态) = 建立正式离场屏障();
        var 屏障 = Assert.IsType<战场离场表现屏障状态>(状态.战场.离场表现屏障);
        var 后置旧事件 = 屏障.事件切片[0].事件 with
        {
            序号 = 997,
            类型 = 战斗表现事件类型.战场动作,
        };
        var 非法 = 状态 with
        {
            战场 = 状态.战场 with
            {
                表现事件 = 状态.战场.表现事件.Append(后置旧事件).ToArray(),
            },
        };

        Assert.Throws<InvalidOperationException>(() => new 战斗表现批次状态机().开始(非法));
    }

    [Fact]
    [Trait("类别", "真实模组")]
    public void M2全快无画面共用前缀规划并在第二原子步确认Barrier()
    {
        var (_, 派发器, 状态) = 建立正式离场屏障();
        var 屏障 = Assert.IsType<战场离场表现屏障状态>(状态.战场.离场表现屏障);
        var 前缀 = 屏障.事件切片[0].事件 with
        {
            序号 = 996,
            类型 = 战斗表现事件类型.战场动作,
        };
        var 输入 = 状态 with
        {
            战场 = 状态.战场 with
            {
                表现事件 = new[] { 前缀 }.Concat(状态.战场.表现事件).ToArray(),
            },
        };
        var 输入收尾 = 模组包Json.序列化(输入.战场.动作收尾);
        var 输入屏障 = 模组包Json.序列化(输入.战场.离场表现屏障);
        var 输入随机 = 模组包Json.序列化(输入.随机数);

        var 完整状态机 = new 战斗表现批次状态机();
        Assert.Equal(战斗表现批次类型.Barrier前普通前缀, 完整状态机.开始(输入).类型);
        var 完整第一步 = 完整状态机.完成(派发器, 输入).状态;
        var 快速第一步 = 战斗表现批次状态机.快跳一步(派发器, 输入).状态;
        var 无画面第一步 = 战斗表现批次状态机.快跳一步(派发器, 输入).状态;

        foreach (var 第一步 in new[] { 完整第一步, 快速第一步, 无画面第一步 })
        {
            Assert.Equal(输入收尾, 模组包Json.序列化(第一步.战场.动作收尾));
            Assert.Equal(输入屏障, 模组包Json.序列化(第一步.战场.离场表现屏障));
            Assert.Equal(输入随机, 模组包Json.序列化(第一步.随机数));
            Assert.DoesNotContain(第一步.战场.表现事件, 项 => 项.序号 == 996);
            Assert.Equal(
                屏障.事件切片.Select(项 => 项.事件.序号),
                第一步.战场.表现事件.Select(项 => 项.序号));
        }

        Assert.Equal(战斗表现批次类型.Barrier切片, 完整状态机.开始(完整第一步).类型);
        var 完整最终 = 完整状态机.完成(派发器, 完整第一步).状态;
        var 快速最终 = 战斗表现批次状态机.快跳一步(派发器, 快速第一步).状态;
        var 无画面最终 = 战斗表现批次状态机.快跳一步(派发器, 无画面第一步).状态;

        Assert.True(游戏状态比较器.比较(完整最终, 快速最终).完全一致);
        Assert.True(游戏状态比较器.比较(快速最终, 无画面最终).完全一致);
        Assert.Null(完整最终.战场.离场表现屏障);
        Assert.Equal(
            模组包Json.序列化(完整最终.随机数),
            模组包Json.序列化(快速最终.随机数));
    }

    [Fact]
    [Trait("类别", "真实模组")]
    public void 快速玩家动作同一宿主调用消费雷具后不继续普通FIFO()
    {
        var (_, 派发器, 状态) = 建立正式离场屏障();
        var 输入 = 状态 with
        {
            战场 = 状态.战场 with { 雷具表现事件 = [null!] },
        };

        var 跳过阶段 = 快速战斗表现宿主规则.执行一步(派发器, 输入);
        var 反馈阶段 = 快速战斗表现宿主规则.执行反馈阶段(
            派发器,
            跳过阶段.状态,
            跳过阶段.已消费表现批次);

        Assert.True(跳过阶段.已消费表现批次);
        Assert.Empty(跳过阶段.状态.战场.雷具表现事件);
        Assert.NotEmpty(跳过阶段.状态.战场.表现事件);
        Assert.NotNull(跳过阶段.状态.战场.离场表现屏障);
        Assert.False(反馈阶段.已消费表现批次);
        Assert.Equal(
            模组包Json.序列化(跳过阶段.状态),
            模组包Json.序列化(反馈阶段.状态));
    }

    [Fact]
    [Trait("类别", "真实模组")]
    public void 快速玩家动作同一宿主调用消费普通前缀后不确认Barrier()
    {
        var (_, 派发器, 状态) = 建立正式离场屏障();
        var 屏障 = Assert.IsType<战场离场表现屏障状态>(状态.战场.离场表现屏障);
        var 前缀 = 屏障.事件切片[0].事件 with
        {
            序号 = 995,
            类型 = 战斗表现事件类型.战场动作,
        };
        var 输入 = 状态 with
        {
            战场 = 状态.战场 with
            {
                表现事件 = new[] { 前缀 }.Concat(状态.战场.表现事件).ToArray(),
            },
        };
        var 输入收尾 = 模组包Json.序列化(输入.战场.动作收尾);
        var 输入随机 = 模组包Json.序列化(输入.随机数);

        var 跳过阶段 = 快速战斗表现宿主规则.执行一步(派发器, 输入);
        var 反馈阶段 = 快速战斗表现宿主规则.执行反馈阶段(
            派发器,
            跳过阶段.状态,
            跳过阶段.已消费表现批次);

        Assert.True(跳过阶段.已消费表现批次);
        Assert.DoesNotContain(跳过阶段.状态.战场.表现事件, 项 => 项.序号 == 995);
        Assert.NotNull(跳过阶段.状态.战场.离场表现屏障);
        Assert.Equal(输入收尾, 模组包Json.序列化(跳过阶段.状态.战场.动作收尾));
        Assert.Equal(输入随机, 模组包Json.序列化(跳过阶段.状态.随机数));
        Assert.False(反馈阶段.已消费表现批次);
        Assert.Equal(
            模组包Json.序列化(跳过阶段.状态),
            模组包Json.序列化(反馈阶段.状态));
    }

    [Fact]
    public void 任一表现FIFO未空都阻止宿主提前推进总循环()
    {
        Assert.False(战斗表现模式规则.表现FIFO已全部消费(1, 0));
        Assert.False(战斗表现模式规则.表现FIFO已全部消费(0, 1));
        Assert.False(战斗表现模式规则.表现FIFO已全部消费(1, 1));
        Assert.True(战斗表现模式规则.表现FIFO已全部消费(0, 0));
    }

    [Fact]
    public void 死亡退场最后十六格会同时衰减颜色和透明度()
    {
        Assert.Equal(new Microsoft.Xna.Framework.Color(255, 255, 255, 255), 死亡退场表现规则.计算交叉混合颜色(52));
        Assert.Equal(new Microsoft.Xna.Framework.Color(128, 128, 128, 128), 死亡退场表现规则.计算交叉混合颜色(60));
        Assert.Equal(new Microsoft.Xna.Framework.Color(16, 16, 16, 16), 死亡退场表现规则.计算交叉混合颜色(67));
    }

    [Fact]
    public void 物品图标在目标身上的十六格会同时衰减颜色和透明度()
    {
        Assert.Equal(new Microsoft.Xna.Framework.Color(255, 255, 255, 255), 物品公共动画表现规则.计算目标交叉混合颜色(15));
        Assert.Equal(new Microsoft.Xna.Framework.Color(128, 128, 128, 128), 物品公共动画表现规则.计算目标交叉混合颜色(23));
        Assert.Equal(new Microsoft.Xna.Framework.Color(16, 16, 16, 16), 物品公共动画表现规则.计算目标交叉混合颜色(30));
    }

    [Theory]
    [InlineData(71, -1)]
    [InlineData(72, -1)]
    [InlineData(73, 44)]
    [InlineData(77, 44)]
    [InlineData(78, 34)]
    [InlineData(79, 34)]
    [InlineData(80, 35)]
    [InlineData(81, 36)]
    [InlineData(82, 37)]
    [InlineData(83, -1)]
    [InlineData(84, -1)]
    public void 十四类战斗物品按原版选择后续动画(int 物品类型, int 动画值)
    {
        Assert.Equal(动画值, 物品公共动画表现规则.取得后续动画值(物品类型));
    }

    [Fact]
    [Trait("类别", "真实模组")]
    public void 后期药品引用的五段Meff都能完整读取()
    {
        var 路径 = Environment.GetEnvironmentVariable("E5_TEST_PACKAGE_DIR");
        if (string.IsNullOrWhiteSpace(路径) || !Directory.Exists(路径))
        {
            return;
        }

        var 资源 = new 模组表现资源库(路径);
        foreach (var 动画值 in new[] { 34, 35, 36, 37, 44 })
        {
            var 动画 = 资源.取得战斗效果动画(动画值);
            Assert.NotEmpty(动画.播放记录);
            Assert.Contains(
                动画.播放记录,
                记录 => 资源.读取战斗效果帧(动画, 记录, 0).像素.Any(像素 => 像素.透明度 > 0));
        }
    }

    [Fact]
    public void 可点击地点显示光标但人物不显示()
    {
        var 地点 = 建立R对象人物(1006, "搜寻1", 439, 50);
        var 人物 = 建立R对象人物(4, "田伯光", 4, 11);

        Assert.True(当前版本R场景对象规则.是地点槽(地点));
        Assert.False(当前版本R场景对象规则.是地点槽(人物));
        Assert.True(R地点光标画面工厂.应该显示(true, true, true, 地点));
        Assert.False(R地点光标画面工厂.应该显示(true, true, true, 人物));
        Assert.False(R地点光标画面工厂.应该显示(false, true, true, 地点));
        Assert.False(R地点光标画面工厂.应该显示(true, false, true, 地点));
        Assert.False(R地点光标画面工厂.应该显示(true, true, false, 地点));
    }

    [Fact]
    public void 当前真实人物表能完整区分地点槽和人物槽()
    {
        var 路径 = Environment.GetEnvironmentVariable("E5_TEST_PACKAGE_DIR");
        if (string.IsNullOrWhiteSpace(路径) || !Directory.Exists(路径))
        {
            throw new InvalidOperationException(
                "未设置E5_TEST_PACKAGE_DIR，真实地点槽测试没有执行。");
        }

        var 资源 = new 模组表现资源库(路径);
        var 地点 = 资源.模组包.DATA.人物
            .Where(当前版本R场景对象规则.是地点槽)
            .ToArray();

        Assert.Equal(235, 地点.Length);
        Assert.Contains(地点, 项 => 项.人物号 == 1006 && 项.姓名 == "搜寻1");
        Assert.DoesNotContain(地点, 项 => 项.人物号 == 4 && 项.姓名 == "田伯光");
        Assert.Equal(784, 地点.Min(项 => 项.人物号));
        Assert.Equal(1018, 地点.Max(项 => 项.人物号));
    }

    [Fact]
    public void 地点光标落在真实鼠标点击框内()
    {
        var 点击框 = R场景投影.R人物画布矩形(new 引擎.核心.状态.坐标(66, 38));
        var 光标框 = R地点光标画面工厂.计算绘制矩形(点击框);
        var 光标画面 = R地点光标画面工厂.建立();

        Assert.Equal(点击框.Center.X, 光标框.Center.X);
        Assert.True(点击框.Contains(光标框));
        Assert.Equal(R地点光标画面工厂.宽, 光标画面.宽);
        Assert.Equal(R地点光标画面工厂.高, 光标画面.高);
        Assert.Contains(光标画面.像素, 像素 => 像素.透明度 == 0);
        Assert.Contains(光标画面.像素, 像素 => 像素.透明度 == 255);
    }

    [Fact]
    public void 剧情延时每个五十毫秒逻辑更新推进一格()
    {
        Assert.Equal(TimeSpan.FromMilliseconds(50), 游戏画面规格.逻辑更新时间);
        Assert.Equal(1, 游戏画面规格.每次逻辑更新推进兼容时间格);

        const int 原始延时参数 = 5;
        var 剩余兼容时间格 = 原始延时参数 * 2;
        var 实际毫秒 = 剩余兼容时间格
            * 游戏画面规格.每次逻辑更新推进兼容时间格
            * 游戏画面规格.逻辑更新时间.TotalMilliseconds;
        Assert.Equal(500, 实际毫秒);
    }

    private static DATA人物 建立R对象人物(
        int 人物号,
        string 姓名,
        ushort 头像号,
        byte 职业号) =>
        new(
            人物号,
            姓名,
            头像号,
            0,
            0,
            byte.MaxValue,
            0,
            0,
            0,
            0,
            0,
            120,
            0,
            职业号,
            0,
            0,
            0,
            0,
            0,
            []);

    [Fact]
    public void 玩家主动点击R人物后会跳过对话前后的纯延时()
    {
        Assert.Equal(
            long.MaxValue,
            游戏画面规格.取得剧情延时推进格(
                自动完整路线: false,
                玩家要求跳过当前纯延时: true));
        Assert.Equal(
            游戏画面规格.每次逻辑更新推进兼容时间格,
            游戏画面规格.取得剧情延时推进格(
                自动完整路线: false,
                玩家要求跳过当前纯延时: false));
    }

    [Fact]
    public void 已经判出胜负但还没扫描时必须进入战后剧情()
    {
        Assert.True(游戏画面规格.应该启动战后剧情(
            战斗进行中: true,
            战斗已有结果: true,
            战场事件扫描中: false,
            剧本正在执行: false));
        Assert.False(游戏画面规格.应该启动战后剧情(true, false, false, false));
        Assert.False(游戏画面规格.应该启动战后剧情(true, true, true, false));
    }

    [Fact]
    public void 鼠标使用与画面相同的整数倍和黑边()
    {
        var 布局 = 逻辑画布.计算布局(1366, 768);

        Assert.Equal(1, 布局.整数倍);
        Assert.Equal(363, 布局.窗口内画面.X);
        Assert.Null(布局.换算鼠标(362, 200));
        Assert.Equal(new Microsoft.Xna.Framework.Point(0, 0), 布局.换算鼠标(363, 144));
        Assert.Equal(new Microsoft.Xna.Framework.Point(639, 479), 布局.换算鼠标(1002, 623));
    }

    [Fact]
    public void 战场扩大画布后窗口和鼠标仍使用同一整数倍()
    {
        var 布局 = 逻辑画布.计算布局(1728, 2440, 864, 1220);

        Assert.Equal(2, 布局.整数倍);
        Assert.Equal(new Microsoft.Xna.Framework.Rectangle(0, 0, 1728, 2440), 布局.窗口内画面);
        Assert.Equal(new Microsoft.Xna.Framework.Point(360, 764), 布局.换算鼠标(720, 1528));
    }

    private static 只读模组包 打开本切片真实格式二模组()
    {
        var 路径 = Environment.GetEnvironmentVariable("E5_TEST_PACKAGE_DIR");
        Assert.False(string.IsNullOrWhiteSpace(路径));
        var 模组 = 只读模组包.打开(路径!);
        Assert.Equal(2, 模组.清单.格式版本);
        Assert.True(模组.包含剧本("S_00.EEX"));
        Assert.True(模组.包含剧本("R_01.EEX"));
        Assert.True(模组.包含剧本("R_02.EEX"));
        return 模组;
    }

    private static 剧本推进结果 建立S00段九战利品等待状态(只读模组包 模组)
    {
        var 开局 = 第一阶段战斗控制器测试.建立S00首回合状态(模组);
        var 常量 = 模组.读取已核对Json<当前版本战斗常量>(
            "数据/当前版本战斗常量.json");
        var (地图宽, 地图高) = 模组.取得战场地图尺寸(开局.战场.地图号);
        var 终局准备 = 开局;
        foreach (var 记录号 in 终局准备.战场.单位
                     .Where(项 => 项.原版活动类型 == 2
                         && 项.原版阵营分类 is 2 or 3)
                     .Select(项 => 项.记录号)
                     .ToArray())
        {
            var 离场 = 原版战场离场规则.执行(
                终局准备.队伍与人物,
                终局准备.战场.单位,
                终局准备.战场.表现事件,
                终局准备.战场.原版地图占用表,
                地图宽,
                地图高,
                记录号,
                0,
                0,
                常量.剧本方针转运行方针,
                null);
            终局准备 = 终局准备 with
            {
                队伍与人物 = 离场.队伍与人物,
                战场 = 终局准备.战场 with
                {
                    单位 = 离场.单位,
                    表现事件 = 离场.表现事件,
                    原版地图占用表 = 离场.地图占用表,
                },
            };
        }

        var 扫描前 = 终局准备 with
        {
            战场 = 终局准备.战场 with
            {
                战场回合阶段S = new 战场回合阶段S状态(战场回合阶段S阶段.扫描中),
                事件扫描中 = true,
                事件扫描下一段 = 10,
            },
        };
        var 解释器 = new 第一阶段EEX解释器(模组);
        var 直接场景 = 解释器.开始场景(
            扫描前,
            2,
            9,
            "POSTBATTLE-R-HOST-E2E-R1正式执行S_00场景2段9");
        var 结果 = 解释器.推进(直接场景);
        Assert.Equal(剧本推进结果类型.等待, 结果.类型);
        Assert.Equal("战利品", 结果.等待?.用途);
        return 结果;
    }

    private static 剧本推进结果 推进S00胜利终局到剧本请求(
        只读模组包 模组,
        剧本推进结果 结果)
    {
        var 协调器 = new 第一阶段战场回合协调器(new 第一阶段EEX解释器(模组));
        for (var i = 0; i < 2_000 && 结果.类型 == 剧本推进结果类型.等待; i += 1)
        {
            var 等待 = Assert.IsType<剧本等待请求>(结果.等待);
            var 输入 = 等待.类型 switch
            {
                剧本等待类型.延时 => new 剧本输入(等待.任务ID, 经过兼容时间格: long.MaxValue),
                剧本等待类型.文字 => new 剧本输入(等待.任务ID, 已确认: true),
                _ => new 剧本输入(等待.任务ID, 外部任务已完成: true),
            };
            结果 = 协调器.推进(结果.状态, 输入);
        }

        Assert.Equal(剧本推进结果类型.请求切换剧本, 结果.类型);
        return 结果;
    }

    private static 游戏状态 结清请求态的持久表现队列(
        只读模组包 模组,
        游戏状态 状态)
    {
        var 派发器 = new S战场事件派发器(new 第一阶段EEX解释器(模组));
        var 期望请求 = 状态.全局剧情.下一剧本;
        for (var i = 0; i < 256; i += 1)
        {
            var 步骤 = 战斗表现屏障接口.明确快跳一步(派发器, 状态);
            if (步骤.本次消费批次 is null)
            {
                Assert.Equal(战斗表现屏障完成状态.已完成, 步骤.完成状态);
                Assert.Equal(期望请求, 状态.全局剧情.下一剧本);
                Assert.Equal(期望请求, 状态.剧本解释器.下一剧本);
                return 状态;
            }

            状态 = 步骤.可保存规则状态;
            Assert.Equal(期望请求, 状态.全局剧情.下一剧本);
            Assert.Equal(期望请求, 状态.剧本解释器.下一剧本);
        }

        throw new Xunit.Sdk.XunitException("持久R01请求态的表现队列没有在256步内结清。");
    }

    private static 游戏状态 推进宿主到R01首个稳定边界(兼容引擎游戏 宿主)
    {
        var 请求消费次数 = 0;
        var 上一步仍有请求 = true;
        for (var i = 0; i < 2_048; i += 1)
        {
            var 宿主步 = 宿主.执行一次模式中立战斗宿主原子步();
            var 状态 = Assert.IsType<游戏状态>(宿主步.步后可保存规则状态);
            Assert.NotEqual("R_02.EEX", 状态.剧本解释器.剧本文件);
            var 当前仍有请求 = 状态.全局剧情.下一剧本 is not null
                || 状态.剧本解释器.下一剧本 is not null;
            if (上一步仍有请求 && !当前仍有请求)
            {
                请求消费次数 += 1;
            }

            上一步仍有请求 = 当前仍有请求;
            if (string.Equals(状态.剧本解释器.剧本文件, "R_01.EEX", StringComparison.OrdinalIgnoreCase)
                && !当前仍有请求)
            {
                Assert.Equal(1, 请求消费次数);
                Assert.NotEqual(剧本推进结果类型.请求切换剧本, 宿主步.剧本结果?.类型);
                return 状态;
            }
        }

        var 终态 = 宿主.取得无画面宿主当前可保存规则状态();
        var 宿主结果 = 取得私有字段值(宿主, "剧本结果") as 剧本推进结果;
        throw new Xunit.Sdk.XunitException(
            "S00的持久R01请求没有在2,048个正式宿主原子步内到达R01首个稳定边界："
            + $"剧本={终态.剧本解释器.剧本文件}，"
            + $"全局请求={终态.全局剧情.下一剧本}，"
            + $"解释器请求={终态.剧本解释器.下一剧本}，"
            + $"宿主结果={宿主结果?.类型}/{宿主结果?.等待?.类型}，"
            + $"普通FIFO={终态.战场.表现事件.Count}，"
            + $"雷具FIFO={终态.战场.雷具表现事件.Count}，"
            + $"Barrier={终态.战场.离场表现屏障 is not null}。");
    }

    private static void 断言随机十字段与二百项表全等(
        随机数状态 期望,
        随机数状态 实际)
    {
        Assert.Equal(期望.全局随机状态, 实际.全局随机状态);
        Assert.Equal(200, 期望.当前回合概率表.Length);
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

    private static string 取得本切片产物根()
    {
        var 根 = Environment.GetEnvironmentVariable("E5_TEST_ARTIFACT_DIR");
        Assert.False(string.IsNullOrWhiteSpace(根));
        Assert.True(Path.IsPathFullyQualified(根));
        var 完整根 = Path.GetFullPath(根!);
        Assert.True(是唯一产物根内路径(完整根));
        Directory.CreateDirectory(完整根);
        return 完整根;
    }

    private static bool 是唯一产物根内路径(string 路径)
    {
        var 完整路径 = Path.TrimEndingDirectorySeparator(Path.GetFullPath(路径));
        var 完整唯一根 = Path.TrimEndingDirectorySeparator(Path.GetFullPath(唯一产物根));
        var 唯一根前缀 = 完整唯一根 + Path.DirectorySeparatorChar;
        return string.Equals(完整路径, 完整唯一根, StringComparison.OrdinalIgnoreCase)
            || 完整路径.StartsWith(唯一根前缀, StringComparison.OrdinalIgnoreCase);
    }

    private static void 安全删除本切片目录(string 目录)
    {
        var 完整目录 = Path.GetFullPath(目录);
        var 产物根 = $"{Path.GetFullPath(取得本切片产物根())
            .TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar)}"
            + Path.DirectorySeparatorChar;
        if (Directory.Exists(完整目录)
            && 完整目录.StartsWith(产物根, StringComparison.OrdinalIgnoreCase)
            && Path.GetFileName(完整目录).StartsWith(
                "postbattle-r-host-e2e-r1-",
                StringComparison.Ordinal))
        {
            Directory.Delete(完整目录, recursive: true);
        }
    }

    private static (只读模组包 模组, S战场事件派发器 派发器, 游戏状态 状态)
        建立正式离场屏障()
    {
        var 路径 = Environment.GetEnvironmentVariable("E5_TEST_PACKAGE_DIR");
        if (string.IsNullOrWhiteSpace(路径))
        {
            throw new InvalidOperationException("未设置E5_TEST_PACKAGE_DIR。 ");
        }
        var 模组 = 只读模组包.打开(路径);
        var 解释器 = new 第一阶段EEX解释器(模组);
        var 状态 = 新游戏状态工厂.建立(
            模组,
            Guid.Parse("93333333-3333-3333-3333-333333333333"),
            new DateTimeOffset(2026, 8, 9, 12, 0, 0, TimeSpan.Zero));
        状态 = 解释器.装入剧本(
            状态,
            new 剧本请求(剧本类别.S战场, 0),
            "MonoGame强屏障测试");
        var 布尔变量 = 状态.全局剧情.布尔变量.ToArray();
        foreach (var 编号 in new[] { 20, 21, 22, 23, 30, 32, 33 })
        {
            布尔变量[编号] = true;
        }
        布尔变量[0] = false;
        布尔变量[1] = false;
        布尔变量[31] = false;
        var 人物 = 状态.队伍与人物.人物.ToArray();
        人物[0] = 人物[0] with { 加入状态 = 人物加入状态.已加入 };
        var 主角 = 建立单位(0, 0, 战场阵营.我军, 0, 100, new 坐标(7, 14));
        var 敌人 = 建立单位(36, 8, 战场阵营.敌军, 2, 0, new 坐标(7, 3));
        var 占用表 = 原版战场占用表规则.建立空表();
        var (宽, 高) = 模组.取得战场地图尺寸(状态.战场.地图号);
        占用表 = 原版战场占用表规则.写入(
            占用表, 宽, 高, 主角.坐标, 主角.记录号, 主角.原版活动类型);
        占用表 = 原版战场占用表规则.写入(
            占用表, 宽, 高, 敌人.坐标, 敌人.记录号, 敌人.原版活动类型);
        状态 = 状态 with
        {
            全局剧情 = 状态.全局剧情 with { 布尔变量 = 布尔变量 },
            队伍与人物 = 状态.队伍与人物 with { 人物 = 人物 },
            剧本解释器 = 状态.剧本解释器 with
            {
                正在执行 = false,
                场景号 = 2,
                段号 = 1,
                事件路径 = [],
                栈 = [],
                等待类型 = 剧本等待类型.无,
                等待任务ID = null,
                等待数据 = null,
                本轮命令保护计数 = 0,
            },
            战场 = 状态.战场 with
            {
                进行中 = true,
                实例ID = Guid.Parse("94444444-4444-4444-4444-444444444444"),
                回合 = 1,
                当前阵营 = 战场阵营.我军,
                阶段 = "MonoGame强屏障测试",
                单位 = [主角, 敌人],
                原版地图占用表 = 占用表,
                表现事件 = [],
                结果 = 战斗结果.未结束,
                临时全局值 = 状态.战场.临时全局值
                    .Where(项 => 项.名称 is not ("最大回合数" or "天气类别"))
                    .Append(new 命名整数状态("天气类别", 0))
                    .Append(new 命名整数状态("最大回合数", 20))
                    .Append(new 命名整数状态("敌方主将人物号", 3))
                    .Append(new 命名整数状态("敌方主将条件有效", 0))
                    .Append(new 命名整数状态("我方主将人物号", 0))
                    .Append(new 命名整数状态("我方主将条件有效", 1))
                    .ToArray(),
            },
        };
        状态 = new 第一阶段战斗控制器(模组).执行玩家动作(
            状态,
            new 玩家战斗动作(
                主角.记录号,
                主角.坐标,
                玩家战斗动作类型.待命));
        var 派发器 = new S战场事件派发器(解释器);
        var 屏障状态 = 派发器.推进动作收尾(状态).状态;
        Assert.NotNull(屏障状态.战场.离场表现屏障);
        return (模组, 派发器, 屏障状态);
    }

    private static bool 调用正式读取存档(兼容引擎游戏 宿主, string? 路径)
    {
        var 方法 = typeof(兼容引擎游戏).GetMethod(
            "读取存档",
            BindingFlags.Instance | BindingFlags.NonPublic)
            ?? throw new InvalidOperationException("没有找到正式读取存档入口。");
        try
        {
            return Assert.IsType<bool>(方法.Invoke(宿主, [路径]));
        }
        catch (TargetInvocationException 异常) when (异常.InnerException is not null)
        {
            throw 异常.InnerException;
        }
    }

    private static bool 调用保存当前游戏(兼容引擎游戏 宿主, string 原因)
    {
        var 方法 = typeof(兼容引擎游戏).GetMethod(
            "保存当前游戏",
            BindingFlags.Instance | BindingFlags.NonPublic)
            ?? throw new InvalidOperationException("没有找到正式手动保存入口。");
        return Assert.IsType<bool>(方法.Invoke(宿主, [原因, ""]));
    }

    private static bool 调用保存自动快照(
        兼容引擎游戏 宿主,
        游戏状态 状态,
        string 原因)
    {
        var 方法 = typeof(兼容引擎游戏).GetMethod(
            "保存自动快照",
            BindingFlags.Instance | BindingFlags.NonPublic)
            ?? throw new InvalidOperationException("没有找到正式自动快照入口。");
        return Assert.IsType<bool>(方法.Invoke(宿主, [状态, 原因]));
    }

    private static object? 调用私有方法(
        兼容引擎游戏 宿主,
        string 方法名,
        params object?[] 参数)
    {
        var 方法 = typeof(兼容引擎游戏).GetMethod(
            方法名,
            BindingFlags.Instance | BindingFlags.NonPublic)
            ?? throw new InvalidOperationException($"没有找到宿主方法：{方法名}");
        try
        {
            return 方法.Invoke(宿主, 参数);
        }
        catch (TargetInvocationException 异常) when (异常.InnerException is not null)
        {
            throw 异常.InnerException;
        }
    }

    private static 游戏状态 建立State5旧4065扫描状态(
        只读模组包 模组,
        游戏状态 来源,
        int 旧目标HP = 100)
    {
        var 清洁 = 建立State5清洁战斗状态(模组, 来源, 旧目标HP);
        var 已发布 = 战场动作收尾器.发布特殊包装四零六五D九(清洁);
        return 战场动作收尾器.开始当前S事件扫描(已发布).状态;
    }

    private static 游戏状态 建立State5清洁战斗状态(
        只读模组包 模组,
        游戏状态 来源,
        int 目标HP)
    {
        var 目标 = 来源.战场.单位.Single(项 => 项.记录号 == 36) with
        {
            HP = 目标HP,
            在场 = true,
            可以行动 = true,
            原版活动类型 = 2,
        };
        var 施术者 = 来源.战场.单位.Single(项 => 项.记录号 == 0) with
        {
            原版AI分类 = 7,
        };
        var (宽, 高) = 模组.取得战场地图尺寸(来源.战场.地图号);
        var 占用表 = 原版战场占用表规则.建立空表();
        foreach (var 单位 in new[] { 施术者, 目标 })
        {
            占用表 = 原版战场占用表规则.写入(
                占用表,
                宽,
                高,
                单位.坐标,
                单位.记录号,
                单位.原版活动类型);
        }
        return 来源 with
        {
            战场 = 来源.战场 with
            {
                单位 = [施术者, 目标],
                原版地图占用表 = 占用表,
                表现事件 = [],
                离场表现屏障 = null,
                动作收尾 = null,
                事件扫描中 = false,
                事件扫描下一段 = 1,
                结果 = 战斗结果.未结束,
                野球拳续执行状态 = new 野球拳续执行状态(
                    72,
                    checked((byte)施术者.记录号),
                    2,
                    0,
                    1,
                    checked((byte)目标.记录号),
                    byte.MaxValue,
                    野球拳续执行点.目标后四零六五D九,
                    来源.随机数.随机消耗序号,
                    false),
                当前选择记录号 = 施术者.记录号,
                当前目标记录号 = 目标.记录号,
                玩家待执行动作 = 玩家战斗动作类型.招式.ToString(),
                玩家待执行编号 = 72,
            },
        };
    }

    private static 游戏状态 追加State5零HP单位(
        只读模组包 模组,
        游戏状态 状态,
        int 记录号,
        int 人物号,
        坐标 坐标)
    {
        var 单位 = 建立单位(记录号, 人物号, 战场阵营.敌军, 2, 0, 坐标);
        var (宽, 高) = 模组.取得战场地图尺寸(状态.战场.地图号);
        return 状态 with
        {
            战场 = 状态.战场 with
            {
                单位 = 状态.战场.单位.Append(单位).ToArray(),
                原版地图占用表 = 原版战场占用表规则.写入(
                    状态.战场.原版地图占用表,
                    宽,
                    高,
                    单位.坐标,
                    单位.记录号,
                    单位.原版活动类型),
            },
        };
    }

    private static 兼容引擎游戏 建立完整表现正式回读宿主(
        只读模组包 模组,
        游戏状态 状态)
    {
        var 宿主 = new 兼容引擎游戏(new 兼容引擎运行配置(
            模组包目录: 模组.根目录,
            战斗表现模式: 战斗表现模式.完整));
        设置私有字段(宿主, "资源库", new 模组表现资源库(模组.根目录));
        设置私有字段(
            宿主,
            "战斗常量",
            模组.读取已核对Json<当前版本战斗常量>("数据/当前版本战斗常量.json"));
        _ = 宿主.接管已有状态(状态);
        return 宿主;
    }

    private static 兼容引擎游戏 建立快速表现正式回读宿主(
        只读模组包 模组,
        游戏状态 状态)
    {
        var 宿主 = new 兼容引擎游戏(new 兼容引擎运行配置(
            模组包目录: 模组.根目录,
            战斗表现模式: 战斗表现模式.快速));
        设置私有字段(宿主, "资源库", new 模组表现资源库(模组.根目录));
        设置私有字段(
            宿主,
            "战斗常量",
            模组.读取已核对Json<当前版本战斗常量>("数据/当前版本战斗常量.json"));
        _ = 宿主.接管已有状态(状态);
        return 宿主;
    }

    private static T 取得私有字段<T>(兼容引擎游戏 宿主, string 名称) where T : class =>
        Assert.IsType<T>(取得私有字段值(宿主, 名称));

    private static object? 取得私有字段值(兼容引擎游戏 宿主, string 名称) =>
        typeof(兼容引擎游戏).GetField(
            名称,
            BindingFlags.Instance | BindingFlags.NonPublic)?.GetValue(宿主);

    private static void 设置私有字段<T>(兼容引擎游戏 宿主, string 名称, T 值) where T : class
    {
        var 字段 = typeof(兼容引擎游戏).GetField(
            名称,
            BindingFlags.Instance | BindingFlags.NonPublic)
            ?? throw new InvalidOperationException($"没有找到宿主字段：{名称}");
        字段.SetValue(宿主, 值);
    }

    private static void 设置私有字段值(兼容引擎游戏 宿主, string 名称, object? 值)
    {
        var 字段 = typeof(兼容引擎游戏).GetField(
            名称,
            BindingFlags.Instance | BindingFlags.NonPublic)
            ?? throw new InvalidOperationException($"没有找到宿主字段：{名称}");
        字段.SetValue(宿主, 值);
    }

    private static void 断言旧完整表现任务未变(
        兼容引擎游戏 宿主,
        战斗表现批次状态机 旧状态机,
        游戏状态 旧最终状态,
        byte[] 旧队列)
    {
        Assert.Same(旧状态机, 取得私有字段<战斗表现批次状态机>(
            宿主,
            "战斗表现批次状态机"));
        Assert.Same(旧最终状态, 取得私有字段<游戏状态>(宿主, "战斗表现最终状态"));
        Assert.Equal(旧队列, 模组包Json.序列化(
            取得私有字段<战斗表现事件状态[]>(宿主, "战斗表现队列")));
    }

    private static void 安全删除正式读档测试目录(string 目录)
    {
        var 完整路径 = Path.GetFullPath(目录);
        var 临时根 = Path.GetFullPath(Path.GetTempPath());
        if (Directory.Exists(完整路径)
            && 完整路径.StartsWith(
                $"{临时根}{Path.DirectorySeparatorChar}曹操传兼容引擎正式读档测试-",
                StringComparison.OrdinalIgnoreCase))
        {
            Directory.Delete(完整路径, recursive: true);
        }
    }

    private static byte[] 组成未核对正式存档(游戏状态 状态)
    {
        var 状态字节 = 模组包Json.序列化(状态);
        var 状态摘要 = 游戏状态比较器.生成摘要(状态);
        var 头 = new 新引擎存档头(
            新引擎存档协议.协议,
            状态.身份与版本.存档格式主版本,
            状态.身份与版本.存档格式次版本,
            状态.身份与版本.引擎版本,
            状态.身份与版本.MOD包摘要,
            状态.身份与版本.原始文件清单摘要,
            状态.身份与版本.兼容规则版本,
            状态.身份与版本.本局ID,
            Guid.Parse("98888888-8888-8888-8888-888888888888"),
            null,
            new DateTimeOffset(2026, 8, 10, 10, 3, 0, TimeSpan.Zero),
            状态.游戏时钟.累计兼容时间格,
            "核对失败正式读档测试",
            "",
            状态字节.LongLength,
            状态摘要.状态SHA256,
            状态摘要);
        var 头字节 = 模组包Json.序列化(头);
        using var 流 = new MemoryStream();
        流.Write(新引擎存档协议.文件头);
        Span<byte> 整数 = stackalloc byte[sizeof(long)];
        BinaryPrimitives.WriteInt32LittleEndian(整数[..sizeof(int)], 头字节.Length);
        流.Write(整数[..sizeof(int)]);
        流.Write(头字节);
        BinaryPrimitives.WriteInt64LittleEndian(整数, 状态字节.LongLength);
        流.Write(整数);
        流.Write(状态字节);
        var 正文 = 流.ToArray();
        流.Write(SHA256.HashData(正文));
        return 流.ToArray();
    }

    private static 雷具爆炸表现状态 建立雷具表现(游戏状态 状态, long 序号)
    {
        var 中心 = 状态.战场.单位[0].坐标;
        return new 雷具爆炸表现状态(
            序号,
            0,
            中心,
            [中心],
            [],
            0,
            null);
    }

    private static 战场单位状态 建立单位(
        int 记录号,
        int 人物号,
        战场阵营 阵营,
        byte 阵营分类,
        int hp,
        坐标 坐标) =>
        new(
            记录号,
            人物号,
            阵营,
            坐标,
            0,
            true,
            hp,
            100,
            hp > 0,
            0,
            1,
            -1,
            -1,
            -1,
            "",
            null,
            null,
            0,
            0,
            0,
            [],
            原版活动类型: 2,
            原版阵营分类: 阵营分类);

    [Fact]
    public void 按住确认不会穿透成多次确认()
    {
        var 服务 = new 输入边沿服务();
        var 按下 = new 原始输入状态(
            new HashSet<游戏输入键> { 游戏输入键.确认 },
            false,
            false,
            10,
            20,
            true);
        var 空 = new 原始输入状态(
            new HashSet<游戏输入键>(),
            false,
            false,
            10,
            20,
            true);

        Assert.Contains(游戏输入键.确认, 服务.更新(按下).新按键);
        Assert.Empty(服务.更新(按下).新按键);
        Assert.Empty(服务.更新(空).新按键);
        Assert.Contains(游戏输入键.确认, 服务.更新(按下).新按键);
    }

    [Fact]
    public void 鼠标只有进入画布或实际移动时才产生移动边沿()
    {
        var 服务 = new 输入边沿服务();
        var 原位 = new 原始输入状态(new HashSet<游戏输入键>(), false, false, 250, 200, true);
        var 移动 = new 原始输入状态(new HashSet<游戏输入键>(), false, false, 250, 238, true);

        Assert.True(服务.更新(原位).鼠标已移动);
        Assert.False(服务.更新(原位).鼠标已移动);
        Assert.True(服务.更新(移动).鼠标已移动);
        Assert.False(服务.更新(移动).鼠标已移动);
    }

    [Fact]
    public void 剧情快进必须持续按住回车半秒()
    {
        var 服务 = new 剧情长按快进服务();

        Assert.False(服务.更新(true, TimeSpan.FromMilliseconds(300)));
        Assert.False(服务.更新(true, TimeSpan.FromMilliseconds(199)));
        Assert.False(服务.已激活);
        Assert.True(服务.更新(true, TimeSpan.FromMilliseconds(1)));
        Assert.True(服务.已激活);
        Assert.False(服务.更新(true, TimeSpan.FromMilliseconds(89)));
        Assert.True(服务.更新(true, TimeSpan.FromMilliseconds(1)));

        Assert.False(服务.更新(false, TimeSpan.FromMilliseconds(1)));
        Assert.False(服务.已激活);
        Assert.False(服务.更新(true, TimeSpan.FromMilliseconds(499)));
    }

    [Fact]
    public void 剧情选择框只有点中具体选项才返回对应位置()
    {
        Assert.Equal(0, 剧情界面画面工厂.命中选择(250, 193, 3));
        Assert.Equal(1, 剧情界面画面工厂.命中选择(250, 231, 3));
        Assert.Equal(2, 剧情界面画面工厂.命中选择(250, 269, 3));
        Assert.Null(剧情界面画面工厂.命中选择(120, 231, 3));
        Assert.Null(剧情界面画面工厂.命中选择(250, 310, 3));
    }

    [Fact]
    public void 动画按真实毫秒推进而不是按显示器帧数()
    {
        var 播放器 = new 定时帧播放器(3, 100, false);

        播放器.更新(TimeSpan.FromMilliseconds(50));
        Assert.Equal(0, 播放器.当前帧);
        播放器.更新(TimeSpan.FromMilliseconds(250));
        Assert.Equal(2, 播放器.当前帧);
        Assert.True(播放器.已完成);
    }

    [Fact]
    public void 调色板按蓝红绿顺序和高四位解码()
    {
        var 调色板 = 索引色画面解码器.解码调色板([0xA7, 0x31, 0xF2]);

        Assert.Equal(new 像素颜色(0x30, 0xF0, 0xA0, 255), 调色板[0]);
    }

    [Fact]
    public void Mcall内置四位调色板不再右移()
    {
        var 调色板 = 索引色画面解码器.解码调色板([10, 3, 15], true);

        Assert.Equal(new 像素颜色(48, 240, 160, 255), 调色板[0]);
    }

    [Fact]
    public void 零号透明像素同时清空颜色防止紫边()
    {
        var 画面 = 索引色画面解码器.解码普通画面(
            1,
            1,
            [0],
            [new 像素颜色(255, 0, 255, 255)],
            true);

        Assert.Equal(new 像素颜色(0, 0, 0, 0), 画面.像素[0]);
    }

    [Fact]
    public void HM图块按地图格拼成平面()
    {
        var 调色板 = Enumerable.Range(0, 4)
            .Select(值 => new 像素颜色((byte)值, 0, 0, 255))
            .ToArray();

        var 画面 = 索引色画面解码器.拼合战场图块(
            2,
            1,
            2,
            [
                0, 1,
                2, 3,
                3, 2,
                1, 0,
            ],
            调色板);

        Assert.Equal(4, 画面.宽);
        Assert.Equal(2, 画面.高);
        Assert.Equal(
            new byte[] { 0, 1, 3, 2, 2, 3, 1, 0 },
            画面.像素.Select(像素 => 像素.红).ToArray());
    }

    [Fact]
    public void Windows八位DIB按底向上行和调色板解成原版工具栏画面()
    {
        var 数据 = new byte[40 + 8 + 8];
        System.Buffers.Binary.BinaryPrimitives.WriteInt32LittleEndian(数据.AsSpan(0, 4), 40);
        System.Buffers.Binary.BinaryPrimitives.WriteInt32LittleEndian(数据.AsSpan(4, 4), 2);
        System.Buffers.Binary.BinaryPrimitives.WriteInt32LittleEndian(数据.AsSpan(8, 4), 2);
        System.Buffers.Binary.BinaryPrimitives.WriteUInt16LittleEndian(数据.AsSpan(12, 2), 1);
        System.Buffers.Binary.BinaryPrimitives.WriteUInt16LittleEndian(数据.AsSpan(14, 2), 8);
        System.Buffers.Binary.BinaryPrimitives.WriteUInt32LittleEndian(数据.AsSpan(32, 4), 2);
        数据[40] = 3;
        数据[41] = 2;
        数据[42] = 1;
        数据[44] = 30;
        数据[45] = 20;
        数据[46] = 10;
        数据[48] = 1;
        数据[49] = 0;
        数据[52] = 0;
        数据[53] = 1;

        var 画面 = WindowsDIB画面解码器.解码八位索引色(数据);

        Assert.Equal((2, 2), (画面.宽, 画面.高));
        Assert.Equal(new 像素颜色(1, 2, 3, 255), 画面.像素[0]);
        Assert.Equal(new 像素颜色(10, 20, 30, 255), 画面.像素[1]);
        Assert.Equal(new 像素颜色(10, 20, 30, 255), 画面.像素[2]);
        Assert.Equal(new 像素颜色(1, 2, 3, 255), 画面.像素[3]);
    }

    [Fact]
    public void 原版八个工具栏按钮有固定位置和间隔()
    {
        Assert.Equal(8, 游戏内菜单状态.工具栏按钮.Count);
        Assert.Equal(0, 游戏内菜单状态.命中工具栏按钮(8, 8));
        Assert.Equal(4, 游戏内菜单状态.命中工具栏按钮(127, 8));
        Assert.Null(游戏内菜单状态.命中工具栏按钮(123, 8));
    }

    [Fact]
    public void 左侧工作台存档窗口的列表和三个操作按钮互不重叠()
    {
        Assert.Equal(5, 游戏内菜单状态.存档可见行数);
        Assert.False(游戏内菜单状态.存档列表区域.Intersects(游戏内菜单状态.存档主要按钮));
        Assert.False(游戏内菜单状态.存档主要按钮.Intersects(游戏内菜单状态.存档删除按钮));
        Assert.False(游戏内菜单状态.存档删除按钮.Intersects(游戏内菜单状态.存档返回按钮));
        Assert.True(游戏内菜单状态.存档列表区域.Contains(130, 140));
    }

    [Fact]
    public void 实用型页面的鼠标区域与可见行数相符()
    {
        Assert.False(游戏内菜单状态.设置音乐区域.Intersects(游戏内菜单状态.设置音效区域));
        Assert.Equal(6, 游戏内菜单状态.人物情报可见行数);
        Assert.Equal(216, 游戏内菜单状态.人物情报可见行数 * 游戏内菜单状态.人物情报行高);
        Assert.Equal(9, 游戏内菜单状态.宝物图鉴可见行数);
        Assert.Equal(243, 游戏内菜单状态.宝物图鉴可见行数 * 游戏内菜单状态.宝物图鉴行高);
        Assert.False(游戏内菜单状态.页面主要按钮.Intersects(游戏内菜单状态.页面次要按钮));
        Assert.False(游戏内菜单状态.页面次要按钮.Intersects(游戏内菜单状态.页面返回按钮));
        Assert.True(游戏内菜单状态.背包列表区域.Contains(160, 150));
        Assert.True(游戏内菜单状态.部队装备槽列表区域.Contains(330, 270));
    }

    [Fact]
    public void 空存档窗口也能生成完整的半透明画面()
    {
        var 菜单 = new 游戏内菜单状态();
        菜单.打开(游戏内菜单页.保存进度);
        var 工具栏 = new 已解码画面(192, 28, new 像素颜色[192 * 28]);

        var 画面 = 游戏内菜单画面工厂.建立(
            null, null, null, 工具栏, false, false, false, false, 菜单);

        Assert.Equal((640, 480), (画面.宽, 画面.高));
        Assert.True(画面.像素[60 * 640 + 25].透明度 > 0);
        Assert.True(画面.像素[400 * 640 + 400].透明度 > 0);
    }

    [Fact]
    public void 快照树窗口有独立入口并能生成空树画面()
    {
        Assert.False(游戏内菜单状态.快照切换按钮.Intersects(游戏内菜单状态.存档列表区域));
        Assert.False(游戏内菜单状态.快照说明按钮.Intersects(游戏内菜单状态.存档主要按钮));
        var 菜单 = new 游戏内菜单状态();
        菜单.打开(游戏内菜单页.快照树);
        var 工具栏 = new 已解码画面(192, 28, new 像素颜色[192 * 28]);

        var 画面 = 游戏内菜单画面工厂.建立(
            null, null, null, 工具栏, false, false, false, false, 菜单);

        Assert.Equal((640, 480), (画面.宽, 画面.高));
        Assert.True(画面.像素[160 * 640 + 24].透明度 > 0);
        Assert.True(画面.像素[410 * 640 + 430].透明度 > 0);
    }

    [Fact]
    public void 战斗工具栏可以只启用保存按钮()
    {
        var 红色像素 = Enumerable.Repeat(new 像素颜色(255, 0, 0, 255), 192 * 28).ToArray();
        var 工具栏 = new 已解码画面(192, 28, 红色像素);
        var 菜单 = new 游戏内菜单状态();

        var 画面 = 游戏内菜单画面工厂.建立(
            null, null, null, 工具栏, true, false, true, false, 菜单);
        var 保存框 = 游戏内菜单状态.工具栏按钮[1];
        var 读档框 = 游戏内菜单状态.工具栏按钮[2];
        var 保存像素 = 画面.像素[(保存框.Y + 8) * 640 + 保存框.X + 8];
        var 读档像素 = 画面.像素[(读档框.Y + 8) * 640 + 读档框.X + 8];

        Assert.True(保存像素.红 > 保存像素.绿);
        Assert.Equal(读档像素.红, 读档像素.绿);
        Assert.Equal(读档像素.绿, 读档像素.蓝);
    }

    [Fact]
    public void 战场范围使用原版网点颜色()
    {
        Assert.Equal(System.Drawing.Color.FromArgb(255, 0, 0, 192), 战场界面画面工厂.原版移动范围色);
        Assert.Equal(System.Drawing.Color.FromArgb(255, 240, 0, 0), 战场界面画面工厂.原版攻击范围色);
    }

    [Theory]
    [InlineData("SE00.WAV", 0)]
    [InlineData("SE_M_36.WAV", 136)]
    [InlineData("SE_E_08.WAV", 208)]
    public void 音效文件名按原编号规则换算(string 文件名, int 预期)
    {
        Assert.Equal(预期, 音频播放服务.从音效文件名取编号(文件名));
    }

    [Theory]
    [InlineData(0, 0, true)]
    [InlineData(0, 2, false)]
    [InlineData(0, 3, true)]
    [InlineData(1, 0, false)]
    [InlineData(1, 2, false)]
    [InlineData(1, 3, true)]
    public void 招式动画声音按原记录事件触发(int 记录号, uint 本步事件号, bool 预期)
    {
        Assert.Equal(
            预期,
            当前版本招式动画声音规则.当前记录需要播放(记录号, 本步事件号));
        Assert.Equal(104, 当前版本招式动画声音规则.取得音效号(0xABCD0004));
    }

    [Fact]
    public void Wav格式从Fmt块读取()
    {
        byte[] 数据 =
        [
            0x52, 0x49, 0x46, 0x46, 36, 0, 0, 0,
            0x57, 0x41, 0x56, 0x45,
            0x66, 0x6D, 0x74, 0x20, 16, 0, 0, 0,
            1, 0, 2, 0, 0x44, 0xAC, 0, 0,
            0, 0, 0, 0, 4, 0, 16, 0,
            0x64, 0x61, 0x74, 0x61, 0, 0, 0, 0,
        ];

        Assert.Equal(new Wav格式(1, 2, 44100, 16), Wav格式识别器.识别(数据));
    }

    [Fact]
    public void AVI视频流头可以识别Xvid编码()
    {
        var 数据 = new byte[64];
        System.Text.Encoding.ASCII.GetBytes("strh").CopyTo(数据, 8);
        System.Text.Encoding.ASCII.GetBytes("vids").CopyTo(数据, 16);
        System.Text.Encoding.ASCII.GetBytes("xvid").CopyTo(数据, 20);

        Assert.Equal("xvid", Windows片头播放器.读取AVI视频编码(数据));
    }

    [Fact]
    public void 片头自然结束和跳过都只进入同一个主菜单出口()
    {
        var 自然 = new 启动流程状态机(false);
        var 跳过 = new 启动流程状态机(false);

        自然.片头自然结束();
        跳过.处理输入(
            输入(新鼠标左键: true),
            主菜单像素布局.建立());

        Assert.Equal(启动画面阶段.主菜单, 自然.阶段);
        Assert.Equal(启动画面阶段.主菜单, 跳过.阶段);
        Assert.NotEqual(自然.片头结束原因, 跳过.片头结束原因);
    }

    [Fact]
    public void 主菜单对话框和点击区固定成同一套像素()
    {
        var 布局 = 主菜单像素布局.建立();

        Assert.Equal(new Microsoft.Xna.Framework.Rectangle(18, 138, 220, 306), 布局.对话框);
        Assert.Equal(new Microsoft.Xna.Framework.Rectangle(20, 178, 216, 264), 布局.客户区);
        Assert.Equal(new Microsoft.Xna.Framework.Rectangle(30, 190, 196, 44), 布局.按钮[0]);
        Assert.Equal(new Microsoft.Xna.Framework.Rectangle(30, 358, 196, 44), 布局.按钮[3]);
    }

    [Fact]
    public void 键盘和鼠标都能选择闯荡江湖()
    {
        var 布局 = 主菜单像素布局.建立();
        var 键盘流程 = new 启动流程状态机(true);
        var 鼠标流程 = new 启动流程状态机(true);

        var 键盘动作 = 键盘流程.处理输入(
            输入(新按键: new HashSet<游戏输入键> { 游戏输入键.确认 }),
            布局);
        var 第一按钮 = 布局.按钮[0];
        var 鼠标动作 = 鼠标流程.处理输入(
            输入(
                新鼠标左键: true,
                X: 第一按钮.Center.X,
                Y: 第一按钮.Center.Y),
            布局);

        Assert.Equal(启动流程动作.开始新游戏, 键盘动作);
        Assert.Equal(启动流程动作.开始新游戏, 鼠标动作);
        Assert.Equal(启动画面阶段.新游戏已经建立, 键盘流程.阶段);
        Assert.Equal(启动画面阶段.新游戏已经建立, 鼠标流程.阶段);
    }

    [Fact]
    public void 主菜单上下选择会循环且重出江湖发出读档动作()
    {
        var 布局 = 主菜单像素布局.建立();
        var 流程 = new 启动流程状态机(true);

        流程.处理输入(
            输入(新按键: new HashSet<游戏输入键> { 游戏输入键.上 }),
            布局);
        Assert.Equal(3, 流程.当前项目);
        流程.处理输入(
            输入(新按键: new HashSet<游戏输入键> { 游戏输入键.下 }),
            布局);
        流程.处理输入(
            输入(新按键: new HashSet<游戏输入键> { 游戏输入键.下 }),
            布局);
        var 动作 = 流程.处理输入(
            输入(新按键: new HashSet<游戏输入键> { 游戏输入键.确认 }),
            布局);

        Assert.Equal(1, 流程.当前项目);
        Assert.Equal(启动流程动作.读取存档, 动作);
        Assert.Equal(启动画面阶段.主菜单, 流程.阶段);
        Assert.Null(流程.最近提示);
    }

    [Fact]
    public void 清晰字体主菜单能生成透明叠加画面()
    {
        var 画面 = 系统主菜单画面工厂.建立(主菜单像素布局.建立(), 0, null);

        Assert.Equal((640, 480), (画面.宽, 画面.高));
        Assert.Equal(0, 画面.像素[0].透明度);
        Assert.Contains(画面.像素, 像素 => 像素.透明度 > 0);
    }

    [Fact]
    public void 真实转换包能读出任务五代表资源()
    {
        var 路径 = Environment.GetEnvironmentVariable("E5_TEST_PACKAGE_DIR");
        if (string.IsNullOrWhiteSpace(路径) || !Directory.Exists(路径))
        {
            return;
        }

        var 资源 = new 模组表现资源库(路径);
        var 背景 = 资源.读取R背景(9);
        var 会客厅 = 资源.读取R背景(48);
        var 战场 = 资源.读取战场底图(0);
        var 人物 = 资源.读取分帧图片("PMAPOBJ.e5", 0, 0, "Pmpalet.e5", 0, true);
        var 单位 = 资源.读取分帧图片("UNIT_MOV.E5", 0, 0, "Spalet.e5", 0, true);
        var Meff = 资源.读取动画主画面("Meff.e5", 3, 0, 0);
        var Mcall = 资源.读取动画主画面("Mcall00.e5", 0, 0, 0);
        var 字模 = 资源.读取归档Font字模(0);
        var 标题 = 资源.读取Logo画面(0);

        for (var 画面号 = 0; 画面号 < 232; 画面号 += 1)
        {
            var 当前背景 = 资源.读取R背景(画面号);
            Assert.Equal((640, 400), (当前背景.宽, 当前背景.高));
            Assert.Equal(256000, 当前背景.像素.Count);
        }

        Assert.Equal((640, 400), (背景.宽, 背景.高));
        Assert.Equal(new 像素颜色(192, 192, 176, 255), 背景.像素[0]);
        Assert.Equal(new 像素颜色(80, 64, 64, 255), 背景.像素[200 * 背景.宽 + 320]);
        Assert.Equal(new 像素颜色(160, 144, 128, 255), 会客厅.像素[0]);
        Assert.Equal(new 像素颜色(176, 80, 32, 255), 会客厅.像素[200 * 会客厅.宽 + 320]);
        Assert.Equal((864, 1152), (战场.宽, 战场.高));
        Assert.Equal((48, 64), (人物.宽, 人物.高));
        Assert.Equal((48, 48), (单位.宽, 单位.高));
        Assert.True(Meff.宽 > 0 && Meff.高 > 0);
        Assert.Equal((240, 240), (Mcall.宽, Mcall.高));
        Assert.Equal((16, 16), (字模.宽, 字模.高));
        Assert.Equal((640, 400), (标题.宽, 标题.高));
        Assert.Equal(35, 资源.音频视频.第一阶段音乐.Count);
        Assert.True(资源.音频视频.第一阶段音效.Count >= 30);
        Assert.Equal(3, 资源.音频视频.音效格式验收样本.Count);
        Assert.Equal("资源/视频/logo.avi", 资源.音频视频.片头视频.包内相对路径);

        foreach (var 动画值 in new[] { 3, 4, 24 })
        {
            var 动画 = 资源.取得战斗效果动画(动画值);
            Assert.Equal(动画.播放记录数, 动画.播放记录.Count);
            Assert.True(动画.每步间隔毫秒 is 50 or 100);
            var 第一帧 = 资源.读取战斗效果帧(动画, 动画.播放记录[0], 0);
            Assert.Equal((动画.帧宽, 动画.帧高), (第一帧.宽, 第一帧.高));
            Assert.Contains(第一帧.像素, 像素 => 像素.透明度 > 0);
        }
    }

    [Fact]
    [Trait("类别", "真实模组")]
    public void 当前七十四项招式引用的Meff和Mcall都能读取代表帧()
    {
        var 路径 = Environment.GetEnvironmentVariable("E5_TEST_PACKAGE_DIR");
        if (string.IsNullOrWhiteSpace(路径) || !Directory.Exists(路径))
        {
            return;
        }

        var 资源 = new 模组表现资源库(路径);
        var 动画值 = Enumerable.Range(0, 当前版本招式动画表.数量)
            .Select(当前版本招式动画表.取得)
            .Where(值 => 值 != 0xFF)
            .Distinct()
            .Order()
            .ToArray();
        Assert.NotEmpty(动画值);
        var 已导入音效号 = 资源.音频视频.第一阶段音效
            .Select(项 => 音频播放服务.从音效文件名取编号(Path.GetFileName(项.包内相对路径)))
            .ToHashSet();
        foreach (var 值 in 动画值)
        {
            var 动画 = 资源.取得战斗效果动画(值);
            Assert.Contains(100 + (int)(动画.整段事件号 & 0xFF), 已导入音效号);
            var 有可见画面 = false;
            foreach (var 记录 in 动画.播放记录)
            {
                var 画面 = 资源.读取战斗效果帧(动画, 记录, 0);
                Assert.Equal((动画.帧宽, 动画.帧高), (画面.宽, 画面.高));
                有可见画面 |= 画面.像素.Any(像素 => 像素.透明度 > 0);
            }
            Assert.True(有可见画面, $"动画值{值}整段没有任何可见像素。");
        }
    }

    private static 输入边沿事件 输入(
        IReadOnlySet<游戏输入键>? 新按键 = null,
        bool 新鼠标左键 = false,
        int X = 0,
        int Y = 0) =>
        new(
            1,
            新按键 ?? new HashSet<游戏输入键>(),
            新鼠标左键,
            false,
            X,
            Y,
            true);
}
