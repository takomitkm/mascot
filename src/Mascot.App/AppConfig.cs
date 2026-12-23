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

    [JsonPropertyName("hotkeyEnabled")]
    public bool HotkeyEnabled { get; set; }

    [JsonPropertyName("clickThrough")]
    public bool ClickThrough { get; set; }

    /// <summary>Animation frame-rate overrides by animation kind name (e.g. "IDLE": 8).</summary>
    [JsonPropertyName("frameRates")]
    public Dictionary<string, int> FrameRates { get; set; } = new(StringComparer.OrdinalIgnoreCase);

    /// <summary>Lines spoken at startup (random pick among enabled).</summary>
    [JsonPropertyName("startLines")]
    public List<EventLine> StartLines { get; set; } = new();

    /// <summary>Lines spoken on a normal click (random pick among enabled; empty = pack phrase).</summary>
    [JsonPropertyName("clickLines")]
    public List<EventLine> ClickLines { get; set; } = new();

    /// <summary>Lines spoken when dragging starts (random pick among enabled; empty = silent).</summary>
    [JsonPropertyName("dragLines")]
    public List<EventLine> DragLines { get; set; } = new();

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

    public void Save(string path)
    {
        string? dir = Path.GetDirectoryName(path);
        if (!string.IsNullOrEmpty(dir))
        {
            Directory.CreateDirectory(dir);
        }

        using FileStream stream = File.Create(path);
        JsonSerializer.Serialize(stream, this, Options);
    }
}
