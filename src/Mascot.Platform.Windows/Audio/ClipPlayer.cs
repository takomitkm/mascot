using NAudio;
using NAudio.Wave;

namespace Mascot.Platform.Windows.Audio;

/// <summary>Plays one PCM clip or external audio file at a time; each playback gets a fresh output device.</summary>
public sealed class ClipPlayer : IDisposable
{
    private WaveOut? _output;
    private WaveStream? _source;
    private bool _disposed;

    /// <summary>Plays an external .wav / .mp3 file. Missing or unsupported files are ignored.</summary>
    public void PlayFile(string path, float volume = 0.8f)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        if (string.IsNullOrWhiteSpace(path) || !File.Exists(path))
        {
            return;
        }

        Stop();
        try
        {
            AudioFileReader reader = new(path);
            WaveOut output = new();
            try
            {
                output.Init(reader);
                output.Volume = Math.Clamp(volume, 0f, 1f);
            }
            catch
            {
                reader.Dispose();
                output.Dispose();
                throw;
            }

            _source = reader;
            _output = output;
            _output.PlaybackStopped += OnPlaybackStopped;
            _output.Play();
        }
        catch (Exception ex) when (ex is InvalidDataException or ArgumentException or IOException or InvalidOperationException or MmException)
        {
            // Unsupported or unreadable audio file: leave playback silent.
            Stop();
        }
    }

    public void Play(int sampleRate, int channels, int bitsPerSample, byte[] pcm, float volume = 0.8f)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        Stop();

        WaveFormat format = new(sampleRate, bitsPerSample, channels);
        MemoryStream stream = new(pcm, writable: false);
        _source = new RawSourceWaveStream(stream, format);
        _output = new WaveOut();
        _output.Init(_source);
        _output.Volume = Math.Clamp(volume, 0f, 1f);
        _output.PlaybackStopped += OnPlaybackStopped;
        _output.Play();
    }

    public void Stop()
    {
        if (_output is not null)
        {
            _output.PlaybackStopped -= OnPlaybackStopped;
            try
            {
                _output.Stop();
            }
            catch (InvalidOperationException)
            {
                // Device may already have stopped; disposal below is still required.
            }
            catch (MmException)
            {
                // Device may already be closed; disposal below is still required.
            }

            _output.Dispose();
            _output = null;
        }

        _source?.Dispose();
        _source = null;
    }

    private void OnPlaybackStopped(object? sender, StoppedEventArgs e)
    {
        Stop();
    }

    public void Dispose()
    {
        if (_disposed)
        {
            return;
        }

        _disposed = true;
        Stop();
    }
}
