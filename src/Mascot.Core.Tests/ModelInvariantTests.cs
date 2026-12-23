using Mascot.Core;
using Xunit;

namespace Mascot.Core.Tests;

/// <summary>Model invariant family: constructors reject impossible states.</summary>
public class ModelInvariantTests
{
    private static MascotFrame Frame(int n = 1) =>
        new(1, 1, new byte[] { (byte)n, (byte)n, (byte)n }, new byte[] { 255 });

    [Theory]
    [InlineData(0, 1)]
    [InlineData(1, 0)]
    [InlineData(-1, 1)]
    public void MascotFrameRejectsInvalidDimensions(int w, int h)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            new MascotFrame(w, h, new byte[Math.Max(0, w * h * 3)], new byte[Math.Max(0, w * h)]));
    }

    [Fact]
    public void MascotFrameRejectsWrongPlaneLengths()
    {
        Assert.Throws<ArgumentException>(() => new MascotFrame(2, 2, new byte[3], new byte[4]));
        Assert.Throws<ArgumentException>(() => new MascotFrame(2, 2, new byte[12], new byte[3]));
    }

    [Fact]
    public void MascotAnimationRejectsNonPositiveFrameRate()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            new MascotAnimation(AnimationKind.Idle, 0, new[] { Frame() }));
    }

    [Fact]
    public void AudioClipRejectsInvalidFormat()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => new AudioClip(0, 1, 16, new byte[2]));
        Assert.Throws<ArgumentOutOfRangeException>(() => new AudioClip(8000, 0, 16, new byte[2]));
        Assert.Throws<ArgumentNullException>(() => new AudioClip(8000, 1, 16, null!));
    }

    [Fact]
    public void MascotPackRejectsInvalidFrameSizeAndNulls()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => new MascotPack(
            "id", "t", 0, 16,
            Array.Empty<MascotAnimation>(), Array.Empty<AudioClip>(), Array.Empty<int?>()));
        Assert.Throws<ArgumentException>(() => new MascotPack(
            "  ", "t", 16, 16,
            Array.Empty<MascotAnimation>(), Array.Empty<AudioClip>(), Array.Empty<int?>()));
    }

    [Fact]
    public void SetFrameRateOverridesRateWithoutLosingFrames()
    {
        var idle = new MascotAnimation(AnimationKind.Idle, 8, new[] { Frame(1), Frame(2) });
        var pack = new MascotPack(
            "fps", "FPS", 1, 1,
            new[] { idle },
            Array.Empty<AudioClip>(), Array.Empty<int?>());

        pack.SetFrameRate(AnimationKind.Idle, 15);
        Assert.Equal(15, pack.Animations[0].FrameRate);
        Assert.Equal(2, pack.Animations[0].Frames.Count);
        Assert.Equal(AnimationKind.Idle, pack.Animations[0].Kind);

        // Out-of-range kind is a no-op.
        pack.SetFrameRate((AnimationKind)99, 99);
        Assert.Equal(15, pack.Animations[0].FrameRate);
    }

    [Fact]
    public void TickOnPetWithoutPackOnlyIncrementsTick()
    {
        var pet = new MascotPet();
        MascotRuntime.Tick(pet);
        Assert.Equal(1u, pet.Tick);
        Assert.Null(MascotRuntime.CurrentFrame(pet));
        Assert.Null(MascotRuntime.Voice(pet, 0));
        MascotRuntime.SetAnimation(pet, AnimationKind.Walk);
        Assert.Equal(AnimationKind.Idle, pet.Current); // stays default, no pack
    }

    [Fact]
    public void TickEmptyAnimationResetsFrameIndexWithoutThrowing()
    {
        var pack = new MascotPack(
            "empty", "Empty", 1, 1,
            new[] { new MascotAnimation(AnimationKind.Idle, 8, Array.Empty<MascotFrame>()) },
            Array.Empty<AudioClip>(), Array.Empty<int?>());
        var pet = new MascotPet();
        MascotRuntime.Init(pet, pack);
        pet.FrameIndex = 5;
        MascotRuntime.Tick(pet);
        Assert.Equal(0, pet.FrameIndex);
        Assert.Null(MascotRuntime.CurrentFrame(pet));
    }
}
