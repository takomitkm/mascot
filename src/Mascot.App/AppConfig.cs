using System.Text.Json;

namespace Mascot.App;

public sealed class AppConfig
{
    public string? PackPath { get; set; }

    public double Scale { get; set; } = 1.0;

    public bool AlwaysOnTop { get; set; } = true;

    public static AppConfig Load(string path)
    {
        if (!File.Exists(path))
        {
            return new AppConfig();
        }

        try
        {
            using FileStream stream = File.OpenRead(path);
            return JsonSerializer.Deserialize<AppConfig>(stream) ?? new AppConfig();
        }
        catch (JsonException)
        {
            return new AppConfig();
        }
    }
}
