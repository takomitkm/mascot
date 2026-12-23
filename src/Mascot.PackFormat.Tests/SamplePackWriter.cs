using System.Buffers.Binary;
using System.Drawing;
using System.Drawing.Imaging;
using System.Text;

namespace Mascot.PackFormat.Tests;

/// <summary>Writes a tiny self-contained pack fixture without depending on an external Python.</summary>
internal static class SamplePackWriter
{
    public static void WriteWav(string path)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        byte[] pcm = new byte[1600];
        var wav = new byte[44 + pcm.Length];
        Encoding.ASCII.GetBytes("RIFF").CopyTo(wav, 0);
        BinaryPrimitives.WriteInt32LittleEndian(wav.AsSpan(4), 36 + pcm.Length);
        Encoding.ASCII.GetBytes("WAVE").CopyTo(wav, 8);
        Encoding.ASCII.GetBytes("fmt ").CopyTo(wav, 12);
        BinaryPrimitives.WriteInt32LittleEndian(wav.AsSpan(16), 16);
        BinaryPrimitives.WriteUInt16LittleEndian(wav.AsSpan(20), 1); // PCM
        BinaryPrimitives.WriteUInt16LittleEndian(wav.AsSpan(22), 1); // mono
        BinaryPrimitives.WriteInt32LittleEndian(wav.AsSpan(24), 8000);
        BinaryPrimitives.WriteInt32LittleEndian(wav.AsSpan(28), 16000);
        BinaryPrimitives.WriteUInt16LittleEndian(wav.AsSpan(32), 2);
        BinaryPrimitives.WriteUInt16LittleEndian(wav.AsSpan(34), 16);
        Encoding.ASCII.GetBytes("data").CopyTo(wav, 36);
        BinaryPrimitives.WriteInt32LittleEndian(wav.AsSpan(40), pcm.Length);
        pcm.CopyTo(wav, 44);
        File.WriteAllBytes(path, wav);
    }

    public static void Write(string root)
    {
        Directory.CreateDirectory(Path.Combine(root, "sprites"));
        Directory.CreateDirectory(Path.Combine(root, "audio"));

        using (var bitmap = new Bitmap(16, 16, PixelFormat.Format32bppArgb))
        {
            for (int y = 0; y < 16; y++)
            {
                for (int x = 0; x < 16; x++)
                {
                    bitmap.SetPixel(x, y, Color.FromArgb(255, 80, 160, 240));
                }
            }

            bitmap.Save(Path.Combine(root, "sprites", "idle_00.png"), ImageFormat.Png);
        }

        using (var walk = new Bitmap(16, 16, PixelFormat.Format32bppArgb))
        {
            for (int y = 0; y < 16; y++)
            {
                for (int x = 0; x < 16; x++)
                {
                    walk.SetPixel(x, y, Color.FromArgb(255, 240, 160, 80));
                }
            }

            walk.Save(Path.Combine(root, "sprites", "walk_00.png"), ImageFormat.Png);
        }

        WriteWav(Path.Combine(root, "audio", "beep.wav"));

        const string manifest = """
        {
          "schemaVersion": 1,
          "id": "sample-pet",
          "title": "Sample Pet",
          "frameSize": { "width": 16, "height": 16 },
          "animations": [
            { "kind": "WALK", "frameRate": 8, "frames": [ { "file": "sprites/walk_00.png" } ] },
            { "kind": "IDLE", "frameRate": 4, "frames": [ { "file": "sprites/idle_00.png" } ] }
          ],
          "audio": [ { "id": "beep", "file": "audio/beep.wav" } ],
          "phrases": ["beep"],
          "voiceMap": [0]
        }
        """;
        File.WriteAllText(Path.Combine(root, "manifest.json"), manifest, Encoding.UTF8);
    }
}
