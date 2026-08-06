using System.Text.Json;
using 引擎.数据.模组包;

namespace 引擎.核心.存档;

public static class 快照树协议
{
    public const string 协议 = "曹操传兼容引擎快照树/1";
    public const string 索引文件名 = "快照树索引.json";
    public const string 自动快照原因前缀 = "自动快照：";
}

public sealed record 快照附加信息(
    Guid 存档ID,
    string 名称,
    string 备注,
    DateTimeOffset 修改时间);

public sealed record 快照树索引(
    string 协议,
    IReadOnlyList<快照附加信息> 项目);

public sealed record 快照树节点(
    存档目录项 存档,
    string 名称,
    string 备注,
    int 深度,
    int 子节点数,
    bool 父节点缺失,
    bool 在当前路线,
    bool 是当前节点)
{
    public Guid? 存档ID => 存档.头?.存档ID;
}

public sealed record 快照树视图(
    IReadOnlyList<快照树节点> 节点,
    int 根节点数,
    int 分支数,
    long 总字节数);

public static class 快照树目录
{
    private static readonly JsonSerializerOptions Json选项 = new()
    {
        WriteIndented = true,
    };

    public static 快照树视图 建立(string 存档目录, Guid? 当前节点ID = null)
    {
        var 存档 = 新引擎存档目录.列出(存档目录);
        var 索引 = 读取索引(存档目录).项目.ToDictionary(项 => 项.存档ID);
        var 有效 = 存档.Where(项 => 项.头 is not null).ToArray();
        var 按ID = new Dictionary<Guid, 存档目录项>();
        foreach (var 项 in 有效)
        {
            if (!按ID.TryAdd(项.头!.存档ID, 项))
            {
                throw new InvalidDataException($"快照树发现重复存档ID：{项.头.存档ID}");
            }
        }

        var 子节点 = 有效
            .Where(项 => 项.头!.父存档ID is not null)
            .GroupBy(项 => 项.头!.父存档ID!.Value)
            .ToDictionary(
                组 => 组.Key,
                组 => 组.OrderBy(项 => 项.头!.创建时间).ThenBy(项 => 项.文件名, StringComparer.Ordinal).ToArray());
        var 当前路线 = 建立当前路线(按ID, 当前节点ID);
        var 结果 = new List<快照树节点>(存档.Count);
        var 已加入 = new HashSet<Guid>();

        foreach (var 根 in 有效
                     .Where(项 => 项.头!.父存档ID is null || !按ID.ContainsKey(项.头!.父存档ID!.Value))
                     .OrderBy(项 => 项.头!.创建时间)
                     .ThenBy(项 => 项.文件名, StringComparer.Ordinal))
        {
            加入子树(根, 0, 按ID, 子节点, 索引, 当前路线, 当前节点ID, 已加入, 结果);
        }

        if (已加入.Count != 有效.Length)
        {
            var 环节点 = 有效.First(项 => !已加入.Contains(项.头!.存档ID));
            throw new InvalidDataException($"快照树存在父节点循环：{环节点.头!.存档ID}");
        }

        foreach (var 损坏 in 存档.Where(项 => 项.头 is null))
        {
            结果.Add(new 快照树节点(损坏, "损坏的快照", 损坏.错误 ?? "", 0, 0, false, false, false));
        }

        return new 快照树视图(
            结果,
            有效.Count(项 => 项.头!.父存档ID is null || !按ID.ContainsKey(项.头!.父存档ID!.Value)),
            子节点.Values.Count(项 => 项.Length > 1),
            存档.Sum(项 => 项.文件字节数));
    }

    public static 快照树索引 读取索引(string 存档目录)
    {
        var 路径 = 索引路径(存档目录);
        if (!File.Exists(路径))
        {
            return new 快照树索引(快照树协议.协议, []);
        }

        var 索引 = JsonSerializer.Deserialize<快照树索引>(File.ReadAllText(路径), Json选项)
            ?? throw new InvalidDataException("快照树索引内容为空。");
        if (!string.Equals(索引.协议, 快照树协议.协议, StringComparison.Ordinal))
        {
            throw new InvalidDataException($"不支持的快照树索引协议：{索引.协议}");
        }

        return 索引 with { 项目 = 索引.项目 ?? [] };
    }

    public static void 更新名称和备注(
        string 存档目录,
        Guid 存档ID,
        string 名称,
        string 备注,
        DateTimeOffset 修改时间)
    {
        var 原索引 = 读取索引(存档目录);
        var 项目 = 原索引.项目.Where(项 => 项.存档ID != 存档ID).ToList();
        项目.Add(new 快照附加信息(
            存档ID,
            (名称 ?? "").Trim(),
            (备注 ?? "").Trim(),
            修改时间));
        写入索引(存档目录, new 快照树索引(快照树协议.协议, 项目.OrderBy(项 => 项.存档ID).ToArray()));
    }

    public static IReadOnlyList<string> 删除分支(string 存档目录, Guid 根存档ID)
    {
        var 存档 = 新引擎存档目录.列出(存档目录);
        var 按ID = 存档.Where(项 => 项.头 is not null).ToDictionary(项 => 项.头!.存档ID);
        if (!按ID.ContainsKey(根存档ID))
        {
            throw new InvalidDataException($"找不到要删除的快照：{根存档ID}");
        }

        var 子节点 = 按ID.Values
            .Where(项 => 项.头!.父存档ID is not null)
            .GroupBy(项 => 项.头!.父存档ID!.Value)
            .ToDictionary(组 => 组.Key, 组 => 组.Select(项 => 项.头!.存档ID).ToArray());
        var 待删 = new List<Guid>();
        收集后代(根存档ID, 子节点, new HashSet<Guid>(), 待删);
        var 路径 = new List<string>(待删.Count);
        foreach (var ID in 待删)
        {
            var 项 = 按ID[ID];
            新引擎存档目录.删除(存档目录, 项.文件路径);
            路径.Add(项.文件路径);
        }

        var 原索引 = 读取索引(存档目录);
        var 删除集合 = 待删.ToHashSet();
        写入索引(
            存档目录,
            原索引 with { 项目 = 原索引.项目.Where(项 => !删除集合.Contains(项.存档ID)).ToArray() });
        return 路径;
    }

    private static void 加入子树(
        存档目录项 当前,
        int 深度,
        IReadOnlyDictionary<Guid, 存档目录项> 按ID,
        IReadOnlyDictionary<Guid, 存档目录项[]> 子节点,
        IReadOnlyDictionary<Guid, 快照附加信息> 索引,
        IReadOnlySet<Guid> 当前路线,
        Guid? 当前节点ID,
        HashSet<Guid> 已加入,
        List<快照树节点> 结果)
    {
        var ID = 当前.头!.存档ID;
        if (!已加入.Add(ID))
        {
            throw new InvalidDataException($"快照树存在父节点循环：{ID}");
        }

        索引.TryGetValue(ID, out var 附加);
        var 名称 = string.IsNullOrWhiteSpace(附加?.名称)
            ? (string.IsNullOrWhiteSpace(当前.头.玩家备注) ? 当前.头.保存原因 : 当前.头.玩家备注)
            : 附加.名称;
        结果.Add(new 快照树节点(
            当前,
            名称,
            附加?.备注 ?? "",
            深度,
            子节点.GetValueOrDefault(ID)?.Length ?? 0,
            当前.头.父存档ID is Guid 父 && !按ID.ContainsKey(父),
            当前路线.Contains(ID),
            当前节点ID == ID));
        if (!子节点.TryGetValue(ID, out var 子项))
        {
            return;
        }

        foreach (var 子 in 子项)
        {
            加入子树(子, 深度 + 1, 按ID, 子节点, 索引, 当前路线, 当前节点ID, 已加入, 结果);
        }
    }

    private static HashSet<Guid> 建立当前路线(
        Dictionary<Guid, 存档目录项> 按ID,
        Guid? 当前节点ID)
    {
        var 结果 = new HashSet<Guid>();
        var 当前 = 当前节点ID;
        while (当前 is Guid ID && 按ID.TryGetValue(ID, out var 项))
        {
            if (!结果.Add(ID))
            {
                throw new InvalidDataException($"快照树当前路线存在循环：{ID}");
            }
            当前 = 项.头!.父存档ID;
        }
        return 结果;
    }

    private static void 收集后代(
        Guid 当前,
        IReadOnlyDictionary<Guid, Guid[]> 子节点,
        HashSet<Guid> 已访问,
        List<Guid> 结果)
    {
        if (!已访问.Add(当前))
        {
            throw new InvalidDataException($"快照树存在父节点循环：{当前}");
        }
        if (子节点.TryGetValue(当前, out var 子项))
        {
            foreach (var 子 in 子项)
            {
                收集后代(子, 子节点, 已访问, 结果);
            }
        }
        结果.Add(当前);
    }

    private static string 索引路径(string 存档目录) =>
        Path.Combine(Path.GetFullPath(存档目录), 快照树协议.索引文件名);

    private static void 写入索引(string 存档目录, 快照树索引 索引)
    {
        var 目录 = Path.GetFullPath(存档目录);
        Directory.CreateDirectory(目录);
        var 路径 = 索引路径(目录);
        var 临时 = $"{路径}.未完成";
        File.WriteAllText(临时, JsonSerializer.Serialize(索引, Json选项));
        File.Move(临时, 路径, overwrite: true);
    }
}
