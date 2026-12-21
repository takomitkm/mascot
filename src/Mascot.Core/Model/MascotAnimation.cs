namespace Mascot.Core;

/// <summary>One animation; frames are owned by the pack.</summary>
public sealed class MascotAnimation
{
    public MascotAnimation(AnimationKind kind, int frameRate, IReadOnlyList<MascotFrame> frames, bool playOnce = false)
    {
        if (frameRate <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(frameRate), "Frame rate must be positive.");
        }

        Kind = kind;
        FrameRate = frameRate;
        Frames = frames ?? throw new ArgumentNullException(nameof(frames));
        PlayOnce = playOnce;
    }

    public AnimationKind Kind { get; }

    public int FrameRate { get; }

    public IReadOnlyList<MascotFrame> Frames { get; }

    /// <summary>Host-level extension: after one pass the app returns the pet to Idle.</summary>
    public bool PlayOnce { get; }
}
