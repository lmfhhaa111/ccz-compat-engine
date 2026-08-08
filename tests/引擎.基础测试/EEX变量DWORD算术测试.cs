using 引擎.核心.模组;
using 引擎.核心.状态;
using 引擎.剧本;
using 引擎.战斗;

namespace 引擎.基础测试;

public sealed class EEX变量DWORD算术测试
{
    private static readonly Guid 固定本局ID =
        Guid.Parse("ce6b8000-0000-0000-0000-000000000001");
    private static readonly DateTimeOffset 固定时间 =
        new(2026, 8, 7, 20, 0, 0, TimeSpan.Zero);

    [Fact]
    public void 加减乘和赋值保留DWORD低32位()
    {
        Assert.Equal(0U, 第一阶段EEX解释器.计算变量运算DWORD(uint.MaxValue, 0, 1));
        Assert.Equal(uint.MaxValue, 第一阶段EEX解释器.计算变量运算DWORD(0, 1, 1));
        Assert.Equal(0U, 第一阶段EEX解释器.计算变量运算DWORD(0x80000000U, 3, 2));
        Assert.Equal(0xFFFFFFFFU, 第一阶段EEX解释器.计算变量运算DWORD(0, 2, uint.MaxValue));
    }

    [Fact]
    public void 除法和余数按无符号DWORD计算并拒绝除零()
    {
        Assert.Equal(0x40000000U, 第一阶段EEX解释器.计算变量运算DWORD(0x80000000U, 4, 2));
        Assert.Equal(1U, 第一阶段EEX解释器.计算变量运算DWORD(uint.MaxValue, 5, 2));
        var 异常 = Assert.Throws<InvalidOperationException>(
            () => 第一阶段EEX解释器.计算变量运算DWORD(10, 4, 0));
        Assert.Contains("不能为0", 异常.Message, StringComparison.Ordinal);
        Assert.Throws<InvalidOperationException>(
            () => 第一阶段EEX解释器.计算变量运算DWORD(10, 6, 2));
    }

    [Fact]
    public void 正式状态槽按原始DWORD位模式读写()
    {
        var 状态 = 建立状态();
        var 整数变量 = 状态.全局剧情.整数变量.ToArray();
        整数变量[10] = -1;
        整数变量[11] = 1;
        状态 = 状态 with
        {
            全局剧情 = 状态.全局剧情 with
            {
                整数变量 = 整数变量,
                稳定引用变量 =
                [
                    new 稳定引用变量(5, 稳定引用类型.人物, int.MaxValue, "人物:5"),
                    new 稳定引用变量(6, 稳定引用类型.原始整数, 1, null),
                ],
            },
        };

        状态 = 第一阶段EEX解释器.执行变量运算核心(状态, 2, 10, 0, 4, 11);
        Assert.Equal(0, 状态.全局剧情.整数变量[10]);

        状态 = 第一阶段EEX解释器.执行变量运算核心(状态, 1, 5, 0, 2, 6);
        var 引用 = Assert.Single(状态.全局剧情.稳定引用变量, 项 => 项.变量号 == 5);
        Assert.Equal(int.MinValue, 引用.原始32位值);
        Assert.Equal(稳定引用类型.原始整数, 引用.类型);
        Assert.Null(引用.稳定ID);
    }

    [Fact]
    public void R00人物0姓名别名链可展开文字并经存档保留()
    {
        var 路径 = Environment.GetEnvironmentVariable("E5_TEST_PACKAGE_DIR");
        if (string.IsNullOrWhiteSpace(路径))
        {
            throw new InvalidOperationException(
                "未设置E5_TEST_PACKAGE_DIR，无法建立EEX稳定别名定向测试状态。");
        }

        var 模组 = 只读模组包.打开(路径);
        var 状态 = 新游戏状态工厂.建立(模组, 固定本局ID, 固定时间);
        var 人物 = 状态.队伍与人物.人物.ToArray();
        人物[0] = 人物[0] with { 姓名 = "测试姓名" };
        状态 = 状态 with
        {
            队伍与人物 = 状态.队伍与人物 with { 人物 = 人物 },
        };

        // R_00全局序号72、73、74的原始五参数运算。
        状态 = 第一阶段EEX解释器.执行变量运算核心(状态, 1, 0, 2, 0, 0x004CEA00);
        var 地址引用 = Assert.Single(状态.全局剧情.稳定引用变量, 项 => 项.变量号 == 0);
        Assert.Equal(稳定引用类型.游戏对象, 地址引用.类型);
        Assert.Contains("0x004CEA00", 地址引用.稳定ID, StringComparison.Ordinal);

        状态 = 第一阶段EEX解释器.执行变量运算核心(状态, 1, 0, 2, 1, 0);
        var 基址引用 = Assert.Single(状态.全局剧情.稳定引用变量, 项 => 项.变量号 == 0);
        Assert.Equal("人物运行记录表基址", 基址引用.稳定ID);
        Assert.Equal(0, 基址引用.原始32位值);

        状态 = 第一阶段EEX解释器.执行变量运算核心(状态, 1, 0, 0, 0, 8);
        var 姓名引用 = Assert.Single(状态.全局剧情.稳定引用变量, 项 => 项.变量号 == 0);
        Assert.Equal(稳定引用类型.人物, 姓名引用.类型);
        Assert.Equal("人物:0/姓名", 姓名引用.稳定ID);
        Assert.Equal(
            "测试姓名少侠",
            第一阶段EEX解释器.展开稳定引用文字(状态, "[*0]少侠"));

        var 回读 = 存档回归工具.写出销毁并读回(状态, 模组, "R00人物0姓名别名链");
        var 回读引用 = Assert.Single(回读.全局剧情.稳定引用变量, 项 => 项.变量号 == 0);
        Assert.Equal(稳定引用类型.人物, 回读引用.类型);
        Assert.Equal("人物:0/姓名", 回读引用.稳定ID);
        Assert.Equal(
            "测试姓名继续",
            第一阶段EEX解释器.展开稳定引用文字(回读, "[*0]继续"));
    }

    [Fact]
    public void S17S18动态阵营开关可改写现有单位并经存档保留()
    {
        var 路径 = Environment.GetEnvironmentVariable("E5_TEST_PACKAGE_DIR");
        if (string.IsNullOrWhiteSpace(路径))
        {
            throw new InvalidOperationException(
                "未设置E5_TEST_PACKAGE_DIR，无法建立动态阵营开关定向测试状态。");
        }

        var 模组 = 只读模组包.打开(路径);
        var 状态 = 新游戏状态工厂.建立(模组, 固定本局ID, 固定时间);
        var 单位 = new[]
        {
            建立阵营测试单位(20, 0, 2, new 坐标(1, 0)),
            建立阵营测试单位(21, 1, 3, new 坐标(2, 0)),
        };
        var (地图宽, 地图高) = 模组.取得战场地图尺寸(状态.战场.地图号);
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
        Assert.Equal(原版战场占用表规则.容量, 占用表.Count);
        状态 = 状态 with
        {
            战场 = 状态.战场 with
            {
                进行中 = true,
                实例ID = Guid.Parse("ce6b8000-0000-0000-0000-000000000017"),
                单位 = 单位,
                原版地图占用表 = 占用表,
            },
        };

        // S_17/S_18先把稳定引用槽0绑定到0x004DBF80，再间接写BYTE值。
        状态 = 第一阶段EEX解释器.执行变量运算核心(状态, 1, 0, 2, 0, 0x004DBF80);
        状态 = 第一阶段EEX解释器.执行变量运算核心(状态, 0, 0, 2, 0, 1);

        Assert.Equal(1, 状态.全局剧情.敌军援军互相攻击值);
        Assert.Equal(战场阵营.敌军, 状态.战场.单位[0].阵营);
        Assert.Equal(战场阵营.援军, 状态.战场.单位[1].阵营);
        Assert.False(战场阵营关系.同一方(
            状态.战场.单位[0].阵营,
            状态.战场.单位[1].阵营));

        var 回读 = 存档回归工具.写出销毁并读回(状态, 模组, "S17S18动态阵营开关");
        Assert.Equal(1, 回读.全局剧情.敌军援军互相攻击值);
        Assert.Equal(战场阵营.敌军, 回读.战场.单位[0].阵营);
        Assert.Equal(战场阵营.援军, 回读.战场.单位[1].阵营);

        回读 = 第一阶段EEX解释器.执行变量运算核心(回读, 0, 0, 2, 0, 0);
        Assert.Equal(0, 回读.全局剧情.敌军援军互相攻击值);
        Assert.All(回读.战场.单位, 项 => Assert.Equal(战场阵营.敌军, 项.阵营));
        Assert.Throws<InvalidOperationException>(
            () => 第一阶段EEX解释器.执行变量运算核心(回读, 0, 0, 2, 0, 2));
    }

    [Theory]
    [InlineData(0, 0, 0, 0)]
    [InlineData(1, 0, 1, 0)]
    [InlineData(1, 0, 3, 0)]
    [InlineData(2, 0, 5, 0)]
    public void 没有稳定别名的裸地址寻址明确失败(
        int 左类型,
        int 左编号,
        int 右类型,
        int 右原值)
    {
        var 异常 = Assert.Throws<InvalidOperationException>(
            () => 第一阶段EEX解释器.执行变量运算核心(
                建立状态(),
                左类型,
                左编号,
                2,
                右类型,
                右原值));
        Assert.True(
            异常.Message.Contains("不能猜测", StringComparison.Ordinal)
            || 异常.Message.Contains("无法安全表示", StringComparison.Ordinal),
            异常.Message);
    }

    [Theory]
    [InlineData(1, -1, 0, 0)]
    [InlineData(1, 2048, 0, 0)]
    [InlineData(2, 4096, 0, 0)]
    [InlineData(2, 0, 4, 4096)]
    public void 原版两张变量表边界使用无符号索引(
        int 左类型,
        int 左编号,
        int 右类型,
        int 右原值)
    {
        var 异常 = Assert.Throws<InvalidOperationException>(
            () => 第一阶段EEX解释器.执行变量运算核心(
                建立状态(),
                左类型,
                左编号,
                2,
                右类型,
                右原值));
        Assert.Contains("越界", 异常.Message, StringComparison.Ordinal);
    }

    private static 游戏状态 建立状态()
    {
        var 路径 = Environment.GetEnvironmentVariable("E5_TEST_PACKAGE_DIR");
        if (string.IsNullOrWhiteSpace(路径))
        {
            throw new InvalidOperationException(
                "未设置E5_TEST_PACKAGE_DIR，无法建立EEX变量算术定向测试状态。");
        }

        return 新游戏状态工厂.建立(
            只读模组包.打开(路径),
            固定本局ID,
            固定时间);
    }

    private static 战场单位状态 建立阵营测试单位(
        int 记录号,
        int 人物号,
        byte 原版阵营分类,
        坐标 坐标) =>
        new(
            记录号,
            人物号,
            原版阵营分类 == 3 ? 战场阵营.援军 : 战场阵营.敌军,
            坐标,
            0,
            true,
            100,
            100,
            true,
            0,
            1,
            -1,
            -1,
            -1,
            "原地待命",
            null,
            null,
            0,
            0,
            0,
            [],
            原版阵营分类: 原版阵营分类);
}
