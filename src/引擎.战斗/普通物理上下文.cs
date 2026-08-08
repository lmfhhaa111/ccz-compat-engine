using 引擎.核心.状态;

namespace 引擎.战斗;

public enum 普通物理用途
{
    实际结算,
    确定性预览,
}

/// <summary>
/// 原版<c>0x500E9A/0x500E9B</c>和<c>0x43BC62</c>的单一物理语义上下文。
/// 共享模式0是普通攻击，1是主动围攻，2是人物绝技。
/// </summary>
public sealed record 普通物理上下文
{
    public 普通物理上下文(
        普通物理用途 用途,
        int 攻击阶段,
        byte 共享模式,
        byte 人物绝技号,
        int 人物绝技共享效果值,
        byte 攻击前移动格数)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(攻击阶段);
        if (共享模式 > 2)
        {
            throw new ArgumentOutOfRangeException(nameof(共享模式));
        }
        if (人物绝技号 != 0 && 共享模式 != 2)
        {
            throw new ArgumentException("非零人物绝技号必须使用共享模式2。");
        }
        if (共享模式 == 1 && 人物绝技号 != 0)
        {
            throw new ArgumentException("主动围攻不能同时携带人物绝技号。");
        }
        if (共享模式 == 2 && 人物绝技号 == 0)
        {
            throw new ArgumentException("人物绝技模式必须携带非零绝技号。");
        }

        this.用途 = 用途;
        this.攻击阶段 = 攻击阶段;
        this.共享模式 = 共享模式;
        this.人物绝技号 = 人物绝技号;
        this.人物绝技共享效果值 = 人物绝技共享效果值;
        this.攻击前移动格数 = 攻击前移动格数;
    }

    public 普通物理用途 用途 { get; }
    public int 攻击阶段 { get; }
    public byte 共享模式 { get; }
    public byte 人物绝技号 { get; }
    public int 人物绝技共享效果值 { get; }
    public byte 攻击前移动格数 { get; }

    public 普通物理上下文 用于攻击阶段(int 攻击阶段) =>
        new(用途, 攻击阶段, 共享模式, 人物绝技号, 人物绝技共享效果值, 攻击前移动格数);

    public 普通物理上下文 用于攻击前移动格数(byte 攻击前移动格数) =>
        new(用途, 攻击阶段, 共享模式, 人物绝技号, 人物绝技共享效果值, 攻击前移动格数);

    public static 普通物理上下文 实际普通(int 攻击阶段 = 0, byte 攻击前移动格数 = 0) =>
        new(普通物理用途.实际结算, 攻击阶段, 0, 0, 0, 攻击前移动格数);

    public static 普通物理上下文 实际围攻(int 攻击阶段 = 0, byte 攻击前移动格数 = 0) =>
        new(普通物理用途.实际结算, 攻击阶段, 1, 0, 0, 攻击前移动格数);

    public static 普通物理上下文 实际人物绝技(
        byte 绝技号,
        int 共享效果值,
        int 攻击阶段 = 0,
        byte 攻击前移动格数 = 0) =>
        new(普通物理用途.实际结算, 攻击阶段, 2, 绝技号, 共享效果值, 攻击前移动格数);

    public static 普通物理上下文 预览普通(int 攻击阶段 = 0, byte 攻击前移动格数 = 0) =>
        new(普通物理用途.确定性预览, 攻击阶段, 0, 0, 0, 攻击前移动格数);

    public static 普通物理上下文 预览围攻(int 攻击阶段 = 0, byte 攻击前移动格数 = 0) =>
        new(普通物理用途.确定性预览, 攻击阶段, 1, 0, 0, 攻击前移动格数);

    public static 普通物理上下文 预览人物绝技(
        byte 绝技号,
        int 共享效果值,
        int 攻击阶段 = 0,
        byte 攻击前移动格数 = 0) =>
        new(普通物理用途.确定性预览, 攻击阶段, 2, 绝技号, 共享效果值, 攻击前移动格数);
}

public enum 物理击退失败原因
{
    无,
    没有特殊来源,
    主动围攻,
    目标已死亡,
    目标混乱,
    越界,
    落点被占,
    地形不可达,
}

public sealed record 物理击退判定(
    bool 特殊来源成立,
    bool 失败,
    物理击退失败原因 失败原因,
    坐标? 候选落点);
