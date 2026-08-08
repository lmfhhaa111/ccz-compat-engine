using System.Text;
using 引擎.核心.状态;
using 引擎.数据.模组包;
using 引擎.表现.MonoGame;
using 引擎.战斗;

#pragma warning disable CA1707
#pragma warning disable CA1826
#pragma warning disable CA1861

namespace 引擎.基础测试;

/// <summary>
/// 职业绝技表现的回归边界。时间线必须从正式事件和真实MEFF资源派生，
/// 不得把旧版事件上的伪格数字段重新解释为动画时长。
/// </summary>
public sealed class 原版职业绝技表现时间线测试
{
    [Theory]
    [InlineData(10, 30, 126)]
    [InlineData(17, 20, 128)]
    [InlineData(18, 20, 122)]
    [InlineData(29, 28, 127)]
    [InlineData(38, 20, 133)]
    [InlineData(39, 20, 129)]
    [InlineData(44, 20, 132)]
    public void 职业绝技MEFF时长由真实资源派生(
        int 动画值,
        int 预期格数,
        int _)
    {
        var 动画 = 资源().取得战斗效果动画(动画值);

        Assert.Equal(预期格数, 动画.播放记录数 * 动画.每步间隔毫秒 / 50);
    }

    [Theory]
    [InlineData(1, "重生")]
    [InlineData(2, "仁政")]
    [InlineData(3, "扫荡")]
    [InlineData(5, "鼓舞")]
    [InlineData(6, "鬼谋")]
    [InlineData(7, "辅佐")]
    [InlineData(9, "乐奏")]
    public void 职业绝技公共前缀和MEFF阶段遵从原版协议(
        int 绝技号,
        string 名称)
    {
        var 时间线 = 兼容引擎游戏.观察职业绝技表现时间线(建立事件(绝技号), 资源());
        var (动画值, 格数) = 绝技号 switch
        {
            1 or 7 => (new[] { 10 }, new[] { 30 }),
            2 or 5 => (new[] { 17, 38 }, new[] { 20, 20 }),
            3 or 6 => (new[] { 18, 39 }, new[] { 20, 20 }),
            9 => (new[] { 29, 44 }, new[] { 28, 20 }),
            _ => throw new ArgumentOutOfRangeException(nameof(绝技号)),
        };

        Assert.Equal(24, 时间线.公共前缀格数);
        Assert.Equal((0, 16), (时间线.攻击图片起始格, 时间线.攻击图片结束格));
        Assert.Equal(名称, 时间线.名称);
        Assert.Equal(24, 时间线.名称提示开始格);
        Assert.Equal(动画值, 时间线.阶段.Select(项 => 项.动画值));
        Assert.Equal(格数, 时间线.阶段.Select(项 => 项.格数));
        Assert.Equal(
            格数.Aggregate(24, (起始格, 当前格数) => 起始格 + 当前格数),
            时间线.阶段.Last().起始格 + 时间线.阶段.Last().格数);
        Assert.All(时间线.阶段, 项 => Assert.Equal(new[] { 10, 11 }, 项.目标记录号));
        Assert.All(时间线.阶段, 项 => Assert.False(项.阶段开始播放SE124));
        Assert.All(时间线.阶段, 项 =>
        {
            Assert.Equal(2, 项.阶段开始时已提交目标数);
            Assert.Equal(2, 项.完成后提交目标数);
        });
    }

    [Fact]
    public void 四号按Y_X事件顺序逐目标播放Meff49并在各自十三格结束后提交()
    {
        var 时间线 = 兼容引擎游戏.观察职业绝技表现时间线(
            建立事件(
                4,
                [
                    new 职业绝技目标效果状态(11, 0x16),
                    new 职业绝技目标效果状态(10, 0x16),
                ]),
            资源());

        Assert.Equal("机略", 时间线.名称);
        Assert.Collection(
            时间线.阶段,
            第一段 =>
            {
                Assert.Equal((24, 13, 49, 0, 1), (
                    第一段.起始格,
                    第一段.格数,
                    第一段.动画值,
                    第一段.阶段开始时已提交目标数,
                    第一段.完成后提交目标数));
                Assert.Equal(new[] { 11 }, 第一段.目标记录号);
                Assert.False(第一段.阶段开始播放SE124);
            },
            第二段 =>
            {
                Assert.Equal((37, 13, 49, 1, 2), (
                    第二段.起始格,
                    第二段.格数,
                    第二段.动画值,
                    第二段.阶段开始时已提交目标数,
                    第二段.完成后提交目标数));
                Assert.Equal(new[] { 10 }, 第二段.目标记录号);
                Assert.False(第二段.阶段开始播放SE124);
            });
    }

    [Fact]
    public void 八号逐目标保存结果码并保留最后两格普通精灵阶段()
    {
        var 事件 = 建立事件(
            8,
            [
                new 职业绝技目标效果状态(11, 0xAF),
                new 职业绝技目标效果状态(10, 0x71),
            ]);
        var 时间线 = 兼容引擎游戏.观察职业绝技表现时间线(事件, 资源());

        Assert.Equal(new[] { 0xAF, 0x71 }, 事件.职业绝技目标效果!.Select(项 => 项.效果码));
        Assert.Collection(
            时间线.阶段,
            第一段 => Assert.Equal((24, 2, -1, 1, 1, true), (
                第一段.起始格,
                第一段.格数,
                第一段.动画值,
                第一段.阶段开始时已提交目标数,
                第一段.完成后提交目标数,
                第一段.阶段开始播放SE124)),
            第二段 => Assert.Equal((26, 2, -1, 2, 2, true), (
                第二段.起始格,
                第二段.格数,
                第二段.动画值,
                第二段.阶段开始时已提交目标数,
                第二段.完成后提交目标数,
                第二段.阶段开始播放SE124)));
    }

    [Fact]
    public void 八号每个目标均先提交效果再播SE124最后重画普通精灵且阶段边界不倒置()
    {
        var 时间线 = 兼容引擎游戏.观察职业绝技表现时间线(
            建立事件(
                8,
                [
                    new 职业绝技目标效果状态(11, 0xAF),
                    new 职业绝技目标效果状态(10, 0x71),
                ]),
            资源());
        var 提交 = 时间线.操作.Where(项 => 项.类型 == 职业绝技表现操作类型.提交效果).ToArray();
        var SE124 = 时间线.操作.Where(项 => 项.类型 == 职业绝技表现操作类型.播放SE124).ToArray();
        var 普通重画 = 时间线.操作.Where(项 => 项.类型 == 职业绝技表现操作类型.刷新普通精灵).ToArray();

        Assert.Equal(new[] { 11, 10 }, 提交.Select(项 => 项.目标记录号!.Value));
        Assert.Equal(2, SE124.Length);
        Assert.Equal(2, 普通重画.Length);
        for (var i = 0; i < 提交.Length; i += 1)
        {
            断言表现操作在前(提交[i], SE124[i]);
            断言表现操作在前(SE124[i], 普通重画[i]);
            if (i > 0)
            {
                断言表现操作在前(普通重画[i - 1], SE124[i]);
            }
        }
    }

    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(3)]
    [InlineData(5)]
    [InlineData(6)]
    [InlineData(7)]
    [InlineData(9)]
    public void 普通职业MEFF先提交效果再查资源播资源音并刷新(
        int 绝技号)
    {
        var 操作 = 兼容引擎游戏.观察职业绝技表现时间线(建立事件(绝技号), 资源()).操作;
        var 最后效果提交 = 操作.Last(项 => 项.类型 == 职业绝技表现操作类型.提交效果);
        var 首次资源 = 操作.First(项 => 项.类型 == 职业绝技表现操作类型.提交MEFF资源);
        var 首次资源音 = 操作.First(项 => 项.类型 == 职业绝技表现操作类型.播放MEFF资源音效);
        var 首次MEFF刷新 = 操作.First(项 => 项.类型 == 职业绝技表现操作类型.刷新MEFF);

        断言表现操作在前(最后效果提交, 首次资源);
        断言表现操作在前(最后效果提交, 首次资源音);
        断言表现操作在前(最后效果提交, 首次MEFF刷新);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void 职业公共转向条件作为事件字段保存且SE6只在条件成立时早于SE7(
        bool 应播放SE6)
    {
        var 事件 = 建立事件(5) with { 职业绝技应播放SE6 = 应播放SE6 };
        var 时间线 = 兼容引擎游戏.观察职业绝技表现时间线(事件, 资源());
        var 首个SE7 = 时间线.操作.Single(项 => 项.类型 == 职业绝技表现操作类型.播放SE7
            && 项.格数 == 0);
        var SE6 = 时间线.操作.Where(项 => 项.类型 == 职业绝技表现操作类型.播放SE6).ToArray();

        Assert.Equal(24, 时间线.公共前缀格数);
        Assert.Equal(2, 时间线.操作.Count(项 => 项.类型 == 职业绝技表现操作类型.播放SE7));
        if (应播放SE6)
        {
            var 唯一SE6 = Assert.Single(SE6);
            var 提交方向二 = Assert.Single(
                时间线.操作,
                项 => 项.类型 == 职业绝技表现操作类型.提交方向2);
            var 刷新转向精灵 = Assert.Single(
                时间线.操作,
                项 => 项.类型 == 职业绝技表现操作类型.刷新转向精灵);

            Assert.Equal(6, 唯一SE6.音效号);
            Assert.Equal(0, 提交方向二.格数);
            断言表现操作在前(唯一SE6, 首个SE7);
            断言表现操作在前(唯一SE6, 提交方向二);
            断言表现操作在前(提交方向二, 刷新转向精灵);
            断言表现操作在前(刷新转向精灵, 首个SE7);
        }
        else
        {
            Assert.Empty(SE6);
            Assert.DoesNotContain(
                时间线.操作,
                项 => 项.类型 is 职业绝技表现操作类型.提交方向2
                    or 职业绝技表现操作类型.刷新转向精灵);
        }
    }

    [Theory]
    [InlineData(1, 10)]
    [InlineData(2, 17)]
    [InlineData(3, 18)]
    [InlineData(5, 17)]
    [InlineData(6, 18)]
    [InlineData(7, 10)]
    [InlineData(9, 29)]
    public void 名称提示确认不消耗第24格且普通职业绝技首MEFF已提交全部目标(
        int 绝技号,
        int 首MEFF动画值)
    {
        var 更新 = 兼容引擎游戏.观察职业绝技动态更新(
            建立事件(绝技号),
            资源(),
            当前局部帧: 24,
            名称刚确认: true);

        Assert.Equal((24, 2, 首MEFF动画值, 0, true, false, false), (
            更新.有效局部帧,
            更新.已提交目标数,
            更新.当前MEFF动画值,
            更新.当前MEFF记录号,
            更新.当前记录播放资源音效,
            更新.当前阶段播放SE124,
            更新.SE124在目标提交后));
    }

    [Fact]
    public void 八号在第24格先提交首目标再播放SE124且提示确认不跳帧()
    {
        var 更新 = 兼容引擎游戏.观察职业绝技动态更新(
            建立事件(8),
            资源(),
            当前局部帧: 24,
            名称刚确认: true);

        Assert.Equal((24, 1, -1, -1, false, true, true), (
            更新.有效局部帧,
            更新.已提交目标数,
            更新.当前MEFF动画值,
            更新.当前MEFF记录号,
            更新.当前记录播放资源音效,
            更新.当前阶段播放SE124,
            更新.SE124在目标提交后));
    }

    [Fact]
    public void 零实际目标不产生效果阶段或职业资料框()
    {
        var 事件 = 建立事件(4, []);
        var 时间线 = 兼容引擎游戏.观察职业绝技表现时间线(事件, 资源());

        Assert.Empty(时间线.阶段);
        Assert.Empty(时间线.资料目标索引);
        Assert.Empty(兼容引擎游戏.计算战斗表现资料目标索引(事件));
    }

    [Fact]
    public void 职业资料框只由正式事件门决定且最多显示施术者一次()
    {
        var 有资格但成长最终不变 = 建立事件(5) with
        {
            职业绝技施术者资料结算后 = 建立单位(0),
            职业绝技应显示施术者资料 = true,
        };
        var 无资格但最终状态有差异 = 建立事件(5) with
        {
            职业绝技施术者资料结算后 = 建立单位(0) with { 经验 = 10 },
            职业绝技应显示施术者资料 = false,
        };

        Assert.Equal(
            new[] { 战场界面画面工厂.攻击者资料目标索引 },
            兼容引擎游戏.观察职业绝技表现时间线(有资格但成长最终不变, 资源()).资料目标索引);
        Assert.Empty(兼容引擎游戏.计算战斗表现资料目标索引(无资格但最终状态有差异));
    }

    [Fact]
    public void 职业表现新增可空字段兼容旧JSON且新字段可往返()
    {
        var 旧事件 = 建立事件(5) with
        {
            职业绝技目标效果 = null,
            职业绝技施术者资料结算后 = null,
            职业绝技应播放SE6 = null,
        };
        var 旧文本 = 模组包Json.序列化(旧事件);
        var 旧回读 = 模组包Json.反序列化<战斗表现事件状态>(旧文本);

        Assert.DoesNotContain("职业绝技目标效果", Encoding.UTF8.GetString(旧文本));
        Assert.DoesNotContain("职业绝技施术者资料结算后", Encoding.UTF8.GetString(旧文本));
        Assert.DoesNotContain("职业绝技应播放SE6", Encoding.UTF8.GetString(旧文本));
        Assert.Null(旧回读.职业绝技目标效果);
        Assert.Null(旧回读.职业绝技施术者资料结算后);
        Assert.Null(旧回读.职业绝技应播放SE6);
        Assert.Equal(旧文本, 模组包Json.序列化(旧回读));

        var 新事件 = 建立事件(8) with
        {
            职业绝技施术者资料结算后 = 建立单位(0) with { 经验 = 10 },
            职业绝技应显示施术者资料 = true,
            职业绝技应播放SE6 = true,
        };
        var 新回读 = 模组包Json.反序列化<战斗表现事件状态>(模组包Json.序列化(新事件));
        Assert.Equal(new[] { 10, 11 }, 新回读.职业绝技目标效果!.Select(项 => 项.目标记录号));
        Assert.Equal(new[] { 0xAF, 0x71 }, 新回读.职业绝技目标效果!.Select(项 => 项.效果码));
        Assert.Equal(10, 新回读.职业绝技施术者资料结算后!.经验);
        Assert.True(新回读.职业绝技应显示施术者资料);
        Assert.True(新回读.职业绝技应播放SE6);
    }

    [Theory]
    [InlineData(8, 0, 0, false)]
    [InlineData(8, 0, 1, false)]
    [InlineData(8, 0, 2, true)]
    [InlineData(8, 0xFF, 0x7F, true)]
    [InlineData(8, 0xFF, 0x80, false)]
    [InlineData(5, 0, 1, true)]
    [InlineData(5, 0x80, 1, true)]
    [InlineData(6, 0x80, 1, false)]
    [InlineData(6, 0x80, 0x80, false)]
    public void 职业绝技成长目标资格区分八号固定模式与施术者有符号分类(
        int 绝技号,
        byte 施术者分类,
        byte 目标分类,
        bool 预期) =>
        Assert.Equal(
            预期,
            第一阶段战斗控制器.职业绝技成长目标匹配(绝技号, 施术者分类, 目标分类));

    [Theory]
    [InlineData(0, 0, true)]
    [InlineData(2, 7, true)]
    [InlineData(2, 0, false)]
    [InlineData(0xFF, 0, false)]
    public void 职业绝技施术者成长资格只接受原始零分类或AI分类七(
        byte 原版阵营分类,
        byte 原版AI分类,
        bool 预期) =>
        Assert.Equal(
            预期,
            第一阶段战斗控制器.职业绝技施术者可获得成长(原版阵营分类, 原版AI分类));

    private static 战斗表现事件状态 建立事件(
        int 绝技号,
        IReadOnlyList<职业绝技目标效果状态>? 目标效果 = null)
    {
        var 施术者 = 建立单位(0);
        var 目标一 = 建立单位(10);
        var 目标二 = 建立单位(11);
        return new 战斗表现事件状态(
            1,
            普通攻击表现类别.主动攻击,
            0,
            施术者,
            目标一,
            目标一,
            true,
            false,
            0,
            0,
            100,
            100,
            类型: 战斗表现事件类型.绝技,
            攻击者结算后: 施术者 with { SP = 0 },
            绝技号: 绝技号,
            是职业绝技: true,
            副目标:
            [
                new 战斗副目标表现状态(
                    目标二,
                    目标二,
                    0,
                    0,
                    -1,
                    普通攻击命中显示类型.未造成伤害,
                    0,
                    100,
                    false),
            ],
            职业绝技目标效果: 目标效果 ??
            [
                new 职业绝技目标效果状态(10, 0xAF),
                new 职业绝技目标效果状态(11, 0x71),
            ]);
    }

    private static 战场单位状态 建立单位(int 记录号) =>
        new(
            记录号,
            记录号,
            战场阵营.我军,
            new 坐标(记录号, 0),
            0,
            true,
            100,
            100,
            true,
            0,
            10,
            -1,
            -1,
            -1,
            "",
            null,
            null,
            0,
            100,
            0,
            [new 命名整数状态("异常状态位", 0)]);

    private static void 断言表现操作在前(
        职业绝技表现操作观察 前,
        职业绝技表现操作观察 后) =>
        Assert.True(
            (前.格数, 前.格内顺序).CompareTo((后.格数, 后.格内顺序)) < 0,
            $"期望{前.类型}@{前.格数}/{前.格内顺序}早于{后.类型}@{后.格数}/{后.格内顺序}。 ");

    private static 模组表现资源库 资源() => new(Environment.GetEnvironmentVariable("E5_TEST_PACKAGE_DIR")
        ?? throw new InvalidOperationException("未设置E5_TEST_PACKAGE_DIR，职业绝技表现测试无法读取真实MEFF资源。"));
}
