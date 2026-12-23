namespace Mascot.Core;

/// <summary>Resource pack: the only thing that changes between different pets.</summary>
public sealed class MascotPack
{
    private readonly MascotAnimation[] _animations;

    public MascotPack(
        string id,
        string title,
        int frameWidth,
        int frameHeight,
        IReadOnlyList<MascotAnimation> animations,
        IReadOnlyList<AudioClip> audio,
        IReadOnlyList<int?> voiceMap,
        IReadOnlyList<string>? phrases = null,
        IReadOnlyList<MascotScript>? scripts = null)
    {
        if (string.IsNullOrWhiteSpace(id))
        {
            throw new ArgumentException("Pack id is required.", nameof(id));
        }

        if (frameWidth <= 0 || frameHeight <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(frameWidth), "Frame size must be positive.");
        }

        Id = id;
        Title = string.IsNullOrWhiteSpace(title) ? id : title;
        FrameWidth = frameWidth;
        FrameHeight = frameHeight;
        _animations = (animations ?? throw new ArgumentNullException(nameof(animations))).ToArray();
        Audio = audio ?? throw new ArgumentNullException(nameof(audio));
        VoiceMap = voiceMap ?? throw new ArgumentNullException(nameof(voiceMap));
        Phrases = phrases ?? Array.Empty<string>();
        Scripts = scripts ?? Array.Empty<MascotScript>();
    }

    public string Id { get; }

    public string Title { get; }

    public int FrameWidth { get; }

    public int FrameHeight { get; }

    public IReadOnlyList<MascotAnimation> Animations => _animations;

    /// <summary>Apply a runtime frame-rate override without replacing the whole pack.</summary>
    public void SetFrameRate(AnimationKind kind, int frameRate)
    {
        int index = (int)kind;
        if (index < 0 || index >= _animations.Length)
        {
            return;
        }

        MascotAnimation current = _animations[index];
        _animations[index] = new MascotAnimation(current.Kind, frameRate, current.Frames, current.PlayOnce);
    }

    public IReadOnlyList<AudioClip> Audio { get; }

    /// <summary>Phrase id to audio index; null means no voice.</summary>
    public IReadOnlyList<int?> VoiceMap { get; }

    /// <summary>Spoken text per phrase id (may be fewer entries than VoiceMap).</summary>
    public IReadOnlyList<string> Phrases { get; }

    /// <summary>Optional sequential dialogues triggered by double-clicking the pet.</summary>
    public IReadOnlyList<MascotScript> Scripts { get; }
}
