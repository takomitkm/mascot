namespace Mascot.Core;

/// <summary>Raw PCM audio clip referenced by a pack.</summary>
public sealed class AudioClip
{
    public AudioClip(int sampleRate, int channels, int bitsPerSample, byte[] pcmData)
    {
        if (sampleRate <= 0 || channels <= 0 || bitsPerSample <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(sampleRate), "Invalid PCM format.");
        }

        SampleRate = sampleRate;
        Channels = channels;
        BitsPerSample = bitsPerSample;
        PcmData = pcmData ?? throw new ArgumentNullException(nameof(pcmData));
    }

    public int SampleRate { get; }

    public int Channels { get; }

    public int BitsPerSample { get; }

    public byte[] PcmData { get; }
}
