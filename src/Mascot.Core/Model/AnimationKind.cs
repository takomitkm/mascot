namespace Mascot.Core;

/// <summary>Animation kinds supported by the runtime.</summary>
public enum AnimationKind : byte
{
    Idle = 0,
    Walk = 1,
    Click = 2,
    Dance = 3,
    Sleep = 4,
    Held = 5,
}

/// <summary>Number of valid animation kinds.</summary>
public static class AnimationKinds
{
    public const int Count = 6;
}
