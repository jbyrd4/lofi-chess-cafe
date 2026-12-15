using ChessLoFi.Core.Assets;
using ChessLoFi.Core.Music;
using ChessLoFi.Core.Settings;

namespace ChessLoFi.Core.Tests.Music;

public class LoudnessMeterTests
{
    private static float[] Sine(double frequency, double amplitude, double seconds, int sampleRate, int channels)
    {
        int frames = (int)(seconds * sampleRate);
        var samples = new float[frames * channels];
        for (int i = 0; i < frames; i++)
        {
            float value = (float)(amplitude * Math.Sin(2 * Math.PI * frequency * i / sampleRate));
            for (int c = 0; c < channels; c++)
                samples[i * channels + c] = value;
        }
        return samples;
    }

    // BS.1770 reference: a full-scale 997 Hz sine on one channel reads -3.01 LUFS.
    [Theory]
    [InlineData(48000)]
    [InlineData(44100)]
    public void Full_scale_sine_on_one_channel_is_minus_3_LUFS(int sampleRate)
    {
        var meter = new LoudnessMeter(sampleRate, 1);
        meter.Add(Sine(997, 1.0, 5, sampleRate, 1));
        Assert.Equal(-3.01, meter.IntegratedLufs(), 1);
    }

    [Fact]
    public void Twenty_dB_quieter_reads_twenty_LU_lower_and_stereo_adds_three()
    {
        var mono = new LoudnessMeter(48000, 1);
        mono.Add(Sine(997, 0.1, 5, 48000, 1));
        Assert.Equal(-23.01, mono.IntegratedLufs(), 1);

        var stereo = new LoudnessMeter(48000, 2);
        stereo.Add(Sine(997, 0.1, 5, 48000, 2));
        Assert.Equal(-20.0, stereo.IntegratedLufs(), 1);
    }

    [Fact]
    public void Silence_is_ignored_by_the_gate()
    {
        var meter = new LoudnessMeter(48000, 1);
        meter.Add(Sine(997, 0.1, 3, 48000, 1));
        meter.Add(new float[48000 * 3]); // three seconds of silence
        // Only the few blocks that straddle the sound-to-silence edge pull it down a little.
        Assert.InRange(meter.IntegratedLufs(), -23.5, -22.9);

        var silent = new LoudnessMeter(48000, 1);
        silent.Add(new float[48000]);
        Assert.True(double.IsNegativeInfinity(silent.IntegratedLufs()));
    }

    [Fact]
    public void Gain_to_target_is_capped_for_quiet_tracks()
    {
        Assert.Equal(-4, LoudnessMeter.GainToTarget(-10, -14), 6);
        Assert.Equal(6, LoudnessMeter.GainToTarget(-20, -14), 6);
        Assert.Equal(10, LoudnessMeter.GainToTarget(-40, -14), 6);
        Assert.Equal(0, LoudnessMeter.GainToTarget(double.NegativeInfinity, -14), 6);
    }
}

public class MusicTimelineTests
{
    [Fact]
    public void Crossfade_overlaps_tracks()
    {
        var timeline = new MusicTimeline([100, 100, 100], TrackTransition.Crossfade, 3, 0);

        Assert.Equal(0, timeline.StartOf(0));
        Assert.Equal(97, timeline.StartOf(1));
        Assert.Equal(194, timeline.StartOf(2));
        Assert.Equal(294, timeline.TotalSeconds, 6);
    }

    [Fact]
    public void Gap_separates_tracks()
    {
        var timeline = new MusicTimeline([100, 100], TrackTransition.Gap, 3, 2);

        Assert.Equal(102, timeline.StartOf(1));
        Assert.Equal(202, timeline.TotalSeconds, 6);
        Assert.Null(timeline.NowPlaying(101));
        Assert.Equal(0, timeline.VolumeAt(0, 101));
    }

    [Fact]
    public void Crossfade_is_equal_power()
    {
        var timeline = new MusicTimeline([100, 100], TrackTransition.Crossfade, 4, 0);

        Assert.Equal(1, timeline.VolumeAt(0, 50), 6);
        Assert.Equal(0, timeline.VolumeAt(1, 50), 6);

        // Halfway through the fade both play at about 0.707, so total power stays at 1.
        double a = timeline.VolumeAt(0, 98), b = timeline.VolumeAt(1, 98);
        Assert.Equal(1, a * a + b * b, 3);
        Assert.Equal(1, timeline.VolumeAt(1, 150), 6);
    }

    [Fact]
    public void Now_playing_switches_when_the_next_track_starts()
    {
        var timeline = new MusicTimeline([100, 100], TrackTransition.Crossfade, 3, 0);
        Assert.Equal(0, timeline.NowPlaying(96.9));
        Assert.Equal(1, timeline.NowPlaying(97));
        Assert.Null(timeline.NowPlaying(250));
    }

    [Fact]
    public void Next_transition_is_the_crossfade_start_or_the_track_end()
    {
        var crossfade = new MusicTimeline([100, 100, 100], TrackTransition.Crossfade, 4, 0);
        Assert.Equal(96, crossfade.NextTransition(10));
        Assert.Equal(192, crossfade.NextTransition(150));
        Assert.Null(crossfade.NextTransition(250)); // last track

        var gap = new MusicTimeline([100, 100], TrackTransition.Gap, 0, 2);
        Assert.Equal(100, gap.NextTransition(10));
    }

    [Fact]
    public void Crossfade_never_exceeds_half_a_short_track()
    {
        var timeline = new MusicTimeline([4, 100], TrackTransition.Crossfade, 6, 0);
        Assert.Equal(2, timeline.StartOf(1));
    }
}

public class TagsAndCreditsTests
{
    [Fact]
    public void Artist_and_title_from_file_name()
    {
        Assert.Equal(new AudioTags("Fluffing a Duck", "Kevin MacLeod", null), AudioTags.FromFileName(Path.Combine("x", "Kevin MacLeod - Fluffing a Duck.mp3")));
        Assert.Equal(new AudioTags("rainy night", null, null), AudioTags.FromFileName("rainy_night.wav"));
    }

    [Fact]
    public void Reads_id3v2_title_and_artist()
    {
        using var temp = new TempFolder();
        string path = temp.File("x.mp3");
        File.WriteAllBytes(path, Id3Tag(("TIT2", "Night Cafe"), ("TPE1", "Ana Lee")));

        AudioTags tags = AudioTags.Read(path);
        Assert.Equal("Night Cafe", tags.Title);
        Assert.Equal("Ana Lee", tags.Artist);
    }

    [Fact]
    public void Reads_id3v2_2_title_and_artist()
    {
        // Incompetech's MP3s use the older ID3v2.2 layout: 3-letter frame names, 3-byte sizes.
        using var temp = new TempFolder();
        string path = temp.File("x.mp3");
        var body = new List<byte>();
        foreach (var (id, text) in new[] { ("TT2", "Lobby Time"), ("TP1", "Kevin MacLeod") })
        {
            byte[] data = [0, .. System.Text.Encoding.Latin1.GetBytes(text), 0];
            body.AddRange(System.Text.Encoding.ASCII.GetBytes(id));
            body.AddRange([0, 0, (byte)data.Length]);
            body.AddRange(data);
        }
        byte[] header = [(byte)'I', (byte)'D', (byte)'3', 2, 0, 0, 0, 0, 0, (byte)body.Count];
        File.WriteAllBytes(path, [.. header, .. body, 0xFF, 0xFB]);

        AudioTags tags = AudioTags.Read(path);
        Assert.Equal("Lobby Time", tags.Title);
        Assert.Equal("Kevin MacLeod", tags.Artist);
    }

    private static byte[] Id3Tag(params (string Id, string Text)[] frames)
    {
        var body = new List<byte>();
        foreach (var (id, text) in frames)
        {
            byte[] data = [3, .. System.Text.Encoding.UTF8.GetBytes(text)];
            body.AddRange(System.Text.Encoding.ASCII.GetBytes(id));
            body.AddRange([0, 0, 0, (byte)data.Length, 0, 0]);
            body.AddRange(data);
        }
        int size = body.Count;
        byte[] header = [(byte)'I', (byte)'D', (byte)'3', 3, 0, 0, 0, 0, (byte)(size >> 7), (byte)(size & 0x7F)];
        return [.. header, .. body, 0xFF, 0xFB]; // followed by the start of an MP3 frame
    }

    [Fact]
    public void Credit_lines()
    {
        Assert.Equal("Music: Fluffing a Duck by Kevin MacLeod  ·  CC BY 4.0", CreditText.Music("Fluffing a Duck", "Kevin MacLeod", "CC BY 4.0"));
        Assert.Equal("Art: Rain  ·  CC0", CreditText.Art("Rain", null, "CC0"));
        Assert.Equal("\"Duck\" Kevin MacLeod (incompetech.com)",
            CreditText.MusicOrAttribution("Duck", "Kevin MacLeod", "CC BY 4.0", "\"{title}\" Kevin MacLeod (incompetech.com)"));
    }

    [Fact]
    public void Reads_png_size()
    {
        using var temp = new TempFolder();
        string path = temp.File("x.png");
        byte[] png = [0x89, (byte)'P', (byte)'N', (byte)'G', 13, 10, 26, 10, 0, 0, 0, 13, (byte)'I', (byte)'H', (byte)'D', (byte)'R',
                      0, 0, 0x0F, 0x00, 0, 0, 0x08, 0x70, 8, 6];
        File.WriteAllBytes(path, png);
        Assert.Equal((3840, 2160), ImageSize.Read(path));
    }

    [Fact]
    public void Per_file_license_overrides_folder_license()
    {
        using var temp = new TempFolder();
        File.WriteAllText(temp.File("license.json"), """{ "license": "CC0", "aiStatus": "human" }""");
        File.WriteAllText(temp.File("b.mp3.license.json"), """{ "license": "CC BY 4.0", "aiStatus": "human" }""");

        Assert.Equal("CC0", InboxLicense.Find(temp.File("a.mp3")).Record?.License);
        Assert.Equal("CC BY 4.0", InboxLicense.Find(temp.File("b.mp3")).Record?.License);
    }
}
