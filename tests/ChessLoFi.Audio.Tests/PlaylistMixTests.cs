using ChessLoFi.Core.Music;
using ChessLoFi.Core.Settings;

namespace ChessLoFi.Audio.Tests;

// Mixes real WAV files through the same code the live player uses, then measures the result.
// This is the phase 3 acceptance check: 10 tracks back to back, chosen transition, even loudness.
public class PlaylistMixTests
{
    private static string WriteTone(TempFolder temp, string name, double seconds, double amplitude, double frequency, int rate, int channels)
    {
        string path = temp.File(name);
        int frames = (int)(seconds * rate);
        var samples = new float[frames * channels];
        for (int i = 0; i < frames; i++)
        {
            float value = (float)(amplitude * Math.Sin(2 * Math.PI * frequency * i / rate));
            for (int c = 0; c < channels; c++)
                samples[i * channels + c] = value;
        }
        WavFile.Write16Bit(path, samples, rate, channels);
        return path;
    }

    private static float[] Render(PlaylistSampleProvider provider)
    {
        var all = new List<float>();
        var buffer = new float[4096];
        int read;
        while ((read = provider.Read(buffer)) > 0)
            all.AddRange(buffer.AsSpan(0, read).ToArray());
        return all.ToArray();
    }

    private static double LufsOfRange(float[] stereo, double fromSeconds, double toSeconds)
    {
        var meter = new LoudnessMeter(PlaylistSampleProvider.SampleRate, 2);
        int from = (int)(fromSeconds * PlaylistSampleProvider.SampleRate) * 2;
        int to = (int)(toSeconds * PlaylistSampleProvider.SampleRate) * 2;
        meter.Add(stereo.AsSpan(from, to - from));
        return meter.IntegratedLufs();
    }

    [Fact]
    public void Ten_tracks_play_back_to_back_at_even_loudness()
    {
        using var temp = new TempFolder();
        var analyzer = new NAudioAnalyzer();
        var tracks = new List<PlayerTrack>();
        var durations = new List<double>();
        var random = new Random(7);

        // Ten "tracks" at very different levels, rates and channel counts, like a real Inbox.
        for (int i = 0; i < 10; i++)
        {
            double amplitude = 0.02 + random.NextDouble() * 0.6;
            int rate = i % 2 == 0 ? 44100 : 48000;
            int channels = i % 3 == 0 ? 1 : 2;
            string file = WriteTone(temp, $"t{i}.wav", 6, amplitude, 300 + 50 * i, rate, channels);

            AudioAnalysis analysis = analyzer.Analyze(file);
            tracks.Add(new PlayerTrack(file, LoudnessMeter.GainToTarget(analysis.LoudnessLufs, -14, maxBoostDb: 30)));
            durations.Add(analysis.DurationSeconds);
        }

        var timeline = new MusicTimeline(durations, TrackTransition.Crossfade, 1, 0);
        using var provider = new PlaylistSampleProvider(tracks, timeline);
        float[] mix = Render(provider);

        Assert.Equal(timeline.TotalSeconds, mix.Length / 2.0 / PlaylistSampleProvider.SampleRate, 1);

        // The middle of every track (away from the crossfades) measures within 0.5 LU of -14.
        for (int i = 0; i < 10; i++)
        {
            double lufs = LufsOfRange(mix, timeline.StartOf(i) + 1.5, timeline.EndOf(i) - 1.5);
            Assert.InRange(lufs, -14.5, -13.5);
        }
    }

    [Fact]
    public void Gap_leaves_silence_between_tracks()
    {
        using var temp = new TempFolder();
        string a = WriteTone(temp, "a.wav", 2, 0.3, 440, 48000, 2);
        string b = WriteTone(temp, "b.wav", 2, 0.3, 440, 48000, 2);
        var timeline = new MusicTimeline([2, 2], TrackTransition.Gap, 0, 1);

        using var provider = new PlaylistSampleProvider([new PlayerTrack(a, 0), new PlayerTrack(b, 0)], timeline);
        float[] mix = Render(provider);

        Assert.Equal(5, mix.Length / 2.0 / 48000, 2);
        float peakInGap = mix.Skip(2 * 48000 * 2 + 200).Take(48000 * 2 - 400).Max(Math.Abs);
        Assert.Equal(0, peakInGap, 3);
        Assert.True(mix.Skip(3 * 48000 * 2 + 1000).Take(1000).Max(Math.Abs) > 0.2f);
    }

    [Fact]
    public void Missing_file_plays_as_silence_and_is_reported()
    {
        using var temp = new TempFolder();
        string a = WriteTone(temp, "a.wav", 2, 0.3, 440, 48000, 2);
        var timeline = new MusicTimeline([2, 2], TrackTransition.Gap, 0, 0);
        using var provider = new PlaylistSampleProvider([new PlayerTrack(a, 0), new PlayerTrack(temp.File("gone.wav"), 0)], timeline);
        int failures = 0;
        provider.TrackFailed += (_, _) => failures++;

        float[] mix = Render(provider);

        Assert.Equal(1, failures);
        Assert.Equal(4, mix.Length / 2.0 / 48000, 2);
    }

    [Fact]
    public void Seek_jumps_into_the_middle_of_a_track()
    {
        // Track a is quiet, track b loud; jumping to 3 s must land in b at the right level.
        using var temp = new TempFolder();
        string a = WriteTone(temp, "a.wav", 2, 0.05, 440, 48000, 2);
        string b = WriteTone(temp, "b.wav", 4, 0.5, 440, 48000, 2);
        var timeline = new MusicTimeline([2, 4], TrackTransition.Gap, 0, 0);
        using var provider = new PlaylistSampleProvider([new PlayerTrack(a, 0), new PlayerTrack(b, 0)], timeline);

        provider.Read(new float[4096]); // start playing track a
        provider.SeekTo(3);
        float[] rest = Render(provider);

        Assert.Equal(3, rest.Length / 2.0 / 48000, 2); // 3 s left of 6
        Assert.True(rest.Take(48000).Max(Math.Abs) > 0.45f);
    }
}
