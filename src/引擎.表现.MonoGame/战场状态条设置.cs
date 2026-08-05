using System.Text.Json;

namespace 引擎.表现.MonoGame;

public sealed record 战场状态条设置(
    int 每条高度 = 5,
    bool 显示HP = true,
    bool 显示MP = true,
    bool 显示SP = true,
    bool 显示经验 = true)
{
    public const int 最小高度 = 3;
    public const int 最大高度 = 12;

    public static 战场状态条设置 默认 { get; } = new();

    public 战场状态条设置 标准化() => this with
    {
        每条高度 = Math.Clamp(每条高度, 最小高度, 最大高度),
    };

    public int 显示项数 =>
        (显示HP ? 1 : 0)
        + (显示MP ? 1 : 0)
        + (显示SP ? 1 : 0)
        + (显示经验 ? 1 : 0);
}

public static class 战场状态条设置存储
{
    private static readonly JsonSerializerOptions Json选项 = new()
    {
        WriteIndented = true,
    };

    public static string 文件路径 => Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        "曹操传兼容引擎",
        "界面设置.json");

    public static 战场状态条设置 读取()
    {
        try
        {
            if (!File.Exists(文件路径))
            {
                return 战场状态条设置.默认;
            }

            var 设置 = JsonSerializer.Deserialize<战场状态条设置>(
                File.ReadAllText(文件路径),
                Json选项);
            return (设置 ?? 战场状态条设置.默认).标准化();
        }
        catch (Exception 异常) when (异常 is IOException or UnauthorizedAccessException or JsonException)
        {
            return 战场状态条设置.默认;
        }
    }

    public static void 保存(战场状态条设置 设置)
    {
        var 目录 = Path.GetDirectoryName(文件路径)
            ?? throw new InvalidOperationException("界面设置目录无效。");
        Directory.CreateDirectory(目录);
        File.WriteAllText(
            文件路径,
            JsonSerializer.Serialize(设置.标准化(), Json选项));
    }
}
