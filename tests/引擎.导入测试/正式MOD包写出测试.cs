using System.Security.Cryptography;
using 引擎.导入.当前版本;
using 引擎.导入.模组包;
using 引擎.数据.模组包;

namespace 引擎.导入测试;

public sealed class 正式MOD包写出测试
{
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
    public void 当前五十七个E5能原子写成正式MOD包()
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

            Assert.True(
                写出.成功,
                string.Join(Environment.NewLine, 写出.问题.Select(问题 => $"{问题.代码}: {问题.说明}")));
            Assert.True(Directory.Exists(输出目录));
            Assert.Equal(57, 写出.值!.原始文件.Count);
            Assert.NotEmpty(写出.值.转换数据);
            Assert.True(File.Exists(Path.Combine(输出目录, 模组包协议.清单文件名)));
            Assert.True(File.Exists(Path.Combine(输出目录, 模组包协议.导入报告文件名)));

            foreach (var 项 in 写出.值.转换数据)
            {
                var 路径 = Path.Combine(输出目录, 项.相对路径.Replace('/', Path.DirectorySeparatorChar));
                Assert.True(File.Exists(路径), 项.相对路径);
                var 字节 = File.ReadAllBytes(路径);
                Assert.Equal(项.字节数, 字节.LongLength);
                Assert.Equal(项.SHA256, Convert.ToHexStringLower(SHA256.HashData(字节)));
            }

            var 索引字节 = File.ReadAllBytes(Path.Combine(输出目录, "数据", "E5资源索引.json"));
            var 索引 = 模组包Json.反序列化<E5资源索引>(索引字节);
            Assert.Equal(新金庸MOD包写入器.资源索引协议, 索引.协议);
            Assert.True(索引.资源.Count > 3000);
            Assert.DoesNotContain(
                Directory.EnumerateFiles(输出目录, "*", SearchOption.AllDirectories),
                路径 => string.Equals(Path.GetExtension(路径), ".e5", StringComparison.OrdinalIgnoreCase));
        }
        finally
        {
            if (Directory.Exists(输出目录))
            {
                Directory.Delete(输出目录, recursive: true);
            }
        }
    }
}
