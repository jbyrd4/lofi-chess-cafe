// Measures a music file's length and loudness. NAudio's AudioFileReader uses Windows' own
// decoders, so it reads MP3, WAV, FLAC, M4A/AAC and WMA.

using ChessLoFi.Core.Music;
using NAudio.Wave;

namespace ChessLoFi.Audio;

public class NAudioAnalyzer : IAudioAnalyzer
{
    public AudioAnalysis Analyze(string path)
    {
        using var reader = new AudioFileReader(path);
        WaveFormat format = reader.WaveFormat;
        var meter = new LoudnessMeter(format.SampleRate, format.Channels);

        var buffer = new float[format.SampleRate * format.Channels]; // one second at a time
        long samples = 0;
        int read;
        while ((read = reader.Read(buffer.AsSpan())) > 0)
        {
            meter.Add(buffer.AsSpan(0, read));
            samples += read;
        }

        double seconds = (double)samples / format.Channels / format.SampleRate;
        double lufs = LoudnessMeter.AsPlayedInStereo(meter.IntegratedLufs(), format.Channels);
        return new AudioAnalysis(seconds, lufs, format.SampleRate, format.Channels);
    }
}
