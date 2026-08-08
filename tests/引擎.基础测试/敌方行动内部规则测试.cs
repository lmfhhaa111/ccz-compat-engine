using 引擎.核心.模组;
using 引擎.核心.状态;
using 引擎.战斗;

namespace 引擎.基础测试;

public sealed class 敌方行动内部规则测试
{
    [Theory]
    [InlineData(0, 0)]
    [InlineData(255, 255)]
    [InlineData(256, 0)]
    [InlineData(257, 1)]
    [InlineData(511, 255)]
    [InlineData(-1, 255)]
    public void 招式评分在比较动作前按原版低字节截断(int 原始分, int 期望) =>
        Assert.Equal(期望, 第一阶段敌方行动选择.截断原版招式分(原始分));

    [Theory]
    [InlineData(72, 9, 7, 7)]
    [InlineData(72, 9, null, null)]
    [InlineData(71, 9, 7, 9)]
    [InlineData(71, null, 7, null)]
    public void 七十二号招式写回普通攻击最佳目标(
        int 招式号,
        int? 招式评分目标,
        int? 普通攻击目标,
        int? 期望) =>
        Assert.Equal(
            期望,
            第一阶段敌方行动选择.选择原版招式执行目标(
                招式号,
                招式评分目标,
                普通攻击目标));

    [Theory]
    [InlineData(false, 0, 0, false)]
    [InlineData(true, 0, 0, true)]
    [InlineData(false, 1, 0, true)]
    [InlineData(false, 0, 1, true)]
    public void 四零三A六F按全局短路人物词条五十四和装备效果五D放行占用格(
        bool 全局短路,
        int 人物词条,
        int 装备效果,
        bool 期望) =>
        Assert.Equal(
            期望,
            第一阶段移动规则.应忽略异阵营占用(全局短路, 人物词条, 装备效果));

    [Theory]
    [InlineData(false, 0, 0, false)]
    [InlineData(true, 0, 0, true)]
    [InlineData(false, 1, 0, true)]
    [InlineData(false, 0, 1, true)]
    public void 四三七D五九按第一层词条五十五和装备效果二A放行控制区(
        bool 已忽略占用,
        int 人物词条,
        int 装备效果,
        bool 期望) =>
        Assert.Equal(
            期望,
            第一阶段移动规则.应忽略敌方控制区(已忽略占用, 人物词条, 装备效果));

    [Theory]
    [InlineData(10, 5, 5, 10)]
    [InlineData(10, 5, 6, 9)]
    [InlineData(10, 5, 7, 0)]
    [InlineData(20, 5, 5, 20)]
    [InlineData(20, 5, 6, 10)]
    [InlineData(20, 5, 7, 9)]
    [InlineData(20, 5, 8, 0)]
    public void 指定目标距离核严格使用原版十点与二十点分布(
        int 中心分,
        int 目标X,
        int 落点X,
        int 期望)
    {
        Assert.Equal(
            期望,
            第一阶段敌方行动选择.计算导航偏好(
                new 坐标(落点X, 5),
                new 坐标(目标X, 5),
                中心分));
    }

    [Theory]
    [InlineData(10, 5, 10)]
    [InlineData(10, 6, 0)]
    [InlineData(20, 5, 20)]
    [InlineData(20, 6, 0)]
    [InlineData(20, 7, 0)]
    public void 详细职业十五和十六只写导航中心不向四邻扩散(
        int 中心分,
        int 落点X,
        int 期望)
    {
        Assert.Equal(
            期望,
            第一阶段敌方行动选择.计算导航偏好(
                new 坐标(落点X, 5),
                new 坐标(5, 5),
                中心分,
                禁止向四邻扩散: true));
    }

    [Fact]
    public void 四三八一七九只给可通行且未被其他单位占用的格写分()
    {
        var 地图 = new 第一阶段战场地图(3, 1, [0, 0, 0]);
        var 中心 = new 坐标(1, 0);
        var 结果 = 原版四三八一七九导航核规则.建立(
            地图,
            中心,
            10,
            0,
            new 坐标(0, 0),
            坐标 => 坐标 != new 坐标(2, 0),
            坐标 => 坐标 == 中心 ? (byte)8 : 原版战场占用表规则.空记录);

        Assert.Equal(9, 结果.读取(new 坐标(0, 0)));
        Assert.Equal(0, 结果.读取(中心));
        Assert.Equal(0, 结果.读取(new 坐标(2, 0)));
    }

    [Fact]
    public void 四三八一七九传播不因当前格不能写分而停止()
    {
        var 地图 = new 第一阶段战场地图(3, 1, [0, 0, 0]);
        var 结果 = 原版四三八一七九导航核规则.建立(
            地图,
            new 坐标(0, 0),
            20,
            0,
            new 坐标(2, 0),
            坐标 => 坐标.X != 1,
            _ => 原版战场占用表规则.空记录);

        Assert.Equal(20, 结果.读取(new 坐标(0, 0)));
        Assert.Equal(0, 结果.读取(new 坐标(1, 0)));
        Assert.Equal(9, 结果.读取(new 坐标(2, 0)));
    }

    [Theory]
    [InlineData(15)]
    [InlineData(16)]
    public void 四三八一七九详细职业十五和十六只尝试中心格(int 职业号)
    {
        var 地图 = new 第一阶段战场地图(3, 1, [0, 0, 0]);
        var 结果 = 原版四三八一七九导航核规则.建立(
            地图,
            new 坐标(1, 0),
            20,
            职业号,
            new 坐标(0, 0),
            _ => true,
            _ => 原版战场占用表规则.空记录);

        Assert.Equal(20, 结果.读取(new 坐标(1, 0)));
        Assert.Equal(0, 结果.读取(new 坐标(0, 0)));
        Assert.Equal(0, 结果.读取(new 坐标(2, 0)));
    }

    [Fact]
    public void 原生移动图同时保留落点顺序和被占格发现顺序()
    {
        var 地图 = new 第一阶段战场地图(3, 1, [0, 0, 0]);
        var 被占格 = new HashSet<坐标> { new(2, 0) };

        var 移动图 = 第一阶段原生移动图.建立(
            地图,
            new 坐标(0, 0),
            2,
            Enumerable.Repeat((byte)1, 30).ToArray(),
            被占格,
            被占格);

        Assert.Equal([new 坐标(0, 0), new 坐标(1, 0)], 移动图.发现顺序);
        Assert.Equal(
            [new 坐标(0, 0), new 坐标(1, 0), new 坐标(2, 0)],
            移动图.全部发现顺序);
        Assert.Contains(new 坐标(2, 0), 移动图.到达代价.Keys);
        Assert.DoesNotContain(new 坐标(2, 0), 移动图.可停留坐标);
    }

    [Theory]
    [InlineData(255, 0, 128)]
    [InlineData(256, 0, -1)]
    [Trait("类别", "真实模组")]
    public void 远距离导航的字面二五五预算决定方针是否回退(
        int 累计代价,
        int 期望运行方针,
        int 期望导航目标X)
    {
        var 模组 = 打开真实模组包();
        var 行动者 = 建立单位(
            35,
            3,
            战场阵营.敌军,
            new 坐标(0, 0),
            "原脚本方针3",
            原版阵营分类: 2);
        var 地图 = 建立预算边界地图(模组, 行动者, 累计代价, 2);
        var 目标 = 建立单位(
            0,
            0,
            战场阵营.我军,
            new 坐标(0, 1),
            "原脚本方针1",
            原版阵营分类: 0);
        行动者 = 行动者 with
        {
            AI目标记录号 = null,
            AI目标坐标 = new 坐标(128, 0),
        };
        var 占用表 = 原版战场占用表规则.建立空表();
        foreach (var 单位 in new[] { 目标, 行动者 })
        {
            占用表 = 原版战场占用表规则.写入(
                占用表,
                地图.宽,
                地图.高,
                单位.坐标,
                单位.记录号,
                单位.原版活动类型);
        }
        var 状态 = 新游戏状态工厂.建立(
            模组,
            Guid.Parse("85555555-5555-5555-5555-555555555555"),
            new DateTimeOffset(2026, 8, 8, 16, 0, 0, TimeSpan.Zero));
        状态 = 状态 with
        {
            战场 = 状态.战场 with
            {
                进行中 = true,
                单位 = [目标, 行动者],
                原版地图占用表 = 占用表,
            },
        };

        var 选择 = new 第一阶段敌方行动选择(模组, 地图).选择(状态, 行动者);

        var 诊断 = Assert.IsType<敌方行动诊断>(选择.诊断);
        Assert.Equal(期望运行方针, 诊断.运行方针);
        Assert.Equal(期望导航目标X, 诊断.导航目标?.X ?? -1);
    }

    [Theory]
    [InlineData(255, "反向路线失败")]
    [InlineData(256, "固定255预算没有发现活动记录")]
    [Trait("类别", "真实模组")]
    public void 主动寻敌的远处首先发现也只扫描二五五代价(
        int 累计代价,
        string 期望分支)
    {
        var 模组 = 打开真实模组包();
        var 行动者 = 建立单位(
            35,
            3,
            战场阵营.敌军,
            new 坐标(0, 0),
            "原脚本方针1",
            原版阵营分类: 2) with
        {
            // 汗血宝马使本用例不受敌方邻格阻断，只检查
            // 0x0043A7C9传给0x00438484的移动预算边界。
            辅助号 = 153,
        };
        var 地图 = 建立预算边界地图(模组, 行动者, 累计代价, 1);
        var 目标 = 建立单位(
            0,
            0,
            战场阵营.我军,
            new 坐标(128, 0),
            "原脚本方针1",
            原版阵营分类: 0);
        var 占用表 = 原版战场占用表规则.建立空表();
        foreach (var 单位 in new[] { 目标, 行动者 })
        {
            占用表 = 原版战场占用表规则.写入(
                占用表,
                地图.宽,
                地图.高,
                单位.坐标,
                单位.记录号,
                单位.原版活动类型);
        }
        var 状态 = 新游戏状态工厂.建立(
            模组,
            Guid.Parse("86666666-6666-6666-6666-666666666666"),
            new DateTimeOffset(2026, 8, 8, 16, 30, 0, TimeSpan.Zero));
        状态 = 状态 with
        {
            战场 = 状态.战场 with
            {
                进行中 = true,
                单位 = [目标, 行动者],
                原版地图占用表 = 占用表,
            },
        };

        var 选择 = new 第一阶段敌方行动选择(模组, 地图).选择(状态, 行动者);

        var 诊断 = Assert.IsType<敌方行动诊断>(选择.诊断);
        Assert.Equal(1, 诊断.运行方针);
        Assert.Null(诊断.导航目标);
        Assert.Contains(期望分支, 诊断.规划分支);
    }

    [Fact]
    [Trait("类别", "真实模组")]
    public void 主动接敌以占用记录的活动类型二作为发现真相()
    {
        var 模组 = 打开真实模组包();
        var 行动者 = 建立单位(
            35, 3, 战场阵营.敌军, new 坐标(0, 0), "原脚本方针1", 2);
        var 非活动占用 = 建立单位(
            36, 4, 战场阵营.敌军, new 坐标(1, 0), "原脚本方针1", 2) with
        {
            原版活动类型 = 1,
        };
        var 地图 = 建立全一点地形地图(模组, 行动者, 3);
        var 状态 = 建立主动规划状态(
            模组,
            地图,
            [行动者, 非活动占用],
            扫描遍次: 0);

        var 选择 = new 第一阶段敌方行动选择(模组, 地图).选择(状态, 行动者);

        Assert.Equal(行动者.坐标, 选择.落点);
        var 诊断 = Assert.IsType<敌方行动诊断>(选择.诊断);
        Assert.Equal(0, 诊断.评分遍数);
        Assert.Contains("没有发现活动记录", 诊断.规划分支);
    }

    [Fact]
    [Trait("类别", "真实模组")]
    public void 异常状态位八十不再冒充原版行动位八十阻断主动接敌()
    {
        var 模组 = 打开真实模组包();
        var 行动者 = 建立单位(
            35, 3, 战场阵营.敌军, new 坐标(0, 0), "原脚本方针1", 2);
        var 同方活动单位 = 建立单位(
            36, 4, 战场阵营.敌军, new 坐标(1, 0), "原脚本方针1", 2);
        var 地图 = 建立全一点地形地图(模组, 行动者, 3);
        var 基准状态 = 建立主动规划状态(
            模组,
            地图,
            [行动者, 同方活动单位],
            扫描遍次: 0);
        var 异常位行动者 = 行动者 with
        {
            临时状态 = [new 命名整数状态("异常状态位", 0x80)],
        };
        var 异常位状态 = 建立主动规划状态(
            模组,
            地图,
            [异常位行动者, 同方活动单位],
            扫描遍次: 0);
        var AI = new 第一阶段敌方行动选择(模组, 地图);

        var 基准 = AI.选择(基准状态, 行动者);
        var 结果 = AI.选择(异常位状态, 异常位行动者);

        Assert.Equal(基准.落点, 结果.落点);
        Assert.Equal(基准.动作类型, 结果.动作类型);
        Assert.Equal(基准.目标记录号, 结果.目标记录号);
        Assert.Equal(基准.招式号, 结果.招式号);
        Assert.Equal(
            Assert.IsType<敌方行动诊断>(基准.诊断).规划分支,
            Assert.IsType<敌方行动诊断>(结果.诊断).规划分支);
    }

    [Fact]
    public void 移动后禁攻读取原版行动状态位而不是异常状态位()
    {
        var 单位 = 建立单位(
            35, 3, 战场阵营.敌军, new 坐标(0, 0), "原脚本方针1", 2);
        var 选择 = new 敌方行动选择(
            单位.坐标,
            [单位.坐标],
            玩家战斗动作类型.待命,
            null,
            null,
            0,
            "字段分离",
            诊断: new 敌方行动诊断(1, null, 0, null, [], []));

        Assert.False(第一阶段战斗控制器.应禁止敌方移动后动作(
            选择,
            单位 with { 临时状态 = [new 命名整数状态("异常状态位", 0x80)] }));
        Assert.True(第一阶段战斗控制器.应禁止敌方移动后动作(
            选择,
            单位 with { 原版行动状态位 = 0x80 }));
    }

    [Fact]
    [Trait("类别", "真实模组")]
    public void 原版行动位八十跳过攻击招式地形和原地评分()
    {
        var 模组 = 打开真实模组包();
        var 行动者 = 建立单位(
            35, 3, 战场阵营.敌军, new 坐标(0, 0), "原脚本方针3", 2) with
        {
            原版行动状态位 = 0x80,
            HP = 1,
            MP = 100,
            剧情已学招式号 = [9],
        };
        var 目标 = 建立单位(
            0, 0, 战场阵营.我军, new 坐标(1, 0), "原脚本方针1", 0);
        var 地图 = new 第一阶段战场地图(2, 1, [0x12, 0x12]);
        var 状态 = 建立主动规划状态(模组, 地图, [目标, 行动者], 扫描遍次: 0);

        var 结果 = new 第一阶段敌方行动选择(模组, 地图).选择(状态, 行动者);

        Assert.Equal(玩家战斗动作类型.待命, 结果.动作类型);
        Assert.Null(结果.目标记录号);
        Assert.Null(结果.招式号);
        var 诊断 = Assert.IsType<敌方行动诊断>(结果.诊断);
        Assert.All(诊断.落点评分, 项 =>
        {
            Assert.Equal(0, 项.动作分);
            Assert.Equal(0, 项.地形分);
            Assert.Equal(0, 项.原地分);
            Assert.Equal(50, 项.低血据点分);
        });
        Assert.Equal(
            状态.随机数.随机消耗序号,
            Assert.IsType<随机数状态>(结果.评分后随机数).随机消耗序号);
    }

    [Fact]
    [Trait("类别", "真实模组")]
    public void 禁咒单位不进入敌方招式评分也不消费招式随机数()
    {
        var 模组 = 打开真实模组包();
        var 行动者 = 建立单位(
            35, 3, 战场阵营.敌军, new 坐标(0, 0), "原脚本方针3", 2) with
        {
            MP = 100,
            剧情已学招式号 = [9],
            临时状态 = [new 命名整数状态("异常状态位", 0x04)],
        };
        var 目标 = 建立单位(
            0, 0, 战场阵营.我军, new 坐标(1, 0), "原脚本方针1", 0);
        var 地图 = 建立全一点地形地图(模组, 行动者, 2);
        var 状态 = 建立主动规划状态(模组, 地图, [目标, 行动者], 扫描遍次: 0);

        var 结果 = new 第一阶段敌方行动选择(模组, 地图).选择(状态, 行动者);

        Assert.NotEqual(玩家战斗动作类型.招式, 结果.动作类型);
        Assert.Null(结果.招式号);
        Assert.DoesNotContain(
            Assert.IsType<敌方行动诊断>(结果.诊断).动作候选,
            项 => 项.动作类型 == 玩家战斗动作类型.招式);
        Assert.Equal(
            状态.随机数.随机消耗序号,
            Assert.IsType<随机数状态>(结果.评分后随机数).随机消耗序号);
    }

    [Fact]
    [Trait("类别", "真实模组")]
    public void 第二扫描遍次会在原地首评后执行第二遍正式评分()
    {
        var 模组 = 打开真实模组包();
        var 行动者 = 建立单位(
            35, 3, 战场阵营.敌军, new 坐标(0, 0), "原脚本方针1", 2);
        var 同方活动单位 = 建立单位(
            36, 4, 战场阵营.敌军, new 坐标(1, 0), "原脚本方针1", 2);
        var 地图 = 建立全一点地形地图(模组, 行动者, 3);
        var 第一遍状态 = 建立主动规划状态(
            模组,
            地图,
            [行动者, 同方活动单位],
            扫描遍次: 0);
        var 第二遍状态 = 第一遍状态 with
        {
            战场 = 第一遍状态.战场 with
            {
                敌方行动调度 = 第一遍状态.战场.敌方行动调度 with { 扫描遍次 = 1 },
            },
        };
        var AI = new 第一阶段敌方行动选择(模组, 地图);

        var 首次 = AI.选择(第一遍状态, 行动者);
        var 第二次 = AI.选择(第二遍状态, 行动者);

        Assert.Equal(1, Assert.IsType<敌方行动诊断>(首次.诊断).评分遍数);
        Assert.Equal(2, Assert.IsType<敌方行动诊断>(第二次.诊断).评分遍数);
    }

    [Fact]
    [Trait("类别", "真实模组")]
    public void 远处目标的导航中心是本回合沿真实路线能推进到的格子()
    {
        var 模组 = 打开真实模组包();
        var 行动者 = 建立单位(
            35, 3, 战场阵营.敌军, new 坐标(0, 0), "原脚本方针1", 2) with
        {
            辅助号 = 153,
        };
        var 移动力 = new 第一阶段移动规则(模组).取得最终移动力(行动者);
        var 目标X = 移动力 + 3;
        var 目标 = 建立单位(
            0, 0, 战场阵营.我军, new 坐标(目标X, 0), "原脚本方针1", 0);
        var 地图 = 建立全一点地形地图(模组, 行动者, 目标X + 1);
        var 状态 = 建立主动规划状态(模组, 地图, [目标, 行动者], 扫描遍次: 0);

        var 选择 = new 第一阶段敌方行动选择(模组, 地图).选择(状态, 行动者);

        var 诊断 = Assert.IsType<敌方行动诊断>(选择.诊断);
        Assert.Equal(new 坐标(移动力, 0), 诊断.导航目标);
        Assert.Equal(10, 诊断.导航中心分);
        Assert.Equal(new 坐标(移动力, 0), 选择.落点);
    }

    [Fact]
    [Trait("类别", "真实模组")]
    public void 第二遍正式评分从第一遍推进后的随机状态继续消费()
    {
        var 模组 = 打开真实模组包();
        var 行动者 = 建立单位(
            35, 3, 战场阵营.敌军, new 坐标(1, 0), "原脚本方针1", 2) with
        {
            原版AI分类 = 1,
            MP = 100,
            剧情已学招式号 = [9],
        };
        var 目标 = 建立单位(
            0, 0, 战场阵营.我军, new 坐标(2, 0), "原脚本方针1", 0) with
        {
            职业号 = 6,
        };
        var 地图 = 建立全一点地形地图(模组, 行动者, 4);
        var 第一遍状态 = 建立主动规划状态(
            模组,
            地图,
            [目标, 行动者],
            扫描遍次: 0);
        var 第二遍状态 = 第一遍状态 with
        {
            战场 = 第一遍状态.战场 with
            {
                敌方行动调度 = 第一遍状态.战场.敌方行动调度 with { 扫描遍次 = 1 },
            },
        };
        var AI = new 第一阶段敌方行动选择(模组, 地图);

        var 首次 = AI.选择(第一遍状态, 行动者);
        var 第二次 = AI.选择(第二遍状态, 行动者);

        var 首次消耗 = Assert.IsType<随机数状态>(首次.评分后随机数).随机消耗序号;
        var 第二次消耗 = Assert.IsType<随机数状态>(第二次.评分后随机数).随机消耗序号;
        Assert.True(首次消耗 > 0);
        Assert.Equal(首次消耗 * 2, 第二次消耗);
        Assert.Equal(2, Assert.IsType<敌方行动诊断>(第二次.诊断).评分遍数);
    }

    [Fact]
    [Trait("类别", "真实模组")]
    public void 原版分类二全零分时保留目的地FF中间态()
    {
        var 模组 = 打开真实模组包();
        var 行动者 = 建立单位(
            35, 3, 战场阵营.敌军, new 坐标(0, 0), "原脚本方针2", 2) with
        {
            原版AI分类 = 2,
            原版行动状态位 = 0x80,
        };
        var 目标 = 建立单位(
            0, 0, 战场阵营.我军, new 坐标(1, 0), "原脚本方针1", 0);
        var 地图 = 建立全一点地形地图(模组, 行动者, 2);
        var 状态 = 建立主动规划状态(模组, 地图, [目标, 行动者], 扫描遍次: 0);

        var 结果 = new 第一阶段敌方行动选择(模组, 地图).选择(状态, 行动者);

        Assert.False(结果.原版最佳结果已写回);
        Assert.Equal(行动者.坐标, 结果.落点);
        Assert.Equal(玩家战斗动作类型.待命, 结果.动作类型);
        Assert.All(Assert.IsType<原版敌方评分现场>(结果.评分现场).累计评分平面, 分 => Assert.Equal(0, 分));
    }

    [Fact]
    [Trait("类别", "真实模组")]
    public void 普通攻击目标平面的重叠格保留后扫到的较大记录号()
    {
        var 模组 = 打开真实模组包();
        var 行动者 = 建立单位(
            35, 3, 战场阵营.敌军, new 坐标(1, 0), "原脚本方针2", 2) with
        {
            原版AI分类 = 2,
        };
        var 目标零 = 建立单位(
            0, 0, 战场阵营.我军, new 坐标(0, 0), "原脚本方针1", 0);
        var 目标二 = 建立单位(
            2, 2, 战场阵营.我军, new 坐标(2, 0), "原脚本方针1", 0);
        var 地图 = 建立全一点地形地图(模组, 行动者, 3);
        var 状态 = 建立主动规划状态(模组, 地图, [目标二, 行动者, 目标零], 扫描遍次: 0);

        var 结果 = new 第一阶段敌方行动选择(模组, 地图).选择(状态, 行动者);

        var 现场 = Assert.IsType<原版敌方评分现场>(结果.评分现场);
        Assert.Equal(2, 现场.普通攻击门平面[1]);
    }

    private static 战场单位状态 建立单位(
        int 记录号,
        int 静态人物号,
        战场阵营 阵营,
        坐标 坐标,
        string AI方针,
        byte 原版阵营分类) =>
        new(
            记录号,
            静态人物号,
            阵营,
            坐标,
            0,
            true,
            999,
            0,
            true,
            0,
            1,
            -1,
            -1,
            -1,
            AI方针,
            null,
            null,
            0,
            0,
            0,
            [],
            原版活动类型: 2,
            原版阵营分类: 原版阵营分类);

    private static 第一阶段战场地图 建立全一点地形地图(
        只读模组包 模组,
        战场单位状态 行动者,
        int 宽)
    {
        var 移动消耗 = new 第一阶段移动规则(模组).取得地形移动消耗(行动者);
        var 一点地形 = Enumerable.Range(0, 移动消耗.Count)
            .First(编号 => 移动消耗[编号] == 1);
        return new 第一阶段战场地图(
            宽,
            1,
            Enumerable.Repeat((byte)一点地形, 宽).ToArray());
    }

    private static 游戏状态 建立主动规划状态(
        只读模组包 模组,
        第一阶段战场地图 地图,
        IReadOnlyList<战场单位状态> 单位,
        int 扫描遍次)
    {
        var 占用表 = 原版战场占用表规则.建立空表();
        foreach (var 当前 in 单位)
        {
            占用表 = 原版战场占用表规则.写入(
                占用表,
                地图.宽,
                地图.高,
                当前.坐标,
                当前.记录号,
                当前.原版活动类型);
        }
        var 状态 = 新游戏状态工厂.建立(
            模组,
            Guid.Parse("87777777-7777-7777-7777-777777777777"),
            new DateTimeOffset(2026, 8, 8, 17, 0, 0, TimeSpan.Zero));
        return 状态 with
        {
            战场 = 状态.战场 with
            {
                进行中 = true,
                单位 = 单位,
                原版地图占用表 = 占用表,
                敌方行动调度 = new 敌方行动调度状态(true, 0, false, 扫描遍次),
                临时全局值 = [new 命名整数状态("天气类别", 0)],
            },
            随机数 = 状态.随机数 with { 全局随机状态 = 123, 随机消耗序号 = 0 },
        };
    }

    private static 第一阶段战场地图 建立预算边界地图(
        只读模组包 模组,
        战场单位状态 行动者,
        int 累计代价,
        int 高)
    {
        const int 宽 = 129;
        var 移动消耗 = new 第一阶段移动规则(模组).取得地形移动消耗(行动者);
        var 一点地形 = Enumerable.Range(0, 移动消耗.Count)
            .First(编号 => 移动消耗[编号] == 1);
        var 两点地形 = Enumerable.Range(0, 移动消耗.Count)
            .First(编号 => 移动消耗[编号] == 2);
        var 地形 = Enumerable.Repeat((byte)两点地形, 宽 * 高).ToArray();
        if (累计代价 == 255)
        {
            for (var y = 0; y < 高; y += 1)
            {
                地形[y * 宽 + 128] = checked((byte)一点地形);
            }
        }
        else
        {
            ArgumentOutOfRangeException.ThrowIfNotEqual(累计代价, 256);
        }

        return new 第一阶段战场地图(宽, 高, 地形);
    }

    private static 只读模组包 打开真实模组包()
    {
        var 路径 = Environment.GetEnvironmentVariable("E5_TEST_PACKAGE_DIR");
        if (string.IsNullOrWhiteSpace(路径))
        {
            throw new InvalidOperationException(
                "未设置E5_TEST_PACKAGE_DIR，真实模组测试没有执行。");
        }

        return 只读模组包.打开(路径);
    }
}
