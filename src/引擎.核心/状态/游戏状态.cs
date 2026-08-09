using System.Text.Json.Serialization;

namespace 引擎.核心.状态;

public sealed record 游戏状态(
    身份与版本状态 身份与版本,
    游戏时钟状态 游戏时钟,
    全局剧情状态 全局剧情,
    队伍与人物状态 队伍与人物,
    背包和金钱状态 背包和金钱,
    剧本解释器状态 剧本解释器,
    R剧情场景状态 R剧情场景,
    界面与输入状态 界面与输入,
    音频逻辑状态 音频,
    单挑状态 单挑,
    战场状态 战场,
    随机数状态 随机数,
    错误与诊断状态 错误与诊断);

public sealed record 身份与版本状态(
    int 存档格式主版本,
    int 存档格式次版本,
    string 引擎版本,
    string MOD包摘要,
    string 原始文件清单摘要,
    string 兼容规则版本,
    Guid 本局ID,
    DateTimeOffset 新游戏建立时间,
    long 状态代次);

public sealed record 游戏时钟状态(
    long 累计兼容时间格,
    int 当前帧剩余微秒,
    运行速度模式 速度模式,
    IReadOnlyList<计时等待状态> 等待任务);

public enum 运行速度模式
{
    正常,
    高速无画面,
}

public sealed record 计时等待状态(
    Guid 任务ID,
    string 用途,
    long 剩余兼容时间格);

public sealed record 全局剧情状态(
    bool[] 布尔变量,
    int[] 整数变量,
    IReadOnlyList<稳定引用变量> 稳定引用变量,
    int 上次选择结果,
    剧本请求? 下一剧本,
    int 红蓝条,
    int 章节,
    int 难度,
    IReadOnlyList<命名整数状态> 全局兼容状态,
    byte 敌军援军互相攻击值 = 0);

public sealed record 稳定引用变量(
    int 变量号,
    稳定引用类型 类型,
    int 原始32位值,
    string? 稳定ID);

public enum 稳定引用类型
{
    原始整数,
    人物,
    文字,
    游戏对象,
}

public sealed record 剧本请求(
    剧本类别 类别,
    int 编号);

public enum 剧本类别
{
    R剧情,
    S战场,
}

public sealed record 命名整数状态(
    string 名称,
    int 值);

public sealed record 队伍与人物状态(
    IReadOnlyList<int> 当前队伍人物号,
    IReadOnlyList<人物运行状态> 人物);

public sealed record 人物运行状态(
    int 静态人物号,
    人物加入状态 加入状态,
    string 姓名,
    int 等级,
    int 经验,
    int 职业号,
    int 职业等级,
    int 武力,
    int 统帅,
    int 智力,
    int 敏捷,
    int 士气,
    long 长期HP,
    int 长期MP,
    IReadOnlyList<已学招式状态> 已学招式,
    装备运行状态 武器,
    装备运行状态 防具,
    装备运行状态 辅助,
    IReadOnlyList<命名整数状态> 专属剧情状态)
{
    /// <summary>
    /// 原版0x501C00的人物SP BYTE表。SP按静态人物号共享，
    /// 战场单位上的同名字段只是当前显示投影。
    /// </summary>
    public int SP { get; init; }

    /// <summary>
    /// 原版0x508400的五个WORD，依次是武功、体格、心法、身法和霸气功勋。
    /// 使用int承载只是为了JSON友好，规则写回仍严格按无符号16位回绕。
    /// </summary>
    public IReadOnlyList<int> 五维功勋 { get; init; } = [0, 0, 0, 0, 0];

    /// <summary>
    /// 原版0x508000的五个WORD：剧情直接修改长期五维时保存的修正差额。
    /// 它不是0x508400五维功勋，也不包含成长药只写最终长期值的那一点。
    /// </summary>
    public IReadOnlyList<int> 五维剧情修正WORD { get; init; } = [0, 0, 0, 0, 0];

    /// <summary>原版人物运行记录+0x29的BYTE撤退数，达到255后不再增加。</summary>
    public int 撤退数 { get; init; }
}

public enum 人物加入状态
{
    未加入,
    已加入,
    暂时离队,
    永久离队,
}

public sealed record 已学招式状态(
    int 招式号,
    string 来源);

public sealed record 装备运行状态(
    int? 物品号,
    int 等级,
    int 经验);

public sealed record 背包和金钱状态(
    int 金钱,
    IReadOnlyList<物品数量状态> 物品,
    IReadOnlyList<装备实例状态> 装备实例);

public sealed record 物品数量状态(
    int 物品号,
    int 数量);

public sealed record 装备实例状态(
    Guid 实例ID,
    int 物品号,
    int 等级,
    int 经验,
    IReadOnlyList<命名整数状态> 实例状态);

public sealed record 剧本解释器状态(
    bool 正在执行,
    剧本类别 类别,
    string 剧本文件,
    string 原文件SHA256,
    int 场景号,
    int 段号,
    IReadOnlyList<int> 事件路径,
    int 当前命令全局序号,
    long 当前命令原文件偏移,
    IReadOnlyList<解释器栈帧> 栈,
    int 上次选择结果,
    string 触发来源,
    剧本等待类型 等待类型,
    Guid? 等待任务ID,
    剧本等待数据? 等待数据,
    剧本请求? 下一剧本,
    int 本轮命令保护计数);

public sealed record 解释器栈帧(
    string 类型,
    int 命令全局序号,
    int 子命令位置,
    bool? 条件结果,
    int? Case值);

public enum 剧本等待类型
{
    无,
    延时,
    文字,
    选择,
    姓名输入,
    R人物移动,
    单挑,
    战场,
}

public sealed record 剧本等待数据(
    long 剩余兼容时间格,
    int 当前页,
    int 已显示字符数,
    bool 等待确认,
    IReadOnlyList<string> 选项,
    int 当前选项,
    bool 允许取消,
    string 输入文本,
    bool CP936字节已核对,
    int? 人物号,
    IReadOnlyList<坐标> 路径,
    int 路径位置,
    坐标? 目标,
    Guid? 关联实例ID)
{
    public int? 战场记录号 { get; init; }

    /// <summary>
    /// 当前路径格内已经显示的像素数，范围0至47。它只保存玩家版表现恢复点；
    /// 路线、最终坐标和战斗结果仍由规则层决定，高速模式不会另算一套结果。
    /// </summary>
    public int 路径子格像素 { get; init; }
}

public sealed record R剧情场景状态(
    R背景类别 背景类别,
    int 背景原编号,
    int 调色板号,
    string 场所名,
    IReadOnlyList<R场景对象状态> 对象,
    bool 自由R取得控制权,
    int 当前地图号,
    IReadOnlyList<坐标> 动态阻挡,
    IReadOnlyList<R移动任务状态> 移动任务,
    bool 事件扫描中,
    int 事件扫描下一段,
    int 自由事件场景号 = 0);

public enum R背景类别
{
    未设置,
    外场景,
    中国地图,
    内场景,
    战场地图,
}

public sealed record R场景对象状态(
    Guid 对象ID,
    int 静态人物号,
    坐标 坐标,
    int 朝向,
    int 动作,
    int 动画步,
    bool 可点击,
    bool 可见,
    bool 当前可以对话 = false);

public sealed record R移动任务状态(
    Guid 任务ID,
    Guid 对象ID,
    IReadOnlyList<坐标> 路径,
    int 当前路径位置,
    坐标 目标,
    bool 已完成);

public sealed record 坐标(int X, int Y);

public sealed record 界面与输入状态(
    IReadOnlyList<界面层状态> 界面栈,
    坐标 战场光标,
    int 菜单层级,
    int? 当前目标人物号,
    int 逐字文字位置,
    long 输入代次,
    long 已消费事件序号,
    bool 等待确认键释放);

public sealed record 界面层状态(
    string 类型,
    int 选择位置,
    int 滚动位置,
    IReadOnlyList<命名整数状态> 局部状态);

public sealed record 音频逻辑状态(
    int? 背景音乐Track号,
    long 背景音乐位置毫秒,
    bool 背景音乐暂停,
    int? 当前WAV编号,
    音效播放模式 WAV模式,
    int WAV已经开始次数,
    long WAV播放位置毫秒,
    int WAV剩余重复次数,
    float 音乐音量,
    float 音效音量);

public enum 音效播放模式
{
    无,
    单次,
    持续循环,
    重复,
}

public sealed record 单挑状态(
    bool 进行中,
    Guid? 实例ID,
    int? 我方人物号,
    int? 敌方人物号,
    int 背景号,
    int 当前回合,
    int 我方HP,
    int 敌方HP,
    int 我方内力,
    int 敌方内力,
    uint 我方四能力,
    uint 敌方四能力,
    int 敌方连续防守次数,
    int? 上次我方选择,
    int? 上次敌方选择,
    string 阶段,
    int? 结果码,
    int 表现进度,
    long 已消耗随机序号,
    int 模式 = 0,
    IReadOnlyList<int>? 我方预生成动作 = null,
    IReadOnlyList<int>? 敌方预生成动作 = null);

public sealed record 战场状态(
    bool 进行中,
    Guid? 实例ID,
    int 地图号,
    string S剧本文件,
    int 回合,
    战场阵营 当前阵营,
    string 阶段,
    int 天气,
    int 天气序列位置,
    string 胜利条件,
    战斗结果 结果,
    bool 胜利事件已发布,
    bool 失败事件已发布,
    IReadOnlyList<动态地图覆盖状态> 动态地图覆盖,
    IReadOnlyList<战场单位状态> 单位,
    int? 当前选择记录号,
    IReadOnlyList<坐标> 当前移动路径,
    int? 当前目标记录号,
    int 菜单层级,
    string? 玩家待执行动作,
    int? 玩家待执行编号,
    int 敌方扫描位置,
    bool 事件扫描中,
    int 事件扫描下一段,
    string 动作阶段,
    int 攻击轮次,
    IReadOnlyList<命名整数状态> 临时全局值)
{
    /// <summary>
    /// 原版0x0044EEC5使用的回合阶段BYTE。0=我方玩家段、1=友军自动段、
    /// 2=敌军自动段；它不能由当前阵营或显示字符串推断。
    /// </summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)]
    public byte 原版回合阶段 { get; init; }

    /// <summary>
    /// 普通回合阶段0在首次阶段效果前的S事件扫描进度。动作收尾扫描使用
    /// <see cref="动作收尾"/>，不能把两条可保存规则链混为一条。
    /// </summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)]
    public 战场回合阶段S状态? 战场回合阶段S { get; init; }

    /// <summary>
    /// 0x0044E825两个自动区之间的唯一可保存恢复点。phase0的阶段S和
    /// 玩家稳定边界继续分别由<see cref="战场回合阶段S"/>和
    /// <see cref="原版回合阶段"/>承载，不在这里复制第二份phase真相。
    /// </summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public 战场总循环继续点? 总循环继续点 { get; init; }

    /// <summary>
    /// 原版0x0043BB06实现化以前的部署暂存表。0x46写槽16至35，
    /// 0x47写槽35至114，因此槽35由后执行的敌军命令覆盖；0x4B写槽0至15。
    /// 暂存记录不是正式战场单位，也不得提前写地图占用表。
    /// </summary>
    public IReadOnlyList<原版战场部署暂存记录> 原版部署暂存表 { get; init; } = [];
    /// <summary>
    /// 原版全战场共享BYTE 0x00500C48。移动和部分寻路分支会覆写它，
    /// 一次0x004064F1物理交战完成后清零。它不是某个单位的永久状态。
    /// </summary>
    public byte 原版攻击前移动格数 { get; init; }
    public IReadOnlyList<战斗表现事件状态> 表现事件 { get; init; } = [];
    public 敌方行动调度状态 敌方行动调度 { get; init; } = 敌方行动调度状态.空;
    public 战场动作收尾状态? 动作收尾 { get; init; }
    /// <summary>
    /// 仅用于读取1.11及以前的旧JSON字段。1.12正式运行状态必须始终为空，
    /// 动作人物与坐标只保存在<see cref="动作收尾"/>里。
    /// </summary>
    [JsonPropertyName("动作后触发")]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public 战场动作后触发状态? 旧版动作后触发 { get; init; }
    /// <summary>
    /// 仅为旧源码提供编译期别名。当前状态读取时投影正式收尾快照；旧式init
    /// 只写迁移槽，状态核对会拒绝把它当成1.12正式运行状态。
    /// </summary>
    [JsonIgnore]
    public 战场动作后触发状态? 动作后触发
    {
        get => 动作收尾?.动作后触发 ?? 旧版动作后触发;
        init => 旧版动作后触发 = value;
    }
    /// <summary>
    /// 原版独立保存的1600字节地图占用表。0xFF为空，其余值是0至114的
    /// 战场记录号。它与单位坐标不是同一份状态，不能从单位列表反推。
    /// </summary>
    public IReadOnlyList<byte> 原版地图占用表 { get; init; } = [];
    /// <summary>
    /// 原版0x00510000的两字节战场格触发表。它由雷具和特殊格式的
    /// EEX障碍命令在战斗运行时建立，与画面/地形覆盖是两份独立状态。
    /// </summary>
    public IReadOnlyList<原版战场格触发状态> 原版战场格触发 { get; init; } = [];
    /// <summary>
    /// 雷具规则已经结清后留下的可保存表现步骤。玩家模式按FIFO顺序播放，
    /// MCP快速模式只清空队列；两种模式都不得重新计算伤害。
    /// </summary>
    public IReadOnlyList<雷具爆炸表现状态> 雷具表现事件 { get; init; } = [];
    /// <summary>
    /// 完整动作生命周期的下一个单调序号。正式生产者先把当前值写入动作收尾，
    /// 再把本字段加一；存档恢复不得重新分配。序号跨战斗保留，战斗实例ID只作
    /// 额外命名空间，不能代替这项恰好一次门禁。
    /// </summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)]
    public long 下一动作生命周期序号 { get; init; }
    /// <summary>
    /// 首次S后的批量零HP确认已经完成规则写回、但离场表现切片尚未显式消费时
    /// 的战场级屏障槽。ABC18-01只冻结可保存结构；正式创建和强阻断分别由后续
    /// 串行切片接入，不能从表现队列Count反推本状态。
    /// </summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public 战场离场表现屏障状态? 离场表现屏障 { get; init; }
    /// <summary>
    /// 招式72野球拳逐轮生产者的唯一可保存续执行状态。它保存原版同步栈中
    /// 必须提升的游标和检查点，但不复制随机种子、概率表或概率表游标。
    /// </summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public 野球拳续执行状态? 野球拳续执行状态 { get; init; }
    /// <summary>
    /// 原版当前战场对象首DWORD的人物号。0x400、0x401、0x402在明确
    /// 支持它们的EEX命令中都解析这同一个对象。
    /// </summary>
    public int? 原版当前战场对象人物号 { get; init; }
}

public sealed record 战场回合阶段S状态(战场回合阶段S阶段 阶段);

public enum 战场回合阶段S阶段
{
    待扫描,
    扫描中,
    终局续播,
}

public enum 战场总循环继续点
{
    Phase1阶段S,
    Phase1自动调度,
    Phase2前置,
    Phase2阶段S,
    Phase2阶段效果,
    Phase2自动调度,
    Phase2完成,
}

public sealed record 战场动作后触发状态(
    int 记录号,
    int 静态人物号,
    战场阵营 阵营,
    坐标 坐标);

public enum 战场动作收尾入口
{
    玩家动作完成,
    玩家最外层取消,
    敌方普通动作,
    特殊包装四零六五D九,
}

public enum 战场动作收尾阶段
{
    首次S事件扫描,
    确认零HP,
    等待离场表现,
    主行动者二次行动,
    协同参加者二次行动,
    第二次S事件扫描,
    消费敌方重排,
    胜负与奖励,
    等待自动离场表现 = 等待离场表现,
    自动离场后S事件扫描 = 第二次S事件扫描,
}

/// <summary>
/// 战斗动作结束后的规则进度。它属于可保存的核心状态，画面层只能消费
/// 表现事件，不能用“动画是否播完”代替这条规则链。
/// </summary>
public sealed record 战场动作收尾状态(
    战场动作收尾入口 入口,
    战场动作收尾阶段 阶段,
    int 主行动者记录号,
    战场动作后触发状态? 动作后触发,
    IReadOnlyList<int> 协同参加记录号,
    int 协同倒序下一位置,
    int? 敌方本次行动序号,
    bool 请求敌方重排,
    bool 主行动者二次行动已触发,
    bool 后续调度已完成)
{
    /// <summary>
    /// 本完整动作由正式生产者分配的单调身份。1.17动作尾迁移固定使用0，
    /// 后续新动作从战场的下一序号继续，恢复时不得重新生产。
    /// </summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)]
    public long 生命周期ID { get; init; }

    /// <summary>
    /// 自动动作所属外层区索引。0对应[0,35)，1对应[35,115)；非自动
    /// 动作必须为空。范围只由索引派生，收尾不重复保存起点或终点。
    /// </summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public int? 自动区索引 { get; init; }
}

public enum 野球拳续执行点 : byte
{
    选择目标,
    单场交锋,
    目标后四零六五D九,
    施术者后四零六五D九,
}

/// <summary>
/// 0x449C0D原版栈局部在异步执行器中的正式可保存表示。静态招式ID 70由
/// MOD表派生，不重复保存；交锋后的随机字段只记录全局消费序号检查点。
/// </summary>
public sealed record 野球拳续执行状态(
    byte 内部招式号,
    byte 施术者记录号,
    byte 次数上限,
    uint 循环游标,
    byte 成功交锋数,
    byte? 当前目标记录号,
    byte 选择前全局当前记录号,
    野球拳续执行点 续点,
    long 交锋后随机检查点序号,
    bool 外层总体结果已提交);

public enum 战场离场表现屏障阶段
{
    首次S后离场确认,
}

/// <summary>
/// 屏障身份完全由动作生命周期域拥有，不另造GUID，也不使用表现队列位置。
/// </summary>
public sealed record 战场离场表现屏障引用(
    long 生命周期ID,
    战场离场表现屏障阶段 阶段,
    int 确认代次);

/// <summary>
/// 一条离场表现及其在批量确认内的稳定来源身份。全局顺序只能是记录号升序，
/// 再按同一记录内的原产生顺序排列。它与屏障的生命周期ID、首次S完成令牌和
/// 确认代次共同组成事件的完整持久身份。
/// </summary>
public sealed record 战场离场表现事件切片状态(
    int 来源记录号,
    int 本记录内事件序号,
    战斗表现事件状态 事件);

/// <summary>
/// 从规则写回以后保存的完整不可变新事件切片。恢复只能消费这里已有的事件，
/// 不得重跑0x43BC2A扫描，也不得用调用前后的表现队列数量重新截取。
/// </summary>
public sealed record 战场离场表现屏障状态(
    战场离场表现屏障引用 引用,
    long 首次S完成令牌,
    IReadOnlyList<战场离场表现事件切片状态> 事件切片);

public sealed record 敌方行动调度状态(
    bool 已生成,
    int 当前行动序号,
    bool 请求重排,
    int 扫描遍次 = 0,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    byte? 原版自动记录区参数 = null)
{
    public static 敌方行动调度状态 空 { get; } = new(false, 0, false, 0, null);
}

/// <summary>
/// 原版两个自动调度区的纯映射。状态只保存外层区索引，不重复保存起止位置。
/// </summary>
public static class 原版自动记录区规则
{
    public const byte 友军自动区索引 = 0;
    public const byte 敌军自动区索引 = 1;
    public const byte 普通敌方自动区参数 = 敌军自动区索引;
    public const int 行动序号终止哨兵 = 115;
    public const int 正常行动序号最大值 = 行动序号终止哨兵 - 1;

    public static (int 起点, int 终点) 取得范围(byte 参数) =>
        参数 switch
        {
            友军自动区索引 => (0, 35),
            敌军自动区索引 => (35, 115),
            _ => throw new ArgumentOutOfRangeException(
                nameof(参数),
                参数,
                "原版自动区索引只能是0或1。"),
        };
}

public enum 普通攻击表现类别
{
    主动攻击,
    反击,
    反击后反击,
}

public enum 普通攻击命中显示类型
{
    未造成伤害,
    普通伤害,
    重击伤害,
}

public enum 战斗表现事件类型
{
    普通物理,
    招式,
    物品,
    绝技,
    战场动作,
    退场,
}

public sealed record 战斗副目标表现状态(
    战场单位状态 目标,
    战场单位状态 目标结算后,
    int HP伤害,
    int MP伤害,
    int 命中音效号,
    普通攻击命中显示类型 命中显示类型,
    int 目标地形号 = 0,
    int 目标地形发挥百分比 = 100,
    bool 击倒候选 = false);

public sealed record 战斗目标效果动画状态(
    int 目标记录号,
    int 动画值);

/// <summary>
/// 职业绝技实际受效目标的原版效果代码。列表顺序就是原版显示顺序；
/// 它不包含只为事件结构保留的零目标施术者锚点。
/// </summary>
public sealed record 职业绝技目标效果状态(
    int 目标记录号,
    int 效果码,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    战场单位状态? 效果结算后 = null);

public sealed record 战斗表现事件状态(
    long 序号,
    普通攻击表现类别 类别,
    int 攻击轮次,
    战场单位状态 攻击者,
    战场单位状态 目标,
    战场单位状态 目标结算后,
    bool 命中,
    bool 重击,
    int HP伤害,
    int MP伤害,
    int 表现后HP,
    int 表现后MP,
    int 攻击音效号 = -1,
    int 命中音效号 = -1,
    普通攻击命中显示类型 命中显示类型 = 普通攻击命中显示类型.未造成伤害,
    int 目标地形号 = 0,
    int 目标地形发挥百分比 = 100,
    bool 击倒候选 = false,
    IReadOnlyList<战斗副目标表现状态>? 副目标 = null,
    战斗表现事件类型 类型 = 战斗表现事件类型.普通物理,
    int 招式动画值 = -1,
    int 物品号 = -1,
    战场单位状态? 攻击者结算后 = null,
    int 绝技号 = -1,
    bool 是职业绝技 = false,
    int 绝技目标变色色号 = -1,
    int 绝技施术格数 = 0,
    int 绝技效果第一段格数 = 0,
    int 绝技效果第二段格数 = 0,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    IReadOnlyList<职业绝技目标效果状态>? 职业绝技目标效果 = null,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    战场单位状态? 职业绝技施术者资料结算后 = null,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    bool? 职业绝技应显示施术者资料 = null,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    bool? 职业绝技应播放SE6 = null,
    int 战场动作号 = -1,
    bool 动作前延迟 = false,
    bool 动作后延迟 = false,
    bool 是死亡退场 = false,
    bool 使用死亡退场表现 = false,
    int 招式号 = -1,
    IReadOnlyList<战斗目标效果动画状态>? 招式目标后续动画 = null,
    坐标? 招式表现中心 = null,
    string? 战斗台词 = null,
    bool 使用消失退场表现 = false);

public enum 战场阵营
{
    我军,
    友军,
    敌军,
    援军,
}

public static class 战场阵营关系
{
    public static bool 属于我方(战场阵营 阵营) =>
        阵营 is 战场阵营.我军 or 战场阵营.友军;

    public static bool 属于敌方(战场阵营 阵营) =>
        阵营 is 战场阵营.敌军 or 战场阵营.援军;

    public static bool 同一方(战场阵营 左, 战场阵营 右)
    {
        if (属于我方(左) || 属于我方(右))
        {
            return 属于我方(左) && 属于我方(右);
        }

        // 战场单位已按0x004DC690把原始援军分类归并或拆开。
        // 开关为0时，原始援军的实际阵营会被写成敌军；为非0时才保留援军。
        return 左 == 右;
    }

    public static int 取得原版动态阵营组(byte 原版阵营分类, byte 敌军援军互相攻击值)
    {
        // 0x00406710先把分类5改成0，再交给0x004DC690做有符号BYTE分组。
        var 分类 = 原版阵营分类 == 5 ? (byte)0 : 原版阵营分类;
        if (unchecked((sbyte)分类) < 2)
        {
            return 1;
        }

        return 敌军援军互相攻击值 != 0 && 分类 == 3 ? 2 : 0;
    }

    public static 战场阵营 取得规则阵营(byte 原版阵营分类, byte 敌军援军互相攻击值) =>
        取得原版动态阵营组(原版阵营分类, 敌军援军互相攻击值) switch
        {
            1 => 原版阵营分类 == 1 ? 战场阵营.友军 : 战场阵营.我军,
            2 => 战场阵营.援军,
            _ => 战场阵营.敌军,
        };

    public static 游戏状态 写入敌军援军互相攻击值(游戏状态 状态, int 原值)
    {
        ArgumentNullException.ThrowIfNull(状态);
        var 值 = unchecked((byte)原值);
        var 单位 = 状态.战场.单位
            .Select(项 => 项 with { 阵营 = 取得规则阵营(项.原版阵营分类, 值) })
            .ToArray();
        return 状态 with
        {
            全局剧情 = 状态.全局剧情 with { 敌军援军互相攻击值 = 值 },
            战场 = 状态.战场 with { 单位 = 单位 },
        };
    }
}

public enum 战斗结果
{
    未结束,
    胜利,
    失败,
}

public sealed record 动态地图覆盖状态(
    坐标 坐标,
    int 地形号,
    int 图片号,
    bool 生效);

public sealed record 雷具目标表现状态(
    坐标 坐标,
    战场单位状态 结算前,
    战场单位状态 结算后,
    int 计算伤害,
    int 实际伤害);

public sealed record 雷具爆炸表现状态(
    long 序号,
    int 物品号,
    坐标 中心,
    IReadOnlyList<坐标> 有序爆炸格,
    IReadOnlyList<雷具目标表现状态> 目标,
    int 原版效果等待格数,
    动态地图覆盖状态? 爆炸前地图覆盖);

public sealed record 原版战场格触发状态(
    int 原版线性格索引,
    坐标 坐标,
    byte 雷具物品号,
    byte 触发阵营模式);

public sealed record 战场单位状态(
    int 记录号,
    int 静态人物号,
    战场阵营 阵营,
    坐标 坐标,
    int 朝向,
    bool 在场,
    int HP,
    int MP,
    bool 可以行动,
    int 职业号,
    int 等级,
    int 武器号,
    int 防具号,
    int 辅助号,
    string AI方针,
    [property: JsonPropertyName("AI目标人物号")] int? AI目标记录号,
    坐标? AI目标坐标,
    int 累计受击次数,
    int SP,
    int 经验,
    IReadOnlyList<命名整数状态> 临时状态,
    int 武器等级 = 1,
    int 武器经验 = 0,
    int 防具等级 = 1,
    int 防具经验 = 0,
    int 辅助等级 = 1,
    int 辅助经验 = 0,
    bool 隐藏 = false,
    IReadOnlyList<int>? 剧情已学招式号 = null,
    byte 原版活动类型 = 2,
    byte 原版阵营分类 = 0,
    byte 原版AI分类 = 0,
    byte 原版行动序号 = byte.MaxValue,
    byte 原版行动状态位 = 0,
    byte 原版二次行动阶段标记 = 0,
    byte 装备交换禁止值 = 0,
    byte 原版兵种级别 = 2)
{
    /// <summary>人物尚未被剧本撤退命令真正移除，画面层仍应绘制。</summary>
    public bool 显示在战场 => 在场 && !隐藏;

    /// <summary>人物可以成为战斗规则的行动者或目标。HP归零后不再参与，但仍可留在画面上演出。</summary>
    public bool 参与战场 => 显示在战场 && HP > 0;
}

/// <summary>
/// 原版部署命令写入0x00492F90暂存区的一条记录。目标人物保存静态人物号，
/// 目标坐标使用可空值区分“无坐标目标”和有效的(0,0)。装备覆盖由0x48在
/// 正式战场单位实现化以前写入。0x46/0x47在命令执行时已经把最高四人平均、
/// 0x45全局修正和本记录修正结算成最终等级；0x5A不得重新读取这些输入。
/// </summary>
public sealed record 原版战场部署暂存记录(
    int 暂存槽号,
    int 静态人物号,
    byte 原版阵营分类,
    bool 隐藏,
    坐标 坐标,
    int 朝向,
    int 等级修正,
    byte 原版兵种级别,
    byte 原版AI活动类型,
    ushort? AI目标静态人物号,
    坐标? AI目标坐标,
    原版部署装备原始覆盖? 武器覆盖 = null,
    原版部署装备原始覆盖? 防具覆盖 = null,
    原版部署装备原始覆盖? 辅助覆盖 = null,
    int 原始人物代码 = -1,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    byte? 原版冻结部署等级 = null);

/// <summary>
/// 0x48写回部署暂存记录的原始BYTE。这里保存的是EEX装备代码和等级代码，
/// 不是提前生成的最终物品；最终职业与等级只在0x43BB06实现化时才确定。
/// </summary>
public sealed record 原版部署装备原始覆盖(
    byte 装备代码,
    byte 等级代码);

public sealed record 随机数状态(
    uint 全局随机状态,
    int[] 当前回合概率表,
    int 我方表位置,
    int 敌方表位置,
    战场阵营 当前使用方,
    long 随机消耗序号,
    string? 当前动作,
    int 攻击轮次,
    坐标? 目标位置,
    byte 概率来源阶段 = 0);

public sealed record 错误与诊断状态(
    bool 可以继续运行,
    string? 最近错误系统,
    string? 最近错误说明,
    string? 最近剧本文件,
    int? 最近命令全局序号,
    long? 最近命令原文件偏移,
    long 最近完整推进编号);
