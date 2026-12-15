// Mixes a playlist into one continuous stream, following a MusicTimeline: each track starts on
// time, crossfades (or waits out the gap) exactly as the timeline says, and is turned up or
// down to the loudness target.
//
// Output is always 48 kHz stereo float, whatever the files are, so tracks of different
// formats blend cleanly. Files are opened only while they play, so a 24-hour playlist never
// has hundreds of files open.

using ChessLoFi.Core.Music;
using NAudio.Wave;
using NAudio.Wave.SampleProviders;

namespace ChessLoFi.Audio;

public record PlayerTrack(string FilePath, double GainDb);

public sealed class PlaylistSampleProvider : ISampleProvider, IDisposable
{
    public const int SampleRate = 48000;
    private const int Channels = 2;

    private readonly IReadOnlyList<PlayerTrack> tracks;
    private readonly MusicTimeline timeline;
    private readonly Dictionary<int, (AudioFileReader File, ISampleProvider Output)> open = new();
    private readonly HashSet<int> finished = new();
    private float[] scratch = new float[SampleRate * Channels];
    private long framesPlayed;
    private double seekRequest = double.NaN; // set from the UI thread, applied by Read

    public PlaylistSampleProvider(IReadOnlyList<PlayerTrack> tracks, MusicTimeline timeline)
    {
        if (tracks.Count != timeline.Count)
            throw new ArgumentException("The timeline must have one entry per track");
        this.tracks = tracks;
        this.timeline = timeline;
    }

    public WaveFormat WaveFormat { get; } = WaveFormat.CreateIeeeFloatWaveFormat(SampleRate, Channels);

    /// <summary>Seconds of audio produced so far (read from any thread).</summary>
    public double PositionSeconds => Interlocked.Read(ref framesPlayed) / (double)SampleRate;

    /// <summary>Tracks that couldn't be opened (deleted or unreadable). They play as silence.</summary>
    public event Action<int, Exception>? TrackFailed;

    /// <summary>Jumps to a moment in the playlist. Safe to call while playing.</summary>
    public void SeekTo(double seconds) => Interlocked.Exchange(ref seekRequest, seconds);

    public int Read(Span<float> buffer)
    {
        ApplySeek();
        long firstFrame = framesPlayed;
        long totalFrames = (long)Math.Round(timeline.TotalSeconds * SampleRate);
        int frames = (int)Math.Min(buffer.Length / Channels, totalFrames - firstFrame);
        if (frames <= 0)
            return 0;

        buffer[..(frames * Channels)].Clear();

        for (int track = 0; track < tracks.Count; track++)
        {
            long trackStart = (long)Math.Round(timeline.StartOf(track) * SampleRate);
            long trackEnd = (long)Math.Round(timeline.EndOf(track) * SampleRate);
            if (trackEnd <= firstFrame || trackStart >= firstFrame + frames || finished.Contains(track))
            {
                if (trackEnd <= firstFrame)
                    Close(track);
                continue;
            }

            ISampleProvider? source = Open(track, firstFrame);
            if (source == null)
                continue;

            // The track may begin partway through this buffer.
            int skip = (int)Math.Max(0, trackStart - firstFrame);
            int wanted = (int)Math.Min(frames - skip, trackEnd - Math.Max(trackStart, firstFrame));
            if (scratch.Length < wanted * Channels)
                scratch = new float[wanted * Channels];

            int got = source.Read(scratch.AsSpan(0, wanted * Channels)) / Channels;
            float gain = (float)LoudnessMeter.DecibelsToGain(tracks[track].GainDb);

            for (int i = 0; i < got; i++)
            {
                long frame = firstFrame + skip + i;
                float volume = gain * (float)timeline.VolumeAt(track, frame / (double)SampleRate);
                int at = (skip + i) * Channels;
                buffer[at] += scratch[i * Channels] * volume;
                buffer[at + 1] += scratch[i * Channels + 1] * volume;
            }
        }

        // A gentle safety limit: loudness-matched lofi rarely gets here, but two tracks
        // overlapping in a crossfade must never clip.
        for (int i = 0; i < frames * Channels; i++)
            buffer[i] = Math.Clamp(buffer[i], -1f, 1f);

        Interlocked.Add(ref framesPlayed, frames);
        return frames * Channels;
    }

    // Runs on the audio thread, so a seek never happens in the middle of mixing a buffer.
    private void ApplySeek()
    {
        double seconds = Interlocked.Exchange(ref seekRequest, double.NaN);
        if (double.IsNaN(seconds))
            return;

        foreach (var entry in open.Values)
            entry.File.Dispose();
        open.Clear();
        finished.Clear(); // tracks reopen at the right place when they are next needed
        long frame = (long)Math.Round(Math.Clamp(seconds, 0, timeline.TotalSeconds) * SampleRate);
        Interlocked.Exchange(ref framesPlayed, frame);
    }

    private ISampleProvider? Open(int track, long firstFrame)
    {
        if (open.TryGetValue(track, out var existing))
            return existing.Output;

        try
        {
            var file = new AudioFileReader(tracks[track].FilePath);

            // After a seek, start partway into the file instead of at its beginning.
            double into = (firstFrame - Math.Round(timeline.StartOf(track) * SampleRate)) / SampleRate;
            if (into > 0)
                file.CurrentTime = TimeSpan.FromSeconds(into);

            ISampleProvider output = file;
            if (output.WaveFormat.Channels == 1)
                output = new MonoToStereoSampleProvider(output);
            else if (output.WaveFormat.Channels > 2)
                throw new NotSupportedException("Only mono and stereo files are supported");
            if (output.WaveFormat.SampleRate != SampleRate)
                output = new WdlResamplingSampleProvider(output, SampleRate);

            open[track] = (file, output);
            return output;
        }
        catch (Exception ex)
        {
            finished.Add(track);
            TrackFailed?.Invoke(track, ex);
            return null;
        }
    }

    private void Close(int track)
    {
        if (open.Remove(track, out var entry))
            entry.File.Dispose();
        finished.Add(track);
    }

    public void Dispose()
    {
        foreach (int track in open.Keys.ToList())
            Close(track);
    }
}
