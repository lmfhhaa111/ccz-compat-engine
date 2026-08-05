namespace 引擎.表现.MonoGame;

public enum 游戏输入键
{
    上,
    下,
    左,
    右,
    确认,
    取消,
    普通攻击,
    第一招式,
    第二招式,
    物品,
    待命,
    保存,
    删除,
    大厅,
    次要确认,
    剧情快进,
}

public sealed record 原始输入状态(
    IReadOnlySet<游戏输入键> 按下键,
    bool 鼠标左键,
    bool 鼠标右键,
    int 鼠标逻辑X,
    int 鼠标逻辑Y,
    bool 鼠标在画布内);

public sealed record 输入边沿事件(
    long 事件序号,
    IReadOnlySet<游戏输入键> 新按键,
    bool 新鼠标左键,
    bool 新鼠标右键,
    int 鼠标逻辑X,
    int 鼠标逻辑Y,
    bool 鼠标在画布内,
    IReadOnlySet<游戏输入键>? 按住键 = null,
    bool 鼠标已移动 = false);

public sealed class 输入边沿服务
{
    private 原始输入状态 上次 = 空状态();
    private long 事件序号;

    public 输入边沿事件 更新(原始输入状态 当前)
    {
        var 新按键 = 当前.按下键.Except(上次.按下键).ToHashSet();
        var 结果 = new 输入边沿事件(
            ++事件序号,
            新按键,
            当前.鼠标左键 && !上次.鼠标左键,
            当前.鼠标右键 && !上次.鼠标右键,
            当前.鼠标逻辑X,
            当前.鼠标逻辑Y,
            当前.鼠标在画布内,
            当前.按下键,
            当前.鼠标在画布内
                && (!上次.鼠标在画布内
                    || 当前.鼠标逻辑X != 上次.鼠标逻辑X
                    || 当前.鼠标逻辑Y != 上次.鼠标逻辑Y));
        上次 = 当前;
        return 结果;
    }

    private static 原始输入状态 空状态() =>
        new(
            new HashSet<游戏输入键>(),
            false,
            false,
            0,
            0,
            false);
}

public sealed class 剧情长按快进服务
{
    public const int 启动毫秒 = 500;
    public const int 重复间隔毫秒 = 90;

    private double 持续毫秒;
    private double 下次触发毫秒 = 启动毫秒;

    public bool 已激活 => 持续毫秒 >= 启动毫秒;

    public bool 更新(bool 正在可快进剧情中按住回车, TimeSpan 经过)
    {
        if (!正在可快进剧情中按住回车)
        {
            重置();
            return false;
        }

        持续毫秒 += Math.Max(0, 经过.TotalMilliseconds);
        if (持续毫秒 < 下次触发毫秒)
        {
            return false;
        }

        do
        {
            下次触发毫秒 += 重复间隔毫秒;
        }
        while (下次触发毫秒 <= 持续毫秒);

        return true;
    }

    public void 重置()
    {
        持续毫秒 = 0;
        下次触发毫秒 = 启动毫秒;
    }
}
