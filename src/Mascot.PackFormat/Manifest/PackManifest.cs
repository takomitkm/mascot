using System.Text.Json.Serialization;

namespace Mascot.PackFormat.Manifest;

internal sealed class PackManifest
{
    [JsonPropertyName("schemaVersion")]
    public int SchemaVersion { get; set; }

    [JsonPropertyName("id")]
    public string? Id { get; set; }

    [JsonPropertyName("title")]
    public string? Title { get; set; }

    [JsonPropertyName("frameSize")]
    public FrameSizeJson? FrameSize { get; set; }

    [JsonPropertyName("animations")]
    public List<AnimationJson>? Animations { get; set; }

    [JsonPropertyName("audio")]
    public List<AudioJson>? Audio { get; set; }

    [JsonPropertyName("phrases")]
    public List<string>? Phrases { get; set; }

    [JsonPropertyName("voiceMap")]
    public List<int?>? VoiceMap { get; set; }

    [JsonPropertyName("scripts")]
    public List<ScriptJson>? Scripts { get; set; }
}

internal sealed class FrameSizeJson
{
    [JsonPropertyName("width")]
    public int Width { get; set; }

    [JsonPropertyName("height")]
    public int Height { get; set; }
}

internal sealed class AnimationJson
{
    [JsonPropertyName("kind")]
    public string? Kind { get; set; }

    [JsonPropertyName("frameRate")]
    public int FrameRate { get; set; }

    [JsonPropertyName("playOnce")]
    public bool PlayOnce { get; set; }

    [JsonPropertyName("frames")]
    public List<FrameJson>? Frames { get; set; }
}

internal sealed class FrameJson
{
    [JsonPropertyName("file")]
    public string? File { get; set; }

    [JsonPropertyName("sheet")]
    public SheetJson? Sheet { get; set; }
}

public sealed class SheetJson
{
    [JsonPropertyName("columns")]
    public int Columns { get; set; }

    [JsonPropertyName("rows")]
    public int Rows { get; set; }

    [JsonPropertyName("take")]
    public int Take { get; set; }
}

internal sealed class AudioJson
{
    [JsonPropertyName("id")]
    public string? Id { get; set; }

    [JsonPropertyName("file")]
    public string? File { get; set; }
}

internal sealed class ScriptJson
{
    [JsonPropertyName("id")]
    public string? Id { get; set; }

    [JsonPropertyName("title")]
    public string? Title { get; set; }

    [JsonPropertyName("lines")]
    public List<ScriptLineJson>? Lines { get; set; }
}

internal sealed class ScriptLineJson
{
    [JsonPropertyName("text")]
    public string? Text { get; set; }

    [JsonPropertyName("voice")]
    public int? Voice { get; set; }
}
