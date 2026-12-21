namespace Mascot.Core;

/// <summary>Pure runtime operations, faithful to the framework's mp_* contract.</summary>
public static class MascotRuntime
{
    public static void Init(MascotPet pet, MascotPack pack)
    {
        ArgumentNullException.ThrowIfNull(pet);
        ArgumentNullException.ThrowIfNull(pack);

        pet.Pack = pack;
        pet.Current = AnimationKind.Idle;
        pet.FrameIndex = 0;
        pet.Tick = 0;
        pet.X = 0;
        pet.Y = 0;
        pet.Vx = 0;
        pet.Vy = 0;
    }

    public static void SetAnimation(MascotPet pet, AnimationKind kind)
    {
        ArgumentNullException.ThrowIfNull(pet);

        if ((int)kind < 0 || (int)kind >= AnimationKinds.Count)
        {
            return;
        }

        if (pet.Pack is null)
        {
            return;
        }

        if ((int)kind >= pet.Pack.Animations.Count)
        {
            return;
        }

        pet.Current = kind;
        pet.FrameIndex = 0;
    }

    public static void Tick(MascotPet pet)
    {
        ArgumentNullException.ThrowIfNull(pet);

        pet.Tick++;
        MascotPack? pack = pet.Pack;
        if (pack is null)
        {
            return;
        }

        if ((int)pet.Current >= pack.Animations.Count)
        {
            return;
        }

        MascotAnimation anim = pack.Animations[(int)pet.Current];
        if (anim.Frames.Count == 0)
        {
            pet.FrameIndex = 0;
            return;
        }

        pet.FrameIndex++;
        if (pet.FrameIndex >= anim.Frames.Count)
        {
            pet.FrameIndex = 0;
        }

        if (pet.Current == AnimationKind.Walk)
        {
            pet.X += pet.Vx;
            pet.Y += pet.Vy;
        }
    }

    public static MascotFrame? CurrentFrame(MascotPet pet)
    {
        ArgumentNullException.ThrowIfNull(pet);

        MascotPack? pack = pet.Pack;
        if (pack is null || (int)pet.Current >= pack.Animations.Count)
        {
            return null;
        }

        MascotAnimation anim = pack.Animations[(int)pet.Current];
        if (pet.FrameIndex < 0 || pet.FrameIndex >= anim.Frames.Count)
        {
            return null;
        }

        return anim.Frames[pet.FrameIndex];
    }

    public static AudioClip? Voice(MascotPet pet, int phraseId)
    {
        ArgumentNullException.ThrowIfNull(pet);

        MascotPack? pack = pet.Pack;
        if (pack is null || phraseId < 0 || phraseId >= pack.VoiceMap.Count)
        {
            return null;
        }

        int? index = pack.VoiceMap[phraseId];
        if (index is null || index.Value < 0 || index.Value >= pack.Audio.Count)
        {
            return null;
        }

        return pack.Audio[index.Value];
    }
}
