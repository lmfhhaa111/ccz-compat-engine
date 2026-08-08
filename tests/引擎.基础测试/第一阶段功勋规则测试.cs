using 引擎.核心.模组;
using 引擎.核心.状态;
using 引擎.战斗;

namespace 引擎.基础测试;

public sealed class 第一阶段功勋规则测试
{
    [Fact]
    public void 胜利功勋五项分别检查55门槛并保留WORD回绕()
    {
        var 人物 = 建立人物() with
        {
            武力 = 54,
            统帅 = 55,
            智力 = 1,
            敏捷 = 254,
            士气 = 0,
            五维功勋 = [65530, 9, 100, 200, 300],
        };

        var 结果 = 第一阶段功勋规则.累加五维功勋(
            人物,
            基础功勋: 80,
            额外固定功勋: 3,
            双倍经验生效: true);

        Assert.Equal([157, 9, 263, 200, 463], 结果.五维功勋);
    }

    [Fact]
    public void 剩余回合奖励是固定效果加基数而双倍状态只再加一份基数()
    {
        var 人物 = 建立人物();

        var 普通 = 第一阶段功勋规则.累加五维功勋(
            人物,
            基础功勋: 76,
            额外固定功勋: 5,
            双倍经验生效: false);
        var 双倍 = 第一阶段功勋规则.累加五维功勋(
            人物,
            基础功勋: 76,
            额外固定功勋: 5,
            双倍经验生效: true);

        Assert.Equal(81, 普通.五维功勋[0]);
        Assert.Equal(157, 双倍.五维功勋[0]);
    }

    [Fact]
    [Trait("类别", "真实模组")]
    public void 胜利只给0至34号内活动且已加入的人物结算剩余回合功勋()
    {
        var 路径 = Environment.GetEnvironmentVariable("E5_TEST_PACKAGE_DIR");
        if (string.IsNullOrWhiteSpace(路径))
        {
            throw new InvalidOperationException("未设置E5_TEST_PACKAGE_DIR，真实模组功勋测试没有执行。");
        }

        var 模组 = 只读模组包.打开(路径);
        var 状态 = 新游戏状态工厂.建立(模组, Guid.NewGuid(), DateTimeOffset.UnixEpoch);
        var 人物 = 状态.队伍与人物.人物.ToArray();
        人物[0] = 人物[0] with { 加入状态 = 人物加入状态.已加入 };
        var 单位 = 建立战场单位(人物[0]) with
        {
            临时状态 = [new 命名整数状态("双倍经验倒数", 3)],
            // 原版0x42AB8E对这个状态没有阵营过滤。
            原版阵营分类 = 5,
        };
        状态 = 状态 with
        {
            队伍与人物 = 状态.队伍与人物 with { 人物 = 人物 },
            战场 = 状态.战场 with
            {
                进行中 = true,
                实例ID = Guid.Parse("84111111-1111-1111-1111-111111111111"),
                // 胜利结算时战场回合就是当前显示回合R，不会先推进下一回合。
                回合 = 1,
                结果 = 战斗结果.胜利,
                单位 = [
                    单位,
                    单位 with { 记录号 = 1, 原版活动类型 = 3 },
                    单位 with { 记录号 = 35 },
                ],
                临时全局值 = [new 命名整数状态("最大回合数", 20)],
            },
        };

        Assert.True(第一阶段功勋规则.查找双倍功勋状态(状态, 人物[0].静态人物号));
        var 结果 = new 第一阶段功勋规则(模组).结算胜利剩余回合功勋(状态);

        Assert.Equal([152, 152, 152, 152, 152], 结果.队伍与人物.人物[0].五维功勋);
        var 同一战场再结算 = new 第一阶段功勋规则(模组)
            .结算胜利剩余回合功勋(结果);
        Assert.Equal(结果.队伍与人物.人物[0].五维功勋, 同一战场再结算.队伍与人物.人物[0].五维功勋);

        var 第一条无状态 = 状态 with
        {
            战场 = 状态.战场 with
            {
                单位 = [
                    单位 with { 临时状态 = [] },
                    单位 with { 记录号 = 1 },
                ],
            },
        };
        Assert.False(第一阶段功勋规则.查找双倍功勋状态(
            第一条无状态,
            人物[0].静态人物号));
    }

    [Theory]
    [InlineData(20, 1, 76)]
    [InlineData(20, 20, 0)]
    [InlineData(20, 21, 1020)]
    [InlineData(255, 1, 1016)]
    [Trait("类别", "真实模组")]
    public void 胜利功勋正式入口覆盖显示回合BYTE边界(
        int 最大回合,
        int 回合,
        int 期望基础功勋)
    {
        var 路径 = Environment.GetEnvironmentVariable("E5_TEST_PACKAGE_DIR");
        if (string.IsNullOrWhiteSpace(路径))
        {
            throw new InvalidOperationException("未设置E5_TEST_PACKAGE_DIR，真实模组功勋测试没有执行。");
        }

        var 模组 = 只读模组包.打开(路径);
        var 状态 = 建立功勋边界状态(模组, 最大回合, 回合);
        var 结果 = new 第一阶段功勋规则(模组).结算胜利剩余回合功勋(状态);

        Assert.Equal(
            [期望基础功勋, 期望基础功勋, 期望基础功勋, 期望基础功勋, 期望基础功勋],
            结果.队伍与人物.人物[0].五维功勋);
    }

    private static 人物运行状态 建立人物() =>
        new(
            0,
            人物加入状态.已加入,
            "测试人物",
            1,
            0,
            0,
            0,
            10,
            10,
            10,
            10,
            10,
            100,
            50,
            [],
            new 装备运行状态(null, 0, 0),
            new 装备运行状态(null, 0, 0),
            new 装备运行状态(null, 0, 0),
            []);

    private static 战场单位状态 建立战场单位(人物运行状态 人物) =>
        new(
            0,
            人物.静态人物号,
            战场阵营.我军,
            new 坐标(5, 5),
            0,
            true,
            100,
            30,
            true,
            人物.职业号,
            人物.等级,
            -1,
            -1,
            -1,
            "主动出击",
            null,
            null,
            0,
            0,
            0,
            [],
            原版活动类型: 2,
            原版阵营分类: 0);

    private static 游戏状态 建立功勋边界状态(
        只读模组包 模组,
        int 最大回合,
        int 回合)
    {
        var 状态 = 新游戏状态工厂.建立(
            模组,
            Guid.Parse("84222222-2222-2222-2222-222222222222"),
            DateTimeOffset.UnixEpoch);
        var 人物 = 状态.队伍与人物.人物.ToArray();
        人物[0] = 人物[0] with
        {
            加入状态 = 人物加入状态.已加入,
            五维功勋 = [0, 0, 0, 0, 0],
        };
        var 单位 = 建立战场单位(人物[0]);
        return 状态 with
        {
            队伍与人物 = 状态.队伍与人物 with { 人物 = 人物 },
            战场 = 状态.战场 with
            {
                进行中 = true,
                实例ID = Guid.Parse("84333333-3333-3333-3333-333333333333"),
                回合 = 回合,
                结果 = 战斗结果.胜利,
                单位 = [单位],
                临时全局值 = [new 命名整数状态("最大回合数", 最大回合)],
            },
        };
    }
}
