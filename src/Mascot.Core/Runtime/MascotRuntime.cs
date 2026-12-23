namespace Mascot.Core;

/// <summary>Pure runtime operations over a pet and its pack.</summary>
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

    /// <summary>
    /// Returns true when a play-once animation has shown all of its frames and the
    /// caller should switch back to Idle. Call after presenting a frame, passing how
    /// many frames of the current animation have been presented so far. Counting
    /// presented frames (instead of inspecting FrameIndex) keeps a single-frame
    /// animation visible for one full interval before returning to Idle.
    /// </summary>
    public static bool ShouldReturnToIdle(MascotAnimation anim, int framesPresented)
    {
        return anim.PlayOnce && anim.Frames.Count > 0 && framesPresented >= anim.Frames.Count;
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

    /// <summary>
    /// Picks a random phrase id that has both a voice mapping and non-empty spoken
    /// text. Deterministic given <paramref name="random"/>; pass a seeded instance
    /// in tests. Returns null when the pack has no speakable phrase at all.
    /// </summary>
    public static int? PickPhrase(MascotPet pet, Random random)
    {
        ArgumentNullException.ThrowIfNull(pet);
        ArgumentNullException.ThrowIfNull(random);

        MascotPack? pack = pet.Pack;
        if (pack is null)
        {
            return null;
        }

        List<int> candidates = new();
        int count = Math.Min(pack.VoiceMap.Count, pack.Phrases.Count);
        for (int id = 0; id < count; id++)
        {
            if (string.IsNullOrWhiteSpace(pack.Phrases[id]) || pack.VoiceMap[id] is null)
            {
                continue;
            }

            candidates.Add(id);
        }

        if (candidates.Count == 0)
        {
            return null;
        }

        return candidates[random.Next(candidates.Count)];
    }

    /// <summary>
    /// Returns the next line of a sequential pack script, wrapping around at the end.
    /// Advances <paramref name="cursor"/> in place (reset to 0 on the first line).
    /// Returns null when the pack has no scripts, the id is unknown, or the script is empty.
    /// </summary>
    public static ScriptLine? NextScriptLine(MascotPet pet, string scriptId, ref int cursor)
    {
        ArgumentNullException.ThrowIfNull(pet);

        MascotPack? pack = pet.Pack;
        if (pack is null || string.IsNullOrWhiteSpace(scriptId))
        {
            return null;
        }

        MascotScript? script = null;
        foreach (MascotScript candidate in pack.Scripts)
        {
            if (string.Equals(candidate.Id, scriptId, StringComparison.OrdinalIgnoreCase))
            {
                script = candidate;
                break;
            }
        }
        if (script is null || script.Lines.Count == 0)
        {
            return null;
        }

        if (cursor < 0)
        {
            cursor = 0;
        }

        ScriptLine line = script.Lines[cursor % script.Lines.Count];
        cursor = (cursor + 1) % script.Lines.Count;
        return line;
    }
}
