using System.Text.Json;
using Mascot.Core;
using Mascot.PackFormat.Manifest;

namespace Mascot.PackFormat;

/// <summary>Loads an external resource pack directory (PNG/WAV + manifest.json).</summary>
public sealed class DirectoryPackSource : IPackSource
{
    private const int MaxFrameDimension = 4096;
    private const int MaxFrameRate = 60;
    private const long MaxPngBytes = 64L * 1024 * 1024;
    private const long MaxWavBytes = 64L * 1024 * 1024;
    private const long MaxTotalDecodedBytes = 256L * 1024 * 1024;

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = false,
        ReadCommentHandling = JsonCommentHandling.Skip,
        AllowTrailingCommas = true,
    };

    private readonly string _packRoot;

    public DirectoryPackSource(string packRoot)
    {
        if (string.IsNullOrWhiteSpace(packRoot))
        {
            throw new ArgumentException("Pack root is required.", nameof(packRoot));
        }

        _packRoot = Path.GetFullPath(packRoot);
    }

    public MascotPack Load(CancellationToken cancellationToken = default)
    {
        string manifestPath = Path.Combine(_packRoot, "manifest.json");
        if (!File.Exists(manifestPath))
        {
            throw new PackValidationException($"No manifest.json in pack: {_packRoot}");
        }

        PackManifest manifest;
        try
        {
            using FileStream stream = File.OpenRead(manifestPath);
            manifest = JsonSerializer.Deserialize<PackManifest>(stream, JsonOptions)
                ?? throw new PackValidationException("manifest.json is empty.");
        }
        catch (JsonException ex)
        {
            throw new PackValidationException($"manifest.json is not valid JSON: {ex.Message}");
        }

        var problems = new List<string>();
        ValidateBasic(manifest, problems);
        if (problems.Count > 0)
        {
            throw new PackValidationException("Invalid resource pack.", problems);
        }

        int width = manifest.FrameSize!.Width;
        int height = manifest.FrameSize.Height;
        long decoded = 0;

        // Animations are indexed by AnimationKind, so keep one slot per kind.
        var slots = new MascotAnimation?[AnimationKinds.Count];

        foreach (AnimationJson anim in manifest.Animations!)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var frames = new List<MascotFrame>();
            foreach (FrameJson frame in anim.Frames!)
            {
                string full = PackPathResolver.Resolve(_packRoot, frame.File!, ".png");
                var fileInfo = new FileInfo(full);
                if (fileInfo.Length > MaxPngBytes)
                {
                    throw new PackValidationException($"PNG too large: {frame.File}");
                }

                IReadOnlyList<MascotFrame> decodedFrames = PngFrameDecoder.Decode(full, width, height, frame.Sheet);
                foreach (MascotFrame f in decodedFrames)
                {
                    decoded += f.Rgb.LongLength + f.Alpha.LongLength;
                    if (decoded > MaxTotalDecodedBytes)
                    {
                        throw new PackValidationException("Pack exceeds decoded memory budget.");
                    }

                    frames.Add(f);
                }
            }

            if (!TryParseKind(anim.Kind, out AnimationKind kind))
            {
                throw new PackValidationException($"Unknown animation kind: {anim.Kind}");
            }

            slots[(int)kind] = new MascotAnimation(kind, anim.FrameRate, frames, anim.PlayOnce);
        }

        var animations = new List<MascotAnimation>(AnimationKinds.Count);
        for (int i = 0; i < AnimationKinds.Count; i++)
        {
            AnimationKind kind = (AnimationKind)i;
            animations.Add(slots[i] ?? new MascotAnimation(kind, 1, Array.Empty<MascotFrame>()));
        }

        var audio = new List<AudioClip>();
        foreach (AudioJson clip in manifest.Audio!)
        {
            cancellationToken.ThrowIfCancellationRequested();
            string full = PackPathResolver.Resolve(_packRoot, clip.File!, ".wav");
            var fileInfo = new FileInfo(full);
            if (fileInfo.Length > MaxWavBytes)
            {
                throw new PackValidationException($"WAV too large: {clip.File}");
            }

            audio.Add(WavDecoder.Decode(full));
        }

        var voiceMap = new List<int?>();
        foreach (int? index in manifest.VoiceMap!)
        {
            if (index is not null && (index.Value < 0 || index.Value >= audio.Count))
            {
                throw new PackValidationException($"voiceMap index out of range: {index.Value}");
            }

            voiceMap.Add(index);
        }

        // phrases[] is the spoken text per phrase id; more entries than voiceMap
        // slots are tolerated (extra labels), fewer means later ids have no text.
        List<string> phrases = manifest.Phrases ?? new List<string>();

        var scripts = new List<MascotScript>();
        var scriptIds = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (ScriptJson script in manifest.Scripts ?? new List<ScriptJson>())
        {
            cancellationToken.ThrowIfCancellationRequested();
            if (string.IsNullOrWhiteSpace(script.Id) ||
                !script.Id.All(static c => char.IsAsciiLetterLower(c) || char.IsAsciiDigit(c) || c == '-') ||
                !scriptIds.Add(script.Id))
            {
                throw new PackValidationException($"Invalid or duplicate script id: {script.Id}");
            }

            if (script.Lines is null || script.Lines.Count == 0)
            {
                throw new PackValidationException($"Script lines must be non-empty: {script.Id}");
            }

            var lines = new List<ScriptLine>(script.Lines.Count);
            foreach (ScriptLineJson line in script.Lines)
            {
                if (string.IsNullOrWhiteSpace(line.Text))
                {
                    throw new PackValidationException($"Script line text is required: {script.Id}");
                }

                if (line.Voice is not null && (line.Voice.Value < 0 || line.Voice.Value >= audio.Count))
                {
                    throw new PackValidationException($"Script voice index out of range: {line.Voice.Value}");
                }

                lines.Add(new ScriptLine(line.Text, line.Voice));
            }

            scripts.Add(new MascotScript(script.Id, script.Title ?? script.Id, lines));
        }

        return new MascotPack(manifest.Id!, manifest.Title ?? manifest.Id!, width, height, animations, audio, voiceMap, phrases, scripts);
    }

    /// <summary>
    /// Parses an animation kind by name only. Enum.TryParse also accepts numeric
    /// strings (e.g. "99"), which would yield an undefined value and index past the
    /// animation slot array; reject those here. Single source of truth for both
    /// validation and load.
    /// </summary>
    private static bool TryParseKind(string? value, out AnimationKind kind)
    {
        kind = default;
        if (string.IsNullOrWhiteSpace(value))
        {
            return false;
        }

        if (!Enum.TryParse(value, ignoreCase: true, out kind))
        {
            return false;
        }

        return (int)kind >= 0 && (int)kind < AnimationKinds.Count;
    }

    private static void ValidateBasic(PackManifest manifest, List<string> problems)
    {
        if (manifest.SchemaVersion != 1)
        {
            problems.Add("schemaVersion must be 1.");
        }

        if (string.IsNullOrWhiteSpace(manifest.Id) ||
            !manifest.Id.All(static c => char.IsAsciiLetterLower(c) || char.IsAsciiDigit(c) || c == '-'))
        {
            problems.Add("id must match [a-z0-9-]+.");
        }

        if (manifest.FrameSize is null || manifest.FrameSize.Width is < 1 or > MaxFrameDimension ||
            manifest.FrameSize.Height is < 1 or > MaxFrameDimension)
        {
            problems.Add($"frameSize dimensions must be 1..{MaxFrameDimension}.");
        }

        if (manifest.Animations is null || manifest.Animations.Count == 0)
        {
            problems.Add("animations must be non-empty.");
        }
        else
        {
            var kinds = new HashSet<AnimationKind>();
            foreach (AnimationJson anim in manifest.Animations)
            {
                if (!TryParseKind(anim.Kind, out AnimationKind kind))
                {
                    problems.Add($"Unknown animation kind: {anim.Kind}");
                    continue;
                }

                if (!kinds.Add(kind))
                {
                    problems.Add($"Duplicate animation kind: {anim.Kind}");
                }

                if (anim.FrameRate is < 1 or > MaxFrameRate)
                {
                    problems.Add($"frameRate out of range for {anim.Kind}: {anim.FrameRate}");
                }

                if (anim.Frames is null || anim.Frames.Count == 0)
                {
                    problems.Add($"frames must be non-empty for {anim.Kind}.");
                }
                else
                {
                    foreach (FrameJson frame in anim.Frames)
                    {
                        if (string.IsNullOrWhiteSpace(frame.File))
                        {
                            problems.Add($"frame file is required for {anim.Kind}.");
                        }
                    }
                }
            }
        }

        if (manifest.Audio is null)
        {
            problems.Add("audio must be present (may be empty).");
        }

        if (manifest.VoiceMap is null)
        {
            problems.Add("voiceMap must be present (may be empty).");
        }
    }
}
