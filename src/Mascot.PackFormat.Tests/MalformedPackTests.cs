using System.Buffers.Binary;
using System.Text;
using Mascot.Core;
using Mascot.PackFormat;
using Xunit;

namespace Mascot.PackFormat.Tests;

/// <summary>
/// Malformed-input failure family. These are external-file attack surfaces:
/// every bad byte must be a PackValidationException (caught by the app), never
/// an IndexOutOfRange / ArgumentOutOfRange / raw Image exception that crashes it.
/// </summary>
public class MalformedPackTests
{
    private static string Manifest(string extraAnimations, string audio = "[]", string voiceMap = "[]") => $$"""
        {
          "schemaVersion": 1,
          "id": "audit-pet",
          "title": "Audit Pet",
          "frameSize": { "width": 16, "height": 16 },
          "animations": [ {{extraAnimations}} ],
          "audio": {{audio}},
          "phrases": [],
          "voiceMap": {{voiceMap}}
        }
        """;

    private const string IdleAnim =
        """{ "kind": "IDLE", "frameRate": 8, "frames": [ { "file": "sprites/idle_00.png" } ] }""";

    [Fact]
    public void DuplicateAnimationKindRejected()
    {
        string root = PackFixture.Root("dup-kind");
        try
        {
            PackFixture.WriteTinyPng(root, "sprites/idle_00.png", System.Drawing.Color.Red);
            PackFixture.WriteManifest(root, Manifest(IdleAnim + "," + IdleAnim));
            var ex = Assert.Throws<PackValidationException>(() => new DirectoryPackSource(root).Load());
            Assert.Contains("Duplicate", ex.Message, StringComparison.Ordinal);
        }
        finally
        {
            Directory.Delete(root, recursive: true);
        }
    }

    [Theory]
    [InlineData(0)]
    [InlineData(61)]
    public void FrameRateOutOfRangeRejected(int rate)
    {
        string root = PackFixture.Root("bad-fps-" + rate);
        try
        {
            PackFixture.WriteTinyPng(root, "sprites/idle_00.png", System.Drawing.Color.Red);
            string anim = $$"""{ "kind": "IDLE", "frameRate": {{rate}}, "frames": [ { "file": "sprites/idle_00.png" } ] }""";
            PackFixture.WriteManifest(root, Manifest(anim));
            Assert.Throws<PackValidationException>(() => new DirectoryPackSource(root).Load());
        }
        finally
        {
            Directory.Delete(root, recursive: true);
        }
    }

    [Fact]
    public void VoiceMapOutOfRangeRejected()
    {
        string root = PackFixture.Root("voice-oob");
        try
        {
            PackFixture.WriteTinyPng(root, "sprites/idle_00.png", System.Drawing.Color.Red);
            // voiceMap index 0 but audio list is empty -> must reject.
            PackFixture.WriteManifest(root, Manifest(IdleAnim, voiceMap: "[0]"));
            var ex = Assert.Throws<PackValidationException>(() => new DirectoryPackSource(root).Load());
            Assert.Contains("voiceMap", ex.Message, StringComparison.Ordinal);
        }
        finally
        {
            Directory.Delete(root, recursive: true);
        }
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void BadSheetDimensionsRejected(int columns)
    {
        string root = PackFixture.Root("bad-sheet-" + columns);
        try
        {
            PackFixture.WriteTinyPng(root, "sprites/idle_00.png", System.Drawing.Color.Red);
            string anim = $$"""{ "kind": "IDLE", "frameRate": 8, "frames": [ { "file": "sprites/idle_00.png", "sheet": { "columns": {{columns}}, "rows": 1, "take": 1 } } ] }""";
            PackFixture.WriteManifest(root, Manifest(anim));
            Assert.Throws<PackValidationException>(() => new DirectoryPackSource(root).Load());
        }
        finally
        {
            Directory.Delete(root, recursive: true);
        }
    }

    [Fact]
    public void SheetWrongPixelSizeRejected()
    {
        string root = PackFixture.Root("sheet-size");
        try
        {
            // Single 16x16 PNG declared as a 2x1 sheet (expects 32x16).
            PackFixture.WriteTinyPng(root, "sprites/idle_00.png", System.Drawing.Color.Red);
            string anim = """{ "kind": "IDLE", "frameRate": 8, "frames": [ { "file": "sprites/idle_00.png", "sheet": { "columns": 2, "rows": 1, "take": 2 } } ] }""";
            PackFixture.WriteManifest(root, Manifest(anim));
            var ex = Assert.Throws<PackValidationException>(() => new DirectoryPackSource(root).Load());
            Assert.Contains("32x16", ex.Message, StringComparison.Ordinal);
        }
        finally
        {
            Directory.Delete(root, recursive: true);
        }
    }

    [Theory]
    [InlineData("RIFFxxxxWAVEfmt ")]
    [InlineData("NOPE0000WAVEfmt ")]
    public void InvalidRiffHeaderRejected(string header)
    {
        string root = PackFixture.Root("bad-riff-" + header[..4]);
        string path = Path.Combine(root, "bad.wav");
        try
        {
            byte[] bytes = new byte[60];
            Encoding.ASCII.GetBytes(header).CopyTo(bytes, 0);
            File.WriteAllBytes(path, bytes);
            Assert.Throws<PackValidationException>(() => WavDecoder.Decode(path));
        }
        finally
        {
            if (File.Exists(path)) File.Delete(path);
            Directory.Delete(root);
        }
    }

    [Fact]
    public void NonPcmWavRejected()
    {
        string root = PackFixture.Root("non-pcm");
        string path = Path.Combine(root, "bad.wav");
        try
        {
            byte[] wav = new byte[44];
            Encoding.ASCII.GetBytes("RIFF").CopyTo(wav, 0);
            BinaryPrimitives.WriteInt32LittleEndian(wav.AsSpan(4), 36);
            Encoding.ASCII.GetBytes("WAVE").CopyTo(wav, 8);
            Encoding.ASCII.GetBytes("fmt ").CopyTo(wav, 12);
            BinaryPrimitives.WriteInt32LittleEndian(wav.AsSpan(16), 16);
            BinaryPrimitives.WriteUInt16LittleEndian(wav.AsSpan(20), 3); // IEEE float, not PCM
            BinaryPrimitives.WriteUInt16LittleEndian(wav.AsSpan(22), 1);
            BinaryPrimitives.WriteInt32LittleEndian(wav.AsSpan(24), 8000);
            BinaryPrimitives.WriteUInt16LittleEndian(wav.AsSpan(34), 16);
            File.WriteAllBytes(path, wav);
            var ex = Assert.Throws<PackValidationException>(() => WavDecoder.Decode(path));
            Assert.Contains("PCM", ex.Message, StringComparison.Ordinal);
        }
        finally
        {
            if (File.Exists(path)) File.Delete(path);
            Directory.Delete(root);
        }
    }

    [Fact]
    public void TruncatedFmtChunkRejected()
    {
        string root = PackFixture.Root("short-fmt");
        string path = Path.Combine(root, "bad.wav");
        try
        {
            // fmt chunk declares size 16 but file stops after 8 header bytes.
            byte[] wav = new byte[20];
            Encoding.ASCII.GetBytes("RIFF").CopyTo(wav, 0);
            Encoding.ASCII.GetBytes("WAVE").CopyTo(wav, 8);
            Encoding.ASCII.GetBytes("fmt ").CopyTo(wav, 12);
            BinaryPrimitives.WriteInt32LittleEndian(wav.AsSpan(16), 16);
            File.WriteAllBytes(path, wav);
            Assert.Throws<PackValidationException>(() => WavDecoder.Decode(path));
        }
        finally
        {
            if (File.Exists(path)) File.Delete(path);
            Directory.Delete(root);
        }
    }

    [Fact]
    public void MissingPngFileRejectedAsValidationError()
    {
        string root = PackFixture.Root("missing-png");
        try
        {
            // No PNG written at all - manifest references a missing file.
            PackFixture.WriteManifest(root, Manifest(IdleAnim));
            Assert.Throws<PackValidationException>(() => new DirectoryPackSource(root).Load());
        }
        finally
        {
            Directory.Delete(root, recursive: true);
        }
    }
}
