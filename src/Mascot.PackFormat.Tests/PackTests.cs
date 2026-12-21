using System.Buffers.Binary;
using System.Text;
using Mascot.PackFormat;
using Xunit;

namespace Mascot.PackFormat.Tests;

public class PackPathResolverTests
{
    [Fact]
    public void ResolveRejectsAbsoluteRootedTraversalAndWrongExtension()
    {
        string root = Path.Combine(Path.GetTempPath(), "mascot-pack-test");
        Directory.CreateDirectory(root);
        try
        {
            string good = Path.Combine(root, "a.png");
            File.WriteAllBytes(good, new byte[] { 1 });
            Assert.Equal(good, PackPathResolver.Resolve(root, "a.png", ".png"));

            Assert.Throws<PackValidationException>(() => PackPathResolver.Resolve(root, "../b.png", ".png"));
            Assert.Throws<PackValidationException>(() => PackPathResolver.Resolve(root, "/b.png", ".png"));
            Assert.Throws<PackValidationException>(() => PackPathResolver.Resolve(root, "C:/b.png", ".png"));
            Assert.Throws<PackValidationException>(() => PackPathResolver.Resolve(root, "a.wav", ".png"));
            Assert.Throws<PackValidationException>(() => PackPathResolver.Resolve(root, "missing.png", ".png"));
        }
        finally
        {
            Directory.Delete(root, recursive: true);
        }
    }
}

public class WavDecoderTests
{
    [Fact]
    public void DecodeParsesPcmHeader()
    {
        string root = Path.Combine(Path.GetTempPath(), "mascot-wav-test");
        Directory.CreateDirectory(root);
        string path = Path.Combine(root, "clip.wav");
        try
        {
            byte[] wav = MakeWav(8000, 1, 16, new byte[] { 1, 2, 3, 4 });
            File.WriteAllBytes(path, wav);
            var clip = WavDecoder.Decode(path);
            Assert.Equal(8000, clip.SampleRate);
            Assert.Equal(1, clip.Channels);
            Assert.Equal(16, clip.BitsPerSample);
            Assert.Equal(new byte[] { 1, 2, 3, 4 }, clip.PcmData);
        }
        finally
        {
            File.Delete(path);
            Directory.Delete(root);
        }
    }

    private static byte[] MakeWav(int sampleRate, int channels, int bits, byte[] pcm)
    {
        int blockAlign = channels * bits / 8;
        int byteRate = sampleRate * blockAlign;
        var wav = new byte[44 + pcm.Length];
        Encoding.ASCII.GetBytes("RIFF").CopyTo(wav, 0);
        BinaryPrimitives.WriteInt32LittleEndian(wav.AsSpan(4), 36 + pcm.Length);
        Encoding.ASCII.GetBytes("WAVE").CopyTo(wav, 8);
        Encoding.ASCII.GetBytes("fmt ").CopyTo(wav, 12);
        BinaryPrimitives.WriteInt32LittleEndian(wav.AsSpan(16), 16);
        BinaryPrimitives.WriteUInt16LittleEndian(wav.AsSpan(20), 1);
        BinaryPrimitives.WriteUInt16LittleEndian(wav.AsSpan(22), (ushort)channels);
        BinaryPrimitives.WriteInt32LittleEndian(wav.AsSpan(24), sampleRate);
        BinaryPrimitives.WriteInt32LittleEndian(wav.AsSpan(28), byteRate);
        BinaryPrimitives.WriteUInt16LittleEndian(wav.AsSpan(32), (ushort)blockAlign);
        BinaryPrimitives.WriteUInt16LittleEndian(wav.AsSpan(34), (ushort)bits);
        Encoding.ASCII.GetBytes("data").CopyTo(wav, 36);
        BinaryPrimitives.WriteInt32LittleEndian(wav.AsSpan(40), pcm.Length);
        pcm.CopyTo(wav, 44);
        return wav;
    }
}
