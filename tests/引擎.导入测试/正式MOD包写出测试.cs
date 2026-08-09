using System.Security.Cryptography;
using 引擎.核心.模组;
using 引擎.导入.当前版本;
using 引擎.导入.模组包;
using 引擎.数据.模组包;

namespace 引擎.导入测试;

public sealed class 正式MOD包写出测试
{
    [Fact]
    [Trait("类别", "真实模组")]
    public void 正式写出窗口能由正式只读模组包消费并拒绝旧版与篡改()
    {
        var 模组目录 = Environment.GetEnvironmentVariable("E5_TEST_MOD_DIR");
        if (string.IsNullOrWhiteSpace(模组目录))
        {
            return;
        }

        var 输出目录 = Path.Combine(
            Path.GetTempPath(),
            $"原版运行时职业兼容窗口正式链-{Guid.NewGuid():N}");
        try
        {
            var 导入 = 新金庸第一阶段导入器.尝试从目录导入(模组目录);
            Assert.True(
                导入.成功,
                string.Join(Environment.NewLine, 导入.问题.Select(问题 => $"{问题.代码}: {问题.说明}")));
            var 写出 = 新金庸MOD包写入器.尝试写出(
                导入.值!,
                输出目录,
                DateTimeOffset.UnixEpoch);
            Assert.True(
                写出.成功,
                string.Join(Environment.NewLine, 写出.问题.Select(问题 => $"{问题.代码}: {问题.说明}")));

            var 模组 = 只读模组包.打开(输出目录);
            Assert.Equal(8960, 模组.职业兼容窗口.窗口字节.Length);
            Assert.Equal(
                "c5e7642f2f277f043d0dee40d10367843a71b817424869f3509c690feef2da1f",
                模组.职业兼容窗口.窗口SHA256);
            核对旧版本与篡改拒绝(输出目录);
        }
        finally
        {
            if (Directory.Exists(输出目录))
            {
                Directory.Delete(输出目录, recursive: true);
            }
        }
    }

    [Fact]
    [Trait("类别", "真实模组")]
    public void 全部E5和四十三份剧本能原子写成可运行资料包()
    {
        var 模组目录 = Environment.GetEnvironmentVariable("E5_TEST_MOD_DIR");
        if (string.IsNullOrWhiteSpace(模组目录))
        {
            return;
        }

        var 输出目录 = Path.Combine(
            Path.GetTempPath(),
            $"曹操传兼容引擎第一阶段包测试-{Guid.NewGuid():N}");
        try
        {
            var 导入 = 新金庸第一阶段导入器.尝试从目录导入(模组目录);
            Assert.True(
                导入.成功,
                string.Join(Environment.NewLine, 导入.问题.Select(问题 => $"{问题.代码}: {问题.说明}")));

            var 写出 = 新金庸MOD包写入器.尝试写出(
                导入.值!,
                输出目录,
                DateTimeOffset.UnixEpoch);

            Assert.True(
                写出.成功,
                string.Join(Environment.NewLine, 写出.问题.Select(问题 => $"{问题.代码}: {问题.说明}")));
            Assert.Equal(167, 写出.值!.原始文件.Count);
            Assert.Equal(26, 写出.值.警告.Count);
            Assert.Equal(新金庸MOD包写入器.第一阶段格式适配器版本, 写出.值.格式适配器版本);
            Assert.True(File.Exists(Path.Combine(输出目录, "数据", "剧本", "R_00.json")));
            Assert.True(File.Exists(Path.Combine(输出目录, "数据", "剧本", "S_00.json")));
            Assert.True(File.Exists(Path.Combine(输出目录, "数据", "剧本", "R_01.json")));
            Assert.True(File.Exists(Path.Combine(输出目录, "数据", "剧本", "S_21.json")));
            Assert.Equal(
                43,
                Directory.EnumerateFiles(Path.Combine(输出目录, "数据", "剧本"), "*.json")
                    .Count(路径 => Path.GetFileName(路径).StartsWith("R_", StringComparison.Ordinal)
                        || Path.GetFileName(路径).StartsWith("S_", StringComparison.Ordinal)));
            Assert.True(File.Exists(Path.Combine(输出目录, "数据", "剧本", "跨文件引用报告.json")));
            Assert.True(File.Exists(Path.Combine(输出目录, "数据", "音频视频资源清单.json")));
            Assert.Equal(
                35,
                Directory.EnumerateFiles(Path.Combine(输出目录, "资源", "音频", "音乐")).Count());
            Assert.Equal(
                26,
                Directory.EnumerateFiles(Path.Combine(输出目录, "资源", "音频", "音效")).Count());
            Assert.True(File.Exists(Path.Combine(输出目录, "资源", "视频", "logo.avi")));
            Assert.True(File.Exists(Path.Combine(输出目录, "资源", "界面", "工具栏106.dib")));
            Assert.DoesNotContain(
                Directory.EnumerateFiles(输出目录, "*", SearchOption.AllDirectories),
                路径 => string.Equals(Path.GetExtension(路径), ".eex", StringComparison.OrdinalIgnoreCase));

            foreach (var 项 in 写出.值.转换数据)
            {
                var 路径 = Path.Combine(输出目录, 项.相对路径.Replace('/', Path.DirectorySeparatorChar));
                Assert.True(File.Exists(路径), 项.相对路径);
                var 字节 = File.ReadAllBytes(路径);
                Assert.Equal(项.字节数, 字节.LongLength);
                Assert.Equal(项.SHA256, Convert.ToHexStringLower(SHA256.HashData(字节)));
            }
        }
        finally
        {
            if (Directory.Exists(输出目录))
            {
                Directory.Delete(输出目录, recursive: true);
            }
        }
    }

    [Fact]
    [Trait("类别", "真实模组")]
    public void 只有五十七个E5因缺少EXE身份不能写成格式二MOD包()
    {
        var 模组目录 = Environment.GetEnvironmentVariable("E5_TEST_MOD_DIR");
        if (string.IsNullOrWhiteSpace(模组目录))
        {
            return;
        }

        var 输出目录 = Path.Combine(
            Path.GetTempPath(),
            $"曹操传兼容引擎MOD包测试-{Guid.NewGuid():N}");
        try
        {
            var 导入 = 新金庸全部E5导入器.尝试从目录导入(模组目录);
            Assert.True(导入.成功);
            var 写出 = 新金庸MOD包写入器.尝试写出(
                导入.值!,
                输出目录,
                DateTimeOffset.UnixEpoch);

            Assert.False(写出.成功);
            Assert.Contains(
                写出.问题,
                问题 => 问题.说明.Contains("Ekd5.exe", StringComparison.Ordinal));
            Assert.False(Directory.Exists(输出目录));
        }
        finally
        {
            if (Directory.Exists(输出目录))
            {
                Directory.Delete(输出目录, recursive: true);
            }
        }
    }

    private static void 核对旧版本与篡改拒绝(string 输出目录)
    {
        var 清单路径 = Path.Combine(输出目录, 模组包协议.清单文件名);
        var 窗口路径 = Path.Combine(输出目录, "数据", "原版运行时职业兼容窗口.json");
        var 原清单字节 = File.ReadAllBytes(清单路径);
        var 原窗口字节 = File.ReadAllBytes(窗口路径);
        var 原清单 = 模组包Json.反序列化<模组包清单>(原清单字节);
        var 原窗口 = 模组包Json.反序列化<引擎.数据.当前版本.原版运行时职业兼容窗口>(原窗口字节);

        try
        {
            File.WriteAllBytes(
                清单路径,
                模组包Json.序列化(原清单 with { 格式版本 = 1 }));
            Assert.Throws<InvalidDataException>(() => 只读模组包.打开(输出目录));

            foreach (var 篡改偏移 in new[] { 0, 2800, 5200 })
            {
                File.WriteAllBytes(清单路径, 原清单字节);
                var 坏窗口内容 = 原窗口.窗口字节.ToArray();
                坏窗口内容[篡改偏移] ^= 0xff;
                写入篡改窗口并同步外层清单(
                    清单路径,
                    窗口路径,
                    原清单,
                    原窗口 with
                    {
                        窗口字节 = 坏窗口内容,
                        窗口SHA256 = Convert.ToHexStringLower(SHA256.HashData(坏窗口内容)),
                    });
                Assert.Throws<InvalidDataException>(() => 只读模组包.打开(输出目录));
            }

            File.WriteAllBytes(清单路径, 原清单字节);
            写入篡改窗口并同步外层清单(
                清单路径,
                窗口路径,
                原清单,
                原窗口 with { 适配器身份 = "未经审查的适配器/1" });
            Assert.Throws<InvalidDataException>(() => 只读模组包.打开(输出目录));

            File.WriteAllBytes(清单路径, 原清单字节);
            const string 未知EXE =
                "bbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbb";
            var 未知原始文件 = 原清单.原始文件
                .Select(项 => string.Equals(
                    项.相对路径.Replace('\\', '/').Split('/')[^1],
                    "Ekd5.exe",
                    StringComparison.OrdinalIgnoreCase)
                    ? 项 with { SHA256 = 未知EXE }
                    : 项)
                .ToArray();
            var 未知EXE清单 = 原清单 with
            {
                原始文件 = 未知原始文件,
                模组内容SHA256 = 模组内容摘要计算器.计算(
                    原清单.引擎规则版本,
                    原清单.格式适配器版本,
                    原清单.导入器版本,
                    未知原始文件),
            };
            写入篡改窗口并同步外层清单(
                清单路径,
                窗口路径,
                未知EXE清单,
                原窗口 with { EXE文件SHA256 = 未知EXE });
            Assert.Throws<InvalidDataException>(() => 只读模组包.打开(输出目录));

            File.WriteAllBytes(清单路径, 原清单字节);
            写入篡改窗口并同步外层清单(
                清单路径,
                窗口路径,
                原清单,
                原窗口 with
                {
                    EXE文件SHA256 =
                        "aaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa",
                });
            Assert.Throws<InvalidDataException>(() => 只读模组包.打开(输出目录));
        }
        finally
        {
            File.WriteAllBytes(窗口路径, 原窗口字节);
            File.WriteAllBytes(清单路径, 原清单字节);
        }
    }

    private static void 写入篡改窗口并同步外层清单(
        string 清单路径,
        string 窗口路径,
        模组包清单 原清单,
        引擎.数据.当前版本.原版运行时职业兼容窗口 坏窗口)
    {
        var 坏窗口字节 = 模组包Json.序列化(坏窗口);
        File.WriteAllBytes(窗口路径, 坏窗口字节);
        var 新转换数据 = 原清单.转换数据
            .Select(项 => string.Equals(
                项.相对路径,
                "数据/原版运行时职业兼容窗口.json",
                StringComparison.Ordinal)
                ? 项 with
                {
                    字节数 = 坏窗口字节.LongLength,
                    SHA256 = Convert.ToHexStringLower(SHA256.HashData(坏窗口字节)),
                }
                : 项)
            .ToArray();
        File.WriteAllBytes(
            清单路径,
            模组包Json.序列化(原清单 with { 转换数据 = 新转换数据 }));
    }
}
