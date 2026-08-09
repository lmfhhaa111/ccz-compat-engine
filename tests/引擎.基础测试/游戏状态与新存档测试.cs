using System.Buffers.Binary;
using System.Security.Cryptography;
using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Nodes;
using 引擎.核心.存档;
using 引擎.核心.模组;
using 引擎.核心.状态;
using 引擎.数据.模组包;
using 引擎.战斗;

namespace 引擎.基础测试;

public sealed class 游戏状态与新存档测试
{
    private static readonly Guid 固定本局ID = Guid.Parse("11111111-1111-1111-1111-111111111111");
    private static readonly Guid 固定存档ID = Guid.Parse("22222222-2222-2222-2222-222222222222");
    private static readonly JsonSerializerOptions 旧JSON选项 = new()
    {
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
        WriteIndented = true,
    };
    private static readonly DateTimeOffset 固定时间 =
        new(2026, 7, 27, 12, 0, 0, TimeSpan.Zero);

    [Fact]
    [Trait("类别", "真实模组")]
    public void state5只是读档宿主控制哨兵而不进入游戏状态序列化()
    {
        var 模组 = 打开真实模组包();
        if (模组 is null)
        {
            return;
        }

        var 状态 = 新游戏状态工厂.建立(模组, 固定本局ID, 固定时间);
        var 状态JSON = Encoding.UTF8.GetString(模组包Json.序列化(状态));

        Assert.DoesNotContain("state5", 状态JSON, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("正式读档接管后必须结束当前输入帧", 状态JSON, StringComparison.Ordinal);
        var 回读 = 模组包Json.反序列化<游戏状态>(模组包Json.序列化(状态));
        Assert.True(游戏状态比较器.比较(状态, 回读).完全一致);
    }

    [Fact]
    [Trait("类别", "真实模组")]
    public void 当前MOD包能建立完整的新游戏初始状态()
    {
        var 模组 = 打开真实模组包();
        if (模组 is null)
        {
            return;
        }

        var 状态 = 新游戏状态工厂.建立(模组, 固定本局ID, 固定时间);

        Assert.Equal(1024, 状态.队伍与人物.人物.Count);
        Assert.Equal(2048, 状态.全局剧情.布尔变量.Length);
        Assert.Equal(320, 状态.全局剧情.整数变量.Length);
        Assert.Equal(200, 状态.随机数.当前回合概率表.Length);
        Assert.Equal("R_00.EEX", 状态.剧本解释器.剧本文件);
        Assert.Equal(0, 状态.剧本解释器.当前命令全局序号);
        Assert.True(状态.错误与诊断.可以继续运行);
        游戏状态核对器.核对(状态, 模组);
        游戏状态核对器.核对可保存边界(状态);
    }

    [Fact]
    [Trait("类别", "真实模组")]
    public void 原版攻击前移动格数能随游戏状态存档往返()
    {
        var 模组 = 打开真实模组包();
        if (模组 is null)
        {
            return;
        }

        var 状态 = 新游戏状态工厂.建立(模组, 固定本局ID, 固定时间);
        状态 = 状态 with
        {
            战场 = 状态.战场 with { 原版攻击前移动格数 = 7 },
        };

        var 回读 = 模组包Json.反序列化<游戏状态>(模组包Json.序列化(状态));

        Assert.Equal((byte)7, 回读.战场.原版攻击前移动格数);
    }

    [Fact]
    [Trait("类别", "真实模组")]
    public void 再次开始新游戏不会带入上一局变量音乐和随机数()
    {
        var 模组 = 打开真实模组包();
        if (模组 is null)
        {
            return;
        }

        var 第一局 = 新游戏状态工厂.建立(模组, 固定本局ID, 固定时间);
        第一局.全局剧情.布尔变量[12] = true;
        第一局.全局剧情.整数变量[38] = 999;
        第一局.随机数.当前回合概率表[7] = 88;
        第一局 = 第一局 with
        {
            音频 = 第一局.音频 with
            {
                背景音乐Track号 = 2,
                当前WAV编号 = 3,
            },
        };

        var 第二局 = 新游戏状态工厂.建立(模组, 固定本局ID, 固定时间);
        var 干净基准 = 新游戏状态工厂.建立(模组, 固定本局ID, 固定时间);

        Assert.False(第二局.全局剧情.布尔变量[12]);
        Assert.Equal(0, 第二局.全局剧情.整数变量[38]);
        Assert.Equal(0, 第二局.随机数.当前回合概率表[7]);
        Assert.Null(第二局.音频.背景音乐Track号);
        Assert.Null(第二局.音频.当前WAV编号);
        Assert.True(游戏状态比较器.比较(干净基准, 第二局).完全一致);
    }

    [Fact]
    [Trait("类别", "真实模组")]
    public void 状态摘要和差分能指出真正变化的字段()
    {
        var 模组 = 打开真实模组包();
        if (模组 is null)
        {
            return;
        }

        var 原状态 = 新游戏状态工厂.建立(模组, 固定本局ID, 固定时间);
        var 新状态 = 原状态 with
        {
            背包和金钱 = 原状态.背包和金钱 with { 金钱 = 2000 },
        };

        var 原摘要 = 游戏状态比较器.生成摘要(原状态);
        var 新摘要 = 游戏状态比较器.生成摘要(新状态);
        var 差分 = 游戏状态比较器.比较(原状态, 新状态);

        Assert.NotEqual(原摘要.状态SHA256, 新摘要.状态SHA256);
        Assert.False(差分.完全一致);
        Assert.Contains(差分.差异, 项 => 项.字段路径 == "$.背包和金钱.金钱");
    }

    [Fact]
    [Trait("类别", "真实模组")]
    public void 新存档写出回读和父分支都不覆盖旧文件()
    {
        var 模组 = 打开真实模组包();
        if (模组 is null)
        {
            return;
        }

        var 目录 = 新测试目录();
        try
        {
            var 状态 = 新游戏状态工厂.建立(模组, 固定本局ID, 固定时间);
            var 第一份 = 新引擎存档写入器.保存(
                状态,
                模组,
                目录,
                null,
                "新游戏初始化",
                "第一份",
                固定时间,
                固定存档ID);
            var 头 = 新引擎存档读取器.读取头部(第一份.文件路径);
            var 回读 = 新引擎存档读取器.尝试读取(第一份.文件路径, 模组);

            Assert.True(回读.成功, 回读.错误?.说明);
            Assert.Equal(固定存档ID, 头.存档ID);
            Assert.Null(头.父存档ID);
            Assert.True(游戏状态比较器.比较(状态, 回读.状态!).完全一致);
            Assert.DoesNotContain(
                Directory.EnumerateFiles(目录),
                路径 => 路径.EndsWith(".未完成", StringComparison.Ordinal));

            var 人造状态 = 建立人造状态(回读.状态!);
            游戏状态核对器.核对(人造状态, 模组);
            var 第二份 = 新引擎存档写入器.保存(
                人造状态,
                模组,
                目录,
                固定存档ID,
                "继续后的新分支",
                "",
                固定时间.AddSeconds(1),
                Guid.Parse("33333333-3333-3333-3333-333333333333"));
            Assert.True(File.Exists(第一份.文件路径));
            Assert.True(File.Exists(第二份.文件路径));
            Assert.Equal(
                固定存档ID,
                新引擎存档读取器.读取头部(第二份.文件路径).父存档ID);
            Assert.Equal(2, Directory.EnumerateFiles(目录, $"*{新引擎存档协议.扩展名}").Count());
            var 目录项 = 新引擎存档目录.列出(目录);
            Assert.Equal(2, 目录项.Count);
            Assert.Equal(第二份.文件路径, 目录项[0].文件路径);
            Assert.All(目录项, 项 => Assert.True(项.可以读取));
            var 第二回读 = 新引擎存档读取器.尝试读取(第二份.文件路径, 模组);
            Assert.True(第二回读.成功);
            Assert.True(游戏状态比较器.比较(人造状态, 第二回读.状态!).完全一致);
            新引擎存档目录.删除(目录, 第二份.文件路径);
            Assert.Single(新引擎存档目录.列出(目录));
        }
        finally
        {
            安全删除测试目录(目录);
        }
    }

    [Fact]
    [Trait("类别", "真实模组")]
    public void 战场动作收尾进度和动作后触发参数可在剧情扫描中存档回读()
    {
        var 模组 = 打开真实模组包();
        if (模组 is null)
        {
            return;
        }

        var 状态 = 新游戏状态工厂.建立(模组, 固定本局ID, 固定时间);
        var 单位 = 建立迁移测试单位(60, 0, null) with
        {
            阵营 = 战场阵营.我军,
            坐标 = new 坐标(7, 14),
            原版阵营分类 = 0,
        };
        var (地图宽, 地图高) = 模组.取得战场地图尺寸(状态.战场.地图号);
        var 占用表 = 原版战场占用表规则.写入(
            原版战场占用表规则.建立空表(),
            地图宽,
            地图高,
            单位.坐标,
            单位.记录号,
            单位.原版活动类型);
        状态 = 状态 with
        {
            战场 = 状态.战场 with
            {
                进行中 = true,
                实例ID = Guid.Parse("22222222-2222-2222-2222-222222222260"),
                单位 = [单位],
                原版地图占用表 = 占用表,
                临时全局值 = [new 命名整数状态("天气类别", 0)],
                事件扫描中 = true,
                下一动作生命周期序号 = 1,
                动作收尾 = new 战场动作收尾状态(
                    战场动作收尾入口.玩家动作完成,
                    战场动作收尾阶段.首次S事件扫描,
                    单位.记录号,
                    new 战场动作后触发状态(
                        单位.记录号,
                        单位.静态人物号,
                        单位.阵营,
                        单位.坐标),
                    [],
                    -1,
                    null,
                    false,
                    false,
                    false)
                {
                    生命周期ID = 0,
                },
            },
        };

        var 回读 = 存档回归工具.写出销毁并读回(状态, 模组, "战场动作后触发参数");

        Assert.Equal(战场动作收尾入口.玩家动作完成, 回读.战场.动作收尾?.入口);
        Assert.Equal(战场动作收尾阶段.首次S事件扫描, 回读.战场.动作收尾?.阶段);
        Assert.Equal(单位.记录号, 回读.战场.动作收尾?.动作后触发?.记录号);
        Assert.Equal(单位.静态人物号, 回读.战场.动作收尾?.动作后触发?.静态人物号);
        Assert.Equal(单位.阵营, 回读.战场.动作收尾?.动作后触发?.阵营);
        Assert.Equal(单位.坐标, 回读.战场.动作收尾?.动作后触发?.坐标);
    }

    [Fact]
    [Trait("类别", "真实模组")]
    public void 快照树保留旧路线并能命名备注和删除整条子分支()
    {
        var 模组 = 打开真实模组包();
        if (模组 is null)
        {
            return;
        }

        var 目录 = 新测试目录();
        var 根ID = Guid.Parse("40000000-0000-0000-0000-000000000001");
        var 旧路线ID = Guid.Parse("40000000-0000-0000-0000-000000000002");
        var 新分支ID = Guid.Parse("40000000-0000-0000-0000-000000000003");
        var 新分支子ID = Guid.Parse("40000000-0000-0000-0000-000000000004");
        try
        {
            var 状态 = 新游戏状态工厂.建立(模组, 固定本局ID, 固定时间);
            新引擎存档写入器.保存(状态, 模组, 目录, null, "行动前：开始", "", 固定时间, 根ID);
            新引擎存档写入器.保存(状态, 模组, 目录, 根ID, "行动前：旧路线", "", 固定时间.AddSeconds(1), 旧路线ID);
            新引擎存档写入器.保存(状态, 模组, 目录, 根ID, "行动前：新分支", "", 固定时间.AddSeconds(2), 新分支ID);
            新引擎存档写入器.保存(状态, 模组, 目录, 新分支ID, "行动前：分支后续", "", 固定时间.AddSeconds(3), 新分支子ID);
            快照树目录.更新名称和备注(目录, 新分支ID, "改走另一边", "保留旧路线进行比较", 固定时间.AddSeconds(4));

            var 树 = 快照树目录.建立(目录, 新分支子ID);

            Assert.Equal(4, 树.节点.Count);
            Assert.Equal(1, 树.根节点数);
            Assert.Equal(1, 树.分支数);
            Assert.True(树.总字节数 > 0);
            Assert.Equal([0, 1, 1, 2], 树.节点.Select(项 => 项.深度));
            Assert.True(树.节点.Single(项 => 项.存档ID == 根ID).在当前路线);
            Assert.False(树.节点.Single(项 => 项.存档ID == 旧路线ID).在当前路线);
            Assert.Equal("改走另一边", 树.节点.Single(项 => 项.存档ID == 新分支ID).名称);
            Assert.Equal("保留旧路线进行比较", 树.节点.Single(项 => 项.存档ID == 新分支ID).备注);

            var 已删 = 快照树目录.删除分支(目录, 新分支ID);

            Assert.Equal(2, 已删.Count);
            var 删除后 = 快照树目录.建立(目录, 旧路线ID);
            Assert.Equal(2, 删除后.节点.Count);
            Assert.Contains(删除后.节点, 项 => 项.存档ID == 旧路线ID);
            Assert.DoesNotContain(删除后.节点, 项 => 项.存档ID == 新分支ID || 项.存档ID == 新分支子ID);
            Assert.Empty(快照树目录.读取索引(目录).项目);
        }
        finally
        {
            安全删除测试目录(目录);
        }
    }

    [Fact]
    [Trait("类别", "真实模组")]
    public void 真实自动路线生成的行动前快照能组成单根完整链()
    {
        var 目录 = Environment.GetEnvironmentVariable("E5_TEST_SNAPSHOT_DIR");
        if (string.IsNullOrWhiteSpace(目录) || !Directory.Exists(目录))
        {
            return;
        }

        var 树 = 快照树目录.建立(目录);

        Assert.True(树.节点.Count >= 10, $"真实路线只生成了{树.节点.Count}个快照。");
        Assert.Equal(1, 树.根节点数);
        Assert.Equal(0, 树.分支数);
        Assert.All(树.节点, 节点 =>
        {
            Assert.True(节点.存档.可以读取, 节点.存档.错误);
            Assert.StartsWith(快照树协议.自动快照原因前缀, 节点.存档.头!.保存原因, StringComparison.Ordinal);
        });
        Assert.Equal(Enumerable.Range(0, 树.节点.Count), 树.节点.Select(节点 => 节点.深度));
    }

    [Fact]
    [Trait("类别", "真实模组")]
    public void v14进行中战斗缺少阶段S信息时明确拒绝迁移()
    {
        var 模组 = 打开真实模组包();
        if (模组 is null)
        {
            return;
        }

        var 当前 = 新游戏状态工厂.建立(模组, 固定本局ID, 固定时间);
        var 旧状态 = 当前 with
        {
            身份与版本 = 当前.身份与版本 with { 存档格式次版本 = 14 },
            剧本解释器 = 当前.剧本解释器 with
            {
                类别 = 剧本类别.S战场,
                剧本文件 = "S_00.EEX",
                场景号 = 1,
            },
            战场 = 当前.战场 with
            {
                进行中 = true,
                实例ID = Guid.Parse("55555555-5555-5555-5555-555555555555"),
                回合 = 1,
                阶段 = "等待玩家选择",
                单位 = [建立迁移测试单位(0, 0, null)],
                原版回合阶段 = 0,
                战场回合阶段S = null,
                事件扫描中 = false,
                事件扫描下一段 = 1,
                动作收尾 = null,
            },
        };
        var 目录 = 新测试目录();
        try
        {
            Directory.CreateDirectory(目录);
            var 路径 = Path.Combine(目录, $"v14进行中{新引擎存档协议.扩展名}");
            File.WriteAllBytes(路径, 组成测试存档(旧状态));

            var 读取 = 新引擎存档读取器.尝试读取(路径, 模组);

            Assert.False(读取.成功);
            Assert.Contains("无法从阶段文字", 读取.错误?.说明 ?? "");
        }
        finally
        {
            安全删除测试目录(目录);
        }
    }

    [Fact]
    [Trait("类别", "真实模组")]
    public void v14战斗外旧JSON删除阶段S字段后仍能按旧摘要接管()
    {
        var 模组 = 打开真实模组包();
        if (模组 is null)
        {
            return;
        }

        var 当前 = 新游戏状态工厂.建立(模组, 固定本局ID, 固定时间);
        var 旧状态 = 当前 with
        {
            身份与版本 = 当前.身份与版本 with { 存档格式次版本 = 14 },
            战场 = 当前.战场 with
            {
                // 先在原始JSON中放入新字段，再按真实v14载荷删除，确保本测试
                // 不是用当前模型默认值伪造旧字节。
                原版回合阶段 = 2,
                战场回合阶段S = new 战场回合阶段S状态(战场回合阶段S阶段.待扫描),
            },
        };
        var 带新字段 = 模组包Json.序列化(旧状态);
        var 根 = JsonNode.Parse(带新字段)?.AsObject()
            ?? throw new InvalidDataException("无法解析v14测试状态JSON。");
        var 战场 = 根["战场"]?.AsObject()
            ?? throw new InvalidDataException("v14测试状态缺少战场节点。");
        Assert.True(战场.Remove("原版回合阶段"));
        Assert.True(战场.Remove("战场回合阶段S"));
        var 旧字节 = Encoding.UTF8.GetBytes(
            根.ToJsonString(旧JSON选项) + "\n");

        var 目录 = 新测试目录();
        try
        {
            Directory.CreateDirectory(目录);
            var 路径 = Path.Combine(目录, $"v14战斗外删字段{新引擎存档协议.扩展名}");
            File.WriteAllBytes(路径, 组成测试存档(旧状态, 旧字节));

            var 读取 = 新引擎存档读取器.尝试读取(路径, 模组);

            Assert.True(读取.成功, 读取.错误?.说明);
            Assert.Equal(新游戏状态工厂.存档格式次版本, 读取.状态!.身份与版本.存档格式次版本);
            Assert.Equal((byte)0, 读取.状态.战场.原版回合阶段);
            Assert.Null(读取.状态.战场.战场回合阶段S);
        }
        finally
        {
            安全删除测试目录(目录);
        }
    }

    [Fact]
    [Trait("类别", "真实模组")]
    public void v15战斗外缺少敌方自动区参数会迁移为空调度()
    {
        var 模组 = 打开真实模组包();
        if (模组 is null)
        {
            return;
        }

        // v15的真实状态没有新增描述符；当前JsonIgnore(WhenWritingNull)
        // 会让这个载荷保留旧字节形状，读取器再按明确空边界补回null。
        var 当前 = 新游戏状态工厂.建立(模组, 固定本局ID, 固定时间);
        var 旧状态 = 当前 with
        {
            身份与版本 = 当前.身份与版本 with { 存档格式次版本 = 15 },
        };
        var 旧字节 = 模组包Json.序列化(旧状态);
        Assert.DoesNotContain("原版自动记录区参数", Encoding.UTF8.GetString(旧字节));

        var 目录 = 新测试目录();
        try
        {
            Directory.CreateDirectory(目录);
            var 路径 = Path.Combine(目录, $"v15空调度{新引擎存档协议.扩展名}");
            File.WriteAllBytes(路径, 组成测试存档(旧状态, 旧字节));

            var 读取 = 新引擎存档读取器.尝试读取(路径, 模组);

            Assert.True(读取.成功, 读取.错误?.说明);
            Assert.Equal(新游戏状态工厂.存档格式次版本, 读取.状态!.身份与版本.存档格式次版本);
            Assert.False(读取.状态.战场.敌方行动调度.已生成);
            Assert.Null(读取.状态.战场.敌方行动调度.原版自动记录区参数);
        }
        finally
        {
            安全删除测试目录(目录);
        }
    }

    [Fact]
    [Trait("类别", "真实模组")]
    public void v15已生成普通敌方调度因缺少总循环继续点而拒绝迁移()
    {
        var 模组 = 打开真实模组包();
        if (模组 is null)
        {
            return;
        }

        var 当前 = 新游戏状态工厂.建立(模组, 固定本局ID, 固定时间);
        var 单位 = 建立迁移测试单位(35, 0, null) with
        {
            阵营 = 战场阵营.敌军,
            坐标 = new 坐标(1, 1),
            可以行动 = true,
            原版活动类型 = 2,
            原版阵营分类 = 2,
            原版行动序号 = 0,
        };
        var (地图宽, 地图高) = 模组.取得战场地图尺寸(0);
        var 占用表 = 原版战场占用表规则.写入(
            原版战场占用表规则.建立空表(),
            地图宽,
            地图高,
            单位.坐标,
            单位.记录号,
            单位.原版活动类型);
        var 旧状态 = 当前 with
        {
            身份与版本 = 当前.身份与版本 with { 存档格式次版本 = 15 },
            战场 = 当前.战场 with
            {
                进行中 = true,
                实例ID = Guid.Parse("66666666-6666-6666-6666-666666666666"),
                地图号 = 0,
                S剧本文件 = "S_00.EEX",
                回合 = 1,
                当前阵营 = 战场阵营.敌军,
                阶段 = "等待敌方逐人行动",
                单位 = [单位],
                原版地图占用表 = 占用表,
                原版回合阶段 = 1,
                战场回合阶段S = null,
                事件扫描中 = false,
                事件扫描下一段 = 1,
                动作收尾 = null,
                敌方行动调度 = new 敌方行动调度状态(true, 7, false, 1),
                临时全局值 = [new 命名整数状态("天气类别", 0)],
            },
        };
        var 旧字节 = 模组包Json.序列化(旧状态);
        Assert.DoesNotContain("原版自动记录区参数", Encoding.UTF8.GetString(旧字节));

        var 目录 = 新测试目录();
        try
        {
            Directory.CreateDirectory(目录);
            var 路径 = Path.Combine(目录, $"v15敌方调度{新引擎存档协议.扩展名}");
            File.WriteAllBytes(路径, 组成测试存档(旧状态, 旧字节));

            var 读取 = 新引擎存档读取器.尝试读取(路径, 模组);

            Assert.False(读取.成功);
            Assert.Contains(
                "1.16进行中战斗没有phase1/phase2总循环继续点",
                读取.错误?.说明);
        }
        finally
        {
            安全删除测试目录(目录);
        }
    }

    [Fact]
    [Trait("类别", "真实模组")]
    public void v15自动区内离场陈旧序号也因缺少总循环继续点而拒绝()
    {
        var 模组 = 打开真实模组包();
        if (模组 is null)
        {
            return;
        }

        var 当前 = 新游戏状态工厂.建立(模组, 固定本局ID, 固定时间);
        var 离场单位 = 建立迁移测试单位(35, 0, null) with
        {
            阵营 = 战场阵营.敌军,
            在场 = false,
            HP = 0,
            原版活动类型 = 3,
            原版阵营分类 = 2,
            原版行动序号 = 0,
        };
        var 旧状态 = 当前 with
        {
            身份与版本 = 当前.身份与版本 with { 存档格式次版本 = 15 },
            战场 = 当前.战场 with
            {
                进行中 = true,
                实例ID = Guid.Parse("77777777-7777-7777-7777-777777777777"),
                地图号 = 0,
                S剧本文件 = "S_00.EEX",
                回合 = 1,
                当前阵营 = 战场阵营.敌军,
                阶段 = "等待敌方逐人行动",
                单位 = [离场单位],
                原版地图占用表 = 原版战场占用表规则.建立空表(),
                原版回合阶段 = 1,
                战场回合阶段S = null,
                事件扫描中 = false,
                事件扫描下一段 = 1,
                动作收尾 = null,
                敌方行动调度 = new 敌方行动调度状态(true, 7, false, 1),
                临时全局值 = [new 命名整数状态("天气类别", 0)],
            },
        };
        var 旧字节 = 模组包Json.序列化(旧状态);
        Assert.DoesNotContain("原版自动记录区参数", Encoding.UTF8.GetString(旧字节));

        var 目录 = 新测试目录();
        try
        {
            Directory.CreateDirectory(目录);
            var 路径 = Path.Combine(目录, $"v15离场陈旧序号{新引擎存档协议.扩展名}");
            File.WriteAllBytes(路径, 组成测试存档(旧状态, 旧字节));

            var 读取 = 新引擎存档读取器.尝试读取(路径, 模组);

            Assert.False(读取.成功);
            Assert.Contains(
                "1.16进行中战斗没有phase1/phase2总循环继续点",
                读取.错误?.说明);
        }
        finally
        {
            安全删除测试目录(目录);
        }
    }

    [Fact]
    [Trait("类别", "真实模组")]
    public void v16活动战以天气为六段序号权威并把僵尸位置规范为零()
    {
        var 模组 = 打开真实模组包()!;
        var 基础状态 = 建立v16天气迁移状态(模组);
        var 旧状态 = 基础状态 with
        {
            战场 = 基础状态.战场 with
            {
                天气 = 5,
                天气序列位置 = 2,
                临时全局值 = [new 命名整数状态("天气类别", 3)],
            },
        };
        var 目录 = 新测试目录();
        try
        {
            Directory.CreateDirectory(目录);
            var 路径 = Path.Combine(目录, $"v16天气权威{新引擎存档协议.扩展名}");
            File.WriteAllBytes(路径, 组成测试存档(旧状态));

            var 读取 = 新引擎存档读取器.尝试读取(路径, 模组);

            Assert.True(读取.成功, 读取.错误?.说明);
            Assert.Equal(5, 读取.状态!.战场.天气);
            Assert.Equal(0, 读取.状态.战场.天气序列位置);
            Assert.Equal(
                3,
                读取.状态.战场.临时全局值.Single(项 => 项.名称 == "天气类别").值);
        }
        finally
        {
            安全删除测试目录(目录);
        }
    }

    [Fact]
    [Trait("类别", "真实模组")]
    public void 新游戏使用v19且野球拳生产槽默认为空()
    {
        var 模组 = 打开真实模组包()!;
        var 状态 = 新游戏状态工厂.建立(模组, 固定本局ID, 固定时间);

        Assert.Equal(19, 状态.身份与版本.存档格式次版本);
        Assert.Null(状态.战场.野球拳续执行状态);
    }

    [Theory]
    [Trait("类别", "真实模组")]
    [InlineData(野球拳续执行点.选择目标)]
    [InlineData(野球拳续执行点.单场交锋)]
    [InlineData(野球拳续执行点.目标后四零六五D九)]
    [InlineData(野球拳续执行点.施术者后四零六五D九)]
    public void v19野球拳四续点字段按原版宽度存档往返(野球拳续执行点 续点)
    {
        var 模组 = 打开真实模组包()!;
        var 状态 = 建立野球拳测试战场(模组);
        状态 = 状态 with
        {
            随机数 = 状态.随机数 with { 随机消耗序号 = 13 },
        };
        var 生产状态 = new 野球拳续执行状态(
            72,
            60,
            4,
            1U,
            2,
            续点 == 野球拳续执行点.选择目标 ? null : (byte)90,
            byte.MaxValue,
            续点,
            状态.随机数.随机消耗序号,
            false);
        状态 = 状态 with
        {
            战场 = 状态.战场 with
            {
                当前目标记录号 = 续点 is 野球拳续执行点.选择目标
                    or 野球拳续执行点.施术者后四零六五D九
                        ? null
                        : 90,
                野球拳续执行状态 = 生产状态,
            },
        };

        游戏状态核对器.核对(状态, 模组);
        游戏状态核对器.核对可保存边界(状态);
        var 回读 = 存档回归工具.写出销毁并读回(状态, 模组, $"野球拳-{续点}");
        var 回读生产状态 = Assert.IsType<野球拳续执行状态>(回读.战场.野球拳续执行状态);

        var 类型 = typeof(野球拳续执行状态);
        Assert.Equal(typeof(byte), 类型.GetProperty(nameof(生产状态.内部招式号))!.PropertyType);
        Assert.Equal(typeof(byte), 类型.GetProperty(nameof(生产状态.施术者记录号))!.PropertyType);
        Assert.Equal(typeof(byte), 类型.GetProperty(nameof(生产状态.次数上限))!.PropertyType);
        Assert.Equal(typeof(uint), 类型.GetProperty(nameof(生产状态.循环游标))!.PropertyType);
        Assert.Equal(typeof(byte), 类型.GetProperty(nameof(生产状态.成功交锋数))!.PropertyType);
        Assert.Equal(typeof(byte?), 类型.GetProperty(nameof(生产状态.当前目标记录号))!.PropertyType);
        Assert.Equal(typeof(byte), 类型.GetProperty(nameof(生产状态.选择前全局当前记录号))!.PropertyType);
        Assert.Equal(typeof(long), 类型.GetProperty(nameof(生产状态.交锋后随机检查点序号))!.PropertyType);
        Assert.Equal(typeof(byte), Enum.GetUnderlyingType(typeof(野球拳续执行点)));
        Assert.Equal(续点, 回读生产状态.续点);
        Assert.False(回读生产状态.外层总体结果已提交);
        Assert.Equal(
            模组包Json.序列化(状态.随机数),
            模组包Json.序列化(回读.随机数));

        var 状态节点 = JsonNode.Parse(模组包Json.序列化(状态))!.AsObject();
        var 生产节点 = 状态节点["战场"]!["野球拳续执行状态"]!.AsObject();
        Assert.Equal(10, 生产节点.Count);
        Assert.DoesNotContain("全局随机状态", 生产节点.Select(项 => 项.Key));
        Assert.DoesNotContain("当前回合概率表", 生产节点.Select(项 => 项.Key));
        Assert.DoesNotContain("我方表位置", 生产节点.Select(项 => 项.Key));
        Assert.DoesNotContain("敌方表位置", 生产节点.Select(项 => 项.Key));
    }

    [Theory]
    [Trait("类别", "真实模组")]
    [Trait("门禁", "D19-03单场生产者身份坏档")]
    [InlineData("无生产者")]
    [InlineData("双生产者")]
    [InlineData("玩家编号错")]
    [InlineData("自动施术者错")]
    [InlineData("自动阶段错")]
    public void v19野球拳单场交锋必须有且仅有一个字段一致的正式生产者(string 畸形)
    {
        var 模组 = 打开真实模组包()!;
        var 玩家合法 = 建立合法玩家野球拳单场状态(模组);
        var 自动合法 = 建立合法自动野球拳单场状态(模组);
        var 非法 = 畸形 switch
        {
            "无生产者" => 玩家合法 with
            {
                战场 = 玩家合法.战场 with
                {
                    当前选择记录号 = null,
                    玩家待执行动作 = null,
                    玩家待执行编号 = null,
                },
            },
            "双生产者" => 自动合法 with
            {
                战场 = 自动合法.战场 with
                {
                    当前选择记录号 = 自动合法.战场.野球拳续执行状态!.施术者记录号,
                    玩家待执行动作 = 玩家战斗动作类型.招式.ToString(),
                    玩家待执行编号 = 72,
                },
            },
            "玩家编号错" => 玩家合法 with
            {
                战场 = 玩家合法.战场 with { 玩家待执行编号 = 71 },
            },
            "自动施术者错" => 自动合法 with
            {
                战场 = 自动合法.战场 with
                {
                    野球拳续执行状态 = 自动合法.战场.野球拳续执行状态! with
                    {
                        施术者记录号 = 60,
                    },
                },
            },
            "自动阶段错" => 自动合法 with
            {
                战场 = 自动合法.战场 with { 阶段 = "等待玩家选择" },
            },
            _ => throw new ArgumentOutOfRangeException(nameof(畸形), 畸形, null),
        };

        Assert.Throws<游戏状态核对异常>(() => 游戏状态核对器.核对(非法, 模组));
        var 读取 = 读取迁移测试存档(非法, 模组, $"v19野球拳生产者-{畸形}");
        Assert.False(读取.成功);
        Assert.Contains("野球拳续执行状态", 读取.错误?.说明);
    }

    [Fact]
    [Trait("类别", "真实模组")]
    public void v18普通状态迁移到v19补空生产槽且不改RNG()
    {
        var 模组 = 打开真实模组包()!;
        var 当前 = 新游戏状态工厂.建立(模组, 固定本局ID, 固定时间);
        var 旧状态 = 当前 with
        {
            身份与版本 = 当前.身份与版本 with { 存档格式次版本 = 18 },
            随机数 = 当前.随机数 with
            {
                全局随机状态 = 0x12345678,
                随机消耗序号 = 27,
                我方表位置 = 3,
                敌方表位置 = 4,
            },
        };
        var 旧随机 = 模组包Json.序列化(旧状态.随机数);
        var 旧JSON = JsonNode.Parse(模组包Json.序列化(旧状态))!.AsObject();
        Assert.Null(旧状态.战场.野球拳续执行状态);
        Assert.False(旧JSON["战场"]!.AsObject().ContainsKey("野球拳续执行状态"));

        var 读取 = 读取迁移测试存档(旧状态, 模组, "v18普通状态补空野球拳槽");

        Assert.True(读取.成功, 读取.错误?.说明);
        Assert.Equal(19, 读取.状态!.身份与版本.存档格式次版本);
        Assert.Null(读取.状态.战场.野球拳续执行状态);
        Assert.Equal(旧随机, 模组包Json.序列化(读取.状态.随机数));
    }

    [Fact]
    [Trait("类别", "真实模组")]
    public void v18合法Barrier迁移到v19只补空生产槽并原样保留屏障动作尾和RNG()
    {
        var 模组 = 打开真实模组包()!;
        var 旧状态 = 建立v18合法离场屏障状态(模组);
        var 原屏障 = 模组包Json.序列化(旧状态.战场.离场表现屏障);
        var 原动作尾 = 模组包Json.序列化(旧状态.战场.动作收尾);
        var 原随机 = 模组包Json.序列化(旧状态.随机数);

        var 读取 = 读取迁移测试存档(旧状态, 模组, "v18合法Barrier补空野球拳槽");

        Assert.True(读取.成功, 读取.错误?.说明);
        Assert.Equal(19, 读取.状态!.身份与版本.存档格式次版本);
        Assert.Null(读取.状态.战场.野球拳续执行状态);
        Assert.Equal(原屏障, 模组包Json.序列化(读取.状态.战场.离场表现屏障));
        Assert.Equal(原动作尾, 模组包Json.序列化(读取.状态.战场.动作收尾));
        Assert.Equal(原随机, 模组包Json.序列化(读取.状态.随机数));
    }

    [Fact]
    [Trait("类别", "真实模组")]
    public void v18特殊4065D9动作尾因没有野球拳生产状态明确拒绝迁移()
    {
        var 模组 = 打开真实模组包()!;
        var 旧状态 = 建立v18特殊动作尾状态(模组);

        var 读取 = 读取迁移测试存档(旧状态, 模组, "v18特殊4065D9动作尾");

        Assert.False(读取.成功);
        Assert.Contains("野球拳生产状态", 读取.错误?.说明);
    }

    [Fact]
    [Trait("类别", "真实模组")]
    public void v18夹带v19野球拳字段因版本错配明确拒绝迁移()
    {
        var 模组 = 打开真实模组包()!;
        var 当前 = 建立野球拳测试战场(模组);
        var 旧状态 = 当前 with
        {
            身份与版本 = 当前.身份与版本 with { 存档格式次版本 = 18 },
            战场 = 当前.战场 with
            {
                野球拳续执行状态 = new 野球拳续执行状态(
                    72,
                    60,
                    2,
                    0,
                    0,
                    null,
                    byte.MaxValue,
                    野球拳续执行点.选择目标,
                    当前.随机数.随机消耗序号,
                    false),
            },
        };

        var 读取 = 读取迁移测试存档(旧状态, 模组, "v18夹带v19野球拳字段");

        Assert.False(读取.成功);
        Assert.Contains("版本与字段不匹配", 读取.错误?.说明);
    }

    [Theory]
    [Trait("类别", "真实模组")]
    [InlineData(71, 60, 2, 0U, 0, -1, 野球拳续执行点.选择目标, 0L, "内部招式号")]
    [InlineData(72, 115, 2, 0U, 0, -1, 野球拳续执行点.选择目标, 0L, "施术者记录号")]
    [InlineData(72, 60, 1, 0U, 0, -1, 野球拳续执行点.选择目标, 0L, "次数上限")]
    [InlineData(72, 60, 2, 3U, 0, -1, 野球拳续执行点.选择目标, 0L, "循环游标")]
    [InlineData(72, 60, 2, 0U, 3, -1, 野球拳续执行点.选择目标, 0L, "成功交锋数")]
    [InlineData(72, 60, 2, 0U, 0, 90, 野球拳续执行点.选择目标, 0L, "当前目标记录号")]
    [InlineData(72, 60, 2, 0U, 0, -1, (野球拳续执行点)255, 0L, "续点")]
    [InlineData(72, 60, 2, 0U, 0, -1, 野球拳续执行点.选择目标, 1L, "交锋后随机检查点序号")]
    public void v19野球拳坏字段在保存前按精确路径拒绝(
        byte 内部招式号,
        byte 施术者记录号,
        byte 次数上限,
        uint 循环游标,
        byte 成功交锋数,
        int 当前目标记录号,
        野球拳续执行点 续点,
        long 随机检查点,
        string 字段)
    {
        var 模组 = 打开真实模组包()!;
        var 状态 = 建立野球拳测试战场(模组);
        状态 = 状态 with
        {
            战场 = 状态.战场 with
            {
                野球拳续执行状态 = new 野球拳续执行状态(
                    内部招式号,
                    施术者记录号,
                    次数上限,
                    循环游标,
                    成功交锋数,
                    当前目标记录号 < 0 ? null : checked((byte)当前目标记录号),
                    byte.MaxValue,
                    续点,
                    随机检查点,
                    false),
            },
        };

        var 异常 = Assert.Throws<游戏状态核对异常>(() => 游戏状态核对器.核对(状态, 模组));
        Assert.EndsWith(字段, 异常.字段路径, StringComparison.Ordinal);
    }

    [Theory]
    [Trait("类别", "真实模组")]
    [InlineData(false)]
    [InlineData(true)]
    public void v19野球拳达到次数上限的完成边界在总体结果提交前后都合法(bool 已提交)
    {
        var 模组 = 打开真实模组包()!;
        var 状态 = 建立野球拳测试战场(模组);
        状态 = 状态 with
        {
            战场 = 状态.战场 with
            {
                野球拳续执行状态 = new 野球拳续执行状态(
                    72,
                    60,
                    4,
                    4,
                    4,
                    90,
                    byte.MaxValue,
                    野球拳续执行点.单场交锋,
                    状态.随机数.随机消耗序号,
                    已提交),
            },
        };

        游戏状态核对器.核对(状态, 模组);
        游戏状态核对器.核对可保存边界(状态);
    }

    [Fact]
    [Trait("类别", "真实模组")]
    public void v19野球拳施术者提前停止的完成边界允许已提交但游标未到上限()
    {
        var 模组 = 打开真实模组包()!;
        var 状态 = 建立野球拳测试战场(模组);
        状态 = 状态 with
        {
            战场 = 状态.战场 with
            {
                当前目标记录号 = null,
                野球拳续执行状态 = new 野球拳续执行状态(
                    72,
                    60,
                    4,
                    1,
                    2,
                    null,
                    byte.MaxValue,
                    野球拳续执行点.选择目标,
                    状态.随机数.随机消耗序号,
                    true),
            },
        };

        游戏状态核对器.核对(状态, 模组);
        游戏状态核对器.核对可保存边界(状态);
    }

    [Theory]
    [InlineData("缺天气")]
    [InlineData("天气负一")]
    [InlineData("天气六")]
    [InlineData("类别缺失")]
    [InlineData("类别重复")]
    [InlineData("类别负一")]
    [InlineData("类别五")]
    [Trait("类别", "真实模组")]
    public void v16活动战天气或类别缺失重复越界都拒绝迁移(string 情形)
    {
        var 模组 = 打开真实模组包()!;
        var 旧状态 = 建立v16天气迁移状态(模组);
        旧状态 = 情形 switch
        {
            "天气负一" => 旧状态 with { 战场 = 旧状态.战场 with { 天气 = -1 } },
            "天气六" => 旧状态 with { 战场 = 旧状态.战场 with { 天气 = 6 } },
            "类别缺失" => 旧状态 with
            {
                战场 = 旧状态.战场 with { 临时全局值 = [] },
            },
            "类别重复" => 旧状态 with
            {
                战场 = 旧状态.战场 with
                {
                    临时全局值 =
                    [
                        new 命名整数状态("天气类别", 0),
                        new 命名整数状态("天气类别", 1),
                    ],
                },
            },
            "类别负一" => 旧状态 with
            {
                战场 = 旧状态.战场 with
                {
                    临时全局值 = [new 命名整数状态("天气类别", -1)],
                },
            },
            "类别五" => 旧状态 with
            {
                战场 = 旧状态.战场 with
                {
                    临时全局值 = [new 命名整数状态("天气类别", 5)],
                },
            },
            _ => 旧状态,
        };
        var 状态字节 = 模组包Json.序列化(旧状态);
        if (情形 == "缺天气")
        {
            var 根 = JsonNode.Parse(状态字节)!.AsObject();
            Assert.True(根["战场"]!.AsObject().Remove("天气"));
            状态字节 = Encoding.UTF8.GetBytes(根.ToJsonString(旧JSON选项));
        }

        var 目录 = 新测试目录();
        try
        {
            Directory.CreateDirectory(目录);
            var 路径 = Path.Combine(目录, $"v16天气坏档-{情形}{新引擎存档协议.扩展名}");
            File.WriteAllBytes(路径, 组成测试存档(旧状态, 状态字节));

            var 读取 = 新引擎存档读取器.尝试读取(路径, 模组);

            Assert.False(读取.成功);
        }
        finally
        {
            安全删除测试目录(目录);
        }
    }

    [Fact]
    [Trait("类别", "真实模组")]
    public void v16非战斗天气类别和僵尸残留会清理为规范零值()
    {
        var 模组 = 打开真实模组包()!;
        var 当前 = 新游戏状态工厂.建立(模组, 固定本局ID, 固定时间);
        var 旧状态 = 当前 with
        {
            身份与版本 = 当前.身份与版本 with { 存档格式次版本 = 16 },
            战场 = 当前.战场 with
            {
                天气 = 5,
                天气序列位置 = 2,
                临时全局值 = [new 命名整数状态("天气类别", 3)],
            },
        };
        var 目录 = 新测试目录();
        try
        {
            Directory.CreateDirectory(目录);
            var 路径 = Path.Combine(目录, $"v16非战斗天气{新引擎存档协议.扩展名}");
            File.WriteAllBytes(路径, 组成测试存档(旧状态));

            var 读取 = 新引擎存档读取器.尝试读取(路径, 模组);

            Assert.True(读取.成功, 读取.错误?.说明);
            Assert.Equal(0, 读取.状态!.战场.天气);
            Assert.Equal(0, 读取.状态.战场.天气序列位置);
            Assert.DoesNotContain(读取.状态.战场.临时全局值, 项 => 项.名称 == "天气类别");
        }
        finally
        {
            安全删除测试目录(目录);
        }
    }

    [Theory]
    [InlineData(5, 0, true)]
    [InlineData(0, 0, true)]
    [InlineData(0, 2, false)]
    [Trait("类别", "真实模组")]
    public void 当前v19非战斗天气类别或僵尸残留都拒绝保存前核对(
        int 天气,
        int 僵尸位置,
        bool 带天气类别)
    {
        var 模组 = 打开真实模组包()!;
        var 状态 = 新游戏状态工厂.建立(模组, 固定本局ID, 固定时间);
        Assert.Equal(19, 状态.身份与版本.存档格式次版本);
        状态 = 状态 with
        {
            战场 = 状态.战场 with
            {
                天气 = 天气,
                天气序列位置 = 僵尸位置,
                临时全局值 = 带天气类别
                    ? [new 命名整数状态("天气类别", 3)]
                    : [],
            },
        };

        Assert.Throws<游戏状态核对异常>(() => 游戏状态核对器.核对(状态, 模组));
    }

    [Theory]
    [Trait("类别", "真实模组")]
    [InlineData(战场动作收尾阶段.首次S事件扫描)]
    [InlineData(战场动作收尾阶段.确认零HP)]
    [InlineData(战场动作收尾阶段.主行动者二次行动)]
    [InlineData(战场动作收尾阶段.协同参加者二次行动)]
    [InlineData(战场动作收尾阶段.第二次S事件扫描)]
    [InlineData(战场动作收尾阶段.消费敌方重排)]
    public void v17普通动作尾非阻断阶段迁移为遗留ID零且下一序号一(战场动作收尾阶段 阶段)
    {
        var 模组 = 打开真实模组包();
        if (模组 is null)
        {
            return;
        }

        var 旧状态 = 建立v17动作收尾迁移状态(
            模组,
            战场动作收尾入口.玩家动作完成,
            阶段);
        var 读取 = 读取迁移测试存档(旧状态, 模组, $"v17普通动作尾-{阶段}");

        Assert.True(读取.成功, 读取.错误?.说明);
        Assert.Equal(19, 读取.状态!.身份与版本.存档格式次版本);
        Assert.Equal(0, 读取.状态.战场.动作收尾!.生命周期ID);
        Assert.Equal(1, 读取.状态.战场.下一动作生命周期序号);
        Assert.Null(读取.状态.战场.离场表现屏障);
    }

    [Theory]
    [Trait("类别", "真实模组")]
    [InlineData(false)]
    [InlineData(true)]
    public void v17战斗外和无动作尾活动战迁移后从生命周期序号零开始(bool 活动战)
    {
        var 模组 = 打开真实模组包();
        if (模组 is null)
        {
            return;
        }

        var 当前 = 新游戏状态工厂.建立(模组, 固定本局ID, 固定时间);
        var 活动战旧态 = 建立v17动作收尾迁移状态(
            模组,
            战场动作收尾入口.玩家动作完成,
            战场动作收尾阶段.首次S事件扫描);
        var 旧状态 = 活动战
            ? 活动战旧态 with
            {
                战场 = 活动战旧态.战场 with { 动作收尾 = null },
            }
            : 当前 with
            {
                身份与版本 = 当前.身份与版本 with { 存档格式次版本 = 17 },
            };
        var 读取 = 读取迁移测试存档(旧状态, 模组, $"v17无动作尾-{活动战}");

        Assert.True(读取.成功, 读取.错误?.说明);
        Assert.Equal(19, 读取.状态!.身份与版本.存档格式次版本);
        Assert.Null(读取.状态.战场.动作收尾);
        Assert.Equal(0, 读取.状态.战场.下一动作生命周期序号);
        Assert.Null(读取.状态.战场.离场表现屏障);
    }

    [Fact]
    [Trait("类别", "真实模组")]
    public void v17等待离场表现旧态因缺不可变事件切片明确拒绝迁移()
    {
        var 模组 = 打开真实模组包();
        if (模组 is null)
        {
            return;
        }

        var 旧状态 = 建立v17动作收尾迁移状态(
            模组,
            战场动作收尾入口.玩家动作完成,
            战场动作收尾阶段.等待离场表现);
        var 读取 = 读取迁移测试存档(旧状态, 模组, "v17等待离场表现");

        Assert.False(读取.成功);
        Assert.Contains("不可变事件切片", 读取.错误?.说明);
    }

    [Fact]
    [Trait("类别", "真实模组")]
    public void v17特殊4065D9旧态因缺生产续点明确拒绝迁移()
    {
        var 模组 = 打开真实模组包();
        if (模组 is null)
        {
            return;
        }

        var 旧状态 = 建立v17动作收尾迁移状态(
            模组,
            战场动作收尾入口.特殊包装四零六五D九,
            战场动作收尾阶段.首次S事件扫描);
        var 读取 = 读取迁移测试存档(旧状态, 模组, "v17特殊4065D9");

        Assert.False(读取.成功);
        Assert.Contains("生产续点", 读取.错误?.说明);
    }

    [Fact]
    [Trait("类别", "真实模组")]
    public void v17胜负奖励旧态因缺五生产者游标明确拒绝迁移()
    {
        var 模组 = 打开真实模组包();
        if (模组 is null)
        {
            return;
        }

        var 旧状态 = 建立v17动作收尾迁移状态(
            模组,
            战场动作收尾入口.玩家动作完成,
            战场动作收尾阶段.胜负与奖励);
        var 读取 = 读取迁移测试存档(旧状态, 模组, "v17胜负奖励");

        Assert.False(读取.成功);
        Assert.Contains("五类终局生产者游标", 读取.错误?.说明);
    }

    [Fact]
    [Trait("类别", "真实模组")]
    public void 当前v19非战斗规范天气零值且没有类别可以保存()
    {
        var 模组 = 打开真实模组包()!;
        var 基础 = 新游戏状态工厂.建立(模组, 固定本局ID, 固定时间);
        var 状态 = 基础 with
        {
            战场 = 基础.战场 with
            {
                天气 = 0,
                天气序列位置 = 0,
                临时全局值 = [],
            },
        };

        游戏状态核对器.核对(状态, 模组);
        游戏状态核对器.核对可保存边界(状态);
    }

    [Fact]
    [Trait("类别", "真实模组")]
    public void 当前v19非战斗负生命周期序号也必须在进入下一战前拒绝()
    {
        var 模组 = 打开真实模组包()!;
        var 基础 = 新游戏状态工厂.建立(模组, 固定本局ID, 固定时间);
        var 坏状态 = 基础 with
        {
            战场 = 基础.战场 with { 下一动作生命周期序号 = -1 },
        };

        var 异常 = Assert.Throws<游戏状态核对异常>(
            () => 游戏状态核对器.核对(坏状态, 模组));
        Assert.Equal("战场.下一动作生命周期序号", 异常.字段路径);
    }

    [Theory]
    [Trait("类别", "真实模组")]
    [InlineData(false)]
    [InlineData(true)]
    public void 当前v19战斗外和战中无动作尾都拒绝耗尽的生命周期序号(bool 活动战)
    {
        var 模组 = 打开真实模组包()!;
        var 当前 = 新游戏状态工厂.建立(模组, 固定本局ID, 固定时间);
        var 活动战基础 = 建立v17动作收尾迁移状态(
            模组,
            战场动作收尾入口.玩家动作完成,
            战场动作收尾阶段.首次S事件扫描);
        var 状态 = 活动战
            ? 活动战基础 with
            {
                身份与版本 = 当前.身份与版本,
                战场 = 活动战基础.战场 with
                {
                    动作收尾 = null,
                    下一动作生命周期序号 = long.MaxValue,
                },
            }
            : 当前 with
            {
                战场 = 当前.战场 with { 下一动作生命周期序号 = long.MaxValue },
            };

        var 异常 = Assert.Throws<游戏状态核对异常>(
            () => 游戏状态核对器.核对(状态, 模组));
        Assert.Equal("战场.下一动作生命周期序号", 异常.字段路径);
    }

    [Fact]
    [Trait("类别", "真实模组")]
    public void 旧版256项存档会把长期布尔变量迁回2048项正式表()
    {
        var 模组 = 打开真实模组包();
        if (模组 is null)
        {
            return;
        }

        var 当前 = 新游戏状态工厂.建立(模组, 固定本局ID, 固定时间);
        var 旧布尔变量 = new bool[256];
        旧布尔变量[12] = true;
        var 旧状态 = 当前 with
        {
            身份与版本 = 当前.身份与版本 with { 存档格式次版本 = 2 },
            全局剧情 = 当前.全局剧情 with
            {
                布尔变量 = 旧布尔变量,
                全局兼容状态 =
                [
                    .. 当前.全局剧情.全局兼容状态,
                    new 命名整数状态("布尔变量:301", 1),
                    new 命名整数状态("布尔变量:451", 1),
                ],
            },
        };
        var 目录 = 新测试目录();
        try
        {
            Directory.CreateDirectory(目录);
            var 路径 = Path.Combine(目录, $"旧版{新引擎存档协议.扩展名}");
            File.WriteAllBytes(路径, 组成测试存档(旧状态));

            var 读取 = 新引擎存档读取器.尝试读取(路径, 模组);

            Assert.True(读取.成功, 读取.错误?.说明);
            Assert.Equal(2, 读取.头!.格式次版本);
            Assert.Equal(新游戏状态工厂.存档格式次版本, 读取.状态!.身份与版本.存档格式次版本);
            Assert.Equal(2048, 读取.状态.全局剧情.布尔变量.Length);
            Assert.True(读取.状态.全局剧情.布尔变量[12]);
            Assert.True(读取.状态.全局剧情.布尔变量[301]);
            Assert.True(读取.状态.全局剧情.布尔变量[451]);
            Assert.DoesNotContain(
                读取.状态.全局剧情.全局兼容状态,
                项 => 项.名称.StartsWith("布尔变量:", StringComparison.Ordinal));
            游戏状态核对器.核对(读取.状态, 模组);
        }
        finally
        {
            安全删除测试目录(目录);
        }
    }

    [Fact]
    [Trait("类别", "真实模组")]
    public void 旧战中存档缺少独立占用表时明确拒绝而不从单位坐标猜测()
    {
        var 模组 = 打开真实模组包();
        if (模组 is null)
        {
            return;
        }

        var 当前 = 新游戏状态工厂.建立(模组, 固定本局ID, 固定时间);
        var 目标 = 建立迁移测试单位(41, 900, null) with { 坐标 = new 坐标(2, 1) };
        var 行动者 = 建立迁移测试单位(77, 901, 900);
        var 旧状态 = 当前 with
        {
            身份与版本 = 当前.身份与版本 with { 存档格式次版本 = 4 },
            战场 = 当前.战场 with
            {
                进行中 = true,
                实例ID = Guid.Parse("33333333-3333-3333-3333-333333333333"),
                单位 = [行动者, 目标],
            },
        };
        var 目录 = 新测试目录();
        try
        {
            Directory.CreateDirectory(目录);
            var 路径 = Path.Combine(目录, $"旧AI目标{新引擎存档协议.扩展名}");
            File.WriteAllBytes(路径, 组成测试存档(旧状态));

            var 读取 = 新引擎存档读取器.尝试读取(路径, 模组);

            Assert.False(读取.成功);
            Assert.Contains("1600字节地图占用表", 读取.错误!.说明);
            Assert.Contains("无法", 读取.错误.说明);
        }
        finally
        {
            安全删除测试目录(目录);
        }
    }

    [Fact]
    [Trait("类别", "真实模组")]
    public void 一点五存档会明确补齐人物五维功勋()
    {
        var 模组 = 打开真实模组包();
        if (模组 is null)
        {
            return;
        }

        var 当前 = 新游戏状态工厂.建立(模组, 固定本局ID, 固定时间);
        var 旧状态 = 当前 with
        {
            身份与版本 = 当前.身份与版本 with { 存档格式次版本 = 5 },
            队伍与人物 = 当前.队伍与人物 with
            {
                // 用空表明确模拟1.5 JSON中没有这个字段的状态，
                // 读档后必须由迁移器主动生成5个0。
                人物 = 当前.队伍与人物.人物
                    .Select(项 => 项 with { 五维功勋 = [] })
                    .ToArray(),
            },
        };
        var 目录 = 新测试目录();
        try
        {
            Directory.CreateDirectory(目录);
            var 路径 = Path.Combine(目录, $"旧功勋{新引擎存档协议.扩展名}");
            File.WriteAllBytes(路径, 组成测试存档(旧状态));

            var 读取 = 新引擎存档读取器.尝试读取(路径, 模组);

            Assert.True(读取.成功, 读取.错误?.说明);
            Assert.Equal(5, 读取.头!.格式次版本);
            Assert.Equal(新游戏状态工厂.存档格式次版本, 读取.状态!.身份与版本.存档格式次版本);
            Assert.All(读取.状态.队伍与人物.人物, 项 => Assert.Equal([0, 0, 0, 0, 0], 项.五维功勋));
            游戏状态核对器.核对(读取.状态, 模组);
        }
        finally
        {
            安全删除测试目录(目录);
        }
    }

    [Fact]
    [Trait("类别", "真实模组")]
    public void 一点六存档会把旧长期MP迁移为低BYTE()
    {
        var 模组 = 打开真实模组包();
        if (模组 is null)
        {
            return;
        }

        var 当前 = 新游戏状态工厂.建立(模组, 固定本局ID, 固定时间);
        var 人物 = 当前.队伍与人物.人物.ToArray();
        人物[0] = 人物[0] with { 长期MP = 0x1FF };
        var 旧状态 = 当前 with
        {
            身份与版本 = 当前.身份与版本 with { 存档格式次版本 = 6 },
            队伍与人物 = 当前.队伍与人物 with { 人物 = 人物 },
        };
        var 目录 = 新测试目录();
        try
        {
            Directory.CreateDirectory(目录);
            var 路径 = Path.Combine(目录, $"旧长期MP{新引擎存档协议.扩展名}");
            File.WriteAllBytes(路径, 组成测试存档(旧状态));

            var 读取 = 新引擎存档读取器.尝试读取(路径, 模组);

            Assert.True(读取.成功, 读取.错误?.说明);
            Assert.Equal(6, 读取.头!.格式次版本);
            Assert.Equal(新游戏状态工厂.存档格式次版本, 读取.状态!.身份与版本.存档格式次版本);
            Assert.Equal(byte.MaxValue, 读取.状态.队伍与人物.人物[0].长期MP);
            游戏状态核对器.核对(读取.状态, 模组);
        }
        finally
        {
            安全删除测试目录(目录);
        }
    }

    [Fact]
    [Trait("类别", "真实模组")]
    public void 同一人物的两条战场记录投影同一份SP()
    {
        var 模组 = 打开真实模组包();
        if (模组 is null)
        {
            return;
        }

        var 状态 = 新游戏状态工厂.建立(模组, 固定本局ID, 固定时间);
        var 人物 = 状态.队伍与人物.人物.ToArray();
        var 单位 = new[]
        {
            建立迁移测试单位(41, 0, null),
            建立迁移测试单位(89, 0, null),
            建立迁移测试单位(90, 1, null),
        };

        人物共享SP规则.写入(ref 人物, 单位, 0, 137);

        Assert.Equal(137, 人物[0].SP);
        Assert.Equal([137, 137], 单位.Where(项 => 项.静态人物号 == 0).Select(项 => 项.SP));
        Assert.Equal(0, 单位.Single(项 => 项.静态人物号 == 1).SP);
    }

    [Fact]
    [Trait("类别", "真实模组")]
    public void 一点七存档的同人物冲突SP会明确拒绝迁移()
    {
        var 模组 = 打开真实模组包();
        if (模组 is null)
        {
            return;
        }

        var 当前 = 新游戏状态工厂.建立(模组, 固定本局ID, 固定时间);
        var 旧状态 = 当前 with
        {
            身份与版本 = 当前.身份与版本 with { 存档格式次版本 = 7 },
            战场 = 当前.战场 with
            {
                进行中 = true,
                实例ID = Guid.Parse("39999999-9999-9999-9999-999999999999"),
                单位 =
                [
                    建立迁移测试单位(41, 0, null) with { SP = 12 },
                    建立迁移测试单位(89, 0, null) with { SP = 13 },
                ],
            },
        };
        var 目录 = 新测试目录();
        try
        {
            Directory.CreateDirectory(目录);
            var 路径 = Path.Combine(目录, $"旧共享SP冲突{新引擎存档协议.扩展名}");
            File.WriteAllBytes(路径, 组成测试存档(旧状态));

            var 读取 = 新引擎存档读取器.尝试读取(路径, 模组);

            Assert.False(读取.成功);
            Assert.Contains("人物0", 读取.错误!.说明);
            Assert.Contains("记录41=12", 读取.错误.说明);
            Assert.Contains("记录89=13", 读取.错误.说明);
        }
        finally
        {
            安全删除测试目录(目录);
        }
    }

    [Fact]
    [Trait("类别", "真实模组")]
    public void 一点八战中存档即使阵营可迁移也因缺占用写表历史而拒绝()
    {
        var 模组 = 打开真实模组包();
        if (模组 is null)
        {
            return;
        }

        var 当前 = 新游戏状态工厂.建立(模组, 固定本局ID, 固定时间);
        var 旧状态 = 当前 with
        {
            身份与版本 = 当前.身份与版本 with { 存档格式次版本 = 8 },
            全局剧情 = 当前.全局剧情 with { 敌军援军互相攻击值 = 0 },
            战场 = 当前.战场 with
            {
                进行中 = true,
                实例ID = Guid.Parse("39888888-8888-8888-8888-888888888888"),
                单位 =
                [
                    建立迁移测试单位(60, 0, null) with
                    {
                        阵营 = 战场阵营.敌军,
                        原版阵营分类 = 2,
                    },
                    建立迁移测试单位(61, 1, null) with
                    {
                        阵营 = 战场阵营.援军,
                        原版阵营分类 = 3,
                    },
                ],
            },
        };
        var 目录 = 新测试目录();
        try
        {
            Directory.CreateDirectory(目录);
            var 路径 = Path.Combine(目录, $"旧动态阵营{新引擎存档协议.扩展名}");
            File.WriteAllBytes(路径, 组成测试存档(旧状态));

            var 读取 = 新引擎存档读取器.尝试读取(路径, 模组);

            Assert.False(读取.成功);
            Assert.Contains("1600字节地图占用表", 读取.错误!.说明);
        }
        finally
        {
            安全删除测试目录(目录);
        }
    }

    [Fact]
    [Trait("类别", "真实模组")]
    public void 损坏和错误兼容规则存档都不会替换当前状态()
    {
        var 模组 = 打开真实模组包();
        if (模组 is null)
        {
            return;
        }

        var 目录 = 新测试目录();
        try
        {
            var 当前 = 新游戏状态工厂.建立(模组, 固定本局ID, 固定时间);
            var 写出 = 新引擎存档写入器.保存(
                当前,
                模组,
                目录,
                null,
                "测试",
                "",
                固定时间,
                固定存档ID);
            var 容器 = new 游戏状态容器(当前);

            var 损坏路径 = Path.Combine(目录, "损坏.cczsave");
            var 损坏数据 = File.ReadAllBytes(写出.文件路径);
            损坏数据[^33] ^= 0x01;
            File.WriteAllBytes(损坏路径, 损坏数据);
            var 损坏错误 = 容器.尝试载入(损坏路径, 模组);
            Assert.NotNull(损坏错误);
            Assert.Same(当前, 容器.当前状态);

            var 截断路径 = Path.Combine(目录, "截断.cczsave");
            File.WriteAllBytes(截断路径, 损坏数据[..(损坏数据.Length / 2)]);
            var 截断错误 = 容器.尝试载入(截断路径, 模组);
            Assert.NotNull(截断错误);
            Assert.Same(当前, 容器.当前状态);

            var 错规则路径 = Path.Combine(目录, "错误兼容规则.cczsave");
            var 错规则数据 = File.ReadAllBytes(写出.文件路径);
            替换头部等长文本(
                错规则数据,
                模组.身份.兼容规则版本,
                new string('X', Encoding.UTF8.GetByteCount(模组.身份.兼容规则版本)));
            重算容器摘要(错规则数据);
            File.WriteAllBytes(错规则路径, 错规则数据);
            var 错规则错误 = 容器.尝试载入(错规则路径, 模组);
            Assert.NotNull(错规则错误);
            Assert.Equal("MOD身份", 错规则错误!.阶段);
            Assert.Equal("兼容规则版本", 错规则错误.字段路径);
            Assert.Same(当前, 容器.当前状态);

            var 新版本路径 = Path.Combine(目录, "不支持版本.cczsave");
            var 新版本数据 = File.ReadAllBytes(写出.文件路径);
            替换头部等长文本(新版本数据, "\"格式主版本\": 1", "\"格式主版本\": 9");
            重算容器摘要(新版本数据);
            File.WriteAllBytes(新版本路径, 新版本数据);
            var 新版本错误 = 容器.尝试载入(新版本路径, 模组);
            Assert.NotNull(新版本错误);
            Assert.Equal("头部", 新版本错误!.阶段);
            Assert.Equal("格式主版本", 新版本错误.字段路径);
            Assert.Same(当前, 容器.当前状态);
        }
        finally
        {
            安全删除测试目录(目录);
        }
    }

    [Fact]
    [Trait("类别", "真实模组")]
    public void 状态数组越界会明确指出字段而不是自动修正()
    {
        var 模组 = 打开真实模组包();
        if (模组 is null)
        {
            return;
        }

        var 状态 = 新游戏状态工厂.建立(模组, 固定本局ID, 固定时间);
        var 坏状态 = 状态 with
        {
            随机数 = 状态.随机数 with { 我方表位置 = 104 },
        };

        var 异常 = Assert.Throws<游戏状态核对异常>(
            () => 游戏状态核对器.核对(坏状态, 模组));

        Assert.Equal("随机数.我方表位置", 异常.字段路径);
        Assert.Equal("0至99", 异常.期望值);
        Assert.Equal("104", 异常.实际值);
    }

    [Theory]
    [Trait("类别", "真实模组")]
    [InlineData(战场总循环继续点.Phase1自动调度, (byte)1)]
    [InlineData(战场总循环继续点.Phase1自动调度, (byte)3)]
    [InlineData(战场总循环继续点.Phase2自动调度, (byte)0)]
    [InlineData(战场总循环继续点.Phase2自动调度, (byte)3)]
    public void v17自动区拒绝不属于本阶段的概率表来源(
        战场总循环继续点 继续点,
        byte 概率来源阶段)
    {
        var 模组 = 打开真实模组包();
        if (模组 is null)
        {
            return;
        }

        var 坏状态 = 建立v17自动调度状态(模组, 继续点, 概率来源阶段);

        var 异常 = Assert.Throws<游戏状态核对异常>(
            () => 游戏状态核对器.核对(坏状态, 模组));

        Assert.Equal("随机数.概率来源阶段/战场.总循环继续点", 异常.字段路径);
    }

    [Fact]
    [Trait("类别", "真实模组")]
    public void v17已生成自动调度缺少总循环继续点时明确拒绝()
    {
        var 模组 = 打开真实模组包();
        if (模组 is null)
        {
            return;
        }

        var 合法 = 建立v17自动调度状态(
            模组,
            战场总循环继续点.Phase1自动调度,
            0);
        var 坏状态 = 合法 with
        {
            战场 = 合法.战场 with { 总循环继续点 = null },
        };

        var 异常 = Assert.Throws<游戏状态核对异常>(
            () => 游戏状态核对器.核对(坏状态, 模组));

        Assert.Equal("战场.总循环继续点", 异常.字段路径);
        Assert.Contains("phase1/phase2必须有继续点", 异常.期望值);
    }

    [Fact]
    [Trait("类别", "真实模组")]
    public void v17Phase2阶段S缺少对应继续点时明确拒绝()
    {
        var 模组 = 打开真实模组包();
        if (模组 is null)
        {
            return;
        }

        var 基准 = 建立v17自动调度状态(
            模组,
            战场总循环继续点.Phase2自动调度,
            1);
        var 坏状态 = 基准 with
        {
            战场 = 基准.战场 with
            {
                总循环继续点 = null,
                战场回合阶段S = new 战场回合阶段S状态(战场回合阶段S阶段.待扫描),
                敌方行动调度 = 敌方行动调度状态.空,
                阶段 = "等待回合阶段S",
            },
        };

        var 异常 = Assert.Throws<游戏状态核对异常>(
            () => 游戏状态核对器.核对(坏状态, 模组));

        Assert.Equal("战场.总循环继续点", 异常.字段路径);
    }

    [Fact]
    public void 游戏核心不引用MonoGame画面对象()
    {
        Assert.DoesNotContain(
            typeof(游戏状态).Assembly.GetReferencedAssemblies(),
            程序集 => 程序集.Name?.Contains("MonoGame", StringComparison.OrdinalIgnoreCase) == true);
    }

    [Fact]
    public void 存档状态缺少必填大类时不能反序列化()
    {
        Assert.ThrowsAny<System.Text.Json.JsonException>(
            () => 模组包Json.反序列化<游戏状态>("{}"u8));
    }

    private static 只读模组包? 打开真实模组包()
    {
        var 路径 = Environment.GetEnvironmentVariable("E5_TEST_PACKAGE_DIR");
        if (string.IsNullOrWhiteSpace(路径))
        {
            throw new InvalidOperationException(
                "未设置E5_TEST_PACKAGE_DIR，真实模组测试没有执行。");
        }

        return 只读模组包.打开(路径);
    }

    private static string 新测试目录() =>
        Path.Combine(Path.GetTempPath(), $"曹操传兼容引擎存档测试-{Guid.NewGuid():N}");

    private static 游戏状态 建立人造状态(游戏状态 原状态)
    {
        var 布尔变量 = (bool[])原状态.全局剧情.布尔变量.Clone();
        布尔变量[99] = true;
        var 整数变量 = (int[])原状态.全局剧情.整数变量.Clone();
        整数变量[105] = 2;
        var 人物 = 原状态.队伍与人物.人物.ToArray();
        人物[0] = 人物[0] with
        {
            加入状态 = 人物加入状态.已加入,
            姓名 = "测试主角",
            等级 = 8,
            经验 = 37,
            已学招式 = [new 已学招式状态(3, "测试")],
        };
        var 对象ID = Guid.Parse("44444444-4444-4444-4444-444444444444");
        return 原状态 with
        {
            身份与版本 = 原状态.身份与版本 with { 状态代次 = 1 },
            全局剧情 = 原状态.全局剧情 with
            {
                布尔变量 = 布尔变量,
                整数变量 = 整数变量,
                红蓝条 = 50,
                章节 = 1,
            },
            队伍与人物 = new 队伍与人物状态([0], 人物),
            背包和金钱 = new 背包和金钱状态(
                2000,
                [new 物品数量状态(87, 2)],
                []),
            剧本解释器 = 原状态.剧本解释器 with
            {
                正在执行 = false,
                触发来源 = "人造稳定状态",
            },
            R剧情场景 = new R剧情场景状态(
                R背景类别.内场景,
                0,
                0,
                "测试场所",
                [
                    new R场景对象状态(
                        对象ID,
                        0,
                        new 坐标(10, 20),
                        2,
                        0,
                        3,
                        true,
                        true),
                ],
                true,
                0,
                [],
                [],
                false,
                1),
            界面与输入 = 原状态.界面与输入 with
            {
                界面栈 = [new 界面层状态("自由R", 0, 0, [])],
                等待确认键释放 = false,
            },
            音频 = 原状态.音频 with
            {
                背景音乐Track号 = 2,
                背景音乐位置毫秒 = 1234,
            },
            错误与诊断 = 原状态.错误与诊断 with { 最近完整推进编号 = 42 },
        };
    }

    private static 游戏状态 建立野球拳测试战场(只读模组包 模组)
    {
        var 原状态 = 新游戏状态工厂.建立(模组, 固定本局ID, 固定时间);
        var 施术者 = 建立迁移测试单位(60, 0, null) with
        {
            阵营 = 战场阵营.我军,
            坐标 = new 坐标(7, 14),
            原版阵营分类 = 0,
        };
        var 目标 = 建立迁移测试单位(90, 1, null) with
        {
            阵营 = 战场阵营.敌军,
            坐标 = new 坐标(7, 3),
            原版阵营分类 = 2,
        };
        return 原状态 with
        {
            剧本解释器 = 原状态.剧本解释器 with
            {
                正在执行 = false,
                等待类型 = 剧本等待类型.无,
                等待任务ID = null,
                等待数据 = null,
            },
            战场 = 原状态.战场 with
            {
                进行中 = true,
                实例ID = Guid.Parse("33333333-3333-3333-3333-333333333319"),
                回合 = 1,
                当前阵营 = 战场阵营.我军,
                原版回合阶段 = 0,
                阶段 = "野球拳生产状态测试",
                单位 = [施术者, 目标],
                原版地图占用表 = 原版战场占用表规则.建立空表(),
                临时全局值 = [new 命名整数状态("天气类别", 0)],
                事件扫描中 = false,
                事件扫描下一段 = 1,
                战场回合阶段S = null,
                总循环继续点 = null,
                动作收尾 = null,
                离场表现屏障 = null,
                敌方行动调度 = 敌方行动调度状态.空,
                当前选择记录号 = 60,
                当前目标记录号 = 90,
                玩家待执行动作 = 玩家战斗动作类型.招式.ToString(),
                玩家待执行编号 = 72,
            },
        };
    }

    private static 游戏状态 建立合法玩家野球拳单场状态(只读模组包 模组)
    {
        var 当前 = 建立野球拳测试战场(模组);
        return 当前 with
        {
            战场 = 当前.战场 with
            {
                野球拳续执行状态 = new 野球拳续执行状态(
                    72,
                    60,
                    2,
                    0,
                    0,
                    90,
                    byte.MaxValue,
                    野球拳续执行点.单场交锋,
                    当前.随机数.随机消耗序号,
                    false),
            },
        };
    }

    private static 游戏状态 建立合法自动野球拳单场状态(只读模组包 模组)
    {
        var 当前 = 建立野球拳测试战场(模组);
        var 单位 = 当前.战场.单位.Select(项 => 项.记录号 == 90
            ? 项 with { 原版行动序号 = 0 }
            : 项).ToArray();
        return 当前 with
        {
            随机数 = 当前.随机数 with { 概率来源阶段 = 1 },
            战场 = 当前.战场 with
            {
                当前阵营 = 战场阵营.敌军,
                原版回合阶段 = 2,
                总循环继续点 = 战场总循环继续点.Phase2自动调度,
                阶段 = "等待敌军逐人行动",
                单位 = 单位,
                当前选择记录号 = null,
                当前目标记录号 = 60,
                玩家待执行动作 = null,
                玩家待执行编号 = null,
                敌方行动调度 = new 敌方行动调度状态(
                    true,
                    0,
                    false,
                    0,
                    原版自动记录区规则.敌军自动区索引),
                野球拳续执行状态 = new 野球拳续执行状态(
                    72,
                    90,
                    2,
                    0,
                    0,
                    60,
                    byte.MaxValue,
                    野球拳续执行点.单场交锋,
                    当前.随机数.随机消耗序号,
                    false),
            },
        };
    }

    private static 游戏状态 建立v18合法离场屏障状态(只读模组包 模组)
    {
        var 当前 = 建立野球拳测试战场(模组);
        var 施术者 = 当前.战场.单位.Single(项 => 项.记录号 == 60);
        var 目标 = 当前.战场.单位.Single(项 => 项.记录号 == 90);
        var 退场事件 = new 战斗表现事件状态(
            1,
            普通攻击表现类别.主动攻击,
            0,
            施术者,
            目标,
            目标,
            false,
            false,
            0,
            0,
            目标.HP,
            目标.MP,
            类型: 战斗表现事件类型.退场,
            是死亡退场: true);
        return 当前 with
        {
            身份与版本 = 当前.身份与版本 with { 存档格式次版本 = 18 },
            随机数 = 当前.随机数 with
            {
                全局随机状态 = 0x87654321,
                随机消耗序号 = 31,
            },
            战场 = 当前.战场 with
            {
                下一动作生命周期序号 = 1,
                表现事件 = [退场事件],
                动作收尾 = new 战场动作收尾状态(
                    战场动作收尾入口.玩家动作完成,
                    战场动作收尾阶段.等待离场表现,
                    施术者.记录号,
                    null,
                    [],
                    -1,
                    null,
                    false,
                    false,
                    false)
                {
                    生命周期ID = 0,
                },
                离场表现屏障 = new 战场离场表现屏障状态(
                    new 战场离场表现屏障引用(
                        0,
                        战场离场表现屏障阶段.首次S后离场确认,
                        1),
                    0,
                    [new 战场离场表现事件切片状态(目标.记录号, 0, 退场事件)]),
            },
        };
    }

    private static 游戏状态 建立v18特殊动作尾状态(只读模组包 模组)
    {
        var 当前 = 建立野球拳测试战场(模组);
        return 当前 with
        {
            身份与版本 = 当前.身份与版本 with { 存档格式次版本 = 18 },
            战场 = 当前.战场 with
            {
                下一动作生命周期序号 = 1,
                动作收尾 = new 战场动作收尾状态(
                    战场动作收尾入口.特殊包装四零六五D九,
                    战场动作收尾阶段.首次S事件扫描,
                    60,
                    null,
                    [],
                    -1,
                    null,
                    false,
                    false,
                    false)
                {
                    生命周期ID = 0,
                },
            },
        };
    }

    private static 游戏状态 建立v17自动调度状态(
        只读模组包 模组,
        战场总循环继续点 继续点,
        byte 概率来源阶段)
    {
        var 原状态 = 新游戏状态工厂.建立(模组, 固定本局ID, 固定时间);
        var 是Phase1 = 继续点 == 战场总循环继续点.Phase1自动调度;
        var 记录号 = 是Phase1 ? 0 : 35;
        var 自动区索引 = 是Phase1
            ? 原版自动记录区规则.友军自动区索引
            : 原版自动记录区规则.敌军自动区索引;
        var 阵营 = 是Phase1 ? 战场阵营.友军 : 战场阵营.敌军;
        var 单位 = 建立迁移测试单位(记录号, 0, null) with
        {
            阵营 = 阵营,
            原版阵营分类 = 是Phase1 ? (byte)1 : (byte)2,
            原版行动序号 = 0,
        };
        return 原状态 with
        {
            剧本解释器 = 原状态.剧本解释器 with
            {
                正在执行 = false,
                等待类型 = 剧本等待类型.无,
                等待任务ID = null,
                等待数据 = null,
            },
            战场 = 原状态.战场 with
            {
                进行中 = true,
                实例ID = Guid.Parse("88888888-8888-8888-8888-888888888888"),
                回合 = 1,
                当前阵营 = 阵营,
                原版回合阶段 = 是Phase1 ? (byte)1 : (byte)2,
                总循环继续点 = 继续点,
                阶段 = 是Phase1 ? "等待友军逐人行动" : "等待敌军逐人行动",
                单位 = [单位],
                原版地图占用表 = 原版战场占用表规则.建立空表(),
                临时全局值 = [new 命名整数状态("天气类别", 0)],
                敌方行动调度 = new 敌方行动调度状态(
                    true,
                    0,
                    false,
                    0,
                    自动区索引),
            },
            随机数 = 原状态.随机数 with { 概率来源阶段 = 概率来源阶段 },
        };
    }

    private static 游戏状态 建立v17动作收尾迁移状态(
        只读模组包 模组,
        战场动作收尾入口 入口,
        战场动作收尾阶段 阶段)
    {
        var 当前 = 新游戏状态工厂.建立(模组, 固定本局ID, 固定时间);
        var 单位 = 建立迁移测试单位(60, 0, null) with
        {
            阵营 = 战场阵营.我军,
            坐标 = new 坐标(7, 14),
            原版阵营分类 = 0,
        };
        var 动作后触发 = new 战场动作后触发状态(
            单位.记录号,
            单位.静态人物号,
            单位.阵营,
            单位.坐标);
        return 当前 with
        {
            身份与版本 = 当前.身份与版本 with { 存档格式次版本 = 17 },
            剧本解释器 = 当前.剧本解释器 with
            {
                正在执行 = false,
                等待类型 = 剧本等待类型.无,
                等待任务ID = null,
                等待数据 = null,
            },
            战场 = 当前.战场 with
            {
                进行中 = true,
                实例ID = Guid.Parse("22222222-2222-2222-2222-222222222218"),
                回合 = 1,
                当前阵营 = 战场阵营.我军,
                原版回合阶段 = 0,
                阶段 = "v17动作尾迁移测试",
                单位 = [单位],
                原版地图占用表 = 原版战场占用表规则.建立空表(),
                临时全局值 = [new 命名整数状态("天气类别", 0)],
                事件扫描中 = false,
                事件扫描下一段 = 1,
                动作收尾 = new 战场动作收尾状态(
                    入口,
                    阶段,
                    单位.记录号,
                    动作后触发,
                    [],
                    -1,
                    null,
                    false,
                    false,
                    false),
            },
        };
    }

    private static 存档读取结果 读取迁移测试存档(
        游戏状态 旧状态,
        只读模组包 模组,
        string 名称)
    {
        var 目录 = 新测试目录();
        try
        {
            Directory.CreateDirectory(目录);
            var 路径 = Path.Combine(目录, $"{名称}{新引擎存档协议.扩展名}");
            File.WriteAllBytes(路径, 组成测试存档(旧状态));
            return 新引擎存档读取器.尝试读取(路径, 模组);
        }
        finally
        {
            安全删除测试目录(目录);
        }
    }

    private static 游戏状态 建立v16天气迁移状态(只读模组包 模组)
    {
        var 当前 = 新游戏状态工厂.建立(模组, 固定本局ID, 固定时间);
        var 单位 = 建立迁移测试单位(0, 0, null) with
        {
            阵营 = 战场阵营.我军,
            原版阵营分类 = 0,
            原版行动序号 = byte.MaxValue,
        };
        return 当前 with
        {
            身份与版本 = 当前.身份与版本 with { 存档格式次版本 = 16 },
            剧本解释器 = 当前.剧本解释器 with
            {
                正在执行 = false,
                等待类型 = 剧本等待类型.无,
                等待任务ID = null,
                等待数据 = null,
            },
            战场 = 当前.战场 with
            {
                进行中 = true,
                实例ID = Guid.Parse("99999999-9999-9999-9999-999999999999"),
                地图号 = 0,
                S剧本文件 = "S_00.EEX",
                回合 = 1,
                当前阵营 = 战场阵营.我军,
                阶段 = "等待玩家选择",
                单位 = [单位],
                原版地图占用表 = 原版战场占用表规则.建立空表(),
                原版回合阶段 = 0,
                战场回合阶段S = null,
                事件扫描中 = false,
                事件扫描下一段 = 1,
                动作收尾 = null,
                总循环继续点 = null,
                敌方行动调度 = 敌方行动调度状态.空,
                天气 = 0,
                天气序列位置 = 0,
                临时全局值 = [new 命名整数状态("天气类别", 0)],
            },
        };
    }

    private static void 替换头部等长文本(byte[] 数据, string 原值, string 新值)
    {
        var 头长度 = BinaryPrimitives.ReadInt32LittleEndian(
            数据.AsSpan(新引擎存档协议.文件头.Length, sizeof(int)));
        var 头起点 = 新引擎存档协议.文件头.Length + sizeof(int);
        var 原字节 = Encoding.UTF8.GetBytes(原值);
        var 新字节 = Encoding.UTF8.GetBytes(新值);
        Assert.Equal(原字节.Length, 新字节.Length);
        var 位置 = 数据.AsSpan(头起点, 头长度).IndexOf(原字节);
        Assert.True(位置 >= 0);
        新字节.CopyTo(数据.AsSpan(头起点 + 位置, 新字节.Length));
    }

    private static void 重算容器摘要(byte[] 数据)
    {
        var 正文长度 = 数据.Length - 新引擎存档协议.完整性摘要字节数;
        SHA256.HashData(数据.AsSpan(0, 正文长度)).CopyTo(数据.AsSpan(正文长度));
    }

    private static byte[] 组成测试存档(
        游戏状态 状态,
        byte[]? 覆盖状态字节 = null)
    {
        var 状态字节 = 覆盖状态字节 ?? 模组包Json.序列化(状态);
        var 状态摘要 = 覆盖状态字节 is null
            ? 游戏状态比较器.生成摘要(状态)
            : new 游戏状态摘要(
                Convert.ToHexStringLower(SHA256.HashData(状态字节)),
                状态字节.LongLength,
                状态.身份与版本.本局ID,
                状态.身份与版本.状态代次,
                状态.游戏时钟.累计兼容时间格,
                状态.剧本解释器.剧本文件,
                状态.剧本解释器.场景号,
                状态.剧本解释器.段号,
                状态.剧本解释器.当前命令全局序号,
                状态.R剧情场景.自由R取得控制权,
                状态.战场.进行中,
                状态.战场.回合,
                状态.战场.当前选择记录号);
        var 头 = new 新引擎存档头(
            新引擎存档协议.协议,
            状态.身份与版本.存档格式主版本,
            状态.身份与版本.存档格式次版本,
            状态.身份与版本.引擎版本,
            状态.身份与版本.MOD包摘要,
            状态.身份与版本.原始文件清单摘要,
            状态.身份与版本.兼容规则版本,
            状态.身份与版本.本局ID,
            固定存档ID,
            null,
            固定时间,
            状态.游戏时钟.累计兼容时间格,
            "旧版迁移测试",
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

    private static 战场单位状态 建立迁移测试单位(
        int 记录号,
        int 静态人物号,
        int? 旧AI目标人物号) => new(
        记录号,
        静态人物号,
        战场阵营.敌军,
        new 坐标(1, 1),
        0,
        true,
        100,
        0,
        true,
        0,
        1,
        -1,
        -1,
        -1,
        "原脚本方针3",
        旧AI目标人物号,
        null,
        0,
        0,
        0,
        []);

    private static void 安全删除测试目录(string 目录)
    {
        var 完整路径 = Path.GetFullPath(目录);
        var 临时根 = Path.GetFullPath(Path.GetTempPath());
        if (Directory.Exists(完整路径)
            && 完整路径.StartsWith(
                $"{临时根}{Path.DirectorySeparatorChar}曹操传兼容引擎存档测试-",
                StringComparison.OrdinalIgnoreCase))
        {
            Directory.Delete(完整路径, recursive: true);
        }
    }
}

internal static class 存档回归工具
{
    public static 游戏状态 写出销毁并读回(
        游戏状态 状态,
        只读模组包 模组,
        string 保存原因)
    {
        var 目录 = Path.Combine(
            Path.GetTempPath(),
            $"曹操传兼容引擎存档测试-{Guid.NewGuid():N}");
        try
        {
            var 写出 = 新引擎存档写入器.保存(
                状态,
                模组,
                目录,
                null,
                保存原因,
                "",
                固定测试时间,
                Guid.NewGuid());
            var 回读 = 新引擎存档读取器.尝试读取(写出.文件路径, 模组);
            Assert.True(回读.成功, 回读.错误?.说明);
            Assert.NotNull(回读.状态);
            Assert.True(游戏状态比较器.比较(状态, 回读.状态!).完全一致);
            return 回读.状态!;
        }
        finally
        {
            var 完整路径 = Path.GetFullPath(目录);
            var 临时根 = Path.GetFullPath(Path.GetTempPath());
            if (Directory.Exists(完整路径)
                && 完整路径.StartsWith(
                    $"{临时根}{Path.DirectorySeparatorChar}曹操传兼容引擎存档测试-",
                    StringComparison.OrdinalIgnoreCase))
            {
                Directory.Delete(完整路径, recursive: true);
            }
        }
    }

    private static readonly DateTimeOffset 固定测试时间 =
        new(2026, 7, 27, 21, 0, 0, TimeSpan.Zero);
}
