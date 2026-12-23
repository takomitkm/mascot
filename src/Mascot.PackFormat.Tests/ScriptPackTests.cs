using System.Drawing;
using Mascot.Core;
using Mascot.PackFormat;
using Xunit;

namespace Mascot.PackFormat.Tests;

/// <summary>scripts[] validation and loading in manifest.json.</summary>
public class ScriptPackTests
{
    private static string MakePack(string scriptsJson)
    {
        string root = PackFixture.Root("scripts");
        PackFixture.WriteTinyPng(root, "sprites/idle_00.png", Color.Blue);
        SamplePackWriter.WriteWav(Path.Combine(root, "audio", "beep.wav"));
        string manifest = $$"""
            {
              "schemaVersion": 1,
              "id": "script-pet",
              "title": "Script Pet",
              "frameSize": { "width": 16, "height": 16 },
              "animations": [
                { "kind": "IDLE", "frameRate": 8, "frames": [ { "file": "sprites/idle_00.png" } ] }
              ],
              "audio": [ { "id": "beep", "file": "audio/beep.wav" } ],
              "phrases": [],
              "voiceMap": [],
              "scripts": {{scriptsJson}}
            }
            """;
        PackFixture.WriteManifest(root, manifest);
        return root;
    }

    [Fact]
    public void LoadsSequentialScriptWithVoices()
    {
        string root = MakePack("""
            [
              {
                "id": "balcony",
                "title": "Balcony",
                "lines": [
                  { "text": "律：啊——罗密欧——", "voice": 0 },
                  { "text": "澪：朱丽叶" }
                ]
              }
            ]
            """);
        try
        {
            MascotPack pack = new DirectoryPackSource(root).Load();
            Assert.Single(pack.Scripts);
            Assert.Equal("balcony", pack.Scripts[0].Id);
            Assert.Equal("Balcony", pack.Scripts[0].Title);
            Assert.Equal(2, pack.Scripts[0].Lines.Count);
            Assert.Equal(0, pack.Scripts[0].Lines[0].Voice);
            Assert.Null(pack.Scripts[0].Lines[1].Voice);

            var pet = new MascotPet();
            MascotRuntime.Init(pet, pack);
            int cursor = 0;
            Assert.Equal("律：啊——罗密欧——", MascotRuntime.NextScriptLine(pet, "balcony", ref cursor)!.Text);
            Assert.Equal("澪：朱丽叶", MascotRuntime.NextScriptLine(pet, "balcony", ref cursor)!.Text);
        }
        finally
        {
            Directory.Delete(root, recursive: true);
        }
    }

    [Theory]
    [InlineData("""[ { "id": "BAD_ID", "lines": [ { "text": "hi" } ] } ]""")]
    [InlineData("""[ { "id": "dup", "lines": [ { "text": "hi" } ] }, { "id": "dup", "lines": [ { "text": "yo" } ] } ]""")]
    [InlineData("""[ { "id": "empty", "lines": [] } ]""")]
    [InlineData("""[ { "id": "blank", "lines": [ { "text": "  " } ] } ]""")]
    [InlineData("""[ { "id": "voice", "lines": [ { "text": "hi", "voice": 9 } ] } ]""")]
    [InlineData("""[ { "id": "negvoice", "lines": [ { "text": "hi", "voice": -1 } ] } ]""")]
    public void RejectsInvalidScripts(string scriptsJson)
    {
        string root = MakePack(scriptsJson);
        try
        {
            Assert.Throws<PackValidationException>(() => new DirectoryPackSource(root).Load());
        }
        finally
        {
            Directory.Delete(root, recursive: true);
        }
    }
}
