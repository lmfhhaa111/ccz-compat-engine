using 引擎.核心.存档;
using 引擎.核心.模组;
using 引擎.核心.状态;
using 引擎.数据.模组包;
using 引擎.战斗;

namespace 引擎.基础测试;

public sealed class 高编号职业敌方排序边界测试
{
    [Theory]
    [InlineData(1, 80)] [InlineData(1, 127)] [InlineData(1, 128)]
    [InlineData(1, 148)] [InlineData(1, 149)] [InlineData(1, 255)]
    [InlineData(2, 80)] [InlineData(2, 127)] [InlineData(2, 128)]
    [InlineData(2, 148)] [InlineData(2, 149)] [InlineData(2, 255)]
    [Trait("类别", "真实模组")]
    public void 模式一二的高职业在第三轮稳定收纳并不消费随机(int 模式, int 职业号)
    {
        var 模组 = 打开真实模组包();
        var 状态 = 新游戏状态工厂.建立(模组, Guid.NewGuid(), DateTimeOffset.UnixEpoch);
        var 单位 = 高编号职业战场装备许可测试.建立单位(模组, 职业号, -1, 35) with
        {
            阵营 = 战场阵营.敌军,
            原版活动类型 = 2, 原版阵营分类 = 2, HP = 999, SP = 0,
            坐标 = new 坐标(0, 0), 原版行动序号 = byte.MaxValue,
        };
        状态 = 状态 with
        {
            战场 = 状态.战场 with
            {
                地图号 = 0, 单位 = [单位],
                临时全局值 = [new 命名整数状态("原版AI行动排序模式", 模式)],
            },
        };
        var 随机前 = 模组包Json.序列化(状态.随机数);

        var 结果 = new 第一阶段战斗控制器(模组).生成稳定敌方行动序号(
            状态, [单位], 100, 原版自动记录区规则.普通敌方自动区参数);

        Assert.Equal(0, Assert.Single(结果).原版行动序号);
        Assert.Equal(随机前, 模组包Json.序列化(状态.随机数));
    }

    private static 只读模组包 打开真实模组包()
    {
        var 路径 = Environment.GetEnvironmentVariable("E5_TEST_PACKAGE_DIR");
        return 只读模组包.打开(路径 ?? throw new InvalidOperationException("未设置E5_TEST_PACKAGE_DIR。"));
    }
}
