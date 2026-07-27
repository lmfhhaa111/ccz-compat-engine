using 引擎.导入.当前版本;
using 引擎.导入.模组包;
using 引擎.数据;

Console.WriteLine($"曹操传兼容引擎模组导入器 {引擎版本.当前版本}");
if (args.Length != 2)
{
    Console.Error.WriteLine("用法：模组导入器 <原MOD目录> <新MOD包目录>");
    return 2;
}

var 导入 = 新金庸全部E5导入器.尝试从目录导入(args[0]);
if (!导入.成功)
{
    foreach (var 问题 in 导入.问题)
    {
        Console.Error.WriteLine($"{问题.代码}: {问题.说明}");
    }

    return 1;
}

var 写出 = 新金庸MOD包写入器.尝试写出(导入.值!, args[1], DateTimeOffset.UtcNow);
if (!写出.成功)
{
    foreach (var 问题 in 写出.问题)
    {
        Console.Error.WriteLine($"{问题.代码}: {问题.说明}");
    }

    return 1;
}

Console.WriteLine($"导入成功：{Path.GetFullPath(args[1])}");
Console.WriteLine($"原始E5文件：{写出.值!.原始文件.Count}");
Console.WriteLine($"转换数据文件：{写出.值.转换数据.Count}");
Console.WriteLine($"MOD内容SHA256：{写出.值.模组内容SHA256}");
return 0;
