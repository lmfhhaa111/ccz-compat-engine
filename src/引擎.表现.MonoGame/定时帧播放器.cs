namespace 引擎.表现.MonoGame;

public sealed class 定时帧播放器
{
    private readonly int 帧数;
    private readonly int 每帧毫秒;
    private readonly bool 循环;
    private double 累计毫秒;

    public 定时帧播放器(int 帧数, int 每帧毫秒, bool 循环)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(帧数);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(每帧毫秒);
        this.帧数 = 帧数;
        this.每帧毫秒 = 每帧毫秒;
        this.循环 = 循环;
    }

    public int 当前帧 { get; private set; }
    public bool 已完成 { get; private set; }

    public void 更新(TimeSpan 已过时间)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(已过时间, TimeSpan.Zero);

        if (已完成)
        {
            return;
        }

        累计毫秒 += 已过时间.TotalMilliseconds;
        while (累计毫秒 >= 每帧毫秒)
        {
            累计毫秒 -= 每帧毫秒;
            if (当前帧 + 1 < 帧数)
            {
                当前帧 += 1;
            }
            else if (循环)
            {
                当前帧 = 0;
            }
            else
            {
                已完成 = true;
                return;
            }
        }
    }

    public void 重置()
    {
        当前帧 = 0;
        累计毫秒 = 0;
        已完成 = false;
    }
}
