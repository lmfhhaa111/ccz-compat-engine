using 引擎.核心.模组;
using 引擎.核心.状态;
using 引擎.战斗;
using 引擎.表现.MonoGame;

namespace 引擎.基础测试;

public sealed class 第一阶段单挑系统测试
{
    [Fact]
    [Trait("类别", "真实模组")]
    public void 固定随机状态和固定出招可以重现田伯光单挑胜利()
    {
        var 模组 = 打开真实模组包();
        if (模组 is null)
        {
            return;
        }

        var 状态 = 建立田伯光单挑(模组);
        foreach (var 选择 in new[] { 0, 0, 0, 2, 0, 1 })
        {
            状态 = 第一阶段单挑系统.提交选择(状态, 选择);
        }

        Assert.Equal(1, 状态.单挑.结果码);
        Assert.Equal(0, 状态.单挑.敌方HP);
        Assert.Equal("胜负已经确定", 状态.单挑.阶段);
        Assert.Contains(
            状态.全局剧情.全局兼容状态,
            项 => 项.名称 == "整数变量:4084" && 项.值 == 1);
        Assert.Equal(状态.随机数.随机消耗序号, 状态.单挑.已消耗随机序号);
        游戏状态核对器.核对(状态, 模组);
    }

    [Fact]
    [Trait("类别", "真实模组")]
    public void 第一回合攻击准确使用原版随机数并让双方各掉一点血()
    {
        var 模组 = 打开真实模组包();
        if (模组 is null)
        {
            return;
        }

        var 状态 = 第一阶段单挑系统.提交选择(建立田伯光单挑(模组), 0);

        Assert.Equal(12345U, 状态.随机数.全局随机状态);
        Assert.Equal(1, 状态.随机数.随机消耗序号);
        Assert.Equal(4, 状态.单挑.我方HP);
        Assert.Equal(5, 状态.单挑.敌方HP);
        Assert.Equal(0, 状态.单挑.上次敌方选择);
        Assert.Equal(2, 状态.单挑.当前回合);
    }

    [Fact]
    [Trait("类别", "真实模组")]
    public void 单挑中途保存回读后继续会得到完全相同结果()
    {
        var 模组 = 打开真实模组包();
        if (模组 is null)
        {
            return;
        }

        var 中途 = 第一阶段单挑系统.提交选择(建立田伯光单挑(模组), 0);
        中途 = 第一阶段单挑系统.提交选择(中途, 0);
        var 回读 = 存档回归工具.写出销毁并读回(
            中途,
            模组,
            "城郊单挑第二回合");

        var 直接继续 = 第一阶段单挑系统.提交选择(中途, 0);
        var 回读继续 = 第一阶段单挑系统.提交选择(回读, 0);

        Assert.True(游戏状态比较器.比较(直接继续, 回读继续).完全一致);
    }

    [Fact]
    [Trait("类别", "真实模组")]
    public void 内力不足时不能使用突击()
    {
        var 模组 = 打开真实模组包();
        if (模组 is null)
        {
            return;
        }

        var 状态 = 建立田伯光单挑(模组);
        状态 = 状态 with
        {
            单挑 = 状态.单挑 with { 我方内力 = 2 },
        };

        var 异常 = Assert.Throws<InvalidOperationException>(
            () => 第一阶段单挑系统.提交选择(状态, 1));
        Assert.Contains("不足3点", 异常.Message, StringComparison.Ordinal);
    }

    [Fact]
    [Trait("类别", "真实模组")]
    public void 单挑有独立可操作画面和四个鼠标招式按钮()
    {
        var 模组 = 打开真实模组包();
        if (模组 is null)
        {
            return;
        }

        var 状态 = 建立田伯光单挑(模组);
        var 画面 = 单挑界面画面工厂.建立(状态, "金权", "田伯光", 1, null);

        Assert.Equal((640, 480), (画面.宽, 画面.高));
        Assert.Equal(0, 单挑界面画面工厂.命中选项(120, 380));
        Assert.Equal(1, 单挑界面画面工厂.命中选项(230, 380));
        Assert.Equal(2, 单挑界面画面工厂.命中选项(345, 380));
        Assert.Equal(3, 单挑界面画面工厂.命中选项(455, 380));
        Assert.Null(单挑界面画面工厂.命中选项(20, 20));
        Assert.Contains(画面.像素, 项 => 项.透明度 > 0);
    }

    private static 游戏状态 建立田伯光单挑(只读模组包 模组)
    {
        var 状态 = 新游戏状态工厂.建立(
            模组,
            Guid.Parse("72222222-2222-2222-2222-222222222222"),
            new DateTimeOffset(2026, 7, 27, 20, 0, 0, TimeSpan.Zero));
        return 状态 with
        {
            单挑 = 状态.单挑 with
            {
                进行中 = true,
                实例ID = Guid.Parse("73333333-3333-3333-3333-333333333333"),
                我方人物号 = 0,
                敌方人物号 = 12,
                背景号 = 5,
                当前回合 = 1,
                我方HP = 5,
                敌方HP = 6,
                我方内力 = 5,
                敌方内力 = 5,
                我方四能力 = 第一阶段单挑系统.当前版本主角初始四能力,
                敌方四能力 = 0x01020304,
                敌方连续防守次数 = 0,
                上次我方选择 = null,
                上次敌方选择 = null,
                阶段 = "等待玩家选择",
                结果码 = null,
                表现进度 = 0,
                已消耗随机序号 = 0,
            },
        };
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
}
