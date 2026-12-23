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

    /// <summary>Overrides the spoken bubble text on a normal click (empty = use the pack phrase).</summary>
    [JsonPropertyName("clickText")]
    public string? ClickText { get; set; }

    /// <summary>External voice file (.wav / .mp3) played on a normal click (empty = pack voice).</summary>
    [JsonPropertyName("clickVoice")]
    public string? ClickVoice { get; set; }

    /// <summary>Overrides the spoken bubble text when dragging starts (empty = no bubble).</summary>
    [JsonPropertyName("dragText")]
    public string? DragText { get; set; }

    /// <summary>External voice file (.wav / .mp3) played when dragging starts (empty = silent).</summary>
    [JsonPropertyName("dragVoice")]
    public string? DragVoice { get; set; }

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
