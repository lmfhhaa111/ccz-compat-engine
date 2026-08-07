using System.Text;
using 引擎.核心.状态;
using 引擎.数据.模组包;
using 引擎.战斗;

namespace 引擎.基础测试;

public sealed class AI目标记录规则测试
{
    private static readonly int[] 当前方针映射 = [3, 1, 2, 0, 0, 4, 4];

    [Fact]
    public void 指定人物按战场记录号序列化并兼容旧存档键名()
    {
        var 原值 = 建立单位(10, "原脚本方针3", 73);

        var Json = Encoding.UTF8.GetString(模组包Json.序列化(原值));
        var 回读 = 模组包Json.反序列化<战场单位状态>(Encoding.UTF8.GetBytes(Json));

        Assert.Contains("\"AI目标人物号\": 73", Json, StringComparison.Ordinal);
        Assert.DoesNotContain("AI目标记录号", Json, StringComparison.Ordinal);
        Assert.Equal(73, 回读.AI目标记录号);
    }

    [Fact]
    public void 目标离场只清理零到一百一十四号中运行方针零或四的引用()
    {
        var 坐标目标 = new 坐标(8, 9);
        var 原值 = new[]
        {
            建立单位(10, "原脚本方针3", 20, 坐标目标),
            建立单位(11, "原脚本方针5", 20, 坐标目标),
            建立单位(12, "原脚本方针1", 20, 坐标目标),
            建立单位(13, "原脚本方针3", 21, 坐标目标),
            建立单位(115, "原脚本方针3", 20, 坐标目标),
        };

        var 结果 = 当前版本AI目标规则.清理离场目标引用(原值, 20, 当前方针映射);

        Assert.All(结果.Take(2), 项 =>
        {
            Assert.Null(项.AI目标记录号);
            Assert.Equal("原脚本方针1", 项.AI方针);
            Assert.Equal(坐标目标, 项.AI目标坐标);
        });
        Assert.Equal((20, "原脚本方针1"), (结果[2].AI目标记录号, 结果[2].AI方针));
        Assert.Equal((21, "原脚本方针3"), (结果[3].AI目标记录号, 结果[3].AI方针));
        Assert.Equal((20, "原脚本方针3"), (结果[4].AI目标记录号, 结果[4].AI方针));
    }

    private static 战场单位状态 建立单位(
        int 记录号,
        string 方针,
        int? 目标记录号,
        坐标? 目标坐标 = null) => new(
        记录号: 记录号,
        静态人物号: 记录号,
        阵营: 战场阵营.敌军,
        坐标: new 坐标(1, 1),
        朝向: 0,
        在场: true,
        HP: 100,
        MP: 0,
        可以行动: true,
        职业号: 0,
        等级: 1,
        武器号: -1,
        防具号: -1,
        辅助号: -1,
        AI方针: 方针,
        AI目标记录号: 目标记录号,
        AI目标坐标: 目标坐标,
        累计受击次数: 0,
        SP: 0,
        经验: 0,
        临时状态: []);
}
