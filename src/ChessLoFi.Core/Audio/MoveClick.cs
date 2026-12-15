// The optional soft "tap" played on each move. It is synthesized here rather than taken
// from a sound library, so it needs no license and is certainly not AI-made: a short burst of
// low-passed noise (the knock of wood) plus a quick-fading 900 Hz tone (its body).

namespace ChessLoFi.Core.Audio;

public static class MoveClick
{
    public const int SampleRate = 44100;

    /// <summary>A complete 16-bit mono WAV file, ready to play.</summary>
    /// <param name="volume">0.0 to 1.0.</param>
    public static byte[] CreateWav(double volume)
    {
        volume = Math.Clamp(volume, 0, 1);
        int samples = SampleRate * 45 / 1000; // 45 ms
        var pcm = new short[samples];
        var random = new Random(1234); // fixed seed: the same click every time
        double smoothed = 0;

        for (int i = 0; i < samples; i++)
        {
            double t = (double)i / SampleRate;
            smoothed += 0.25 * (random.NextDouble() * 2 - 1 - smoothed); // simple low-pass filter
            double knock = smoothed * Math.Exp(-t * 180);
            double body = Math.Sin(2 * Math.PI * 900 * t) * Math.Exp(-t * 120) * 0.5;
            double fadeIn = Math.Min(1, i / 40.0); // avoid a pop at the very start
            pcm[i] = (short)(Math.Clamp((knock + body) * fadeIn * volume, -1, 1) * short.MaxValue * 0.9);
        }

        return ToWav(pcm);
    }

    private static byte[] ToWav(short[] pcm)
    {
        using var stream = new MemoryStream();
        using var writer = new BinaryWriter(stream);
        int dataBytes = pcm.Length * 2;

        writer.Write("RIFF"u8);
        writer.Write(36 + dataBytes);
        writer.Write("WAVE"u8);
        writer.Write("fmt "u8);
        writer.Write(16);              // format chunk size
        writer.Write((short)1);        // PCM
        writer.Write((short)1);        // mono
        writer.Write(SampleRate);
        writer.Write(SampleRate * 2);  // bytes per second
        writer.Write((short)2);        // bytes per sample
        writer.Write((short)16);       // bits per sample
        writer.Write("data"u8);
        writer.Write(dataBytes);
        foreach (short sample in pcm)
            writer.Write(sample);

        writer.Flush();
        return stream.ToArray();
    }
}
