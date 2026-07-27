using System.Buffers.Binary;
using 引擎.数据.导入诊断;
using 引擎.数据.原始格式;

namespace 引擎.导入.原始格式;

public static class E5动画读取器
{
    private const int 文件头字节数 = 20;
    private const int 播放记录字节数 = 20;
    private const int 调色板字节数 = 768;

    public static 导入结果<E5动画> 尝试读取(
        string 原文件相对路径,
        ReadOnlySpan<byte> 数据,
        int? 封包零基条目号 = null)
    {
        if (数据.Length < 文件头字节数)
        {
            return 失败(原文件相对路径, 封包零基条目号, "动画数据不足20字节，无法读取文件头。");
        }

        var 播放记录数 = 数据[0];
        var 主画面层数 = 数据[1];
        var 辅助遮罩层数 = 数据[2];
        var 内置调色板数 = 数据[3];
        var 每步间隔毫秒 = BinaryPrimitives.ReadUInt32LittleEndian(数据[4..8]);
        var 帧宽 = BinaryPrimitives.ReadUInt32LittleEndian(数据[8..12]);
        var 帧高 = BinaryPrimitives.ReadUInt32LittleEndian(数据[12..16]);
        var 整段音效或事件号 = BinaryPrimitives.ReadUInt32LittleEndian(数据[16..20]);

        if (播放记录数 == 0
            || 主画面层数 is 0 or > 40
            || 辅助遮罩层数 > 40
            || 内置调色板数 > 40
            || 帧宽 is 0 or > 640
            || 帧高 is 0 or > 640
            || 每步间隔毫秒 == 0
            || 每步间隔毫秒 % 50 != 0)
        {
            return 失败(
                原文件相对路径,
                封包零基条目号,
                "动画头中的记录数、图层数、尺寸或每步时间不合法。",
                $"记录={播放记录数}, 主层={主画面层数}, 遮罩={辅助遮罩层数}, 调色板={内置调色板数}, 时间={每步间隔毫秒}, 尺寸={帧宽}×{帧高}",
                "记录和主层大于0；各层数不超过40；尺寸1至640；时间是50毫秒的正整数倍");
        }

        var 单层字节数 = (long)帧宽 * 帧高;
        var 记录区字节数 = (long)播放记录数 * 播放记录字节数;
        var 主画面字节数 = (long)主画面层数 * 单层字节数;
        var 辅助遮罩字节数 = (long)辅助遮罩层数 * 单层字节数;
        var 内置调色板字节数 = (long)内置调色板数 * 调色板字节数;
        var 计算总字节数 = 文件头字节数
            + 记录区字节数
            + 主画面字节数
            + 辅助遮罩字节数
            + 内置调色板字节数;
        if (计算总字节数 != 数据.Length || 计算总字节数 > int.MaxValue)
        {
            return 失败(
                原文件相对路径,
                封包零基条目号,
                "动画各分区按文件头计算后没有正好覆盖全部数据。",
                数据.Length.ToString(System.Globalization.CultureInfo.InvariantCulture),
                计算总字节数.ToString(System.Globalization.CultureInfo.InvariantCulture));
        }

        var 播放记录 = new List<E5动画播放记录>(播放记录数);
        for (var 记录号 = 0; 记录号 < 播放记录数; 记录号 += 1)
        {
            var 位置 = 文件头字节数 + 记录号 * 播放记录字节数;
            var 主画面层号 = 数据[位置];
            var 内置调色板号 = 数据[位置 + 1];
            var 辅助遮罩层号 = 数据[位置 + 2];
            var 混合强度 = 数据[位置 + 3];
            var 使用遮罩混合原值 = BinaryPrimitives.ReadUInt32LittleEndian(数据.Slice(位置 + 4, 4));
            if (主画面层号 >= 主画面层数
                || 混合强度 > 16
                || 使用遮罩混合原值 > 1)
            {
                return 失败(
                    原文件相对路径,
                    封包零基条目号,
                    $"动画第{记录号}条播放记录引用越界或混合参数不合法。",
                    $"主层={主画面层号}, 混合={混合强度}, 遮罩开关={使用遮罩混合原值}",
                    $"主层小于{主画面层数}，混合0至16，遮罩开关0或1");
            }

            播放记录.Add(
                new E5动画播放记录(
                    记录号,
                    主画面层号,
                    内置调色板号,
                    辅助遮罩层号,
                    混合强度,
                    使用遮罩混合原值 == 1,
                    BinaryPrimitives.ReadInt32LittleEndian(数据.Slice(位置 + 8, 4)),
                    BinaryPrimitives.ReadInt32LittleEndian(数据.Slice(位置 + 12, 4)),
                    BinaryPrimitives.ReadUInt32LittleEndian(数据.Slice(位置 + 16, 4))));
        }

        var 主画面位置 = 文件头字节数 + (int)记录区字节数;
        var 辅助遮罩位置 = 主画面位置 + (int)主画面字节数;
        var 内置调色板位置 = 辅助遮罩位置 + (int)辅助遮罩字节数;
        var 调色板数据 = 数据.Slice(内置调色板位置, (int)内置调色板字节数);
        if (调色板数据.ContainsAnyExceptInRange((byte)0, (byte)15))
        {
            return 失败(
                原文件相对路径,
                封包零基条目号,
                "动画内置调色板存在大于15的颜色分量。",
                "至少一个分量大于15",
                "每个B、R、G分量均为0至15");
        }

        return new 导入结果<E5动画>(
            new E5动画(
                播放记录数,
                主画面层数,
                辅助遮罩层数,
                内置调色板数,
                每步间隔毫秒,
                (int)帧宽,
                (int)帧高,
                整段音效或事件号,
                播放记录,
                数据.Slice(主画面位置, (int)主画面字节数).ToArray(),
                数据.Slice(辅助遮罩位置, (int)辅助遮罩字节数).ToArray(),
                调色板数据.ToArray()),
            []);
    }

    private static 导入结果<E5动画> 失败(
        string 相对路径,
        int? 条目号,
        string 说明,
        string? 原值 = null,
        string? 期望值 = null) =>
        new(
            null,
            [
                new 导入问题(
                    导入问题代码.已知记录长度不符,
                    导入问题级别.错误,
                    "读取E5动画",
                    说明,
                    new 导入位置(相对路径, 条目号),
                    原值,
                    期望值,
                    处理建议: "停止导入当前动画；核对文件头、播放记录和各图层边界，禁止裁切或补零。"),
            ]);
}
