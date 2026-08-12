using System.Buffers.Binary;
using System.Security.Cryptography;
using 引擎.核心.模组;
using 引擎.核心.存档;
using 引擎.核心.状态;
using 引擎.导入.当前版本;
using 引擎.导入.模组包;
using 引擎.数据.当前版本;
using 引擎.数据.模组包;

namespace 引擎.导入测试;

public sealed class 原版静态人物装入测试
{
    private const string 唯一产物祖先 = "D:/BL/个人工具/曹操_新金庸/TTTTTTTTTT";
    private static readonly Guid 固定本局ID = Guid.Parse("8d7dfd73-b4f5-4fa8-88dd-f285efbe9f2d");
    private static readonly DateTimeOffset 固定建立时间 = DateTimeOffset.UnixEpoch;

    [Theory]
    [InlineData(79, 0, false)]
    [InlineData(80, 0, false)]
    [InlineData(128, 0, false)]
    [InlineData(255, 0, false)]
    [InlineData(80, 103, false)]
    [InlineData(79, 0, true)]
    [Trait("类别", "真实模组")]
    public void 真实模组正式导入后的受控数据集按原版静态记录装入(
        byte 职业号,
        int 人物号,
        bool 空装备)
    {
        var 模组目录 = Environment.GetEnvironmentVariable("E5_TEST_MOD_DIR");
        Assert.False(string.IsNullOrWhiteSpace(模组目录));
        var 临时根目录 = 建立测试产物目录("career-high-newgame-static-r1-");
        var 职业八十目录 = Path.Combine(临时根目录, "职业80");
        var 控制目录 = Path.Combine(临时根目录, "职业79控制");
        try
        {
            var 导入 = 新金庸第一阶段导入器.尝试从目录导入(模组目录!);
            Assert.True(
                导入.成功,
                string.Join(Environment.NewLine, 导入.问题.Select(问题 => $"{问题.代码}: {问题.说明}")));
            var 受控数据集 = 建立受控人物数据集(
                导入.值!,
                职业号,
                人物号,
                扰动职业表: true,
                空装备: 空装备);
            var 写出 = 新金庸MOD包写入器.尝试写出(
                受控数据集,
                职业八十目录,
                DateTimeOffset.UnixEpoch);
            Assert.True(
                写出.成功,
                string.Join(Environment.NewLine, 写出.问题.Select(问题 => $"{问题.代码}: {问题.说明}")));

            var 控制写出 = 新金庸MOD包写入器.尝试写出(
                建立受控人物数据集(导入.值!, 79, 人物号, 空装备: 空装备),
                控制目录,
                DateTimeOffset.UnixEpoch);
            Assert.True(
                控制写出.成功,
                string.Join(Environment.NewLine, 控制写出.问题.Select(问题 => $"{问题.代码}: {问题.说明}")));

            var 模组 = 只读模组包.打开(职业八十目录);
            var 控制模组 = 只读模组包.打开(控制目录);
            var 静态人物 = 模组.DATA.人物[人物号];
            Assert.Equal(职业号, 静态人物.职业号);
            Assert.Equal(职业号, 静态人物.原始记录[0x1a]);
            Assert.Equal([31, 37, 43, 49, 55],
                new[] { 静态人物.武力, 静态人物.统帅, 静态人物.智力, 静态人物.敏捷, 静态人物.士气 });
            Assert.Equal(ushort.MaxValue, 静态人物.初始HP);
            Assert.Equal(byte.MaxValue, 静态人物.初始MP);
            Assert.Equal(0, 静态人物.初始级别);
            Assert.Equal(空装备 ? byte.MaxValue : (byte)9, 静态人物.初始武器号);
            Assert.Equal(空装备 ? byte.MaxValue : (byte)57, 静态人物.初始防具号);
            Assert.Equal(空装备 ? byte.MaxValue : (byte)103, 静态人物.初始辅助物品号);

            游戏状态? 状态 = 新游戏状态工厂.建立(模组, 固定本局ID, 固定建立时间);
            var 控制状态 = 新游戏状态工厂.建立(控制模组, 固定本局ID, 固定建立时间);
            Assert.Equal(固定本局ID, 状态.身份与版本.本局ID);
            Assert.Equal(固定建立时间, 状态.身份与版本.新游戏建立时间);
            var 人物 = 状态.队伍与人物.人物[人物号];
            var 控制人物 = 控制状态.队伍与人物.人物[人物号];
            Assert.Equal(职业号, 人物.职业号);
            Assert.Equal(1, 人物.等级);
            Assert.Equal(73, 人物.经验);
            Assert.Equal([31, 37, 43, 49, 55],
                new[] { 人物.武力, 人物.统帅, 人物.智力, 人物.敏捷, 人物.士气 });
            Assert.Equal(
                [31, 37, 43, 49, 55],
                Enumerable.Range(0, 5)
                    .Select(位置 => 人物.专属剧情状态.Single(
                        项 => 项.名称 == $"人物属性:{位置}").值)
                    .ToArray());
            Assert.Equal(500, 人物.长期HP);
            Assert.Equal(250, 人物.长期MP);
            Assert.Equal(
                空装备 ? new 装备运行状态(null, 0, 0) : new 装备运行状态(9, 2, 1),
                人物.武器);
            Assert.Equal(
                空装备 ? new 装备运行状态(null, 0, 0) : new 装备运行状态(57, 2, 1),
                人物.防具);
            // nullable状态没有“空辅助但元数据仍FF/FF”的承载位；空槽冻结为null/0/0。
            Assert.Equal(
                空装备
                    ? new 装备运行状态(null, 0, 0)
                    : new 装备运行状态(103, byte.MaxValue, byte.MaxValue),
                人物.辅助);
            Assert.Equal(控制人物.五维剧情修正WORD, 人物.五维剧情修正WORD);
            Assert.Equal(
                模组包Json.序列化(控制状态.随机数),
                模组包Json.序列化(状态.随机数));
            var 规范人物 = 状态.队伍与人物.人物
                .Select(项 => 项.静态人物号 == 人物号 ? 项 with { 职业号 = 79 } : 项)
                .ToArray();
            var 规范状态 = 状态 with
            {
                身份与版本 = 控制状态.身份与版本,
                队伍与人物 = 状态.队伍与人物 with { 人物 = 规范人物 },
            };
            Assert.Equal(模组包Json.序列化(控制状态), 模组包Json.序列化(规范状态));

            if (职业号 == byte.MaxValue && 人物号 == 0)
            {
                var 保存前字节 = 模组包Json.序列化(状态);
                var 旧对象 = new WeakReference<游戏状态>(状态);
                var 写出存档 = 新引擎存档写入器.保存(
                    状态,
                    模组,
                    Path.Combine(临时根目录, "存档"),
                    null,
                    "职业255静态人物装入",
                    "",
                    固定建立时间,
                    Guid.Parse("e5d4a4a9-c07c-4e84-b4f2-6c22fdf99e2b"));
                状态 = null;
                var 读取 = 新引擎存档读取器.尝试读取(写出存档.文件路径, 模组);
                Assert.True(读取.成功, 读取.错误?.说明);
                Assert.NotNull(读取.状态);
                Assert.False(
                    旧对象.TryGetTarget(out var 旧目标)
                    && ReferenceEquals(旧目标, 读取.状态));
                Assert.Equal(保存前字节, 模组包Json.序列化(读取.状态));
            }
        }
        finally
        {
            清理测试产物目录(临时根目录, "career-high-newgame-static-r1-");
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

    private static 新金庸第一阶段数据集 建立受控人物数据集(
        新金庸第一阶段数据集 原数据集,
        byte 职业号,
        int 人物号,
        bool 扰动职业表 = false,
        bool 空装备 = false)
    {
        var 原人物 = 原数据集.E5.DATA.人物[人物号];
        var 原始记录 = 原人物.原始记录.ToArray();
        byte[] 五维 = [31, 37, 43, 49, 55];
        五维.CopyTo(原始记录, 0x12);
        BinaryPrimitives.WriteUInt16LittleEndian(原始记录.AsSpan(0x17, 2), ushort.MaxValue);
        原始记录[0x19] = byte.MaxValue;
        原始记录[0x1a] = 职业号;
        原始记录[0x1b] = 0;
        原始记录[0x1c] = 73;
        原始记录[0x1d] = 空装备 ? byte.MaxValue : (byte)9;
        原始记录[0x1e] = 空装备 ? byte.MaxValue : (byte)57;
        原始记录[0x1f] = 空装备 ? byte.MaxValue : (byte)103;
        var 受控人物 = 原人物 with
        {
            武力 = 五维[0],
            统帅 = 五维[1],
            智力 = 五维[2],
            敏捷 = 五维[3],
            士气 = 五维[4],
            初始HP = ushort.MaxValue,
            初始MP = byte.MaxValue,
            职业号 = 职业号,
            初始级别 = 0,
            初始经验 = 73,
            初始武器号 = 空装备 ? byte.MaxValue : (byte)9,
            初始防具号 = 空装备 ? byte.MaxValue : (byte)57,
            初始辅助物品号 = 空装备 ? byte.MaxValue : (byte)103,
            原始记录 = 原始记录,
        };
        var 人物 = 原数据集.E5.DATA.人物
            .Select(项 => 项.人物号 == 受控人物.人物号 ? 受控人物 : 项)
            .ToArray();
        var 职业详细 = 原数据集.E5.DATA.职业详细.ToArray();
        if (扰动职业表)
        {
            var 位置 = Math.Min(职业号, (byte)(职业详细.Length - 1));
            var 原职业 = 职业详细[位置];
            var 职业原始 = 原职业.原始记录.ToArray();
            职业原始[0] ^= 0x5a;
            职业原始[7] ^= 0xa5;
            职业详细[位置] = 原职业 with
            {
                移动力 = 职业原始[0],
                HP成长 = 职业原始[7],
                原始记录 = 职业原始,
            };
        }
        var DATA = 原数据集.E5.DATA with { 人物 = 人物, 职业详细 = 职业详细 };
        // 这是“真实MOD正式导入后的受控测试数据集”身份，不声称对应一份
        // 重新封装的真实DATA.E5；输出转换资源、清单和外层摘要仍全部交给正式writer生成。
        var DATA来源SHA = Convert.ToHexStringLower(
            SHA256.HashData(
                人物.SelectMany(项 => 项.原始记录)
                    .Concat(职业详细.SelectMany(项 => 项.原始记录))
                    .ToArray()));
        var E5原始文件 = 同步DATA来源SHA(原数据集.E5.原始文件, DATA来源SHA);
        var 第一阶段原始文件 = 同步DATA来源SHA(原数据集.原始文件, DATA来源SHA);
        return 原数据集 with
        {
            E5 = 原数据集.E5 with
            {
                DATA = DATA,
                原始文件 = E5原始文件,
            },
            原始文件 = 第一阶段原始文件,
        };
    }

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
}
