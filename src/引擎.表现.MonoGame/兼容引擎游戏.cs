using System.Text.Json;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using 引擎.核心.模组;
using 引擎.核心.存档;
using 引擎.核心.状态;
using 引擎.数据.当前版本;
using 引擎.数据.模组包;
using 引擎.数据.原始格式;
using 引擎.剧本;
using 引擎.战斗;

namespace 引擎.表现.MonoGame;

public enum 战斗表现模式
{
    完整,
    快速,
}

/// <summary>旧4065D9调用栈在成功读档后留下的宿主私有来源坐标。</summary>
internal sealed record State5扫描来源(
    Guid 来源战场实例ID,
    long 来源动作生命周期ID);

/// <summary>
/// state5瞬态表现的独立身份。它不属于候选战场动作生命周期，也不写入存档。
/// 宿主事务序号只防止旧回调命中新事务，不参与任何规则或随机计算。
/// </summary>
internal sealed record State5BarrierRef(
    long 宿主事务序号,
    Guid 来源战场实例ID,
    long 来源动作生命周期ID,
    Guid 候选战场实例ID,
    int 确认代次);

internal sealed record State5离场事件完整身份(
    State5BarrierRef BarrierRef,
    int 来源记录号,
    int 本记录内事件序号);

internal sealed record State5扫描事务(
    State5BarrierRef BarrierRef,
    IReadOnlyList<战场离场表现事件切片状态> 瞬态事件切片,
    IReadOnlyList<State5离场事件完整身份> 完整身份表,
    byte 顶层重派标志);

internal sealed record 职业绝技表现阶段观察(
    int 起始格,
    int 格数,
    int 动画值,
    IReadOnlyList<int> 目标记录号,
    int 完成后提交目标数,
    bool 阶段开始播放SE124 = false,
    int 阶段开始时已提交目标数 = 0);

internal enum 职业绝技表现操作类型
{
    提交方向2,
    提交效果,
    播放SE6,
    播放SE7,
    播放SE124,
    提交MEFF资源,
    播放MEFF资源音效,
    刷新MEFF,
    刷新转向精灵,
    刷新普通精灵,
}

internal sealed record 职业绝技表现操作观察(
    int 格数,
    int 格内顺序,
    职业绝技表现操作类型 类型,
    int? 目标记录号 = null,
    int 音效号 = -1,
    int MEFF动画值 = -1,
    int MEFF记录号 = -1);

internal sealed record 职业绝技表现时间线观察(
    int 公共前缀格数,
    int 攻击图片起始格,
    int 攻击图片结束格,
    string 名称,
    int 名称提示开始格,
    IReadOnlyList<职业绝技表现阶段观察> 阶段,
    IReadOnlyList<int> 资料目标索引,
    IReadOnlyList<职业绝技表现操作观察> 操作);

internal sealed record 职业绝技动态更新观察(
    int 有效局部帧,
    int 已提交目标数,
    int 当前MEFF动画值,
    int 当前MEFF记录号,
    bool 当前记录播放资源音效,
    bool 当前阶段播放SE124,
    bool SE124在目标提交后,
    int 名称提示最大等待格数,
    IReadOnlyList<职业绝技表现操作观察>? 当前格操作 = null);

public static class 战斗表现模式规则
{
    public static bool 表现FIFO已全部消费(游戏状态 状态) =>
        表现FIFO已全部消费(
            状态.战场.雷具表现事件.Count,
            状态.战场.表现事件.Count);

    public static bool 表现FIFO已全部消费(int 雷具事件数, int 普通事件数) =>
        雷具事件数 == 0 && 普通事件数 == 0;

    public static 游戏状态 消费表现队列(游戏状态 状态, 战斗表现模式 模式) =>
        模式 == 战斗表现模式.快速
        && (状态.战场.表现事件.Count > 0 || 状态.战场.雷具表现事件.Count > 0)
            ? 状态 with
            {
                战场 = 状态.战场 with
                {
                    表现事件 = [],
                    雷具表现事件 = [],
                },
            }
            : 状态;

    public static 游戏状态 消费普通表现队列(游戏状态 状态, 战斗表现模式 模式) =>
        模式 == 战斗表现模式.快速 && 状态.战场.表现事件.Count > 0
            ? 状态 with { 战场 = 状态.战场 with { 表现事件 = [] } }
            : 状态;

    public static 游戏状态 消费雷具表现队列(游戏状态 状态, 战斗表现模式 模式) =>
        模式 == 战斗表现模式.快速 && 状态.战场.雷具表现事件.Count > 0
            ? 状态 with { 战场 = 状态.战场 with { 雷具表现事件 = [] } }
            : 状态;

    public static bool 雷具快跳后必须等待普通FIFO(游戏状态 状态) =>
        状态.战场.表现事件.Count > 0;
}

/// <summary>
/// 表现层完成整条当前FIFO后，把屏障切片保留给核心显式确认；本次已经播放
/// 或快跳的其他旧事件由表现层消费，确认后新产生的后缀事件不得被一并清掉。
/// </summary>
internal static class 离场表现屏障消费器
{
    public static 游戏状态 取得可保存规则状态(
        游戏状态 当前状态,
        游戏状态? 战斗表现规则真相,
        游戏状态? 雷具表现规则真相) =>
        雷具表现规则真相 ?? 战斗表现规则真相 ?? 当前状态;

    public static 战场动作收尾公开推进结果 确认并推进(
        S战场事件派发器 派发器,
        游戏状态 状态,
        离场表现屏障确认方式 确认方式)
    {
        ArgumentNullException.ThrowIfNull(派发器);
        ArgumentNullException.ThrowIfNull(状态);
        if (状态.战场.雷具表现事件.Count > 0)
        {
            throw new InvalidOperationException("雷具表现FIFO尚未消费，不能先确认普通离场Barrier。 ");
        }
        var 屏障 = 状态.战场.离场表现屏障
            ?? throw new InvalidOperationException("当前没有可由表现层确认的离场屏障。 ");
        var 身份表 = 屏障.事件切片.Select(项 => new 离场表现事件完整身份(
            屏障.引用.生命周期ID,
            屏障.首次S完成令牌,
            屏障.引用.确认代次,
            项.来源记录号,
            项.本记录内事件序号)).ToArray();
        return 派发器.确认离场表现并推进(
            状态,
            屏障.引用,
            确认方式,
            身份表);
    }
}

internal enum 战斗表现批次类型
{
    普通FIFO,
    Barrier前普通前缀,
    Barrier切片,
}

internal sealed record 战斗表现播放批次(
    战斗表现批次类型 类型,
    IReadOnlyList<战斗表现事件状态> 事件);

internal sealed record 战斗表现批次完成结果(
    游戏状态 状态,
    战斗表现批次类型 类型,
    bool 已确认离场屏障,
    剧本推进结果? 剧本结果);

internal sealed record 快速战斗表现宿主步骤结果(
    游戏状态 状态,
    bool 已消费表现批次,
    剧本推进结果? 剧本结果);

internal static class 快速战斗表现宿主规则
{
    public static 快速战斗表现宿主步骤结果 执行一步(
        S战场事件派发器 派发器,
        游戏状态 状态)
    {
        var 步骤 = 战斗表现屏障接口.明确快跳一步(派发器, 状态);
        return new 快速战斗表现宿主步骤结果(
            步骤.可保存规则状态,
            步骤.本次消费批次 is not null,
            步骤.剧本结果);
    }

    public static 快速战斗表现宿主步骤结果 执行反馈阶段(
        S战场事件派发器 派发器,
        游戏状态 状态,
        bool 本次已消费表现批次) =>
        本次已消费表现批次
            ? new 快速战斗表现宿主步骤结果(状态, false, null)
            : 执行一步(派发器, 状态);
}

/// <summary>
/// 完整模式的正式FIFO生产/完成状态机。存在离场Barrier时，旧普通前缀与
/// Barrier切片必须分两批播放；切片后不允许还有旧事件。
/// </summary>
internal sealed class 战斗表现批次状态机
{
    private 战斗表现播放批次? 当前批次;

    public static 战斗表现批次完成结果 快跳一步(
        S战场事件派发器 派发器,
        游戏状态 状态)
    {
        ArgumentNullException.ThrowIfNull(派发器);
        ArgumentNullException.ThrowIfNull(状态);
        if (状态.战场.雷具表现事件.Count > 0)
        {
            throw new InvalidOperationException("雷具FIFO尚未完成，不能快跳普通表现批次。 ");
        }

        var 批次 = 规划(状态);
        if (批次.类型 == 战斗表现批次类型.普通FIFO)
        {
            return new 战斗表现批次完成结果(
                状态 with { 战场 = 状态.战场 with { 表现事件 = [] } },
                批次.类型,
                false,
                null);
        }
        if (批次.类型 == 战斗表现批次类型.Barrier前普通前缀)
        {
            return new 战斗表现批次完成结果(
                状态 with
                {
                    战场 = 状态.战场 with
                    {
                        表现事件 = 状态.战场.表现事件.Skip(批次.事件.Count).ToArray(),
                    },
                },
                批次.类型,
                false,
                null);
        }

        var 确认 = 离场表现屏障消费器.确认并推进(
            派发器,
            状态,
            离场表现屏障确认方式.明确快跳);
        return new 战斗表现批次完成结果(
            确认.状态,
            批次.类型,
            true,
            确认.剧本结果);
    }

    public 战斗表现播放批次 开始(游戏状态 状态)
    {
        if (当前批次 is not null)
        {
            throw new InvalidOperationException("上一战斗表现批次尚未完成。 ");
        }
        if (状态.战场.雷具表现事件.Count > 0)
        {
            throw new InvalidOperationException("雷具FIFO尚未完成，不能开始普通表现批次。 ");
        }

        当前批次 = 规划(状态);
        return 当前批次;
    }

    public 战斗表现批次完成结果 完成(
        S战场事件派发器? 派发器,
        游戏状态 状态)
    {
        var 批次 = 当前批次
            ?? throw new InvalidOperationException("当前没有正在播放的战斗表现批次。 ");
        var 当前规划 = 规划(状态);
        if (批次.类型 != 当前规划.类型 || !事件序列相同(批次.事件, 当前规划.事件))
        {
            throw new InvalidOperationException("播放完成时的规则FIFO与开始批次不一致。 ");
        }

        战斗表现批次完成结果 结果;
        if (批次.类型 == 战斗表现批次类型.普通FIFO)
        {
            结果 = new 战斗表现批次完成结果(
                状态 with { 战场 = 状态.战场 with { 表现事件 = [] } },
                批次.类型,
                false,
                null);
        }
        else if (批次.类型 == 战斗表现批次类型.Barrier前普通前缀)
        {
            结果 = new 战斗表现批次完成结果(
                状态 with
                {
                    战场 = 状态.战场 with
                    {
                        表现事件 = 状态.战场.表现事件.Skip(批次.事件.Count).ToArray(),
                    },
                },
                批次.类型,
                false,
                null);
        }
        else
        {
            var 确认 = 离场表现屏障消费器.确认并推进(
                派发器 ?? throw new InvalidOperationException("S战场派发器没有初始化。"),
                状态,
                离场表现屏障确认方式.已播放);
            结果 = new 战斗表现批次完成结果(
                确认.状态,
                批次.类型,
                true,
                确认.剧本结果);
        }

        当前批次 = null;
        return 结果;
    }

    public void 取消() => 当前批次 = null;

    private static 战斗表现播放批次 规划(游戏状态 状态)
    {
        var 队列 = 状态.战场.表现事件;
        if (状态.战场.离场表现屏障 is not { } 屏障)
        {
            return new 战斗表现播放批次(
                战斗表现批次类型.普通FIFO,
                队列.ToArray());
        }

        var 已匹配 = new HashSet<int>();
        var 切片位置 = new List<int>(屏障.事件切片.Count);
        foreach (var 切片项 in 屏障.事件切片)
        {
            var 载荷 = 模组包Json.序列化(切片项.事件);
            var 匹配 = Enumerable.Range(0, 队列.Count)
                .Where(索引 => !已匹配.Contains(索引)
                    && 模组包Json.序列化(队列[索引]).AsSpan().SequenceEqual(载荷))
                .ToArray();
            if (匹配.Length != 1)
            {
                throw new InvalidOperationException("Barrier切片事件在普通FIFO中不是唯一一项。 ");
            }
            已匹配.Add(匹配[0]);
            切片位置.Add(匹配[0]);
        }

        if (切片位置.Count == 0
            || !切片位置.SequenceEqual(
                Enumerable.Range(切片位置[0], 切片位置.Count)))
        {
            throw new InvalidOperationException("Barrier切片在普通FIFO中不是连续原序段。 ");
        }
        if (切片位置[^1] != 队列.Count - 1)
        {
            throw new InvalidOperationException("Barrier切片之后仍有旧普通事件，拒绝猜测消费边界。 ");
        }

        return 切片位置[0] > 0
            ? new 战斗表现播放批次(
                战斗表现批次类型.Barrier前普通前缀,
                队列.Take(切片位置[0]).ToArray())
            : new 战斗表现播放批次(
                战斗表现批次类型.Barrier切片,
                队列.ToArray());
    }

    private static bool 事件序列相同(
        IReadOnlyList<战斗表现事件状态> 甲,
        IReadOnlyList<战斗表现事件状态> 乙) =>
        甲.Count == 乙.Count
        && 甲.Select(模组包Json.序列化)
            .Zip(乙.Select(模组包Json.序列化))
            .All(项 => 项.First.AsSpan().SequenceEqual(项.Second));
}

public static class 死亡退场表现规则
{
    public static Color 计算交叉混合颜色(int 当前格)
    {
        if (当前格 < 52)
        {
            return Color.White;
        }

        var 溶解步 = Math.Clamp(当前格 - 52, 0, 15);
        var 混合系数 = 256 - 溶解步 * 16;
        var 通道 = (byte)Math.Clamp((混合系数 * 255 + 128) / 256, 16, 255);
        // SpriteBatch默认使用预乘Alpha：源颜色按One写入，背景按(1-Alpha)保留。
        // 因此RGB和Alpha必须一起乘原版混合系数；只减Alpha会让全白人物始终不透明。
        return new Color(通道, 通道, 通道, 通道);
    }
}

public static class 物品公共动画表现规则
{
    public static int 取得后续动画值(int 物品类型) => 物品类型 switch
    {
        >= 73 and <= 77 => 44,
        78 or 79 => 34,
        80 => 35,
        81 => 36,
        82 => 37,
        _ => -1,
    };

    public static Color 计算目标交叉混合颜色(int 当前格)
    {
        if (当前格 < 15)
        {
            return Color.White;
        }

        var 混合步 = Math.Clamp(当前格 - 15, 0, 15);
        var 混合系数 = 256 - 混合步 * 16;
        var 通道 = (byte)Math.Clamp((混合系数 * 255 + 128) / 256, 16, 255);
        // 0x41C751把图标与目标位置背景逐格交叉混合。SpriteBatch使用预乘Alpha，
        // 所以颜色和Alpha必须一起衰减；否则图标会保持原亮度，到最后一格突然消失。
        return new Color(通道, 通道, 通道, 通道);
    }
}

public sealed record 验收截图区域(int X, int Y, int 宽, int 高);

public sealed record 兼容引擎运行配置(
    int? 自动退出帧 = null,
    string? 模组包目录 = null,
    string? 验收截图路径 = null,
    string? 验收报告路径 = null,
    bool 跳过片头 = false,
    bool 验收自动开始新游戏 = false,
    bool 验收自动完整路线 = false,
    bool 验收剧情覆盖模式 = false,
    string? 存档目录 = null,
    string? 启动读档路径 = null,
    bool 验收稳定后保存 = false,
    string? 验收开场截图路径 = null,
    string? 验收画面截图目录 = null,
    string? 验收自动打开菜单页 = null,
    剧情推进停止条件? 推进停止条件 = null,
    string? 验收战斗演出截图目录 = null,
    验收截图区域? 验收战斗演出截图区域 = null,
    IReadOnlyList<玩家战斗动作>? 验收指定战斗动作 = null,
    战斗表现模式 战斗表现模式 = 战斗表现模式.完整,
    bool 验收记录自动快照 = false,
    int 原版战场移动速度档 = 1);

internal sealed record 无画面宿主原子步结果(
    游戏状态 步前可保存规则状态,
    游戏状态? 步后可保存规则状态,
    剧本推进结果? 剧本结果,
    bool 本次消费表现批次,
    战斗表现消费轨迹项? 本次P1轨迹,
    bool 必须结束当前宿主批次,
    bool 宿主状态已释放);

internal sealed record 无画面宿主批次结果(
    游戏状态 步前可保存规则状态,
    游戏状态? 步后可保存规则状态,
    int 实际原子步数,
    剧本推进结果? 最后剧本结果,
    bool 宿主状态已释放,
    游戏状态 最后可观察可保存规则状态,
    bool 首次必须结束标志,
    int? 首次必须结束步号,
    无画面宿主原子步结果? 首次必须结束原子步,
    战斗表现消费轨迹项? 首次P1轨迹,
    bool 已达到512原子步上限);

public sealed class 兼容引擎游戏 : Game
{
    internal const int 无画面宿主每批最大原子步数 = 512;

    internal static bool 尝试推进无表现总循环(
        游戏状态 状态,
        Func<游戏状态, 剧本推进结果> 推进,
        out 剧本推进结果? 结果)
    {
        if (!战斗表现模式规则.表现FIFO已全部消费(状态))
        {
            结果 = null;
            return false;
        }

        结果 = 推进(状态);
        return true;
    }

    private const int 战场待机换帧间隔 = 8;

    /// <summary>
    /// 普通战斗更新只处理已完成首回合phase0的玩家/敌方动作。
    /// 可保存的回合阶段S必须继续经过剧情协调器，不能被表现模式路由
    /// 绕过；该窄判定不依赖窗口，供正常和快速路径共用。
    /// </summary>
    public static bool 应进入更新战斗(游戏状态 状态)
    {
        ArgumentNullException.ThrowIfNull(状态);
        return 状态.战场.进行中
            && 状态.战场.回合 >= 1
            && 状态.战场.战场回合阶段S is null
            && !状态.战场.事件扫描中
            && !(状态.战场.结果 != 战斗结果.未结束
                && (状态.剧本解释器.正在执行
                    || 状态.剧本解释器.等待类型 != 剧本等待类型.无));
    }

    private bool 是无画面自动验收 =>
        配置.验收自动完整路线
        && 配置.验收截图路径 is null
        && 配置.验收开场截图路径 is null
        && 配置.验收画面截图目录 is null
        && 配置.验收战斗演出截图目录 is null;

    private bool 使用快速战斗表现 =>
        配置.战斗表现模式 == 战斗表现模式.快速 || 是无画面自动验收;

    private enum 战斗菜单命令
    {
        普通攻击,
        打开招式,
        打开道具,
        打开交换,
        打开绝技,
        围攻,
        绝技,
        待命,
        取消,
        选择招式,
        选择道具,
        选择交换槽,
        选择绝技,
    }

    private sealed record 战斗菜单项(
        战场菜单显示项 显示,
        战斗菜单命令 命令,
        int? 编号 = null);

    private sealed record 战斗效果播放阶段(
        int 动画值,
        int 起始格,
        int 格数,
        bool 画面中央,
        IReadOnlySet<int> 目标记录号,
        坐标? 固定坐标 = null);

    private sealed record 战斗表现阶段提示(
        int 开始格,
        战斗阻塞提示显示状态 显示,
        升级前置动作 前置动作 = 升级前置动作.无);

    private sealed record 战场移动显示状态(
        Guid 任务ID,
        int 战场记录号,
        坐标 起点,
        坐标 终点,
        int 朝向,
        int 子格像素,
        int 人物帧号,
        bool 人物帧水平翻转);

    private enum 升级前置动作
    {
        无,
        招式施术,
        人物升级,
        武器升级,
        护具升级,
    }

    private sealed record 升级前置动作显示状态(
        int 战场记录号,
        (int 帧号, bool 水平翻转)? 移动帧,
        int 攻击帧);

    private sealed record 大厅交易项(
        bool 是装备,
        int 物品号,
        Guid? 装备实例ID,
        int 当前数量,
        int 单价);

    private static readonly JsonSerializerOptions 报告Json选项 = new() { WriteIndented = true };
    private readonly GraphicsDeviceManager 图形;
    private readonly 兼容引擎运行配置 配置;
    private readonly 输入边沿服务 输入服务 = new();
    private readonly 主菜单像素布局 菜单布局 = 主菜单像素布局.建立();
    private readonly 启动流程状态机 启动流程;
    private readonly List<Texture2D> 纹理资源 = [];
    private readonly Dictionary<Guid, Texture2D> R人物纹理 = [];
    private readonly HashSet<Guid> R有可见人物图像对象ID = [];
    private readonly Dictionary<int, Texture2D> 战场人物纹理 = [];
    private readonly Dictionary<string, Texture2D> 战场人物帧缓存 = new(StringComparer.Ordinal);
    private readonly Dictionary<string, Texture2D> 物品图标纹理缓存 = new(StringComparer.Ordinal);
    private readonly HashSet<string> 已保存验收画面 = new(StringComparer.Ordinal);
    private readonly List<string> 已显示战斗阻塞提示 = [];
    private readonly List<string> 已播放战斗提示音效 = [];
    private readonly List<string> 已播放升级前置动作 = [];
    private readonly 游戏内菜单状态 游戏内菜单 = new();
    private readonly Queue<玩家战斗动作> 验收指定战斗动作队列 = new();
    private readonly int[] 自动R路线 =
    [
        1002, 32, 1005,
        1004, 916, 38, 914,
        1008, 914, 1005,
        1003, 4, 1005,
        1001,
    ];
    private readonly Dictionary<string, int[]> 自动分剧本主线路线 =
        new Dictionary<string, int[]>(StringComparer.OrdinalIgnoreCase)
        {
            // R13开场已把玩家放到塞外。这三次是原剧本真正的主线点击：
            // 大都城 -> 城郊 -> 绿柳山庄。验收器仍只提交普通玩家输入。
            ["R_13.EEX"] = [924, 814, 799],
            // R14从塞外开始：先到北丑居问路，再去西南峨眉山触发金花婆婆
            // 带走周芷若，最后回大地图出海。没有这条主线时，覆盖器会先
            // 穷举数百个无关城镇和人物，既慢，也不是玩家实际推进的方式。
            ["R_14.EEX"] =
            [
                989, 33, 907, 1007,
                1017, 937, 36, 1007,
                1012, 36, 984,
            ],
            // 田伯光路线：回飘渺居读师父来信，向南贤问路，再到五毒教
            // 追查失窃的金蛇剑，最后由蓝凤凰确认出战。
            ["R_15.EEX"] =
            [
                1018, 1000, 879, 1005,
                1002, 32, 1005, 1007,
                1017, 977, 911, 1007,
                1014, 935, 915, 134, 899, 913,
                978, 10,
            ],
            // 盛京脱身后去江南铁掌帮，完成裘千仞考验，再经黑龙潭
            // 找到一灯住处，最后由程灵素确认三人出发。
            ["R_20.EEX"] =
            [
                907, 1007, 1018,
                930, 884, 896, 1005,
                956, 8,
            ],
            // R21不是随便逛完地图就结束。田伯光路线必须先完成恒山收徒、
            // 洛阳练功、光明顶探亲线索和少林探望谢逊，四件事完成后才能
            // 进入蜘蛛洞。最后一次点击945会进入正式的十人出战选择。
            ["R_21.EEX"] =
            [
                1014, 964, 846, 889, 913,
                935, 813, 913, 1007,
                1016, 972, 888, 904, 1007,
                1014, 938, 852, 843, 913, 1007,
                1015, 945,
            ],
        };
    private readonly Dictionary<string, int> 自动分剧本主线位置 =
        new(StringComparer.OrdinalIgnoreCase);
    private SpriteBatch? 图像批次;
    private RenderTarget2D? 基准画布;
    private 模组表现资源库? 资源库;
    private 当前版本战斗常量? 战斗常量;
    private 音频播放服务? 音频;
    private Windows片头播放器? 片头;
    private Texture2D? 标题画面;
    private Texture2D? 菜单画面;
    private Texture2D? 剧情背景;
    private Texture2D? 剧情界面;
    private Texture2D? R地点光标;
    private Texture2D? R对话光圈;
    private Texture2D? 战场底图;
    private Texture2D? 战场范围;
    private Texture2D? 战场界面;
    private Texture2D? 战斗效果纹理;
    private Texture2D? 单挑界面;
    private Texture2D? 单挑我方人物;
    private Texture2D? 单挑敌方人物;
    private Texture2D? 游戏内菜单画面;
    private 已解码画面? 原版工具栏画面;
    private 游戏状态容器? 当前游戏;
    private 第一阶段EEX解释器? 剧本解释器;
    private 自由R事件派发器? 自由R派发器;
    private S战场事件派发器? S战场派发器;
    private 第一阶段战场回合协调器? 战场回合协调器;
    private 剧本推进结果? 剧本结果;
    private 第一阶段战斗控制器? 战斗控制器;
    private 游戏状态摘要? 新游戏摘要;
    private int 已更新帧数;
    private int 上次菜单项目 = -1;
    private string? 上次菜单提示;
    private bool 已尝试打开片头;
    private bool 自动新游戏已执行;
    private bool 截图已写;
    private bool 开场截图已写;
    private bool 报告已写;
    private bool 验收菜单已打开;
    private bool 片头打开成功;
    private bool 片头确认播放;
    private string? 片头错误;
    private 输入边沿事件? 最近输入;
    private readonly 剧情长按快进服务 剧情快进服务 = new();
    private bool 剧情快进已激活;
    private bool 剧情快进确认脉冲;
    private int 剧情当前选择;
    private string 姓名输入 = "";
    private int 已显示背景编号 = int.MinValue;
    private int? 已同步音乐;
    private int? 已同步音效;
    private string R人物纹理签名 = "";
    private string 战场人物纹理签名 = "";
    private string 单挑纹理签名 = "";
    private string 游戏内菜单画面签名 = "";
    private bool 自由R需要刷新;
    private bool 自由R正在无点击刷新;
    private bool 自由R正在点击;
    private bool 自由R等待输入;
    private int 自动R路线位置;
    private readonly HashSet<string> 自动R已经尝试 = new(StringComparer.Ordinal);
    private readonly HashSet<string> 自动R已经报告首次控制 = new(StringComparer.OrdinalIgnoreCase);
    private bool 自动完整路线已完成;
    private string? 自动完整路线停止原因;
    private int 自动路线进入战斗次数;
    private int 自动路线完成战斗次数;
    private int 自动路线完成战斗演出次数;
    private int 已计数完成战斗的进入序号;
    private bool 剧情推进目标已到达;
    private string? 剧情推进目标说明;
    private readonly Queue<string> 自动路线最近步骤 = new();
    private Guid? 自动验收最近等待任务ID;
    private int 自动验收等待计数;
    private long 自动验收逻辑步数;
    private string? 自动验收上次状态签名;
    private int 自动验收相同状态次数;
    private bool 本次无画面宿主消费表现批次;
    private 战斗表现消费轨迹项? 本次宿主P1轨迹;
    private bool 模式中立宿主原子步正在执行;
    private bool 模式中立原子步禁止绘制;
    private bool 正式读档接管后必须结束当前输入帧;
    private State5扫描事务? State5扫描事务;
    private bool State5瞬态表现正在播放;
    private long 下一State5宿主事务序号;
    private 游戏状态? 最近完成状态;
    private bool 失败已经稳定返回主菜单;
    private Guid? 当前父存档ID;
    private Guid? 当前战斗行动快照ID;
    private string? 最近自动快照状态摘要;
    private string? 最后保存路径;
    private string? 读档来源路径;
    private string? 存档提示;
    private Guid? 战场移动表现任务ID;
    private int 战场移动表现上次推进帧;
    private 战斗表现事件状态[] 战斗表现队列 = [];
    private int 战斗表现位置;
    private int 战斗表现开始帧;
    private string 战斗表现刷新签名 = "";
    private 游戏状态? 战斗表现最终状态;
    private 战斗表现批次状态机 战斗表现批次状态机 = new();
    private bool 战斗表现已播攻击音效;
    private bool 战斗表现已播重击蓄力音效;
    private bool 战斗表现已播命中音效;
    private readonly HashSet<int> 战斗表现已播副目标音效 = [];
    private int 战斗表现已提交资料目标数;
    private int 职业绝技已提交目标数;
    private int 战斗表现阶段提示位置;
    private int 战斗表现阶段提示动作格数;
    private bool 战斗表现阶段提示正在等待;
    private int 战斗表现阶段提示等待格数;
    private 雷具爆炸表现状态[] 雷具表现队列 = [];
    private int 雷具表现位置;
    private int 雷具表现开始帧;
    private 游戏状态? 雷具表现最终状态;
    private bool 雷具表现已播放音效;
    private int 雷具表现已提交资料目标数;
    private string 雷具表现刷新签名 = "";
    private int 战斗台词上次人物号 = -1;
    private bool 战斗台词头像在左;
    private int 战斗台词布局事件位置 = -1;
    private bool 当前战斗台词头像在左;
    private 战斗效果动画定义? 当前战斗效果动画;
    private E5动画播放记录? 当前战斗效果记录;
    private IReadOnlySet<int> 当前战斗效果目标记录号 = new HashSet<int>();
    private bool 当前战斗效果画面中央;
    private 坐标? 当前战斗效果固定坐标;
    private 战斗表现事件状态? 战斗效果阶段缓存事件;
    private List<战斗效果播放阶段> 战斗效果阶段缓存 = [];
    private string 战斗效果纹理签名 = "";
    private string? 战斗消息;
    private int 战斗消息截止帧;
    private 战场菜单页面 战斗菜单页 = 战场菜单页面.主菜单;
    private int 战斗菜单选择;

    public 兼容引擎游戏(int? 自动退出帧 = null)
        : this(new 兼容引擎运行配置(自动退出帧))
    {
    }

    public 兼容引擎游戏(兼容引擎运行配置 配置)
    {
        if (配置.自动退出帧 is not null)
        {
            ArgumentOutOfRangeException.ThrowIfNegativeOrZero(配置.自动退出帧.Value);
        }

        配置.推进停止条件?.核对();

        this.配置 = 配置;
        if (配置.验收指定战斗动作 is not null)
        {
            foreach (var 动作 in 配置.验收指定战斗动作)
            {
                验收指定战斗动作队列.Enqueue(动作);
            }
        }
        游戏内菜单.状态条设置 = 战场状态条设置存储.读取();
        启动流程 = new 启动流程状态机(
            配置.跳过片头 || string.IsNullOrWhiteSpace(配置.模组包目录));
        图形 = new GraphicsDeviceManager(this)
        {
            PreferredBackBufferWidth = 游戏画面规格.基准宽,
            PreferredBackBufferHeight = 游戏画面规格.基准高,
            SynchronizeWithVerticalRetrace = !配置.验收自动完整路线,
        };

        IsFixedTimeStep = !配置.验收自动完整路线;
        if (配置.验收自动完整路线)
        {
            InactiveSleepTime = TimeSpan.Zero;
        }
        TargetElapsedTime = 游戏画面规格.逻辑更新时间;
        IsMouseVisible = true;
        Window.AllowUserResizing = true;
        Window.Title = "新金庸群侠传2 - 曹操传兼容引擎";
        Window.TextInput += (_, 事件) => 接收文字输入(事件.Character);
    }

    internal static 兼容引擎游戏 建立无画面正式回读宿主(
        只读模组包 模组,
        游戏状态 正式存档回读状态,
        out 剧本推进结果 接管结果)
    {
        ArgumentNullException.ThrowIfNull(模组);
        ArgumentNullException.ThrowIfNull(正式存档回读状态);

        var 宿主 = new 兼容引擎游戏(new 兼容引擎运行配置(
            模组包目录: 模组.根目录,
            验收自动完整路线: true));
        宿主.资源库 = new 模组表现资源库(模组.根目录);
        宿主.战斗常量 = 模组.读取已核对Json<当前版本战斗常量>(
            "数据/当前版本战斗常量.json");
        接管结果 = 宿主.接管已有状态(正式存档回读状态);
        return 宿主;
    }

    internal static 兼容引擎游戏 建立正式存档回读宿主(
        只读模组包 模组,
        string 存档路径,
        战斗表现宿主模式 模式,
        out bool 读档成功)
    {
        ArgumentNullException.ThrowIfNull(模组);
        ArgumentException.ThrowIfNullOrWhiteSpace(存档路径);
        if (!Enum.IsDefined(模式))
        {
            throw new ArgumentOutOfRangeException(nameof(模式));
        }

        var 是无画面 = 模式 == 战斗表现宿主模式.无画面;
        var 宿主 = new 兼容引擎游戏(new 兼容引擎运行配置(
            模组包目录: 模组.根目录,
            验收自动完整路线: 是无画面,
            存档目录: Path.GetDirectoryName(Path.GetFullPath(存档路径)),
            战斗表现模式: 模式 == 战斗表现宿主模式.完整
                ? 战斗表现模式.完整
                : 战斗表现模式.快速));
        宿主.资源库 = new 模组表现资源库(模组.根目录);
        宿主.战斗常量 = 模组.读取已核对Json<当前版本战斗常量>(
            "数据/当前版本战斗常量.json");
        读档成功 = 宿主.读取存档(存档路径);
        return 宿主;
    }

    internal static 兼容引擎游戏 建立模式中立规则状态宿主(
        只读模组包 模组,
        游戏状态 状态,
        战斗表现宿主模式 模式,
        string? 存档目录,
        out 剧本推进结果 接管结果)
    {
        ArgumentNullException.ThrowIfNull(模组);
        ArgumentNullException.ThrowIfNull(状态);
        if (!Enum.IsDefined(模式))
        {
            throw new ArgumentOutOfRangeException(nameof(模式));
        }

        var 宿主 = new 兼容引擎游戏(new 兼容引擎运行配置(
            模组包目录: 模组.根目录,
            验收自动完整路线: 模式 == 战斗表现宿主模式.无画面,
            存档目录: 存档目录,
            战斗表现模式: 模式 == 战斗表现宿主模式.完整
                ? 战斗表现模式.完整
                : 战斗表现模式.快速));
        宿主.资源库 = new 模组表现资源库(模组.根目录);
        宿主.战斗常量 = 模组.读取已核对Json<当前版本战斗常量>(
            "数据/当前版本战斗常量.json");
        接管结果 = 宿主.接管已有状态(状态);
        return 宿主;
    }

    internal bool 正式保存当前规则状态(string 原因, out string? 存档路径)
    {
        var 成功 = 保存当前游戏(原因);
        存档路径 = 成功 ? 最后保存路径 : null;
        return 成功;
    }

    internal 游戏状态 取得无画面宿主当前可保存规则状态() =>
        当前游戏 is null
            ? throw new InvalidOperationException("无画面宿主没有当前游戏状态。")
            : 取得可保存规则状态(当前游戏.当前状态);

    protected override void LoadContent()
    {
        图像批次 = new SpriteBatch(GraphicsDevice);
        基准画布 = new RenderTarget2D(
            GraphicsDevice,
            游戏画面规格.基准宽,
            游戏画面规格.基准高,
            false,
            SurfaceFormat.Color,
            DepthFormat.None,
            0,
            RenderTargetUsage.PreserveContents);

        if (配置.模组包目录 is not null)
        {
            资源库 = new 模组表现资源库(配置.模组包目录);
            战斗常量 = 资源库.模组包.读取已核对Json<当前版本战斗常量>(
                "数据/当前版本战斗常量.json");
            if (!是无画面自动验收)
            {
                标题画面 = 建立并登记(资源库.读取Logo画面(0));
                原版工具栏画面 = 资源库.读取原版工具栏();
                R地点光标 = 建立并登记(R地点光标画面工厂.建立());
                R对话光圈 = 建立并登记(R地点光标画面工厂.建立对话光圈());
                音频 = new 音频播放服务(资源库);
                音频.加载第一阶段全部资源();
            }
        }

        if (!string.IsNullOrWhiteSpace(配置.启动读档路径))
        {
            读取存档(配置.启动读档路径);
        }

        刷新菜单画面();
        base.LoadContent();
    }

    protected override void Update(GameTime gameTime)
    {
        if (正式读档接管后必须结束当前输入帧)
        {
            // 启动读档在LoadContent完成接管，必须在首次更新的
            // 输入、表现和规则泵全部执行前消费这个宿主门。
            正式读档接管后必须结束当前输入帧 = false;
            base.Update(gameTime);
            return;
        }

        if (是无画面自动验收)
        {
            SuppressDraw();
        }

        已更新帧数 += 1;
        最近输入 = 输入服务.更新(读取输入());
        var 当前等待可快进 = !游戏内菜单.已打开
            && 剧本结果?.等待?.类型 is 剧本等待类型.文字 or 剧本等待类型.延时;
        var 按住回车 = 最近输入.按住键?.Contains(游戏输入键.剧情快进) == true;
        剧情快进确认脉冲 = 剧情快进服务.更新(
            当前等待可快进 && 按住回车,
            gameTime.ElapsedGameTime);
        剧情快进已激活 = 剧情快进服务.已激活;
        音频?.每帧更新();
        if (战斗消息 is not null && 已更新帧数 >= 战斗消息截止帧)
        {
            战斗消息 = null;
            if (当前游戏?.当前状态.战场.进行中 == true)
            {
                刷新战场画面();
            }
        }

        var 战斗表现占用输入 = 更新战斗表现();
        if (!战斗表现占用输入)
        {
            战斗表现占用输入 = 更新雷具表现();
        }
        if (!战斗表现占用输入
            && 当前游戏?.当前状态.战场 is { 进行中: true, 阶段: not "战前剧本" }
                 && 已更新帧数 % 战场待机换帧间隔 == 0)
        {
            刷新战场人物纹理();
        }

        if (启动流程.阶段 == 启动画面阶段.片头)
        {
            更新片头();
        }

        var 菜单已处理输入 = 游戏内菜单.已打开 && 更新游戏内菜单();
        if (正式读档接管后必须结束当前输入帧)
        {
            // 读档成功只提交新的可保存规则状态和宿主服务。同一输入帧
            // 不得再落入剧本、战场协调器或表现快跳，否则会把刚回读的
            // state5外层检查点当成普通继续点消费。
            正式读档接管后必须结束当前输入帧 = false;
            同步逻辑画布和窗口();
            刷新菜单画面();
            刷新游戏内菜单画面();
            base.Update(gameTime);
            return;
        }
        var 动作 = 菜单已处理输入
            ? 启动流程动作.无
            : 启动流程.处理输入(最近输入, 菜单布局);
        if (启动流程.阶段 != 启动画面阶段.片头 && 片头 is not null)
        {
            关闭片头();
        }

        if ((配置.验收自动开始新游戏 || 配置.验收自动完整路线)
            && !自动新游戏已执行
            && 启动流程.阶段 == 启动画面阶段.主菜单
            && 已更新帧数 >= 5)
        {
            自动新游戏已执行 = true;
            动作 = 启动流程.执行当前项目();
        }

        执行动作(动作);
        if (!验收菜单已打开
            && !string.IsNullOrWhiteSpace(配置.验收自动打开菜单页)
            && 当前游戏 is not null
            && 工具栏功能可用())
        {
            验收菜单已打开 = true;
            打开验收菜单页(配置.验收自动打开菜单页);
            菜单已处理输入 = true;
        }
        if (!剧情推进目标已到达
            && !菜单已处理输入
            && !游戏内菜单.已打开
            && !战斗表现占用输入)
        {
            菜单已处理输入 = 处理工具栏和快捷键();
        }

        if (!是无画面自动验收
            && !剧情推进目标已到达
            && !菜单已处理输入
            && !游戏内菜单.已打开
            && !战斗表现占用输入)
        {
            if (当前游戏 is not null && 应进入更新战斗(当前游戏.当前状态))
            {
                更新战斗();
            }
            else
            {
                更新剧情();
            }
        }
        检查剧情推进停止点();
        同步逻辑画布和窗口();
        刷新菜单画面();
        刷新游戏内菜单画面();

        if (是无画面自动验收 && 配置.验收自动完整路线)
        {
            _ = 执行一次无画面自动验收宿主更新();
        }

        if (配置.验收稳定后保存
            && 最后保存路径 is null
            && (验收路线已经到达稳定结局() || 验收菜单已打开)
            && 当前游戏 is not null)
        {
            保存当前游戏(
                剧情推进目标已到达
                    ? $"剧情推进到达停止点：{剧情推进目标说明}"
                    : "完整路线稳定边界验收");
        }

        if (配置.验收报告路径 is not null
            && !报告已写
            && (配置.验收截图路径 is null || 截图已写)
            && (!配置.验收自动完整路线
                && 已更新帧数 >= (
                    配置.启动读档路径 is not null && 配置.自动退出帧 is not null
                        ? Math.Max(1, 配置.自动退出帧.Value - 2)
                        : Math.Min(22, 配置.自动退出帧 ?? 22))
                || 配置.验收自动完整路线
                && (验收路线已经到达稳定结局()
                    || 已更新帧数 >= (配置.自动退出帧 ?? int.MaxValue) - 2)))
        {
            写验收报告();
            报告已写 = true;
        }

        if (配置.验收自动完整路线
            && 验收路线已经到达稳定结局()
            && (配置.验收报告路径 is null || 报告已写)
            && (配置.验收截图路径 is null || 截图已写))
        {
            Exit();
        }
        else if (Keyboard.GetState().IsKeyDown(Keys.Escape)
            && 当前游戏 is null
            && !游戏内菜单.已打开)
        {
            Exit();
        }
        else if (配置.自动退出帧 is not null && 已更新帧数 >= 配置.自动退出帧.Value)
        {
            Exit();
        }

        base.Update(gameTime);
    }

    internal 无画面宿主批次结果 执行一次无画面自动验收宿主更新()
    {
        // 无画面验收不需要等显示器一秒刷新六十次。每个宿主更新批量推进
        // 正式状态机，剧情等待、战斗动作、事件扫描和切换规则都没有绕过。
        // 这只缩短自动回归耗时，不改变玩家正常游玩速度。
        // 全量剧情有数万个解释器边界。无画面验收没有绘制和
        // 人工输入需求，可以在一次宿主更新里多跑一些正式状态机。
        // 报告会精确保留剧本、场景、段和命令号，因此不需要为了定位错误
        // 把全量验收限制在很小的批量。512步仍会定期返回宿主，但能让二十二章
        // 的重复回归明显加快。
        return 执行一次无画面宿主批次();
    }

    private enum 无画面快跳无新结果策略
    {
        新建场景结束,
        保留现有结果并替换状态,
        保留现有结果,
    }

    private 战斗表现屏障步骤结果 执行并登记本次无画面表现批次消费(
        游戏状态 状态,
        无画面快跳无新结果策略 无新结果策略)
    {
        var 步骤 = 战斗表现屏障接口.明确快跳一步(
            S战场派发器
                ?? throw new InvalidOperationException("S战场派发器没有初始化。"),
            状态);
        登记本次P1轨迹(步骤);
        剧本结果 = 步骤.剧本结果
            ?? 无新结果策略 switch
            {
                无画面快跳无新结果策略.新建场景结束 => new 剧本推进结果(
                    步骤.可保存规则状态,
                    剧本推进结果类型.场景结束,
                    null,
                    []),
                无画面快跳无新结果策略.保留现有结果并替换状态 =>
                    剧本结果 is null
                        ? null
                        : 剧本结果 with { 状态 = 步骤.可保存规则状态 },
                无画面快跳无新结果策略.保留现有结果 => 剧本结果,
                _ => throw new ArgumentOutOfRangeException(nameof(无新结果策略)),
            };
        return 步骤;
    }

    private void 登记本次P1轨迹(战斗表现屏障步骤结果 步骤)
    {
        if (步骤.本次消费批次 is not { } 轨迹)
        {
            return;
        }
        本次无画面宿主消费表现批次 = true;
        if (!模式中立宿主原子步正在执行)
        {
            return;
        }
        if (本次宿主P1轨迹 is not null)
        {
            throw new InvalidOperationException("一个宿主原子步不得消费多个表现批次。");
        }

        本次宿主P1轨迹 = 轨迹;
    }

    internal 无画面宿主批次结果 执行一次无画面宿主批次()
    {
        if (!是无画面自动验收)
        {
            throw new InvalidOperationException("只有无画面自动验收宿主可以执行该批次。");
        }
        if (当前游戏 is null)
        {
            throw new InvalidOperationException("无画面宿主没有可推进的正式游戏状态。");
        }

        var 步前 = 取得可保存规则状态(当前游戏.当前状态);
        var 实际原子步数 = 0;
        剧本推进结果? 最后剧本结果 = null;
        var 最后可观察可保存规则状态 = 步前;
        int? 首次必须结束步号 = null;
        无画面宿主原子步结果? 首次必须结束原子步 = null;
        const int 每批逻辑步数 = 无画面宿主每批最大原子步数;
        for (var i = 0; i < 每批逻辑步数; i += 1)
        {
            var 原子步 = 执行一次无画面宿主原子步();
            实际原子步数 += 1;
            最后剧本结果 = 原子步.剧本结果 ?? 最后剧本结果;
            最后可观察可保存规则状态 = 原子步.步后可保存规则状态
                ?? 原子步.步前可保存规则状态;
            if (首次必须结束步号 is null && 原子步.必须结束当前宿主批次)
            {
                首次必须结束步号 = 实际原子步数;
                首次必须结束原子步 = 原子步;
            }
            if (验收路线已经到达稳定结局()
                || 当前游戏 is null
                || 游戏内菜单.已打开
                || 剧情推进目标已到达
                || 自动完整路线停止原因 is not null
                || 原子步.必须结束当前宿主批次)
            {
                break;
            }
        }

        var 宿主状态已释放 = 当前游戏 is null;
        return new 无画面宿主批次结果(
            步前,
            宿主状态已释放 ? null : 取得可保存规则状态(当前游戏!.当前状态),
            实际原子步数,
            最后剧本结果,
            宿主状态已释放,
            最后可观察可保存规则状态,
            首次必须结束步号 is not null,
            首次必须结束步号,
            首次必须结束原子步,
            首次必须结束原子步?.本次P1轨迹,
            实际原子步数 == 每批逻辑步数 && 首次必须结束步号 is null);
    }

    internal 无画面宿主原子步结果 执行一次无画面宿主原子步()
    {
        if (!是无画面自动验收)
        {
            throw new InvalidOperationException("只有无画面自动验收宿主可以执行该原子步。");
        }
        var 结果 = 执行一次模式中立战斗宿主原子步();
        return new 无画面宿主原子步结果(
            结果.步前可保存规则状态,
            结果.步后可保存规则状态,
            结果.剧本结果,
            结果.本次消费任意表现批次,
            结果.本次P1轨迹,
            结果.必须结束当前宿主原子步,
            结果.宿主状态已释放);
    }

    internal 战斗表现宿主原子步结果 执行一次模式中立战斗宿主原子步()
    {
        if (当前游戏 is null)
        {
            throw new InvalidOperationException("宿主没有可推进的正式游戏状态。");
        }
        if (剧本解释器 is null
            || S战场派发器 is null
            || 战场回合协调器 is null
            || 战斗控制器 is null)
        {
            throw new InvalidOperationException("宿主的正式剧本或战斗服务没有完整建立。");
        }

        var 模式 = 是无画面自动验收
            ? 战斗表现宿主模式.无画面
            : 配置.战斗表现模式 == 战斗表现模式.快速
                ? 战斗表现宿主模式.快速
                : 战斗表现宿主模式.完整;
        var 步前 = 取得可保存规则状态(当前游戏.当前状态);
        if (正式读档接管后必须结束当前输入帧)
        {
            正式读档接管后必须结束当前输入帧 = false;
            return new 战斗表现宿主原子步结果(
                模式, 步前, 步前, null, false, null, true, false, true);
        }

        模式中立宿主原子步正在执行 = true;
        try
        {
            var 步前剧本结果 = 剧本结果;
            本次无画面宿主消费表现批次 = false;
            本次宿主P1轨迹 = null;
            自动验收逻辑步数 += 1;
            if (模式 == 战斗表现宿主模式.完整)
            {
                已更新帧数 += 1;
                模式中立原子步禁止绘制 = true;
                try
                {
                    var 表现占用 = 更新战斗表现();
                    if (!表现占用)
                    {
                        表现占用 = 更新雷具表现();
                    }
                    if (!表现占用
                        && 本次宿主P1轨迹 is null
                        && !战斗表现正在播放
                        && !雷具表现正在播放
                        && !验收路线已经到达稳定结局()
                        && !游戏内菜单.已打开)
                    {
                        if (应进入更新战斗(当前游戏.当前状态))
                        {
                            更新战斗();
                        }
                        else
                        {
                            更新剧情();
                        }
                    }
                }
                finally
                {
                    模式中立原子步禁止绘制 = false;
                }
            }
            else
            {
                var 签名 = 建立自动验收状态签名(当前游戏.当前状态);
                if (string.Equals(签名, 自动验收上次状态签名, StringComparison.Ordinal))
                {
                    自动验收相同状态次数 += 1;
                    if (自动验收相同状态次数 >= 4_096)
                    {
                        自动完整路线停止原因 = $"自动路线连续4096步没有任何状态变化：{签名}";
                        Console.WriteLine($"[自动路线] {自动完整路线停止原因}");
                        return 建立模式中立宿主原子步结果(模式, 步前, 步前剧本结果);
                    }
                }
                else
                {
                    自动验收上次状态签名 = 签名;
                    自动验收相同状态次数 = 0;
                }

                if (!验收路线已经到达稳定结局() && !游戏内菜单.已打开)
                {
                    if (应进入更新战斗(当前游戏.当前状态))
                    {
                        更新战斗();
                    }
                    else
                    {
                        更新剧情();
                    }

                    检查剧情推进停止点();
                }
            }

            return 建立模式中立宿主原子步结果(模式, 步前, 步前剧本结果);
        }
        finally
        {
            模式中立宿主原子步正在执行 = false;
        }
    }

    private 战斗表现宿主原子步结果 建立模式中立宿主原子步结果(
        战斗表现宿主模式 模式,
        游戏状态 步前,
        剧本推进结果? 步前剧本结果)
    {
        var 宿主状态已释放 = 当前游戏 is null;
        var 步后 = 宿主状态已释放
            ? null
            : 取得可保存规则状态(当前游戏!.当前状态);
        var 本步剧本结果 = ReferenceEquals(步前剧本结果, 剧本结果)
            ? null
            : 剧本结果;
        var 外部等待 = 本步剧本结果?.类型 == 剧本推进结果类型.等待
            || 步后?.剧本解释器.等待类型 != 剧本等待类型.无;
        var PhaseS等待 = 步前.战场.战场回合阶段S is not null
            || 步后?.战场.战场回合阶段S is not null;
        var 动作发布 = 步前.战场.动作收尾 is null
            && 步后?.战场.动作收尾 is not null;
        var 野球拳单场原子边界 = 步前.战场.野球拳续执行状态?.续点
                == 野球拳续执行点.单场交锋
            || 步后?.战场.野球拳续执行状态?.续点
                == 野球拳续执行点.单场交锋;
        var 必须结束 = 本次无画面宿主消费表现批次
            || 模式 == 战斗表现宿主模式.完整
                && (战斗表现正在播放 || 雷具表现正在播放)
            || 外部等待
            || PhaseS等待
            || 动作发布
            || 野球拳单场原子边界;
        return new 战斗表现宿主原子步结果(
            模式,
            步前,
            步后,
            本步剧本结果,
            本次无画面宿主消费表现批次,
            本次宿主P1轨迹,
            必须结束,
            宿主状态已释放,
            false);
    }

    private void 检查剧情推进停止点()
    {
        var 停止条件 = 配置.推进停止条件;
        var 状态 = 当前游戏?.当前状态;
        if (停止条件 is null || 状态 is null || 剧情推进目标已到达)
        {
            return;
        }

        if (自动路线进入战斗次数 > 已计数完成战斗的进入序号
            && !状态.战场.进行中
            && 状态.战场.结果 != 战斗结果.未结束)
        {
            已计数完成战斗的进入序号 = 自动路线进入战斗次数;
            自动路线完成战斗次数 += 1;
            记录自动路线步骤(
                $"{状态.战场.S剧本文件} 完成战斗{自动路线完成战斗次数}，结果{状态.战场.结果}");
        }

        var 已到达 = 停止条件.停止点 switch
        {
            剧情推进停止点.完整路线 => 自动完整路线已完成,
            剧情推进停止点.进入战斗 =>
                自动路线进入战斗次数 >= 停止条件.次数
                && 状态.战场.进行中
                && 状态.战场.阶段 != "战前剧本",
            剧情推进停止点.完成战斗 =>
                自动路线完成战斗次数 >= 停止条件.次数,
            剧情推进停止点.完成战斗演出 =>
                自动路线完成战斗演出次数 >= 停止条件.次数,
            剧情推进停止点.到达剧本 => string.Equals(
                状态.剧本解释器.剧本文件,
                剧情推进停止条件.规范剧本文件名(停止条件.剧本文件!),
                StringComparison.OrdinalIgnoreCase),
            _ => false,
        };
        if (!已到达)
        {
            return;
        }

        剧情推进目标已到达 = true;
        剧情推进目标说明 = 停止条件.说明();
        记录自动路线步骤($"剧情推进停止：{剧情推进目标说明}");
        Console.WriteLine($"[剧情推进] 已到达停止点：{剧情推进目标说明}");
    }

    private string 建立自动验收状态签名(游戏状态 状态) =>
        $"返回={剧本结果?.类型};"
        + $"剧本={状态.剧本解释器.剧本文件};场景={状态.剧本解释器.场景号};"
        + $"段={状态.剧本解释器.段号};命令={状态.剧本解释器.当前命令全局序号};"
        + $"执行={状态.剧本解释器.正在执行};等待={状态.剧本解释器.等待类型};"
        + $"下一剧本={状态.全局剧情.下一剧本};"
        + $"自由R={状态.R剧情场景.自由R取得控制权}/{状态.R剧情场景.事件扫描中};"
        + $"自由R输入={自由R等待输入}/{自由R需要刷新}/{自由R正在点击}/{自由R正在无点击刷新};"
        + $"战场={状态.战场.进行中}/{状态.战场.阶段}/{状态.战场.结果};"
        + $"扫描={状态.战场.事件扫描中};当前回合={状态.战场.回合};"
        + $"当前阵营={状态.战场.当前阵营};敌方位置={状态.战场.敌方扫描位置}";

    private void 更新片头()
    {
        if (!已尝试打开片头 && 已更新帧数 >= 2)
        {
            已尝试打开片头 = true;
            if (资源库 is null)
            {
                启动流程.片头无法播放();
                片头错误 = "没有提供MOD包，无法取得片头视频。";
                return;
            }

            try
            {
                片头 = new Windows片头播放器();
                var 路径 = 资源库.取得已核对文件路径(资源库.音频视频.片头视频.包内相对路径);
                片头.打开并播放(
                    路径,
                    Window.Handle,
                    游戏画面规格.基准宽,
                    游戏画面规格.基准高);
                片头打开成功 = true;
            }
            catch (Exception 异常)
            {
                片头错误 = $"{异常.GetType().Name}: {异常.Message}";
                关闭片头();
                启动流程.片头无法播放();
                return;
            }
        }

        if (片头 is null)
        {
            return;
        }

        try
        {
            if (!片头确认播放)
            {
                片头确认播放 = 片头.正在播放;
            }

            if (片头.已自然结束())
            {
                关闭片头();
                启动流程.片头自然结束();
            }
        }
        catch (Exception 异常)
        {
            片头错误 = $"{异常.GetType().Name}: {异常.Message}";
            关闭片头();
            启动流程.片头无法播放();
        }
    }

    private void 执行动作(启动流程动作 动作)
    {
        switch (动作)
        {
            case 启动流程动作.无:
                return;
            case 启动流程动作.开始新游戏:
                建立新游戏();
                return;
            case 启动流程动作.读取存档:
                打开存档页面(游戏内菜单页.读取进度);
                return;
            case 启动流程动作.退出游戏:
                Exit();
                return;
            default:
                throw new InvalidOperationException($"未知启动动作：{动作}");
        }
    }

    private void 建立新游戏()
    {
        if (资源库 is null)
        {
            throw new InvalidOperationException("没有MOD包，不能建立新游戏。");
        }

        音频?.停止音乐();
        音频?.停止音效();
        var 状态 = 新游戏状态工厂.建立(
            资源库.模组包,
            Guid.NewGuid(),
            DateTimeOffset.UtcNow);
        游戏状态核对器.核对(状态, 资源库.模组包);
        当前游戏 = new 游戏状态容器(状态);
        最近完成状态 = null;
        失败已经稳定返回主菜单 = false;
        自动R已经尝试.Clear();
        自动R已经报告首次控制.Clear();
        自动完整路线已完成 = false;
        自动完整路线停止原因 = null;
        自动路线进入战斗次数 = 0;
        自动路线完成战斗次数 = 0;
        自动路线完成战斗演出次数 = 0;
        已计数完成战斗的进入序号 = 0;
        剧情推进目标已到达 = false;
        剧情推进目标说明 = null;
        自动路线最近步骤.Clear();
        自动验收最近等待任务ID = null;
        自动验收等待计数 = 0;
        自动验收逻辑步数 = 0;
        自动验收上次状态签名 = null;
        自动验收相同状态次数 = 0;
        当前父存档ID = null;
        当前战斗行动快照ID = null;
        最近自动快照状态摘要 = null;
        最后保存路径 = null;
        读档来源路径 = null;
        存档提示 = null;
        战场移动表现任务ID = null;
        战场移动表现上次推进帧 = 0;
        战斗表现队列 = [];
        雷具表现队列 = [];
        雷具表现位置 = 0;
        雷具表现最终状态 = null;
        战斗表现位置 = 0;
        战斗表现刷新签名 = "";
        战斗表现最终状态 = null;
        剧本解释器 = new 第一阶段EEX解释器(资源库.模组包);
        自由R派发器 = new 自由R事件派发器(剧本解释器);
        S战场派发器 = new S战场事件派发器(剧本解释器);
        战场回合协调器 = new 第一阶段战场回合协调器(剧本解释器);
        战斗控制器 = new 第一阶段战斗控制器(资源库.模组包);
        剧本结果 = 剧本解释器.推进(状态);
        当前游戏.替换(剧本结果.状态);
        新游戏摘要 = 游戏状态比较器.生成摘要(状态);
        刷新剧情画面();
    }

    private string 取得存档目录()
    {
        if (!string.IsNullOrWhiteSpace(配置.存档目录))
        {
            return Path.GetFullPath(配置.存档目录);
        }

        return Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "曹操传兼容引擎",
            "新金庸群侠传2",
            "存档");
    }

    private bool 工具栏功能可用()
    {
        var 状态 = 当前游戏?.当前状态;
        if (状态 is null || 状态.战场.进行中 || 状态.单挑.进行中)
        {
            return false;
        }

        var 许可 = 状态.全局剧情.全局兼容状态
            .LastOrDefault(项 => string.Equals(项.名称, "R菜单许可", StringComparison.Ordinal))
            ?.值 ?? 0;
        return 许可 != 0
            && 状态.R剧情场景.自由R取得控制权
            && !状态.R剧情场景.事件扫描中
            && !状态.剧本解释器.正在执行
            && 状态.剧本解释器.等待类型 == 剧本等待类型.无;
    }

    private bool 保存功能可用()
    {
        var 状态 = 当前游戏?.当前状态;
        if (状态 is null
            || !状态.错误与诊断.可以继续运行
            || 状态.单挑.进行中)
        {
            return false;
        }

        return 状态.战场.进行中 || 工具栏功能可用();
    }

    private bool 设置功能可用() =>
        当前游戏?.当前状态.错误与诊断.可以继续运行 == true;

    private bool 处理工具栏和快捷键()
    {
        if (当前游戏 is null || 最近输入 is null)
        {
            return false;
        }

        var 功能可用 = 工具栏功能可用();
        var 保存可用 = 保存功能可用();
        var 设置可用 = 设置功能可用();
        if (最近输入.新按键.Contains(游戏输入键.大厅))
        {
            if (功能可用)
            {
                游戏内菜单.打开(游戏内菜单页.战前大厅);
            }
            return true;
        }
        if (最近输入.新按键.Contains(游戏输入键.保存))
        {
            if (保存可用)
            {
                打开存档页面(游戏内菜单页.保存进度);
            }
            return true;
        }

        if (最近输入.新鼠标右键 && 功能可用)
        {
            打开存档页面(游戏内菜单页.保存进度);
            return true;
        }

        if (!最近输入.新鼠标左键 || !最近输入.鼠标在画布内)
        {
            return false;
        }

        var 点击位置 = new Microsoft.Xna.Framework.Point(最近输入.鼠标逻辑X, 最近输入.鼠标逻辑Y);
        if (功能可用 && 游戏内菜单状态.战前大厅按钮.Contains(点击位置))
        {
            游戏内菜单.打开(游戏内菜单页.战前大厅);
            return true;
        }

        var 按钮 = 游戏内菜单状态.命中工具栏按钮(最近输入.鼠标逻辑X, 最近输入.鼠标逻辑Y);
        if (按钮 is null)
        {
            return false;
        }

        if (按钮 == 0)
        {
            游戏内菜单.打开(游戏内菜单页.退出确认);
        }
        else if (按钮 == 1 && 保存可用)
        {
            打开存档页面(游戏内菜单页.保存进度);
        }
        else if (按钮 == 3 && 设置可用)
        {
            游戏内菜单.打开(游戏内菜单页.系统设置);
        }
        else if (功能可用)
        {
            switch (按钮.Value)
            {
                case 2:
                    打开存档页面(游戏内菜单页.读取进度);
                    break;
                case 4:
                    游戏内菜单.打开(游戏内菜单页.部队装备);
                    break;
                case 5:
                    游戏内菜单.打开(游戏内菜单页.背包物品);
                    break;
                case 6:
                    游戏内菜单.打开(游戏内菜单页.人物情报);
                    break;
                case 7:
                    游戏内菜单.打开(游戏内菜单页.宝物图鉴);
                    break;
            }
        }

        return true;
    }

    private void 打开存档页面(游戏内菜单页 页面)
    {
        游戏内菜单.打开(页面);
        刷新存档目录();
    }

    private void 打开快照树页面()
    {
        游戏内菜单.打开(游戏内菜单页.快照树);
        刷新快照树();
    }

    private void 打开验收菜单页(string 页面)
    {
        if (!Enum.TryParse<游戏内菜单页>(页面, ignoreCase: false, out var 结果)
            || 结果 == 游戏内菜单页.无)
        {
            throw new ArgumentException($"未知验收菜单页：{页面}");
        }

        if (结果 is 游戏内菜单页.保存进度 or 游戏内菜单页.读取进度)
        {
            打开存档页面(结果);
        }
        else
        {
            游戏内菜单.打开(结果);
        }
    }

    private void 刷新存档目录()
    {
        游戏内菜单.存档 = 新引擎存档目录.列出(取得存档目录());
        if (游戏内菜单.存档.Count == 0)
        {
            游戏内菜单.选择位置 = 0;
            游戏内菜单.滚动位置 = 0;
            return;
        }

        游戏内菜单.选择位置 = Math.Clamp(游戏内菜单.选择位置, 0, 游戏内菜单.存档.Count - 1);
        修正菜单滚动(游戏内菜单状态.存档可见行数);
    }

    private void 刷新快照树()
    {
        游戏内菜单.快照树 = 快照树目录.建立(取得存档目录(), 当前父存档ID);
        var 数量 = 游戏内菜单.快照树.节点.Count;
        游戏内菜单.选择位置 = 数量 == 0 ? 0 : Math.Clamp(游戏内菜单.选择位置, 0, 数量 - 1);
        游戏内菜单.滚动位置 = 数量 == 0 ? 0 : Math.Clamp(游戏内菜单.滚动位置, 0, 数量 - 1);
        if (数量 > 0)
        {
            载入当前快照说明();
            修正菜单滚动(游戏内菜单状态.存档可见行数);
        }
    }

    private void 载入当前快照说明()
    {
        if (游戏内菜单.快照树.节点.Count == 0) return;
        var 节点 = 游戏内菜单.快照树.节点[Math.Clamp(游戏内菜单.选择位置, 0, 游戏内菜单.快照树.节点.Count - 1)];
        游戏内菜单.快照名称 = 节点.名称;
        游戏内菜单.快照备注 = 节点.备注;
    }

    private bool 更新游戏内菜单()
    {
        if (最近输入 is null)
        {
            return true;
        }

        if (最近输入.新按键.Contains(游戏输入键.取消))
        {
            if (游戏内菜单.当前页 is 游戏内菜单页.选择出战
                or 游戏内菜单页.商店买入
                or 游戏内菜单页.商店卖出)
            {
                游戏内菜单.打开(游戏内菜单页.战前大厅);
                return true;
            }

            if (游戏内菜单.当前页 == 游戏内菜单页.部队装备
                && 游戏内菜单.装备阶段 != 部队装备操作阶段.浏览人物)
            {
                游戏内菜单.装备阶段 = 游戏内菜单.装备阶段 == 部队装备操作阶段.选择仓库物品
                    ? 部队装备操作阶段.选择槽位
                    : 部队装备操作阶段.浏览人物;
                游戏内菜单.选择位置 = 游戏内菜单.装备槽选择位置;
                游戏内菜单.滚动位置 = 0;
                游戏内菜单.提示 = null;
                if (游戏内菜单.装备阶段 == 部队装备操作阶段.浏览人物)
                {
                    游戏内菜单.页面分区选择位置 = 0;
                }
                return true;
            }

            if (游戏内菜单.确认删除)
            {
                游戏内菜单.确认删除 = false;
                游戏内菜单.提示 = null;
            }
            else
            {
                游戏内菜单.关闭();
            }
            return true;
        }

        if (游戏内菜单.当前页 == 游戏内菜单页.快照树
            && 最近输入.新按键.Contains(游戏输入键.保存))
        {
            保存当前快照说明();
            return true;
        }

        if (最近输入.新鼠标右键)
        {
            游戏内菜单.关闭();
            return true;
        }

        var 数量 = 当前页面项目数();
        if (最近输入.新按键.Contains(游戏输入键.上) && 数量 > 0)
        {
            游戏内菜单.选择位置 = (游戏内菜单.选择位置 + 数量 - 1) % 数量;
            游戏内菜单.确认删除 = false;
            修正菜单滚动(页面可见行数());
        }
        else if (最近输入.新按键.Contains(游戏输入键.下) && 数量 > 0)
        {
            游戏内菜单.选择位置 = (游戏内菜单.选择位置 + 1) % 数量;
            游戏内菜单.确认删除 = false;
            修正菜单滚动(页面可见行数());
        }
        if (游戏内菜单.当前页 == 游戏内菜单页.快照树
            && 数量 > 0
            && (最近输入.新按键.Contains(游戏输入键.上)
                || 最近输入.新按键.Contains(游戏输入键.下)))
        {
            载入当前快照说明();
        }

        if (游戏内菜单.当前页 == 游戏内菜单页.系统设置)
        {
            if (最近输入.新按键.Contains(游戏输入键.左)) 调整当前系统设置(-1);
            if (最近输入.新按键.Contains(游戏输入键.右)) 调整当前系统设置(1);
        }
        else if (游戏内菜单.当前页 == 游戏内菜单页.部队装备 && 数量 > 0)
        {
            var 人物数 = 当前游戏 is null ? 0 : 取得已加入人物号(当前游戏.当前状态).Length;
            if (游戏内菜单.装备阶段 == 部队装备操作阶段.浏览人物
                && 最近输入.新按键.Contains(游戏输入键.左)
                && 人物数 > 0)
            {
                游戏内菜单.人物选择位置 =
                    (游戏内菜单.人物选择位置 + 人物数 - 1) % 人物数;
            }
            if (游戏内菜单.装备阶段 == 部队装备操作阶段.浏览人物
                && 最近输入.新按键.Contains(游戏输入键.右)
                && 人物数 > 0)
            {
                游戏内菜单.人物选择位置 =
                    (游戏内菜单.人物选择位置 + 1) % 人物数;
            }
        }
        else if (游戏内菜单.当前页 is 游戏内菜单页.商店买入 or 游戏内菜单页.商店卖出)
        {
            if (最近输入.新按键.Contains(游戏输入键.左))
            {
                游戏内菜单.交易数量 = Math.Max(1, 游戏内菜单.交易数量 - 1);
            }
            if (最近输入.新按键.Contains(游戏输入键.右))
            {
                var 最大 = 取得当前交易最大数量();
                游戏内菜单.交易数量 = Math.Min(最大, 游戏内菜单.交易数量 + 1);
            }
        }

        处理菜单鼠标(数量);

        if (最近输入.新按键.Contains(游戏输入键.删除)
            && 游戏内菜单.当前页 == 游戏内菜单页.快照树
            && 游戏内菜单.快照树.节点.Count > 0)
        {
            删除当前快照分支();
        }
        else if (最近输入.新按键.Contains(游戏输入键.删除)
            && 游戏内菜单.当前页 is 游戏内菜单页.保存进度 or 游戏内菜单页.读取进度
            && 游戏内菜单.存档.Count > 0)
        {
            删除当前存档();
        }

        if (最近输入.新按键.Contains(游戏输入键.次要确认)
            && 游戏内菜单.当前页 is 游戏内菜单页.保存进度 or 游戏内菜单页.读取进度)
        {
            打开快照树页面();
            return true;
        }
        if (最近输入.新按键.Contains(游戏输入键.次要确认)
            && 游戏内菜单.当前页 == 游戏内菜单页.快照树)
        {
            游戏内菜单.快照编辑字段 = 1 - 游戏内菜单.快照编辑字段;
            return true;
        }
        if (最近输入.新按键.Contains(游戏输入键.次要确认)
            && 游戏内菜单.当前页 == 游戏内菜单页.选择出战)
        {
            确认当前出战阵容();
            return true;
        }

        if (最近输入.新按键.Contains(游戏输入键.确认))
        {
            执行菜单确认();
        }

        return true;
    }

    private int 当前页面项目数()
    {
        var 状态 = 当前游戏?.当前状态;
        return 游戏内菜单.当前页 switch
        {
            游戏内菜单页.保存进度 or 游戏内菜单页.读取进度 => 游戏内菜单.存档.Count,
            游戏内菜单页.快照树 => 游戏内菜单.快照树.节点.Count,
            游戏内菜单页.系统设置 => 游戏内菜单.页面分区选择位置 == 0 ? 2 : 5,
            游戏内菜单页.部队装备 => 游戏内菜单.装备阶段 switch
            {
                部队装备操作阶段.浏览人物 => 状态 is null ? 0 : 取得已加入人物号(状态).Length,
                部队装备操作阶段.选择槽位 => 3,
                部队装备操作阶段.选择仓库物品 => 取得可装备仓库项().Length + 1,
                _ => 0,
            },
            游戏内菜单页.背包物品 => 状态?.背包和金钱.物品.Count(项 => 项.数量 > 0) ?? 0,
            游戏内菜单页.人物情报 => 状态?.队伍与人物.人物.Count(项 => 项.加入状态 != 人物加入状态.未加入) ?? 0,
            游戏内菜单页.宝物图鉴 => 资源库?.模组包.物品.Count(项 => 项.宝物图鉴标记 != 0) ?? 0,
            游戏内菜单页.战前大厅 => 4,
            游戏内菜单页.选择出战 => 当前游戏 is null
                ? 0
                : 当前版本战前大厅规则.建立出战快照(
                    当前游戏.当前状态,
                    游戏内菜单.出战选择人物号).人物.Count,
            游戏内菜单页.商店买入 or 游戏内菜单页.商店卖出 => 取得大厅交易项().Length,
            _ => 0,
        };
    }

    private int 页面可见行数() => 游戏内菜单.当前页 switch
    {
        游戏内菜单页.保存进度 or 游戏内菜单页.读取进度 or 游戏内菜单页.快照树 => 游戏内菜单状态.存档可见行数,
        游戏内菜单页.背包物品 => 8,
        游戏内菜单页.人物情报 => 游戏内菜单状态.人物情报可见行数,
        游戏内菜单页.宝物图鉴 => 游戏内菜单状态.宝物图鉴可见行数,
        游戏内菜单页.部队装备 => 游戏内菜单.装备阶段 == 部队装备操作阶段.选择仓库物品 ? 6 : 3,
        游戏内菜单页.战前大厅 => 4,
        游戏内菜单页.选择出战 => 7,
        游戏内菜单页.商店买入 or 游戏内菜单页.商店卖出 => 7,
        _ => 1,
    };

    private void 修正菜单滚动(int 可见行)
    {
        if (游戏内菜单.选择位置 < 游戏内菜单.滚动位置)
        {
            游戏内菜单.滚动位置 = 游戏内菜单.选择位置;
        }
        else if (游戏内菜单.选择位置 >= 游戏内菜单.滚动位置 + 可见行)
        {
            游戏内菜单.滚动位置 = 游戏内菜单.选择位置 - 可见行 + 1;
        }
    }

    private void 处理菜单鼠标(int 数量)
    {
        if (最近输入 is null || !最近输入.新鼠标左键 || !最近输入.鼠标在画布内)
        {
            return;
        }

        if (游戏内菜单.当前页 is 游戏内菜单页.保存进度 or 游戏内菜单页.读取进度 or 游戏内菜单页.快照树)
        {
            处理存档页鼠标(数量);
            return;
        }

        var 点 = new Microsoft.Xna.Framework.Point(最近输入.鼠标逻辑X, 最近输入.鼠标逻辑Y);
        if (处理左侧分区鼠标(点))
        {
            return;
        }

        if (游戏内菜单状态.页面返回按钮.Contains(点)
            || 游戏内菜单状态.页面主要按钮.Contains(点)
            || 游戏内菜单状态.页面次要按钮.Contains(点))
        {
            if (游戏内菜单状态.页面返回按钮.Contains(点))
            {
                if (游戏内菜单.当前页 == 游戏内菜单页.部队装备
                    && 游戏内菜单.装备阶段 != 部队装备操作阶段.浏览人物)
                {
                    游戏内菜单.装备阶段 = 游戏内菜单.装备阶段 == 部队装备操作阶段.选择仓库物品
                        ? 部队装备操作阶段.选择槽位
                        : 部队装备操作阶段.浏览人物;
                    游戏内菜单.选择位置 = 游戏内菜单.装备槽选择位置;
                    游戏内菜单.滚动位置 = 0;
                    if (游戏内菜单.装备阶段 == 部队装备操作阶段.浏览人物)
                    {
                        游戏内菜单.页面分区选择位置 = 0;
                    }
                }
                else if (游戏内菜单.当前页 is 游戏内菜单页.选择出战
                         or 游戏内菜单页.商店买入
                         or 游戏内菜单页.商店卖出)
                {
                    游戏内菜单.打开(游戏内菜单页.战前大厅);
                }
                else
                {
                    游戏内菜单.关闭();
                }
                return;
            }
            if (游戏内菜单状态.页面主要按钮.Contains(点))
            {
                if (游戏内菜单.当前页 == 游戏内菜单页.部队装备 && 数量 > 0)
                {
                    if (游戏内菜单.装备阶段 == 部队装备操作阶段.浏览人物)
                    {
                        游戏内菜单.人物选择位置 =
                            (游戏内菜单.人物选择位置 + 数量 - 1) % 数量;
                    }
                    else
                    {
                        执行部队装备确认();
                    }
                }
                else
                {
                    执行菜单确认();
                }
                return;
            }
            if (游戏内菜单状态.页面次要按钮.Contains(点))
            {
                if (游戏内菜单.当前页 == 游戏内菜单页.部队装备 && 数量 > 0)
                {
                    if (游戏内菜单.装备阶段 == 部队装备操作阶段.浏览人物)
                    {
                        游戏内菜单.人物选择位置 =
                            (游戏内菜单.人物选择位置 + 1) % 数量;
                    }
                }
                else if (游戏内菜单.当前页 == 游戏内菜单页.选择出战)
                {
                    确认当前出战阵容();
                }
                else if (游戏内菜单.当前页 is 游戏内菜单页.保存进度 or 游戏内菜单页.读取进度
                    && 游戏内菜单.存档.Count > 0)
                {
                    删除当前存档();
                }
                return;
            }
        }

        if (数量 == 0)
        {
            return;
        }

        int? 命中 = null;
        if (游戏内菜单.当前页 == 游戏内菜单页.系统设置)
        {
            for (var i = 0; i < 数量; i += 1)
            {
                if (游戏内菜单状态.设置项目区域(i).Contains(点))
                {
                    命中 = i;
                    break;
                }
            }
        }
        else if (游戏内菜单.当前页 == 游戏内菜单页.部队装备)
        {
            if (游戏内菜单.装备阶段 == 部队装备操作阶段.选择槽位
                && 游戏内菜单状态.部队装备槽列表区域.Contains(点))
            {
                var 行 = (最近输入.鼠标逻辑Y - 264) / 24;
                if (行 is >= 0 and < 3) 命中 = 行;
            }
            else if (游戏内菜单.装备阶段 == 部队装备操作阶段.选择仓库物品
                && 游戏内菜单状态.部队仓库列表区域.Contains(点))
            {
                var 行 = (最近输入.鼠标逻辑Y - 262) / 21;
                if (行 is >= 0 and < 4) 命中 = 游戏内菜单.滚动位置 + 行;
            }
        }
        else if (游戏内菜单.当前页 == 游戏内菜单页.背包物品)
        {
            var 行 = (最近输入.鼠标逻辑Y - 146) / 29;
            if (游戏内菜单状态.背包列表区域.Contains(点) && 行 is >= 0 and < 8) 命中 = 游戏内菜单.滚动位置 + 行;
        }
        else if (游戏内菜单.当前页 == 游戏内菜单页.人物情报)
        {
            var 行 = (最近输入.鼠标逻辑Y - 游戏内菜单状态.人物情报列表区域.Y) / 游戏内菜单状态.人物情报行高;
            if (游戏内菜单状态.人物情报列表区域.Contains(new Microsoft.Xna.Framework.Point(最近输入.鼠标逻辑X, 最近输入.鼠标逻辑Y)) && 行 is >= 0 and < 游戏内菜单状态.人物情报可见行数) 命中 = 游戏内菜单.滚动位置 + 行;
        }
        else if (游戏内菜单.当前页 == 游戏内菜单页.宝物图鉴)
        {
            var 行 = (最近输入.鼠标逻辑Y - 游戏内菜单状态.宝物图鉴列表区域.Y) / 游戏内菜单状态.宝物图鉴行高;
            if (游戏内菜单状态.宝物图鉴列表区域.Contains(new Microsoft.Xna.Framework.Point(最近输入.鼠标逻辑X, 最近输入.鼠标逻辑Y)) && 行 is >= 0 and < 游戏内菜单状态.宝物图鉴可见行数) 命中 = 游戏内菜单.滚动位置 + 行;
        }
        else if (游戏内菜单.当前页 is 游戏内菜单页.战前大厅
                 or 游戏内菜单页.选择出战
                 or 游戏内菜单页.商店买入
                 or 游戏内菜单页.商店卖出)
        {
            var 行 = (最近输入.鼠标逻辑Y - 游戏内菜单状态.大厅列表区域.Y) / 30;
            if (游戏内菜单状态.大厅列表区域.Contains(
                    new Microsoft.Xna.Framework.Point(最近输入.鼠标逻辑X, 最近输入.鼠标逻辑Y))
                && 行 >= 0)
            {
                命中 = 游戏内菜单.滚动位置 + 行;
            }
        }

        if (命中 is not null && 命中 >= 0 && 命中 < 数量)
        {
            if (游戏内菜单.当前页 == 游戏内菜单页.系统设置)
            {
                游戏内菜单.选择位置 = 命中.Value;
                if (游戏内菜单.页面分区选择位置 == 0
                    || 游戏内菜单.选择位置 == 0)
                {
                    调整当前系统设置(最近输入.鼠标逻辑X < 374 ? -1 : 1);
                }
                else
                {
                    切换当前战场显示项();
                }
            }
            else if (游戏内菜单.选择位置 == 命中 && 游戏内菜单.当前页 is 游戏内菜单页.读取进度)
            {
                执行菜单确认();
            }
            else
            {
                游戏内菜单.选择位置 = 命中.Value;
                游戏内菜单.确认删除 = false;
            }
        }
    }

    private bool 处理左侧分区鼠标(Microsoft.Xna.Framework.Point 点)
    {
        var 命中 = 游戏内菜单状态.命中左侧分区(点.X, 点.Y);
        if (命中 is not int 分区 || 分区 >= 当前页面分区数())
        {
            return false;
        }

        游戏内菜单.页面分区选择位置 = 分区;
        游戏内菜单.提示 = null;

        if (游戏内菜单.当前页 == 游戏内菜单页.部队装备)
        {
            if (分区 == 2)
            {
                游戏内菜单.装备阶段 = 部队装备操作阶段.选择槽位;
                游戏内菜单.选择位置 = 游戏内菜单.装备槽选择位置;
                游戏内菜单.滚动位置 = 0;
                游戏内菜单.提示 = "请选择要更换的装备位置。";
            }
            else
            {
                游戏内菜单.装备阶段 = 部队装备操作阶段.浏览人物;
                游戏内菜单.选择位置 = 游戏内菜单.人物选择位置;
                游戏内菜单.滚动位置 = 0;
            }
        }
        else if (游戏内菜单.当前页 == 游戏内菜单页.系统设置)
        {
            游戏内菜单.选择位置 = 0;
        }
        else if (游戏内菜单.当前页 == 游戏内菜单页.战前大厅)
        {
            游戏内菜单.选择位置 = 分区 switch
            {
                1 => 0,
                2 => 2,
                _ => 游戏内菜单.选择位置,
            };
        }

        return true;
    }

    private int 当前页面分区数() => 游戏内菜单.当前页 switch
    {
        游戏内菜单页.部队装备 or 游戏内菜单页.人物情报 or 游戏内菜单页.战前大厅 => 3,
        游戏内菜单页.系统设置
            or 游戏内菜单页.背包物品
            or 游戏内菜单页.宝物图鉴
            or 游戏内菜单页.选择出战
            or 游戏内菜单页.商店买入
            or 游戏内菜单页.商店卖出
            or 游戏内菜单页.退出确认 => 2,
        _ => 1,
    };

    private void 处理存档页鼠标(int 数量)
    {
        var 点 = new Microsoft.Xna.Framework.Point(最近输入!.鼠标逻辑X, 最近输入.鼠标逻辑Y);
        if (游戏内菜单状态.快照切换按钮.Contains(点))
        {
            if (游戏内菜单.当前页 == 游戏内菜单页.快照树)
            {
                打开存档页面(游戏内菜单页.读取进度);
            }
            else
            {
                打开快照树页面();
            }
            return;
        }
        if (游戏内菜单.当前页 == 游戏内菜单页.快照树
            && 游戏内菜单状态.快照说明按钮.Contains(点))
        {
            保存当前快照说明();
            return;
        }
        if (游戏内菜单状态.存档返回按钮.Contains(点))
        {
            游戏内菜单.关闭();
            return;
        }
        if (游戏内菜单状态.存档主要按钮.Contains(点))
        {
            执行菜单确认();
            return;
        }
        if (游戏内菜单状态.存档删除按钮.Contains(点) && 数量 > 0)
        {
            if (游戏内菜单.当前页 == 游戏内菜单页.快照树) 删除当前快照分支();
            else 删除当前存档();
            return;
        }
        if (数量 == 0 || !游戏内菜单状态.存档列表区域.Contains(点))
        {
            return;
        }

        var 行 = (点.Y - 游戏内菜单状态.存档列表区域.Y) / 游戏内菜单状态.存档行高;
        if (行 < 0 || 行 >= 游戏内菜单状态.存档可见行数)
        {
            return;
        }
        var 命中 = 游戏内菜单.滚动位置 + 行;
        if (命中 < 0 || 命中 >= 数量)
        {
            return;
        }
        if (游戏内菜单.选择位置 == 命中
            && 游戏内菜单.当前页 is 游戏内菜单页.读取进度 or 游戏内菜单页.快照树)
        {
            执行菜单确认();
            return;
        }
        游戏内菜单.选择位置 = 命中;
        游戏内菜单.确认删除 = false;
        if (游戏内菜单.当前页 == 游戏内菜单页.快照树) 载入当前快照说明();
    }

    private void 执行菜单确认()
    {
        switch (游戏内菜单.当前页)
        {
            case 游戏内菜单页.保存进度:
                var 名称 = string.IsNullOrWhiteSpace(游戏内菜单.存档名称)
                    ? $"手动存档 {DateTime.Now:MM-dd HH:mm}"
                    : 游戏内菜单.存档名称.Trim();
                if (保存当前游戏("玩家手动保存", 名称))
                {
                    游戏内菜单.提示 = $"保存成功：{名称}";
                    游戏内菜单.存档名称 = "";
                    刷新存档目录();
                }
                else
                {
                    游戏内菜单.提示 = 存档提示;
                }
                break;
            case 游戏内菜单页.读取进度:
                if (游戏内菜单.存档.Count == 0) break;
                var 项 = 游戏内菜单.存档[Math.Clamp(游戏内菜单.选择位置, 0, 游戏内菜单.存档.Count - 1)];
                if (!项.可以读取)
                {
                    游戏内菜单.提示 = $"这个存档不能读取：{项.错误}";
                }
                else if (读取存档(项.文件路径))
                {
                    游戏内菜单.关闭();
                }
                else
                {
                    游戏内菜单.提示 = 存档提示;
                }
                break;
            case 游戏内菜单页.快照树:
                if (游戏内菜单.快照树.节点.Count == 0) break;
                var 节点 = 游戏内菜单.快照树.节点[Math.Clamp(游戏内菜单.选择位置, 0, 游戏内菜单.快照树.节点.Count - 1)];
                if (!节点.存档.可以读取)
                {
                    游戏内菜单.提示 = $"这个快照不能读取：{节点.存档.错误}";
                }
                else if (读取存档(节点.存档.文件路径))
                {
                    游戏内菜单.关闭();
                }
                else
                {
                    游戏内菜单.提示 = 存档提示;
                }
                break;
            case 游戏内菜单页.系统设置:
                if (游戏内菜单.页面分区选择位置 == 1
                    && 游戏内菜单.选择位置 > 0)
                {
                    切换当前战场显示项();
                }
                break;
            case 游戏内菜单页.部队装备:
                执行部队装备确认();
                break;
            case 游戏内菜单页.战前大厅:
                打开大厅子页面();
                break;
            case 游戏内菜单页.选择出战:
                切换当前出战人物();
                break;
            case 游戏内菜单页.商店买入:
            case 游戏内菜单页.商店卖出:
                执行大厅交易();
                break;
            case 游戏内菜单页.退出确认:
                返回标题画面();
                break;
        }
    }

    private void 打开大厅子页面()
    {
        switch (Math.Clamp(游戏内菜单.选择位置, 0, 3))
        {
            case 0:
                打开出战页面();
                break;
            case 1:
                游戏内菜单.打开(游戏内菜单页.部队装备);
                break;
            case 2:
                游戏内菜单.打开(游戏内菜单页.商店买入);
                break;
            case 3:
                游戏内菜单.打开(游戏内菜单页.商店卖出);
                break;
        }
    }

    private void 打开出战页面()
    {
        if (当前游戏 is null)
        {
            return;
        }

        var 快照 = 当前版本战前大厅规则.建立出战快照(当前游戏.当前状态);
        游戏内菜单.打开(游戏内菜单页.选择出战);
        游戏内菜单.出战选择人物号.AddRange(
            快照.人物.Where(项 => 项.已选择).Select(项 => 项.人物号));
        游戏内菜单.提示 = 快照.说明;
    }

    private void 切换当前出战人物()
    {
        if (当前游戏 is null)
        {
            return;
        }

        var 快照 = 当前版本战前大厅规则.建立出战快照(
            当前游戏.当前状态,
            游戏内菜单.出战选择人物号);
        if (快照.人物.Count == 0)
        {
            游戏内菜单.提示 = 快照.说明;
            return;
        }

        var 人物号 = 快照.人物[Math.Clamp(游戏内菜单.选择位置, 0, 快照.人物.Count - 1)].人物号;
        游戏内菜单.出战选择人物号.Clear();
        游戏内菜单.出战选择人物号.AddRange(当前版本战前大厅规则.切换人物(快照, 人物号));
        游戏内菜单.提示 = 当前版本战前大厅规则.建立出战快照(
            当前游戏.当前状态,
            游戏内菜单.出战选择人物号).说明;
    }

    private void 确认当前出战阵容()
    {
        if (当前游戏 is null || 剧本解释器 is null)
        {
            return;
        }

        var 快照 = 当前版本战前大厅规则.建立出战快照(
            当前游戏.当前状态,
            游戏内菜单.出战选择人物号);
        if (!快照.可以出战)
        {
            游戏内菜单.提示 = 快照.说明;
            return;
        }

        if (!保存自动快照(当前游戏.当前状态, "确认出战阵容"))
        {
            游戏内菜单.提示 = 存档提示;
            return;
        }
        游戏内菜单.关闭();
        剧本结果 = new 战前大厅剧本切换器(剧本解释器).确认出战(
            当前游戏.当前状态,
            游戏内菜单.出战选择人物号);
        当前游戏.替换(剧本结果.状态);
        自由R等待输入 = false;
        刷新剧情画面();
    }

    private void 执行大厅交易()
    {
        if (当前游戏 is null || 资源库 is null)
        {
            return;
        }
        var 项 = 取得大厅交易项();
        if (项.Length == 0)
        {
            游戏内菜单.提示 = "当前没有可以交易的物品。";
            return;
        }
        var 当前 = 项[Math.Clamp(游戏内菜单.选择位置, 0, 项.Length - 1)];
        var 数量 = Math.Clamp(游戏内菜单.交易数量, 1, 取得当前交易最大数量());
        装备事务结果 结果;
        if (游戏内菜单.当前页 == 游戏内菜单页.商店买入)
        {
            if (!保存自动快照(当前游戏.当前状态, $"购买物品{当前.物品号}")) return;
            结果 = 当前版本装备与商店规则.买入(
                当前游戏.当前状态,
                资源库.模组包.DATA,
                取得当前商店号(),
                当前.物品号,
                当前.是装备 ? 1 : 数量);
        }
        else if (当前.是装备 && 当前.装备实例ID is Guid 实例ID)
        {
            if (!保存自动快照(当前游戏.当前状态, $"出售装备{当前.物品号}")) return;
            结果 = 当前版本装备与商店规则.卖出装备(
                当前游戏.当前状态,
                资源库.模组包.DATA,
                实例ID);
        }
        else
        {
            if (!保存自动快照(当前游戏.当前状态, $"出售物品{当前.物品号}")) return;
            结果 = 当前版本装备与商店规则.卖出物品(
                当前游戏.当前状态,
                资源库.模组包.DATA,
                当前.物品号,
                数量);
        }
        if (结果.成功)
        {
            当前游戏.替换(结果.状态);
            游戏内菜单.选择位置 = Math.Clamp(游戏内菜单.选择位置, 0, Math.Max(0, 取得大厅交易项().Length - 1));
            游戏内菜单.交易数量 = 1;
        }
        游戏内菜单.提示 = 结果.说明;
    }

    private 大厅交易项[] 取得大厅交易项()
    {
        if (当前游戏 is null || 资源库 is null)
        {
            return [];
        }
        var 状态 = 当前游戏.当前状态;
        var 数据 = 资源库.模组包.DATA;
        if (游戏内菜单.当前页 == 游戏内菜单页.商店买入)
        {
            var 商店 = 数据.商店[取得当前商店号()];
            return 商店.可售装备物品号.Concat(商店.可售消耗物品号)
                .Where(编号 => 编号 != byte.MaxValue && 编号 < 数据.基础物品.Count)
                .Distinct()
                .Select(编号 =>
                {
                    var 物品 = 数据.基础物品[编号];
                    return new 大厅交易项(
                        当前版本装备与商店规则.取得装备槽位(物品) is not null,
                        编号,
                        null,
                        0,
                        当前版本装备与商店规则.计算买价(物品));
                })
                .ToArray();
        }

        var 装备 = 状态.背包和金钱.装备实例
            .Where(项 => 当前版本装备与商店规则.计算卖价(数据.基础物品[项.物品号], 项.等级) > 0)
            .Select(项 => new 大厅交易项(
                true,
                项.物品号,
                项.实例ID,
                1,
                当前版本装备与商店规则.计算卖价(数据.基础物品[项.物品号], 项.等级)));
        var 物品 = 状态.背包和金钱.物品
            .Where(项 => 项.数量 > 0 && 当前版本装备与商店规则.计算卖价(数据.基础物品[项.物品号]) > 0)
            .Select(项 => new 大厅交易项(
                false,
                项.物品号,
                null,
                项.数量,
                当前版本装备与商店规则.计算卖价(数据.基础物品[项.物品号])));
        return 装备.Concat(物品).ToArray();
    }

    private int 取得当前交易最大数量()
    {
        if (当前游戏 is null)
        {
            return 1;
        }
        var 项 = 取得大厅交易项();
        if (项.Length == 0)
        {
            return 1;
        }
        var 当前 = 项[Math.Clamp(游戏内菜单.选择位置, 0, 项.Length - 1)];
        if (游戏内菜单.当前页 == 游戏内菜单页.商店卖出)
        {
            return Math.Max(1, 当前.当前数量);
        }
        return 当前.是装备 || 当前.单价 <= 0
            ? 1
            : Math.Max(1, Math.Min(
                当前版本装备与商店规则.单种物品最大数量,
                当前游戏.当前状态.背包和金钱.金钱 / 当前.单价));
    }

    private int 取得当前商店号()
    {
        if (当前游戏 is null || 资源库 is null)
        {
            return 0;
        }
        return Math.Clamp(
            取得当前R编号(当前游戏.当前状态),
            0,
            Math.Min(126, 资源库.模组包.DATA.商店.Count - 1));
    }

    private static int 取得当前R编号(游戏状态 状态)
    {
        var 文件 = Path.GetFileNameWithoutExtension(状态.剧本解释器.剧本文件);
        if (!文件.StartsWith("R_", StringComparison.OrdinalIgnoreCase)
            || !int.TryParse(文件.AsSpan(2), out var 编号))
        {
            throw new InvalidOperationException($"当前不是R剧情，不能进入战前大厅：{文件}");
        }
        return 编号;
    }

    private static int[] 取得已加入人物号(游戏状态 状态) =>
        状态.队伍与人物.人物
            .Where(人物 => 人物.加入状态 == 人物加入状态.已加入)
            .Select(人物 => 人物.静态人物号)
            .ToArray();

    private void 执行部队装备确认()
    {
        if (当前游戏 is null || 资源库 is null)
        {
            return;
        }

        var 队伍 = 取得已加入人物号(当前游戏.当前状态);
        if (队伍.Length == 0)
        {
            游戏内菜单.提示 = "当前没有可以管理装备的队员。";
            return;
        }

        if (游戏内菜单.装备阶段 == 部队装备操作阶段.浏览人物)
        {
            游戏内菜单.装备阶段 = 部队装备操作阶段.选择槽位;
            游戏内菜单.选择位置 = 0;
            游戏内菜单.装备槽选择位置 = 0;
            游戏内菜单.提示 = "请选择武器、防具或辅助装备。";
            return;
        }

        if (游戏内菜单.装备阶段 == 部队装备操作阶段.选择槽位)
        {
            游戏内菜单.装备槽选择位置 = Math.Clamp(游戏内菜单.选择位置, 0, 2);
            游戏内菜单.装备阶段 = 部队装备操作阶段.选择仓库物品;
            游戏内菜单.选择位置 = 0;
            游戏内菜单.滚动位置 = 0;
            游戏内菜单.提示 = "选择仓库装备；第一项可以卸下当前装备。";
            return;
        }

        var 人物号 = 队伍[Math.Clamp(游戏内菜单.人物选择位置, 0, 队伍.Length - 1)];
        var 槽位 = (装备槽位)Math.Clamp(游戏内菜单.装备槽选择位置, 0, 2);
        if (!保存自动快照(当前游戏.当前状态, $"人物{人物号}更换{槽位}"))
        {
            游戏内菜单.提示 = 存档提示;
            return;
        }
        装备事务结果 结果;
        if (游戏内菜单.选择位置 == 0)
        {
            结果 = 当前版本装备与商店规则.卸下装备(
                当前游戏.当前状态,
                资源库.模组包.DATA,
                人物号,
                槽位);
        }
        else
        {
            var 仓库 = 取得可装备仓库项();
            var 位置 = 游戏内菜单.选择位置 - 1;
            if (位置 < 0 || 位置 >= 仓库.Length)
            {
                游戏内菜单.提示 = "选择的仓库装备已经不存在，请重新选择。";
                return;
            }

            结果 = 当前版本装备与商店规则.装备仓库物品(
                当前游戏.当前状态,
                资源库.模组包.DATA,
                人物号,
                仓库[位置].实例ID);
        }

        if (结果.成功)
        {
            当前游戏.替换(结果.状态);
            游戏内菜单.装备阶段 = 部队装备操作阶段.选择槽位;
            游戏内菜单.选择位置 = 游戏内菜单.装备槽选择位置;
        }
        游戏内菜单.提示 = 结果.说明;
    }

    private 装备实例状态[] 取得可装备仓库项()
    {
        if (当前游戏 is null || 资源库 is null)
        {
            return [];
        }

        var 状态 = 当前游戏.当前状态;
        var 队伍 = 取得已加入人物号(状态);
        if (队伍.Length == 0)
        {
            return [];
        }

        var 人物号 = 队伍[Math.Clamp(游戏内菜单.人物选择位置, 0, 队伍.Length - 1)];
        var 人物 = 状态.队伍与人物.人物[人物号];
        var 槽位 = (装备槽位)Math.Clamp(游戏内菜单.装备槽选择位置, 0, 2);
        return 状态.背包和金钱.装备实例
            .Where(项 => 项.物品号 >= 0
                && 项.物品号 < 资源库.模组包.DATA.基础物品.Count
                && 当前版本装备与商店规则.取得装备槽位(
                    资源库.模组包.DATA.基础物品[项.物品号]) == 槽位
                && 当前版本装备与商店规则.可以装备(
                    资源库.模组包.DATA,
                    人物.职业号,
                    项.物品号))
            .OrderBy(项 => 项.物品号)
            .ThenBy(项 => 项.等级)
            .ThenBy(项 => 项.经验)
            .ToArray();
    }

    private void 删除当前存档()
    {
        var 项 = 游戏内菜单.存档[Math.Clamp(游戏内菜单.选择位置, 0, 游戏内菜单.存档.Count - 1)];
        if (!游戏内菜单.确认删除)
        {
            游戏内菜单.确认删除 = true;
            游戏内菜单.提示 = $"准备删除：{项.文件名}";
            return;
        }

        try
        {
            新引擎存档目录.删除(取得存档目录(), 项.文件路径);
            游戏内菜单.提示 = "存档已经删除。";
            游戏内菜单.确认删除 = false;
            刷新存档目录();
        }
        catch (Exception 异常) when (异常 is IOException or UnauthorizedAccessException or InvalidDataException)
        {
            游戏内菜单.提示 = $"删除失败：{异常.Message}";
        }
    }

    private void 保存当前快照说明()
    {
        if (游戏内菜单.快照树.节点.Count == 0) return;
        var 节点 = 游戏内菜单.快照树.节点[Math.Clamp(游戏内菜单.选择位置, 0, 游戏内菜单.快照树.节点.Count - 1)];
        if (节点.存档ID is not Guid ID) return;
        快照树目录.更新名称和备注(
            取得存档目录(),
            ID,
            游戏内菜单.快照名称,
            游戏内菜单.快照备注,
            DateTimeOffset.UtcNow);
        游戏内菜单.提示 = "快照名称和备注已经保存。";
        刷新快照树();
    }

    private void 删除当前快照分支()
    {
        if (游戏内菜单.快照树.节点.Count == 0) return;
        var 节点 = 游戏内菜单.快照树.节点[Math.Clamp(游戏内菜单.选择位置, 0, 游戏内菜单.快照树.节点.Count - 1)];
        if (节点.存档ID is not Guid ID) return;
        if (节点.在当前路线)
        {
            游戏内菜单.提示 = "当前进度所在路线不能删除；先跳转到另一条路线。";
            游戏内菜单.确认删除 = false;
            return;
        }
        if (!游戏内菜单.确认删除)
        {
            游戏内菜单.确认删除 = true;
            游戏内菜单.提示 = $"再次删除将移除这个节点和{节点.子节点数}个直接子节点。";
            return;
        }

        var 数量 = 快照树目录.删除分支(取得存档目录(), ID).Count;
        游戏内菜单.确认删除 = false;
        游戏内菜单.提示 = $"已删除{数量}个快照，其他分支保持不变。";
        刷新快照树();
    }

    private void 调整音量(int 增量)
    {
        if (当前游戏 is null)
        {
            return;
        }

        var 状态 = 当前游戏.当前状态;
        var 音频状态 = 状态.音频;
        if (游戏内菜单.选择位置 == 0)
        {
            音频状态 = 音频状态 with { 音乐音量 = Math.Clamp(音频状态.音乐音量 + 增量 / 10f, 0, 1) };
            已同步音乐 = null;
        }
        else
        {
            音频状态 = 音频状态 with { 音效音量 = Math.Clamp(音频状态.音效音量 + 增量 / 10f, 0, 1) };
            已同步音效 = null;
        }
        当前游戏.替换(状态 with { 音频 = 音频状态 });
        同步音频和背景();
    }

    private void 调整当前系统设置(int 增量)
    {
        if (游戏内菜单.页面分区选择位置 == 0)
        {
            调整音量(增量);
            return;
        }

        var 设置 = 游戏内菜单.状态条设置;
        设置 = 游戏内菜单.选择位置 switch
        {
            0 => 设置 with { 每条高度 = 设置.每条高度 + 增量 },
            1 => 设置 with { 显示HP = 增量 > 0 },
            2 => 设置 with { 显示MP = 增量 > 0 },
            3 => 设置 with { 显示SP = 增量 > 0 },
            4 => 设置 with { 显示经验 = 增量 > 0 },
            _ => 设置,
        };
        应用战场状态条设置(设置);
    }

    private void 切换当前战场显示项()
    {
        var 设置 = 游戏内菜单.状态条设置;
        设置 = 游戏内菜单.选择位置 switch
        {
            1 => 设置 with { 显示HP = !设置.显示HP },
            2 => 设置 with { 显示MP = !设置.显示MP },
            3 => 设置 with { 显示SP = !设置.显示SP },
            4 => 设置 with { 显示经验 = !设置.显示经验 },
            _ => 设置,
        };
        应用战场状态条设置(设置);
    }

    private void 应用战场状态条设置(战场状态条设置 设置)
    {
        游戏内菜单.状态条设置 = 设置.标准化();
        游戏内菜单画面签名 = "";
        try
        {
            战场状态条设置存储.保存(游戏内菜单.状态条设置);
            游戏内菜单.提示 = "战场显示设置已经保存。";
        }
        catch (Exception 异常) when (异常 is IOException or UnauthorizedAccessException)
        {
            游戏内菜单.提示 = $"设置已在本次运行生效，但保存失败：{异常.Message}";
        }

        if (当前游戏?.当前状态.战场.进行中 == true)
        {
            刷新战场画面();
        }
    }

    private void 返回标题画面()
    {
        if (当前游戏 is not null)
        {
            最近完成状态 = 当前游戏.当前状态;
        }
        当前游戏 = null;
        剧本结果 = null;
        剧本解释器 = null;
        自由R派发器 = null;
        S战场派发器 = null;
        战场回合协调器 = null;
        战斗控制器 = null;
        音频?.停止音乐();
        音频?.停止音效();
        游戏内菜单.关闭();
        启动流程.返回主菜单();
        已显示背景编号 = int.MinValue;
        R人物纹理签名 = "";
        战场人物纹理签名 = "";
        单挑纹理签名 = "";
        战场移动表现任务ID = null;
        战场移动表现上次推进帧 = 0;
    }

    private bool 保存当前游戏(string 原因, string 玩家备注 = "")
    {
        if (当前游戏 is null || 资源库 is null)
        {
            return false;
        }
        if (State5扫描事务 is not null)
        {
            存档提示 = "state5瞬态离场表现尚未结清，不能保存。";
            Window.Title = $"新金庸群侠传2 - {存档提示}";
            return false;
        }

        try
        {
            var 可保存规则状态 = 取得可保存规则状态(当前游戏.当前状态);
            var 写出 = 新引擎存档写入器.保存(
                可保存规则状态,
                资源库.模组包,
                取得存档目录(),
                当前父存档ID,
                原因,
                玩家备注,
                DateTimeOffset.UtcNow,
                Guid.NewGuid());
            当前父存档ID = 写出.头.存档ID;
            最后保存路径 = 写出.文件路径;
            最近自动快照状态摘要 = 写出.头.运行状态SHA256;
            存档提示 = $"保存成功：{Path.GetFileName(写出.文件路径)}";
            Window.Title = $"新金庸群侠传2 - {存档提示}";
            return true;
        }
        catch (Exception 异常) when (
            异常 is IOException
            or UnauthorizedAccessException
            or InvalidDataException
            or 游戏状态核对异常)
        {
            存档提示 = $"保存失败：{异常.Message}";
            Window.Title = $"新金庸群侠传2 - {存档提示}";
            return false;
        }
    }

    private bool 保存自动快照(游戏状态 状态, string 行动说明)
    {
        if (State5扫描事务 is not null)
        {
            存档提示 = "state5瞬态离场表现尚未结清，不能建立自动快照。";
            Window.Title = $"新金庸群侠传2 - {存档提示}";
            return false;
        }
        if (资源库 is null
            || 配置.验收自动完整路线 && !配置.验收记录自动快照
            || 配置.战斗表现模式 == 战斗表现模式.快速)
        {
            return true;
        }

        try
        {
            状态 = 取得可保存规则状态(状态);
            var 摘要 = 游戏状态比较器.生成摘要(状态).状态SHA256;
            if (string.Equals(摘要, 最近自动快照状态摘要, StringComparison.Ordinal))
            {
                return true;
            }

            var 写出 = 新引擎存档写入器.保存(
                状态,
                资源库.模组包,
                取得存档目录(),
                当前父存档ID,
                $"{快照树协议.自动快照原因前缀}{行动说明}",
                "",
                DateTimeOffset.UtcNow,
                Guid.NewGuid());
            当前父存档ID = 写出.头.存档ID;
            最后保存路径 = 写出.文件路径;
            最近自动快照状态摘要 = 摘要;
            return true;
        }
        catch (Exception 异常) when (
            异常 is IOException
            or UnauthorizedAccessException
            or InvalidDataException
            or 游戏状态核对异常)
        {
            存档提示 = $"自动快照失败，本次行动没有执行：{异常.Message}";
            Window.Title = $"新金庸群侠传2 - {存档提示}";
            return false;
        }
    }

    private static State5扫描来源? 尝试取得State5扫描来源(游戏状态 旧规则真相)
    {
        var 收尾 = 旧规则真相.战场.动作收尾;
        return 旧规则真相.战场.进行中
            && 旧规则真相.战场.事件扫描中
            && 旧规则真相.战场.实例ID is Guid 来源战场实例ID
            && 收尾 is
            {
                入口: 战场动作收尾入口.特殊包装四零六五D九,
                阶段: 战场动作收尾阶段.首次S事件扫描,
            }
                ? new State5扫描来源(
                    来源战场实例ID,
                    收尾.生命周期ID)
                : null;
    }

    private (游戏状态 状态, State5扫描事务? 事务) 建立State5读档交接计划(
        游戏状态 候选状态,
        State5扫描来源? 来源)
    {
        if (来源 is null)
        {
            return (候选状态, null);
        }
        if (资源库 is null)
        {
            throw new InvalidDataException("没有MOD包，不能建立state5读档交接计划。");
        }
        if (下一State5宿主事务序号 < 0 || 下一State5宿主事务序号 == long.MaxValue)
        {
            throw new InvalidDataException("state5宿主事务序号已经耗尽。");
        }

        State5四零六五D九特殊后缀结果 后缀;
        try
        {
            后缀 = new S战场事件派发器(new 第一阶段EEX解释器(资源库.模组包))
                .执行State5四零六五D九特殊后缀(候选状态);
        }
        catch (Exception 异常) when (异常 is InvalidOperationException or ArgumentException)
        {
            throw new InvalidDataException($"state5候选零HP确认失败：{异常.Message}", 异常);
        }

        var 候选战场 = 候选状态.战场;
        var 后缀战场 = 后缀.状态.战场;
        if (!ReferenceEquals(候选战场.动作收尾, 后缀战场.动作收尾)
            || !ReferenceEquals(候选战场.离场表现屏障, 后缀战场.离场表现屏障)
            || !ReferenceEquals(候选战场.野球拳续执行状态, 后缀战场.野球拳续执行状态)
            || !ReferenceEquals(候选战场.战场回合阶段S, 后缀战场.战场回合阶段S)
            || 候选战场.总循环继续点 != 后缀战场.总循环继续点
            || !ReferenceEquals(候选战场.表现事件, 后缀战场.表现事件)
            || !ReferenceEquals(候选战场.雷具表现事件, 后缀战场.雷具表现事件)
            || !ReferenceEquals(候选状态.随机数, 后缀.状态.随机数))
        {
            throw new InvalidDataException(
                "state5零HP确认覆盖了候选动作尾、Barrier、D19、Phase、FIFO或随机状态。");
        }

        var 瞬态来源 = 后缀.瞬态事件切片
            .Select(项 => 项.来源记录号)
            .ToHashSet();
        if (候选战场.离场表现屏障?.事件切片.Any(
                项 => 瞬态来源.Contains(项.来源记录号)) == true)
        {
            throw new InvalidDataException(
                "state5新离场记录与候选持久Barrier切片来源冲突，拒绝猜测表现交换顺序。");
        }

        if (后缀.瞬态事件切片.Count == 0)
        {
            return (后缀.状态, null);
        }

        var 候选战场实例ID = 候选战场.实例ID
            ?? throw new InvalidDataException("state5瞬态离场批次缺少候选战场实例ID。");
        var BarrierRef = new State5BarrierRef(
            下一State5宿主事务序号,
            来源.来源战场实例ID,
            来源.来源动作生命周期ID,
            候选战场实例ID,
            1);
        var 冻结切片 = Array.AsReadOnly(后缀.瞬态事件切片.ToArray());
        var 冻结身份 = Array.AsReadOnly(冻结切片.Select(项 =>
            new State5离场事件完整身份(
                BarrierRef,
                项.来源记录号,
                项.本记录内事件序号)).ToArray());
        return (
            后缀.状态,
            new State5扫描事务(
                BarrierRef,
                冻结切片,
                冻结身份,
                后缀.顶层重派标志));
    }

    private bool 读取存档(string? 路径)
    {
        if (State5扫描事务 is not null)
        {
            存档提示 = "state5瞬态离场表现尚未结清，不能再次读档。";
            Window.Title = $"新金庸群侠传2 - {存档提示}";
            return false;
        }
        if (资源库 is null)
        {
            启动流程.显示主菜单提示("没有MOD包，不能读取存档。");
            return false;
        }
        if (string.IsNullOrWhiteSpace(路径))
        {
            存档提示 = "已取消读档。";
            return false;
        }

        var 完整路径 = Path.GetFullPath(路径);
        var 读取 = 新引擎存档读取器.尝试读取(完整路径, 资源库.模组包);
        if (!读取.成功)
        {
            启动流程.显示主菜单提示(
                $"读档失败：{读取.错误!.阶段}/{读取.错误.说明}");
            存档提示 = $"读档失败：{读取.错误.阶段}/{读取.错误.说明}";
            return false;
        }

        try
        {
            // 核对必须在旧宿主规则真相之外完成。核对失败时
            // 接管已有状态会在替换容器之前抛出，所以旧状态原样保留。
            var 旧State5来源 = 当前游戏 is null
                ? null
                : 尝试取得State5扫描来源(取得可保存规则状态(当前游戏.当前状态));
            var 计划 = 建立State5读档交接计划(读取.状态!, 旧State5来源);
            接管已有状态(计划.状态, 计划.事务);
        }
        catch (Exception 异常) when (异常 is InvalidDataException or 游戏状态核对异常)
        {
            启动流程.显示主菜单提示($"读档失败：状态核对/{异常.Message}");
            存档提示 = $"读档失败：状态核对/{异常.Message}";
            return false;
        }

        // 只在新规则状态和全套宿主服务已成功接管后提交读档元数据。
        当前父存档ID = 读取.头!.存档ID;
        当前战斗行动快照ID = null;
        最近自动快照状态摘要 = 读取.头.运行状态SHA256;
        读档来源路径 = 完整路径;
        存档提示 = $"读档成功：{Path.GetFileName(路径)}";
        启动流程.游戏已经载入();
        Window.Title = $"新金庸群侠传2 - {存档提示}";
        正式读档接管后必须结束当前输入帧 = true;
        return true;
    }

    internal 剧本推进结果 接管已有状态(
        游戏状态 状态,
        State5扫描事务? 候选State5事务 = null)
    {
        if (资源库 is null)
        {
            throw new InvalidOperationException("没有MOD包，不能接管存档状态。");
        }
        if (State5扫描事务 is not null)
        {
            throw new InvalidOperationException("state5瞬态事务尚未结清，不能再次接管状态。");
        }

        游戏状态核对器.核对(状态, 资源库.模组包);
        // 先建好所有可能抛错的规则服务，再一次性替换宿主引用。
        // 这样核对或服务构造失败都不会替换旧的可保存规则状态。
        var 新剧本解释器 = new 第一阶段EEX解释器(资源库.模组包);
        var 新自由R派发器 = new 自由R事件派发器(新剧本解释器);
        var 新S战场派发器 = new S战场事件派发器(新剧本解释器);
        var 新战场回合协调器 = new 第一阶段战场回合协调器(新剧本解释器);
        var 新战斗控制器 = 状态.战场.地图号 >= 0
            ? new 第一阶段战斗控制器(资源库.模组包, 状态.战场.地图号)
            : new 第一阶段战斗控制器(资源库.模组包);

        // 完整表现的批次规划也是接管事务的一部分。必须用全新状态机
        // 先验证持久FIFO/Barrier并生成显示投影，不得触碰旧宿主正在
        // 播放的批次。任何规划失败都发生在旧容器、旧最终状态和旧回调之外。
        var 候选战斗表现状态机 = new 战斗表现批次状态机();
        var 候选战斗表现队列 = Array.Empty<战斗表现事件状态>();
        var 候选雷具表现队列 = Array.Empty<雷具爆炸表现状态>();
        游戏状态? 候选战斗表现最终状态 = null;
        游戏状态? 候选雷具表现最终状态 = null;
        var 候选显示状态 = 状态;
        剧本推进结果 候选剧本结果;
        try
        {
            if (!使用快速战斗表现 && 状态.战场.雷具表现事件.Count > 0)
            {
                候选剧本结果 = new 剧本推进结果(
                    状态,
                    剧本推进结果类型.场景结束,
                    null,
                    []);
                候选雷具表现队列 = 状态.战场.雷具表现事件.ToArray();
                候选雷具表现最终状态 = 状态;
                候选显示状态 = 建立雷具表现起始状态(状态, 候选雷具表现队列);
            }
            else if (!使用快速战斗表现 && 状态.战场.表现事件.Count > 0)
            {
                候选剧本结果 = new 剧本推进结果(
                    状态,
                    剧本推进结果类型.场景结束,
                    null,
                    []);
                var 候选批次 = 候选战斗表现状态机.开始(状态);
                候选战斗表现队列 = 候选批次.事件.ToArray();
                候选战斗表现最终状态 = 状态;
                候选显示状态 = 建立战斗表现起始状态(状态, 候选战斗表现队列);
            }
            else if (使用快速战斗表现
                     && (状态.战场.雷具表现事件.Count > 0
                         || 状态.战场.表现事件.Count > 0)
                     || 正在等待自动离场表现(状态))
            {
                候选剧本结果 = new 剧本推进结果(
                    状态,
                    剧本推进结果类型.场景结束,
                    null,
                    []);
            }
            else
            {
                候选剧本结果 = 恢复剧本推进结果(新剧本解释器, 状态);
                if (!游戏状态比较器.比较(状态, 候选剧本结果.状态).完全一致)
                {
                    throw new InvalidDataException("读档接管恢复剧本结果时不得改写规则状态。");
                }
            }
        }
        catch (InvalidOperationException 异常)
        {
            throw new InvalidDataException($"读档表现批次无法恢复：{异常.Message}", 异常);
        }

        if (候选State5事务 is not null)
        {
            // state5瞬态批次必须先于候选双FIFO。这里仍预先验证候选普通
            // FIFO/持久Barrier的正式规划，但不把候选任务装入当前播放器。
            try
            {
                if (状态.战场.表现事件.Count > 0)
                {
                    var 普通规划输入 = 状态.战场.雷具表现事件.Count == 0
                        ? 状态
                        : 状态 with
                        {
                            战场 = 状态.战场 with { 雷具表现事件 = [] },
                        };
                    _ = new 战斗表现批次状态机().开始(普通规划输入);
                }
            }
            catch (InvalidOperationException 异常)
            {
                throw new InvalidDataException($"读档State5候选表现批次无法恢复：{异常.Message}", 异常);
            }
            候选战斗表现状态机 = new 战斗表现批次状态机();
            候选战斗表现队列 = [];
            候选雷具表现队列 = [];
            候选战斗表现最终状态 = null;
            候选雷具表现最终状态 = null;
            候选显示状态 = 状态;
        }

        // 候选服务、表现批次和显示投影已全部构造成功。从这里起在
        // 同一主线临界段中丢弃旧批次，再提交候选容器与任务。
        战斗表现批次状态机.取消();
        战斗表现批次状态机 = 候选战斗表现状态机;
        State5扫描事务 = 候选State5事务;
        State5瞬态表现正在播放 = false;
        if (候选State5事务 is not null)
        {
            下一State5宿主事务序号 = checked(候选State5事务.BarrierRef.宿主事务序号 + 1);
        }
        当前游戏 = new 游戏状态容器(候选显示状态);
        剧本解释器 = 新剧本解释器;
        自由R派发器 = 新自由R派发器;
        S战场派发器 = 新S战场派发器;
        战场回合协调器 = 新战场回合协调器;
        战斗控制器 = 新战斗控制器;
        剧本结果 = 候选剧本结果;
        战斗表现队列 = 候选战斗表现队列;
        战斗表现位置 = 0;
        战斗表现开始帧 = 已更新帧数;
        战斗表现刷新签名 = "";
        战斗表现最终状态 = 候选战斗表现最终状态;
        雷具表现队列 = 候选雷具表现队列;
        雷具表现位置 = 0;
        雷具表现开始帧 = 已更新帧数;
        雷具表现最终状态 = 候选雷具表现最终状态;
        雷具表现刷新签名 = "";
        战斗表现已播攻击音效 = false;
        战斗表现已播重击蓄力音效 = false;
        战斗表现已播命中音效 = false;
        战斗表现已播副目标音效.Clear();
        战斗表现已提交资料目标数 = 0;
        职业绝技已提交目标数 = 0;
        战斗表现阶段提示位置 = 0;
        战斗表现阶段提示动作格数 = 0;
        战斗表现阶段提示正在等待 = false;
        战斗表现阶段提示等待格数 = 0;
        雷具表现已播放音效 = false;
        雷具表现已提交资料目标数 = 0;
        战斗台词布局事件位置 = -1;
        战斗消息 = null;
        战场人物纹理签名 = "";
        清除战斗效果纹理();
        if (候选雷具表现队列.Length > 0)
        {
            提交当前雷具表现起点();
        }
        最近完成状态 = null;
        失败已经稳定返回主菜单 = false;
        自动R已经尝试.Clear();
        自动R已经报告首次控制.Clear();
        自动完整路线已完成 = false;
        自动完整路线停止原因 = null;
        自动路线进入战斗次数 = 状态.战场.地图号 >= 0 ? 1 : 0;
        自动路线完成战斗次数 = 状态.战场.地图号 >= 0
            && !状态.战场.进行中
            && 状态.战场.结果 != 战斗结果.未结束
                ? 1
                : 0;
        自动路线完成战斗演出次数 = 0;
        已计数完成战斗的进入序号 = 自动路线完成战斗次数;
        剧情推进目标已到达 = false;
        剧情推进目标说明 = null;
        自动R路线位置 = string.Equals(
            状态.剧本解释器.剧本文件,
            "R_00.EEX",
            StringComparison.OrdinalIgnoreCase)
            ? 0
            : 自动R路线.Length;
        自动分剧本主线位置.Clear();
        自动路线最近步骤.Clear();
        自动验收最近等待任务ID = null;
        自动验收等待计数 = 0;
        自动验收逻辑步数 = 0;
        自动验收上次状态签名 = null;
        自动验收相同状态次数 = 0;
        战场移动表现任务ID = null;
        战场移动表现上次推进帧 = 0;
        新游戏摘要 = 游戏状态比较器.生成摘要(状态);
        自由R等待输入 = 状态.R剧情场景.自由R取得控制权
            && !状态.R剧情场景.事件扫描中
            && !状态.剧本解释器.正在执行;
        已显示背景编号 = int.MinValue;
        已同步音乐 = null;
        已同步音效 = null;
        if (GraphicsDevice is not null && 状态.战场.地图号 >= 0)
        {
            替换纹理(ref 战场底图, 资源库.读取战场底图(状态.战场.地图号));
            刷新战场画面();
        }

        if (GraphicsDevice is not null)
        {
            同步音频和背景();
            刷新剧情画面();
        }
        return 剧本结果
            ?? throw new InvalidOperationException("接管存档后没有建立正式剧本结果。");
    }

    private 剧本推进结果 恢复剧本推进结果(游戏状态 状态)
    {
        if (剧本解释器 is null)
        {
            throw new InvalidOperationException("剧本解释器没有初始化。");
        }

        return 恢复剧本推进结果(剧本解释器, 状态);
    }

    private static 剧本推进结果 恢复剧本推进结果(
        第一阶段EEX解释器 解释器,
        游戏状态 状态)
    {
        ArgumentNullException.ThrowIfNull(解释器);

        if (!状态.错误与诊断.可以继续运行)
        {
            return new 剧本推进结果(状态, 剧本推进结果类型.错误, null, []);
        }

        if (状态.剧本解释器.等待类型 != 剧本等待类型.无)
        {
            return 解释器.推进(状态);
        }

        if (是战场总循环恢复边界(状态))
        {
            // 读档接管只重建宿主，不得在尚未返回首个宿主更新前推进规则。
            // 总循环继续点、阶段S和动作尾都由下一次正式Update交给协调器。
            return new 剧本推进结果(
                状态,
                剧本推进结果类型.场景结束,
                null,
                []);
        }

        if (状态.剧本解释器.正在执行)
        {
            // 已装入但尚未产生首个等待的EEX也是可保存接管边界。
            // 接管只恢复宿主，首次命令推进留给下一次正式Update。
            return new 剧本推进结果(
                状态,
                剧本推进结果类型.场景结束,
                null,
                []);
        }

        if (状态.全局剧情.下一剧本 is not null)
        {
            return new 剧本推进结果(
                状态,
                剧本推进结果类型.请求切换剧本,
                null,
                []);
        }

        return new 剧本推进结果(
            状态,
            剧本推进结果类型.场景结束,
            null,
            []);
    }

    private static bool 是战场总循环恢复边界(游戏状态 状态) =>
        状态.战场.进行中
        && (状态.战场.总循环继续点 is not null
            || 状态.战场.战场回合阶段S is not null
            || 状态.战场.动作收尾 is not null
            || 状态.战场.野球拳续执行状态?.续点 == 野球拳续执行点.单场交锋
            || 状态.战场.结果 != 战斗结果.未结束);

    private bool 推进战场移动表现(Guid 任务ID)
    {
        if (当前游戏 is null || 剧本结果 is null || 战斗常量 is null)
        {
            return true;
        }

        var 状态 = 剧本结果.状态;
        var 等待数据 = 状态.剧本解释器.等待数据
            ?? throw new InvalidDataException("战场移动等待缺少可恢复的等待数据。");
        if (等待数据.战场记录号 is not int 记录号 || 等待数据.路径.Count < 2)
        {
            return true;
        }

        if (战场移动表现任务ID != 任务ID)
        {
            战场移动表现任务ID = 任务ID;
            战场移动表现上次推进帧 = 已更新帧数;
            if (状态.战场.雷具表现事件.Count > 0)
            {
                当前游戏.替换(建立雷具表现起始状态(
                    状态,
                    状态.战场.雷具表现事件));
            }
            刷新战场人物纹理();
            刷新战场画面();
            return 等待数据.路径位置 >= 等待数据.路径.Count - 1;
        }
        if (战场移动表现上次推进帧 == 已更新帧数)
        {
            return false;
        }
        战场移动表现上次推进帧 = 已更新帧数;

        var 单位 = 状态.战场.单位.SingleOrDefault(项 => 项.记录号 == 记录号)
            ?? throw new InvalidDataException($"战场移动等待找不到记录号{记录号}。");
        var 兵种系 = 第一阶段普通物理规则.职业转兵种系(单位.职业号);
        var 使用较快表 = 兵种系 is >= 0 and < 40
            && 战斗常量.AI移动显示速度表.Count == 40
            && 战斗常量.AI移动显示速度表[兵种系] == 0;
        var 每次前进像素 = 战场移动表现规则.取得每次前进像素(
            使用较快表,
            配置.原版战场移动速度档);
        var 原路径位置 = 等待数据.路径位置;
        var 进度 = 战场移动表现规则.推进一格时间(
            等待数据.路径,
            等待数据.路径位置,
            等待数据.路径子格像素,
            每次前进像素);
        var 新等待数据 = 等待数据 with
        {
            路径位置 = 进度.路径位置,
            路径子格像素 = 进度.子格像素,
        };
        var 新状态 = 状态 with
        {
            剧本解释器 = 状态.剧本解释器 with { 等待数据 = 新等待数据 },
        };
        剧本结果 = 剧本结果 with { 状态 = 新状态 };
        当前游戏.替换(新状态.战场.雷具表现事件.Count > 0
            ? 建立雷具表现起始状态(新状态, 新状态.战场.雷具表现事件)
            : 新状态);
        刷新战场人物纹理();
        if (原路径位置 != 进度.路径位置 || 进度.已完成)
        {
            刷新战场画面();
        }
        return 进度.已完成;
    }

    private void 更新剧情()
    {
        if (当前游戏 is null || 剧本解释器 is null || 剧本结果 is null)
        {
            return;
        }

        if (剧本结果.类型 == 剧本推进结果类型.错误)
        {
            if (配置.验收自动完整路线 && 自动完整路线停止原因 is null)
            {
                自动完整路线停止原因 =
                    剧本结果.状态.错误与诊断.最近错误说明
                    ?? $"{剧本结果.状态.剧本解释器.剧本文件}执行失败。";
                Console.WriteLine($"[自动路线] 剧本错误：{自动完整路线停止原因}");
            }

            return;
        }

        if (剧本结果.类型 == 剧本推进结果类型.等待)
        {
            var 等待 = 剧本结果.等待!;
            if (是无画面自动验收 && 自动验收最近等待任务ID != 等待.任务ID)
            {
                自动验收最近等待任务ID = 等待.任务ID;
                自动验收等待计数 += 1;
                if (自动验收等待计数 % 25 == 0)
                {
                    Console.WriteLine(
                        $"[自动路线] 已处理{自动验收等待计数}个剧情等待；"
                        + $"当前={剧本结果.状态.剧本解释器.剧本文件}/"
                        + $"场景{剧本结果.状态.剧本解释器.场景号}/"
                        + $"段{剧本结果.状态.剧本解释器.段号}/"
                        + $"命令{剧本结果.状态.剧本解释器.当前命令全局序号}/"
                        + 等待.类型);
                }

                // 第一次观察到新的正式外部等待时先把等待原样交还宿主。
                // 自动验收只能在后续宿主更新中提交匹配输入，不能让产生等待
                // 或读档恢复等待的同一批次直接越过任务边界。
                return;
            }
            剧本输入? 输入 = null;
            switch (等待.类型)
            {
                case 剧本等待类型.延时:
                    输入 = new 剧本输入(
                        等待.任务ID,
                        经过兼容时间格: 游戏画面规格.取得剧情延时推进格(
                            配置.验收自动完整路线,
                            自由R正在点击 || 剧情快进已激活));
                    break;
                case 剧本等待类型.文字
                    when 最近输入!.新按键.Contains(游戏输入键.确认)
                         || 剧情快进确认脉冲
                         || 最近输入.新鼠标左键
                         || 配置.验收自动完整路线:
                    if (等待.用途 is "获得物品" or "战利品")
                    {
                        输入 = new 剧本输入(等待.任务ID, 已确认: true);
                        break;
                    }

                    var 文字页 = 剧情文字分页器.拆分(等待.文字 ?? "");
                    var 当前文字页 = 剧本结果.状态.剧本解释器.等待数据?.当前页 ?? 0;
                    输入 = 当前文字页 + 1 < 文字页.Count
                        ? new 剧本输入(等待.任务ID, 翻到下一页: true)
                        : new 剧本输入(等待.任务ID, 已确认: true);
                    break;
                case 剧本等待类型.选择:
                    更新选择位置(等待.选项.Count);
                    var 剧情鼠标命中 = 最近输入!.鼠标在画布内
                        && (最近输入.鼠标已移动 || 最近输入.新鼠标左键)
                        ? 剧情界面画面工厂.命中选择(
                            最近输入.鼠标逻辑X,
                            最近输入.鼠标逻辑Y,
                            等待.选项.Count)
                        : null;
                    if (剧情鼠标命中 is int 剧情鼠标选择位置
                        && 剧情当前选择 != 剧情鼠标选择位置)
                    {
                        剧情当前选择 = 剧情鼠标选择位置;
                        刷新剧情画面();
                    }
                    if (最近输入!.新按键.Contains(游戏输入键.确认)
                        || 最近输入.新鼠标左键 && 剧情鼠标命中 is not null
                        || 配置.验收自动完整路线)
                    {
                        var 选择位置 = 配置.验收自动完整路线
                            ? 选择自动剧情选项(等待)
                            : 剧情当前选择;
                        输入 = new 剧本输入(等待.任务ID, 选择位置: 选择位置);
                    }

                    break;
                case 剧本等待类型.姓名输入
                    when 最近输入!.新按键.Contains(游戏输入键.确认)
                         && !string.IsNullOrWhiteSpace(姓名输入)
                         || 配置.验收自动完整路线:
                    if (配置.验收自动完整路线 && string.IsNullOrWhiteSpace(姓名输入))
                    {
                        姓名输入 = "金权";
                    }

                    输入 = new 剧本输入(等待.任务ID, 输入文字: 姓名输入);
                    break;
                case 剧本等待类型.R人物移动:
                    if (雷具表现正在播放)
                    {
                        break;
                    }
                    if (使用快速战斗表现)
                    {
                        if (剧本结果.状态.战场.雷具表现事件.Count > 0
                            || 剧本结果.状态.战场.表现事件.Count > 0)
                        {
                            var 快跳 = 执行并登记本次无画面表现批次消费(
                                剧本结果.状态,
                                无画面快跳无新结果策略.保留现有结果并替换状态);
                            当前游戏!.替换(剧本结果.状态);
                            // 一次更新只消费一个表现批次；若刚确认Barrier，显式API
                            // 已推进动作尾，绝不再提交R人物移动完成输入。
                            break;
                        }
                        输入 = new 剧本输入(等待.任务ID, 外部任务已完成: true);
                    }
                    else if (剧本结果.状态.剧本解释器.等待数据 is not
                        {
                            战场记录号: not null,
                            路径.Count: > 1,
                        })
                    {
                        输入 = new 剧本输入(等待.任务ID, 外部任务已完成: true);
                    }
                    else if (推进战场移动表现(等待.任务ID))
                    {
                        if (剧本结果.状态.战场.雷具表现事件.Count > 0)
                        {
                            开始播放雷具表现(
                                剧本结果.状态,
                                剧本结果.状态.战场.雷具表现事件);
                        }
                        else
                        {
                            输入 = new 剧本输入(等待.任务ID, 外部任务已完成: true);
                        }
                    }
                    break;
                case 剧本等待类型.战场:
                    if (战斗表现正在播放)
                    {
                        break;
                    }

                    if (剧本结果.状态.战场.表现事件.Count > 0 && !使用快速战斗表现)
                    {
                        开始播放战斗表现(
                            剧本结果.状态,
                            剧本结果.状态.战场.表现事件);
                        var 显示状态 = 建立战斗表现起始状态(
                            剧本结果.状态,
                            战斗表现队列);
                        当前游戏.替换(显示状态);
                        刷新战场画面();
                        break;
                    }

                    if (使用快速战斗表现
                        && (剧本结果.状态.战场.雷具表现事件.Count > 0
                            || 剧本结果.状态.战场.表现事件.Count > 0))
                    {
                        var 快跳 = 执行并登记本次无画面表现批次消费(
                            剧本结果.状态,
                            无画面快跳无新结果策略.保留现有结果并替换状态);
                        记录快速战斗表现完成(快跳.可保存规则状态);
                        当前游戏.替换(剧本结果.状态);
                        break;
                    }
                    输入 = new 剧本输入(等待.任务ID, 外部任务已完成: true);
                    break;
                case 剧本等待类型.单挑:
                    if (剧本结果.状态.单挑.结果码 is null)
                    {
                        if (配置.验收剧情覆盖模式
                            && 剧本结果.状态.单挑.当前回合 >= 2)
                        {
                            var 覆盖单挑 = 剧本结果.状态 with
                            {
                                单挑 = 剧本结果.状态.单挑 with
                                {
                                    结果码 = 1,
                                    阶段 = "剧情覆盖验收：真实执行一回合后按我方胜利继续",
                                },
                            };
                            剧本结果 = 剧本结果 with { 状态 = 覆盖单挑 };
                            当前游戏.替换(覆盖单挑);
                            刷新剧情画面();
                            break;
                        }

                        更新选择位置(等待.选项.Count);
                        var 鼠标选择 = 最近输入!.新鼠标左键 && 最近输入.鼠标在画布内
                            ? 单挑界面画面工厂.命中选项(
                                最近输入.鼠标逻辑X,
                                最近输入.鼠标逻辑Y)
                            : null;
                        if (鼠标选择 is int 选择位置)
                        {
                            剧情当前选择 = 选择位置;
                        }

                        if (最近输入!.新按键.Contains(游戏输入键.确认)
                            || 鼠标选择 is not null
                            || 配置.验收自动完整路线)
                        {
                            var 选择 = 配置.验收自动完整路线
                                ? 选择自动单挑招式(剧本结果.状态)
                                : 剧情当前选择;
                            if (!保存自动快照(剧本结果.状态, $"单挑第{剧本结果.状态.单挑.当前回合}回合选择{选择}"))
                            {
                                break;
                            }
                            var 新状态 = 第一阶段单挑系统.提交选择(剧本结果.状态, 选择);
                            剧本结果 = 剧本结果 with { 状态 = 新状态 };
                            当前游戏.替换(新状态);
                            刷新剧情画面();
                        }
                    }
                    else if (最近输入!.新按键.Contains(游戏输入键.确认)
                             || 最近输入.新鼠标左键
                             || 配置.验收自动完整路线)
                    {
                        输入 = new 剧本输入(等待.任务ID, 外部任务已完成: true);
                    }

                    break;
            }

            if (输入 is not null)
            {
                var 是玩家剧情行动 = 等待.类型 is 剧本等待类型.选择
                    or 剧本等待类型.姓名输入;
                if (是玩家剧情行动
                    && !保存自动快照(
                        剧本结果.状态,
                        $"{剧本结果.状态.剧本解释器.剧本文件}·{等待.类型}"))
                {
                    return;
                }
                剧本结果 = 剧本结果.状态.R剧情场景.事件扫描中
                    ? 自由R派发器!.继续(剧本结果.状态, 输入)
                    : 剧本结果.状态.战场.战场回合阶段S is not null
                        ? 战场回合协调器!.推进(剧本结果.状态, 输入)
                    : 剧本结果.状态.战场.动作收尾 is not null
                        ? 战场回合协调器!.推进(剧本结果.状态, 输入)
                        : 剧本解释器.推进(剧本结果.状态, 输入);
                当前游戏.替换(剧本结果.状态);
                if (等待.类型 == 剧本等待类型.R人物移动)
                {
                    战场移动表现任务ID = null;
                    战场移动表现上次推进帧 = 0;
                }
                if (配置.验收剧情覆盖模式
                    && 剧本结果.状态.战场.结果 == 战斗结果.失败)
                {
                    Console.WriteLine(
                        $"[自动路线] 剧情等待完成后触发失败："
                        + $"{剧本结果.状态.剧本解释器.剧本文件}/"
                        + $"场景{剧本结果.状态.剧本解释器.场景号}/"
                        + $"段{剧本结果.状态.剧本解释器.段号}/"
                        + $"命令{剧本结果.状态.剧本解释器.当前命令全局序号}");
                }
                if (剧本结果.等待?.类型 != 剧本等待类型.选择)
                {
                    剧情当前选择 = 0;
                }

                刷新剧情画面();
            }
        }

        if (剧本结果.类型 == 剧本推进结果类型.请求切换剧本)
        {
            var 请求 = 剧本结果.状态.全局剧情.下一剧本
                ?? throw new InvalidOperationException("剧本请求切换，但没有保存目标剧本。");
            var 状态 = 剧本解释器.装入剧本(
                剧本结果.状态,
                请求,
                "执行真实0x11剧本跳转");
            剧本结果 = 剧本解释器.推进(状态);
            当前游戏.替换(剧本结果.状态);
            自由R等待输入 = false;
            if (配置.验收剧情覆盖模式
                && 请求.类别 == 剧本类别.R剧情
                && 配置.存档目录 is not null)
            {
                // 只给独立验收器留关卡边界检查点。正式游戏不会自动写这些文件。
                保存当前游戏($"剧情覆盖进入R_{请求.编号:D2}");
            }
            刷新剧情画面();
        }

        if (剧本结果.类型 == 剧本推进结果类型.场景结束)
        {
            var 状态 = 剧本结果.状态;
            if (状态.剧本解释器.等待类型 != 剧本等待类型.无)
            {
                剧本结果 = 恢复剧本推进结果(状态);
                当前游戏.替换(剧本结果.状态);
                刷新剧情画面();
            }
            else if (状态.剧本解释器.正在执行
                && 状态.剧本解释器.等待类型 == 剧本等待类型.无)
            {
                剧本结果 = 剧本解释器.推进(状态);
                当前游戏.替换(剧本结果.状态);
                刷新剧情画面();
            }
            else if (状态.剧本解释器.类别 == 剧本类别.R剧情
                && 状态.R剧情场景.自由R取得控制权)
            {
                更新自由R(状态);
            }
            else if (状态.剧本解释器.类别 == 剧本类别.R剧情
                && 状态.剧本解释器.场景号 < 剧本解释器.取得当前剧本(状态).场景.Count)
            {
                var 下一场景 = 状态.剧本解释器.场景号 + 1;
                状态 = 剧本解释器.开始场景(
                    状态,
                    下一场景,
                    触发来源: $"开场流程进入场景{下一场景}");
                剧本结果 = 剧本解释器.推进(状态);
                当前游戏.替换(剧本结果.状态);
                刷新剧情画面();
            }
            else if (状态.剧本解释器.类别 == 剧本类别.S战场
                     && 状态.战场.战场回合阶段S is not null
                     && 状态.剧本解释器.场景号 is 1 or 2)
            {
                建立当前战斗(状态);
            }
            else if (状态.剧本解释器.类别 == 剧本类别.S战场
                     && 状态.战场.进行中
                     && 状态.剧本解释器.场景号 == 1
                     && 状态.战场.原版回合阶段 == 0
                     && 状态.战场.回合 == 0
                     && 状态.战场.战场回合阶段S is null
                     && 状态.战场.动作收尾 is null
                     && !状态.战场.事件扫描中
                     && 状态.战场.事件扫描下一段 == 1
                     && 状态.战场.结果 == 战斗结果.未结束
                     && string.Equals(
                         状态.战场.阶段,
                         "战场展示完成",
                         StringComparison.Ordinal))
            {
                建立当前战斗(状态);
            }
            else if (状态.剧本解释器.类别 == 剧本类别.S战场
                     && 状态.战场.结果 == 战斗结果.失败
                     && !状态.战场.进行中)
            {
                返回失败后的主菜单();
                return;
            }
            else if (配置.验收自动完整路线
                     && 状态.剧本解释器.类别 == 剧本类别.S战场
                     && string.Equals(
                         状态.剧本解释器.剧本文件,
                         "S_21.EEX",
                         StringComparison.OrdinalIgnoreCase)
                     && 状态.战场.结果 == 战斗结果.胜利
                     && !状态.战场.进行中
                     && 状态.全局剧情.布尔变量.ElementAtOrDefault(0)
                     && 状态.全局剧情.布尔变量.ElementAtOrDefault(621))
            {
                // S21的正式战后剧本会显示“本次更新到此结束”，并把0和621
                // 两个结束标记置位。只有走到这里才算完整路线真的跑完。
                自动完整路线已完成 = true;
                记录自动路线步骤("S_21.EEX 正式结局已经执行完成");
            }
        }

        同步音频和背景();
    }

    private void 返回失败后的主菜单()
    {
        音频?.停止音乐();
        音频?.停止音效();
        最近完成状态 = 当前游戏?.当前状态;
        失败已经稳定返回主菜单 = true;
        if (配置.验收自动完整路线)
        {
            自动完整路线停止原因 = $"自动路线在{最近完成状态?.战场.S剧本文件}失败，不能算通过。";
        }
        当前游戏 = null;
        剧本解释器 = null;
        自由R派发器 = null;
        S战场派发器 = null;
        战场回合协调器 = null;
        剧本结果 = null;
        战斗控制器 = null;
        启动流程.返回主菜单();
        刷新菜单画面();
    }

    private bool 验收路线已经到达稳定结局()
    {
        if (配置.验收自动完整路线)
        {
            return 剧情推进目标已到达
                || 自动完整路线已完成
                || 自动完整路线停止原因 is not null;
        }

        if (失败已经稳定返回主菜单)
        {
            return true;
        }

        var 状态 = 当前游戏?.当前状态;
        return 状态 is not null
            && string.Equals(
                状态.剧本解释器.剧本文件,
                "R_01.EEX",
                StringComparison.OrdinalIgnoreCase)
            && 状态.战场.结果 == 战斗结果.胜利
            && !状态.战场.进行中
            && !状态.战场.事件扫描中;
    }

    private void 更新自由R(游戏状态 状态)
    {
        if (自由R派发器 is null || 当前游戏 is null)
        {
            throw new InvalidOperationException("自由R派发器没有初始化。");
        }

        if (自由R正在点击)
        {
            自由R正在点击 = false;
            自由R需要刷新 = true;
        }
        else if (自由R正在无点击刷新)
        {
            自由R正在无点击刷新 = false;
            自由R等待输入 = true;
        }
        else if (!自由R等待输入)
        {
            自由R需要刷新 = true;
        }

        if (自由R需要刷新)
        {
            自由R需要刷新 = false;
            自由R正在无点击刷新 = true;
            剧本结果 = 自由R派发器.开始刷新(状态);
            当前游戏.替换(剧本结果.状态);
            刷新剧情画面();
            return;
        }

        if (!自由R等待输入)
        {
            return;
        }

        if (配置.验收自动完整路线)
        {
            var 出战 = 当前版本战前大厅规则.建立出战快照(状态);
            if (出战.可以出战)
            {
                游戏内菜单.出战选择人物号.Clear();
                游戏内菜单.出战选择人物号.AddRange(
                    出战.人物.Where(项 => 项.已选择).Select(项 => 项.人物号));
                记录自动路线步骤($"{状态.剧本解释器.剧本文件} 确认出战");
                确认当前出战阵容();
                return;
            }
        }

        var 对象 = 可点击R对象(状态);
        更新选择位置(对象.Length);
        int? 人物号 = null;
        if (配置.验收自动完整路线)
        {
            if (是无画面自动验收
                && 自动R已经报告首次控制.Add(状态.剧本解释器.剧本文件))
            {
                Console.WriteLine(
                    $"[自动路线] {状态.剧本解释器.剧本文件}首次取得控制：{状态.R剧情场景.场所名}；"
                    + $"可点击对象={string.Join(',', 对象.Select(项 => 项.静态人物号))}");
            }
            var 分剧本首选 = 取自动分剧本主线目标(状态, 对象);
            if (分剧本首选 is not null)
            {
                人物号 = 分剧本首选;
            }
            else if (自动R路线位置 < 自动R路线.Length
                && 对象.Any(项 => 项.静态人物号 == 自动R路线[自动R路线位置]))
            {
                人物号 = 自动R路线[自动R路线位置];
                自动R路线位置 += 1;
            }
            else
            {
                var 状态签名 = 建立自动R进度签名(状态);
                // 自动覆盖要先调查本地人物和地点，最后才离开当前画面。
                // 原来按画面坐标直接取第一个对象，出口往往排在最前面，
                // 结果刚进地区就返回大地图，真正推进剧情的人物一直没有被点击。
                var 未试对象 = 对象.FirstOrDefault(
                    项 => !是R场景返回对象(项.静态人物号)
                          && !自动R已经尝试.Contains($"{状态签名}/{项.静态人物号}"));
                if (未试对象 is not null)
                {
                    人物号 = 未试对象.静态人物号;
                    自动R已经尝试.Add($"{状态签名}/{人物号.Value}");
                    if (是无画面自动验收 && 自动R已经尝试.Count % 250 == 0)
                    {
                        Console.WriteLine(
                            $"[自动路线] {状态.剧本解释器.剧本文件}已尝试{自动R已经尝试.Count}个状态与对象，当前位置：{状态.R剧情场景.场所名}");
                    }
                }
                else if (对象.FirstOrDefault(项 => 是R场景返回对象(项.静态人物号))
                         is { } 返回对象)
                {
                    // 室内和城镇是下一级地点。探索完本地对象后必须再次点出口，
                    // 回到上一级继续找尚未访问的地点，不能把“本地已看完”误判成剧情卡死。
                    人物号 = 返回对象.静态人物号;
                }
                else
                {
                    自动完整路线停止原因 =
                        $"{状态.剧本解释器.剧本文件}的可点击对象已经全部尝试，剧情仍没有进入下一阶段。";
                    return;
                }
            }
        }
        else if (最近输入!.新鼠标左键 && 最近输入.鼠标在画布内)
        {
            人物号 = 命中R对象(对象, 最近输入.鼠标逻辑X, 最近输入.鼠标逻辑Y)
                ?.静态人物号;
        }
        else if (最近输入!.新按键.Contains(游戏输入键.确认) && 对象.Length > 0)
        {
            人物号 = 对象[Math.Clamp(剧情当前选择, 0, 对象.Length - 1)].静态人物号;
        }

        if (人物号 is null)
        {
            return;
        }

        if (!保存自动快照(状态, $"在{状态.R剧情场景.场所名}点击{人物号.Value}"))
        {
            return;
        }
        自由R等待输入 = false;
        自由R正在点击 = true;
        if (配置.验收自动完整路线)
        {
            记录自动路线步骤(
                $"{状态.剧本解释器.剧本文件} {状态.R剧情场景.场所名} 点击{人物号.Value}");
        }
        剧本结果 = 自由R派发器.开始点击(状态, 人物号.Value);
        当前游戏.替换(剧本结果.状态);
        刷新剧情画面();
    }

    private int? 取自动分剧本主线目标(
        游戏状态 状态,
        IReadOnlyList<R场景对象状态> 对象)
    {
        var 文件 = 状态.剧本解释器.剧本文件;
        if (!自动分剧本主线路线.TryGetValue(文件, out var 路线))
        {
            return null;
        }

        var 位置 = 自动分剧本主线位置.GetValueOrDefault(文件);
        if (位置 >= 路线.Length || !对象.Any(项 => 项.静态人物号 == 路线[位置]))
        {
            return null;
        }

        if (是无画面自动验收)
        {
            Console.WriteLine(
                $"[自动路线] {文件}主线{位置 + 1}/{路线.Length}："
                + $"在{状态.R剧情场景.场所名}点击{路线[位置]}");
        }
        自动分剧本主线位置[文件] = 位置 + 1;
        return 路线[位置];
    }

    private static R场景对象状态[] 可点击R对象(游戏状态 状态) =>
        状态.R剧情场景.对象
            .Where(项 => 项.可见 && 项.可点击)
            .OrderBy(项 => R场景投影.地图格转画布(项.坐标).Y)
            .ThenBy(项 => R场景投影.地图格转画布(项.坐标).X)
            .ToArray();

    private static bool 是R场景返回对象(int 人物号) =>
        人物号 is 907 or 909 or 910 or 911 or 912 or 913 or 914 or 1005 or 1007;

    private static string 建立自动R进度签名(游戏状态 状态)
    {
        var 已置位布尔 = string.Join(',', 状态.全局剧情.布尔变量
            .Select((值, 位置) => (值, 位置))
            // 10至19只记录“现在身处哪个城镇或室内”，进出地点会反复开关；
            // 99是大地图返回标记。它们不是任务进度，放进签名会造成无限重复逛街。
            .Where(项 => 项.值 && (项.位置 is < 10 or > 19) && 项.位置 != 99)
            .Select(项 => 项.位置));
        var 人物 = string.Join(',', 状态.队伍与人物.人物
            .Where(项 => 项.加入状态 != 人物加入状态.未加入)
            .Select(项 => $"{项.静态人物号}:{(int)项.加入状态}"));
        var 对象 = string.Join(',', 状态.R剧情场景.对象
            .Where(项 => 项.可见 || 项.可点击)
            .OrderBy(项 => 项.静态人物号)
            .Select(项 => $"{项.静态人物号}:{项.可见}:{项.可点击}"));
        return string.Join(
            '|',
            状态.剧本解释器.剧本文件,
            状态.R剧情场景.当前地图号,
            已置位布尔,
            人物,
            对象);
    }

    private void 记录自动路线步骤(string 步骤)
    {
        const int 最多保留 = 120;
        自动路线最近步骤.Enqueue(步骤);
        // 每个可点击人物都写控制台，会让全量路线把大部分时间耗在数千次
        // 文件输出上。完整的最近120步仍写进验收报告；控制台只报关卡边界，
        // 既看得出进度，也不会拖慢正式状态机。
        if (是无画面自动验收
            && (步骤.Contains("进入战斗", StringComparison.Ordinal)
                || 步骤.Contains("确认出战", StringComparison.Ordinal)))
        {
            Console.WriteLine($"[自动路线] {步骤}");
        }

        while (自动路线最近步骤.Count > 最多保留)
        {
            自动路线最近步骤.Dequeue();
        }
    }

    private static R场景对象状态? 命中R对象(
        IReadOnlyList<R场景对象状态> 对象,
        int 画布X,
        int 画布Y) =>
        对象
            .Where(
                项 =>
                {
                    var 人物矩形 = R场景投影.R人物画布矩形(项.坐标);
                    return 人物矩形.Contains(画布X, 画布Y);
                })
            .LastOrDefault();

    private static int 选择自动单挑招式(游戏状态 状态)
    {
        // 固定验收路线只负责提供玩家输入，胜负仍完全由正式单挑规则计算。
        // 这六步是在固定种子下能通过田伯光单挑的合法选择。
        int[] 选择 = [0, 0, 0, 2, 0, 1];
        var 位置 = Math.Clamp(状态.单挑.当前回合 - 1, 0, 选择.Length - 1);
        return 选择[位置];
    }

    private static int 选择自动剧情选项(剧本等待请求 等待)
    {
        // R21开场的一灯考题有一条很长的可选支线。完整路线验收选择“先不
        // 考验”，原剧本会直接记录段誉暂缓学习一阳指；这仍是游戏允许的
        // 正式选择，也能避免把可选收集内容错误当成主线硬要求。
        var 暂缓一阳指 = 等待.选项
            .Select((文本, 位置) => (文本, 位置))
            .FirstOrDefault(项 => 项.文本.Contains("虽然我研究佛经为时不短", StringComparison.Ordinal));
        if (暂缓一阳指.文本 is not null)
        {
            return 暂缓一阳指.位置;
        }

        // 田伯光路线在少林探望谢逊时，第一项会把屠龙刀带去冰火岛，
        // 还要再跑一段海外支线；第二项会当场完成这项人物事件。
        var 劝说谢逊 = 等待.选项
            .Select((文本, 位置) => (文本, 位置))
            .FirstOrDefault(项 => 项.文本.Contains("劝说谢逊", StringComparison.Ordinal));
        return 劝说谢逊.文本 is not null ? 劝说谢逊.位置 : 0;
    }

    private void 建立当前战斗(游戏状态 状态)
    {
        if (资源库 is null || 战斗控制器 is null || 当前游戏 is null)
        {
            throw new InvalidOperationException("战斗资源没有初始化。");
        }

        if (是无画面自动验收)
        {
            Console.WriteLine($"[自动路线] {状态.剧本解释器.剧本文件}战前剧情完成，开始建立战场");
        }
        if (战场回合协调器 is null)
        {
            throw new InvalidOperationException("战场回合协调器没有初始化。");
        }

        var 回合结果 = 战场回合协调器.推进(状态);
        if (回合结果.类型 == 剧本推进结果类型.错误)
        {
            throw new InvalidOperationException(
                回合结果.状态.错误与诊断.最近错误说明
                ?? "首回合回合阶段S推进失败。");
        }

        var 战斗状态 = 回合结果.状态;
        剧本结果 = 回合结果;
        if (回合结果.类型 == 剧本推进结果类型.等待)
        {
            当前游戏.替换(战斗状态);
            if (!是无画面自动验收)
            {
                替换纹理(ref 战场底图, 资源库.读取战场底图(战斗状态.战场.地图号));
            }
            刷新剧情画面();
            return;
        }
        if (配置.验收剧情覆盖模式)
        {
            // 剧情覆盖验收只想确认每关能建立、能真实执行一轮动作，
            // 再继续跑后续剧情。它不是攻略AI；像S13这种有必须存活友军的关卡，
            // 随便行动会在第一轮就触发正常失败。因此仅在独立验收模式中
            // 临时保护我方和友军，同时保存原HP，交给战后剧情前立即还原。
            var 临时 = 战斗状态.战场.临时全局值.ToList();
            var 单位 = 战斗状态.战场.单位.Select(项 =>
            {
                if (!战场阵营关系.属于我方(项.阵营) || !项.参与战场)
                {
                    return 项;
                }

                临时.RemoveAll(值 => 值.名称 == $"剧情覆盖原HP:{项.记录号}");
                临时.Add(new 命名整数状态($"剧情覆盖原HP:{项.记录号}", 项.HP));
                return 项 with { HP = ushort.MaxValue, 在场 = true };
            }).ToArray();
            战斗状态 = 战斗状态 with
            {
                战场 = 战斗状态.战场 with
                {
                    单位 = 单位,
                    临时全局值 = 临时,
                },
            };
        }
        if (配置.验收自动完整路线)
        {
            自动路线进入战斗次数 += 1;
            记录自动路线步骤(
                $"{战斗状态.战场.S剧本文件} 进入战斗{自动路线进入战斗次数}，地图{战斗状态.战场.地图号}");
        }
        当前游戏.替换(战斗状态);
        if (!是无画面自动验收)
        {
            替换纹理(ref 战场底图, 资源库.读取战场底图(战斗状态.战场.地图号));
        }
        刷新战场画面();
    }

    private IReadOnlyList<byte> 同步剧情覆盖验收占用表(
        游戏状态 原状态,
        IReadOnlyList<战场单位状态> 新单位)
    {
        if (资源库 is null)
        {
            throw new InvalidOperationException("剧情覆盖验收时战斗资源没有初始化。");
        }

        var (地图宽, 地图高) = 资源库.模组包.取得战场地图尺寸(原状态.战场.地图号);
        var 占用表 = 原状态.战场.原版地图占用表;
        var 原单位表 = 原状态.战场.单位.ToDictionary(项 => 项.记录号);

        // 批量覆盖时先清完所有要移动的旧格，再按单位数组顺序
        // 写新格。这是验收工具的明确操作顺序，避免后移动者清旧格时
        // 把前移动者刚写入的同格记录删掉。
        foreach (var 新值 in 新单位)
        {
            if (!原单位表.TryGetValue(新值.记录号, out var 原值))
            {
                continue;
            }

            // 这个函数只为自动剧情覆盖验收服务。它会直接改人物状态，
            // 所以必须同步原版独立占用表，不能让验收工具造出假差异。
            // 占用表不根据HP或“在场”立即清格。原版是先让HP归零状态
            // 进入S事件扫描，再由正式离场收尾清格。验收器若提前清除，
            // 会改变事件触发顺序。活动类型1仍会写占用表。
            var 坐标改变 = 原值.坐标 != 新值.坐标;
            if (坐标改变 && 原值.原版活动类型 != 3)
            {
                占用表 = 原版战场占用表规则.无条件清除(
                    占用表,
                    地图宽,
                    地图高,
                    原值.坐标);
            }
        }

        foreach (var 新值 in 新单位)
        {
            if (!原单位表.TryGetValue(新值.记录号, out var 原值))
            {
                continue;
            }

            var 坐标改变 = 原值.坐标 != 新值.坐标;
            var 旧格为空 = 原版战场占用表规则.读取(
                占用表,
                地图宽,
                地图高,
                新值.坐标) == 原版战场占用表规则.空记录;
            var 需要补回被验收器复活的记录 = 新值.原版活动类型 != 3
                && 新值.在场
                && 新值.HP > 0
                && (!原值.在场 || 原值.HP <= 0)
                && 旧格为空;
            if (坐标改变
                || 原值.原版活动类型 != 新值.原版活动类型
                || 需要补回被验收器复活的记录)
            {
                占用表 = 原版战场占用表规则.写入(
                    占用表,
                    地图宽,
                    地图高,
                    新值.坐标,
                    新值.记录号,
                    新值.原版活动类型);
            }
        }

        return 占用表;
    }

    private void 更新战斗()
    {
        if (当前游戏 is null || 战斗控制器 is null)
        {
            return;
        }

        var 状态 = 当前游戏.当前状态;
        if (State5扫描事务 is { } State5事务)
        {
            if (State5事务.BarrierRef.候选战场实例ID != 状态.战场.实例ID
                || State5事务.顶层重派标志 != 0x08)
            {
                throw new InvalidOperationException("state5瞬态事务与候选战场或顶层重派标志不一致。");
            }
            if (State5瞬态表现正在播放)
            {
                return;
            }
            if (!使用快速战斗表现)
            {
                开始播放State5瞬态表现(状态, State5事务);
                当前游戏.替换(建立战斗表现起始状态(状态, 战斗表现队列));
                刷新战场画面();
                return;
            }

            确认State5瞬态表现(
                State5事务.BarrierRef,
                离场表现屏障确认方式.明确快跳,
                State5事务.完整身份表);
            本次无画面宿主消费表现批次 = true;
            if (剧本结果 is not null)
            {
                剧本结果 = 剧本结果 with { 状态 = 状态 };
            }
            当前游戏.替换(状态);
            记录快速战斗表现完成(状态);
            刷新剧情画面();
            return;
        }
        if (状态.战场.动作收尾 is null
            && (状态.战场.战场回合阶段S is not null
                || 状态.战场.总循环继续点 is not null))
        {
            if (尝试推进无表现总循环(
                    状态,
                    当前 => (战场回合协调器
                        ?? throw new InvalidOperationException("战场回合协调器没有初始化。"))
                        .推进(当前),
                    out var 总循环结果))
            {
                剧本结果 = 总循环结果!;
                当前游戏.替换(剧本结果.状态);
                刷新剧情画面();
                return;
            }
        }
        if (状态.战场.原版回合阶段 == 0
            && string.Equals(
                状态.战场.阶段,
                "等待回合阶段S",
                StringComparison.Ordinal)
            && 状态.战场.战场回合阶段S is null)
        {
            throw new InvalidOperationException(
                "战场停在等待回合阶段S但缺少阶段S状态；拒绝绕过协调器进入普通战斗更新。");
        }
        if (状态.战场.雷具表现事件.Count > 0
            && 状态.剧本解释器.等待类型 != 剧本等待类型.R人物移动
            && !雷具表现正在播放)
        {
            if (!使用快速战斗表现)
            {
                开始播放雷具表现(状态, 状态.战场.雷具表现事件);
                return;
            }

            var 快跳 = 执行并登记本次无画面表现批次消费(
                状态,
                无画面快跳无新结果策略.新建场景结束);
            状态 = 快跳.可保存规则状态;
            当前游戏.替换(剧本结果!.状态);
            刷新剧情画面();
            return;
        }
        if (!战场阵营关系.属于我方(状态.战场.当前阵营))
        {
            当前战斗行动快照ID = null;
        }
        if (状态.战场.表现事件.Count > 0)
        {
            if (!使用快速战斗表现)
            {
                开始播放战斗表现(
                    状态,
                    状态.战场.表现事件);
                当前游戏.替换(建立战斗表现起始状态(状态, 战斗表现队列));
                刷新战场画面();
                return;
            }

            var 快跳 = 执行并登记本次无画面表现批次消费(
                状态,
                无画面快跳无新结果策略.新建场景结束);
            状态 = 快跳.可保存规则状态;
            当前游戏.替换(状态);
            刷新剧情画面();
            return;
        }

        if (正在等待自动离场表现(状态))
        {
            // Barrier/FIFO不完整时必须停住；只有播放完成或明确快跳回调
            // 才能携带已保存切片进入显式确认。
            return;
        }

        if (状态.战场.动作收尾 is not null
            && !状态.战场.事件扫描中
            && !状态.剧本解释器.正在执行
            && 状态.剧本解释器.等待类型 == 剧本等待类型.无)
        {
            // 表现接口提交任一批次后必须结束当次宿主原子步。下一次更新确认
            // 双FIFO和Barrier都已清后，才由上层唯一协调器续动作尾。
            剧本结果 = 战场回合协调器!.推进(状态);
            当前游戏.替换(剧本结果.状态);
            刷新剧情画面();
            return;
        }

        if (状态.战场.动作收尾 is not null
            && 游戏画面规格.应该启动战后剧情(
                状态.战场.进行中,
                状态.战场.结果 != 战斗结果.未结束,
                状态.战场.事件扫描中,
                状态.剧本解释器.正在执行))
        {
            剧本结果 = 战场回合协调器!.推进(状态);
            当前游戏.替换(剧本结果.状态);
            刷新剧情画面();
            return;
        }

        if (状态.战场.动作收尾 is null
            && 状态.战场.离场表现屏障 is null
            && 状态.战场.雷具表现事件.Count == 0
            && 状态.战场.表现事件.Count == 0
            && 状态.战场.野球拳续执行状态?.续点 == 野球拳续执行点.单场交锋)
        {
            // 读档接管只恢复宿主；裸单场由下一次正式Update交给协调器，
            // 本帧恰消费一次后必须返回，不能连吃下一场或新FIFO。
            剧本结果 = 战场回合协调器!.推进(状态);
            当前游戏.替换(剧本结果.状态);
            刷新剧情画面();
            return;
        }

        if (状态.战场.结果 != 战斗结果.未结束)
        {
            return;
        }

        if (配置.验收剧情覆盖模式 && 状态.战场.回合 >= 2)
        {
            var 是神龙教总坛 = string.Equals(
                状态.战场.S剧本文件,
                "S_09.EEX",
                StringComparison.OrdinalIgnoreCase);
            var 已完成蓝凤凰对话 = 状态.全局剧情.布尔变量.Length > 34
                && 状态.全局剧情.布尔变量[34];
            if (是神龙教总坛 && !已完成蓝凤凰对话)
            {
                // S09不是全灭敌军就能直接过关。原剧本先要求人物10蓝凤凰
                // 与人物184假洪教主相邻，完整执行对话和第二阶段换场。
                // 覆盖验收只负责把两人放到正式触发位置，胜负仍由原S剧本判断。
                var 假洪教主 = 状态.战场.单位.FirstOrDefault(项 =>
                    项.参与战场 && 项.静态人物号 == 184);
                var 蓝凤凰 = 状态.战场.单位.FirstOrDefault(项 =>
                    项.参与战场 && 项.静态人物号 == 10);
                if (假洪教主 is not null && 蓝凤凰 is not null)
                {
                    var 相邻坐标 = 假洪教主.坐标.X > 0
                        ? new 坐标(假洪教主.坐标.X - 1, 假洪教主.坐标.Y)
                        : new 坐标(假洪教主.坐标.X + 1, 假洪教主.坐标.Y);
                    var 对话触发单位 = 状态.战场.单位.Select(项 =>
                        项.记录号 == 蓝凤凰.记录号
                            ? 项 with { 坐标 = 相邻坐标, 在场 = true }
                            : 项).ToArray();
                    var 对话触发状态 = 状态 with
                    {
                        战场 = 状态.战场 with
                        {
                            阶段 = "剧情覆盖验收：满足蓝凤凰与假洪教主的正式对话条件",
                            单位 = 对话触发单位,
                            原版地图占用表 = 同步剧情覆盖验收占用表(状态, 对话触发单位),
                        },
                    };
                    当前游戏.替换(对话触发状态);
                    剧本结果 = 战场回合协调器!.推进(对话触发状态);
                    当前游戏.替换(剧本结果.状态);
                    刷新剧情画面();
                    return;
                }
            }

            var 是明教分舵 = string.Equals(
                状态.战场.S剧本文件,
                "S_10.EEX",
                StringComparison.OrdinalIgnoreCase);
            if (是明教分舵)
            {
                var 明教分舵变量 = 状态.全局剧情.布尔变量;
                游戏状态? 分段触发状态 = null;
                if (!明教分舵变量[31])
                {
                    // 第一阶段的正式条件是杨逍存活到第8回合敌军行动时。
                    // 不能在第2回合直接把所有“非我方”单位一起清掉。
                    var 分段触发单位 = 状态.战场.单位.Select(项 =>
                        项.静态人物号 == 58
                            ? 项 with { HP = Math.Max(1, 项.HP), 在场 = true }
                            : 项).ToArray();
                    分段触发状态 = 状态 with
                    {
                        战场 = 状态.战场 with
                        {
                            回合 = 8,
                            当前阵营 = 战场阵营.敌军,
                            阶段 = "剧情覆盖验收：满足杨逍存活到第8回合的正式条件",
                            单位 = 分段触发单位,
                            原版地图占用表 = 同步剧情覆盖验收占用表(状态, 分段触发单位),
                        },
                    };
                }
                else if (!明教分舵变量[32])
                {
                    // 第二阶段只击败明教护法326，由原剧本负责叫出成昆和伏兵。
                    var 分段触发单位 = 状态.战场.单位.Select(项 =>
                        项.静态人物号 == 326
                            ? 项 with { HP = 0, 在场 = false, 可以行动 = false }
                            : 项).ToArray();
                    分段触发状态 = 状态 with
                    {
                        战场 = 状态.战场 with
                        {
                            阶段 = "剧情覆盖验收：击败明教护法并进入成昆阶段",
                            单位 = 分段触发单位,
                            原版地图占用表 = 同步剧情覆盖验收占用表(状态, 分段触发单位),
                        },
                    };
                }
                else if (!明教分舵变量[33])
                {
                    // 第三阶段必须让主角与成昆相邻，完整执行正式自动单挑。
                    var 成昆 = 状态.战场.单位.FirstOrDefault(项 =>
                        项.参与战场 && 项.静态人物号 == 139);
                    var 主角 = 状态.战场.单位.FirstOrDefault(项 =>
                        项.参与战场 && 项.静态人物号 == 0);
                    if (成昆 is not null && 主角 is not null)
                    {
                        var 相邻坐标 = 成昆.坐标.X > 0
                            ? new 坐标(成昆.坐标.X - 1, 成昆.坐标.Y)
                            : new 坐标(成昆.坐标.X + 1, 成昆.坐标.Y);
                        var 分段触发单位 = 状态.战场.单位.Select(项 =>
                            项.记录号 == 主角.记录号
                                ? 项 with { 坐标 = 相邻坐标, 在场 = true }
                                : 项).ToArray();
                        分段触发状态 = 状态 with
                        {
                            战场 = 状态.战场 with
                            {
                                阶段 = "剧情覆盖验收：满足主角与成昆的正式单挑条件",
                                单位 = 分段触发单位,
                                原版地图占用表 = 同步剧情覆盖验收占用表(状态, 分段触发单位),
                            },
                        };
                    }
                }
                else if (!明教分舵变量[34])
                {
                    // 单挑后再击败成昆，由原剧本执行他的撤退和阶段收尾。
                    var 分段触发单位 = 状态.战场.单位.Select(项 =>
                        项.静态人物号 == 139
                            ? 项 with { HP = 0, 在场 = false, 可以行动 = false }
                            : 项).ToArray();
                    分段触发状态 = 状态 with
                    {
                        战场 = 状态.战场 with
                        {
                            阶段 = "剧情覆盖验收：单挑后击败成昆",
                            单位 = 分段触发单位,
                            原版地图占用表 = 同步剧情覆盖验收占用表(状态, 分段触发单位),
                        },
                    };
                }

                if (分段触发状态 is not null)
                {
                    当前游戏.替换(分段触发状态);
                    剧本结果 = 战场回合协调器!.推进(分段触发状态);
                    当前游戏.替换(剧本结果.状态);
                    刷新剧情画面();
                    return;
                }
            }

            var 是蜘蛛王关 = string.Equals(
                状态.战场.S剧本文件,
                "S_21.EEX",
                StringComparison.OrdinalIgnoreCase);
            var 还原后单位 = 状态.战场.单位.Select(项 =>
            {
                if (!战场阵营关系.属于我方(项.阵营))
                {
                    if (是明教分舵 && 项.静态人物号 == 58)
                    {
                        // 杨逍在第一阶段属于脚本控制单位，后来会正常离场。
                        // 最终清场只能保留他的HP，不能把“正常离场”改成“死亡”。
                        return 项;
                    }

                    if (是蜘蛛王关 && 项.静态人物号 == 525)
                    {
                        // 最终战不能杀蜘蛛王。保留它并放回捕获位置，其他敌军
                        // 清场后由S21自己的“围住蜘蛛王”事件判定胜利。
                        return 项 with
                        {
                            HP = Math.Max(1, 项.HP),
                            在场 = true,
                            可以行动 = false,
                            坐标 = new 坐标(20, 20),
                        };
                    }

                    return 项 with { 在场 = false, HP = 0, 可以行动 = false };
                }

                var 原HP = 状态.战场.临时全局值
                    .LastOrDefault(值 => 值.名称 == $"剧情覆盖原HP:{项.记录号}")?.值;
                var 还原 = 原HP is null ? 项 : 项 with { HP = 原HP.Value, 在场 = 原HP.Value > 0 };
                if (!是蜘蛛王关)
                {
                    return 还原;
                }

                return 还原.静态人物号 switch
                {
                    0 => 还原 with { 坐标 = new 坐标(20, 21) },
                    10 => 还原 with { 坐标 = new 坐标(20, 19) },
                    _ => 还原,
                };
            }).ToArray();
            var 剧情变量 = 状态.全局剧情.布尔变量.ToArray();
            if (是蜘蛛王关)
            {
                // 31表示蓝凤凰已经与蜘蛛王完成原剧本中的自动单挑，接下来
                // 满足围捕条件时由第21段执行正式捕获演出。
                剧情变量[31] = true;
            }
            var 覆盖状态 = 状态 with
            {
                全局剧情 = 状态.全局剧情 with { 布尔变量 = 剧情变量 },
                战场 = 状态.战场 with
                {
                    结果 = 是蜘蛛王关 ? 战斗结果.未结束 : 战斗结果.胜利,
                    阶段 = 是蜘蛛王关
                        ? "剧情覆盖验收：真实运行一回合后满足蜘蛛王正式围捕条件"
                        : "剧情覆盖验收：真实运行一回合后交给原胜利事件",
                    单位 = 还原后单位,
                    原版地图占用表 = 同步剧情覆盖验收占用表(状态, 还原后单位),
                },
            };
            当前游戏.替换(覆盖状态);
            剧本结果 = 战场回合协调器!.推进(覆盖状态);
            当前游戏.替换(剧本结果.状态);
            刷新剧情画面();
            return;
        }

        var 新状态 = 状态;
        if (状态.战场.当前阵营 == 战场阵营.敌军
            && (配置.验收自动完整路线 || 已更新帧数 % 6 == 0))
        {
            剧本结果 = 战场回合协调器!.推进(新状态);
            新状态 = 剧本结果.状态;
        }
        else if (配置.验收自动完整路线)
        {
            if (配置.验收剧情覆盖模式)
            {
                // 剧情覆盖的目的，是让每一关至少真实执行一轮正式战斗规则，
                // 再检查战后剧情。验收器不知道每关的特殊区域条件；如果让
                // 通用自动选招器随便移动，S19这类守卫区域关会被正确判负，
                // 反而无法覆盖后续剧情。因此这里通过正式玩家动作入口提交
                // “原地待命”，既走完真实行动和回合，又不擅自改变站位。
                var 行动者 = 新状态.战场.单位.FirstOrDefault(项 =>
                    项.参与战场
                    && 项.阵营 == 战场阵营.我军
                    && 项.可以行动);
                if (行动者 is not null)
                {
                    新状态 = 战斗控制器.执行玩家动作(
                        新状态,
                        new 玩家战斗动作(
                            行动者.记录号,
                            行动者.坐标,
                            玩家战斗动作类型.待命));
                }
            }
            else
            {
                var 使用指定动作 = 验收指定战斗动作队列.Count > 0;
                var 动作 = 使用指定动作
                    ? 验收指定战斗动作队列.Dequeue()
                    : 战斗控制器.选择一次自动我方动作(新状态);
                if (动作 is not null)
                {
                    if (使用指定动作)
                    {
                        记录自动路线步骤($"提交指定战斗动作：{动作}");
                    }
                    新状态 = 执行一项验收战斗输入(新状态, 动作);
                }
            }
        }
        else
        {
            var 可能开始玩家行动 = 最近输入!.新按键.Contains(游戏输入键.确认)
                || 最近输入.新按键.Contains(游戏输入键.普通攻击)
                || 最近输入.新按键.Contains(游戏输入键.第一招式)
                || 最近输入.新按键.Contains(游戏输入键.物品)
                || 最近输入.新按键.Contains(游戏输入键.待命)
                || 最近输入.新鼠标左键;
            if (当前战斗行动快照ID is null && 可能开始玩家行动)
            {
                if (!保存自动快照(
                        状态,
                        $"{状态.战场.S剧本文件}·第{状态.战场.回合}回合玩家行动前"))
                {
                    return;
                }
                当前战斗行动快照ID = 当前父存档ID;
            }

            var 菜单 = 建立战斗菜单(新状态);
            var 菜单显示 = 建立战斗菜单显示(新状态, 菜单);
            var 视口 = 当前战场视口(新状态);
            var 行动菜单已打开 = 菜单显示 is not null;
            if (行动菜单已打开)
            {
                战斗菜单选择 = Math.Clamp(战斗菜单选择, 0, 菜单.Count - 1);
                var 鼠标菜单位置 = 最近输入!.新鼠标左键 && 最近输入.鼠标在画布内
                    ? 战场界面画面工厂.命中菜单(
                        最近输入.鼠标逻辑X,
                        最近输入.鼠标逻辑Y,
                        新状态,
                        视口,
                        菜单显示)
                    : null;
                if (最近输入.新按键.Contains(游戏输入键.上))
                {
                    战斗菜单选择 = (战斗菜单选择 + 菜单.Count - 1) % 菜单.Count;
                    刷新战场画面();
                }
                else if (最近输入.新按键.Contains(游戏输入键.下))
                {
                    战斗菜单选择 = (战斗菜单选择 + 1) % 菜单.Count;
                    刷新战场画面();
                }
                else if (鼠标菜单位置 is int 鼠标位置)
                {
                    战斗菜单选择 = 鼠标位置;
                    刷新战场画面();
                    新状态 = 执行战斗菜单项(新状态, 菜单[鼠标位置]);
                }
                else if (最近输入.新按键.Contains(游戏输入键.确认))
                {
                    新状态 = 执行战斗菜单项(新状态, 菜单[战斗菜单选择]);
                }
                else if (最近输入.新按键.Contains(游戏输入键.普通攻击))
                {
                    新状态 = 执行战斗菜单项(新状态, 建立战斗主菜单(新状态)[0]);
                }
                else if (最近输入.新按键.Contains(游戏输入键.第一招式))
                {
                    新状态 = 打开战斗子菜单(新状态, 战场菜单页面.招式);
                }
                else if (最近输入.新按键.Contains(游戏输入键.物品))
                {
                    新状态 = 打开战斗子菜单(新状态, 战场菜单页面.道具);
                }
                else if (最近输入.新按键.Contains(游戏输入键.待命))
                {
                    新状态 = 执行战斗菜单项(新状态, 建立战斗主菜单(新状态)[6]);
                }
                else if (最近输入.新按键.Contains(游戏输入键.取消)
                         || 最近输入.新鼠标右键)
                {
                    新状态 = 取消当前战斗菜单(新状态);
                }
            }
            else
            {
                if (新状态.战场.玩家待执行动作 is not null
                    && 最近输入!.鼠标已移动
                    && 最近输入.鼠标在画布内)
                {
                    var 悬停格 = 视口.画布转地图格(
                        最近输入.鼠标逻辑X,
                        最近输入.鼠标逻辑Y,
                        视口.地图格宽,
                        视口.地图格高);
                    if (悬停格 is not null)
                    {
                        var 原光标 = 新状态.界面与输入.战场光标;
                        新状态 = 战斗控制器.移动光标(
                            新状态,
                            悬停格.X - 原光标.X,
                            悬停格.Y - 原光标.Y);
                    }
                }

                if (最近输入!.新按键.Contains(游戏输入键.上))
                {
                    新状态 = 战斗控制器.移动光标(新状态, 0, -1);
                }
                else if (最近输入.新按键.Contains(游戏输入键.下))
                {
                    新状态 = 战斗控制器.移动光标(新状态, 0, 1);
                }
                else if (最近输入.新按键.Contains(游戏输入键.左))
                {
                    新状态 = 战斗控制器.移动光标(新状态, -1, 0);
                }
                else if (最近输入.新按键.Contains(游戏输入键.右))
                {
                    新状态 = 战斗控制器.移动光标(新状态, 1, 0);
                }
                else if (最近输入.新鼠标左键 && 最近输入.鼠标在画布内)
                {
                    var 目标 = 视口.画布转地图格(
                        最近输入.鼠标逻辑X,
                        最近输入.鼠标逻辑Y,
                        视口.地图格宽,
                        视口.地图格高);
                    if (目标 is not null)
                    {
                        var 原光标 = 新状态.界面与输入.战场光标;
                        新状态 = 战斗控制器.移动光标(
                            新状态,
                            目标.X - 原光标.X,
                            目标.Y - 原光标.Y);
                        新状态 = 战斗控制器.确认(新状态);
                        重置战斗菜单();
                    }
                }
                else if (最近输入.新按键.Contains(游戏输入键.确认))
                {
                    新状态 = 战斗控制器.确认(新状态);
                    重置战斗菜单();
                }
                else if (最近输入.新按键.Contains(游戏输入键.取消)
                         || 最近输入.新鼠标右键)
                {
                    新状态 = 战斗控制器.取消选择(新状态);
                    重置战斗菜单();
                }
            }
        }

        if (!ReferenceEquals(新状态, 状态))
        {
            var 动作已经完成 = 战斗动作已经完成(状态, 新状态);
            var 本次已消费表现批次 = false;
            var 动作人物记录号 = 动作已经完成
                ? 新状态.战场.动作收尾?.主行动者记录号
                : null;
            if (动作已经完成)
            {
                当前战斗行动快照ID = null;
            }
            if (动作已经完成
                && S战场派发器 is not null
                && !新状态.战场.事件扫描中
                && !新状态.剧本解释器.正在执行)
            {
                // 规则收尾在动作落地后立即进入统一核心流程。遇到原版退场
                // 表现屏障时，完整模式播完、MCP模式跳过后再调用同一个继续入口。
                剧本结果 = 战场回合协调器!.推进(新状态);
                新状态 = 剧本结果.状态;
                if (使用快速战斗表现)
                {
                    var 跳过结果 = 跳过表现并继续动作收尾(新状态);
                    新状态 = 跳过结果.可保存规则状态;
                    本次已消费表现批次 = 跳过结果.本次消费批次 is not null;
                }
            }
            var 表现起始状态 = 动作已经完成
                ? 记录战斗反馈(
                    状态,
                    新状态,
                    动作人物记录号,
                    本次已消费表现批次)
                : null;
            当前游戏.替换(表现起始状态 ?? 新状态);

            刷新战场画面();
        }
    }

    private 游戏状态 执行一项验收战斗输入(
        游戏状态 状态,
        玩家战斗动作 动作)
    {
        if (战斗控制器 is null)
        {
            return 状态;
        }

        var 行动者 = 状态.战场.单位.Single(项 => 项.记录号 == 动作.行动者记录号);
        var 当前 = 战斗控制器.移动光标(
            状态,
            行动者.坐标.X - 状态.界面与输入.战场光标.X,
            行动者.坐标.Y - 状态.界面与输入.战场光标.Y);
        当前 = 战斗控制器.确认(当前);
        if (动作.落点 != 行动者.坐标)
        {
            当前 = 战斗控制器.移动光标(
                当前,
                动作.落点.X - 当前.界面与输入.战场光标.X,
                动作.落点.Y - 当前.界面与输入.战场光标.Y);
        }

        // 原版流程无论是否移动，都要先确认落点，再打开行动菜单。
        当前 = 战斗控制器.确认(当前);

        try
        {
            当前 = 战斗控制器.选择待执行动作(
                当前,
                动作.类型,
                动作.招式号 ?? 动作.物品号 ?? 动作.装备槽号 ?? 动作.绝技号);
        }
        catch (InvalidOperationException 异常)
        {
            var 原行动者 = 状态.战场.单位.Single(项 => 项.记录号 == 动作.行动者记录号);
            var 原格单位 = string.Join(
                ';',
                状态.战场.单位
                    .Where(项 => 项.坐标 == 原行动者.坐标)
                    .Select(项 =>
                        $"记录{项.记录号}/人物{项.静态人物号}/{项.阵营}/参与{项.参与战场}/行动{项.可以行动}"));
            throw new InvalidOperationException(
                $"验收战斗输入选择动作失败：{动作}；"
                + $"原行动者=记录{原行动者.记录号}/人物{原行动者.静态人物号}/"
                + $"{原行动者.阵营}/参与{原行动者.参与战场}/行动{原行动者.可以行动}/"
                + $"坐标{原行动者.坐标}；原格单位={原格单位}；"
                + $"当前选择={当前.战场.当前选择记录号}，"
                + $"光标={当前.界面与输入.战场光标}，"
                + $"可用招式={string.Join(',', 当前.战场.当前选择记录号 is null ? [] : 战斗控制器.取得当前行动者招式(当前))}",
                异常);
        }
        if (动作.类型 != 玩家战斗动作类型.待命)
        {
            var 目标 = 当前.战场.单位.Single(
                项 => 项.记录号 == 动作.目标记录号 && 项.参与战场);
            当前 = 战斗控制器.移动光标(
                当前,
                目标.坐标.X - 当前.界面与输入.战场光标.X,
                目标.坐标.Y - 当前.界面与输入.战场光标.Y);
            当前 = 战斗控制器.确认(当前);
        }

        return 当前;
    }

    private static bool 战斗动作已经完成(游戏状态 原状态, 游戏状态 新状态)
        => 原状态.战场.动作收尾 is null
        && 新状态.战场.动作收尾 is not null;

    private bool 战斗表现正在播放 => 战斗表现位置 < 战斗表现队列.Length;

    private 战斗表现事件状态? 当前战斗表现事件 => 战斗表现正在播放
        ? 战斗表现队列[战斗表现位置]
        : null;

    private int 当前战斗表现帧 => Math.Max(0, 已更新帧数 - 战斗表现开始帧);

    private bool 雷具表现正在播放 => 雷具表现位置 < 雷具表现队列.Length;

    private 雷具爆炸表现状态? 当前雷具表现事件 => 雷具表现正在播放
        ? 雷具表现队列[雷具表现位置]
        : null;

    private int 当前雷具表现帧 => Math.Max(0, 已更新帧数 - 雷具表现开始帧);

    private int 取得雷具动画格数()
    {
        if (资源库 is null)
        {
            throw new InvalidOperationException("没有模组资源，不能播放雷具效果58。");
        }

        var 动画 = 资源库.取得战斗效果动画(58);
        return checked(动画.播放记录数 * (int)(动画.每步间隔毫秒 / 50));
    }

    private 雷具目标表现状态[] 取得当前需要资料框的雷具目标() =>
        当前雷具表现事件?.目标
            .Where(项 => 战场界面画面工厂.存在资料变化(项.结算前, 项.结算后))
            .ToArray() ?? [];

    private int 取得雷具资料框格数() =>
        取得当前需要资料框的雷具目标().Length <= 1 ? 17 : 13;

    private int 取得当前雷具资料开始格() =>
        取得雷具动画格数() + (当前雷具表现事件?.原版效果等待格数 ?? 0);

    private int 取得当前雷具总格数() => checked(
        取得当前雷具资料开始格()
        + 取得当前需要资料框的雷具目标().Length * 取得雷具资料框格数());

    private int 取得当前雷具资料索引()
    {
        if (!雷具表现正在播放 || 当前雷具表现帧 < 取得当前雷具资料开始格())
        {
            return -1;
        }

        var 索引 = (当前雷具表现帧 - 取得当前雷具资料开始格()) / 取得雷具资料框格数();
        return 索引 < 取得当前需要资料框的雷具目标().Length ? 索引 : -1;
    }

    private int 取得当前雷具资料变化步()
    {
        if (取得当前雷具资料索引() < 0)
        {
            return -1;
        }

        var 局部格 = (当前雷具表现帧 - 取得当前雷具资料开始格()) % 取得雷具资料框格数();
        return Math.Clamp(局部格, 0, 5);
    }

    private void 开始播放雷具表现(
        游戏状态 最终状态,
        IReadOnlyList<雷具爆炸表现状态> 事件)
    {
        雷具表现队列 = 事件.ToArray();
        雷具表现位置 = 0;
        雷具表现开始帧 = 已更新帧数;
        雷具表现最终状态 = 最终状态;
        雷具表现已播放音效 = false;
        雷具表现已提交资料目标数 = 0;
        雷具表现刷新签名 = "";
        清除战斗效果纹理();
        if (当前游戏 is not null)
        {
            当前游戏.替换(建立雷具表现起始状态(最终状态, 事件));
            提交当前雷具表现起点();
        }
        刷新战场画面();
    }

    private static 游戏状态 建立雷具表现起始状态(
        游戏状态 最终状态,
        IReadOnlyList<雷具爆炸表现状态> 事件)
    {
        var 单位 = 最终状态.战场.单位.ToList();
        var 已还原 = new HashSet<int>();
        foreach (var 当前 in 事件)
        {
            foreach (var 目标 in 当前.目标)
            {
                if (已还原.Add(目标.结算前.记录号))
                {
                    写入显示单位(单位, 目标.结算前 with { 在场 = true, 隐藏 = false });
                }
            }
        }

        var 覆盖 = 最终状态.战场.动态地图覆盖.ToList();
        foreach (var 当前 in 事件)
        {
            if (当前.爆炸前地图覆盖 is not { } 雷具覆盖)
            {
                continue;
            }
            覆盖.RemoveAll(项 => 项.坐标 == 雷具覆盖.坐标);
            覆盖.Add(雷具覆盖);
        }

        return 最终状态 with
        {
            战场 = 最终状态.战场 with
            {
                单位 = 单位,
                动态地图覆盖 = 覆盖,
                雷具表现事件 = 事件.ToArray(),
            },
        };
    }

    private void 开始播放战斗表现(
        游戏状态 最终状态,
        IReadOnlyList<战斗表现事件状态> 事件)
    {
        var 批次 = 战斗表现批次状态机.开始(最终状态);
        战斗表现队列 = 批次.事件.ToArray();
        战斗表现位置 = 0;
        战斗表现开始帧 = 已更新帧数;
        战斗表现刷新签名 = "";
        战斗表现最终状态 = 最终状态;
        战斗表现已播攻击音效 = false;
        战斗表现已播重击蓄力音效 = false;
        战斗表现已播命中音效 = false;
        战斗表现已播副目标音效.Clear();
        战斗表现已提交资料目标数 = 0;
        职业绝技已提交目标数 = 0;
        战斗表现阶段提示位置 = 0;
        战斗表现阶段提示动作格数 = 0;
        战斗表现阶段提示正在等待 = false;
        战斗表现阶段提示等待格数 = 0;
        战斗台词布局事件位置 = -1;
        清除战斗效果纹理();
        战斗消息 = null;
        战场人物纹理签名 = "";
    }

    private void 开始播放State5瞬态表现(
        游戏状态 候选规则真相,
        State5扫描事务 事务)
    {
        if (State5瞬态表现正在播放)
        {
            throw new InvalidOperationException("state5瞬态表现已经开始，不能重复启动。");
        }
        if (事务.瞬态事件切片.Count == 0
            || 事务.BarrierRef.候选战场实例ID != 候选规则真相.战场.实例ID)
        {
            throw new InvalidOperationException("state5瞬态表现缺少事件或不属于当前候选战场。");
        }

        战斗表现队列 = 事务.瞬态事件切片.Select(项 => 项.事件).ToArray();
        战斗表现位置 = 0;
        战斗表现开始帧 = 已更新帧数;
        战斗表现刷新签名 = "";
        战斗表现最终状态 = 候选规则真相;
        战斗表现已播攻击音效 = false;
        战斗表现已播重击蓄力音效 = false;
        战斗表现已播命中音效 = false;
        战斗表现已播副目标音效.Clear();
        战斗表现已提交资料目标数 = 0;
        职业绝技已提交目标数 = 0;
        战斗表现阶段提示位置 = 0;
        战斗表现阶段提示动作格数 = 0;
        战斗表现阶段提示正在等待 = false;
        战斗表现阶段提示等待格数 = 0;
        战斗台词布局事件位置 = -1;
        清除战斗效果纹理();
        战斗消息 = null;
        战场人物纹理签名 = "";
        State5瞬态表现正在播放 = true;
    }

    internal void 确认State5瞬态表现(
        State5BarrierRef BarrierRef,
        离场表现屏障确认方式 确认方式,
        IReadOnlyList<State5离场事件完整身份> 完整身份表)
    {
        ArgumentNullException.ThrowIfNull(BarrierRef);
        ArgumentNullException.ThrowIfNull(完整身份表);
        if (!Enum.IsDefined(确认方式))
        {
            throw new ArgumentOutOfRangeException(nameof(确认方式));
        }
        var 宿主要求方式 = 使用快速战斗表现
            ? 离场表现屏障确认方式.明确快跳
            : 离场表现屏障确认方式.已播放;
        if (确认方式 != 宿主要求方式)
        {
            throw new InvalidOperationException(
                $"state5瞬态确认方式{确认方式}不符合当前宿主模式；必须使用{宿主要求方式}。");
        }
        var 事务 = State5扫描事务
            ?? throw new InvalidOperationException("当前没有可确认的state5瞬态事务。");
        if (事务.BarrierRef != BarrierRef)
        {
            throw new InvalidOperationException("State5BarrierRef错误或已经陈旧。");
        }
        if (确认方式 == 离场表现屏障确认方式.已播放 && !State5瞬态表现正在播放)
        {
            throw new InvalidOperationException("state5瞬态表现尚未开始播放。");
        }
        if (确认方式 == 离场表现屏障确认方式.明确快跳 && State5瞬态表现正在播放)
        {
            throw new InvalidOperationException("正在完整播放的state5瞬态表现不能改为快跳确认。");
        }
        if (完整身份表.Count != 事务.完整身份表.Count)
        {
            throw new InvalidOperationException("state5瞬态事件身份表不完整。");
        }
        for (var 索引 = 0; 索引 < 事务.完整身份表.Count; 索引 += 1)
        {
            if (完整身份表[索引] is null
                || 完整身份表[索引] != 事务.完整身份表[索引])
            {
                throw new InvalidOperationException($"state5瞬态事件身份表第{索引}项不匹配。");
            }
        }

        // 所有身份、模式和宿主阶段核对完成后，才原子消费私有事务。
        State5扫描事务 = null;
        State5瞬态表现正在播放 = false;
        if (确认方式 == 离场表现屏障确认方式.已播放)
        {
            战斗表现队列 = [];
            战斗表现位置 = 0;
            战斗表现刷新签名 = "";
            战斗表现最终状态 = null;
        }
    }

    private static 游戏状态 建立战斗表现起始状态(
        游戏状态 最终状态,
        IReadOnlyList<战斗表现事件状态> 事件)
    {
        var 单位 = 最终状态.战场.单位.ToList();
        var 已还原 = new HashSet<int>();
        foreach (var 当前 in 事件)
        {
            if (已还原.Add(当前.攻击者.记录号))
            {
                写入显示单位(单位, 当前.攻击者 with { 在场 = true, 隐藏 = false });
            }
            if (已还原.Add(当前.目标.记录号))
            {
                写入显示单位(单位, 当前.目标 with { 在场 = true, 隐藏 = false });
            }
            foreach (var 副目标 in 当前.副目标 ?? [])
            {
                if (已还原.Add(副目标.目标.记录号))
                {
                    写入显示单位(单位, 副目标.目标 with { 在场 = true, 隐藏 = false });
                }
            }
        }

        return 最终状态 with
        {
            战场 = 最终状态.战场 with
            {
                单位 = 单位,
                表现事件 = 事件.ToArray(),
            },
        };
    }

    private bool 更新战斗表现()
    {
        if (!战斗表现正在播放 || 是无画面自动验收)
        {
            return false;
        }

        var 当前阶段提示 = 取得当前战斗表现阶段提示();
        if (当前阶段提示 is not null
            && 当前战斗表现帧 >= 当前阶段提示.开始格)
        {
            var 前置动作总格数 = 取得升级前置动作总格数(当前阶段提示.前置动作);
            if (!战斗表现阶段提示正在等待
                && 战斗表现阶段提示动作格数 < 前置动作总格数)
            {
                战斗表现阶段提示动作格数 += 1;
                if (战斗表现阶段提示动作格数 == 前置动作总格数)
                {
                    已播放升级前置动作.Add(
                        $"事件{战斗表现位置 + 1}/提示{战斗表现阶段提示位置 + 1}/"
                        + $"{当前阶段提示.前置动作}/{前置动作总格数}格");
                }
                // 前置动作属于当前资料结算点；冻结主时间线，避免后一个资料框提前开始。
                战斗表现开始帧 += 1;
                战斗表现刷新签名 = "";
                战场人物纹理签名 = "";
                刷新战场画面();
                return true;
            }

            if (!战斗表现阶段提示正在等待)
            {
                战斗表现阶段提示正在等待 = true;
                战斗表现阶段提示等待格数 = 0;
                var 提示音效号 = 当前阶段提示.显示.类型 switch
                {
                    战斗阻塞提示类型.招式名称 => 39,
                    战斗阻塞提示类型.人物升级 => 11,
                    战斗阻塞提示类型.装备升级公告 => 13,
                    _ => -1,
                };
                if (提示音效号 >= 0 && 音频?.包含音效(提示音效号) == true)
                {
                    音频.播放音效(
                        提示音效号,
                        音效播放模式.单次,
                        音量: 当前游戏?.当前状态.音频.音效音量 ?? 1);
                    已播放战斗提示音效.Add(
                        $"事件{战斗表现位置 + 1}/提示{战斗表现阶段提示位置 + 1}/SE{提示音效号}");
                }
                已显示战斗阻塞提示.Add(
                    $"事件{战斗表现位置 + 1}/格{当前战斗表现帧}/"
                    + $"{当前阶段提示.显示.类型}/{当前阶段提示.显示.文字}");
                刷新战场画面();
            }

            战斗表现阶段提示等待格数 += 1;
            var 提示职业事件 = 当前战斗表现事件;
            var 是职业名称提示 = 提示职业事件 is not null
                && 是新版职业绝技表现(提示职业事件)
                && 当前阶段提示.显示.类型 == 战斗阻塞提示类型.招式名称;
            var 已确认 = 最近输入?.新按键.Contains(游戏输入键.确认) == true
                || 最近输入?.新鼠标左键 == true
                || 配置.验收自动完整路线 && 战斗表现阶段提示等待格数 >= 2
                || 是职业名称提示
                    && 战斗表现阶段提示等待格数
                        >= 取得职业绝技名称提示最大等待格数(提示职业事件!);
            if (!已确认)
            {
                // 原版文字框会暂停后续资料变化；同步后移起始帧，让表现格停在当前边界。
                战斗表现开始帧 += 1;
                return true;
            }

            战斗表现阶段提示位置 += 1;
            战斗表现阶段提示动作格数 = 0;
            战斗表现阶段提示正在等待 = false;
            刷新战场画面();
            if (是职业名称提示)
            {
                // 职业mode2确认只解除阻塞，不能消耗第24格；下一更新仍从
                // 第一段MEFF/8号SE124的局部0开始。其他招式沿用原有提示语义。
                战斗表现开始帧 += 1;
            }
            // 同一资料结算点可能连续出现“等级上升公告”和详细数值窗口。
            // 确认前一层以后先让下一层提示取得一次更新机会，不能在本帧直接结束事件。
            return true;
        }

        if (当前战斗表现事件 is { 类型: 战斗表现事件类型.绝技 } 当前职业绝技
            && 是新版职业绝技表现(当前职业绝技))
        {
            // 第24格的名称提示在上面先阻塞；确认后才按格内顺序
            // 执行正式计划。放在总格判定前是为了8号最后一次精灵刷新。
            执行当前职业绝技格内操作(当前职业绝技);
        }

        var 每击总帧数 = 取得当前每击总格数();
        if (当前战斗表现帧 >= 每击总帧数)
        {
            提交当前战斗表现结果();
            战斗表现位置 += 1;
            战斗表现开始帧 = 已更新帧数;
            战斗表现刷新签名 = "";
            战场人物纹理签名 = "";
            战斗表现已播攻击音效 = false;
            战斗表现已播重击蓄力音效 = false;
            战斗表现已播命中音效 = false;
            战斗表现已播副目标音效.Clear();
            战斗表现已提交资料目标数 = 0;
            职业绝技已提交目标数 = 0;
            战斗表现阶段提示位置 = 0;
            战斗表现阶段提示动作格数 = 0;
            战斗表现阶段提示正在等待 = false;
            战斗表现阶段提示等待格数 = 0;
            战斗台词布局事件位置 = -1;
            清除战斗效果纹理();
            if (!战斗表现正在播放)
            {
                var 是State5瞬态批次 = State5瞬态表现正在播放;
                完成战斗表现();
                // state5确认必须强制结束本宿主步，候选FIFO只能下一帧开始。
                return 是State5瞬态批次;
            }

            提交当前战斗表现起点();
        }

        if (当前战斗表现事件?.类型 != 战斗表现事件类型.普通物理)
        {
            if (当前战斗表现事件?.类型 is 战斗表现事件类型.招式 or 战斗表现事件类型.物品)
            {
                更新战斗效果表现();
                if (当前战斗表现事件?.类型 == 战斗表现事件类型.物品)
                {
                    播放当前物品表现音效();
                }
            }
            else if (当前战斗表现事件 is { 类型: 战斗表现事件类型.绝技 } 职业绝技
                     && 是新版职业绝技表现(职业绝技))
            {
                // 状态提交和公共音效已按同一操作计划执行；
                // MEFF资源音和刷新继续紧随其后。
                更新战斗效果表现();
            }
            else if (当前战斗表现事件?.类型 == 战斗表现事件类型.绝技)
            {
                播放当前绝技表现音效();
            }
            else if (当前战斗表现事件?.类型 is 战斗表现事件类型.战场动作 or 战斗表现事件类型.退场)
            {
                播放当前剧本战场表现音效();
            }
            提交已经播完资料框的目标();
            var 非物理签名 = $"{当前战斗表现事件?.类型}/{战斗效果纹理签名}/"
                + $"资料目标{取得当前资料目标索引()}/资料步{取得人物资料变化步()}/"
                + $"绝技变色{取得当前绝技变色号()}/攻击帧{取得当前攻击图片帧()}/"
                + $"脚本格{(当前战斗表现事件?.类型 is 战斗表现事件类型.战场动作 or 战斗表现事件类型.退场 ? 当前战斗表现帧 : -1)}/"
                + $"物品格{(当前战斗表现事件?.类型 == 战斗表现事件类型.物品 ? 当前战斗表现帧 : -1)}";
            if (!string.Equals(非物理签名, 战斗表现刷新签名, StringComparison.Ordinal))
            {
                战斗表现刷新签名 = 非物理签名;
                战场人物纹理签名 = "";
                刷新战场画面();
            }
            return true;
        }

        播放当前战斗表现音效();
        提交已经播完资料框的目标();

        var 攻击帧 = 取得当前攻击图片帧();
        var 资料变化步 = 取得人物资料变化步();
        var 签名 = $"{战斗表现位置}/{攻击帧}/{显示当前伤害数字()}/"
            + $"{string.Join(',', 取得当前显示副目标伤害索引())}/"
            + $"{取得当前资料目标索引()}/{资料变化步}/"
            + $"{取得当前攻击者加亮值()}/{取得当前目标变色类型()}";
        if (!string.Equals(签名, 战斗表现刷新签名, StringComparison.Ordinal))
        {
            战斗表现刷新签名 = 签名;
            战场人物纹理签名 = "";
            刷新战场画面();
        }

        return true;
    }

    private bool 更新雷具表现()
    {
        if (!雷具表现正在播放 || 是无画面自动验收)
        {
            return false;
        }

        _ = 当前雷具表现事件
            ?? throw new InvalidOperationException("雷具表现位置有效但没有当前事件。");
        var 总格数 = 取得当前雷具总格数();
        if (当前雷具表现帧 >= 总格数)
        {
            提交当前雷具表现全部结果();
            雷具表现位置 += 1;
            雷具表现开始帧 = 已更新帧数;
            雷具表现已播放音效 = false;
            雷具表现已提交资料目标数 = 0;
            雷具表现刷新签名 = "";
            清除战斗效果纹理();
            if (!雷具表现正在播放)
            {
                完成雷具表现();
                return false;
            }

            提交当前雷具表现起点();
        }

        更新当前雷具效果纹理();
        提交已经播完资料框的雷具目标();
        if (!雷具表现已播放音效)
        {
            雷具表现已播放音效 = true;
            if (音频?.包含音效(58) == true)
            {
                音频.播放音效(
                    58,
                    音效播放模式.单次,
                    音量: 当前游戏?.当前状态.音频.音效音量 ?? 1);
            }
        }

        var 刷新签名 = $"{雷具表现位置}/{战斗效果纹理签名}/"
            + $"资料{取得当前雷具资料索引()}/步{取得当前雷具资料变化步()}/"
            + $"提交{雷具表现已提交资料目标数}";
        if (!string.Equals(刷新签名, 雷具表现刷新签名, StringComparison.Ordinal))
        {
            雷具表现刷新签名 = 刷新签名;
            刷新战场画面();
        }
        return true;
    }

    private void 更新当前雷具效果纹理()
    {
        if (模式中立原子步禁止绘制
            || 资源库 is null
            || 当前雷具表现事件 is not { } 事件)
        {
            return;
        }

        var 动画格数 = 取得雷具动画格数();
        if (当前雷具表现帧 >= 动画格数)
        {
            if (战斗效果纹理 is not null)
            {
                清除战斗效果纹理();
            }
            return;
        }

        var 动画 = 资源库.取得战斗效果动画(58);
        var 每记录格数 = checked((int)(动画.每步间隔毫秒 / 50));
        var 记录号 = 当前雷具表现帧 / 每记录格数;
        var 记录 = 动画.播放记录[记录号];
        var 签名 = $"雷具/{事件.序号}/58/{记录号}/{记录.主画面层号}/"
            + $"{记录.辅助遮罩层号}/{记录.混合强度}";
        if (签名 == 战斗效果纹理签名)
        {
            return;
        }

        当前战斗效果动画 = 动画;
        当前战斗效果记录 = 记录;
        当前战斗效果固定坐标 = null;
        当前战斗效果画面中央 = false;
        当前战斗效果目标记录号 = 事件.目标
            .Select(项 => 项.结算前.记录号)
            .ToHashSet();
        战斗效果纹理签名 = 签名;
        var 调色板号 = 当前游戏?.当前状态.战场.地图号 ?? 0;
        替换纹理(
            ref 战斗效果纹理,
            资源库.读取战斗效果帧(动画, 记录, 调色板号));
    }

    private void 提交当前雷具表现起点()
    {
        if (当前游戏 is null || 当前雷具表现事件 is not { } 事件)
        {
            return;
        }

        var 状态 = 当前游戏.当前状态;
        var 单位 = 状态.战场.单位.ToList();
        foreach (var 目标 in 事件.目标)
        {
            写入显示单位(单位, 目标.结算前 with { 在场 = true, 隐藏 = false });
        }
        当前游戏.替换(状态 with
        {
            战场 = 状态.战场 with
            {
                单位 = 单位,
                动态地图覆盖 = 状态.战场.动态地图覆盖
                    .Where(项 => 项.坐标 != 事件.中心)
                    .ToArray(),
            },
        });
    }

    private void 提交已经播完资料框的雷具目标()
    {
        if (当前游戏 is null || 当前雷具表现事件 is null)
        {
            return;
        }

        var 资料目标 = 取得当前需要资料框的雷具目标();
        var 已完成数 = 当前雷具表现帧 < 取得当前雷具资料开始格()
            ? 0
            : Math.Min(
                资料目标.Length,
                (当前雷具表现帧 - 取得当前雷具资料开始格()) / 取得雷具资料框格数());
        if (已完成数 <= 雷具表现已提交资料目标数)
        {
            return;
        }

        var 状态 = 当前游戏.当前状态;
        var 单位 = 状态.战场.单位.ToList();
        while (雷具表现已提交资料目标数 < 已完成数)
        {
            写入显示单位(单位, 资料目标[雷具表现已提交资料目标数].结算后);
            雷具表现已提交资料目标数 += 1;
        }
        当前游戏.替换(状态 with { 战场 = 状态.战场 with { 单位 = 单位 } });
    }

    private void 提交当前雷具表现全部结果()
    {
        if (当前游戏 is null || 当前雷具表现事件 is not { } 事件)
        {
            return;
        }

        var 状态 = 当前游戏.当前状态;
        var 单位 = 状态.战场.单位.ToList();
        foreach (var 目标 in 事件.目标)
        {
            写入显示单位(单位, 目标.结算后);
        }
        当前游戏.替换(状态 with { 战场 = 状态.战场 with { 单位 = 单位 } });
    }

    private void 完成雷具表现()
    {
        雷具表现队列 = [];
        雷具表现位置 = 0;
        雷具表现刷新签名 = "";
        清除战斗效果纹理();
        if (当前游戏 is null)
        {
            雷具表现最终状态 = null;
            return;
        }

        var 最终 = 雷具表现最终状态 ?? 当前游戏.当前状态;
        var 完成 = 战斗表现屏障接口.完成已播放雷具批次(最终);
        登记本次P1轨迹(完成);
        var 状态 = 完成.可保存规则状态;
        雷具表现最终状态 = null;
        当前游戏.替换(状态);
        if (剧本结果 is not null && 剧本结果.状态.战场.雷具表现事件.Count > 0)
        {
            剧本结果 = 剧本结果 with { 状态 = 状态 };
        }
        刷新战场画面();
    }

    private int 取得当前攻击阶段格数()
    {
        if (当前战斗表现事件 is { 类型: 战斗表现事件类型.战场动作 } 战场动作)
        {
            var 允许外层延迟 = 战场动作.战场动作号 is not (0 or 11);
            var 前后延迟 = 允许外层延迟
                ? (战场动作.动作前延迟 ? 8 : 0) + (战场动作.动作后延迟 ? 8 : 0)
                : 0;
            var 动作格数 = 战场动作.战场动作号 switch
            {
                6 => 4,
                7 => 16,
                8 => 32,
                9 => 8,
                10 => 5,
                11 => 18,
                12 => 10,
                _ => 0,
            };
            return Math.Max(1, 前后延迟 + 动作格数);
        }

        if (当前战斗表现事件 is { 类型: 战斗表现事件类型.退场 } 退场)
        {
            // 0x4419B6模式1的16格缩短消失尚未接入精确裁剪；这里先保留
            // 独立事件类型并即时离场，不能误播成模式0的12格闪烁和SE16。
            return 退场.使用消失退场表现
                ? 1
                : 退场.使用死亡退场表现 ? 68 : 12;
        }

        if (当前战斗表现事件?.类型 == 战斗表现事件类型.物品)
        {
            const int 公共动画格数 = 31;
            if (取得当前物品类型() == 84)
            {
                // 九转还魂丹：公共动画后接18格快速转圈、16格旧职业加亮和16格新职业复原。
                return 81;
            }

            var 后续动画值 = 取得当前物品后续动画值();
            if (后续动画值 < 0)
            {
                return 公共动画格数;
            }

            if (资源库 is null)
            {
                throw new InvalidOperationException("没有模组资源，不能播放状态药动画。");
            }

            var 动画 = 资源库.取得战斗效果动画(后续动画值);
            var 每记录格数 = checked((int)(动画.每步间隔毫秒 / 50));
            return checked(公共动画格数 + 动画.播放记录数 * 每记录格数);
        }

        if (当前战斗表现事件 is { 类型: 战斗表现事件类型.招式 } 事件)
        {
            var 动画阶段 = 建立当前招式效果阶段(事件);
            var 动画格数 = 动画阶段.Count == 0
                ? 0
                : 动画阶段.Max(阶段 => 阶段.起始格 + 阶段.格数);
            if (事件.招式动画值 is >= 100 and <= 108 && 动画阶段.Count > 0)
            {
                // 原版大型Mcall播完后固定再停4格，之后才开始追加Meff或恢复目标。
                动画格数 = Math.Max(动画格数, 动画阶段[0].格数 + 4);
            }
            var 目标数 = 1 + (事件.副目标?.Count ?? 0);
            // 原版0x004214C9播完Meff/Mcall后逐个恢复目标人物，再等待
            // min(20, 5 + 目标数×5)格，随后0x004224A8才逐个打开资料框。
            return checked(动画格数 + Math.Min(20, 5 + 目标数 * 5));
        }

        if (当前战斗表现事件 is { 类型: 战斗表现事件类型.绝技 } 绝技)
        {
            if (是新版职业绝技表现(绝技))
            {
                return 取得当前职业绝技攻击阶段格数(绝技);
            }
            return checked(
                绝技.绝技施术格数
                + 绝技.绝技效果第一段格数
                + 绝技.绝技效果第二段格数);
        }

        var 副目标数 = 当前战斗表现事件?.副目标?.Count ?? 0;
        return 35 + 取得当前重击额外格数() + 副目标数 * 8;
    }

    private List<战斗效果播放阶段> 建立当前招式效果阶段(战斗表现事件状态 事件)
    {
        if (ReferenceEquals(战斗效果阶段缓存事件, 事件))
        {
            return 战斗效果阶段缓存;
        }

        if (资源库 is null)
        {
            throw new InvalidOperationException("没有模组资源，不能播放招式动画。");
        }

        var 全部目标 = new[] { 事件.目标 }
            .Concat((事件.副目标 ?? []).Select(项 => 项.目标))
            .Select(项 => 项.记录号)
            .ToHashSet();
        var 招式号 = 取得兼容招式号(事件);
        var 大型动画 = 事件.招式动画值 is >= 100 and <= 108;
        var 阶段 = new List<战斗效果播放阶段>();
        var 当前起始格 = 0;

        void 添加阶段(
            int 动画值,
            IReadOnlySet<int> 目标,
            bool 画面中央 = false,
            坐标? 固定坐标 = null)
        {
            var 动画 = 资源库.取得战斗效果动画(动画值);
            var 每记录格数 = checked((int)(动画.每步间隔毫秒 / 50));
            var 格数 = checked(动画.播放记录数 * 每记录格数);
            阶段.Add(new 战斗效果播放阶段(
                动画值,
                当前起始格,
                格数,
                画面中央,
                目标,
                固定坐标));
            当前起始格 = checked(当前起始格 + 格数);
        }

        添加阶段(
            事件.招式动画值,
            大型动画 ? new HashSet<int>() : 全部目标,
            大型动画 && 招式号 is 66 or 67,
            大型动画 && 招式号 is not (66 or 67)
                ? 事件.招式表现中心 ?? 事件.目标.坐标
                : null);
        if (!大型动画)
        {
            战斗效果阶段缓存事件 = 事件;
            战斗效果阶段缓存 = 阶段;
            return 阶段;
        }

        当前起始格 = checked(当前起始格 + 4);
        var 后续动画 = 取得兼容招式后续动画(事件, 招式号, 全部目标);
        var 原版六脉顺序 = new[] { 8, 27, 23, 33, 26, 25, 10, 17 };
        var 动画顺序 = 招式号 == 38
            ? 原版六脉顺序.Where(动画值 => 后续动画.Any(项 => 项.动画值 == 动画值))
            : 后续动画.Select(项 => 项.动画值).Distinct();
        foreach (var 动画值 in 动画顺序)
        {
            var 目标 = 后续动画
                .Where(项 => 项.动画值 == 动画值)
                .Select(项 => 项.目标记录号)
                .ToHashSet();
            if (目标.Count > 0)
            {
                添加阶段(动画值, 目标);
            }
        }

        战斗效果阶段缓存事件 = 事件;
        战斗效果阶段缓存 = 阶段;
        return 阶段;
    }

    private static bool 是新版职业绝技表现(战斗表现事件状态 事件) =>
        事件.类型 == 战斗表现事件类型.绝技
        && 事件.是职业绝技
        && 事件.职业绝技目标效果 is not null;

    private static int 取得职业绝技公共前缀格数(战斗表现事件状态 事件) =>
        是新版职业绝技表现(事件) ? 24 : Math.Max(0, 事件.绝技施术格数);

    /// <summary>
    /// 供定向验收读取的职业绝技正式时间线。格数只由MEFF资源记录派生；
    /// 不读取、不解释1.14旧伪格数字段。
    /// </summary>
    internal static 职业绝技表现时间线观察 观察职业绝技表现时间线(
        战斗表现事件状态 事件,
        模组表现资源库 资源库)
    {
        ArgumentNullException.ThrowIfNull(事件);
        ArgumentNullException.ThrowIfNull(资源库);
        if (!是新版职业绝技表现(事件))
        {
            throw new ArgumentException("观察入口只接受带职业绝技目标效果的新职业绝技事件。", nameof(事件));
        }

        var 实际目标 = 事件.职业绝技目标效果!;
        var 阶段 = new List<职业绝技表现阶段观察>();
        var 当前起始格 = 24;
        void 添加MEFF(
            int 动画值,
            IReadOnlyList<int> 目标,
            int 完成后提交数 = 0,
            int 阶段开始时已提交数 = 0)
        {
            if (目标.Count == 0)
            {
                return;
            }
            var 动画 = 资源库.取得战斗效果动画(动画值);
            var 每记录格数 = checked((int)(动画.每步间隔毫秒 / 50));
            var 格数 = checked(动画.播放记录数 * 每记录格数);
            阶段.Add(new 职业绝技表现阶段观察(
                当前起始格,
                格数,
                动画值,
                目标,
                完成后提交数,
                阶段开始时已提交目标数: 阶段开始时已提交数));
            当前起始格 = checked(当前起始格 + 格数);
        }

        var 全部目标 = 实际目标.Select(项 => 项.目标记录号).ToArray();
        switch (事件.绝技号)
        {
            case 1:
            case 7:
                添加MEFF(10, 全部目标, 全部目标.Length, 全部目标.Length);
                break;
            case 2:
            case 5:
                添加MEFF(17, 全部目标, 全部目标.Length, 全部目标.Length);
                添加MEFF(38, 全部目标, 全部目标.Length, 全部目标.Length);
                break;
            case 3:
            case 6:
                添加MEFF(18, 全部目标, 全部目标.Length, 全部目标.Length);
                添加MEFF(39, 全部目标, 全部目标.Length, 全部目标.Length);
                break;
            case 4:
                for (var i = 0; i < 全部目标.Length; i += 1)
                {
                    添加MEFF(49, [全部目标[i]], i + 1, i);
                }
                break;
            case 8:
                for (var i = 0; i < 全部目标.Length; i += 1)
                {
                    阶段.Add(new 职业绝技表现阶段观察(
                        当前起始格,
                        2,
                        -1,
                        [全部目标[i]],
                        i + 1,
                        阶段开始播放SE124: true,
                        阶段开始时已提交目标数: i + 1));
                    当前起始格 += 2;
                }
                break;
            case 9:
                添加MEFF(29, 全部目标, 全部目标.Length, 全部目标.Length);
                添加MEFF(44, 全部目标, 全部目标.Length, 全部目标.Length);
                break;
            default:
                throw new InvalidDataException($"职业绝技{事件.绝技号}没有已冻结表现时间线。 ");
        }

        // 正式播放器和定向验收共用这一份格内操作计划。
        // 绝技号只在上面决定阶段；以下完全由阶段数据派生，
        // 不再维护第二套switch。
        var 操作 = new List<职业绝技表现操作观察>();
        void 添加操作(
            int 格数,
            职业绝技表现操作类型 类型,
            int? 目标记录号 = null,
            int 音效号 = -1,
            int MEFF动画值 = -1,
            int MEFF记录号 = -1)
        {
            var 格内顺序 = 操作.Count(项 => 项.格数 == 格数);
            操作.Add(new 职业绝技表现操作观察(
                格数,
                格内顺序,
                类型,
                目标记录号,
                音效号,
                MEFF动画值,
                MEFF记录号));
        }

        if (事件.职业绝技应播放SE6 == true)
        {
            添加操作(0, 职业绝技表现操作类型.播放SE6, 音效号: 6);
            添加操作(0, 职业绝技表现操作类型.提交方向2, 事件.攻击者.记录号);
            添加操作(0, 职业绝技表现操作类型.刷新转向精灵, 事件.攻击者.记录号);
        }
        添加操作(0, 职业绝技表现操作类型.播放SE7, 音效号: 7);
        添加操作(8, 职业绝技表现操作类型.播放SE7, 音效号: 7);

        var 已计划提交数 = 0;
        foreach (var 当前阶段 in 阶段.OrderBy(项 => 项.起始格))
        {
            if (当前阶段.阶段开始播放SE124 && 已计划提交数 > 0)
            {
                添加操作(
                    当前阶段.起始格,
                    职业绝技表现操作类型.刷新普通精灵,
                    全部目标[已计划提交数 - 1]);
            }

            while (已计划提交数 < 当前阶段.阶段开始时已提交目标数)
            {
                添加操作(
                    当前阶段.起始格,
                    职业绝技表现操作类型.提交效果,
                    全部目标[已计划提交数]);
                已计划提交数 += 1;
            }

            if (当前阶段.阶段开始播放SE124)
            {
                添加操作(
                    当前阶段.起始格,
                    职业绝技表现操作类型.播放SE124,
                    当前阶段.目标记录号.Single(),
                    音效号: 124);
            }

            if (当前阶段.动画值 >= 0)
            {
                var 动画 = 资源库.取得战斗效果动画(当前阶段.动画值);
                var 每记录格数 = checked((int)(动画.每步间隔毫秒 / 50));
                for (var 记录号 = 0; 记录号 < 动画.播放记录.Count; 记录号 += 1)
                {
                    var 格数 = checked(当前阶段.起始格 + 记录号 * 每记录格数);
                    var 记录 = 动画.播放记录[记录号];
                    if (当前版本招式动画声音规则.当前记录需要播放(记录号, 记录.本步附加事件号))
                    {
                        添加操作(
                            格数,
                            职业绝技表现操作类型.播放MEFF资源音效,
                            音效号: 当前版本招式动画声音规则.取得音效号(动画.整段事件号),
                            MEFF动画值: 当前阶段.动画值,
                            MEFF记录号: 记录号);
                    }
                    添加操作(
                        格数,
                        职业绝技表现操作类型.提交MEFF资源,
                        MEFF动画值: 当前阶段.动画值,
                        MEFF记录号: 记录号);
                    添加操作(
                        格数,
                        职业绝技表现操作类型.刷新MEFF,
                        MEFF动画值: 当前阶段.动画值,
                        MEFF记录号: 记录号);
                }
            }

            while (已计划提交数 < 当前阶段.完成后提交目标数)
            {
                添加操作(
                    checked(当前阶段.起始格 + 当前阶段.格数),
                    职业绝技表现操作类型.提交效果,
                    全部目标[已计划提交数]);
                已计划提交数 += 1;
            }
        }
        if (阶段.LastOrDefault()?.阶段开始播放SE124 == true && 已计划提交数 > 0)
        {
            var 最后阶段 = 阶段[^1];
            添加操作(
                checked(最后阶段.起始格 + 最后阶段.格数),
                职业绝技表现操作类型.刷新普通精灵,
                全部目标[已计划提交数 - 1]);
        }

        var 资料目标 = 事件.职业绝技应显示施术者资料 == true
            ? new[] { 战场界面画面工厂.攻击者资料目标索引 }
            : [];
        return new 职业绝技表现时间线观察(
            24,
            0,
            16,
            取得职业绝技名称(事件.绝技号),
            24,
            阶段,
            资料目标,
            操作.OrderBy(项 => 项.格数).ThenBy(项 => 项.格内顺序).ToArray());
    }

    /// <summary>
    /// 用与正式提交相同的时间线读取某个职业绝技局部帧。名称确认不消耗
    /// 当前帧，因此传入24和<paramref name="名称刚确认"/>为true仍返回24。
    /// </summary>
    internal static 职业绝技动态更新观察 观察职业绝技动态更新(
        战斗表现事件状态 事件,
        模组表现资源库 资源库,
        int 当前局部帧,
        bool 名称刚确认)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(当前局部帧);

        var 有效局部帧 = 名称刚确认 ? 当前局部帧 : 当前局部帧;
        var 时间线 = 观察职业绝技表现时间线(事件, 资源库);
        var 当前阶段 = 时间线.阶段.FirstOrDefault(阶段 =>
            有效局部帧 >= 阶段.起始格
            && 有效局部帧 < 阶段.起始格 + 阶段.格数);
        var 已提交目标数 = 取得职业绝技已提交目标数(时间线, 有效局部帧);
        var 当前格操作 = 时间线.操作
            .Where(项 => 项.格数 == 有效局部帧)
            .OrderBy(项 => 项.格内顺序)
            .ToArray();
        if (当前阶段 is null || 当前阶段.动画值 < 0)
        {
            return new 职业绝技动态更新观察(
                有效局部帧,
                已提交目标数,
                -1,
                -1,
                false,
                当前阶段?.阶段开始播放SE124 == true,
                当前阶段?.阶段开始播放SE124 == true
                    && 已提交目标数 >= 当前阶段.阶段开始时已提交目标数,
                取得职业绝技名称提示最大等待格数(事件),
                当前格操作);
        }

        var 动画 = 资源库.取得战斗效果动画(当前阶段.动画值);
        var 每记录格数 = checked((int)(动画.每步间隔毫秒 / 50));
        var 记录号 = (有效局部帧 - 当前阶段.起始格) / 每记录格数;
        var 记录 = 动画.播放记录[记录号];
        return new 职业绝技动态更新观察(
            有效局部帧,
            已提交目标数,
            当前阶段.动画值,
            记录号,
            当前版本招式动画声音规则.当前记录需要播放(记录号, 记录.本步附加事件号),
            false,
            false,
            取得职业绝技名称提示最大等待格数(事件),
            当前格操作);
    }

    internal static int 取得职业绝技名称提示最大等待格数(战斗表现事件状态 事件)
    {
        ArgumentNullException.ThrowIfNull(事件);
        var 原版行动方 = 原版战场能力环境.行动中(事件.攻击者).当前行动方;
        return checked(20 * (原版行动方 + 1));
    }

    private static int 取得职业绝技已提交目标数(
        职业绝技表现时间线观察 时间线,
        int 当前战斗表现帧) =>
        时间线.操作.Count(项 =>
            项.类型 == 职业绝技表现操作类型.提交效果
            && 项.格数 <= 当前战斗表现帧);

    private List<战斗效果播放阶段> 建立当前职业绝技效果阶段(战斗表现事件状态 事件)
    {
        if (!是新版职业绝技表现(事件))
        {
            return [];
        }

        if (ReferenceEquals(战斗效果阶段缓存事件, 事件))
        {
            return 战斗效果阶段缓存;
        }

        if (资源库 is null)
        {
            throw new InvalidOperationException("没有模组资源，不能播放职业绝技动画。");
        }

        var 观察 = 观察职业绝技表现时间线(事件, 资源库);
        var 阶段 = 观察.阶段
            .Where(项 => 项.动画值 >= 0)
            .Select(项 => new 战斗效果播放阶段(
                项.动画值,
                项.起始格,
                项.格数,
                false,
                项.目标记录号.ToHashSet(),
                事件.绝技号 == 4
                    ? 取得职业绝技实际目标(事件, 项.目标记录号.Single()).坐标
                    : null))
            .ToList();

        战斗效果阶段缓存事件 = 事件;
        战斗效果阶段缓存 = 阶段;
        return 阶段;
    }

    private int 取得当前职业绝技攻击阶段格数(战斗表现事件状态 事件)
    {
        var 前缀 = 取得职业绝技公共前缀格数(事件);
        if (事件.绝技号 == 8)
        {
            return checked(前缀 + (事件.职业绝技目标效果?.Count ?? 0) * 2);
        }

        var 阶段 = 建立当前职业绝技效果阶段(事件);
        return 阶段.Count == 0
            ? 前缀
            : 阶段.Max(项 => 项.起始格 + 项.格数);
    }

    private static 战场单位状态 取得职业绝技实际目标(战斗表现事件状态 事件, int 记录号) =>
        事件.目标.记录号 == 记录号
            ? 事件.目标
            : (事件.副目标 ?? []).Single(项 => 项.目标.记录号 == 记录号).目标;

    private static int 取得兼容招式号(战斗表现事件状态 事件)
    {
        if (事件.招式号 >= 0)
        {
            return 事件.招式号;
        }

        // 旧存档没有保存招式号；当前版本只有这5项使用Mcall，可以无歧义恢复。
        return 事件.招式动画值 switch
        {
            104 => 38,
            106 => 64,
            105 => 65,
            107 => 66,
            108 => 67,
            _ => -1,
        };
    }

    private static IReadOnlyList<战斗目标效果动画状态> 取得兼容招式后续动画(
        战斗表现事件状态 事件,
        int 招式号,
        IReadOnlySet<int> 全部目标)
    {
        if (事件.招式目标后续动画 is { Count: > 0 } 已保存)
        {
            return 已保存;
        }

        var 统一动画值 = 招式号 switch
        {
            64 => 22,
            65 => 57,
            67 => 10,
            _ => -1,
        };
        return 统一动画值 >= 0
            ? 全部目标.Select(记录号 => new 战斗目标效果动画状态(记录号, 统一动画值)).ToArray()
            : [];
    }

    private int 取得当前重击额外格数() =>
        // 原版0x004044E9在第8格调用0x004238DA，内部再推进6格。
        当前战斗表现事件?.重击 == true ? 6 : 0;

    private int 取得当前命中基准格() =>
        21 + 取得当前重击额外格数();

    private int 取得当前恢复开始格() =>
        33 + 取得当前重击额外格数()
        + (当前战斗表现事件?.副目标?.Count ?? 0) * 4;

    private int 取得当前资料框格数() =>
        (当前战斗表现事件?.副目标?.Count ?? 0) == 0 ? 17 : 13;

    private int 取得当前每击总格数()
    {
        var 资料框数 = 取得当前需要资料框的目标索引().Length;
        return checked(
            取得当前攻击阶段格数()
            + 资料框数 * 取得当前资料框格数()
            + 取得当前击退停留格数());
    }

    private int 取得当前击退停留格数() =>
        当前战斗表现事件 is
        {
            类型: 战斗表现事件类型.普通物理,
            绝技号: 22,
        } 事件
        && 事件.目标.坐标 != 事件.目标结算后.坐标
            // 原版移动坐标后调用两轮80毫秒人物动作。表现层以50毫秒为一格，
            // 取最接近原版总时长的三格，让击退落点真正显示出来。
            ? 3
            : 0;

    private void 更新战斗效果表现()
    {
        if (模式中立原子步禁止绘制
            || 资源库 is null
            || 当前战斗表现事件 is not { } 事件)
        {
            return;
        }

        战斗效果播放阶段? 当前阶段 = null;
        if (事件.类型 == 战斗表现事件类型.招式)
        {
            当前阶段 = 建立当前招式效果阶段(事件)
                .FirstOrDefault(阶段 =>
                    当前战斗表现帧 >= 阶段.起始格
                    && 当前战斗表现帧 < 阶段.起始格 + 阶段.格数);
        }
        else if (事件.类型 == 战斗表现事件类型.物品
                 && 取得当前物品后续动画值() is var 物品动画值
                 && 物品动画值 >= 0)
        {
            var 物品动画 = 资源库.取得战斗效果动画(物品动画值);
            var 物品每记录格数 = checked((int)(物品动画.每步间隔毫秒 / 50));
            当前阶段 = new 战斗效果播放阶段(
                物品动画值,
                31,
                checked(物品动画.播放记录数 * 物品每记录格数),
                false,
                new HashSet<int> { 事件.目标.记录号 });
        }
        else if (事件.类型 == 战斗表现事件类型.绝技 && 是新版职业绝技表现(事件))
        {
            当前阶段 = 建立当前职业绝技效果阶段(事件)
                .FirstOrDefault(阶段 =>
                    当前战斗表现帧 >= 阶段.起始格
                    && 当前战斗表现帧 < 阶段.起始格 + 阶段.格数);
        }

        if (当前阶段 is null
            || 当前战斗表现帧 < 当前阶段.起始格
            || 当前战斗表现帧 >= 当前阶段.起始格 + 当前阶段.格数)
        {
            if (战斗效果纹理 is not null)
            {
                清除战斗效果纹理();
                刷新战场画面();
            }
            return;
        }

        var 动画值 = 当前阶段.动画值;
        var 动画 = 资源库.取得战斗效果动画(动画值);
        var 每记录格数 = checked((int)(动画.每步间隔毫秒 / 50));
        var 记录号 = (当前战斗表现帧 - 当前阶段.起始格) / 每记录格数;
        if (记录号 < 0 || 记录号 >= 动画.播放记录.Count)
        {
            if (战斗效果纹理 is not null)
            {
                清除战斗效果纹理();
                刷新战场画面();
            }
            return;
        }

        var 记录 = 动画.播放记录[记录号];
        var 职业当前格操作 = 是新版职业绝技表现(事件)
            ? 观察职业绝技表现时间线(事件, 资源库).操作
                .Where(项 => 项.格数 == 当前战斗表现帧)
                .ToArray()
            : [];
        if (是新版职业绝技表现(事件)
            && !职业当前格操作.Any(项 =>
                项.类型 == 职业绝技表现操作类型.提交MEFF资源
                && 项.MEFF动画值 == 动画值
                && 项.MEFF记录号 == 记录号))
        {
            // 同一记录的后续格不需要重新提交资源。
            return;
        }
        var 目标签名 = string.Join(',', 当前阶段.目标记录号.Order());
        var 签名 = $"{事件.序号}/{动画值}/{记录号}/{记录.主画面层号}/"
            + $"{记录.辅助遮罩层号}/{记录.混合强度}/中央{当前阶段.画面中央}/"
            + $"固定{当前阶段.固定坐标}/目标{目标签名}";
        if (签名 == 战斗效果纹理签名)
        {
            return;
        }

        当前战斗效果动画 = 动画;
        当前战斗效果记录 = 记录;
        当前战斗效果目标记录号 = 当前阶段.目标记录号;
        当前战斗效果画面中央 = 当前阶段.画面中央;
        当前战斗效果固定坐标 = 当前阶段.固定坐标;
        战斗效果纹理签名 = 签名;
        var 计划资源音 = 职业当前格操作.FirstOrDefault(项 =>
            项.类型 == 职业绝技表现操作类型.播放MEFF资源音效
            && 项.MEFF动画值 == 动画值
            && 项.MEFF记录号 == 记录号);
        var 应播资源音 = 是新版职业绝技表现(事件)
            ? 计划资源音 is not null
            : 当前版本招式动画声音规则.当前记录需要播放(记录号, 记录.本步附加事件号);
        if (应播资源音 && 音频 is not null)
        {
            var 音效号 = 计划资源音?.音效号
                ?? 当前版本招式动画声音规则.取得音效号(动画.整段事件号);
            if (音频.包含音效(音效号))
            {
                音频.播放音效(
                    音效号,
                    音效播放模式.单次,
                    音量: 当前游戏?.当前状态.音频.音效音量 ?? 1);
            }
        }
        var 调色板号 = 当前游戏?.当前状态.战场.地图号 ?? 0;
        替换纹理(
            ref 战斗效果纹理,
            资源库.读取战斗效果帧(动画, 记录, 调色板号));
        if (!是新版职业绝技表现(事件)
            || 职业当前格操作.Any(项 =>
                项.类型 == 职业绝技表现操作类型.刷新MEFF
                && 项.MEFF动画值 == 动画值
                && 项.MEFF记录号 == 记录号))
        {
            刷新战场画面();
        }
    }

    private void 清除战斗效果纹理()
    {
        当前战斗效果动画 = null;
        当前战斗效果记录 = null;
        当前战斗效果目标记录号 = new HashSet<int>();
        当前战斗效果画面中央 = false;
        当前战斗效果固定坐标 = null;
        战斗效果纹理签名 = "";
        if (战斗效果纹理 is null)
        {
            return;
        }

        纹理资源.Remove(战斗效果纹理);
        战斗效果纹理.Dispose();
        战斗效果纹理 = null;
    }

    private int 取得当前资料目标索引()
    {
        if (!战斗表现正在播放 || 当前战斗表现帧 < 取得当前攻击阶段格数())
        {
            return -1;
        }

        var 顺序 = (当前战斗表现帧 - 取得当前攻击阶段格数()) / 取得当前资料框格数();
        var 目标索引 = 取得当前需要资料框的目标索引();
        return 顺序 >= 0 && 顺序 < 目标索引.Length ? 目标索引[顺序] : -1;
    }

    private int[] 取得当前需要资料框的目标索引()
    {
        if (当前战斗表现事件 is not { } 事件)
        {
            return [];
        }

        return 计算战斗表现资料目标索引(事件);
    }

    internal static int[] 计算战斗表现资料目标索引(战斗表现事件状态 事件)
    {
        ArgumentNullException.ThrowIfNull(事件);

        if (事件.类型 is 战斗表现事件类型.战场动作 or 战斗表现事件类型.退场)
        {
            return [];
        }

        if (是新版职业绝技表现(事件))
        {
            // 职业绝技的目标在效果阶段自行逐个提交；0x450986只对施术者调用一次。
            // 资料快照刻意位于扣SP之前，SP下降不能伪装成目标资料变化。
            return 事件.职业绝技应显示施术者资料 == true
                ? [战场界面画面工厂.攻击者资料目标索引]
                : [];
        }

        var 全部 = new[] { (原目标: 事件.目标, 结算后: 事件.目标结算后) }
            .Concat((事件.副目标 ?? []).Select(项 => (项.目标, 项.目标结算后)))
            .Select((项, 索引) => (项, 索引));
        var 目标资料 = 事件.类型 != 战斗表现事件类型.普通物理
            ? 全部
                .Where(项 => 战场界面画面工厂.存在资料变化(项.项.Item1, 项.项.Item2))
                .Select(项 => 项.索引)
                .ToArray()
            : 全部.Select(项 => 项.索引).ToArray();
        var 应追加攻击者 = 事件.类型 == 战斗表现事件类型.普通物理
            || (事件.类型 == 战斗表现事件类型.绝技 && 事件.是职业绝技);
        var 攻击者已在目标表 = 事件.目标.记录号 == 事件.攻击者.记录号
            || (事件.副目标 ?? []).Any(项 => 项.目标.记录号 == 事件.攻击者.记录号);
        if (应追加攻击者
            && !攻击者已在目标表
            && 事件.攻击者结算后 is { } 攻击者结算后
            && 战场界面画面工厂.存在资料变化(事件.攻击者, 攻击者结算后))
        {
            return [.. 目标资料, 战场界面画面工厂.攻击者资料目标索引];
        }
        return 目标资料;
    }

    private int[] 取得当前显示副目标伤害索引()
    {
        var 数量 = 当前战斗表现事件?.副目标?.Count ?? 0;
        if (数量 == 0)
        {
            return [];
        }

        var 额外格 = 取得当前重击额外格数();
        var 恢复开始格 = 33 + 额外格 + 数量 * 4;
        return Enumerable.Range(0, 数量)
            .Where(索引 => 当前战斗表现帧 >= 26 + 额外格 + 索引 * 4
                && 当前战斗表现帧 < 恢复开始格 + 索引 * 4)
            .ToArray();
    }

    private int? 取得当前受击反应记录号()
    {
        if (当前战斗表现事件 is not { 类型: 战斗表现事件类型.普通物理 } 事件)
        {
            return null;
        }
        var 命中基准格 = 取得当前命中基准格();
        return 当前战斗表现帧 == 命中基准格 + 1
            || 当前战斗表现帧 == 命中基准格 + 2
                ? 事件.目标.记录号
                : null;
    }

    private void 完成战斗表现()
    {
        战斗表现队列 = [];
        战斗表现位置 = 0;
        战斗表现刷新签名 = "";
        战场人物纹理签名 = "";
        清除战斗效果纹理();
        if (当前游戏 is null)
        {
            战斗表现批次状态机.取消();
            return;
        }

        if (State5瞬态表现正在播放)
        {
            var 事务 = State5扫描事务
                ?? throw new InvalidOperationException("state5瞬态播放器缺少扫描事务。");
            var State5规则真相 = 战斗表现最终状态
                ?? throw new InvalidOperationException("state5瞬态播放器缺少候选规则真相。");
            确认State5瞬态表现(
                事务.BarrierRef,
                离场表现屏障确认方式.已播放,
                事务.完整身份表);
            战斗表现最终状态 = null;
            当前游戏.替换(State5规则真相);
            if (剧本结果 is not null)
            {
                剧本结果 = 剧本结果 with { 状态 = State5规则真相 };
            }
            本次无画面宿主消费表现批次 = true;
            刷新战场画面();
            return;
        }

        var 规则真相 = 战斗表现最终状态 ?? 当前游戏.当前状态;
        var 批次完成 = 战斗表现屏障接口.完成已播放普通批次(
            S战场派发器
                ?? throw new InvalidOperationException("S战场派发器没有初始化。"),
            战斗表现批次状态机,
            规则真相);
        登记本次P1轨迹(批次完成);
        var 是离场分批 = 批次完成.本次消费批次?.普通批次类型
            != 战斗表现批次类型.普通FIFO;
        var 状态 = 批次完成.可保存规则状态;
        if (批次完成.剧本结果 is not null)
        {
            剧本结果 = 批次完成.剧本结果;
        }
        else if (剧本结果 is not null)
        {
            剧本结果 = 剧本结果 with { 状态 = 状态 };
        }
        战斗表现最终状态 = null;
        当前游戏.替换(状态);
        if (!是离场分批
            && 剧本结果 is not null
            && 剧本结果.状态.战场.表现事件.Count > 0)
        {
            // 核心可能已经在同一动作里进入文字、战场或其他等待。所有这些
            // 结果都持有播放前的队列；播完后必须把已消费状态写回，否则
            // 下一次继续S事件会把刚播过的攻击/退场表现重新带回来。
            剧本结果 = 剧本结果 with { 状态 = 状态 };
        }
        if (配置.验收自动完整路线)
        {
            自动路线完成战斗演出次数 += 1;
            记录自动路线步骤(
                $"完成战斗演出{自动路线完成战斗演出次数}，当前{状态.战场.S剧本文件}");
            检查剧情推进停止点();
        }
        // 完整播放和快跳共用同一门：本次已提交普通批次，必须在这里结束
        // 宿主原子步。后续规则只允许下一次更新从可保存状态交给协调器。

        刷新战场画面();
    }

    private void 提交当前战斗表现结果()
    {
        if (当前游戏 is null || 当前战斗表现事件 is not { } 事件)
        {
            return;
        }

        var 状态 = 当前游戏.当前状态;
        var 单位 = 状态.战场.单位.ToList();
        写入显示单位(单位, 事件.目标结算后);
        foreach (var 副目标 in 事件.副目标 ?? [])
        {
            写入显示单位(单位, 副目标.目标结算后);
        }
        if (事件.攻击者结算后 is not null)
        {
            写入显示单位(单位, 事件.攻击者结算后);
        }
        当前游戏.替换(状态 with
        {
            战场 = 状态.战场 with { 单位 = 单位 },
        });
    }

    private void 提交已经播完资料框的目标()
    {
        if (当前游戏 is null || 当前战斗表现事件 is not { } 事件)
        {
            return;
        }

        var 资料目标索引 = 取得当前需要资料框的目标索引();
        var 已完成数 = 当前战斗表现帧 < 取得当前攻击阶段格数()
            ? 0
            : Math.Min(
                资料目标索引.Length,
                (当前战斗表现帧 - 取得当前攻击阶段格数()) / 取得当前资料框格数());
        if (已完成数 <= 战斗表现已提交资料目标数)
        {
            return;
        }

        var 状态 = 当前游戏.当前状态;
        var 单位 = 状态.战场.单位.ToList();
        while (战斗表现已提交资料目标数 < 已完成数)
        {
            var 索引 = 资料目标索引[战斗表现已提交资料目标数];
            var 结算后 = 索引 == 战场界面画面工厂.攻击者资料目标索引
                ? 是新版职业绝技表现(事件)
                    ? 事件.职业绝技施术者资料结算后 ?? 事件.攻击者
                    : 事件.攻击者结算后!
                : 索引 == 0
                ? 事件.目标结算后
                : 事件.副目标![索引 - 1].目标结算后;
            写入显示单位(单位, 结算后);
            战斗表现已提交资料目标数 += 1;
        }
        当前游戏.替换(状态 with
        {
            战场 = 状态.战场 with { 单位 = 单位 },
        });
    }

    private void 执行当前职业绝技格内操作(战斗表现事件状态 事件)
    {
        if (当前游戏 is null || !是新版职业绝技表现(事件))
        {
            return;
        }

        var 时间线 = 资源库 is null
            ? throw new InvalidOperationException("没有模组资源，不能执行职业绝技表现计划。")
            : 观察职业绝技表现时间线(事件, 资源库);
        foreach (var 操作 in 时间线.操作
                     .Where(项 => 项.格数 == 当前战斗表现帧)
                     .OrderBy(项 => 项.格内顺序))
        {
            switch (操作.类型)
            {
                case 职业绝技表现操作类型.提交方向2:
                {
                    var 状态 = 当前游戏.当前状态;
                    var 单位 = 状态.战场.单位.ToList();
                    写入显示单位(单位, 事件.攻击者 with { 朝向 = 2, 在场 = true, 隐藏 = false });
                    当前游戏.替换(状态 with { 战场 = 状态.战场 with { 单位 = 单位 } });
                    break;
                }
                case 职业绝技表现操作类型.提交效果:
                {
                    if (事件.职业绝技目标效果 is not { } 实际目标
                        || 职业绝技已提交目标数 >= 实际目标.Count)
                    {
                        break;
                    }
                    var 记录号 = 操作.目标记录号
                        ?? throw new InvalidDataException("职业绝技效果提交操作缺少目标记录号。");
                    if (实际目标[职业绝技已提交目标数].目标记录号 != 记录号)
                    {
                        throw new InvalidDataException("职业绝技效果提交顺序与事件目标表不一致。");
                    }
                    var 状态 = 当前游戏.当前状态;
                    var 单位 = 状态.战场.单位.ToList();
                    写入显示单位(单位, 取得职业绝技实际目标结算后(事件, 记录号));
                    当前游戏.替换(状态 with { 战场 = 状态.战场 with { 单位 = 单位 } });
                    职业绝技已提交目标数 += 1;
                    break;
                }
                case 职业绝技表现操作类型.播放SE6:
                case 职业绝技表现操作类型.播放SE7:
                case 职业绝技表现操作类型.播放SE124:
                {
                    var 去重键 = checked(-10000 - 操作.格数 * 32 - 操作.格内顺序);
                    if (!战斗表现已播副目标音效.Add(去重键))
                    {
                        break;
                    }
                    if (音频?.包含音效(操作.音效号) == true)
                    {
                        音频.播放音效(
                            操作.音效号,
                            音效播放模式.单次,
                            音量: 当前游戏.当前状态.音频.音效音量);
                    }
                    break;
                }
                case 职业绝技表现操作类型.刷新转向精灵:
                case 职业绝技表现操作类型.刷新普通精灵:
                {
                    var 去重键 = checked(-20000 - 操作.格数 * 32 - 操作.格内顺序);
                    if (战斗表现已播副目标音效.Add(去重键))
                    {
                        战场人物纹理签名 = "";
                        刷新战场画面();
                    }
                    break;
                }
            }
        }
    }

    private static 战场单位状态 取得职业绝技实际目标结算后(战斗表现事件状态 事件, int 记录号) =>
        事件.职业绝技目标效果?
            .Single(项 => 项.目标记录号 == 记录号)
            .效果结算后
        ?? 取得职业绝技实际目标(事件, 记录号);

    private void 提交当前战斗表现起点()
    {
        if (当前游戏 is null || 当前战斗表现事件 is not { } 事件)
        {
            return;
        }

        var 状态 = 当前游戏.当前状态;
        var 单位 = 状态.战场.单位.ToList();
        写入显示单位(单位, 事件.攻击者 with { 在场 = true, 隐藏 = false });
        写入显示单位(单位, 事件.目标 with { 在场 = true, 隐藏 = false });
        foreach (var 副目标 in 事件.副目标 ?? [])
        {
            写入显示单位(单位, 副目标.目标 with { 在场 = true, 隐藏 = false });
        }
        当前游戏.替换(状态 with
        {
            战场 = 状态.战场 with { 单位 = 单位 },
        });
    }

    private void 播放当前战斗表现音效()
    {
        if (当前战斗表现事件 is not { } 事件 || 音频 is null)
        {
            return;
        }

        if (!战斗表现已播攻击音效 && 当前战斗表现帧 >= 2)
        {
            战斗表现已播攻击音效 = true;
            if (事件.攻击音效号 >= 0 && 音频.包含音效(事件.攻击音效号))
            {
                音频.播放音效(
                    事件.攻击音效号,
                    音效播放模式.单次,
                    音量: 当前游戏?.当前状态.音频.音效音量 ?? 1);
            }
        }

        if (!战斗表现已播重击蓄力音效
            && 事件.重击
            && 当前战斗表现帧 >= 9)
        {
            战斗表现已播重击蓄力音效 = true;
            if (音频.包含音效(33))
            {
                音频.播放音效(
                    33,
                    音效播放模式.单次,
                    音量: 当前游戏?.当前状态.音频.音效音量 ?? 1);
            }
        }

        if (!战斗表现已播命中音效
            && 当前战斗表现帧 >= 取得当前命中基准格() + 1)
        {
            战斗表现已播命中音效 = true;
            if (事件.命中音效号 >= 0 && 音频.包含音效(事件.命中音效号))
            {
                音频.播放音效(
                    事件.命中音效号,
                    音效播放模式.单次,
                音量: 当前游戏?.当前状态.音频.音效音量 ?? 1);
            }
        }

        var 副目标 = 事件.副目标 ?? [];
        var 额外格 = 取得当前重击额外格数();
        for (var i = 0; i < 副目标.Count; i += 1)
        {
            if (当前战斗表现帧 < 26 + 额外格 + i * 4
                || !战斗表现已播副目标音效.Add(i))
            {
                continue;
            }

            var 音效号 = 副目标[i].命中音效号;
            if (音效号 >= 0 && 音频.包含音效(音效号))
            {
                音频.播放音效(
                    音效号,
                    音效播放模式.单次,
                    音量: 当前游戏?.当前状态.音频.音效音量 ?? 1);
            }
        }
    }

    private void 播放当前绝技表现音效()
    {
        if (当前战斗表现事件 is not { 类型: 战斗表现事件类型.绝技 } 事件 || 音频 is null)
        {
            return;
        }

        if (是新版职业绝技表现(事件))
        {
            // 新职业绝技的SE6/SE7/SE124已由正式格内操作计划消费。
            return;
        }

        var 施术格数 = Math.Max(0, 事件.绝技施术格数);
        foreach (var (格数, 键) in new[] { (0, -100), (8, -101) })
        {
            if (当前战斗表现帧 < 格数
                || 当前战斗表现帧 >= 施术格数
                || !战斗表现已播副目标音效.Add(键)
                || !音频.包含音效(7))
            {
                continue;
            }
            // 原版动作7把UNIT_ATK四帧播放两轮，每轮开始播放SE7。
            音频.播放音效(
                7,
                音效播放模式.单次,
                音量: 当前游戏?.当前状态.音频.音效音量 ?? 1);
        }

        if (!战斗表现已播攻击音效 && 当前战斗表现帧 >= 施术格数)
        {
            战斗表现已播攻击音效 = true;
            if (事件.攻击音效号 >= 0 && 音频.包含音效(事件.攻击音效号))
            {
                音频.播放音效(
                    事件.攻击音效号,
                    音效播放模式.单次,
                    音量: 当前游戏?.当前状态.音频.音效音量 ?? 1);
            }
        }

    }

    private void 播放当前物品表现音效()
    {
        if (当前战斗表现事件?.类型 != 战斗表现事件类型.物品 || 音频 is null)
        {
            return;
        }

        if (!战斗表现已播攻击音效 && 当前战斗表现帧 >= 5)
        {
            战斗表现已播攻击音效 = true;
            if (音频.包含音效(41))
            {
                音频.播放音效(
                    41,
                    音效播放模式.单次,
                    音量: 当前游戏?.当前状态.音频.音效音量 ?? 1);
            }
        }

        if (取得当前物品类型() != 84)
        {
            return;
        }

        foreach (var (格数, 音效号, 键) in new[] { (49, 33, -300), (65, 12, -301) })
        {
            if (当前战斗表现帧 >= 格数
                && 战斗表现已播副目标音效.Add(键)
                && 音频.包含音效(音效号))
            {
                音频.播放音效(
                    音效号,
                    音效播放模式.单次,
                    音量: 当前游戏?.当前状态.音频.音效音量 ?? 1);
            }
        }
    }

    private int 取得当前物品类型()
    {
        if (资源库 is null
            || 当前战斗表现事件 is not { 类型: 战斗表现事件类型.物品 } 事件
            || 事件.物品号 < 0
            || 事件.物品号 >= 资源库.模组包.物品.Count)
        {
            return -1;
        }

        return 资源库.模组包.物品[事件.物品号].类型;
    }

    private int 取得当前物品后续动画值()
    {
        return 物品公共动画表现规则.取得后续动画值(取得当前物品类型());
    }

    private 战斗表现阶段提示? 取得当前战斗表现阶段提示()
    {
        var 全部提示 = 建立当前战斗表现阶段提示();
        return 战斗表现阶段提示位置 >= 0 && 战斗表现阶段提示位置 < 全部提示.Count
            ? 全部提示[战斗表现阶段提示位置]
            : null;
    }

    private static int 取得升级前置动作总格数(升级前置动作 动作) => 动作 switch
    {
        升级前置动作.招式施术 => 1,
        升级前置动作.人物升级 => 18,
        升级前置动作.武器升级 => 26,
        升级前置动作.护具升级 => 12,
        _ => 0,
    };

    private 升级前置动作显示状态? 取得当前升级前置动作显示()
    {
        if (战斗表现阶段提示动作格数 <= 0
            || 取得当前战斗表现阶段提示() is not { } 提示)
        {
            return null;
        }

        if (战斗表现阶段提示正在等待 && 提示.前置动作 != 升级前置动作.招式施术)
        {
            return null;
        }

        var 局部格 = 战斗表现阶段提示动作格数 - 1;
        return 提示.前置动作 switch
        {
            升级前置动作.招式施术 => new 升级前置动作显示状态(
                提示.显示.战场记录号,
                null,
                0),
            升级前置动作.人物升级 => new 升级前置动作显示状态(
                提示.显示.战场记录号,
                取得指定脚本移动原始帧(11, 局部格),
                -1),
            升级前置动作.武器升级 when 局部格 < 10 => new 升级前置动作显示状态(
                提示.显示.战场记录号,
                取得指定脚本移动原始帧(12, 局部格),
                -1),
            升级前置动作.武器升级 => new 升级前置动作显示状态(
                提示.显示.战场记录号,
                null,
                ((局部格 - 10) / 2) % 4),
            升级前置动作.护具升级 when 局部格 < 10 => new 升级前置动作显示状态(
                提示.显示.战场记录号,
                取得指定脚本移动原始帧(12, 局部格),
                -1),
            升级前置动作.护具升级 => new 升级前置动作显示状态(
                提示.显示.战场记录号,
                null,
                -1),
            _ => null,
        };
    }

    private List<战斗表现阶段提示> 建立当前战斗表现阶段提示()
    {
        if (资源库 is null || 当前战斗表现事件 is not { } 事件)
        {
            return [];
        }

        var 结果 = new List<战斗表现阶段提示>();
        if (事件.类型 == 战斗表现事件类型.招式
            && 事件.招式号 >= 0
            && 事件.招式号 < 资源库.模组包.DATA.招式.Count)
        {
            // 0x4218D6：先显示UNIT_ATK施术姿势，播放SE39，再用
            // 0x42F699(mode=2, "%s")显示招式原名并等待确认，然后才进入Meff/Mcall。
            结果.Add(new 战斗表现阶段提示(
                0,
                new 战斗阻塞提示显示状态(
                    资源库.模组包.DATA.招式[事件.招式号].名称,
                    事件.攻击者.静态人物号,
                    false,
                    战斗阻塞提示类型.招式名称,
                    战场记录号: 事件.攻击者.记录号),
                升级前置动作.招式施术));
        }
        if (是新版职业绝技表现(事件))
        {
            结果.Add(new 战斗表现阶段提示(
                取得职业绝技公共前缀格数(事件),
                new 战斗阻塞提示显示状态(
                    取得职业绝技名称(事件.绝技号),
                    事件.攻击者.静态人物号,
                    false,
                    战斗阻塞提示类型.招式名称,
                    战场记录号: 事件.攻击者.记录号)));
        }
        if (事件.战斗台词 is { Length: > 0 } 战斗台词)
        {
            结果.Add(new 战斗表现阶段提示(
                0,
                new 战斗阻塞提示显示状态(
                    战斗台词,
                    事件.攻击者.静态人物号,
                    true,
                    战场记录号: 事件.攻击者.记录号,
                    说话人物坐标: 事件.攻击者.坐标,
                    头像在左: 取得当前战斗台词头像方向(事件))));
        }

        if (事件.类型 == 战斗表现事件类型.物品 && 取得当前物品类型() == 84)
        {
            var 人物号 = 事件.目标.静态人物号;
            var 姓名 = 取得战场人物名称(人物号);
            var 职业名 = 战场界面画面工厂.取得当前版本职业名称(事件.目标结算后.职业号);
            结果.Add(new 战斗表现阶段提示(
                取得当前攻击阶段格数(),
                new 战斗阻塞提示显示状态(
                    $"{姓名}的兵种提升为{职业名}！",
                    人物号,
                    false,
                    战斗阻塞提示类型.原版模式2公告,
                    战场记录号: 事件.目标.记录号)));
        }

        var 资料顺序 = 取得当前需要资料框的目标索引();
        for (var 顺序位置 = 0; 顺序位置 < 资料顺序.Length; 顺序位置 += 1)
        {
            var 资料索引 = 资料顺序[顺序位置];
            var (原单位, 新单位) = 取得战斗表现资料单位(事件, 资料索引);
            var 开始格 = checked(
                取得当前攻击阶段格数()
                + (顺序位置 + 1) * 取得当前资料框格数());
            添加人物升级提示(结果, 开始格, 原单位, 新单位);
            添加装备升级提示(结果, 开始格, 原单位, 新单位, true);
            添加装备升级提示(结果, 开始格, 原单位, 新单位, false);
        }
        return 结果;
    }

    private static string 取得职业绝技名称(int 绝技号) => 绝技号 switch
    {
        1 => "重生",
        2 => "仁政",
        3 => "扫荡",
        4 => "机略",
        5 => "鼓舞",
        6 => "鬼谋",
        7 => "辅佐",
        8 => "精妙",
        9 => "乐奏",
        _ => throw new InvalidDataException($"职业绝技{绝技号}没有mode2名称。"),
    };

    private bool 取得当前战斗台词头像方向(战斗表现事件状态 事件)
    {
        if (战斗台词布局事件位置 == 战斗表现位置)
        {
            return 当前战斗台词头像在左;
        }

        var 人物号 = 事件.攻击者.静态人物号;
        // 0x42D679：说话人物改变时翻转左右；0x42D6A4：0号人物固定在左侧。
        if (人物号 == 0)
        {
            战斗台词头像在左 = true;
        }
        else if (战斗台词上次人物号 != 人物号)
        {
            战斗台词头像在左 = !战斗台词头像在左;
        }
        战斗台词上次人物号 = 人物号;
        当前战斗台词头像在左 = 战斗台词头像在左;
        战斗台词布局事件位置 = 战斗表现位置;
        return 当前战斗台词头像在左;
    }

    private void 添加人物升级提示(
        List<战斗表现阶段提示> 结果,
        int 开始格,
        战场单位状态 原单位,
        战场单位状态 新单位)
    {
        if (新单位.等级 <= 原单位.等级)
        {
            return;
        }

        var 人物名称 = 取得战场人物名称(新单位.静态人物号);
        for (var 等级 = 原单位.等级 + 1; 等级 <= 新单位.等级; 等级 += 1)
        {
            结果.Add(new 战斗表现阶段提示(
                开始格,
                new 战斗阻塞提示显示状态(
                    $"{人物名称}升为{等级}级\n\n",
                    新单位.静态人物号,
                    false,
                    战斗阻塞提示类型.人物升级,
                    战场记录号: 新单位.记录号),
                升级前置动作.人物升级));
        }
    }

    private static (战场单位状态 原单位, 战场单位状态 新单位) 取得战斗表现资料单位(
        战斗表现事件状态 事件,
        int 资料索引)
    {
        if (资料索引 == 战场界面画面工厂.攻击者资料目标索引)
        {
            if (是新版职业绝技表现(事件))
            {
                var 效果后基线 = 事件.职业绝技目标效果?.FirstOrDefault(
                    项 => 项.目标记录号 == 事件.攻击者.记录号)?.效果结算后
                    ?? 事件.攻击者;
                return (
                    效果后基线,
                    事件.职业绝技施术者资料结算后 ?? 效果后基线);
            }
            return (事件.攻击者, 事件.攻击者结算后 ?? 事件.攻击者);
        }
        if (资料索引 == 0)
        {
            return (事件.目标, 事件.目标结算后);
        }
        var 副目标 = 事件.副目标![资料索引 - 1];
        return (副目标.目标, 副目标.目标结算后);
    }

    private void 添加装备升级提示(
        List<战斗表现阶段提示> 结果,
        int 开始格,
        战场单位状态 原单位,
        战场单位状态 新单位,
        bool 是武器)
    {
        if (资源库 is null)
        {
            return;
        }

        var 物品号 = 是武器 ? 新单位.武器号 : 新单位.防具号;
        var 原等级 = Math.Max(1, 是武器 ? 原单位.武器等级 : 原单位.防具等级);
        var 新等级 = 是武器 ? 新单位.武器等级 : 新单位.防具等级;
        if (物品号 < 0
            || 物品号 >= 资源库.模组包.物品.Count
            || 新等级 <= 原等级)
        {
            return;
        }

        var 物品 = 资源库.模组包.物品[物品号];
        var 每级成长 = 物品.升级成长 == byte.MaxValue ? 0 : 物品.升级成长;
        var 人物名称 = 取得战场人物名称(新单位.静态人物号);
        for (var 等级 = 原等级 + 1; 等级 <= 新等级; 等级 += 1)
        {
            var 原能力 = checked(物品.初始能力 + Math.Max(0, 等级 - 2) * 每级成长);
            var 新能力 = checked(物品.初始能力 + Math.Max(0, 等级 - 1) * 每级成长);
            var 能力变化 = new List<装备升级能力变化显示状态>
            {
                new(是武器 ? "外功" : "防御", 原能力, 新能力),
            };
            // 0x4087E6：装备效果类别10（原始效果号0xFE）的武器同时显示外功和内功。
            if (是武器 && (物品.类型参数 == 0xFE || 物品.类型 == 0xFE))
            {
                能力变化.Add(new 装备升级能力变化显示状态("内功", 原能力, 新能力));
            }
            var 显示 = new 装备升级提示显示状态(
                物品号,
                物品.图标号,
                物品.名称,
                人物名称,
                等级,
                能力变化);
            结果.Add(new 战斗表现阶段提示(
                开始格,
                new 战斗阻塞提示显示状态(
                    是武器 ? "武器等级上升！" : "护具等级上升！",
                    新单位.静态人物号,
                    false,
                    战斗阻塞提示类型.装备升级公告,
                    战场记录号: 新单位.记录号),
                是武器 ? 升级前置动作.武器升级 : 升级前置动作.护具升级));
            结果.Add(new 战斗表现阶段提示(
                开始格,
                new 战斗阻塞提示显示状态(
                    $"{物品.名称}升到Lv {等级}",
                    新单位.静态人物号,
                    false,
                    战斗阻塞提示类型.装备升级,
                    显示,
                    新单位.记录号)));
        }
    }

    private string 取得战场人物名称(int 人物号) =>
        资源库 is not null && 人物号 >= 0 && 人物号 < 资源库.模组包.DATA.人物.Count
            ? 资源库.模组包.DATA.人物[人物号].姓名
            : $"人物{人物号}";

    private 战斗阻塞提示显示状态? 建立当前战斗阻塞提示显示()
    {
        if (!战斗表现阶段提示正在等待
            || 取得当前战斗表现阶段提示() is not { } 提示)
        {
            return null;
        }
        return 提示.显示;
    }

    private void 播放当前剧本战场表现音效()
    {
        if (音频 is null || 当前战斗表现事件 is not { } 事件)
        {
            return;
        }

        var 音效号 = -1;
        if (事件.类型 == 战斗表现事件类型.战场动作)
        {
            var 动作开始格 = 取得脚本动作前延迟格数(事件);
            var 局部格 = 当前战斗表现帧 - 动作开始格;
            var 声音 = 事件.战场动作号 switch
            {
                >= 1 and <= 5 or 9 or 10 => 8,
                6 or 7 => 7,
                8 => 6,
                _ => -1,
            };
            var 第二次声音格 = 事件.战场动作号 switch
            {
                7 => 8,
                8 => 16,
                _ => -1,
            };
            if (声音 >= 0
                && 局部格 >= 0
                && 战斗表现已播副目标音效.Add(-200))
            {
                音效号 = 声音;
            }
            if (声音 >= 0
                && 第二次声音格 >= 0
                && 局部格 >= 第二次声音格
                && 战斗表现已播副目标音效.Add(-201))
            {
                音效号 = 声音;
            }
        }
        else if (事件.类型 == 战斗表现事件类型.退场
                 && !事件.使用消失退场表现
                 && !事件.使用死亡退场表现
                 && !战斗表现已播攻击音效)
        {
            // 原版0x441744的撤退闪烁开始时使用SE16。
            音效号 = 16;
            战斗表现已播攻击音效 = true;
        }
        else if (事件.类型 == 战斗表现事件类型.退场
                 && 事件.使用死亡退场表现
                 && 当前战斗表现帧 >= 36
                 && !战斗表现已播攻击音效)
        {
            // 原版完成36格抖动后使用SE22，再进入变暗和消散。
            音效号 = 22;
            战斗表现已播攻击音效 = true;
        }

        if (音效号 >= 0 && 音频.包含音效(音效号))
        {
            音频.播放音效(
                音效号,
                音效播放模式.单次,
                音量: 当前游戏?.当前状态.音频.音效音量 ?? 1);
        }
    }

    private bool 当前退场单位可见(int 记录号)
    {
        if (当前战斗表现事件 is not
            {
                类型: 战斗表现事件类型.退场,
            } 事件
            || 事件.攻击者.记录号 != 记录号)
        {
            return true;
        }

        if (事件.使用死亡退场表现)
        {
            if (当前战斗表现帧 < 24)
            {
                return 当前战斗表现帧 % 6 >= 3;
            }
            if (当前战斗表现帧 < 36)
            {
                return 当前战斗表现帧 % 2 == 1;
            }
            return true;
        }

        if (事件.使用消失退场表现)
        {
            return false;
        }

        // 0x4419B6模式0先把人物从格子移除3格，再放回3格，共两轮。
        return 当前战斗表现帧 % 6 >= 3;
    }

    private Color 取得当前退场颜色()
    {
        if (当前战斗表现事件 is not
            {
                类型: 战斗表现事件类型.退场,
                使用死亡退场表现: true,
            })
        {
            return Color.White;
        }

        return 死亡退场表现规则.计算交叉混合颜色(当前战斗表现帧);
    }

    private (int X, int Y) 取得当前脚本动作偏移(int 记录号, int 格高)
    {
        if (当前战斗表现事件 is not
            {
                类型: 战斗表现事件类型.战场动作,
                战场动作号: 10,
            } 事件
            || 事件.攻击者.记录号 != 记录号)
        {
            return (0, 0);
        }

        var 局部格 = 当前战斗表现帧 - 取得脚本动作前延迟格数(事件);
        // “晕倒”先显示2格，再把同一帧向上移4像素显示3格，最后恢复原位。
        return 局部格 is >= 2 and < 5
            ? (0, -Math.Max(1, 格高 * 4 / 48))
            : (0, 0);
    }

    private int 取得当前绝技变色号() =>
        当前战斗表现事件 is { 类型: 战斗表现事件类型.绝技 } 事件
        && !是新版职业绝技表现(事件)
        && 当前战斗表现帧 >= 事件.绝技施术格数
        && 当前战斗表现帧 < 取得当前攻击阶段格数()
            ? 事件.绝技目标变色色号
            : -1;

    private bool 当前单位是绝技受效目标(int 记录号)
    {
        if (取得当前绝技变色号() < 0 || 当前战斗表现事件 is not { } 事件)
        {
            return false;
        }

        return 事件.目标.记录号 == 记录号
            || (事件.副目标 ?? []).Any(项 => 项.目标.记录号 == 记录号);
    }

    private int 取得当前攻击者加亮值()
    {
        if (当前战斗表现事件?.重击 != true
            || 当前战斗表现帧 is < 9 or > 14)
        {
            return 0;
        }

        // 0x004238DA对同一张临时攻击图依次加1、1、2、2、3、3。
        return 当前战斗表现帧 switch
        {
            9 => 1,
            10 => 2,
            11 => 4,
            12 => 6,
            13 => 9,
            _ => 12,
        };
    }

    private int 取得当前目标变色类型()
    {
        if (当前战斗表现事件 is not { 类型: 战斗表现事件类型.普通物理 } 事件
            || 事件.HP伤害 <= 0 && 事件.MP伤害 <= 0)
        {
            return 0;
        }

        var 局部格 = 当前战斗表现帧 - 取得当前命中基准格();
        return 局部格 switch
        {
            1 => 1,
            2 when 事件.重击 => 2,
            2 => 1,
            _ => 0,
        };
    }

    private int 取得当前攻击图片帧()
    {
        if (!战斗表现正在播放)
        {
            return -1;
        }

        if (当前战斗表现事件 is { 类型: 战斗表现事件类型.绝技 } 绝技)
        {
            var 动作格数 = 取得职业绝技公共前缀格数(绝技);
            return 当前战斗表现帧 < Math.Min(16, 动作格数)
                ? (当前战斗表现帧 / 2) % 4
                : -1;
        }

        if (当前战斗表现事件 is { 类型: 战斗表现事件类型.战场动作, 战场动作号: 5 } 动作预备)
        {
            return 当前战斗表现帧 >= 取得脚本动作前延迟格数(动作预备) ? 0 : -1;
        }

        if (当前战斗表现事件 is { 类型: 战斗表现事件类型.战场动作, 战场动作号: 6 } 战场攻击)
        {
            var 局部格 = 当前战斗表现帧 - 取得脚本动作前延迟格数(战场攻击);
            return 局部格 is >= 0 and < 4 ? 局部格 : -1;
        }

        if (当前战斗表现事件 is { 类型: 战斗表现事件类型.战场动作, 战场动作号: 7 } 二次攻击)
        {
            var 局部格 = 当前战斗表现帧 - 取得脚本动作前延迟格数(二次攻击);
            return 局部格 is >= 0 and < 16 ? (局部格 / 2) % 4 : -1;
        }

        if (当前战斗表现事件?.类型 != 战斗表现事件类型.普通物理)
        {
            return -1;
        }

        var 帧 = 当前战斗表现帧;
        var 命中基准格 = 取得当前命中基准格();
        var 恢复开始格 = 取得当前恢复开始格();
        if (帧 < 2 || 帧 >= 恢复开始格)
        {
            return -1;
        }

        if (帧 < 8)
        {
            return 0;
        }

        if (帧 < 命中基准格)
        {
            return 1;
        }

        return 帧 == 命中基准格 ? 2 : 3;
    }

    private (int X, int Y) 取得当前目标位移(int 格宽, int 格高)
    {
        var 事件 = 当前战斗表现事件;
        if (事件 is null
            || 事件.类型 != 战斗表现事件类型.普通物理
            || 当前战斗表现帧 != 取得当前命中基准格() + 1
                && 当前战斗表现帧 != 取得当前命中基准格() + 2
            || 事件.攻击音效号 is not (32 or 34 or 37))
        {
            return (0, 0);
        }

        var 原版位移 = 事件.HP伤害 <= 0 && 事件.MP伤害 <= 0 || 事件.重击 ? 8 : 4;
        var 横向像素 = Math.Max(1, 格宽 * 原版位移 / 48);
        var 纵向像素 = Math.Max(1, 格高 * 原版位移 / 48);
        // 0x00403D85按目标朝向把远离攻击者的位移写入+0x60C/+0x610。
        return (((事件.目标.朝向 % 4) + 4) % 4) switch
        {
            0 => (0, 纵向像素),
            1 => (-横向像素, 0),
            2 => (0, -纵向像素),
            _ => (横向像素, 0),
        };
    }

    private bool 显示当前伤害数字() =>
        战斗表现正在播放
        && 当前战斗表现事件?.类型 == 战斗表现事件类型.普通物理
        && 当前战斗表现帧 >= 25 + 取得当前重击额外格数()
        && 当前战斗表现帧 < 取得当前恢复开始格()
        && 当前战斗表现事件 is { HP伤害: > 0 } or { MP伤害: > 0 };

    private int 取得人物资料变化步()
    {
        if (!战斗表现正在播放 || 当前战斗表现帧 < 取得当前攻击阶段格数())
        {
            return -1;
        }

        var 局部格 = (当前战斗表现帧 - 取得当前攻击阶段格数()) % 取得当前资料框格数();
        return Math.Clamp(局部格, 0, 5);
    }

    private 战场移动显示状态? 取得战场移动显示状态()
    {
        if (使用快速战斗表现
            || 剧本结果?.等待 is not { 类型: 剧本等待类型.R人物移动 } 等待
            || 剧本结果.状态.剧本解释器.等待数据 is not
            {
                战场记录号: int 记录号,
                路径.Count: > 1,
            } 数据
            || 数据.路径位置 >= 数据.路径.Count - 1)
        {
            return null;
        }

        var 起点 = 数据.路径[数据.路径位置];
        var 终点 = 数据.路径[数据.路径位置 + 1];
        var 朝向 = 战场移动表现规则.取得朝向(起点, 终点);
        var 人物帧 = 战场移动表现规则.取得人物帧(朝向, 数据.路径子格像素);
        return new 战场移动显示状态(
            等待.任务ID,
            记录号,
            起点,
            终点,
            朝向,
            数据.路径子格像素,
            人物帧.帧号,
            人物帧.水平翻转);
    }

    private 游戏状态 取得战斗显示状态()
    {
        var 状态 = 当前游戏?.当前状态
            ?? throw new InvalidOperationException("当前没有可以显示的游戏状态。");
        var 移动显示 = 取得战场移动显示状态();
        if (移动显示 is not null)
        {
            var 投影单位 = 状态.战场.单位.ToArray();
            var 位置 = Array.FindIndex(投影单位, 项 => 项.记录号 == 移动显示.战场记录号);
            if (位置 < 0)
            {
                throw new InvalidDataException(
                    $"战场移动表现找不到记录号{移动显示.战场记录号}。");
            }
            投影单位[位置] = 投影单位[位置] with
            {
                坐标 = 移动显示.起点,
                朝向 = 移动显示.朝向,
            };
            状态 = 状态 with { 战场 = 状态.战场 with { 单位 = 投影单位 } };
        }
        if (当前雷具表现事件 is not null
            && 取得当前雷具资料索引() is var 雷具资料索引
            && 雷具资料索引 >= 0)
        {
            var 雷具目标 = 取得当前需要资料框的雷具目标()[雷具资料索引];
            var 雷具变化步 = 取得当前雷具资料变化步();
            var 显示 = 雷具目标.结算前 with
            {
                在场 = true,
                隐藏 = false,
                HP = 雷具目标.结算前.HP
                    + (雷具目标.结算后.HP - 雷具目标.结算前.HP) * 雷具变化步 / 5,
                MP = 雷具目标.结算前.MP
                    + (雷具目标.结算后.MP - 雷具目标.结算前.MP) * 雷具变化步 / 5,
                SP = 雷具目标.结算前.SP
                    + (雷具目标.结算后.SP - 雷具目标.结算前.SP) * 雷具变化步 / 5,
                经验 = 雷具变化步 >= 5 ? 雷具目标.结算后.经验 : 雷具目标.结算前.经验,
                等级 = 雷具变化步 >= 5 ? 雷具目标.结算后.等级 : 雷具目标.结算前.等级,
            };
            var 雷具单位 = 状态.战场.单位.ToList();
            写入显示单位(雷具单位, 显示);
            状态 = 状态 with { 战场 = 状态.战场 with { 单位 = 雷具单位 } };
        }
        var 事件 = 当前战斗表现事件;
        if (事件 is null)
        {
            return 状态;
        }

        var 单位 = 状态.战场.单位.ToList();
        var 变化步 = 取得人物资料变化步();
        var 资料目标索引 = 取得当前资料目标索引();
        var 资料顺序 = 取得当前需要资料框的目标索引();
        var 已完成资料数 = 当前战斗表现帧 < 取得当前攻击阶段格数()
            ? 0
            : Math.Min(
                资料顺序.Length,
                (当前战斗表现帧 - 取得当前攻击阶段格数()) / 取得当前资料框格数());
        var 攻击者资料顺序 = Array.IndexOf(资料顺序, 战场界面画面工厂.攻击者资料目标索引);
        var 攻击者资料结算后 = 是新版职业绝技表现(事件)
            ? 事件.职业绝技施术者资料结算后 ?? 事件.攻击者
            : 事件.攻击者结算后 ?? 事件.攻击者;
        var 攻击者资料结算前 = 是新版职业绝技表现(事件)
            && 事件.职业绝技目标效果?.FirstOrDefault(
                项 => 项.目标记录号 == 事件.攻击者.记录号)?.效果结算后 is { } 施术者效果结算后
                ? 施术者效果结算后
                : 事件.攻击者;
        var 攻击者 = 攻击者资料顺序 >= 0 && 已完成资料数 > 攻击者资料顺序
            ? 攻击者资料结算后
            : 事件.攻击者;
        攻击者 = 攻击者 with { 在场 = true, 隐藏 = false };
        if (资料目标索引 == 战场界面画面工厂.攻击者资料目标索引
            && 变化步 >= 0
            && 攻击者资料结算后 is { } 攻击者结算后)
        {
            if (事件 is { 类型: 战斗表现事件类型.普通物理, 绝技号: 20 })
            {
                // 原版吸血绝技的资料框只显示HP恢复，SP在整段绝技结束后提交。
                攻击者 = 攻击者 with
                {
                    HP = 事件.攻击者.HP
                        + (攻击者结算后.HP - 事件.攻击者.HP) * 变化步 / 5,
                };
            }
            else if (是新版职业绝技表现(事件))
            {
                攻击者 = 攻击者 with
                {
                    HP = 攻击者资料结算前.HP
                        + (攻击者结算后.HP - 攻击者资料结算前.HP) * 变化步 / 5,
                    MP = 攻击者资料结算前.MP
                        + (攻击者结算后.MP - 攻击者资料结算前.MP) * 变化步 / 5,
                    SP = 攻击者资料结算前.SP,
                    经验 = 变化步 >= 5 ? 攻击者结算后.经验 : 攻击者资料结算前.经验,
                    等级 = 变化步 >= 5 ? 攻击者结算后.等级 : 攻击者资料结算前.等级,
                    武器等级 = 变化步 >= 5 ? 攻击者结算后.武器等级 : 攻击者资料结算前.武器等级,
                    武器经验 = 变化步 >= 5 ? 攻击者结算后.武器经验 : 攻击者资料结算前.武器经验,
                    防具等级 = 变化步 >= 5 ? 攻击者结算后.防具等级 : 攻击者资料结算前.防具等级,
                    防具经验 = 变化步 >= 5 ? 攻击者结算后.防具经验 : 攻击者资料结算前.防具经验,
                };
            }
            else
            {
                攻击者 = 攻击者 with
                {
                    HP = 事件.攻击者.HP
                        + (攻击者结算后.HP - 事件.攻击者.HP) * 变化步 / 5,
                    MP = 事件.攻击者.MP
                        + (攻击者结算后.MP - 事件.攻击者.MP) * 变化步 / 5,
                    SP = 事件.攻击者.SP
                        + (攻击者结算后.SP - 事件.攻击者.SP) * 变化步 / 5,
                    经验 = 变化步 >= 5 ? 攻击者结算后.经验 : 事件.攻击者.经验,
                    等级 = 变化步 >= 5 ? 攻击者结算后.等级 : 事件.攻击者.等级,
                    武器等级 = 变化步 >= 5 ? 攻击者结算后.武器等级 : 事件.攻击者.武器等级,
                    武器经验 = 变化步 >= 5 ? 攻击者结算后.武器经验 : 事件.攻击者.武器经验,
                    防具等级 = 变化步 >= 5 ? 攻击者结算后.防具等级 : 事件.攻击者.防具等级,
                    防具经验 = 变化步 >= 5 ? 攻击者结算后.防具经验 : 事件.攻击者.防具经验,
                };
            }
        }
        写入显示单位(单位, 攻击者);

        var 主目标资料顺序 = Array.IndexOf(资料顺序, 0);
        var 主目标已按职业绝技提交 = 是新版职业绝技表现(事件)
            && 事件.职业绝技目标效果?.Take(职业绝技已提交目标数)
                .Any(项 => 项.目标记录号 == 事件.目标.记录号) == true;
        var 主目标结算后 = 是新版职业绝技表现(事件) && 主目标已按职业绝技提交
            ? 取得职业绝技实际目标结算后(事件, 事件.目标.记录号)
            : 事件.目标结算后;
        var 目标 = 主目标已按职业绝技提交 || 主目标资料顺序 >= 0 && 已完成资料数 > 主目标资料顺序
            ? 主目标结算后
            : 事件.目标;
        目标 = 目标 with { 在场 = true, 隐藏 = false };
        if (资料目标索引 == 0 && 变化步 >= 0)
        {
            目标 = 目标 with
            {
                HP = 事件.目标.HP
                    + (事件.目标结算后.HP - 事件.目标.HP) * 变化步 / 5,
                MP = 事件.目标.MP
                    + (事件.目标结算后.MP - 事件.目标.MP) * 变化步 / 5,
                SP = 事件.目标.SP
                    + (事件.目标结算后.SP - 事件.目标.SP) * 变化步 / 5,
            };
        }

        写入显示单位(单位, 目标);
        var 副目标 = 事件.副目标 ?? [];
        for (var i = 0; i < 副目标.Count; i += 1)
        {
            var 当前 = 副目标[i];
            var 当前索引 = i + 1;
            var 当前目标资料顺序 = Array.IndexOf(资料顺序, 当前索引);
            var 已按职业绝技提交 = 是新版职业绝技表现(事件)
                && 事件.职业绝技目标效果?.Take(职业绝技已提交目标数)
                    .Any(项 => 项.目标记录号 == 当前.目标.记录号) == true;
            var 副目标结算后 = 是新版职业绝技表现(事件) && 已按职业绝技提交
                ? 取得职业绝技实际目标结算后(事件, 当前.目标.记录号)
                : 当前.目标结算后;
            var 显示 = 已按职业绝技提交 || 当前目标资料顺序 >= 0 && 已完成资料数 > 当前目标资料顺序
                ? 副目标结算后
                : 当前.目标;
            显示 = 显示 with { 在场 = true, 隐藏 = false };
            if (资料目标索引 == 当前索引 && 变化步 >= 0)
            {
                显示 = 显示 with
                {
                    HP = 当前.目标.HP
                        + (当前.目标结算后.HP - 当前.目标.HP) * 变化步 / 5,
                    MP = 当前.目标.MP
                        + (当前.目标结算后.MP - 当前.目标.MP) * 变化步 / 5,
                    SP = 当前.目标.SP
                        + (当前.目标结算后.SP - 当前.目标.SP) * 变化步 / 5,
                };
            }
            写入显示单位(单位, 显示);
        }
        if (是新版职业绝技表现(事件)
            && 攻击者资料顺序 >= 0
            && 当前战斗表现帧 >= 取得当前攻击阶段格数())
        {
            // 自目标通用投影不得覆盖职业公共资料的专用施术者快照。
            写入显示单位(单位, 攻击者);
        }
        return 状态 with
        {
            战场 = 状态.战场 with { 单位 = 单位 },
        };
    }

    private static void 写入显示单位(List<战场单位状态> 单位, 战场单位状态 显示单位)
    {
        var 位置 = 单位.FindIndex(项 => 项.记录号 == 显示单位.记录号);
        if (位置 >= 0)
        {
            单位[位置] = 显示单位;
        }
        else
        {
            单位.Add(显示单位);
        }
    }

    private 游戏状态? 记录战斗反馈(
        游戏状态 原状态,
        游戏状态 新状态,
        int? 动作人物记录号,
        bool 本次已消费表现批次)
    {
        var 快速表现已推进 = false;
        if (!使用快速战斗表现
            && 新状态.战场.雷具表现事件.Count == 0
            && 新状态.战场.表现事件.Count > 0)
        {
            开始播放战斗表现(
                新状态,
                新状态.战场.表现事件);
            return 建立战斗表现起始状态(新状态, 战斗表现队列);
        }

        if (使用快速战斗表现
            && (新状态.战场.雷具表现事件.Count > 0
                || 新状态.战场.表现事件.Count > 0))
        {
            var 反馈步骤 = 本次已消费表现批次
                ? 战斗表现屏障接口.观察(新状态)
                : 执行并登记本次无画面表现批次消费(
                    新状态,
                    无画面快跳无新结果策略.保留现有结果);
            if (反馈步骤.本次消费批次 is not null)
            {
                新状态 = 反馈步骤.可保存规则状态;
                快速表现已推进 = true;
                记录快速战斗表现完成(新状态);
            }
        }

        var 新单位 = 新状态.战场.单位.ToDictionary(项 => 项.记录号);
        var 行动者 = 动作人物记录号 is int 记录号
            ? 原状态.战场.单位.FirstOrDefault(项 => 项.记录号 == 记录号)
            : null;
        if (行动者 is null
            || !新单位.TryGetValue(行动者.记录号, out var 新行动者))
        {
            return 快速表现已推进 ? 新状态 : null;
        }

        var 姓名 = 原状态.队伍与人物.人物[行动者.静态人物号].姓名;
        var 受伤 = 原状态.战场.单位
            .Where(原 => 新单位.TryGetValue(原.记录号, out var 新) && 新.HP < 原.HP)
            .Select(原 =>
            {
                var 新 = 新单位[原.记录号];
                var 目标姓名 = 原状态.队伍与人物.人物[原.静态人物号].姓名;
                return $"{目标姓名}受到{原.HP - 新.HP}点伤害";
            })
            .ToArray();
        if (受伤.Length > 0)
        {
            战斗消息 = $"{姓名}出手，{string.Join("，", 受伤)}";
        }
        else
        {
            战斗消息 = 新行动者.坐标 != 行动者.坐标
                ? $"{姓名}移动到（{新行动者.坐标.X},{新行动者.坐标.Y}）并结束行动"
                : $"{姓名}结束行动";
        }

        战斗消息截止帧 = 已更新帧数 + 90;
        return 快速表现已推进 ? 新状态 : null;
    }

    private 战斗表现屏障步骤结果 跳过表现并继续动作收尾(游戏状态 状态)
    {
        while (true)
        {
            var 宿主步骤 = 执行并登记本次无画面表现批次消费(
                状态,
                无画面快跳无新结果策略.保留现有结果);
            if (宿主步骤.本次消费批次 is not null)
            {
                状态 = 宿主步骤.可保存规则状态;
                记录快速战斗表现完成(状态);
                // 一次宿主调用只提交一个普通FIFO批次。前缀、Barrier确认或
                // 普通整批完成后的后续调度均留给下一次更新。
                return 宿主步骤;
            }

            if (正在等待自动离场表现(状态))
            {
                // Barrier缺FIFO/切片属于损坏状态，禁止普通推进越过。
                return 宿主步骤;
            }

            if (状态.战场.动作收尾 is null)
            {
                return 宿主步骤;
            }

            剧本结果 = 战场回合协调器!.推进(状态);
            状态 = 剧本结果.状态;
        }
    }

    private 游戏状态 取得可保存规则状态(游戏状态 当前状态) =>
        战斗表现屏障接口.取得可保存规则状态(
            当前状态,
            战斗表现最终状态,
            雷具表现最终状态);

    private static bool 正在等待自动离场表现(游戏状态 状态) =>
        状态.战场.动作收尾?.阶段 == 战场动作收尾阶段.等待离场表现;

    private void 记录快速战斗表现完成(游戏状态 状态)
    {
        if (!配置.验收自动完整路线)
        {
            return;
        }

        自动路线完成战斗演出次数 += 1;
        记录自动路线步骤(
            $"快速完成战斗演出{自动路线完成战斗演出次数}，当前{状态.战场.S剧本文件}");
    }

    private List<战斗菜单项> 建立战斗菜单(游戏状态 状态)
    {
        if (资源库 is null
            || 战斗控制器 is null
            || 状态.战场.当前选择记录号 is null
            || 状态.战场.玩家待执行动作 is not null
            || 状态.战场.菜单层级 != 1)
        {
            return [];
        }

        return 战斗菜单页 switch
        {
            战场菜单页面.招式 => 建立招式菜单(状态),
            战场菜单页面.道具 => 建立道具菜单(状态),
            战场菜单页面.交换 => 建立交换菜单(状态),
            战场菜单页面.绝技 => 建立绝技菜单(状态),
            _ => 建立战斗主菜单(状态),
        };
    }

    private List<战斗菜单项> 建立战斗主菜单(游戏状态 状态)
    {
        if (战斗控制器 is null)
        {
            return [];
        }

        var 有普攻目标 = 存在合法战斗目标(状态, 玩家战斗动作类型.普通攻击);
        var 有招式 = 战斗控制器.取得当前行动者招式(状态)
            .Any(编号 => 存在合法战斗目标(状态, 玩家战斗动作类型.招式, 编号));
        var 有道具 = 战斗控制器.取得当前可用战斗物品(状态)
            .Any(编号 => 存在合法战斗目标(状态, 玩家战斗动作类型.物品, 编号));
        var 有交换 = 战斗控制器.取得当前可交换装备槽(状态)
            .Any(槽号 => 存在合法战斗目标(状态, 玩家战斗动作类型.交换, 槽号));
        var 有围攻 = 存在合法战斗目标(状态, 玩家战斗动作类型.围攻);
        var 职业绝技 = 战斗控制器.取得当前行动者职业绝技(状态);
        var 可用绝技 = 战斗控制器.取得当前行动者人物绝技(状态);
        var 有绝技 = 职业绝技 is not null
            || 可用绝技.Any(编号 => 存在合法战斗目标(状态, 玩家战斗动作类型.绝技, 编号));
        var 绝技直接编号 = 职业绝技 ?? (可用绝技.Count == 1 ? 可用绝技[0] : null);
        return
        [
            new(new 战场菜单显示项("攻击", "攻", 有普攻目标), 战斗菜单命令.普通攻击),
            new(new 战场菜单显示项("招式", "招", 有招式), 战斗菜单命令.打开招式),
            new(new 战场菜单显示项("道具", "具", 有道具), 战斗菜单命令.打开道具),
            new(new 战场菜单显示项("交换", "换", 有交换), 战斗菜单命令.打开交换),
            new(new 战场菜单显示项("围攻", "围", 有围攻), 战斗菜单命令.围攻),
            new(
                new 战场菜单显示项("绝技", "绝", 有绝技),
                绝技直接编号 is null ? 战斗菜单命令.打开绝技 : 战斗菜单命令.绝技,
                绝技直接编号),
            new(new 战场菜单显示项("待命", "待", true), 战斗菜单命令.待命),
            new(new 战场菜单显示项("取消", "返", true), 战斗菜单命令.取消),
        ];
    }

    private List<战斗菜单项> 建立招式菜单(游戏状态 状态)
    {
        if (资源库 is null || 战斗控制器 is null)
        {
            return [];
        }

        var 行动者 = 状态.战场.单位.Single(项 => 项.记录号 == 状态.战场.当前选择记录号);
        var 结果 = 战斗控制器.取得当前行动者已学招式(状态)
            .Select(编号 =>
            {
                var 招式 = 资源库.模组包.DATA.招式[编号];
                var 可用 = 招式.MP消耗 <= 行动者.MP
                    && 存在合法战斗目标(状态, 玩家战斗动作类型.招式, 编号);
                return new 战斗菜单项(
                    new 战场菜单显示项(
                        招式.名称,
                        "招",
                        可用,
                        取得招式效果摘要(招式.效果类别, 招式.效果范围模板号),
                        招式.MP消耗.ToString(System.Globalization.CultureInfo.InvariantCulture)),
                    战斗菜单命令.选择招式,
                    编号);
            })
            .ToList();
        结果.Add(new 战斗菜单项(
            new 战场菜单显示项("取消", "返", true),
            战斗菜单命令.取消));
        return 结果;
    }

    private List<战斗菜单项> 建立道具菜单(游戏状态 状态)
    {
        if (资源库 is null || 战斗控制器 is null)
        {
            return [];
        }

        var 结果 = 战斗控制器.取得当前可用战斗物品(状态)
            .Select(编号 =>
            {
                var 物品 = 资源库.模组包.物品[编号];
                var 数量 = 状态.背包和金钱.物品.First(项 => 项.物品号 == 编号).数量;
                return new 战斗菜单项(
                    new 战场菜单显示项(
                        物品.名称,
                        "具",
                        存在合法战斗目标(状态, 玩家战斗动作类型.物品, 编号),
                        取得战斗物品效果摘要(物品.类型, 物品.初始能力),
                        数量.ToString(System.Globalization.CultureInfo.InvariantCulture)),
                    战斗菜单命令.选择道具,
                    编号);
            })
            .ToList();
        结果.Add(new 战斗菜单项(
            new 战场菜单显示项("取消", "返", true),
            战斗菜单命令.取消));
        return 结果;
    }

    private static string 取得战斗物品效果摘要(int 类型, int 数值) => 类型 switch
    {
        71 => $"恢复{数值}HP",
        72 => $"恢复{数值}MP",
        73 => "解除混乱",
        74 => "解除中毒",
        75 => "解除麻痹",
        76 => "解除禁咒",
        77 => "解除全部核心异常",
        78 => "永久增加1点外功",
        79 => "永久增加1点内功",
        80 => "永久增加1点防御",
        81 => "永久增加1点灵巧",
        82 => "永久增加1点重击",
        83 => $"增加{数值}经验并补满HP、MP",
        84 => "职业提升一阶并补满HP、MP",
        _ => "当前不能在战斗中使用",
    };

    private List<战斗菜单项> 建立交换菜单(游戏状态 状态)
    {
        if (资源库 is null || 战斗控制器 is null)
        {
            return [];
        }

        var 行动者 = 状态.战场.单位.Single(
            项 => 项.记录号 == 状态.战场.当前选择记录号);
        var 装备号 = new[] { 行动者.武器号, 行动者.防具号, 行动者.辅助号 };
        string[] 槽名 = ["武器", "防具", "辅助"];
        var 结果 = 战斗控制器.取得当前可交换装备槽(状态)
            .Select(槽号 =>
            {
                var 物品号 = 装备号[槽号];
                var 名称 = 物品号 >= 0 && 物品号 < 资源库.模组包.物品.Count
                    ? 资源库.模组包.物品[物品号].名称
                    : "空";
                return new 战斗菜单项(
                    new 战场菜单显示项(
                        $"{槽名[槽号]}：{名称}",
                        "换",
                        存在合法战斗目标(状态, 玩家战斗动作类型.交换, 槽号),
                        "与另一名我方人物交换同一槽装备"),
                    战斗菜单命令.选择交换槽,
                    槽号);
            })
            .ToList();
        结果.Add(new 战斗菜单项(
            new 战场菜单显示项("取消", "返", true),
            战斗菜单命令.取消));
        return 结果;
    }

    private List<战斗菜单项> 建立绝技菜单(游戏状态 状态)
    {
        if (战斗控制器 is null)
        {
            return [];
        }

        var 结果 = 战斗控制器.取得当前行动者人物绝技(状态)
            .Select(编号 => new 战斗菜单项(
                new 战场菜单显示项(
                    取得人物绝技名称(编号),
                    "绝",
                    存在合法战斗目标(状态, 玩家战斗动作类型.绝技, 编号),
                    取得人物绝技效果摘要(编号),
                    "100"),
                战斗菜单命令.选择绝技,
                编号))
            .ToList();
        结果.Add(new 战斗菜单项(
            new 战场菜单显示项("取消", "返", true),
            战斗菜单命令.取消));
        return 结果;
    }

    private static string 取得人物绝技名称(int 编号) => 编号 switch
    {
        1 => "猛者", 2 => "铁壁", 3 => "沉着", 4 => "虚实", 5 => "昂扬", 6 => "疾走",
        7 => "混天功", 8 => "威压", 9 => "八卦刀", 10 => "毒言", 11 => "踏破", 12 => "奋战",
        13 => "捕缚", 14 => "厄运", 15 => "夺命剑", 16 => "摧心掌", 17 => "霹雳掌", 18 => "毒龙鞭",
        19 => "寒阴箭", 20 => "妖术", 21 => "韦陀掌", 22 => "断门刀", 23 => "游龙掌",
        24 => "逍遥扇", 25 => "柔云剑", 26 => "落雁剑", 27 => "神剑",
        _ => $"人物绝技{编号}",
    };

    private static string 取得人物绝技效果摘要(int 编号) => 编号 switch
    {
        >= 1 and <= 7 => "攻击后强化自己",
        >= 8 and <= 14 => "攻击后削弱敌人",
        >= 15 and <= 19 => "攻击并附加异常状态",
        20 => "按造成的伤害恢复生命",
        21 => "每次造成目标最大生命30%的伤害",
        22 => "击退目标；无法击退时伤害提高",
        23 => "攻击普通攻击范围内的全部敌人",
        >= 24 and <= 27 => "攻击指定范围内的全部敌人",
        _ => "消耗100点SP发动",
    };

    private 战场菜单显示状态? 建立战斗菜单显示(
        游戏状态 状态,
        IReadOnlyList<战斗菜单项> 菜单)
    {
        if (资源库 is null || 菜单.Count == 0 || 状态.战场.当前选择记录号 is not int 记录号)
        {
            return null;
        }

        var 行动者 = 状态.战场.单位.Single(项 => 项.记录号 == 记录号);
        var 人物 = 资源库.模组包.DATA.人物[行动者.静态人物号];
        var 职业 = 资源库.模组包.DATA.职业详细[行动者.职业号];
        var MP上限 = 人物.初始MP + 行动者.等级 * 职业.MP成长;
        return new 战场菜单显示状态(
            战斗菜单页,
            菜单.Select(项 => 项.显示).ToArray(),
            Math.Clamp(战斗菜单选择, 0, 菜单.Count - 1),
            行动者.MP,
            MP上限);
    }

    private bool 存在合法战斗目标(
        游戏状态 状态,
        玩家战斗动作类型 类型,
        int? 编号 = null)
    {
        if (战斗控制器 is null)
        {
            return false;
        }

        // 白虎、玄武由招式函数自行扫描0..114号战场记录。菜单可用性
        // 检查必须保持只读，不能为了“找目标”而提前执行一次招式。
        if (类型 == 玩家战斗动作类型.招式
            && 编号 is int 招式号
            && 战斗控制器.招式无需选择目标(招式号))
        {
            return 战斗控制器.取得当前行动者招式(状态).Contains(招式号);
        }

        try
        {
            var 选择后 = 战斗控制器.选择待执行动作(状态, 类型, 编号);
            return 战斗控制器.取得当前可选目标格(选择后).Count > 0;
        }
        catch (InvalidOperationException)
        {
            return false;
        }
    }

    private 游戏状态 执行战斗菜单项(游戏状态 状态, 战斗菜单项 项)
    {
        if (战斗控制器 is null || !项.显示.可用)
        {
            return 状态;
        }

        var 结果 = 项.命令 switch
        {
            战斗菜单命令.普通攻击 => 战斗控制器.选择待执行动作(状态, 玩家战斗动作类型.普通攻击),
            战斗菜单命令.打开招式 => 打开战斗子菜单(状态, 战场菜单页面.招式),
            战斗菜单命令.打开道具 => 打开战斗子菜单(状态, 战场菜单页面.道具),
            战斗菜单命令.打开交换 => 打开战斗子菜单(状态, 战场菜单页面.交换),
            战斗菜单命令.打开绝技 => 项.编号 is int 职业绝技
                ? 战斗控制器.选择待执行动作(状态, 玩家战斗动作类型.绝技, 职业绝技)
                : 打开战斗子菜单(状态, 战场菜单页面.绝技),
            战斗菜单命令.围攻 => 战斗控制器.选择待执行动作(状态, 玩家战斗动作类型.围攻),
            战斗菜单命令.绝技 => 战斗控制器.选择待执行动作(状态, 玩家战斗动作类型.绝技, 项.编号),
            战斗菜单命令.待命 => 战斗控制器.选择待执行动作(状态, 玩家战斗动作类型.待命),
            战斗菜单命令.取消 => 取消当前战斗菜单(状态),
            战斗菜单命令.选择招式 => 战斗控制器.选择待执行动作(状态, 玩家战斗动作类型.招式, 项.编号),
            战斗菜单命令.选择道具 => 战斗控制器.选择待执行动作(状态, 玩家战斗动作类型.物品, 项.编号),
            战斗菜单命令.选择交换槽 => 战斗控制器.选择待执行动作(状态, 玩家战斗动作类型.交换, 项.编号),
            战斗菜单命令.选择绝技 => 战斗控制器.选择待执行动作(状态, 玩家战斗动作类型.绝技, 项.编号),
            _ => 状态,
        };
        if (项.命令 == 战斗菜单命令.选择招式
            && 项.编号 is int 招式号
            && 战斗控制器.招式无需选择目标(招式号))
        {
            重置战斗菜单();
        }
        return 结果;
    }

    private 游戏状态 打开战斗子菜单(游戏状态 状态, 战场菜单页面 页面)
    {
        var 主菜单 = 建立战斗主菜单(状态);
        var 命令 = 页面 switch
        {
            战场菜单页面.招式 => 战斗菜单命令.打开招式,
            战场菜单页面.道具 => 战斗菜单命令.打开道具,
            战场菜单页面.交换 => 战斗菜单命令.打开交换,
            战场菜单页面.绝技 => 战斗菜单命令.打开绝技,
            _ => throw new ArgumentOutOfRangeException(nameof(页面)),
        };
        if (!主菜单.Any(项 => 项.命令 == 命令 && 项.显示.可用))
        {
            return 状态;
        }

        战斗菜单页 = 页面;
        战斗菜单选择 = 0;
        刷新战场画面();
        return 状态;
    }

    private 游戏状态 取消当前战斗菜单(游戏状态 状态)
    {
        if (战斗菜单页 != 战场菜单页面.主菜单)
        {
            重置战斗菜单();
            刷新战场画面();
            return 状态;
        }

        重置战斗菜单();
        return 战斗控制器?.取消选择(状态) ?? 状态;
    }

    private void 重置战斗菜单()
    {
        战斗菜单页 = 战场菜单页面.主菜单;
        战斗菜单选择 = 0;
    }

    private static string 取得招式效果摘要(int 效果类别, int 范围模板号) =>
        效果类别 switch
        {
            0 or 1 => 范围模板号 == 0 ? "单体攻击" : "范围攻击",
            3 => "攻击并降能力",
            9 => "特殊攻击",
            _ => $"效果{效果类别}",
        };

    private void 更新选择位置(int 选项数)
    {
        if (选项数 <= 0)
        {
            剧情当前选择 = 0;
            return;
        }

        if (最近输入!.新按键.Contains(游戏输入键.上))
        {
            剧情当前选择 = (剧情当前选择 + 选项数 - 1) % 选项数;
            刷新剧情画面();
        }
        else if (最近输入.新按键.Contains(游戏输入键.下))
        {
            剧情当前选择 = (剧情当前选择 + 1) % 选项数;
            刷新剧情画面();
        }
    }

    private void 接收文字输入(char 字符)
    {
        if (游戏内菜单.当前页 == 游戏内菜单页.快照树)
        {
            var 原文 = 游戏内菜单.快照编辑字段 == 0 ? 游戏内菜单.快照名称 : 游戏内菜单.快照备注;
            if (字符 == '\b')
            {
                if (原文.Length > 0) 原文 = 原文[..^1];
            }
            else if (!char.IsControl(字符) && 原文.Length < (游戏内菜单.快照编辑字段 == 0 ? 30 : 80))
            {
                原文 += 字符;
            }
            if (游戏内菜单.快照编辑字段 == 0) 游戏内菜单.快照名称 = 原文;
            else 游戏内菜单.快照备注 = 原文;
            return;
        }

        if (游戏内菜单.当前页 == 游戏内菜单页.保存进度)
        {
            if (字符 == '\b')
            {
                if (游戏内菜单.存档名称.Length > 0)
                {
                    游戏内菜单.存档名称 = 游戏内菜单.存档名称[..^1];
                }
            }
            else if (!char.IsControl(字符) && 游戏内菜单.存档名称.Length < 30)
            {
                游戏内菜单.存档名称 += 字符;
            }
            return;
        }

        if (剧本结果?.等待?.类型 != 剧本等待类型.姓名输入)
        {
            return;
        }

        if (字符 == '\b')
        {
            if (姓名输入.Length > 0)
            {
                姓名输入 = 姓名输入[..^1];
            }
        }
        else if (!char.IsControl(字符))
        {
            姓名输入 += 字符;
        }

        刷新剧情画面();
    }

    private void 同步音频和背景()
    {
        if (是无画面自动验收 || 模式中立原子步禁止绘制)
        {
            return;
        }

        var 状态 = 当前游戏?.当前状态;
        if (状态 is null)
        {
            return;
        }

        if (状态.音频.背景音乐Track号 != 已同步音乐)
        {
            已同步音乐 = 状态.音频.背景音乐Track号;
            if (已同步音乐 is null)
            {
                音频?.停止音乐();
            }
            else
            {
                音频?.播放音乐(已同步音乐.Value, 状态.音频.音乐音量);
            }
        }

        if (状态.音频.当前WAV编号 != 已同步音效)
        {
            已同步音效 = 状态.音频.当前WAV编号;
            if (已同步音效 is null)
            {
                音频?.停止音效();
            }
            else
            {
                音频?.播放音效(
                    已同步音效.Value,
                    状态.音频.WAV模式,
                    Math.Max(1, 状态.音频.WAV剩余重复次数 + 1),
                    状态.音频.音效音量);
            }
        }

        if (资源库 is null
            || 状态.R剧情场景.背景类别 == R背景类别.未设置
            || 状态.R剧情场景.背景原编号 == 已显示背景编号)
        {
            return;
        }

        已显示背景编号 = 状态.R剧情场景.背景原编号;
        替换纹理(ref 剧情背景, 资源库.读取R背景(已显示背景编号));
    }

    private void 刷新剧情画面()
    {
        if (是无画面自动验收)
        {
            return;
        }

        if (图像批次 is null || 当前游戏 is null)
        {
            return;
        }

        刷新R人物纹理();
        var 可点击 = 当前游戏.当前状态.R剧情场景.自由R取得控制权
            ? 可点击R对象(当前游戏.当前状态)
            : [];
        var 选择提示 = 自由R等待输入 && 可点击.Length > 0
            ? $"方向键选择，Enter或鼠标点击：{当前游戏.当前状态.队伍与人物.人物[可点击[Math.Clamp(剧情当前选择, 0, 可点击.Length - 1)].静态人物号].姓名}"
            : null;
        var 提示 = 剧本结果?.类型 == 剧本推进结果类型.错误
            ? 剧本结果.状态.错误与诊断.最近错误说明
            : 剧本结果?.类型 == 剧本推进结果类型.场景结束
              && 当前游戏.当前状态.R剧情场景.自由R取得控制权
                ? 选择提示 ?? 当前游戏.当前状态.R剧情场景.场所名
                : 当前游戏.当前状态.R剧情场景.场所名;
        替换纹理(
            ref 剧情界面,
            剧情界面画面工厂.建立(
                剧本结果?.等待,
                剧情当前选择,
                姓名输入,
                提示,
                当前游戏.当前状态.剧本解释器.等待数据?.当前页 ?? 0,
                剧情快进已激活));
        刷新单挑画面();
    }

    private void 刷新单挑画面()
    {
        if (资源库 is null || 当前游戏 is null || 剧本结果?.等待?.类型 != 剧本等待类型.单挑)
        {
            return;
        }

        var 状态 = 当前游戏.当前状态;
        if (状态.单挑.我方人物号 is not int 我方号 || 状态.单挑.敌方人物号 is not int 敌方号)
        {
            return;
        }

        var 我方姓名 = 状态.队伍与人物.人物[我方号].姓名;
        var 敌方姓名 = 状态.队伍与人物.人物[敌方号].姓名;
        替换纹理(
            ref 单挑界面,
            单挑界面画面工厂.建立(
                状态,
                我方姓名,
                敌方姓名,
                剧情当前选择,
                剧本结果.等待.文字));
        var 签名 = $"{我方号}/{敌方号}/{状态.R剧情场景.背景原编号}";
        if (签名 == 单挑纹理签名)
        {
            return;
        }

        单挑纹理签名 = 签名;
        var 调色板号 = Math.Clamp(状态.R剧情场景.背景原编号, 0, 231);
        替换纹理(ref 单挑我方人物, 资源库.读取R人物帧(我方号, 1, 0, 0, 调色板号));
        替换纹理(ref 单挑敌方人物, 资源库.读取R人物帧(敌方号, 3, 0, 0, 调色板号));
    }

    private void 刷新R人物纹理()
    {
        if (资源库 is null || 当前游戏 is null)
        {
            return;
        }

        var 状态 = 当前游戏.当前状态;
        var 可见 = 状态.R剧情场景.对象.Where(项 => 项.可见).ToArray();
        var 签名 = string.Join(
            ";",
            可见.Select(
                项 => $"{项.对象ID:N}/{项.静态人物号}/{项.朝向}/{项.动作}/{项.动画步}/{状态.R剧情场景.背景原编号}"));
        if (签名 == R人物纹理签名)
        {
            return;
        }

        foreach (var 纹理 in R人物纹理.Values)
        {
            纹理资源.Remove(纹理);
            纹理.Dispose();
        }

        R人物纹理.Clear();
        R有可见人物图像对象ID.Clear();
        R人物纹理签名 = 签名;
        foreach (var 对象 in 可见)
        {
            var 画面 = 资源库.读取R人物帧(
                对象.静态人物号,
                对象.朝向,
                对象.动作,
                对象.动画步,
                状态.R剧情场景.背景原编号);
            R人物纹理[对象.对象ID] = 建立并登记(画面);
            if (画面.像素.Count(像素 => 像素.透明度 >= 64) >= 48)
            {
                R有可见人物图像对象ID.Add(对象.对象ID);
            }
        }
    }

    private void 刷新战场画面()
    {
        if (是无画面自动验收 || 模式中立原子步禁止绘制)
        {
            return;
        }

        if (当前游戏 is null)
        {
            return;
        }

        if (资源库 is null || 战斗控制器 is null)
        {
            return;
        }

        var 状态 = 取得战斗显示状态();
        var 菜单项 = 战斗表现正在播放 ? [] : 建立战斗菜单(状态);
        var 菜单显示 = 战斗表现正在播放 ? null : 建立战斗菜单显示(状态, 菜单项);
        var 攻击预览 = 战斗表现正在播放 ? null : 建立普通攻击预览显示(状态);
        IReadOnlyList<坐标> 可移动格 = [];
        IReadOnlyList<坐标> 可选目标格 = [];
        if (!战斗表现正在播放 && 状态.战场.当前选择记录号 is not null)
        {
            if (状态.战场.菜单层级 == 0)
            {
                可移动格 = 战斗控制器.取得当前行动者可移动格(状态);
                可选目标格 = 战斗控制器.取得当前动作范围格(状态);
            }
            else if (状态.战场.玩家待执行动作 is not null)
            {
                可选目标格 = 战斗控制器.取得当前动作范围格(状态);
            }
        }

        var 视口 = 当前战场视口(状态);
        刷新战场人物纹理();
        var 范围画面 = 战场界面画面工厂.建立范围(
            状态,
            视口,
            资源库,
            可移动格,
            可选目标格);
        替换纹理(
            ref 战场范围,
            范围画面);
        var 界面画面 = 战场界面画面工厂.建立(
            状态,
            视口,
            资源库,
            菜单显示,
            可移动格,
            可选目标格,
            战斗表现正在播放 ? null : 战斗消息,
            攻击预览,
            游戏内菜单.状态条设置,
            建立战斗表现显示(),
            建立当前战斗阻塞提示显示());
        替换纹理(
            ref 战场界面,
            界面画面);
    }

    private 战斗表现显示状态? 建立战斗表现显示()
    {
        var 事件 = 当前战斗表现事件;
        if (事件 is null)
        {
            var 雷具目标 = 取得当前雷具资料索引() is var 雷具索引
                && 雷具索引 >= 0
                ? 取得当前需要资料框的雷具目标()[雷具索引]
                : null;
            return 雷具目标 is null
                ? null
                : new 战斗表现显示状态(
                    null,
                    false,
                    [],
                    雷具索引,
                    雷具目标);
        }

        var 是普通物理 = 事件.类型 == 战斗表现事件类型.普通物理;
        return new 战斗表现显示状态(
            事件,
            是普通物理 && 显示当前伤害数字(),
            是普通物理 ? 取得当前显示副目标伤害索引() : [],
            取得当前资料目标索引());
    }

    private 战场攻击预览显示状态? 建立普通攻击预览显示(游戏状态 状态)
    {
        if (战斗控制器 is null || 资源库 is null)
        {
            return null;
        }

        var 预览 = 战斗控制器.取得当前普通攻击预览(状态);
        if (预览 is null)
        {
            return null;
        }

        var 行动者 = 状态.战场.单位.Single(项 => 项.记录号 == 预览.行动者记录号);
        var 目标 = 状态.战场.单位.Single(项 => 项.记录号 == 预览.目标记录号);
        var 最大HP = new 当前版本特殊效果规则(资源库.模组包).计算最大HP(
            目标,
            当前版本特殊效果规则.取得人物运行状态(状态, 目标));
        return new 战场攻击预览显示状态(
            状态.队伍与人物.人物[行动者.静态人物号].姓名,
            状态.队伍与人物.人物[目标.静态人物号].姓名,
            目标.坐标,
            目标.HP,
            最大HP,
            预览.预计伤害,
            预览.命中率);
    }

    private 战场视口布局 当前战场视口(游戏状态 状态)
    {
        var 地图格宽 = 战场底图?.Width / 战场视口布局.原始格边长 ?? 18;
        var 地图格高 = 战场底图?.Height / 战场视口布局.原始格边长 ?? 24;
        return 战场视口布局.原尺寸完整显示(地图格宽, 地图格高);
    }

    private void 同步逻辑画布和窗口()
    {
        if (基准画布 is null)
        {
            return;
        }

        var 显示战场 = 当前游戏?.当前状态.战场.进行中 == true
            && 当前游戏.当前状态.战场.阶段 != "战前剧本"
            && 战场底图 is not null;
        var 目标宽 = 游戏画面规格.基准宽;
        var 目标高 = 游戏画面规格.基准高;
        if (显示战场)
        {
            var 视口 = 当前战场视口(当前游戏!.当前状态);
            目标宽 = 视口.总画布宽;
            目标高 = 视口.总画布高;
        }

        if (基准画布.Width == 目标宽 && 基准画布.Height == 目标高)
        {
            return;
        }

        GraphicsDevice.SetRenderTarget(null);
        基准画布.Dispose();
        图形.PreferredBackBufferWidth = 目标宽;
        图形.PreferredBackBufferHeight = 目标高;
        图形.ApplyChanges();
        基准画布 = new RenderTarget2D(
            GraphicsDevice,
            目标宽,
            目标高,
            false,
            SurfaceFormat.Color,
            DepthFormat.None,
            0,
            RenderTargetUsage.PreserveContents);
        游戏内菜单画面签名 = "";
    }

    private void 刷新战场人物纹理()
    {
        if (资源库 is null || 当前游戏 is null)
        {
            return;
        }

        var 状态 = 取得战斗显示状态();
        var 移动显示 = 取得战场移动显示状态();
        var 待机动画步 = (已更新帧数 / 战场待机换帧间隔) % 2;
        var 升级前置动作 = 取得当前升级前置动作显示();
        var 攻击动画帧 = 升级前置动作 is { 攻击帧: >= 0 }
            ? 升级前置动作.攻击帧
            : 取得当前攻击图片帧();
        var 攻击记录号 = 升级前置动作 is { 攻击帧: >= 0 }
            ? 升级前置动作.战场记录号
            : 攻击动画帧 >= 0 ? 当前战斗表现事件?.攻击者.记录号 : null;
        var 受击记录号 = 取得当前受击反应记录号();
        var 攻击者加亮值 = 取得当前攻击者加亮值();
        var 目标变色类型 = 取得当前目标变色类型();
        var 绝技变色色号 = 取得当前绝技变色号();
        var 当前阻塞提示 = 建立当前战斗阻塞提示显示();
        var 在场 = 状态.战场.单位.Where(项 => 项.显示在战场).OrderBy(项 => 项.记录号).ToArray();
        var 签名 = string.Join(
            ";",
            在场.Select(项 => $"{项.记录号}/{项.静态人物号}/{项.职业号}/{项.阵营}/{项.朝向}/"
                + (项.记录号 == 移动显示?.战场记录号
                    ? $"路径移动{移动显示.人物帧号}/翻转{移动显示.人物帧水平翻转}"
                    : 项.记录号 == 攻击记录号
                    ? $"攻击{攻击动画帧}/加亮{攻击者加亮值}"
                    : 项.记录号 == 升级前置动作?.战场记录号
                        && 升级前置动作.移动帧 is { } 升级帧
                            ? $"升级移动{升级帧.帧号}/翻转{升级帧.水平翻转}"
                    : $"待机{待机动画步}/变色{(项.记录号 == 受击记录号 ? 目标变色类型 : 0)}/"
                        + $"绝技色{(当前单位是绝技受效目标(项.记录号) ? 绝技变色色号 : -1)}")));
        if (签名 == 战场人物纹理签名)
        {
            return;
        }

        战场人物纹理.Clear();
        战场人物纹理签名 = 签名;
        foreach (var 单位 in 在场)
        {
            var 阵营槽 = 单位.阵营 switch
            {
                战场阵营.我军 => 0,
                战场阵营.友军 => 1,
                _ => 2,
            };
            var 正在攻击 = 单位.记录号 == 攻击记录号;
            var 是当前脚本单位 = 单位.记录号 == 当前战斗表现事件?.攻击者.记录号;
            var 是当前转职目标 = 当前战斗表现事件 is
                {
                    类型: 战斗表现事件类型.物品,
                } 物品事件
                && 取得当前物品类型() == 84
                && 单位.记录号 == 物品事件.目标.记录号;
            var 是当前装备升级目标 = 当前阻塞提示 is
                {
                    类型: 战斗阻塞提示类型.装备升级公告 or 战斗阻塞提示类型.装备升级,
                }
                && 单位.记录号 == 当前阻塞提示.战场记录号;
            var 是当前人物升级目标 = 当前阻塞提示?.类型 == 战斗阻塞提示类型.人物升级
                && 单位.记录号 == 当前阻塞提示.战场记录号;
            var 脚本动作号 = 是当前脚本单位
                && 当前战斗表现事件?.类型 == 战斗表现事件类型.战场动作
                    ? 当前战斗表现事件.战场动作号
                    : -1;
            var 动作已经开始 = !是当前脚本单位
                || 当前战斗表现事件 is not { } 脚本事件
                || 当前战斗表现帧 >= 取得脚本动作前延迟格数(脚本事件);
            var 转职移动帧 = 是当前转职目标
                && 当前战斗表现帧 is >= 31 and < 49
                    ? 取得指定脚本移动原始帧(11, 当前战斗表现帧 - 31)
                    : null;
            var 升级移动帧 = 单位.记录号 == 升级前置动作?.战场记录号
                ? 升级前置动作.移动帧
                : null;
            var 人物升级完成帧 = 是当前人物升级目标
                ? 取得指定脚本移动原始帧(11, 17)
                : null;
            var 路径移动帧 = 单位.记录号 == 移动显示?.战场记录号
                ? (移动显示.人物帧号, 移动显示.人物帧水平翻转)
                : ((int 帧号, bool 水平翻转)?)null;
            var 特殊帧 = 路径移动帧
                ?? (升级移动帧 is null
                && 是当前装备升级目标
                ? (帧号: 4, 水平翻转: false)
                : 转职移动帧 is null
                && 是当前脚本单位
                && 当前战斗表现事件?.类型 == 战斗表现事件类型.物品
                && 当前战斗表现帧 >= 15
                && (当前战斗表现帧 < 31 || !是当前转职目标)
                    ? (帧号: 4, 水平翻转: false)
                    : 取得当前脚本特殊帧(单位.朝向, 脚本动作号, 动作已经开始));
            var 脚本移动帧 = 升级移动帧
                ?? 人物升级完成帧
                ?? 转职移动帧
                ?? 取得当前脚本移动原始帧(脚本动作号, 动作已经开始);
            var 使用虚弱图片 = 是当前脚本单位
                && (动作已经开始 && 脚本动作号 is 4 or 9
                    || 当前战斗表现事件 is
                    {
                        类型: 战斗表现事件类型.退场,
                        使用死亡退场表现: true,
                    });
            var 动画帧 = 正在攻击
                ? 攻击动画帧
                : 待机动画步;
            var 加亮值 = 正在攻击 ? 攻击者加亮值 : 0;
            var 变色类型 = 单位.记录号 == 受击记录号 ? 目标变色类型 : 0;
            var 单位绝技变色色号 = 当前单位是绝技受效目标(单位.记录号) ? 绝技变色色号 : -1;
            var 显示用单位 = 是当前转职目标 && 当前战斗表现帧 >= 65
                ? 当前战斗表现事件!.目标结算后
                : 单位;
            var 表现加亮值 = 是当前脚本单位 ? 取得当前死亡加亮值() : 0;
            if (是当前转职目标)
            {
                表现加亮值 = 取得当前转职加亮值();
            }
            var 帧键 = $"{状态.战场.地图号}/{显示用单位.静态人物号}/{显示用单位.职业号}/"
                + $"{阵营槽}/{单位.朝向}/{(特殊帧 is { } 特殊 ? $"特殊{特殊.帧号}/翻转{特殊.水平翻转}" : 脚本移动帧 is { } 移动 ? $"移动{移动.帧号}/翻转{移动.水平翻转}" : 使用虚弱图片 ? "移动9" : 正在攻击 ? "攻击" : "待机")}/{动画帧}/"
                + $"加亮{加亮值}/变色{变色类型}/绝技色{单位绝技变色色号}/表现加亮{表现加亮值}";
            if (!战场人物帧缓存.TryGetValue(帧键, out var 纹理))
            {
                var 画面 = 特殊帧 is { } 当前特殊帧
                    ? 资源库.读取战场人物特殊帧(
                        显示用单位.静态人物号,
                        显示用单位.职业号,
                        阵营槽,
                        单位.朝向,
                        当前特殊帧.帧号,
                        状态.战场.地图号,
                        当前特殊帧.水平翻转)
                    : 脚本移动帧 is { } 当前移动帧
                        ? 资源库.读取战场人物移动状态帧(
                            显示用单位.静态人物号,
                            显示用单位.职业号,
                            阵营槽,
                            当前移动帧.帧号,
                            状态.战场.地图号,
                            当前移动帧.水平翻转)
                    : 使用虚弱图片
                        ? 资源库.读取战场人物移动状态帧(
                            显示用单位.静态人物号,
                            显示用单位.职业号,
                            阵营槽,
                            9,
                            状态.战场.地图号)
                    : 正在攻击
                        ? 资源库.读取战场人物攻击帧(
                        显示用单位.静态人物号,
                        显示用单位.职业号,
                        阵营槽,
                        单位.朝向,
                        动画帧,
                        状态.战场.地图号)
                        : 资源库.读取战场人物待机帧(
                        显示用单位.静态人物号,
                        显示用单位.职业号,
                        阵营槽,
                        单位.朝向,
                        动画帧,
                        状态.战场.地图号);
                if (表现加亮值 > 0)
                {
                    画面 = 应用原版死亡加亮(画面, 表现加亮值);
                }
                if (加亮值 > 0 || 变色类型 > 0)
                {
                    画面 = 应用原版攻击调色(画面, 加亮值, 变色类型);
                }
                if (单位绝技变色色号 >= 0)
                {
                    画面 = 应用原版绝技调色(
                        画面,
                        资源库.读取战场调色板颜色(状态.战场.地图号, 单位绝技变色色号));
                }
                纹理 = 建立并登记(画面);
                战场人物帧缓存.Add(帧键, 纹理);
            }

            战场人物纹理[单位.记录号] = 纹理;
        }
    }

    private static (int 帧号, bool 水平翻转)? 取得当前脚本特殊帧(
        int 朝向,
        int 动作号,
        bool 动作已经开始)
    {
        if (!动作已经开始)
        {
            return null;
        }

        var 归一朝向 = ((朝向 % 4) + 4) % 4;
        return 动作号 switch
        {
            1 => (4, false),
            2 => 归一朝向 switch
            {
                0 => (1, false),
                1 => (2, true),
                2 => (0, false),
                _ => (2, false),
            },
            3 or 10 => (3, false),
            _ => null,
        };
    }

    private static int 取得脚本动作前延迟格数(战斗表现事件状态 事件) =>
        事件.战场动作号 is not (0 or 11) && 事件.动作前延迟 ? 8 : 0;

    private (int 帧号, bool 水平翻转)? 取得当前脚本移动原始帧(
        int 动作号,
        bool 动作已经开始)
    {
        if (!动作已经开始 || 动作号 is not (8 or 11 or 12))
        {
            return null;
        }

        var 局部格 = 当前战斗表现帧
            - (当前战斗表现事件 is { } 事件 ? 取得脚本动作前延迟格数(事件) : 0);
        return 取得指定脚本移动原始帧(动作号, 局部格);
    }

    private static (int 帧号, bool 水平翻转)? 取得指定脚本移动原始帧(
        int 动作号,
        int 局部格)
    {
        var 最大显示步 = 动作号 switch
        {
            8 => 15,
            11 => 8,
            12 => 4,
            _ => 0,
        };
        var 显示步 = Math.Min(Math.Max(0, 局部格) / 2, 最大显示步);
        return 动作号 switch
        {
            8 => 显示步 switch
            {
                0 or 2 => (4, true),
                1 or 3 => (5, true),
                4 or 6 => (4, false),
                5 or 7 => (5, false),
                8 or 10 => (2, false),
                9 or 11 => (3, false),
                12 or 14 => (0, false),
                _ => (1, false),
            },
            11 or 12 => (显示步 % 4) switch
            {
                0 => (6, false),
                1 => (8, false),
                2 => (7, false),
                _ => (8, true),
            },
            _ => null,
        };
    }

    private int 取得当前转职加亮值()
    {
        if (当前战斗表现帧 is >= 49 and < 65)
        {
            var 最后步 = 当前战斗表现帧 - 49;
            var 累计 = 0;
            for (var 步 = 0; 步 <= 最后步; 步 += 1)
            {
                累计 += 步 / 2 + 1;
            }
            return 累计;
        }

        return 当前战斗表现帧 is >= 65 and < 81
            ? (81 - 当前战斗表现帧) / 2
            : 0;
    }

    private int 取得当前死亡加亮值()
    {
        if (当前战斗表现事件 is not
            {
                类型: 战斗表现事件类型.退场,
                使用死亡退场表现: true,
            }
            || 当前战斗表现帧 < 36)
        {
            return 0;
        }

        var 最后步 = Math.Clamp(当前战斗表现帧 - 36, 0, 15);
        var 累计 = 0;
        for (var 步 = 0; 步 <= 最后步; 步 += 1)
        {
            累计 += 步 / 2 + 1;
        }
        return 累计;
    }

    private static 已解码画面 应用原版死亡加亮(已解码画面 原图, int 四位加亮值)
    {
        var 像素 = 原图.像素
            .Select(当前 => 当前.透明度 == 0
                ? 当前
                : new 像素颜色(
                    (byte)(Math.Min(15, 当前.红 / 16 + 四位加亮值) * 16),
                    (byte)(Math.Min(15, 当前.绿 / 16 + 四位加亮值) * 16),
                    (byte)(Math.Min(15, 当前.蓝 / 16 + 四位加亮值) * 16),
                    当前.透明度))
            .ToArray();
        return new 已解码画面(原图.宽, 原图.高, 像素);
    }

    private static 已解码画面 应用原版攻击调色(
        已解码画面 原图,
        int 加亮值,
        int 目标变色类型)
    {
        var 像素 = new 像素颜色[原图.像素.Count];
        for (var i = 0; i < 像素.Length; i += 1)
        {
            var 当前 = 原图.像素[i];
            if (当前.透明度 == 0)
            {
                像素[i] = 当前;
                continue;
            }

            var 红 = Math.Min(15, 当前.红 / 16 + 加亮值);
            var 绿 = Math.Min(15, 当前.绿 / 16 + 加亮值);
            var 蓝 = Math.Min(15, 当前.蓝 / 16 + 加亮值);
            // 0x004303C0对四位RGB分量分别加12，上限是15。
            if (目标变色类型 > 0)
            {
                红 = Math.Min(15, 红 + 12);
                绿 = Math.Min(15, 绿 + 12);
                蓝 = Math.Min(15, 蓝 + 12);
            }
            // 重击第二格再执行0x0043053E的红减6、绿蓝置15。
            if (目标变色类型 == 2)
            {
                红 = Math.Max(0, 红 - 6);
                绿 = 15;
                蓝 = 15;
            }

            像素[i] = new 像素颜色(
                (byte)(红 * 16),
                (byte)(绿 * 16),
                (byte)(蓝 * 16),
                当前.透明度);
        }

        return new 已解码画面(原图.宽, 原图.高, 像素);
    }

    private static 已解码画面 应用原版绝技调色(已解码画面 原图, 像素颜色 颜色)
    {
        var 像素 = 原图.像素
            .Select(当前 => 当前.透明度 == 0
                ? 当前
                : 颜色 with { 透明度 = 当前.透明度 })
            .ToArray();
        return new 已解码画面(原图.宽, 原图.高, 像素);
    }

    private void 替换纹理(ref Texture2D? 目标, 已解码画面 画面)
    {
        if (目标 is not null && 目标.Width == 画面.宽 && 目标.Height == 画面.高)
        {
            MonoGame纹理工厂.更新纹理(目标, 画面);
            return;
        }

        if (目标 is not null)
        {
            纹理资源.Remove(目标);
            目标.Dispose();
        }

        目标 = 建立并登记(画面);
    }

    protected override void Draw(GameTime gameTime)
    {
        if (图像批次 is null || 基准画布 is null)
        {
            return;
        }

        GraphicsDevice.SetRenderTarget(基准画布);
        GraphicsDevice.Clear(Color.Black);
        图像批次.Begin(samplerState: SamplerState.PointClamp);
        if (当前游戏 is null && 标题画面 is not null)
        {
            图像批次.Draw(
                标题画面,
                new Rectangle(
                    0,
                    游戏画面规格.R背景上边,
                    游戏画面规格.基准宽,
                    游戏画面规格.R背景高),
                Color.White);
        }

        if (当前游戏 is not null)
        {
            var 状态 = 取得战斗显示状态();
            var 显示战场 = 状态.战场.进行中 && 状态.战场.阶段 != "战前剧本";
            var 显示单挑 = 状态.单挑.进行中
                && 剧本结果?.等待?.类型 == 剧本等待类型.单挑;
            if (显示战场)
            {
                if (战场底图 is not null)
                {
                    var 视口 = 当前战场视口(状态);
                    var 移动显示 = 取得战场移动显示状态();
                    图像批次.Draw(
                        战场底图,
                        new Rectangle(视口.画布X, 视口.画布Y, 视口.画布宽, 视口.画布高),
                        new Rectangle(视口.地图像素X, 视口.地图像素Y, 视口.宽, 视口.高),
                        Color.White);
                    if (战场范围 is not null)
                    {
                        图像批次.Draw(战场范围, Vector2.Zero, Color.White);
                    }
                    foreach (var 单位 in 状态.战场.单位
                                 .Where(项 => 项.显示在战场
                                     && 战场人物纹理.ContainsKey(项.记录号)
                                     && 当前退场单位可见(项.记录号))
                                 .OrderBy(项 => 项.记录号 == 当前战斗表现事件?.攻击者.记录号 ? 1 : 0)
                                 .ThenBy(项 => 项.坐标.Y)
                                 .ThenBy(项 => 项.坐标.X))
                    {
                        var (x, y, 宽, 高) = 视口.地图格转画布矩形(单位.坐标);
                        if (单位.记录号 == 移动显示?.战场记录号)
                        {
                            x += (移动显示.终点.X - 移动显示.起点.X)
                                * 宽
                                * 移动显示.子格像素
                                / 战场移动表现规则.原版战场格像素;
                            y += (移动显示.终点.Y - 移动显示.起点.Y)
                                * 高
                                * 移动显示.子格像素
                                / 战场移动表现规则.原版战场格像素;
                        }
                        var 正在攻击 = 单位.记录号 == 当前战斗表现事件?.攻击者.记录号
                            && 取得当前攻击图片帧() >= 0;
                        var 攻击外扩X = Math.Max(1, 宽 / 6);
                        var 攻击外扩Y = Math.Max(1, 高 / 6);
                        var 目标命中反应 = 单位.记录号 == 取得当前受击反应记录号();
                        var (目标偏移X, 目标偏移Y) = 目标命中反应
                            ? 取得当前目标位移(宽, 高)
                            : (0, 0);
                        var (脚本偏移X, 脚本偏移Y) = 取得当前脚本动作偏移(单位.记录号, 高);
                        目标偏移X += 脚本偏移X;
                        目标偏移Y += 脚本偏移Y;
                        var 显示颜色 = 战斗表现正在播放 || 单位.可以行动
                            ? Color.White
                            : new Color(150, 150, 150);
                        if (单位.记录号 == 当前战斗表现事件?.攻击者.记录号
                            && 当前战斗表现事件?.类型 == 战斗表现事件类型.退场)
                        {
                            显示颜色 = 取得当前退场颜色();
                        }
                        图像批次.Draw(
                            战场人物纹理[单位.记录号],
                            正在攻击
                                ? new Rectangle(
                                    x - 攻击外扩X,
                                    y - 攻击外扩Y,
                                    宽 + 攻击外扩X * 2,
                                    高 + 攻击外扩Y * 2)
                                : new Rectangle(x + 目标偏移X, y + 目标偏移Y, 宽, 高),
                            显示颜色);
                    }
                    绘制当前战斗效果(图像批次, 视口);
                    绘制当前战斗物品(图像批次, 视口);
                }

                if (战场界面 is not null)
                {
                    图像批次.Draw(战场界面, Vector2.Zero, Color.White);
                }
            }
            else if (剧情背景 is not null)
            {
                图像批次.Draw(
                    剧情背景,
                    new Rectangle(
                        0,
                        游戏画面规格.R背景上边,
                        游戏画面规格.基准宽,
                        游戏画面规格.R背景高),
                    Color.White);
                foreach (var 对象 in 当前游戏.当前状态.R剧情场景.对象
                             .Where(项 => !显示单挑
                                 && 项.可见
                                 && R人物纹理.ContainsKey(项.对象ID))
                             .OrderBy(项 => R场景投影.地图格转画布(项.坐标).Y)
                             .ThenBy(项 => R场景投影.地图格转画布(项.坐标).X))
                {
                    var 人物矩形 = R场景投影.R人物画布矩形(对象.坐标);
                    图像批次.Draw(
                        R人物纹理[对象.对象ID],
                        人物矩形,
                        Color.White);
                }

                if (R地点光标 is not null
                    && R对话光圈 is not null
                    && 资源库 is not null
                    && !显示单挑
                    && !游戏内菜单.已打开)
                {
                    var 玩家正在选择地点 = 状态.R剧情场景.自由R取得控制权
                        && 自由R等待输入;
                    foreach (var 对象 in 状态.R剧情场景.对象.Where(
                                 项 => R地点光标画面工厂.应该显示(
                                     玩家正在选择地点,
                                     项.可见,
                                     项.可点击,
                                     资源库.模组包.DATA.人物[项.静态人物号])))
                    {
                        var 点击矩形 = R场景投影.R人物画布矩形(对象.坐标);
                        图像批次.Draw(
                            R地点光标,
                            R地点光标画面工厂.计算绘制矩形(点击矩形),
                            Color.White);
                    }

                    foreach (var 对象 in 状态.R剧情场景.对象.Where(
                                 项 => R有可见人物图像对象ID.Contains(项.对象ID)
                                     && !当前版本R场景对象规则.是地点槽(
                                         资源库.模组包.DATA.人物[项.静态人物号])
                                     && R地点光标画面工厂.应该显示对话光圈(
                                     玩家正在选择地点,
                                     项.可见,
                                     项.可点击,
                                     项.当前可以对话)))
                    {
                        var 点击矩形 = R场景投影.R人物画布矩形(对象.坐标);
                        图像批次.Draw(
                            R对话光圈,
                            R地点光标画面工厂.计算对话光圈矩形(点击矩形),
                            Color.White);
                    }
                }
            }

            if (显示单挑)
            {
                if (单挑我方人物 is not null)
                {
                    图像批次.Draw(单挑我方人物, new Rectangle(74, 120, 144, 192), Color.White);
                }

                if (单挑敌方人物 is not null)
                {
                    图像批次.Draw(单挑敌方人物, new Rectangle(422, 120, 144, 192), Color.White);
                }

                if (单挑界面 is not null)
                {
                    图像批次.Draw(单挑界面, Vector2.Zero, Color.White);
                }
            }
            else if ((状态.战场.阶段 == "战前剧本"
                || 状态.战场.事件扫描中)
                && 剧情界面 is not null
                || !状态.战场.进行中 && 剧情界面 is not null)
            {
                图像批次.Draw(剧情界面, Vector2.Zero, Color.White);
            }

            if (游戏内菜单画面 is not null)
            {
                图像批次.Draw(游戏内菜单画面, Vector2.Zero, Color.White);
            }
        }
        else if (启动流程.阶段 == 启动画面阶段.主菜单 && 菜单画面 is not null)
        {
            图像批次.Draw(菜单画面, Vector2.Zero, Color.White);
            if (游戏内菜单画面 is not null)
            {
                图像批次.Draw(游戏内菜单画面, Vector2.Zero, Color.White);
            }
        }

        图像批次.End();

        保存当前验收画面(基准画布);
        保存当前战斗演出帧(基准画布);

        if (!开场截图已写
            && 配置.验收开场截图路径 is not null
            && 当前游戏?.当前状态.R剧情场景.背景类别 == R背景类别.外场景
            && 当前游戏.当前状态.R剧情场景.背景原编号 == 9
            && 剧本结果?.等待?.文字?.StartsWith("南汉末年", StringComparison.Ordinal) == true)
        {
            写截图(基准画布, 配置.验收开场截图路径);
            开场截图已写 = true;
        }

        if (!截图已写
            && 配置.验收截图路径 is not null
            && (!配置.验收自动完整路线
                && 已更新帧数 >= (
                    配置.启动读档路径 is not null && 配置.自动退出帧 is not null
                        ? Math.Max(1, 配置.自动退出帧.Value - 3)
                        : 20)
                || 配置.验收自动完整路线
                && (验收路线已经到达稳定结局() || 验收菜单已打开)))
        {
            写截图(基准画布, 配置.验收截图路径);
            截图已写 = true;
        }

        GraphicsDevice.SetRenderTarget(null);
        GraphicsDevice.Clear(Color.Black);
        var 布局 = 逻辑画布.计算布局(
            GraphicsDevice.PresentationParameters.BackBufferWidth,
            GraphicsDevice.PresentationParameters.BackBufferHeight,
            基准画布.Width,
            基准画布.Height);
        图像批次.Begin(samplerState: SamplerState.PointClamp);
        图像批次.Draw(基准画布, 布局.窗口内画面, Color.White);
        图像批次.End();
        base.Draw(gameTime);
    }

    private void 绘制当前战斗效果(SpriteBatch 批次, 战场视口布局 视口)
    {
        if (战斗效果纹理 is null
            || 当前战斗效果动画 is null
            || 当前战斗效果记录 is null)
        {
            return;
        }

        var 事件 = 当前战斗表现事件;
        var 雷具 = 当前雷具表现事件;
        if ((事件 is null
                || 事件.类型 is not (战斗表现事件类型.招式 or 战斗表现事件类型.物品 or 战斗表现事件类型.绝技))
            && 雷具 is null)
        {
            return;
        }

        if (当前战斗效果画面中央)
        {
            var 动画宽 = Math.Max(1, 当前战斗效果动画.帧宽);
            var 动画高 = Math.Max(1, 当前战斗效果动画.帧高);
            批次.Draw(
                战斗效果纹理,
                new Rectangle(
                    视口.画布X + 视口.画布宽 / 2 - 动画宽 / 2 + 当前战斗效果记录.横向偏移,
                    视口.画布Y + 视口.画布高 / 2 + 56 - 动画高 / 2 + 当前战斗效果记录.纵向偏移,
                    动画宽,
                    动画高),
                Color.White);
            return;
        }

        if (当前战斗效果固定坐标 is { } 固定坐标)
        {
            var (x, y, 宽, 高) = 视口.地图格转画布矩形(固定坐标);
            var 动画宽 = Math.Max(1, 当前战斗效果动画.帧宽 * 宽 / 48);
            var 动画高 = Math.Max(1, 当前战斗效果动画.帧高 * 高 / 48);
            批次.Draw(
                战斗效果纹理,
                new Rectangle(
                    x + 宽 / 2 - 动画宽 / 2 + 当前战斗效果记录.横向偏移 * 宽 / 48,
                    y + 高 / 2 - 动画高 / 2 + 当前战斗效果记录.纵向偏移 * 高 / 48,
                    动画宽,
                    动画高),
                Color.White);
            return;
        }

        var 目标坐标 = 雷具 is not null
            ? 雷具.目标.Count > 0
                ? 雷具.目标.Select(项 => 项.结算前.坐标)
                : [雷具.中心]
            : new[] { 事件!.目标 }
                .Concat((事件.副目标 ?? []).Select(项 => 项.目标))
                .Where(项 => 当前战斗效果目标记录号.Contains(项.记录号))
                .Select(项 => 项.坐标);
        foreach (var 坐标 in 目标坐标.Distinct())
        {
            var (x, y, 宽, 高) = 视口.地图格转画布矩形(坐标);
            var 动画宽 = Math.Max(1, 当前战斗效果动画.帧宽 * 宽 / 48);
            var 动画高 = Math.Max(1, 当前战斗效果动画.帧高 * 高 / 48);
            var 偏移X = 当前战斗效果记录.横向偏移 * 宽 / 48;
            var 偏移Y = 当前战斗效果记录.纵向偏移 * 高 / 48;
            批次.Draw(
                战斗效果纹理,
                new Rectangle(
                    x + 宽 / 2 - 动画宽 / 2 + 偏移X,
                    y + 高 / 2 - 动画高 / 2 + 偏移Y,
                    动画宽,
                    动画高),
                Color.White);
        }
    }

    private void 绘制当前战斗物品(SpriteBatch 批次, 战场视口布局 视口)
    {
        if (资源库 is null
            || 当前战斗表现事件 is not { 类型: 战斗表现事件类型.物品 } 事件
            || 当前战斗表现帧 >= 31)
        {
            return;
        }

        var 调色板号 = 当前游戏?.当前状态.战场.地图号 ?? 0;
        var 图标号 = 资源库.模组包.物品[事件.物品号].图标号;
        var 键 = $"{调色板号}/{图标号}";
        if (!物品图标纹理缓存.TryGetValue(键, out var 图标))
        {
            图标 = 建立并登记(资源库.读取物品图标(图标号, 调色板号));
            物品图标纹理缓存.Add(键, 图标);
        }

        var 单位 = 当前战斗表现帧 < 15 ? 事件.攻击者 : 事件.目标;
        var (x, y, 宽, 高) = 视口.地图格转画布矩形(单位.坐标);
        var 图标宽 = Math.Max(1, 32 * 宽 / 48);
        var 图标高 = Math.Max(1, 32 * 高 / 48);
        var 图标X = x + (宽 - 图标宽) / 2;
        var 图标Y = y + (当前战斗表现帧 < 5 ? 16 * 高 / 48 : 0);
        批次.Draw(
            图标,
            new Rectangle(图标X, 图标Y, 图标宽, 图标高),
            物品公共动画表现规则.计算目标交叉混合颜色(当前战斗表现帧));
    }

    private 原始输入状态 读取输入()
    {
        var 键盘 = Keyboard.GetState();
        var 鼠标 = Mouse.GetState();
        var 布局 = 逻辑画布.计算布局(
            Math.Max(1, GraphicsDevice.PresentationParameters.BackBufferWidth),
            Math.Max(1, GraphicsDevice.PresentationParameters.BackBufferHeight),
            基准画布?.Width ?? 游戏画面规格.基准宽,
            基准画布?.Height ?? 游戏画面规格.基准高);
        var 逻辑位置 = 布局.换算鼠标(鼠标.X, 鼠标.Y);
        var 按键 = new HashSet<游戏输入键>();
        if (键盘.IsKeyDown(Keys.Up)) 按键.Add(游戏输入键.上);
        if (键盘.IsKeyDown(Keys.Down)) 按键.Add(游戏输入键.下);
        if (键盘.IsKeyDown(Keys.Left)) 按键.Add(游戏输入键.左);
        if (键盘.IsKeyDown(Keys.Right)) 按键.Add(游戏输入键.右);
        if (键盘.IsKeyDown(Keys.Enter) || 键盘.IsKeyDown(Keys.Space)) 按键.Add(游戏输入键.确认);
        if (键盘.IsKeyDown(Keys.Enter)) 按键.Add(游戏输入键.剧情快进);
        if (键盘.IsKeyDown(Keys.Escape)) 按键.Add(游戏输入键.取消);
        if (键盘.IsKeyDown(Keys.A)) 按键.Add(游戏输入键.普通攻击);
        if (键盘.IsKeyDown(Keys.S)) 按键.Add(游戏输入键.第一招式);
        if (键盘.IsKeyDown(Keys.D)) 按键.Add(游戏输入键.第二招式);
        if (键盘.IsKeyDown(Keys.I)) 按键.Add(游戏输入键.物品);
        if (键盘.IsKeyDown(Keys.W)) 按键.Add(游戏输入键.待命);
        if (键盘.IsKeyDown(Keys.F5)) 按键.Add(游戏输入键.保存);
        if (键盘.IsKeyDown(Keys.Delete)) 按键.Add(游戏输入键.删除);
        if (键盘.IsKeyDown(Keys.H)) 按键.Add(游戏输入键.大厅);
        if (键盘.IsKeyDown(Keys.Tab)) 按键.Add(游戏输入键.次要确认);
        return new 原始输入状态(
            按键,
            鼠标.LeftButton == ButtonState.Pressed,
            鼠标.RightButton == ButtonState.Pressed,
            逻辑位置?.X ?? 0,
            逻辑位置?.Y ?? 0,
            逻辑位置 is not null);
    }

    private void 刷新菜单画面()
    {
        if (是无画面自动验收)
        {
            return;
        }

        if (启动流程.阶段 != 启动画面阶段.主菜单
            || (上次菜单项目 == 启动流程.当前项目
                && string.Equals(上次菜单提示, 启动流程.最近提示, StringComparison.Ordinal)))
        {
            return;
        }

        上次菜单项目 = 启动流程.当前项目;
        上次菜单提示 = 启动流程.最近提示;
        if (菜单画面 is not null)
        {
            纹理资源.Remove(菜单画面);
            菜单画面.Dispose();
        }

        菜单画面 = 建立并登记(
            系统主菜单画面工厂.建立(
                菜单布局,
                启动流程.当前项目,
                启动流程.最近提示));
    }

    private void 刷新游戏内菜单画面()
    {
        if (是无画面自动验收)
        {
            return;
        }

        if (原版工具栏画面 is null || 资源库 is null)
        {
            return;
        }

        if (当前游戏 is null && !游戏内菜单.已打开)
        {
            if (游戏内菜单画面 is not null)
            {
                纹理资源.Remove(游戏内菜单画面);
                游戏内菜单画面.Dispose();
                游戏内菜单画面 = null;
            }
            游戏内菜单画面签名 = "";
            return;
        }

        var 状态 = 当前游戏?.当前状态;
        var 存档签名 = string.Join(';', 游戏内菜单.存档.Select(项 => $"{项.文件名}/{项.文件字节数}"));
        var 签名 = string.Join(
            '|',
            状态?.身份与版本.状态代次 ?? -1,
            状态?.R剧情场景.场所名 ?? "",
            状态?.全局剧情.红蓝条 ?? 0,
            状态?.音频.音乐音量 ?? 0,
            状态?.音频.音效音量 ?? 0,
            基准画布?.Width ?? 游戏画面规格.基准宽,
            基准画布?.Height ?? 游戏画面规格.基准高,
            工具栏功能可用(),
            保存功能可用(),
            设置功能可用(),
            游戏内菜单.当前页,
            游戏内菜单.选择位置,
            游戏内菜单.滚动位置,
            游戏内菜单.存档名称,
            游戏内菜单.提示,
            游戏内菜单.确认删除,
            游戏内菜单.交易数量,
            游戏内菜单.页面分区选择位置,
            游戏内菜单.装备阶段,
            游戏内菜单.人物选择位置,
            游戏内菜单.装备槽选择位置,
            string.Join(',', 游戏内菜单.出战选择人物号),
            游戏内菜单.状态条设置.每条高度,
            游戏内菜单.状态条设置.显示HP,
            游戏内菜单.状态条设置.显示MP,
            游戏内菜单.状态条设置.显示SP,
            游戏内菜单.状态条设置.显示经验,
            存档签名);
        if (string.Equals(签名, 游戏内菜单画面签名, StringComparison.Ordinal))
        {
            return;
        }

        游戏内菜单画面签名 = 签名;
        替换纹理(
            ref 游戏内菜单画面,
            游戏内菜单画面工厂.建立(
                状态,
                资源库.模组包.DATA,
                资源库.模组包.物品,
                原版工具栏画面,
                当前游戏 is not null,
                工具栏功能可用(),
                保存功能可用(),
                设置功能可用(),
                游戏内菜单,
                基准画布?.Width ?? 游戏画面规格.基准宽,
                基准画布?.Height ?? 游戏画面规格.基准高));
    }

    private Texture2D 建立并登记(已解码画面 画面)
    {
        var 纹理 = MonoGame纹理工厂.建立纹理(GraphicsDevice, 画面);
        纹理资源.Add(纹理);
        return 纹理;
    }

    private void 关闭片头()
    {
        片头?.跳过并关闭();
        片头?.Dispose();
        片头 = null;
    }

    private static void 写截图(RenderTarget2D 画布, string 路径)
    {
        var 完整路径 = Path.GetFullPath(路径);
        Directory.CreateDirectory(Path.GetDirectoryName(完整路径)!);
        using var 输出 = File.Create(完整路径);
        画布.SaveAsPng(输出, 画布.Width, 画布.Height);
    }

    private void 写截图(RenderTarget2D 画布, string 路径, 验收截图区域 区域)
    {
        var x = Math.Clamp(区域.X, 0, Math.Max(0, 画布.Width - 1));
        var y = Math.Clamp(区域.Y, 0, Math.Max(0, 画布.Height - 1));
        var 宽 = Math.Clamp(区域.宽, 1, 画布.Width - x);
        var 高 = Math.Clamp(区域.高, 1, 画布.Height - y);
        var 像素 = new Color[checked(宽 * 高)];
        画布.GetData(0, new Rectangle(x, y, 宽, 高), 像素, 0, 像素.Length);
        using var 裁剪画面 = new Texture2D(GraphicsDevice, 宽, 高, false, SurfaceFormat.Color);
        裁剪画面.SetData(像素);
        var 完整路径 = Path.GetFullPath(路径);
        Directory.CreateDirectory(Path.GetDirectoryName(完整路径)!);
        using var 输出 = File.Create(完整路径);
        裁剪画面.SaveAsPng(输出, 宽, 高);
    }

    private void 保存当前验收画面(RenderTarget2D 画布)
    {
        if (配置.验收画面截图目录 is null)
        {
            return;
        }

        string? 文件名 = null;
        if (当前游戏?.当前状态.单挑.进行中 == true
            && 剧本结果?.等待?.类型 == 剧本等待类型.单挑)
        {
            文件名 = $"单挑_背景{当前游戏.当前状态.单挑.背景号:D2}.png";
        }
        else if (当前游戏 is null && 启动流程.阶段 == 启动画面阶段.主菜单)
        {
            文件名 = "主菜单.png";
        }
        else if (当前游戏?.当前状态.战场.进行中 == true
            && 当前游戏.当前状态.战场.阶段 != "战前剧本")
        {
            文件名 = $"战场_地图{当前游戏.当前状态.战场.地图号:D2}.png";
        }
        else if (当前游戏?.当前状态.R剧情场景.背景类别 is not null
            and not R背景类别.未设置)
        {
            文件名 = $"R_{当前游戏.当前状态.R剧情场景.背景类别}_{当前游戏.当前状态.R剧情场景.背景原编号:D3}.png";
        }

        if (文件名 is null || !已保存验收画面.Add(文件名))
        {
            return;
        }

        写截图(画布, Path.Combine(配置.验收画面截图目录, 文件名));
    }

    private void 保存当前战斗演出帧(RenderTarget2D 画布)
    {
        if (配置.验收战斗演出截图目录 is null || !战斗表现正在播放)
        {
            return;
        }

        var 受击反应 = 取得当前受击反应记录号();
        var 升级动作显示 = 取得当前升级前置动作显示();
        var 画面签名 = $"{战斗表现位置}/"
            + $"招式效果{战斗效果纹理签名}/"
            + $"攻击图{取得当前攻击图片帧()}/"
            + $"主伤害{显示当前伤害数字()}/"
            + $"副伤害{string.Join(',', 取得当前显示副目标伤害索引())}/"
            + $"资料目标{取得当前资料目标索引()}/"
            + $"资料步{取得人物资料变化步()}/"
            + $"攻击加亮{取得当前攻击者加亮值()}/"
            + $"升级动作{战斗表现阶段提示动作格数}:"
            + $"{升级动作显示?.战场记录号}:"
            + $"{升级动作显示?.移动帧?.帧号}:"
            + $"{升级动作显示?.移动帧?.水平翻转}:"
            + $"{升级动作显示?.攻击帧}/"
            + $"阻塞提示{战斗表现阶段提示正在等待}:{取得当前战斗表现阶段提示()?.显示.文字}/"
            + $"物品格{(当前战斗表现事件?.类型 == 战斗表现事件类型.物品 ? 当前战斗表现帧 : -1)}/"
            + $"脚本格{(当前战斗表现事件?.类型 is 战斗表现事件类型.战场动作 or 战斗表现事件类型.退场 ? 当前战斗表现帧 : -1)}/"
            + $"受击{受击反应}/变色{取得当前目标变色类型()}";
        var 唯一键 = $"战斗演出/{画面签名}";
        if (!已保存验收画面.Add(唯一键))
        {
            return;
        }

        var 提示后缀 = !战斗表现阶段提示正在等待
            && 战斗表现阶段提示动作格数 > 0
            && 取得当前战斗表现阶段提示() is { } 动作提示
                ? $"_提示{战斗表现阶段提示位置 + 1:D2}_{动作提示.前置动作}动作{战斗表现阶段提示动作格数:D2}"
            : 战斗表现阶段提示正在等待
            && 取得当前战斗表现阶段提示() is { } 当前提示
                ? $"_提示{战斗表现阶段提示位置 + 1:D2}_{当前提示.显示.类型}"
                : "";
        var 文件名 = $"演出{自动路线完成战斗演出次数 + 1:D2}_"
            + $"事件{战斗表现位置 + 1:D2}_格{当前战斗表现帧:D3}{提示后缀}.png";
        var 路径 = Path.Combine(配置.验收战斗演出截图目录, 文件名);
        if (配置.验收战斗演出截图区域 is { } 区域)
        {
            写截图(画布, 路径, 区域);
        }
        else
        {
            写截图(画布, 路径);
        }
    }

    private void 写验收报告()
    {
        var 路径 = Path.GetFullPath(配置.验收报告路径!);
        Directory.CreateDirectory(Path.GetDirectoryName(路径)!);
        var 状态 = 当前游戏?.当前状态 ?? 最近完成状态;
        var 报告 = new
        {
            协议 = 配置.验收自动完整路线
                ? 配置.推进停止条件 is null
                    ? "第一项可玩成果完整路线验收/1"
                    : "剧情推进任务/1"
                : "标题主菜单与新游戏验收/1",
            剧情覆盖模式 = 配置.验收剧情覆盖模式,
            后端 = "WindowsDX",
            基准画布 = new { 宽 = 640, 高 = 480 },
            启动 = new
            {
                当前阶段 = 启动流程.阶段.ToString(),
                片头结束原因 = 启动流程.片头结束原因.ToString(),
                片头打开成功,
                片头确认播放,
                片头错误,
            },
            主菜单 = new
            {
                标题 = "新金庸群侠传",
                字体 = "9号宋体",
                当前项目 = 启动流程.当前项目,
                项目 = 启动流程状态机.菜单项目,
                对话框像素 = 菜单布局.对话框,
                按钮像素 = 菜单布局.按钮,
                启动流程.最近提示,
            },
            新游戏 = 状态 is null || 新游戏摘要 is null
                ? null
                : new
                {
                    已建立 = true,
                    新游戏摘要.状态SHA256,
                    新游戏摘要.状态字节数,
                    人物槽数 = 状态.队伍与人物.人物.Count,
                    布尔变量数 = 状态.全局剧情.布尔变量.Length,
                    整数变量数 = 状态.全局剧情.整数变量.Length,
                    随机数表长度 = 状态.随机数.当前回合概率表.Length,
                    剧本 = 状态.剧本解释器.剧本文件,
                    场景 = 状态.剧本解释器.场景号,
                    段 = 状态.剧本解释器.段号,
                    命令 = 状态.剧本解释器.当前命令全局序号,
                    状态音乐 = 状态.音频.背景音乐Track号,
                    状态音效 = 状态.音频.当前WAV编号,
                    实际播放音乐 = 音频?.当前音乐Track号,
                    实际播放音效 = 音频?.当前WAV编号,
                },
            输入 = new
            {
                键盘鼠标已采样 = 最近输入 is not null,
                最近事件序号 = 最近输入?.事件序号,
            },
            存档 = new
            {
                目录 = 取得存档目录(),
                最后保存路径,
                读档来源路径,
                当前父存档ID,
                存档提示,
            },
            剧本 = 状态 is null
                ? null
                : new
                {
                    状态.剧本解释器.剧本文件,
                    状态.剧本解释器.场景号,
                    状态.剧本解释器.段号,
                    状态.剧本解释器.当前命令全局序号,
                    等待 = 状态.剧本解释器.等待类型.ToString(),
                    错误 = 状态.错误与诊断.最近错误说明,
                },
            R场景 = 状态 is null
                ? null
                : new
                {
                    状态.R剧情场景.场所名,
                    状态.R剧情场景.当前地图号,
                    状态.R剧情场景.自由R取得控制权,
                    状态.R剧情场景.事件扫描中,
                    可点击人物号 = 可点击R对象(状态).Select(项 => 项.静态人物号),
                    自动R路线位置,
                    已尝试状态与对象数 = 自动R已经尝试.Count,
                    已置位剧情变量 = 状态.全局剧情.布尔变量
                        .Select((值, 位置) => (值, 位置))
                        .Where(项 => 项.值)
                        .Select(项 => 项.位置),
                    最近步骤 = 自动路线最近步骤,
                },
            第一战 = 状态 is null || 状态.战场.地图号 < 0
                ? null
                : new
                {
                    状态.战场.地图号,
                    状态.战场.回合,
                    结果 = 状态.战场.结果.ToString(),
                    状态.战场.阶段,
                    我军在场 = 状态.战场.单位.Count(
                        项 => 项.参与战场 && 项.阵营 == 战场阵营.我军),
                    敌军在场 = 状态.战场.单位.Count(
                        项 => 项.参与战场 && 战场阵营关系.属于敌方(项.阵营)),
                },
            战场单位摘要 = 状态 is null || 状态.战场.地图号 < 0
                ? []
                : 状态.战场.单位.Select(项 => new
                {
                    项.记录号,
                    项.静态人物号,
                    阵营 = 项.阵营.ToString(),
                    项.参与战场,
                    项.HP,
                    项.MP,
                    项.SP,
                    项.等级,
                    项.经验,
                    项.武器号,
                    项.武器等级,
                    项.武器经验,
                    项.防具号,
                    项.防具等级,
                    项.防具经验,
                    项.可以行动,
                }),
            当前合法玩家动作 = 状态 is not null
                && 状态.战场.进行中
                && 状态.战场.结果 == 战斗结果.未结束
                && 状态.战场.当前阵营 == 战场阵营.我军
                && !状态.战场.事件扫描中
                ? 战斗控制器?.取得全部合法玩家动作(状态) ?? []
                : [],
            指定战斗动作 = new
            {
                总数 = 配置.验收指定战斗动作?.Count ?? 0,
                剩余 = 验收指定战斗动作队列.Count,
            },
            已显示战斗阻塞提示 = 已显示战斗阻塞提示.ToArray(),
            已播放战斗提示音效 = 已播放战斗提示音效.ToArray(),
            已播放升级前置动作 = 已播放升级前置动作.ToArray(),
            稳定结局 = new
            {
                失败已经稳定返回主菜单,
                自动完整路线已完成,
                自动完整路线停止原因,
                自动路线进入战斗次数,
                自动路线完成战斗次数,
                自动路线完成战斗演出次数,
                剧情推进目标已到达,
                剧情推进目标说明,
                推进停止条件 = 配置.推进停止条件,
                胜利已经稳定进入R01 = 状态 is not null
                    && string.Equals(
                        状态.剧本解释器.剧本文件,
                        "R_01.EEX",
                        StringComparison.OrdinalIgnoreCase)
                    && !状态.战场.进行中,
            },
            截图已写,
            开场截图已写,
            帧数 = 已更新帧数,
        };
        File.WriteAllText(
            路径,
            JsonSerializer.Serialize(报告, 报告Json选项));
    }

    public static Rectangle 计算整数倍画面(int 窗口宽, int 窗口高) =>
        逻辑画布.计算布局(窗口宽, 窗口高).窗口内画面;

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            关闭片头();
            音频?.Dispose();
            foreach (var 纹理 in 纹理资源)
            {
                纹理.Dispose();
            }

            基准画布?.Dispose();
            图像批次?.Dispose();
        }

        base.Dispose(disposing);
    }
}
