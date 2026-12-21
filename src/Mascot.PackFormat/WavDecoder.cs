using System.Buffers.Binary;
using Mascot.Core;

namespace Mascot.PackFormat;

/// <summary>Minimal, strict RIFF/WAVE PCM decoder for pack audio clips.</summary>
public static class WavDecoder
{
    public static AudioClip Decode(string path)
    {
        byte[] file = File.ReadAllBytes(path);
        if (file.Length < 44 || !HasAscii(file, 0, "RIFF") || !HasAscii(file, 8, "WAVE"))
        {
            throw new PackValidationException($"Not a RIFF/WAVE file: {path}");
        }

        int offset = 12;
        int channels = 0;
        int sampleRate = 0;
        int bitsPerSample = 0;
        byte[]? pcm = null;

        while (offset + 8 <= file.Length)
        {
            string id = Ascii(file, offset, 4);
            int size = BinaryPrimitives.ReadInt32LittleEndian(file.AsSpan(offset + 4, 4));
            int dataStart = offset + 8;
            if (size < 0 || dataStart > file.Length - size)
            {
                throw new PackValidationException($"Malformed WAV chunk in {path}.");
            }

            if (id == "fmt " && size >= 16)
            {
                int formatTag = BinaryPrimitives.ReadUInt16LittleEndian(file.AsSpan(dataStart, 2));
                channels = BinaryPrimitives.ReadUInt16LittleEndian(file.AsSpan(dataStart + 2, 2));
                sampleRate = BinaryPrimitives.ReadInt32LittleEndian(file.AsSpan(dataStart + 4, 4));
                bitsPerSample = BinaryPrimitives.ReadUInt16LittleEndian(file.AsSpan(dataStart + 14, 2));
                if (formatTag != 1)
                {
                    throw new PackValidationException($"WAV must be PCM (format tag 1): {path}");
                }
            }
            else if (id == "data")
            {
                pcm = file.AsSpan(dataStart, size).ToArray();
            }

            offset = dataStart + size + (size % 2);
        }

        if (pcm is null || channels is < 1 or > 2 || sampleRate is < 8000 or > 192000 ||
            bitsPerSample is not (8 or 16))
        {
            throw new PackValidationException($"Unsupported WAV format in {path}.");
        }

        return new AudioClip(sampleRate, channels, bitsPerSample, pcm);
    }

    private static bool HasAscii(byte[] data, int offset, string expected) => Ascii(data, offset, 4) == expected;

    private static string Ascii(byte[] data, int offset, int count) =>
        System.Text.Encoding.ASCII.GetString(data, offset, count);
}
