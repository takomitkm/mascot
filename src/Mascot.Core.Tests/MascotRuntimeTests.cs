using Mascot.Core;
using Xunit;

namespace Mascot.Core.Tests;

public class MascotRuntimeTests
{
    private static MascotFrame Frame(int value) =>
        new(1, 1, new byte[] { (byte)value, (byte)value, (byte)value }, new byte[] { 255 });

    private static MascotPack MakePack(int walkVelocity = 2) => new(
        "test-pack",
        "Test",
        1,
        1,
        new[]
        {
            new MascotAnimation(AnimationKind.Idle, 8, new[] { Frame(1), Frame(2) }),
            new MascotAnimation(AnimationKind.Walk, 8, new[] { Frame(3), Frame(4), Frame(5) }),
        },
        new[] { new AudioClip(8000, 1, 16, new byte[] { 1, 2, 3, 4 }) },
        new int?[] { 0, null, 5 });

    [Fact]
    public void InitResetsAllState()
    {
        var pet = new MascotPet { Tick = 9, X = 5, Y = 6, Vx = 7, Vy = 8 };
        MascotRuntime.Init(pet, MakePack());
        Assert.Equal(AnimationKind.Idle, pet.Current);
        Assert.Equal(0, pet.FrameIndex);
        Assert.Equal(0u, pet.Tick);
        Assert.Equal(0, pet.X);
        Assert.Equal(0, pet.Y);
        Assert.Equal(0, pet.Vx);
        Assert.Equal(0, pet.Vy);
    }

    [Fact]
    public void TickWrapsFrameAndIncrementsTick()
    {
        var pet = new MascotPet();
        MascotRuntime.Init(pet, MakePack());
        MascotRuntime.Tick(pet);
        Assert.Equal(1, pet.FrameIndex);
        Assert.Equal(1u, pet.Tick);
        MascotRuntime.Tick(pet);
        Assert.Equal(0, pet.FrameIndex);
        Assert.Equal(2u, pet.Tick);
    }

    [Fact]
    public void TickWalkMovesPetIdleDoesNot()
    {
        var pet = new MascotPet();
        MascotRuntime.Init(pet, MakePack(walkVelocity: 3));
        pet.Vx = 3;
        pet.Vy = -2;
        MascotRuntime.SetAnimation(pet, AnimationKind.Walk);
        MascotRuntime.Tick(pet);
        Assert.Equal(3, pet.X);
        Assert.Equal(-2, pet.Y);
        MascotRuntime.SetAnimation(pet, AnimationKind.Idle);
        MascotRuntime.Tick(pet);
        Assert.Equal(3, pet.X);
        Assert.Equal(-2, pet.Y);
    }

    [Fact]
    public void SetAnimationRejectsInvalidKindsAndMissingAnimations()
    {
        var pet = new MascotPet();
        MascotRuntime.Init(pet, MakePack());
        MascotRuntime.SetAnimation(pet, AnimationKind.Dance);
        Assert.Equal(AnimationKind.Idle, pet.Current);
        MascotRuntime.SetAnimation(pet, (AnimationKind)99);
        Assert.Equal(AnimationKind.Idle, pet.Current);
        MascotRuntime.SetAnimation(pet, AnimationKind.Walk);
        Assert.Equal(AnimationKind.Walk, pet.Current);
    }

    [Fact]
    public void SingleFramePlayOnceStaysVisibleForOnePresentedFrame()
    {
        var anim = new MascotAnimation(AnimationKind.Click, 12, new[] { Frame(7) }, playOnce: true);

        // The frame is presented on tick 1: Tick wraps FrameIndex to 0, but the
        // frame shown is still the one for this animation. Once it has been
        // presented (count 1), returning to Idle is safe — the frame was visible
        // for a full interval. Before presentation (count 0) it must not return.
        Assert.False(MascotRuntime.ShouldReturnToIdle(anim, 0));
        Assert.True(MascotRuntime.ShouldReturnToIdle(anim, 1));
    }

    [Fact]
    public void MultiFramePlayOnceCompletesAfterAllFramesPresented()
    {
        var anim = new MascotAnimation(
            AnimationKind.Dance,
            12,
            new[] { Frame(1), Frame(2), Frame(3) },
            playOnce: true);

        Assert.False(MascotRuntime.ShouldReturnToIdle(anim, 2));
        Assert.True(MascotRuntime.ShouldReturnToIdle(anim, 3));
    }

    [Fact]
    public void NonPlayOnceAndEmptyAnimationsNeverReturnToIdle()
    {
        var loop = new MascotAnimation(AnimationKind.Idle, 8, new[] { Frame(1) });
        var empty = new MascotAnimation(AnimationKind.Click, 8, Array.Empty<MascotFrame>(), playOnce: true);
        Assert.False(MascotRuntime.ShouldReturnToIdle(loop, 100));
        Assert.False(MascotRuntime.ShouldReturnToIdle(empty, 100));
    }

    [Fact]
    public void CurrentFrameAndVoiceHandleBounds()
    {
        var pet = new MascotPet();
        MascotRuntime.Init(pet, MakePack());
        MascotFrame? frame = MascotRuntime.CurrentFrame(pet);
        Assert.NotNull(frame);
        Assert.Equal(1, frame!.Rgb[0]);
        Assert.NotNull(MascotRuntime.Voice(pet, 0));
        Assert.Null(MascotRuntime.Voice(pet, 1));
        Assert.Null(MascotRuntime.Voice(pet, 2));
        Assert.Null(MascotRuntime.Voice(pet, 3));
        Assert.Null(MascotRuntime.Voice(pet, -1));
    }
}
