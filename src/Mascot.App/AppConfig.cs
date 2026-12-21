using System.Text.Json;
using System.Text.Json.Serialization;

namespace Mascot.App;

public sealed class AppConfig
{
    [JsonPropertyName("packPath")]
    public string? PackPath { get; set; }

    [JsonPropertyName("scale")]
    public double Scale { get; set; } = 1.0;

    [JsonPropertyName("alwaysOnTop")]
    public bool AlwaysOnTop { get; set; } = true;

    private static readonly JsonSerializerOptions Options = new()
    {
        // Accept both the documented camelCase keys and PascalCase spellings.
        PropertyNameCaseInsensitive = true,
    };

    public static AppConfig Load(string path)
    {
        if (!File.Exists(path))
        {
            return new AppConfig();
        }

        try
        {
            using FileStream stream = File.OpenRead(path);
            return JsonSerializer.Deserialize<AppConfig>(stream, Options) ?? new AppConfig();
        }
        catch (JsonException)
        {
            return new AppConfig();
        }
    }
}
