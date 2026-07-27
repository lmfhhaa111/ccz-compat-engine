namespace 引擎.数据.原始格式;

public sealed record E5动画(
    int 播放记录数,
    int 主画面层数,
    int 辅助遮罩层数,
    int 内置调色板数,
    uint 每步间隔毫秒,
    int 帧宽,
    int 帧高,
    uint 整段音效或事件号,
    IReadOnlyList<E5动画播放记录> 播放记录,
    byte[] 主画面像素,
    byte[] 辅助遮罩,
    byte[] 内置调色板)
{
    public int 单层字节数 => 帧宽 * 帧高;

    public ReadOnlyMemory<byte> 取得主画面层(int 层号)
    {
        if (层号 < 0 || 层号 >= 主画面层数)
        {
            throw new ArgumentOutOfRangeException(nameof(层号));
        }

        return 主画面像素.AsMemory(层号 * 单层字节数, 单层字节数);
    }

    public ReadOnlyMemory<byte> 取得辅助遮罩层(int 层号)
    {
        if (层号 < 0 || 层号 >= 辅助遮罩层数)
        {
            throw new ArgumentOutOfRangeException(nameof(层号));
        }

        return 辅助遮罩.AsMemory(层号 * 单层字节数, 单层字节数);
    }

    public ReadOnlyMemory<byte> 取得内置调色板(int 调色板号)
    {
        if (调色板号 < 0 || 调色板号 >= 内置调色板数)
        {
            throw new ArgumentOutOfRangeException(nameof(调色板号));
        }

        return 内置调色板.AsMemory(调色板号 * 768, 768);
    }
}

public sealed record E5动画播放记录(
    int 记录号,
    byte 主画面层号,
    byte 内置调色板号,
    byte 辅助遮罩层号,
    byte 混合强度,
    bool 使用遮罩混合,
    int 横向偏移,
    int 纵向偏移,
    uint 本步附加事件号);
