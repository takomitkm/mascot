using Mascot.Core;
using Xunit;

namespace Mascot.Core.Tests;

public class MascotScriptTests
{
    private static readonly string[] ThreeLines = { "line 1", "line 2", "line 3" };
    private static readonly int?[] Voices = { 0, null, 1 };
    private static readonly string[] ScriptText = { "first", "second" };
    private static readonly int?[] ScriptVoices = { null, 1 };
    private static readonly string[] OneLine = { "only" };

    private static MascotFrame Frame(int value) =>
        new(1, 1, new byte[] { (byte)value, (byte)value, (byte)value }, new byte[] { 255 });

    private static MascotPack MakePack(IReadOnlyList<MascotScript> scripts) => new(
        "test-pack",
        "Test",
        1,
        1,
        new[] { new MascotAnimation(AnimationKind.Idle, 8, new[] { Frame(1) }) },
        new[] { new AudioClip(8000, 1, 16, new byte[] { 1, 2, 3, 4 }) },
        new int?[] { 0 },
        ThreeLines,
        scripts);

    [Fact]
    public void NextScriptLineAdvancesInOrderAndWrapsAround()
    {
        var script = new MascotScript(
            "balcony",
            "Balcony",
            new[] { new ScriptLine(ScriptText[0], ScriptVoices[0]), new ScriptLine(ScriptText[1], ScriptVoices[1]) });
        var pet = new MascotPet();
        MascotRuntime.Init(pet, MakePack(new[] { script }));
        int cursor = 0;

        Assert.Equal(ScriptText[0], MascotRuntime.NextScriptLine(pet, "BALCONY", ref cursor)!.Text);
        Assert.Equal(1, cursor);
        Assert.Equal(ScriptText[1], MascotRuntime.NextScriptLine(pet, "balcony", ref cursor)!.Text);
        Assert.Equal(0, cursor);
        Assert.Equal(ScriptText[0], MascotRuntime.NextScriptLine(pet, "balcony", ref cursor)!.Text);
    }

    [Fact]
    public void NextScriptLinePreservesVoiceIndex()
    {
        var script = new MascotScript(
            "demo",
            "Demo",
            new[] { new ScriptLine(ScriptText[0], ScriptVoices[0]), new ScriptLine(ScriptText[1], ScriptVoices[1]) });
        var pet = new MascotPet();
        MascotRuntime.Init(pet, MakePack(new[] { script }));
        int cursor = 0;

        Assert.Null(MascotRuntime.NextScriptLine(pet, "demo", ref cursor)!.Voice);
        Assert.Equal(1, MascotRuntime.NextScriptLine(pet, "demo", ref cursor)!.Voice);
    }

    [Fact]
    public void NextScriptLineReturnsNullForUnknownOrEmptyScript()
    {
        var empty = new MascotScript("empty", "Empty", Array.Empty<ScriptLine>());
        var pet = new MascotPet();
        MascotRuntime.Init(pet, MakePack(new[] { empty }));
        int cursor = 0;

        Assert.Null(MascotRuntime.NextScriptLine(pet, "missing", ref cursor));
        Assert.Null(MascotRuntime.NextScriptLine(pet, "empty", ref cursor));
        Assert.Equal(0, cursor);
    }

    [Fact]
    public void NextScriptLineReturnsNullWithoutPack()
    {
        var pet = new MascotPet();
        int cursor = 0;
        Assert.Null(MascotRuntime.NextScriptLine(pet, "demo", ref cursor));
    }

    [Fact]
    public void ScriptDefaultsToEmptyOnPack()
    {
        var pack = MakePack(Array.Empty<MascotScript>());
        Assert.Empty(pack.Scripts);
    }

    [Fact]
    public void ScriptLineRejectsBlankText()
    {
        Assert.Throws<ArgumentException>(() => new ScriptLine("  "));
        Assert.Throws<ArgumentException>(() => new MascotScript("", "Title", new[] { new ScriptLine(OneLine[0]) }));
    }

    [Fact]
    public void NegativeCursorStartsAtFirstLine()
    {
        var script = new MascotScript("one", "One", new[] { new ScriptLine(OneLine[0], Voices[0]) });
        var pet = new MascotPet();
        MascotRuntime.Init(pet, MakePack(new[] { script }));
        int cursor = -5;
        Assert.Equal(OneLine[0], MascotRuntime.NextScriptLine(pet, "one", ref cursor)!.Text);
        Assert.Equal(0, cursor);
    }
}
