namespace Mascot.Core;

/// <summary>Resource pack: the only thing that changes between franchises (framework's MPack).</summary>
public sealed class MascotPack
{
    public MascotPack(
        string id,
        string title,
        int frameWidth,
        int frameHeight,
        IReadOnlyList<MascotAnimation> animations,
        IReadOnlyList<AudioClip> audio,
        IReadOnlyList<int?> voiceMap)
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
        Animations = animations ?? throw new ArgumentNullException(nameof(animations));
        Audio = audio ?? throw new ArgumentNullException(nameof(audio));
        VoiceMap = voiceMap ?? throw new ArgumentNullException(nameof(voiceMap));
    }

    public string Id { get; }

    public string Title { get; }

    public int FrameWidth { get; }

    public int FrameHeight { get; }

    public IReadOnlyList<MascotAnimation> Animations { get; }

    public IReadOnlyList<AudioClip> Audio { get; }

    /// <summary>Phrase id to audio index; null means no voice.</summary>
    public IReadOnlyList<int?> VoiceMap { get; }
}
