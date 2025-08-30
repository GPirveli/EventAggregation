using System.Text.Json;
namespace Shared.Util;
public static class JsonUtil
{
    public static readonly JsonSerializerOptions Options = new(JsonSerializerDefaults.Web) { WriteIndented = true };
    public static string Serialize<T>(T obj) => JsonSerializer.Serialize(obj, Options);
    public static T? Deserialize<T>(string json) => JsonSerializer.Deserialize<T>(json, Options);
}
