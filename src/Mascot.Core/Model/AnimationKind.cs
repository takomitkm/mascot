namespace Mascot.Core;

/// <summary>Animation kinds, mirroring the framework's MANIM_* contract.</summary>
public enum AnimationKind : byte
{
    Idle = 0,
    Walk = 1,
    Click = 2,
    Dance = 3,
    Sleep = 4,
    Held = 5,
}

/// <summary>Number of valid animation kinds (the framework's MANIM_COUNT sentinel).</summary>
public static class AnimationKinds
{
    public const int Count = 6;
}
