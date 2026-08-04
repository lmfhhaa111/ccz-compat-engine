namespace 引擎.对照;

public sealed record 功能证据(string 文件, string 包含);

public sealed record 功能审计项(
    string 编号,
    string 分类,
    string 功能,
    string 范围,
    string 状态,
    string[] 原版依据,
    功能证据[] 入口证据,
    功能证据[] 执行证据,
    功能证据[] 状态写回证据,
    功能证据[] 测试证据,
    功能证据[] 现状证据,
    string[] 缺口);

public sealed record 功能审计清单(
    string 协议,
    string 名称,
    string 说明,
    功能审计项[] 功能);

public sealed record 功能审计结果(
    string 协议,
    string 名称,
    string 说明,
    DateTimeOffset 生成时间,
    IReadOnlyList<功能审计项> 功能)
{
    public IReadOnlyDictionary<string, int> 按状态统计 => 功能
        .GroupBy(项 => 项.状态)
        .OrderBy(组 => 组.Key, StringComparer.Ordinal)
        .ToDictionary(组 => 组.Key, 组 => 组.Count(), StringComparer.Ordinal);
}
