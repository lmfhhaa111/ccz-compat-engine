using 引擎.核心.状态;
using 引擎.数据.模组包;
using 引擎.战斗;
using System.Text.Json.Nodes;

namespace 引擎.基础测试;

public sealed class 原版战场离场规则测试
{
    private static readonly int[] 方针映射 = [3, 1, 2, 0, 0, 4, 4];

    [Fact]
    public void 消失只做正式离场且不改HP不增加撤退数()
    {
        var 人物 = 建立人物(7, 人物加入状态.已加入) with { 撤退数 = 9 };
        var 目标 = 建立单位(20, 7, "原脚本方针3") with
        {
            HP = 87,
            原版行动状态位 = 0x0F,
            临时状态 =
            [
                new 命名整数状态("异常状态位", 0x1E),
                new 命名整数状态("原版行动显示标志", 0x0F),
            ],
        };
        var 引用方针零 = 建立单位(21, 8, "原脚本方针3") with { AI目标记录号 = 20 };
        var 引用方针一 = 建立单位(22, 9, "原脚本方针1") with { AI目标记录号 = 20 };

        var 结果 = 执行离场(
            new 队伍与人物状态([7], [人物]),
            [目标, 引用方针零, 引用方针一],
            [],
            20,
            1,
            0,
            方针映射,
            "不应显示");

        Assert.True(结果.已执行);
        var 离场 = 结果.单位.Single(项 => 项.记录号 == 20);
        Assert.Equal(87, 离场.HP);
        Assert.False(离场.在场);
        Assert.Equal(3, 离场.原版活动类型);
        Assert.Equal(7, 离场.原版行动状态位);
        Assert.Equal(0, 离场.临时状态.Single(项 => 项.名称 == "异常状态位").值);
        Assert.Equal(0x0F, 离场.临时状态.Single(项 => 项.名称 == "原版行动显示标志").值);
        Assert.Equal(9, 结果.队伍与人物.人物.Single().撤退数);
        Assert.Null(结果.单位.Single(项 => 项.记录号 == 21).AI目标记录号);
        Assert.Equal(20, 结果.单位.Single(项 => 项.记录号 == 22).AI目标记录号);
        Assert.False(结果.表现事件.Single().是死亡退场);
        Assert.False(结果.表现事件.Single().使用死亡退场表现);
        Assert.True(结果.表现事件.Single().使用消失退场表现);
        Assert.Null(结果.表现事件.Single().战斗台词);
    }

    [Fact]
    public void 撤退死亡表现不改HP但长期撤退数按BYTE封顶()
    {
        var 人物 = 建立人物(7, 人物加入状态.已加入) with { 撤退数 = byte.MaxValue };
        var 目标 = 建立单位(20, 7, "原脚本方针1") with { HP = 63 };

        var 结果 = 执行离场(
            new 队伍与人物状态([7], [人物]),
            [目标],
            [],
            20,
            0,
            1,
            方针映射,
            "撤退台词");

        Assert.Equal(63, 结果.单位.Single().HP);
        Assert.Equal(byte.MaxValue, 结果.队伍与人物.人物.Single().撤退数);
        Assert.True(结果.表现事件.Single().使用死亡退场表现);
        Assert.Equal("撤退台词", 结果.表现事件.Single().战斗台词);
    }

    [Fact]
    public void 未加入人物不累计撤退数且人物零默认走死亡表现()
    {
        var 人物 = 建立人物(0, 人物加入状态.未加入) with { 撤退数 = 4 };
        var 结果 = 执行离场(
            new 队伍与人物状态([], [人物]),
            [建立单位(0, 0, "原脚本方针1")],
            [],
            0,
            0,
            0,
            方针映射,
            null);

        Assert.Equal(4, 结果.队伍与人物.人物.Single().撤退数);
        Assert.True(结果.表现事件.Single().使用死亡退场表现);
    }

    [Fact]
    public void 单人入口遇到第一条非零活动记录后不会跳到后面的活动记录()
    {
        var 隐藏 = 建立单位(2, 7, "原脚本方针1") with { 原版活动类型 = 1 };
        var 活动 = 建立单位(3, 7, "原脚本方针1");

        var 记录号 = 原版战场离场规则.查找单人入口记录号([活动, 隐藏], 7);
        var 结果 = 执行离场(
            new 队伍与人物状态([7], [建立人物(7, 人物加入状态.已加入)]),
            [隐藏, 活动],
            [],
            记录号!.Value,
            0,
            0,
            方针映射,
            null);

        Assert.Equal(2, 记录号);
        Assert.False(结果.已执行);
        Assert.Equal(2, 结果.单位.Single(项 => 项.记录号 == 3).原版活动类型);
    }

    [Fact]
    public void 长期撤退数可以无损序列化且旧JSON缺项默认零()
    {
        var 原值 = 建立人物(7, 人物加入状态.已加入) with { 撤退数 = 123 };
        var 字节 = 模组包Json.序列化(原值);
        var 回读 = 模组包Json.反序列化<人物运行状态>(字节);
        var 旧对象 = JsonNode.Parse(字节)!.AsObject();
        Assert.True(旧对象.Remove("撤退数"));
        var 旧回读 = 模组包Json.反序列化<人物运行状态>(
            System.Text.Encoding.UTF8.GetBytes(旧对象.ToJsonString()));

        Assert.Equal(123, 回读.撤退数);
        Assert.Equal(0, 旧回读.撤退数);
    }

    [Fact]
    public void 撤退确认只按记录号处理活动二且HP恰好为零的前一百一十五条()
    {
        var 正常 = 建立单位(9, 9, "原脚本方针1") with { HP = 0 };
        var 负数 = 建立单位(8, 8, "原脚本方针1") with { HP = -1 };
        var 隐藏 = 建立单位(7, 7, "原脚本方针1") with { HP = 0, 原版活动类型 = 1 };
        var 超范围 = 建立单位(115, 10, "原脚本方针1") with { HP = 0 };
        var 更早 = 建立单位(3, 3, "原脚本方针1") with { HP = 0 };

        var 结果 = 原版战场离场规则.取得零HP确认记录([正常, 负数, 隐藏, 超范围, 更早]);

        Assert.Equal([3, 9], 结果);
    }

    private static 原版战场离场结果 执行离场(
        队伍与人物状态 队伍与人物,
        IReadOnlyList<战场单位状态> 单位,
        IReadOnlyList<战斗表现事件状态> 表现事件,
        int 记录号,
        byte 第二参数,
        byte 第三参数,
        IReadOnlyList<int> 方针转运行方针,
        string? 撤退台词)
    {
        const int 地图宽 = 40;
        const int 地图高 = 40;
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

        return 原版战场离场规则.执行(
            队伍与人物,
            单位,
            表现事件,
            占用表,
            地图宽,
            地图高,
            记录号,
            第二参数,
            第三参数,
            方针转运行方针,
            撤退台词);
    }

    private static 人物运行状态 建立人物(int 人物号, 人物加入状态 加入状态) => new(
        人物号,
        加入状态,
        $"人物{人物号}",
        1,
        0,
        0,
        0,
        50,
        50,
        50,
        50,
        50,
        100,
        50,
        [],
        new 装备运行状态(null, 0, 0),
        new 装备运行状态(null, 0, 0),
        new 装备运行状态(null, 0, 0),
        []);

    private static 战场单位状态 建立单位(int 记录号, int 人物号, string 方针) => new(
        记录号,
        人物号,
        战场阵营.我军,
        new 坐标(记录号, 0),
        0,
        true,
        100,
        50,
        true,
        0,
        1,
        -1,
        -1,
        -1,
        方针,
        null,
        null,
        0,
        0,
        0,
        []);
}
