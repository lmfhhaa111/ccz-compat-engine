using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace 引擎.数据.模组包;

public static class 模组包Json
{
    private static readonly JsonSerializerOptions 选项 = 创建选项();

    public static byte[] 序列化<T>(T 值)
    {
        ArgumentNullException.ThrowIfNull(值);
        var Json = JsonSerializer.Serialize(值, 选项);
        return Encoding.UTF8.GetBytes($"{Json}\n");
    }

    public static T 反序列化<T>(ReadOnlySpan<byte> Utf8)
    {
        var 值 = JsonSerializer.Deserialize<T>(Utf8, 选项);
        return 值 ?? throw new InvalidDataException("JSON内容为空或不能还原成指定数据。");
    }

    private static JsonSerializerOptions 创建选项()
    {
        var Json选项 = new JsonSerializerOptions
        {
            Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
            RespectRequiredConstructorParameters = true,
            WriteIndented = true,
        };
        Json选项.Converters.Add(new JsonStringEnumConverter());
        return Json选项;
    }
}
