using System.Security.Cryptography;
using 引擎.核心.存档;
using 引擎.核心.模组;
using 引擎.核心.状态;
using 引擎.数据.当前版本;
using 引擎.数据.模组包;
using 引擎.战斗;
using 引擎.表现.MonoGame;

namespace 引擎.基础测试;

/// <summary>
/// 0x00411221职业绝技分派的正式动作入口回归。
/// 这里只借用真实MOD中已配置的5号昂扬和7号混天功，不在测试侧增加职业表
/// 或结算入口；目标表、两段恢复、随机账本均须由战斗控制器正式动作链产生。
/// </summary>
public sealed class 原版职业绝技分派测试
{
    [Fact]
    [Trait("类别", "真实模组")]
    public void 昂扬原始阵营小于二只命中模板六原生格序且公共收尾在成长后扣SP()
    {
        var 模组 = 打开真实模组包();
        var 职业号 = 取得职业号(模组, 5);
        var 行动者 = 建立单位(50, 0, 职业号, new 坐标(10, 10), 0, 100) with
        {
            等级 = 10,
            经验 = 140,
            武器号 = 0,
            武器等级 = 1,
            武器经验 = 98,
        };
        // 模板6原生写格顺序依次是左上、左下、右上、右下、上、下、左、右、距离二轴向。
        // 记录号特意不按该顺序排列，避免“按记录号排序”冒充原生格序。
        var 左上 = 建立单位(91, 1, 职业号, new 坐标(9, 9), 1, 0) with
        {
            等级 = 20,
            临时状态 = [new 命名整数状态("异常状态位", 0), new 命名整数状态("能力档:2", 0)],
        };
        var 左下 = 建立单位(12, 2, 职业号, new 坐标(9, 11), 1, 0) with
        {
            临时状态 = [new 命名整数状态("异常状态位", 0), new 命名整数状态("能力档:2", 0)],
        };
        var 右上 = 建立单位(73, 3, 职业号, new 坐标(11, 9), 1, 0) with
        {
            临时状态 = [new 命名整数状态("异常状态位", 0), new 命名整数状态("能力档:2", 0)],
        };
        var 范围外 = 建立单位(6, 4, 职业号, new 坐标(13, 10), 1, 0);
        var 状态 = 建立职业绝技状态(模组, [行动者, 左下, 范围外, 右上, 左上]);
        var 控制器 = new 第一阶段战斗控制器(模组, 状态.战场.地图号);

        var 结果 = 控制器.执行玩家动作(
            状态,
            new 玩家战斗动作(行动者.记录号, 行动者.坐标, 玩家战斗动作类型.绝技, 绝技号: 5));

        var 表现 = Assert.Single(结果.战场.表现事件);
        Assert.Equal(
            [行动者.记录号, 左上.记录号, 左下.记录号, 右上.记录号],
            全部表现目标(表现).Select(项 => 项.记录号).ToArray());
        Assert.Equal(6, 读取临时值(取得单位(结果, 行动者.记录号), "能力档:2"));
        Assert.Equal(3, 读取临时值(取得单位(结果, 左上.记录号), "能力档:2"));
        Assert.Equal(3, 读取临时值(取得单位(结果, 左下.记录号), "能力档:2"));
        Assert.Equal(3, 读取临时值(取得单位(结果, 右上.记录号), "能力档:2"));
        Assert.Equal(0, 读取临时值(取得单位(结果, 范围外.记录号), "能力档:2"));

        var 结算后行动者 = 取得单位(结果, 行动者.记录号);
        Assert.Equal((11, 40), (结算后行动者.等级, 结算后行动者.经验));
        Assert.Equal((2, 1), (结算后行动者.武器等级, 结算后行动者.武器经验));
        Assert.Equal(0, 结算后行动者.SP);
        Assert.Equal(0, 表现.攻击者结算后?.SP);
        Assert.Equal(状态.随机数.随机消耗序号, 结果.随机数.随机消耗序号);
        Assert.Equal(状态.随机数.全局随机状态, 结果.随机数.全局随机状态);
    }

    [Fact]
    [Trait("类别", "真实模组")]
    public void 混天功原始阵营大于等于二按模板十全图两轮恢复清DWORD异常且第二轮不额外消费随机()
    {
        var 模组 = 打开真实模组包();
        var 职业号 = 取得职业号(模组, 7);
        var 行动者 = 建立单位(50, 0, 职业号, new 坐标(10, 10), 2, 100);
        // 模板10按全图Y、X顺序枚举；同方技能允许施术者，因此中心格按自然位置进入目标表。
        var 上方 = 建立单位(70, 1, 职业号, new 坐标(11, 9), 2, 0) with
        {
            HP = 1,
            MP = 0,
            临时状态 = [new 命名整数状态("异常状态位", unchecked((int)0xA5A5001E))],
        };
        var 左方 = 建立单位(80, 2, 职业号, new 坐标(9, 10), 2, 0) with
        {
            HP = 1,
            MP = 0,
            临时状态 = [new 命名整数状态("异常状态位", unchecked((int)0xC3000004))],
        };
        var 下方 = 建立单位(60, 3, 职业号, new 坐标(12, 11), 2, 0) with
        {
            HP = 1,
            MP = 0,
            临时状态 = [new 命名整数状态("异常状态位", unchecked((int)0x80000010))],
        };
        var 状态 = 建立职业绝技状态(模组, [行动者, 下方, 左方, 上方]);
        var 控制器 = new 第一阶段战斗控制器(模组, 状态.战场.地图号);
        var 第一轮随机预期 = 取得混天功第一轮随机预期(
            模组,
            状态,
            行动者,
            [上方, 左方, 行动者, 下方]);

        var 结果 = 控制器.执行玩家动作(
            状态,
            new 玩家战斗动作(行动者.记录号, 行动者.坐标, 玩家战斗动作类型.绝技, 绝技号: 7));

        var 表现 = Assert.Single(结果.战场.表现事件);
        Assert.Equal(
            [上方.记录号, 左方.记录号, 行动者.记录号, 下方.记录号],
            全部表现目标(表现).Select(项 => 项.记录号).ToArray());
        foreach (var 原目标 in new[] { 上方, 左方, 下方 })
        {
            var 目标 = 取得单位(结果, 原目标.记录号);
            var 最大MP = new 当前版本特殊效果规则(模组).计算最大MP(
                原目标,
                状态.队伍与人物.人物.Single(项 => 项.静态人物号 == 原目标.静态人物号));
            Assert.True(目标.HP > 原目标.HP);
            Assert.Equal(0, 读取临时值(目标, "异常状态位"));
            Assert.Equal(Math.Min(最大MP, 原目标.MP + 最大MP / 2), 目标.MP);
            // 原版单位+0x1D是第5项临时能力档，不是全局0x501B00的二次行动标记。
            Assert.Equal(6, 读取临时值(目标, "能力档:5"));
            Assert.Equal(原目标.原版二次行动阶段标记, 目标.原版二次行动阶段标记);
        }

        Assert.Equal(6, 读取临时值(取得单位(结果, 行动者.记录号), "能力档:5"));

        Assert.Equal(0, 取得单位(结果, 行动者.记录号).SP);
        var 第一轮消耗 = 第一轮随机预期.随机消耗序号 - 状态.随机数.随机消耗序号;
        Assert.InRange(第一轮消耗, 4, 8);
        Assert.Equal(第一轮随机预期.随机消耗序号, 结果.随机数.随机消耗序号);
        Assert.Equal(第一轮随机预期.全局随机状态, 结果.随机数.全局随机状态);
        Assert.Equal(第一轮随机预期.我方表位置, 结果.随机数.我方表位置);
        Assert.Equal(第一轮随机预期.敌方表位置, 结果.随机数.敌方表位置);
    }

    [Fact]
    [Trait("类别", "真实模组")]
    public void 模板目标排除零HP且公共成长只把无符号分类零一当成同方()
    {
        var 模组 = 打开真实模组包();
        var 职业号 = 取得职业号(模组, 5);

        游戏状态 执行(int 异常分类目标等级)
        {
            var 行动者 = 建立单位(50, 0, 职业号, new 坐标(10, 10), 0, 100) with
            {
                等级 = 10,
                经验 = 0,
            };
            var 异常分类目标 = 建立单位(51, 1, 职业号, new 坐标(9, 9), 0x80, 0) with
            {
                等级 = 异常分类目标等级,
                临时状态 = [new 命名整数状态("异常状态位", 0), new 命名整数状态("能力档:2", 0)],
            };
            var 零HP目标 = 建立单位(52, 2, 职业号, new 坐标(9, 11), 1, 0) with
            {
                HP = 0,
                临时状态 = [new 命名整数状态("异常状态位", 0), new 命名整数状态("能力档:2", 0)],
            };
            var 状态 = 建立职业绝技状态(模组, [行动者, 异常分类目标, 零HP目标]);
            return new 第一阶段战斗控制器(模组, 状态.战场.地图号).执行玩家动作(
                状态,
                new 玩家战斗动作(行动者.记录号, 行动者.坐标, 玩家战斗动作类型.绝技, 绝技号: 5));
        }

        var 低等级结果 = 执行(1);
        var 高等级结果 = 执行(99);
        var 低等级表现 = Assert.Single(低等级结果.战场.表现事件);

        Assert.Equal([50, 51], 全部表现目标(低等级表现).Select(项 => 项.记录号).ToArray());
        Assert.Equal(3, 读取临时值(取得单位(低等级结果, 51), "能力档:2"));
        Assert.Equal(0, 读取临时值(取得单位(低等级结果, 52), "能力档:2"));
        Assert.Equal(
            (取得单位(低等级结果, 50).等级, 取得单位(低等级结果, 50).经验),
            (取得单位(高等级结果, 50).等级, 取得单位(高等级结果, 50).经验));
    }

    [Fact]
    [Trait("类别", "真实模组")]
    public void 四号全图目标按施术者signed分类和raw大于五归一并保留Y和X顺序()
    {
        var 模组 = 打开真实模组包();
        var 职业号 = 取得职业号(模组, 5);
        var (地图宽, 地图高) = 模组.取得战场地图尺寸(0);

        // signed BYTE>=2走mode4，raw 6/0x80/0xFF先归一为0，
        // raw2归一仍为2而不命中；HP为0也必须保留（四号没有HP门）。
        var 高分类单位 = new[]
        {
            建立单位(50, 0, 职业号, new 坐标(10, 10), 2, 100),
            建立单位(6, 1, 职业号, new 坐标(1, 1), 6, 0) with { HP = 0 },
            建立单位(7, 2, 职业号, new 坐标(2, 1), 0x80, 0),
            建立单位(8, 3, 职业号, new 坐标(3, 1), 0xFF, 0),
            建立单位(9, 4, 职业号, new 坐标(4, 1), 2, 0),
        };
        var 高分类状态 = 建立职业绝技状态(模组, 高分类单位);
        var 高分类目标 = 原版职业绝技规则.建立四号全图目标位置(
            高分类状态.战场.单位,
            0,
            高分类状态.战场.原版地图占用表,
            地图宽,
            地图高);
        var 高分类预期 = new[] { 6, 7, 8 };
        Assert.Equal(
            高分类预期,
            高分类目标.Select(位置 => 高分类状态.战场.单位[位置].记录号).ToArray());

        // signed BYTE<2只走mode2，严格只取归一分类2；raw6等归一0不命中。
        var 低分类单位 = new[]
        {
            建立单位(51, 10, 职业号, new 坐标(10, 10), 1, 100),
            建立单位(2, 11, 职业号, new 坐标(1, 1), 2, 0),
            建立单位(6, 12, 职业号, new 坐标(2, 1), 6, 0),
            建立单位(0, 13, 职业号, new 坐标(3, 1), 0, 0),
        };
        var 低分类状态 = 建立职业绝技状态(模组, 低分类单位);
        var 低分类目标 = 原版职业绝技规则.建立四号全图目标位置(
            低分类状态.战场.单位,
            0,
            低分类状态.战场.原版地图占用表,
            地图宽,
            地图高);
        var 低分类预期 = new[] { 2 };
        Assert.Equal(
            低分类预期,
            低分类目标.Select(位置 => 低分类状态.战场.单位[位置].记录号).ToArray());
    }

    [Fact]
    public void 兵种系四十按原版非零且非一分支同时改变外功和内功档()
    {
        var 单位 = 建立单位(50, 0, 80, new 坐标(10, 10), 0, 100) with
        {
            临时状态 =
            [
                new 命名整数状态("能力档:0", 0),
                new 命名整数状态("能力档:2", 4),
            ],
        };

        var 上升 = 第一阶段战斗控制器.跃迁职业进攻能力档(单位, true);
        var 下降 = 第一阶段战斗控制器.跃迁职业进攻能力档(单位, false);

        Assert.Equal(3, 读取临时值(上升, "能力档:0"));
        Assert.Equal(6, 读取临时值(上升, "能力档:2"));
        Assert.Equal(0, 读取临时值(下降, "能力档:0"));
        Assert.Equal(3, 读取临时值(下降, "能力档:2"));
    }

    [Theory]
    [InlineData(0, true, true)]
    [InlineData(1, true, true)]
    [InlineData(2, true, false)]
    [InlineData(2, false, true)]
    [InlineData(3, false, true)]
    [InlineData(0x80, false, false)]
    [InlineData(0xFF, false, false)]
    public void 职业绝技成长筛选保留原版友方无符号与敌方有符号比较差异(
        byte 原版阵营分类,
        bool 接受低分类,
        bool 预期) =>
        Assert.Equal(
            预期,
            第一阶段战斗控制器.职业绝技成长目标匹配(原版阵营分类, 接受低分类));

    [Fact]
    [Trait("类别", "真实模组")]
    public void 职业绝技禁用门直接读取全局整数变量四零八七低字节()
    {
        var 模组 = 打开真实模组包();
        var 职业号 = 取得职业号(模组, 5);
        var 行动者 = 建立单位(50, 0, 职业号, new 坐标(10, 10), 0, 100);
        var 基础状态 = 建立职业绝技状态(模组, [行动者]);
        var 禁用状态 = 写全局整数变量(基础状态, 4087, 1);
        var 高字节状态 = 写全局整数变量(基础状态, 4087, 0x100);

        Assert.False(当前版本绝技基础规则.职业绝技被禁用(基础状态));
        Assert.True(当前版本绝技基础规则.职业绝技被禁用(禁用状态));
        Assert.False(当前版本绝技基础规则.职业绝技被禁用(高字节状态));

        Assert.Throws<InvalidOperationException>(() =>
            new 第一阶段战斗控制器(模组, 0).执行玩家动作(
                禁用状态,
                new 玩家战斗动作(行动者.记录号, 行动者.坐标, 玩家战斗动作类型.绝技, 绝技号: 5)));
        var 高字节结果 = new 第一阶段战斗控制器(模组, 0).执行玩家动作(
            高字节状态,
            new 玩家战斗动作(行动者.记录号, 行动者.坐标, 玩家战斗动作类型.绝技, 绝技号: 5));
        Assert.Equal(0, 取得单位(高字节结果, 行动者.记录号).SP);
    }

    [Fact]
    public void 敌向职业绝技目标表不含施术者时资料队列仍追加施术者公共变化()
    {
        var 攻击者 = 建立单位(50, 0, 80, new 坐标(10, 10), 2, 100);
        var 攻击者结算后 = 攻击者 with { SP = 0 };
        var 目标 = 建立单位(51, 1, 80, new 坐标(11, 10), 0, 0);
        var 事件 = new 战斗表现事件状态(
            1,
            普通攻击表现类别.主动攻击,
            0,
            攻击者,
            目标,
            目标,
            true,
            false,
            0,
            0,
            目标.HP,
            目标.MP,
            类型: 战斗表现事件类型.绝技,
            攻击者结算后: 攻击者结算后,
            绝技号: 6,
            是职业绝技: true);

        Assert.Equal(
            [战场界面画面工厂.攻击者资料目标索引],
            兼容引擎游戏.计算战斗表现资料目标索引(事件));
    }

    [Fact]
    [Trait("类别", "真实模组")]
    public void 自目标职业绝技按效果成长未扣SP最终扣SP三个时点冻结()
    {
        var 模组 = 打开真实模组包();
        var 职业号 = 取得职业号(模组, 5);
        var 行动者 = 建立单位(50, 0, 职业号, new 坐标(10, 10), 0, 100) with
        {
            等级 = 10,
            经验 = 0,
            武器号 = 0,
            武器经验 = 0,
            临时状态 =
            [
                new 命名整数状态("异常状态位", 0),
                new 命名整数状态("能力档:0", 0),
                new 命名整数状态("能力档:2", 0),
            ],
        };
        var 状态 = 建立职业绝技状态(模组, [行动者]);
        var 结果 = new 第一阶段战斗控制器(模组, 状态.战场.地图号).执行玩家动作(
            状态,
            new 玩家战斗动作(行动者.记录号, 行动者.坐标, 玩家战斗动作类型.绝技, 绝技号: 5));

        var 事件 = Assert.Single(结果.战场.表现事件);
        var 效果时点 = Assert.Single(事件.职业绝技目标效果!);
        var 成长未扣SP时点 = Assert.IsType<战场单位状态>(事件.职业绝技施术者资料结算后);
        var 最终时点 = Assert.IsType<战场单位状态>(事件.攻击者结算后);

        // 目标效果已出现，但公共成长尚未进入效果快照；自目标不能因同一记录
        // 被提前覆盖而在效果阶段泄漏经验或SP。
        Assert.Equal(3, 读取临时值(效果时点.效果结算后!, "能力档:2"));
        Assert.Equal(0, 效果时点.效果结算后!.经验);
        Assert.Equal(100, 效果时点.效果结算后!.SP);

        Assert.Equal(10, 成长未扣SP时点.经验);
        Assert.Equal(3, 成长未扣SP时点.武器经验);
        Assert.Equal(100, 成长未扣SP时点.SP);
        Assert.Equal(0, 最终时点.SP);
        Assert.Equal(0, 取得单位(结果, 行动者.记录号).SP);
    }

    [Theory]
    [InlineData(0, true)]
    [InlineData(2, false)]
    [Trait("类别", "真实模组")]
    public void 正式职业动作把朝向二和SE6条件冻结到表现事件(
        int 施术前朝向,
        bool 预期播放SE6)
    {
        var 模组 = 打开真实模组包();
        var 职业号 = 取得职业号(模组, 5);
        var 行动者 = 建立单位(50, 0, 职业号, new 坐标(10, 10), 0, 100) with
        {
            朝向 = 施术前朝向,
            临时状态 =
            [
                new 命名整数状态("异常状态位", 0),
                new 命名整数状态("能力档:0", 0),
                new 命名整数状态("能力档:2", 0),
            ],
        };
        var 状态 = 建立职业绝技状态(模组, [行动者]);
        var 结果 = new 第一阶段战斗控制器(模组, 状态.战场.地图号).执行玩家动作(
            状态,
            new 玩家战斗动作(行动者.记录号, 行动者.坐标, 玩家战斗动作类型.绝技, 绝技号: 5));

        var 事件 = Assert.Single(结果.战场.表现事件);
        Assert.Equal(施术前朝向, 事件.攻击者.朝向);
        Assert.Equal(预期播放SE6, 事件.职业绝技应播放SE6);
        Assert.Equal(2, Assert.Single(事件.职业绝技目标效果!).效果结算后!.朝向);
        Assert.Equal(2, 事件.职业绝技施术者资料结算后!.朝向);
        Assert.Equal(2, 事件.攻击者结算后!.朝向);
        Assert.Equal(2, 取得单位(结果, 行动者.记录号).朝向);
    }

    [Fact]
    [Trait("类别", "真实模组")]
    public void 非队伍友军职业成长同步战场镜像和长期人物并在存档后保留()
    {
        var 模组 = 打开真实模组包();
        var 职业号 = 取得职业号(模组, 5);
        const int 静态人物号 = 20;
        var 非队伍友军 = 建立单位(50, 静态人物号, 职业号, new 坐标(10, 10), 0, 100) with
        {
            等级 = 10,
            经验 = 0,
            武器号 = 0,
            武器经验 = 0,
        };
        var 高等级同方 = 建立单位(51, 21, 职业号, new 坐标(9, 9), 1, 0) with { 等级 = 20 };
        var 状态 = 建立职业绝技状态(模组, [非队伍友军, 高等级同方]);
        状态 = 状态 with
        {
            战场 = 状态.战场 with
            {
                临时全局值 = 状态.战场.临时全局值
                    .Where(项 => 项.名称 != "天气类别")
                    .Append(new 命名整数状态("天气类别", 0))
                    .ToArray(),
            },
        };
        Assert.Equal(
            0,
            Assert.Single(状态.战场.临时全局值, 项 => 项.名称 == "天气类别").值);
        Assert.DoesNotContain(静态人物号, 状态.队伍与人物.当前队伍人物号);

        游戏状态? 保存动作后 = new 第一阶段战斗控制器(模组, 状态.战场.地图号).执行玩家动作(
            状态,
            new 玩家战斗动作(非队伍友军.记录号, 非队伍友军.坐标, 玩家战斗动作类型.绝技, 绝技号: 5));

        var 战场行动者 = 取得单位(保存动作后, 非队伍友军.记录号);
        var 长期人物 = 保存动作后.队伍与人物.人物[静态人物号];
        Assert.Equal((10, 50, 1, 3), (
            战场行动者.等级,
            战场行动者.经验,
            战场行动者.武器等级,
            战场行动者.武器经验));
        Assert.Equal((战场行动者.等级, 战场行动者.经验), (长期人物.等级, 长期人物.经验));
        Assert.Equal((战场行动者.武器等级, 战场行动者.武器经验), (
            长期人物.武器.等级,
            长期人物.武器.经验));

        var 期望快照 = 模组包Json.反序列化<游戏状态>(模组包Json.序列化(保存动作后));
        var 写出前对象 = new WeakReference<游戏状态>(保存动作后);
        var (存档文件, 临时目录) = 正式写出职业绝技成长状态(保存动作后, 模组);
        保存动作后 = null;
        游戏状态 回读;
        try
        {
            回读 = 正式读取职业绝技成长状态(存档文件, 模组);
        }
        finally
        {
            清理职业绝技成长存档目录(临时目录);
        }
        if (写出前对象.TryGetTarget(out var 写出前状态))
        {
            Assert.NotSame(写出前状态, 回读);
        }
        Assert.False(
            写出前对象.TryGetTarget(out var 弱引用目标)
                && ReferenceEquals(弱引用目标, 回读));
        Assert.True(游戏状态比较器.比较(期望快照, 回读).完全一致);

        var 期望战场行动者 = 取得单位(期望快照, 非队伍友军.记录号);
        var 期望人物 = 期望快照.队伍与人物.人物[静态人物号];
        var 回读战场行动者 = 取得单位(回读, 非队伍友军.记录号);
        var 回读人物 = 回读.队伍与人物.人物[静态人物号];
        Assert.Equal(
            模组包Json.序列化(期望战场行动者),
            模组包Json.序列化(回读战场行动者));
        Assert.Equal(
            模组包Json.序列化(期望人物),
            模组包Json.序列化(回读人物));
        Assert.Equal(
            模组包Json.序列化(期望快照.随机数),
            模组包Json.序列化(回读.随机数));
        Assert.Equal((期望人物.等级, 期望人物.经验), (回读人物.等级, 回读人物.经验));
        Assert.Equal((期望人物.武器.等级, 期望人物.武器.经验), (
            回读人物.武器.等级,
            回读人物.武器.经验));
    }

    [Fact]
    [Trait("类别", "真实模组")]
    public void DATA六十七号控制参数经正式职业动作决定成长且成长计算不改随机完整快照()
    {
        var 原模组目录 = 取得真实模组目录();
        var 测试模组目录 = Path.Combine(
            取得测试产物根(),
            $"曹操传兼容引擎职业绝技控制参数测试-{Guid.NewGuid():N}");
        复制目录(原模组目录, 测试模组目录);
        try
        {
            foreach (var (控制参数, 预期人物经验, 预期武器经验) in new[]
                     {
                         (0, 50, 3),
                         (1, 50, 3),
                         (2, 20, 3),
                         (3, 0, 0),
                         (0x80, 0, 0),
                         (0xFF, 0, 0),
                     })
            {
                var 模组 = 写入DATA六十七号控制参数(测试模组目录, unchecked((byte)控制参数));
                var 职业号 = 取得职业号(模组, 5);
                var 行动者 = 建立单位(50, 0, 职业号, new 坐标(10, 10), 0, 100) with
                {
                    等级 = 10,
                    经验 = 0,
                    武器号 = 0,
                    武器等级 = 1,
                    武器经验 = 0,
                };
                var 高等级同方 = 建立单位(51, 1, 职业号, new 坐标(9, 9), 1, 0) with
                {
                    等级 = 20,
                };
                var 状态 = 建立职业绝技状态(模组, [行动者, 高等级同方]);

                var 结果 = new 第一阶段战斗控制器(模组, 状态.战场.地图号).执行玩家动作(
                    状态,
                    new 玩家战斗动作(
                        行动者.记录号,
                        行动者.坐标,
                        玩家战斗动作类型.绝技,
                        绝技号: 5));

                var 结算后 = 取得单位(结果, 行动者.记录号);
                Assert.Equal((预期人物经验, 预期武器经验), (结算后.经验, 结算后.武器经验));
                Assert.Equal((预期人物经验, 预期武器经验), (
                    结果.队伍与人物.人物[行动者.静态人物号].经验,
                    结果.队伍与人物.人物[行动者.静态人物号].武器.经验));
                断言职业成长未消费随机(状态.随机数, 结果.随机数);
            }
        }
        finally
        {
            安全删除复制模组目录(测试模组目录);
        }
    }

    [Fact]
    [Trait("类别", "真实模组")]
    public void 八号读取DATA三十七号而五号仍读取六十七号控制行()
    {
        var 原模组目录 = 取得真实模组目录();
        var 测试模组目录 = Path.Combine(
            取得测试产物根(),
            $"曹操传兼容引擎职业绝技控制行选择测试-{Guid.NewGuid():N}");
        复制目录(原模组目录, 测试模组目录);
        try
        {
            var 模组 = 写入DATA招式控制参数(
                测试模组目录,
                0x25,
                2);
            模组 = 写入DATA招式控制参数(
                测试模组目录,
                0x43,
                1);

            Assert.Equal(
                2,
                当前版本绝技基础规则.读取职业绝技成长控制参数(模组, 8));
            Assert.Equal(
                1,
                当前版本绝技基础规则.读取职业绝技成长控制参数(模组, 5));
        }
        finally
        {
            安全删除复制模组目录(测试模组目录);
        }
    }

    [Fact]
    [Trait("类别", "真实模组")]
    public void 原版分类敌军的AI分类七职业成长写回战场和长期人物()
    {
        var 模组 = 打开真实模组包();
        var 职业号 = 取得职业号(模组, 5);

        (游戏状态 结果, 人物运行状态 施术前长期人物) 执行敌军职业绝技(int 静态人物号, byte AI分类)
        {
            var 敌军施术者 = 建立单位(35, 静态人物号, 职业号, new 坐标(10, 10), 2, 100) with
            {
                原版AI分类 = AI分类,
                等级 = 10,
                经验 = 0,
                武器号 = 0,
                武器经验 = 0,
                AI方针 = "原脚本方针3",
            };
            var 高等级敌军 = 建立单位(36, 静态人物号 + 1, 职业号, new 坐标(9, 9), 2, 0) with
            {
                等级 = 20,
                AI方针 = "原脚本方针3",
            };
            var 我军目标 = 建立单位(0, 0, 职业号, new 坐标(11, 10), 0, 0);
            var 基础状态 = 建立职业绝技状态(模组, [敌军施术者, 高等级敌军, 我军目标]);
            var 入口 = 基础状态 with
            {
                战场 = 基础状态.战场 with
                {
                    临时全局值 = 基础状态.战场.临时全局值
                        .Append(new 命名整数状态("天气类别", 0))
                        .ToArray(),
                },
            };

            var 结果 = new 第一阶段战斗控制器(模组, 入口.战场.地图号).执行玩家动作(
                入口,
                new 玩家战斗动作(
                    敌军施术者.记录号,
                    敌军施术者.坐标,
                    玩家战斗动作类型.绝技,
                    绝技号: 5));
            var 事件 = Assert.Single(结果.战场.表现事件);
            Assert.True(事件.是职业绝技);
            Assert.Equal(35, 事件.攻击者.记录号);
            Assert.Equal((byte)2, 事件.攻击者.原版阵营分类);
            return (结果, 入口.队伍与人物.人物[静态人物号]);
        }

        const int 合格人物号 = 20;
        var (合格结果, 合格前) = 执行敌军职业绝技(合格人物号, 7);
        var 合格战场 = 取得单位(合格结果, 35);
        var 合格长期 = 合格结果.队伍与人物.人物[合格人物号];
        Assert.True(合格战场.经验 > 0);
        Assert.True(合格战场.武器经验 > 0);
        Assert.Equal((合格战场.等级, 合格战场.经验), (合格长期.等级, 合格长期.经验));
        Assert.Equal((合格战场.武器等级, 合格战场.武器经验), (
            合格长期.武器.等级,
            合格长期.武器.经验));
        Assert.NotEqual((合格前.等级, 合格前.经验), (合格长期.等级, 合格长期.经验));
        var 合格回读 = 正式写出并读回职业绝技状态(
            合格结果,
            模组,
            "职业绝技AI7原版分类敌军成长");
        Assert.Equal((合格长期.等级, 合格长期.经验), (
            合格回读.队伍与人物.人物[合格人物号].等级,
            合格回读.队伍与人物.人物[合格人物号].经验));

        const int 不合格人物号 = 30;
        var (不合格结果, 不合格前) = 执行敌军职业绝技(不合格人物号, 6);
        var 不合格战场 = 取得单位(不合格结果, 35);
        var 不合格长期 = 不合格结果.队伍与人物.人物[不合格人物号];
        Assert.Equal((10, 0, 1, 0), (
            不合格战场.等级,
            不合格战场.经验,
            不合格战场.武器等级,
            不合格战场.武器经验));
        Assert.Equal((不合格前.等级, 不合格前.经验), (
            不合格长期.等级,
            不合格长期.经验));
        Assert.Equal((不合格前.武器.等级, 不合格前.武器.经验), (
            不合格长期.武器.等级,
            不合格长期.武器.经验));
    }

    [Fact]
    public void 非法职业绝技十至二百五十五逐值只消费一次rand8且只落一至八()
    {
        for (var 原始号 = 10; 原始号 <= byte.MaxValue; 原始号 += 1)
        {
            var 初始 = new 随机数状态(
                0x411221u,
                new int[200],
                0,
                0,
                战场阵营.我军,
                0,
                null,
                0,
                null);
            var 预期随机 = new 兼容随机数(初始);
            var 预期 = 预期随机.小于(8) + 1;
            var 实际随机 = new 兼容随机数(初始);

            var 实际 = 当前版本绝技基础规则.解析职业绝技执行号(原始号, 实际随机);

            Assert.Equal(预期, 实际);
            Assert.InRange(Assert.IsType<int>(实际), 1, 8);
            Assert.Equal(1, 实际随机.导出().随机消耗序号);
            Assert.Equal(预期随机.导出().全局随机状态, 实际随机.导出().全局随机状态);
        }
    }

    private static 游戏状态 建立职业绝技状态(
        只读模组包 模组,
        IReadOnlyList<战场单位状态> 单位)
    {
        var 原状态 = 新游戏状态工厂.建立(
            模组,
            Guid.Parse("41122100-0000-0000-0000-000000000009"),
            new DateTimeOffset(2026, 8, 8, 0, 0, 0, TimeSpan.Zero));
        var 战场SP = 单位
            .GroupBy(项 => 项.静态人物号)
            .ToDictionary(组 => 组.Key, 组 => 组.First().SP);
        var 人物 = 原状态.队伍与人物.人物
            .Select(项 => 项 with
            {
                SP = 战场SP.TryGetValue(项.静态人物号, out var SP) ? SP : 0,
                长期HP = 500,
                长期MP = 100,
            })
            .ToArray();
        var (地图宽, 地图高) = 模组.取得战场地图尺寸(0);
        var 占用表 = 原版战场占用表规则.建立空表();
        foreach (var 当前 in 单位)
        {
            占用表 = 原版战场占用表规则.写入(
                占用表,
                地图宽,
                地图高,
                当前.坐标,
                当前.记录号,
                当前.原版活动类型);
        }

        return 原状态 with
        {
            队伍与人物 = 原状态.队伍与人物 with { 人物 = 人物 },
            战场 = 原状态.战场 with
            {
                进行中 = true,
                实例ID = Guid.Parse("41122100-0000-0000-0000-000000000010"),
                地图号 = 0,
                S剧本文件 = "S_00.EEX",
                回合 = 1,
                当前阵营 = 战场阵营.我军,
                阶段 = "等待玩家选择",
                胜利条件 = "测试",
                结果 = 战斗结果.未结束,
                单位 = 单位,
                原版地图占用表 = 占用表,
            },
            随机数 = 原状态.随机数 with
            {
                全局随机状态 = 0x411221u,
                当前回合概率表 = Enumerable.Repeat(100, 200).ToArray(),
                当前使用方 = 战场阵营.我军,
            },
        };
    }

    private static 战场单位状态 建立单位(
        int 记录号,
        int 静态人物号,
        int 职业号,
        坐标 坐标,
        byte 原版阵营分类,
        int SP) =>
        new(
            记录号,
            静态人物号,
            战场阵营.我军,
            坐标,
            0,
            true,
            100,
            100,
            true,
            职业号,
            10,
            -1,
            -1,
            -1,
            "",
            null,
            null,
            0,
            SP,
            0,
            [new 命名整数状态("异常状态位", 0)],
            原版活动类型: 2,
            原版阵营分类: 原版阵营分类);

    private static IEnumerable<战场单位状态> 全部表现目标(战斗表现事件状态 表现) =>
        new[] { 表现.目标 }.Concat((表现.副目标 ?? []).Select(项 => 项.目标));

    private static int 取得职业号(只读模组包 模组, int 绝技号) =>
        Enumerable.Range(0, 模组.DATA.职业详细.Count)
            .First(编号 => 当前版本绝技基础规则.取得职业绝技原始号(
                第一阶段普通物理规则.职业转兵种系(编号),
                引擎.数据.当前版本.当前版本战斗常量表.职业绝技号表) == 绝技号);

    private static 战场单位状态 取得单位(游戏状态 状态, int 记录号) =>
        状态.战场.单位.Single(项 => 项.记录号 == 记录号);

    private static 随机数状态 取得混天功第一轮随机预期(
        只读模组包 模组,
        游戏状态 状态,
        战场单位状态 施术者,
        IReadOnlyList<战场单位状态> 模板原生目标)
    {
        var 地图 = 第一阶段战场地图.读取(模组, 状态.战场.地图号);
        var 规则 = new 第一阶段普通物理规则(模组, 地图);
        var 环境 = 原版战场能力环境.行动中(
            施术者,
            状态.全局剧情.敌军援军互相攻击值,
            原版地图占用表: 状态.战场.原版地图占用表,
            人物运行: 状态.队伍与人物.人物);
        var 随机 = new 兼容随机数(状态.随机数);
        foreach (var 目标 in 模板原生目标)
        {
            var rand200 = 随机.小于(200);
            var 有效重击 = 规则.计算有效能力(
                目标,
                战斗能力.重击,
                状态.战场.单位,
                环境);
            if (有效重击 > rand200)
            {
                _ = 随机.小于(6);
            }
        }

        return 随机.导出("职业绝技7第一轮恢复");
    }

    private static int 读取临时值(战场单位状态 单位, string 名称) =>
        单位.临时状态.FirstOrDefault(项 => 项.名称 == 名称)?.值 ?? 0;

    private static 游戏状态 写全局整数变量(游戏状态 状态, int 编号, int 值)
    {
        if (编号 < 状态.全局剧情.整数变量.Length)
        {
            var 整数 = 状态.全局剧情.整数变量.ToArray();
            整数[编号] = 值;
            return 状态 with { 全局剧情 = 状态.全局剧情 with { 整数变量 = 整数 } };
        }

        var 兼容 = 状态.全局剧情.全局兼容状态
            .Where(项 => 项.名称 != $"整数变量:{编号}")
            .Append(new 命名整数状态($"整数变量:{编号}", 值))
            .ToArray();
        return 状态 with { 全局剧情 = 状态.全局剧情 with { 全局兼容状态 = 兼容 } };
    }

    private static 只读模组包 打开真实模组包()
    {
        return 只读模组包.打开(取得真实模组目录());
    }

    private static string 取得真实模组目录()
    {
        var 路径 = Environment.GetEnvironmentVariable("E5_TEST_PACKAGE_DIR");
        if (string.IsNullOrWhiteSpace(路径))
        {
            throw new InvalidOperationException("未设置E5_TEST_PACKAGE_DIR，真实模组测试没有执行。");
        }

        return Path.GetFullPath(路径);
    }

    private static 只读模组包 写入DATA六十七号控制参数(string 模组目录, byte 控制参数)
        => 写入DATA招式控制参数(模组目录, 0x43, 控制参数);

    private static 只读模组包 写入DATA招式控制参数(
        string 模组目录,
        int 招式号,
        byte 控制参数)
    {
        const string 数据相对路径 = "数据/DATA字段.json";
        var 清单路径 = Path.Combine(模组目录, 模组包协议.清单文件名);
        var 清单 = 模组包Json.反序列化<模组包清单>(File.ReadAllBytes(清单路径));
        var 数据项 = 清单.转换数据.Single(项 => 项.相对路径 == 数据相对路径);
        var 数据路径 = Path.Combine(模组目录, 数据相对路径.Replace('/', Path.DirectorySeparatorChar));
        var 原数据 = 模组包Json.反序列化<DATA字段表>(File.ReadAllBytes(数据路径));
        var 招式 = 原数据.招式.ToArray();
        Assert.True(招式号 is 0x25 or 0x43);
        Assert.True(招式.Length > 招式号, $"复制的协议6模组缺少DATA招式{招式号}。 ");
        Assert.Equal(招式号, 招式[招式号].招式号);
        招式[招式号] = 招式[招式号] with { 控制参数 = 控制参数 };
        var 新数据字节 = 模组包Json.序列化(原数据 with { 招式 = 招式 });
        File.WriteAllBytes(数据路径, 新数据字节);

        var 新清单 = 清单 with
        {
            转换数据 = 清单.转换数据.Select(项 => 项.相对路径 == 数据相对路径
                ? 项 with
                {
                    字节数 = 新数据字节.LongLength,
                    SHA256 = Convert.ToHexStringLower(SHA256.HashData(新数据字节)),
                }
                : 项).ToArray(),
        };
        File.WriteAllBytes(清单路径, 模组包Json.序列化(新清单));
        return 只读模组包.打开(模组目录);
    }

    private static void 复制目录(string 来源目录, string 目标目录)
    {
        foreach (var 来源文件 in Directory.EnumerateFiles(来源目录, "*", SearchOption.AllDirectories))
        {
            var 相对路径 = Path.GetRelativePath(来源目录, 来源文件);
            var 目标文件 = Path.Combine(目标目录, 相对路径);
            Directory.CreateDirectory(Path.GetDirectoryName(目标文件)!);
            File.Copy(来源文件, 目标文件, overwrite: false);
        }
    }

    private static void 安全删除复制模组目录(string 目录)
    {
        var 完整路径 = Path.GetFullPath(目录);
        var 产物根 = Path.GetFullPath(取得测试产物根())
            .TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
        var 允许前缀 = new[]
        {
            "曹操传兼容引擎职业绝技控制参数测试-",
            "曹操传兼容引擎职业绝技控制行选择测试-",
        };
        if (Directory.Exists(完整路径)
            && 允许前缀.Any(前缀 => 完整路径.StartsWith(
                $"{产物根}{Path.DirectorySeparatorChar}{前缀}",
                StringComparison.OrdinalIgnoreCase)))
        {
            Directory.Delete(完整路径, recursive: true);
        }
    }

    private static void 断言职业成长未消费随机(随机数状态 前, 随机数状态 后)
    {
        // 当前动作文本是诊断标签，不参与随机数算法；其余可序列化随机状态
        // 必须逐字段保持，避免只检查序号而漏掉表位置或全局LCG状态。
        var 标准化前 = 前 with { 当前回合概率表 = 前.当前回合概率表.ToArray(), 当前动作 = null };
        var 标准化后 = 后 with { 当前回合概率表 = 后.当前回合概率表.ToArray(), 当前动作 = null };
        Assert.Equal(模组包Json.序列化(标准化前), 模组包Json.序列化(标准化后));
    }

    private static (string 文件路径, string 临时目录) 正式写出职业绝技成长状态(
        游戏状态 状态,
        只读模组包 模组,
        string 保存原因 = "职业绝技5非队伍友军成长")
    {
        var 目录 = Path.Combine(
            取得测试产物根(),
            $"ult-1-9-save-evidence-r1-{Guid.NewGuid():N}");
        var 写出 = 新引擎存档写入器.保存(
            状态,
            模组,
            目录,
            null,
            保存原因,
            "",
            new DateTimeOffset(2026, 8, 11, 17, 0, 0, TimeSpan.Zero),
            Guid.NewGuid());
        return (写出.文件路径, 目录);
    }

    private static 游戏状态 正式写出并读回职业绝技状态(
        游戏状态 状态,
        只读模组包 模组,
        string 保存原因)
    {
        var 期望 = 模组包Json.反序列化<游戏状态>(模组包Json.序列化(状态));
        var (文件路径, 目录) = 正式写出职业绝技成长状态(状态, 模组, 保存原因);
        try
        {
            var 回读 = 正式读取职业绝技成长状态(文件路径, 模组);
            Assert.True(游戏状态比较器.比较(期望, 回读).完全一致);
            return 回读;
        }
        finally
        {
            清理职业绝技成长存档目录(目录);
        }
    }

    private static 游戏状态 正式读取职业绝技成长状态(string 文件路径, 只读模组包 模组)
    {
        var 读取 = 新引擎存档读取器.尝试读取(文件路径, 模组);
        Assert.True(读取.成功, 读取.错误?.说明);
        return Assert.IsType<游戏状态>(读取.状态);
    }

    private static void 清理职业绝技成长存档目录(string 目录)
    {
        var 完整目录 = Path.GetFullPath(目录);
        var 产物根 = $"{Path.GetFullPath(取得测试产物根())
            .TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar)}"
            + Path.DirectorySeparatorChar;
        if (Directory.Exists(完整目录)
            && 完整目录.StartsWith(产物根, StringComparison.OrdinalIgnoreCase)
            && Path.GetFileName(完整目录).StartsWith(
                "ult-1-9-save-evidence-r1-",
                StringComparison.Ordinal))
        {
            Directory.Delete(完整目录, recursive: true);
        }
    }

    private static string 取得测试产物根()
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
        for (DirectoryInfo? 当前 = new(路径); 当前 is not null; 当前 = 当前.Parent)
        {
            if (string.Equals(当前.Name, "TTTTTTTTTT", StringComparison.Ordinal))
            {
                return true;
            }
        }

        return false;
    }
}
