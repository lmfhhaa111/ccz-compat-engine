using System.Security.Cryptography;
using 引擎.核心.模组;
using 引擎.核心.存档;
using 引擎.核心.状态;
using 引擎.导入.当前版本;
using 引擎.导入.模组包;
using 引擎.剧本;
using 引擎.数据.当前版本;
using 引擎.数据.模组包;

namespace 引擎.导入测试;

public sealed class 高编号职业入队测试
{
    private const string 唯一产物祖先 = "D:/BL/个人工具/曹操_新金庸/TTTTTTTTTT";
    private static readonly Guid 固定本局ID = Guid.Parse("6a98ea65-a5ad-46b9-a718-16fbdd2540c5");
    private static readonly DateTimeOffset 固定建立时间 = DateTimeOffset.UnixEpoch;

    [Fact]
    [Trait("类别", "真实模组")]
    public void 公开推进遇到未登记指令按旧合同失败且不新增跟踪()
    {
        const int 未登记指令号 = 0xFF;
        Assert.False(第一阶段命令目录.尝试取得(未登记指令号, out _));
        var 模组目录 = Environment.GetEnvironmentVariable("E5_TEST_MOD_DIR");
        Assert.False(string.IsNullOrWhiteSpace(模组目录));
        var 临时目录 = 建立测试产物目录("career-high-enlist-unknown-r1-");
        try
        {
            var 导入 = 新金庸第一阶段导入器.尝试从目录导入(模组目录!);
            Assert.True(
                导入.成功,
                string.Join(Environment.NewLine, 导入.问题.Select(问题 => $"{问题.代码}: {问题.说明}")));
            var 原R零零 = 导入.值!.剧本.文件.Single(项 => 项.文件 == "R_00.EEX");
            var (_, _, 原模板) = 查找方式零命令(原R零零);
            var 写出 = 新金庸MOD包写入器.尝试写出(
                建立受控未知命令数据集(导入.值, 原模板, 未登记指令号),
                临时目录,
                固定建立时间);
            Assert.True(
                写出.成功,
                string.Join(Environment.NewLine, 写出.问题.Select(问题 => $"{问题.代码}: {问题.说明}")));

            var 模组 = 只读模组包.打开(临时目录);
            var (场景号, 段号, 命令) = 查找全局命令(
                模组.取得剧本("R_00.EEX"),
                原模板.全局序号);
            Assert.Equal(未登记指令号, 命令.指令号);
            var 解释器 = new 第一阶段EEX解释器(模组);
            var 状态 = 新游戏状态工厂.建立(模组, 固定本局ID, 固定建立时间);
            状态 = 解释器.装入剧本(
                状态,
                new 剧本请求(剧本类别.R剧情, 0),
                "未登记指令旧诊断合同");
            状态 = 定位到命令(状态, 场景号, 段号, 命令);
            var 输入随机 = 状态.随机数;

            var 结果 = 解释器.推进(状态, null, 1);

            Assert.Equal(剧本推进结果类型.错误, 结果.类型);
            Assert.Null(结果.等待);
            Assert.Empty(结果.跟踪);
            Assert.Equal(
                $"第一阶段没有登记指令0x{未登记指令号:X2}。 "
                + $"剧本={命令.剧本文件}，偏移=0x{命令.文件内偏移:X}，"
                + $"命令={命令.全局序号}/0x{命令.指令号:X2}，参数数={命令.参数.Count}。",
                结果.状态.错误与诊断.最近错误说明);
            断言随机状态相同(输入随机, 结果.状态.随机数);
        }
        finally
        {
            清理测试产物目录(临时目录, "career-high-enlist-unknown-r1-");
        }
    }

    [Fact]
    [Trait("类别", "真实模组")]
    public void 真实R零零方式零的高编号职业成功归并职业四十并加入队伍()
    {
        var 模组目录 = Environment.GetEnvironmentVariable("E5_TEST_MOD_DIR");
        Assert.False(string.IsNullOrWhiteSpace(模组目录));
        var 临时目录 = 建立测试产物目录("career-high-enlist-r1-");
        try
        {
            var 导入 = 新金庸第一阶段导入器.尝试从目录导入(模组目录!);
            Assert.True(
                导入.成功,
                string.Join(Environment.NewLine, 导入.问题.Select(问题 => $"{问题.代码}: {问题.说明}")));
            var 原R零零 = 导入.值!.剧本.文件.Single(项 => 项.文件 == "R_00.EEX");
            var (_, _, 原命令) = 查找方式零命令(原R零零);
            var 人物号 = Assert.IsType<int>(原命令.参数[0].数值);
            Assert.InRange(人物号, 0, 导入.值.E5.DATA.人物.Count - 1);

            var 写出 = 新金庸MOD包写入器.尝试写出(
                建立受控职业数据集(导入.值, 人物号, byte.MaxValue),
                临时目录,
                固定建立时间);
            Assert.True(
                写出.成功,
                string.Join(Environment.NewLine, 写出.问题.Select(问题 => $"{问题.代码}: {问题.说明}")));

            var 模组 = 只读模组包.打开(临时目录);
            Assert.Equal(byte.MaxValue, 模组.DATA.人物[人物号].职业号);
            Assert.Equal(byte.MaxValue, 模组.DATA.人物[人物号].原始记录[0x1a]);
            var (场景号, 段号, 命令) = 查找方式零命令(模组.取得剧本("R_00.EEX"));
            Assert.Equal(人物号, 命令.参数[0].数值);
            Assert.Equal(0, 命令.参数[1].数值);

            var 解释器 = new 第一阶段EEX解释器(模组);
            var 状态 = 新游戏状态工厂.建立(模组, 固定本局ID, 固定建立时间);
            Assert.Equal(byte.MaxValue, 状态.队伍与人物.人物[人物号].职业号);
            状态 = 解释器.装入剧本(
                状态,
                new 剧本请求(剧本类别.R剧情, 0),
                "高编号职业方式0自然红");
            状态 = 定位到命令(状态, 场景号, 段号, 命令);
            Assert.DoesNotContain(人物号, 状态.队伍与人物.当前队伍人物号);

            var 输入JSON = 模组包Json.序列化(状态);
            var 输入队伍 = 模组包Json.序列化(状态.队伍与人物);
            var 输入人物 = 模组包Json.序列化(状态.队伍与人物.人物[人物号]);
            var 输入随机 = 模组包Json.序列化(状态.随机数);
            var 静态人物 = 模组.DATA.人物[人物号];
            var 最终职业 = 模组.DATA.职业详细[40];
            var 目标等级 = 计算期望入队等级(状态, Assert.IsType<int>(命令.参数[2].数值));
            var 原人物 = 状态.队伍与人物.人物[人物号];
            var 期望武器 = 计算期望复核装备(
                模组,
                最终职业,
                目标等级,
                装备槽位.武器,
                静态人物.初始武器号);
            var 期望防具 = 计算期望复核装备(
                模组,
                最终职业,
                目标等级,
                装备槽位.防具,
                静态人物.初始防具号);
            var 期望辅助 = 建立DATA装备(模组, 静态人物.初始辅助物品号, 目标等级);
            // 旧实现的自然红来自未改真实R_00公开推进；红转绿账本只借用该
            // 原始0x3B模板，通过解释器正式单命令接缝核对命令后状态，
            // 不宣称覆盖真实R_00后续0x3E及完整不中断路线。
            var 结果 = 解释器.执行当前已装入命令(状态);

            if (结果.错误 is not null)
            {
                Assert.Equal(输入JSON, 模组包Json.序列化(状态));
                Assert.Equal(输入队伍, 模组包Json.序列化(结果.状态.队伍与人物));
                Assert.Equal(输入人物, 模组包Json.序列化(结果.状态.队伍与人物.人物[人物号]));
                Assert.Equal(输入随机, 模组包Json.序列化(结果.状态.随机数));
                Assert.Equal(状态.队伍与人物.人物[人物号].武器, 结果.状态.队伍与人物.人物[人物号].武器);
                Assert.Equal(状态.队伍与人物.人物[人物号].防具, 结果.状态.队伍与人物.人物[人物号].防具);
                Assert.Equal(状态.队伍与人物.人物[人物号].辅助, 结果.状态.队伍与人物.人物[人物号].辅助);
            }

            Assert.Null(结果.错误);
            Assert.Equal(0x3B, 结果.命令.指令号);
            Assert.Equal(命令.全局序号, 结果.命令.全局序号);
            Assert.Null(结果.终止类型);
            Assert.False(结果.已经移动指针);
            var 入队人物 = 结果.状态.队伍与人物.人物[人物号];
            Assert.Equal(人物加入状态.已加入, 入队人物.加入状态);
            Assert.Equal(
                状态.队伍与人物.当前队伍人物号.Append(人物号),
                结果.状态.队伍与人物.当前队伍人物号);
            Assert.Equal(40, 入队人物.职业号);
            Assert.Equal(目标等级, 入队人物.等级);
            Assert.Equal(0, 入队人物.经验);
            Assert.Equal(0, 入队人物.职业等级);
            Assert.Equal(静态人物.姓名, 入队人物.姓名);
            Assert.Equal(静态人物.武力, 入队人物.武力);
            Assert.Equal(静态人物.统帅, 入队人物.统帅);
            Assert.Equal(静态人物.智力, 入队人物.智力);
            Assert.Equal(静态人物.敏捷, 入队人物.敏捷);
            Assert.Equal(静态人物.士气, 入队人物.士气);
            Assert.Equal(
                unchecked((uint)(静态人物.初始HP + 目标等级 * 最终职业.HP成长)),
                入队人物.长期HP);
            Assert.Equal(
                unchecked((byte)(静态人物.初始MP + 目标等级 * 最终职业.MP成长)),
                入队人物.长期MP);
            Assert.Empty(入队人物.已学招式);
            Assert.Equal(期望武器, 入队人物.武器);
            Assert.Equal(期望防具, 入队人物.防具);
            Assert.Equal(期望辅助, 入队人物.辅助);
            Assert.Equal(原人物.五维剧情修正WORD, 入队人物.五维剧情修正WORD);
            for (var 位置 = 0; 位置 < 5; 位置 += 1)
            {
                var 修正 = 人物号 <= 102 ? 原人物.五维剧情修正WORD[位置] : 0;
                Assert.Equal(
                    unchecked((ushort)(
                        人物长期能力计算器.计算原版部署正常值(
                            静态人物,
                            最终职业,
                            目标等级,
                            位置)
                        + 修正)),
                    人物长期能力计算器.读取人物长期值(入队人物, 位置));
            }

            断言随机状态相同(状态.随机数, 结果.状态.随机数);
            Assert.Equal(输入随机, 模组包Json.序列化(结果.状态.随机数));
            断言状态序列化往返(结果.状态, 人物号);
        }
        finally
        {
            清理测试产物目录(临时目录, "career-high-enlist-r1-");
        }
    }

    [Theory]
    [Trait("类别", "真实模组")]
    [InlineData(0, 100, 10)]
    [InlineData(1, 0, 10)]
    [InlineData(2, 9, 1)]
    public void 真实零三B模板的受控方式一三分支遵守保留复核和补级合同(
        int 分支,
        int 等级编码,
        int 当前等级)
    {
        var 模组目录 = Environment.GetEnvironmentVariable("E5_TEST_MOD_DIR");
        Assert.False(string.IsNullOrWhiteSpace(模组目录));
        var 临时目录 = 建立测试产物目录($"career-high-enlist-way1-r1-{分支}-");
        try
        {
            var 导入 = 新金庸第一阶段导入器.尝试从目录导入(模组目录!);
            Assert.True(
                导入.成功,
                string.Join(Environment.NewLine, 导入.问题.Select(问题 => $"{问题.代码}: {问题.说明}")));
            var 原R零零 = 导入.值!.剧本.文件.Single(项 => 项.文件 == "R_00.EEX");
            var (_, _, 原模板) = 查找方式零命令(原R零零);
            var 人物号 = Assert.IsType<int>(原模板.参数[0].数值);
            var 受控数据集 = 建立受控方式一数据集(
                导入.值,
                人物号,
                原模板.全局序号,
                等级编码);
            var 写出 = 新金庸MOD包写入器.尝试写出(受控数据集, 临时目录, 固定建立时间);
            Assert.True(
                写出.成功,
                string.Join(Environment.NewLine, 写出.问题.Select(问题 => $"{问题.代码}: {问题.说明}")));

            var 模组 = 只读模组包.打开(临时目录);
            var (场景号, 段号, 命令) = 查找方式一命令(
                模组.取得剧本("R_00.EEX"),
                原模板.全局序号);
            Assert.Equal(0x3B, 命令.指令号);
            Assert.Equal([人物号, 1, 等级编码], 命令.参数.Select(项 => 项.数值));
            var 解释器 = new 第一阶段EEX解释器(模组);
            var 状态 = 新游戏状态工厂.建立(模组, 固定本局ID, 固定建立时间);
            var 静态人物 = 模组.DATA.人物[人物号];
            var 职业80 = 读取运行职业(模组, 80);
            var 非法武器 = 模组.DATA.基础物品
                .Where(项 => 当前版本装备与商店规则.取得装备槽位(项) == 装备槽位.武器)
                .First(项 => !当前版本装备与商店规则.可以装备(职业80, 项));
            var 非法防具 = 模组.DATA.基础物品
                .Where(项 => 当前版本装备与商店规则.取得装备槽位(项) == 装备槽位.防具)
                .First(项 => !当前版本装备与商店规则.可以装备(职业80, 项));
            var 原人物 = 状态.队伍与人物.人物[人物号] with
            {
                加入状态 = 人物加入状态.未加入,
                等级 = 当前等级,
                经验 = 37,
                职业号 = 80,
                职业等级 = 9,
                长期HP = 777,
                长期MP = 88,
                武器 = 当前版本装备生成规则.建立指定装备(非法武器, 当前等级, 2),
                防具 = 当前版本装备生成规则.建立指定装备(非法防具, 当前等级, 3),
                专属剧情状态 = 状态.队伍与人物.人物[人物号].专属剧情状态
                    .Where(项 => !项.名称.StartsWith("人物属性:", StringComparison.Ordinal))
                    .Concat(Enumerable.Range(0, 5).Select(位置 =>
                        new 命名整数状态($"人物属性:{位置}", 200 + 位置 * 11)))
                    .ToArray(),
            };
            var 人物 = 状态.队伍与人物.人物.ToArray();
            人物[人物号] = 原人物;
            状态 = 状态 with
            {
                队伍与人物 = new 队伍与人物状态(
                    状态.队伍与人物.当前队伍人物号.Where(项 => 项 != 人物号).ToArray(),
                    人物),
            };
            状态 = 解释器.装入剧本(状态, new 剧本请求(剧本类别.R剧情, 0), "受控方式1协议边界");
            状态 = 定位到命令(状态, 场景号, 段号, 命令);

            var 输入JSON = 模组包Json.序列化(状态);
            var 输入随机 = 模组包Json.序列化(状态.随机数);
            var 结果 = 解释器.执行当前已装入命令(状态);
            if (结果.错误 is not null)
            {
                Assert.Equal(输入JSON, 模组包Json.序列化(结果.状态));
                Assert.Equal(输入随机, 模组包Json.序列化(结果.状态.随机数));
            }

            Assert.Null(结果.错误);
            Assert.Equal(0x3B, 结果.命令.指令号);
            var 实际 = 结果.状态.队伍与人物.人物[人物号];
            Assert.Equal(人物加入状态.已加入, 实际.加入状态);
            Assert.Contains(人物号, 结果.状态.队伍与人物.当前队伍人物号);
            Assert.Equal(原人物.五维剧情修正WORD, 实际.五维剧情修正WORD);
            Assert.Equal(原人物.辅助, 实际.辅助);

            if (分支 == 0)
            {
                Assert.Equal(原人物 with { 加入状态 = 人物加入状态.已加入 }, 实际);
            }
            else if (分支 == 1)
            {
                Assert.Equal(80, 实际.职业号);
                Assert.Equal(原人物.等级, 实际.等级);
                Assert.Equal(原人物.长期HP, 实际.长期HP);
                Assert.Equal(原人物.长期MP, 实际.长期MP);
                Assert.Equal(原人物.专属剧情状态, 实际.专属剧情状态);
                Assert.Equal(计算期望复核现有装备(模组, 职业80, 当前等级, 装备槽位.武器, 原人物.武器), 实际.武器);
                Assert.Equal(计算期望复核现有装备(模组, 职业80, 当前等级, 装备槽位.防具, 原人物.防具), 实际.防具);
            }
            else
            {
                var 目标等级 = 计算期望入队等级(状态, 等级编码);
                var 职业40 = 读取运行职业(模组, 40);
                var 相差 = 目标等级 - 当前等级;
                Assert.True(相差 > 0);
                Assert.Equal(40, 实际.职业号);
                Assert.Equal(目标等级, 实际.等级);
                Assert.Equal(0, 实际.经验);
                Assert.Equal(unchecked((uint)(原人物.长期HP + 相差 * 职业40.HP成长)), 实际.长期HP);
                Assert.Equal(unchecked((byte)(原人物.长期MP + 相差 * 职业40.MP成长)), 实际.长期MP);
                for (var 位置 = 0; 位置 < 5; 位置 += 1)
                {
                    Assert.Equal(
                        200 + 位置 * 11
                        + 相差 * 人物长期能力计算器.计算原版部署每级成长(静态人物, 职业40, 位置),
                        人物长期能力计算器.读取人物长期值(实际, 位置));
                }
                Assert.Equal(计算期望复核现有装备(模组, 职业40, 目标等级, 装备槽位.武器, 原人物.武器), 实际.武器);
                Assert.Equal(计算期望复核现有装备(模组, 职业40, 目标等级, 装备槽位.防具, 原人物.防具), 实际.防具);
                断言状态序列化往返(结果.状态, 人物号);
            }

            断言随机状态相同(状态.随机数, 结果.状态.随机数);
            Assert.Equal(输入随机, 模组包Json.序列化(结果.状态.随机数));
        }
        finally
        {
            清理测试产物目录(临时目录, $"career-high-enlist-way1-r1-{分支}-");
        }
    }

    [Theory]
    [Trait("类别", "真实模组")]
    [InlineData(102)]
    [InlineData(103)]
    public void 正式零三八修正后方式零按人物一零二边界消费当前WORD(int 人物号)
    {
        const int 修正值 = 321;
        var 模组目录 = Environment.GetEnvironmentVariable("E5_TEST_MOD_DIR");
        Assert.False(string.IsNullOrWhiteSpace(模组目录));
        var 临时目录 = 建立测试产物目录($"career-high-enlist-word-r1-{人物号}-");
        try
        {
            var 导入 = 新金庸第一阶段导入器.尝试从目录导入(模组目录!);
            Assert.True(导入.成功, string.Join(Environment.NewLine, 导入.问题.Select(问题 => 问题.说明)));
            var 写出 = 新金庸MOD包写入器.尝试写出(
                建立受控修正后方式零数据集(导入.值!, 人物号, 修正值),
                临时目录,
                固定建立时间);
            Assert.True(写出.成功, string.Join(Environment.NewLine, 写出.问题.Select(问题 => 问题.说明)));

            var 模组 = 只读模组包.打开(临时目录);
            var 剧本 = 模组.取得剧本("R_00.EEX");
            var (修正场景, 修正段, 修正命令) = 查找受控命令(剧本, 0x38, 人物号);
            var (入队场景, 入队段, 入队命令) = 查找受控命令(剧本, 0x3B, 人物号);
            var 解释器 = new 第一阶段EEX解释器(模组);
            var 状态 = 新游戏状态工厂.建立(模组, 固定本局ID, 固定建立时间);
            var 人物 = 状态.队伍与人物.人物.ToArray();
            var 预置修正 = 人物[人物号].五维剧情修正WORD.ToArray();
            if (人物号 > 102)
            {
                预置修正[0] = 777;
            }
            人物[人物号] = 人物[人物号] with
            {
                加入状态 = 人物加入状态.暂时离队,
                五维剧情修正WORD = 预置修正,
            };
            状态 = 状态 with
            {
                队伍与人物 = new 队伍与人物状态(
                    状态.队伍与人物.当前队伍人物号.Where(项 => 项 != 人物号).ToArray(),
                    人物),
            };
            状态 = 解释器.装入剧本(状态, new 剧本请求(剧本类别.R剧情, 0), "受控0x38后方式0修正边界");
            状态 = 定位到命令(状态, 修正场景, 修正段, 修正命令);
            var 原修正 = 状态.队伍与人物.人物[人物号].五维剧情修正WORD.ToArray();
            var 原随机 = 状态.随机数;
            var 修正结果 = 解释器.执行当前已装入命令(状态);
            Assert.Null(修正结果.错误);
            var 修正后人物 = 修正结果.状态.队伍与人物.人物[人物号];
            Assert.Equal(
                人物号 <= 102 ? 修正值 : 原修正[0],
                修正后人物.五维剧情修正WORD[0]);

            var 修正回读状态 = 正式写出并读回(
                修正结果.状态,
                模组,
                Path.Combine(临时目录, "修正边界存档"),
                $"人物{人物号}修正WORD边界");
            Assert.Equal(
                修正后人物.五维剧情修正WORD,
                修正回读状态.队伍与人物.人物[人物号].五维剧情修正WORD);

            var 入队入口 = 定位到命令(修正回读状态, 入队场景, 入队段, 入队命令);
            var 入队结果 = 解释器.执行当前已装入命令(入队入口);
            Assert.Null(入队结果.错误);
            var 入队人物 = 入队结果.状态.队伍与人物.人物[人物号];
            var 静态人物 = 模组.DATA.人物[人物号];
            var 职业40 = 读取运行职业(模组, 40);
            var 期望修正 = 人物号 <= 102 ? 修正值 : 0;
            Assert.Equal(修正后人物.五维剧情修正WORD, 入队人物.五维剧情修正WORD);
            Assert.Equal(
                unchecked((ushort)(
                    人物长期能力计算器.计算原版部署正常值(静态人物, 职业40, 入队人物.等级, 0)
                    + 期望修正)),
                人物长期能力计算器.读取人物长期值(入队人物, 0));
            断言随机状态相同(原随机, 入队结果.状态.随机数);
        }
        finally
        {
            清理测试产物目录(临时目录, $"career-high-enlist-word-r1-{人物号}-");
        }
    }

    private static string 建立测试产物目录(string 前缀) =>
        Path.Combine(取得测试产物根(), $"{前缀}{Guid.NewGuid():N}");

    private static void 清理测试产物目录(string 目录, string 前缀)
    {
        var 完整目录 = Path.GetFullPath(目录);
        var 产物根 = 取得测试产物根();
        if (Directory.Exists(完整目录)
            && string.Equals(Path.GetDirectoryName(完整目录), 产物根, StringComparison.OrdinalIgnoreCase)
            && Path.GetFileName(完整目录).StartsWith(前缀, StringComparison.Ordinal))
        {
            Directory.Delete(完整目录, recursive: true);
        }
    }

    private static string 取得测试产物根()
    {
        var 原始根 = Environment.GetEnvironmentVariable("E5_TEST_ARTIFACT_DIR");
        if (string.IsNullOrWhiteSpace(原始根) || !Path.IsPathFullyQualified(原始根))
        {
            throw new InvalidOperationException("E5_TEST_ARTIFACT_DIR必须是唯一产物根内的绝对路径。");
        }

        var 完整根 = Path.TrimEndingDirectorySeparator(Path.GetFullPath(原始根));
        var 祖先 = Path.TrimEndingDirectorySeparator(Path.GetFullPath(唯一产物祖先));
        var 祖先前缀 = 祖先 + Path.DirectorySeparatorChar;
        if (!string.Equals(完整根, 祖先, StringComparison.OrdinalIgnoreCase)
            && !完整根.StartsWith(祖先前缀, StringComparison.OrdinalIgnoreCase))
        {
            throw new InvalidOperationException("E5_TEST_ARTIFACT_DIR越出唯一产物根。");
        }

        Directory.CreateDirectory(完整根);
        return 完整根;
    }

    private static int 计算期望入队等级(游戏状态 状态, int 等级编码)
    {
        var 已加入等级 = 状态.队伍与人物.人物
            .Where(项 => 项.静态人物号 < 127 && 项.加入状态 == 人物加入状态.已加入)
            .Select(项 => 项.等级)
            .ToArray();
        var 平均等级 = 已加入等级.Length == 0
            ? 1
            : Math.Max(1, 已加入等级.Sum() / 已加入等级.Length);
        var 目标 = 等级编码 <= 99
            ? Math.Min(99, 平均等级 + 等级编码)
            : Math.Max(0, 平均等级 - (等级编码 - 99));
        return Math.Max(1, 目标);
    }

    private static 装备运行状态 计算期望复核装备(
        只读模组包 模组,
        DATA职业详细 职业,
        int 人物等级,
        装备槽位 槽位,
        byte DATA物品号)
    {
        var DATA装备 = 建立DATA装备(模组, DATA物品号, 人物等级);
        if (DATA装备.物品号 is not int 物品号
            || 当前版本装备与商店规则.可以装备(职业, 模组.物品[物品号]))
        {
            return DATA装备;
        }

        return 当前版本装备生成规则.生成默认装备(
            模组.DATA,
            职业,
            人物等级,
            槽位,
            降低一小级: true,
            DATA装备);
    }

    private static 装备运行状态 建立DATA装备(
        只读模组包 模组,
        byte 物品号,
        int 人物等级) =>
        物品号 == byte.MaxValue
            ? 当前版本装备生成规则.空槽()
            : 当前版本装备生成规则.建立指定装备(
                模组.DATA.基础物品[物品号],
                人物等级,
                0);

    private static void 断言随机状态相同(随机数状态 期望, 随机数状态 实际)
    {
        Assert.Equal(期望.全局随机状态, 实际.全局随机状态);
        Assert.Equal(期望.当前回合概率表, 实际.当前回合概率表);
        Assert.Equal(期望.我方表位置, 实际.我方表位置);
        Assert.Equal(期望.敌方表位置, 实际.敌方表位置);
        Assert.Equal(期望.当前使用方, 实际.当前使用方);
        Assert.Equal(期望.随机消耗序号, 实际.随机消耗序号);
        Assert.Equal(期望.当前动作, 实际.当前动作);
        Assert.Equal(期望.攻击轮次, 实际.攻击轮次);
        Assert.Equal(期望.目标位置, 实际.目标位置);
        Assert.Equal(期望.概率来源阶段, 实际.概率来源阶段);
    }

    private static void 断言状态序列化往返(游戏状态 状态, int 人物号)
    {
        var 字节 = 模组包Json.序列化(状态);
        var 回读 = 模组包Json.反序列化<游戏状态>(字节);
        Assert.NotSame(状态, 回读);
        Assert.Equal(字节, 模组包Json.序列化(回读));
        Assert.Equal(
            模组包Json.序列化(状态.队伍与人物.人物[人物号]),
            模组包Json.序列化(回读.队伍与人物.人物[人物号]));
        Assert.Equal(状态.队伍与人物.当前队伍人物号, 回读.队伍与人物.当前队伍人物号);
        断言随机状态相同(状态.随机数, 回读.随机数);
    }

    private static 游戏状态 正式写出并读回(
        游戏状态 状态,
        只读模组包 模组,
        string 目录,
        string 原因)
    {
        var 写出 = 新引擎存档写入器.保存(
            状态,
            模组,
            目录,
            null,
            原因,
            "",
            固定建立时间,
            Guid.Parse("bfb278e6-bec2-43c5-85e1-460c59697543"));
        var 读取 = 新引擎存档读取器.尝试读取(写出.文件路径, 模组);
        Assert.True(读取.成功, 读取.错误?.说明);
        Assert.NotNull(读取.状态);
        Assert.NotSame(状态, 读取.状态);
        Assert.Equal(模组包Json.序列化(状态), 模组包Json.序列化(读取.状态));
        return 读取.状态;
    }

    private static 新金庸第一阶段数据集 建立受控未知命令数据集(
        新金庸第一阶段数据集 原数据集,
        EEX命令 原模板,
        int 未登记指令号)
    {
        var 原R零零 = 原数据集.剧本.文件.Single(项 => 项.文件 == "R_00.EEX");
        var 未知命令 = 原模板 with { 指令号 = 未登记指令号 };
        var 替换 = new Dictionary<int, EEX命令>
        {
            [原模板.全局序号] = 未知命令,
        };
        var 受控R零零 = 原R零零 with
        {
            场景 = 原R零零.场景.Select(场景 => 场景 with
            {
                段 = 场景.段.Select(段 => 段 with
                {
                    命令 = 段.命令.Select(命令 => 替换受控命令(命令, 替换)).ToArray(),
                }).ToArray(),
            }).ToArray(),
        };
        return 写回受控R零零(原数据集, 受控R零零, "未登记命令公开推进旧诊断合同");
    }

    private static 新金庸第一阶段数据集 建立受控修正后方式零数据集(
        新金庸第一阶段数据集 原数据集,
        int 人物号,
        int 修正值)
    {
        var DATA受控 = 建立受控职业数据集(原数据集, 人物号, byte.MaxValue);
        var 原R零零 = DATA受控.剧本.文件.Single(项 => 项.文件 == "R_00.EEX");
        var (_, _, 原入队模板) = 查找方式零命令(原R零零);
        var 原后续模板 = 展平命令(原R零零.场景.SelectMany(场景 => 场景.段).SelectMany(段 => 段.命令))
            .Single(项 => 项.全局序号 == 原入队模板.全局序号 + 1);
        var 修正模板 = DATA受控.剧本.文件
            .SelectMany(剧本 => 剧本.场景)
            .SelectMany(场景 => 场景.段)
            .SelectMany(段 => 展平命令(段.命令))
            .First(项 => 项.指令号 == 0x38 && 项.参数.Count == 4);
        var 受控修正 = 修正模板 with
        {
            剧本文件 = "R_00.EEX",
            全局序号 = 原入队模板.全局序号,
            段内序号 = 原入队模板.段内序号,
            文件内偏移 = 原入队模板.文件内偏移,
            存储字节数 = 原入队模板.存储字节数,
            参数 = 改参数(修正模板.参数, [人物号, 0, 1, 修正值]),
            子块 = null,
            跳转目标全局序号 = null,
            跳转原始位移 = null,
        };
        var 受控入队 = 原入队模板 with
        {
            全局序号 = 原后续模板.全局序号,
            段内序号 = 原后续模板.段内序号,
            文件内偏移 = 原后续模板.文件内偏移,
            存储字节数 = 原后续模板.存储字节数,
            参数 = 改参数(原入队模板.参数, [人物号, 0, 0]),
        };
        var 替换 = new Dictionary<int, EEX命令>
        {
            [受控修正.全局序号] = 受控修正,
            [受控入队.全局序号] = 受控入队,
        };
        var 受控R零零 = 原R零零 with
        {
            场景 = 原R零零.场景.Select(场景 => 场景 with
            {
                段 = 场景.段.Select(段 => 段 with
                {
                    命令 = 段.命令.Select(命令 => 替换受控命令(命令, 替换)).ToArray(),
                }).ToArray(),
            }).ToArray(),
        };
        return 写回受控R零零(DATA受控, 受控R零零, "真实0x38/0x3B模板的受控typed顺序边界");
    }

    private static EEX参数[] 改参数(IReadOnlyList<EEX参数> 参数, int[] 数值)
    {
        Assert.Equal(数值.Length, 参数.Count);
        return 参数.Select((项, 位置) => 项 with { 数值 = 数值[位置] }).ToArray();
    }

    private static EEX命令 替换受控命令(EEX命令 命令, IReadOnlyDictionary<int, EEX命令> 替换)
    {
        if (替换.TryGetValue(命令.全局序号, out var 新命令))
        {
            return 新命令;
        }

        return 命令.子块 is null
            ? 命令
            : 命令 with
            {
                子块 = 命令.子块 with
                {
                    命令 = 命令.子块.命令.Select(项 => 替换受控命令(项, 替换)).ToArray(),
                },
            };
    }

    private static 新金庸第一阶段数据集 写回受控R零零(
        新金庸第一阶段数据集 数据集,
        EEX剧本 受控R零零,
        string 身份)
    {
        var 来源字节 = 模组包Json.序列化(受控R零零);
        var 来源SHA = Convert.ToHexStringLower(SHA256.HashData(来源字节));
        return 数据集 with
        {
            剧本 = 数据集.剧本 with
            {
                文件 = 数据集.剧本.文件.Select(项 => 项.文件 == "R_00.EEX" ? 受控R零零 : 项).ToArray(),
            },
            原始文件 = 数据集.原始文件.Select(项 =>
                string.Equals(Path.GetFileName(项.相对路径.Replace('\\', '/')), "R_00.EEX", StringComparison.OrdinalIgnoreCase)
                    ? 项 with { 字节数 = 来源字节.Length, SHA256 = 来源SHA, 职责 = 身份 }
                    : 项).ToArray(),
        };
    }

    private static (int 场景号, int 段号, EEX命令 命令) 查找受控命令(
        EEX剧本 剧本,
        int 指令号,
        int 人物号)
    {
        foreach (var 场景 in 剧本.场景)
        {
            foreach (var 段 in 场景.段)
            {
                var 命令 = 展平命令(段.命令).SingleOrDefault(项 =>
                    项.指令号 == 指令号 && 项.参数.Count > 0 && 项.参数[0].数值 == 人物号);
                if (命令 is not null)
                {
                    return (场景.场景号, 段.段号, 命令);
                }
            }
        }
        throw new Xunit.Sdk.XunitException($"受控R_00没有人物{人物号}的0x{指令号:X2}命令。");
    }

    private static (int 场景号, int 段号, EEX命令 命令) 查找全局命令(
        EEX剧本 剧本,
        int 全局序号)
    {
        foreach (var 场景 in 剧本.场景)
        {
            foreach (var 段 in 场景.段)
            {
                var 命令 = 展平命令(段.命令).SingleOrDefault(项 => 项.全局序号 == 全局序号);
                if (命令 is not null)
                {
                    return (场景.场景号, 段.段号, 命令);
                }
            }
        }
        throw new Xunit.Sdk.XunitException($"受控R_00没有全局序号{全局序号}命令。");
    }

    private static 新金庸第一阶段数据集 建立受控方式一数据集(
        新金庸第一阶段数据集 原数据集,
        int 人物号,
        int 模板全局序号,
        int 等级编码)
    {
        var DATA受控 = 建立受控职业数据集(原数据集, 人物号, 80);
        var 可辨武器 = DATA受控.E5.DATA.基础物品
            .First(项 => 当前版本装备与商店规则.取得装备槽位(项) == 装备槽位.武器);
        var 可辨防具 = DATA受控.E5.DATA.基础物品
            .First(项 => 当前版本装备与商店规则.取得装备槽位(项) == 装备槽位.防具);
        var 首地形原始 = DATA受控.E5.DATA.职业地形[0].原始记录.ToArray();
        // 详细职业80从8960窗口偏移2800开始读取，恰落在首条60字节职业地形记录。
        // 仅把两个受控装备类型对应的+9..34许可字节清零，使“执行过复核”可观察。
        首地形原始[9 + 可辨武器.类型] = 0;
        首地形原始[9 + 可辨防具.类型] = 0;
        var 职业地形 = DATA受控.E5.DATA.职业地形.ToArray();
        职业地形[0] = 职业地形[0] with { 原始记录 = 首地形原始 };
        var DATA = DATA受控.E5.DATA with { 职业地形 = 职业地形 };
        var DATA来源SHA = 计算受控DATA来源SHA(DATA);
        DATA受控 = DATA受控 with
        {
            E5 = DATA受控.E5 with
            {
                DATA = DATA,
                原始文件 = 同步DATA来源SHA(DATA受控.E5.原始文件, DATA来源SHA),
            },
            原始文件 = 同步DATA来源SHA(DATA受控.原始文件, DATA来源SHA),
        };
        var 原R零零 = DATA受控.剧本.文件.Single(项 => 项.文件 == "R_00.EEX");
        var 受控R零零 = 原R零零 with
        {
            场景 = 原R零零.场景.Select(场景 => 场景 with
            {
                段 = 场景.段.Select(段 => 段 with
                {
                    命令 = 段.命令
                        .Select(命令 => 替换方式一参数(命令, 模板全局序号, 人物号, 等级编码))
                        .ToArray(),
                }).ToArray(),
            }).ToArray(),
        };
        var 受控来源字节 = 模组包Json.序列化(受控R零零);
        var 受控来源SHA = Convert.ToHexStringLower(SHA256.HashData(受控来源字节));
        var 原始文件 = DATA受控.原始文件.Select(项 =>
            string.Equals(
                Path.GetFileName(项.相对路径.Replace('\\', '/')),
                "R_00.EEX",
                StringComparison.OrdinalIgnoreCase)
                ? 项 with
                {
                    字节数 = 受控来源字节.Length,
                    SHA256 = 受控来源SHA,
                    职责 = "真实0x3B模板的受控typed协议边界；不冒充原始EEX文件身份",
                }
                : 项).ToArray();
        return DATA受控 with
        {
            剧本 = DATA受控.剧本 with
            {
                文件 = DATA受控.剧本.文件
                    .Select(项 => 项.文件 == "R_00.EEX" ? 受控R零零 : 项)
                    .ToArray(),
            },
            原始文件 = 原始文件,
        };
    }

    private static EEX命令 替换方式一参数(
        EEX命令 命令,
        int 模板全局序号,
        int 人物号,
        int 等级编码)
    {
        var 子块 = 命令.子块 is null
            ? null
            : 命令.子块 with
            {
                命令 = 命令.子块.命令
                    .Select(子命令 => 替换方式一参数(子命令, 模板全局序号, 人物号, 等级编码))
                    .ToArray(),
            };
        if (命令.全局序号 != 模板全局序号)
        {
            return 命令 with { 子块 = 子块 };
        }

        Assert.Equal(0x3B, 命令.指令号);
        Assert.Equal(3, 命令.参数.Count);
        var 数值 = new[] { 人物号, 1, 等级编码 };
        return 命令 with
        {
            参数 = 命令.参数.Select((参数, 位置) => 参数 with { 数值 = 数值[位置] }).ToArray(),
            子块 = 子块,
        };
    }

    private static DATA职业详细 读取运行职业(只读模组包 模组, int 职业号)
    {
        const int 职业记录字节数 = 35;
        var 原版职业号 = unchecked((byte)职业号);
        var 偏移 = 原版职业号 * 职业记录字节数;
        var 原始 = 模组.职业兼容窗口.窗口字节
            .Skip(偏移)
            .Take(职业记录字节数)
            .ToArray();
        Assert.Equal(职业记录字节数, 原始.Length);
        return new DATA职业详细(
            原版职业号,
            原始[0],
            原始[1],
            原始[2..7],
            原始[7],
            原始[8],
            原始[9..35],
            原始);
    }

    private static 装备运行状态 计算期望复核现有装备(
        只读模组包 模组,
        DATA职业详细 职业,
        int 人物等级,
        装备槽位 槽位,
        装备运行状态 原槽位)
    {
        if (原槽位.物品号 is not int 物品号
            || 当前版本装备与商店规则.可以装备(职业, 模组.物品[物品号]))
        {
            return 原槽位;
        }

        return 当前版本装备生成规则.生成默认装备(
            模组.DATA,
            职业,
            人物等级,
            槽位,
            降低一小级: true,
            原槽位);
    }

    private static 新金庸第一阶段数据集 建立受控职业数据集(
        新金庸第一阶段数据集 原数据集,
        int 人物号,
        byte 职业号)
    {
        var 原人物 = 原数据集.E5.DATA.人物[人物号];
        var 原始记录 = 原人物.原始记录.ToArray();
        原始记录[0x1a] = 职业号;
        var 受控人物 = 原人物 with { 职业号 = 职业号, 原始记录 = 原始记录 };
        var 人物 = 原数据集.E5.DATA.人物
            .Select(项 => 项.人物号 == 人物号 ? 受控人物 : 项)
            .ToArray();
        var DATA = 原数据集.E5.DATA with { 人物 = 人物 };
        // 真实MOD正式导入后形成的受控测试数据集身份；不声称对应真实重打包DATA.E5。
        var DATA来源SHA = 计算受控DATA来源SHA(DATA);
        return 原数据集 with
        {
            E5 = 原数据集.E5 with
            {
                DATA = DATA,
                原始文件 = 同步DATA来源SHA(原数据集.E5.原始文件, DATA来源SHA),
            },
            原始文件 = 同步DATA来源SHA(原数据集.原始文件, DATA来源SHA),
        };
    }

    private static string 计算受控DATA来源SHA(DATA字段表 DATA) =>
        Convert.ToHexStringLower(SHA256.HashData(
            DATA.人物.SelectMany(项 => 项.原始记录)
                .Concat(DATA.职业详细.SelectMany(项 => 项.原始记录))
                .Concat(DATA.职业地形.SelectMany(项 => 项.原始记录))
                .Concat(DATA.招式.SelectMany(项 => 项.原始记录))
                .ToArray()));

    private static 原始文件清单项[] 同步DATA来源SHA(
        IReadOnlyList<原始文件清单项> 原始文件,
        string DATA来源SHA) =>
        原始文件
            .Select(项 => string.Equals(
                项.相对路径.Replace('\\', '/').Split('/')[^1],
                "DATA.E5",
                StringComparison.OrdinalIgnoreCase)
                ? 项 with { SHA256 = DATA来源SHA }
                : 项)
            .ToArray();

    private static (int 场景号, int 段号, EEX命令 命令) 查找方式零命令(EEX剧本 剧本)
    {
        foreach (var 场景 in 剧本.场景)
        {
            foreach (var 段 in 场景.段)
            {
                var 命令 = 展平命令(段.命令).FirstOrDefault(项 =>
                    项.指令号 == 0x3B
                    && 项.参数.Count == 3
                    && 项.参数[1].数值 == 0);
                if (命令 is not null)
                {
                    return (场景.场景号, 段.段号, 命令);
                }
            }
        }

        throw new Xunit.Sdk.XunitException("真实R_00.EEX没有方式0的0x3B人物加入命令。");
    }

    private static (int 场景号, int 段号, EEX命令 命令) 查找方式一命令(
        EEX剧本 剧本,
        int 模板全局序号)
    {
        foreach (var 场景 in 剧本.场景)
        {
            foreach (var 段 in 场景.段)
            {
                var 命令 = 展平命令(段.命令).SingleOrDefault(项 =>
                    项.全局序号 == 模板全局序号
                    && 项.指令号 == 0x3B
                    && 项.参数.Count == 3
                    && 项.参数[1].数值 == 1);
                if (命令 is not null)
                {
                    return (场景.场景号, 段.段号, 命令);
                }
            }
        }

        throw new Xunit.Sdk.XunitException("受控R_00.EEX没有真实模板派生的方式1命令。");
    }

    private static IEnumerable<EEX命令> 展平命令(IEnumerable<EEX命令> 命令)
    {
        foreach (var 当前 in 命令)
        {
            yield return 当前;
            if (当前.子块 is null)
            {
                continue;
            }

            foreach (var 子命令 in 展平命令(当前.子块.命令))
            {
                yield return 子命令;
            }
        }
    }

    private static 游戏状态 定位到命令(
        游戏状态 状态,
        int 场景号,
        int 段号,
        EEX命令 命令) =>
        状态 with
        {
            剧本解释器 = 状态.剧本解释器 with
            {
                场景号 = 场景号,
                段号 = 段号,
                事件路径 = [],
                栈 = [],
                当前命令全局序号 = 命令.全局序号,
                当前命令原文件偏移 = 命令.文件内偏移,
                等待类型 = 剧本等待类型.无,
                等待任务ID = null,
                等待数据 = null,
            },
        };
}
