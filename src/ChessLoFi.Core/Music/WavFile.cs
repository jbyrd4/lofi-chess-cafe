// Reads and writes plain WAV files (16-bit PCM or 32-bit float). Used by tests and as a
// fallback analyzer; the app itself plays every format through NAudio.

using System.Text;

namespace ChessLoFi.Core.Music;

public static class WavFile
{
    public record Audio(float[] Samples, int SampleRate, int Channels)
    {
        public double DurationSeconds => (double)Samples.Length / Channels / SampleRate;
    }

    public static Audio Read(string path)
    {
        using var reader = new BinaryReader(File.OpenRead(path));
        if (Encoding.ASCII.GetString(reader.ReadBytes(4)) != "RIFF")
            throw new InvalidDataException($"{Path.GetFileName(path)} is not a WAV file");
        reader.ReadInt32();
        if (Encoding.ASCII.GetString(reader.ReadBytes(4)) != "WAVE")
            throw new InvalidDataException($"{Path.GetFileName(path)} is not a WAV file");

        int format = 0, channels = 0, sampleRate = 0, bits = 0;
        while (reader.BaseStream.Position + 8 <= reader.BaseStream.Length)
        {
            string chunk = Encoding.ASCII.GetString(reader.ReadBytes(4));
            int size = reader.ReadInt32();
            if (chunk == "fmt ")
            {
                format = reader.ReadInt16();
                channels = reader.ReadInt16();
                sampleRate = reader.ReadInt32();
                reader.ReadInt32();
                reader.ReadInt16();
                bits = reader.ReadInt16();
                reader.BaseStream.Seek(size - 16, SeekOrigin.Current);
            }
            else if (chunk == "data")
            {
                byte[] data = reader.ReadBytes(size);
                float[] samples = (format, bits) switch
                {
                    (1, 16) => Enumerable.Range(0, data.Length / 2).Select(i => BitConverter.ToInt16(data, i * 2) / 32768f).ToArray(),
                    (3, 32) => Enumerable.Range(0, data.Length / 4).Select(i => BitConverter.ToSingle(data, i * 4)).ToArray(),
                    _ => throw new InvalidDataException($"{Path.GetFileName(path)}: only 16-bit PCM and 32-bit float WAV are supported"),
                };
                return new Audio(samples, sampleRate, channels);
            }
            else
            {
                reader.BaseStream.Seek(size + (size & 1), SeekOrigin.Current);
            }
        }
        throw new InvalidDataException($"{Path.GetFileName(path)} has no audio data");
    }

    public static void Write16Bit(string path, float[] samples, int sampleRate, int channels)
    {
        using var writer = new BinaryWriter(File.Create(path));
        int dataBytes = samples.Length * 2;
        writer.Write("RIFF"u8);
        writer.Write(36 + dataBytes);
        writer.Write("WAVE"u8);
        writer.Write("fmt "u8);
        writer.Write(16);
        writer.Write((short)1);
        writer.Write((short)channels);
        writer.Write(sampleRate);
        writer.Write(sampleRate * channels * 2);
        writer.Write((short)(channels * 2));
        writer.Write((short)16);
        writer.Write("data"u8);
        writer.Write(dataBytes);
        foreach (float sample in samples)
            writer.Write((short)Math.Clamp(sample * 32767f, -32768f, 32767f));
    }
}

/// <summary>Measures WAV files without NAudio. Enough for tests and for WAV tracks.</summary>
public class WavAnalyzer : IAudioAnalyzer
{
    public AudioAnalysis Analyze(string path)
    {
        WavFile.Audio audio = WavFile.Read(path);
        var meter = new LoudnessMeter(audio.SampleRate, audio.Channels);
        meter.Add(audio.Samples);
        double lufs = LoudnessMeter.AsPlayedInStereo(meter.IntegratedLufs(), audio.Channels);
        return new AudioAnalysis(audio.DurationSeconds, lufs, audio.SampleRate, audio.Channels);
    }
}
