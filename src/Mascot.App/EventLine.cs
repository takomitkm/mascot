using System.Text.Json.Serialization;

namespace Mascot.App;
/// <summary>One configurable text + external voice line for an interaction event.</summary>
public sealed class EventLine
{
    [JsonPropertyName("enabled")]
    public bool Enabled { get; set; } = true;

    [JsonPropertyName("text")]
    public string? Text { get; set; }

    [JsonPropertyName("voice")]
    public string? Voice { get; set; }

    /// <summary>Picks a random enabled line, or null when none are enabled.</summary>
    public static EventLine? PickEnabled(IReadOnlyList<EventLine> lines, Random random)
    {
        ArgumentNullException.ThrowIfNull(lines);
        ArgumentNullException.ThrowIfNull(random);

        List<EventLine> enabled = lines.Where(static l => l.Enabled).ToList();
        return enabled.Count == 0 ? null : enabled[random.Next(enabled.Count)];
    }
}
