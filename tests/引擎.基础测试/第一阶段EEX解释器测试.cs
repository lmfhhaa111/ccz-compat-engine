using 引擎.核心.模组;
using 引擎.核心.状态;
using 引擎.剧本;
using 引擎.数据.当前版本;
using 引擎.数据.模组包;

namespace 引擎.基础测试;

public sealed class 第一阶段EEX解释器测试
{
    private static readonly Guid 固定本局ID =
        Guid.Parse("71111111-1111-1111-1111-111111111111");
    private static readonly DateTimeOffset 固定时间 =
        new(2026, 7, 27, 18, 0, 0, TimeSpan.Zero);
    private static readonly string[] 第一阶段剧本 = ["R_00.EEX", "S_00.EEX"];

    [Fact]
    [Trait("类别", "真实模组")]
    public void 命令目录与R00和S00真实并集逐项一致()
    {
        var 模组 = 打开真实模组包();
        if (模组 is null)
        {
            return;
        }

        var 真实 = 第一阶段剧本
            .SelectMany(文件 => 模组.取得剧本(文件).命令种类)
            .Distinct()
            .Order()
            .ToArray();
        var 目录 = 第一阶段命令目录.全部
            .Select(项 => 项.指令号)
            .Order()
            .ToArray();

        Assert.Equal(76, 目录.Length);
        Assert.Equal(真实, 目录);
        Assert.Equal(目录.Length, 目录.Distinct().Count());
    }

    [Fact]
    [Trait("类别", "真实模组")]
    public void R00开场真实执行到第一个延时并保存准确位置()
    {
        var 模组 = 打开真实模组包();
        if (模组 is null)
        {
            return;
        }

        var 初始 = 新游戏状态工厂.建立(模组, 固定本局ID, 固定时间);
        var 结果 = new 第一阶段EEX解释器(模组).推进(初始);

        Assert.Equal(剧本推进结果类型.等待, 结果.类型);
        Assert.NotNull(结果.等待);
        Assert.Equal(剧本等待类型.延时, 结果.等待!.类型);
        Assert.Equal(13, 结果.等待.命令全局序号);
        Assert.Equal(10, 结果.状态.剧本解释器.等待数据!.剩余兼容时间格);
        Assert.Equal(50, 结果.状态.全局剧情.红蓝条);
        Assert.Contains(0, 结果.状态.队伍与人物.当前队伍人物号);
        游戏状态核对器.核对(结果.状态, 模组);
    }

    [Fact]
    [Trait("类别", "真实模组")]
    public void 延时状态回读后与不中断路线停在同一个文字边界()
    {
        var 模组 = 打开真实模组包();
        if (模组 is null)
        {
            return;
        }

        var 解释器 = new 第一阶段EEX解释器(模组);
        var 初始 = 新游戏状态工厂.建立(模组, 固定本局ID, 固定时间);
        var 延时 = 解释器.推进(初始);
        var 直接继续 = 解释器.推进(
            延时.状态,
            new 剧本输入(延时.等待!.任务ID, 经过兼容时间格: 10));

        var 保存字节 = 模组包Json.序列化(延时.状态);
        var 回读 = 模组包Json.反序列化<游戏状态>(保存字节);
        游戏状态核对器.核对(回读, 模组);
        var 回读继续 = 解释器.推进(
            回读,
            new 剧本输入(回读.剧本解释器.等待任务ID!.Value, 经过兼容时间格: 10));

        Assert.Equal(剧本等待类型.文字, 直接继续.等待!.类型);
        Assert.Equal(14, 直接继续.等待.命令全局序号);
        Assert.True(游戏状态比较器.比较(直接继续.状态, 回读继续.状态).完全一致);
    }

    [Fact]
    [Trait("类别", "真实模组")]
    public void 开场可以按真实命令顺序推进到第一个选择框()
    {
        var 模组 = 打开真实模组包();
        if (模组 is null)
        {
            return;
        }

        var 解释器 = new 第一阶段EEX解释器(模组);
        var 结果 = 解释器.推进(
            新游戏状态工厂.建立(模组, 固定本局ID, 固定时间));
        for (var i = 0; i < 20 && 结果.等待?.类型 != 剧本等待类型.选择; i += 1)
        {
            var 等待 = 结果.等待
                ?? throw new Xunit.Sdk.XunitException($"第{i}步没有等待请求：{结果.类型}");
            var 输入 = 等待.类型 switch
            {
                剧本等待类型.延时 => new 剧本输入(
                    等待.任务ID,
                    经过兼容时间格: long.MaxValue),
                剧本等待类型.文字 => new 剧本输入(等待.任务ID, 已确认: true),
                _ => throw new Xunit.Sdk.XunitException($"提前遇到等待{等待.类型}。"),
            };
            结果 = 解释器.推进(结果.状态, 输入);
        }

        Assert.Equal(剧本等待类型.选择, 结果.等待!.类型);
        Assert.Equal(22, 结果.等待.命令全局序号);
        Assert.Equal(["内力雄厚型", "身体敏捷型", "勇猛好斗型"], 结果.等待.选项);
    }

    [Fact]
    [Trait("类别", "真实模组")]
    public void R00前两个真实场景可以按默认输入完整跑完()
    {
        var 模组 = 打开真实模组包();
        if (模组 is null)
        {
            return;
        }

        var 解释器 = new 第一阶段EEX解释器(模组);
        var 状态 = 新游戏状态工厂.建立(模组, 固定本局ID, 固定时间);
        var 第一场景 = 跑完当前场景(解释器, 状态);
        if (第一场景.类型 != 剧本推进结果类型.场景结束)
        {
            throw new Xunit.Sdk.XunitException(第一场景.状态.错误与诊断.最近错误说明);
        }
        Assert.Contains(
            第一场景.状态.全局剧情.全局兼容状态,
            项 => 项.名称 == "整数变量:4094");

        状态 = 解释器.开始场景(第一场景.状态, 2, 触发来源: "测试进入姓名场景");
        var 第二场景 = 跑完当前场景(解释器, 状态);
        if (第二场景.类型 != 剧本推进结果类型.场景结束)
        {
            throw new Xunit.Sdk.XunitException(第二场景.状态.错误与诊断.最近错误说明);
        }
        Assert.Equal("金权", 第二场景.状态.队伍与人物.人物[0].姓名);

        var 当前 = 第二场景.状态;
        for (var 场景号 = 3; 场景号 <= 4; 场景号 += 1)
        {
            当前 = 解释器.开始场景(当前, 场景号, 触发来源: $"测试进入场景{场景号}");
            var 完成 = 跑完当前场景(解释器, 当前);
            if (完成.类型 != 剧本推进结果类型.场景结束)
            {
                throw new Xunit.Sdk.XunitException(完成.状态.错误与诊断.最近错误说明);
            }

            当前 = 完成.状态;
        }

        当前 = 解释器.开始场景(当前, 5, 1, "测试进入自由R");
        var 自由R入口 = 跑完当前场景(解释器, 当前);
        if (自由R入口.类型 != 剧本推进结果类型.场景结束)
        {
            throw new Xunit.Sdk.XunitException(自由R入口.状态.错误与诊断.最近错误说明);
        }

        Assert.True(自由R入口.状态.R剧情场景.自由R取得控制权);
    }

    [Fact]
    [Trait("类别", "真实模组")]
    public void R00真实变量和人物属性按剧本操作符写入()
    {
        var 模组 = 打开真实模组包();
        if (模组 is null)
        {
            return;
        }

        var 解释器 = new 第一阶段EEX解释器(模组);
        var 初始 = 新游戏状态工厂.建立(模组, 固定本局ID, 固定时间);
        var 原智力 = 初始.队伍与人物.人物[0].智力;
        var 第一场景 = 跑完当前场景(解释器, 初始);

        Assert.Equal(剧本推进结果类型.场景结束, 第一场景.类型);
        Assert.Equal(原智力 + 5, 第一场景.状态.队伍与人物.人物[0].智力);
        Assert.Contains(
            第一场景.状态.队伍与人物.人物[0].专属剧情状态,
            项 => 项.名称 == "人物属性:2" && 项.值 == 10);
        Assert.Contains(
            第一场景.状态.全局剧情.全局兼容状态,
            项 => 项.名称 == "布尔变量:451" && 项.值 == 1);
        foreach (var 编号 in new[] { 4063, 4065, 4066, 4073, 4078, 4079, 4088 })
        {
            Assert.Contains(
                第一场景.状态.全局剧情.全局兼容状态,
                项 => 项.名称 == $"整数变量:{编号}" && 项.值 == 1);
        }

        Assert.Contains(
            第一场景.状态.全局剧情.全局兼容状态,
            项 => 项.名称 == "整数变量:4094" && 项.值 == 1);
    }

    [Fact]
    [Trait("类别", "真实模组")]
    public void S00战前剧本直接建立真实九名敌军和全局规则()
    {
        var 模组 = 打开真实模组包();
        if (模组 is null)
        {
            return;
        }

        var 解释器 = new 第一阶段EEX解释器(模组);
        var R状态 = 新游戏状态工厂.建立(模组, 固定本局ID, 固定时间);
        R状态 = 写扩展整数(R状态, 4094, 1);
        R状态 = R状态 with
        {
            队伍与人物 = R状态.队伍与人物 with
            {
                当前队伍人物号 = [0],
                人物 = R状态.队伍与人物.人物
                    .Select((人物, 位置) => 位置 == 0
                        ? 人物 with { 加入状态 = 人物加入状态.已加入 }
                        : 人物)
                    .ToArray(),
            },
        };
        var S状态 = 解释器.装入剧本(
            R状态,
            new 剧本请求(剧本类别.S战场, 0),
            "测试真实S00战前");
        var 结果 = 跑完当前场景(解释器, S状态);
        if (结果.类型 != 剧本推进结果类型.场景结束)
        {
            throw new Xunit.Sdk.XunitException(结果.状态.错误与诊断.最近错误说明);
        }

        var 敌军 = 结果.状态.战场.单位
            .Where(项 => 项.阵营 is 战场阵营.敌军 or 战场阵营.援军)
            .ToArray();
        Assert.Equal(9, 敌军.Length);
        Assert.Contains(敌军, 项 => 项.静态人物号 == 3 && 项.坐标 == new 坐标(7, 3));
        Assert.Contains(敌军, 项 => 项.静态人物号 == 209 && 项.坐标 == new 坐标(8, 11));
        Assert.Contains(
            结果.状态.战场.临时全局值,
            项 => 项.名称 == "最大回合数" && 项.值 == 20);
        Assert.Equal("战场展示完成", 结果.状态.战场.阶段);
        游戏状态核对器.核对(结果.状态, 模组);
    }

    private static 剧本推进结果 跑完当前场景(
        第一阶段EEX解释器 解释器,
        游戏状态 初始)
    {
        var 结果 = 解释器.推进(初始);
        for (var i = 0; i < 200 && 结果.类型 == 剧本推进结果类型.等待; i += 1)
        {
            var 等待 = 结果.等待!;
            var 输入 = 等待.类型 switch
            {
                剧本等待类型.延时 => new 剧本输入(
                    等待.任务ID,
                    经过兼容时间格: long.MaxValue),
                剧本等待类型.文字 => new 剧本输入(等待.任务ID, 已确认: true),
                剧本等待类型.选择 => new 剧本输入(等待.任务ID, 选择位置: 0),
                剧本等待类型.姓名输入 => new 剧本输入(
                    等待.任务ID,
                    输入文字: "金权"),
                _ => new 剧本输入(等待.任务ID, 外部任务已完成: true),
            };
            结果 = 解释器.推进(结果.状态, 输入);
        }

        return 结果;
    }

    private static 只读模组包? 打开真实模组包()
    {
        var 路径 = Environment.GetEnvironmentVariable("E5_TEST_PACKAGE_DIR");
        return string.IsNullOrWhiteSpace(路径) ? null : 只读模组包.打开(路径);
    }

    private static 游戏状态 写扩展整数(游戏状态 状态, int 编号, int 值)
    {
        var 名称 = $"整数变量:{编号}";
        return 状态 with
        {
            全局剧情 = 状态.全局剧情 with
            {
                全局兼容状态 = 状态.全局剧情.全局兼容状态
                    .Where(项 => 项.名称 != 名称)
                    .Append(new 命名整数状态(名称, 值))
                    .ToArray(),
            },
        };
    }
}
