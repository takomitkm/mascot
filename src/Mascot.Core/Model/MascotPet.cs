namespace Mascot.Core;

/// <summary>Mutable runtime state of one pet (framework's MPet).</summary>
public sealed class MascotPet
{
    public MascotPack? Pack { get; set; }

    public AnimationKind Current { get; set; }

    public int FrameIndex { get; set; }

    public uint Tick { get; set; }

    public int X { get; set; }

    public int Y { get; set; }

    public int Vx { get; set; }

    public int Vy { get; set; }
}
