using ChessLoFi.Core.Settings;

namespace ChessLoFi.Core.Tests;

public class SettingsTests
{
    [Fact]
    public void Defaults_match_the_design_doc()
    {
        var s = new AppSettings();

        Assert.Equal(OutputMode.RecordWithObs, s.Output.Mode);
        Assert.Equal((3840, 2160), (s.Output.Width, s.Output.Height));
        Assert.Equal((2160, 3840), (s.Output.ShortsWidth, s.Output.ShortsHeight));
        Assert.Equal(60, s.Output.FramesPerSecond);
        Assert.Equal(3600, s.Session.LengthSeconds);
        Assert.Equal(60, s.Session.ShortsLengthSeconds);
        Assert.Equal(2.0, s.Session.SecondsPerMove);
        Assert.Equal(LeadMode.Length, s.Session.LeadMode);
        Assert.Equal(20, s.Session.SpeedFlexPercent);
        Assert.True(s.Session.FinaleMode);
        Assert.False(s.Session.IncludeOnlineGames);
        Assert.Equal(3.0, s.Playback.TitleCardSeconds);
        Assert.Equal(4.0, s.Playback.FinalPositionHoldSeconds);
        Assert.Equal(2.0, s.Playback.DelayBetweenGamesSeconds);
        Assert.Equal(250, s.Playback.PieceAnimationMs);
        Assert.Equal(4.0, s.Playback.AnimationOffAboveMovesPerSecond);
        Assert.Equal(10.0, s.Playback.NowPlayingSeconds);
        Assert.Equal(TrackTransition.Crossfade, s.Audio.Transition);
        Assert.Equal(3.0, s.Audio.CrossfadeSeconds);
        Assert.Equal(-14.0, s.Audio.LoudnessTargetLufs);
        Assert.False(s.Audio.MoveClick);
        Assert.Equal(Notation.Letters, s.Look.Notation);
        Assert.Equal(VisualStyle.CrispHd, s.Look.VisualStyle);
        Assert.Equal("classic-right", s.Look.Layout);
        Assert.Equal(50, s.Repeats.TrackNoRepeatWindow);
        Assert.Equal(24, s.Repeats.StreamGameNoRepeatHours);
        Assert.True(s.Repeats.PreferNeverUsedGames);
        Assert.Equal(120, s.Stream.GenreRotationMinutes);
        Assert.True(s.Stream.ShuffleGenres);
        Assert.True(s.Stream.StopAfterCurrentGame);
        Assert.Equal(("localhost", 4455), (s.Obs.Host, s.Obs.Port));
        Assert.Equal("hevc_nvenc", s.Export.VideoCodec);
        Assert.Equal(320, s.Export.AudioBitrateKbps);
    }

    [Fact]
    public void Branding_defaults_match_the_design_doc()
    {
        var b = new BrandingSettings();

        Assert.Equal("Lofi Chess Café", b.ChannelName);
        Assert.Equal(ScreenCorner.BottomRight, b.Watermark.Corner);
        Assert.Equal(64, b.Watermark.HeightAt1080p);
        Assert.Equal(0.6, b.Watermark.Opacity);
    }

    [Fact]
    public void Missing_file_is_created_with_every_default()
    {
        using var temp = new TempFolder();
        string path = temp.File("settings.json");

        var result = JsonSettingsFile.Load<AppSettings>(path);

        Assert.Null(result.Problem);
        Assert.True(File.Exists(path));
        string json = File.ReadAllText(path);
        Assert.Contains("\"secondsPerMove\": 2", json);
        Assert.Contains("\"mode\": \"recordWithObs\"", json);
        Assert.Contains("\"port\": 4455", json);
    }

    [Fact]
    public void Hand_edited_values_are_kept_and_missing_ones_filled_in()
    {
        using var temp = new TempFolder();
        string path = temp.File("settings.json");
        File.WriteAllText(path, """
            {
              // A comment, as someone editing by hand might add
              "session": { "secondsPerMove": 5, "leadMode": "speed" },
              "look": { "notation": "Figurines" },
            }
            """);

        var result = JsonSettingsFile.Load<AppSettings>(path);

        Assert.Null(result.Problem);
        Assert.Equal(5.0, result.Settings.Session.SecondsPerMove);
        Assert.Equal(LeadMode.Speed, result.Settings.Session.LeadMode);
        Assert.Equal(Notation.Figurines, result.Settings.Look.Notation);
        Assert.Equal(3600, result.Settings.Session.LengthSeconds);
        Assert.Equal(60, result.Settings.Output.FramesPerSecond);

        // The file now lists the settings that were missing.
        Assert.Contains("\"framesPerSecond\": 60", File.ReadAllText(path));
    }

    [Fact]
    public void Broken_file_is_backed_up_and_defaults_used()
    {
        using var temp = new TempFolder();
        string path = temp.File("settings.json");
        File.WriteAllText(path, "{ \"session\": { \"secondsPerMove\": oops } }");

        var result = JsonSettingsFile.Load<AppSettings>(path);

        Assert.NotNull(result.Problem);
        Assert.Equal(2.0, result.Settings.Session.SecondsPerMove);
        string backup = Assert.Single(Directory.GetFiles(temp.Path, "settings.broken-*.json"));
        Assert.Contains("oops", File.ReadAllText(backup));
        Assert.True(File.Exists(path));
    }

    [Fact]
    public void Branding_file_keeps_the_accented_channel_name_readable()
    {
        using var temp = new TempFolder();
        string path = temp.File("branding.json");

        JsonSettingsFile.Load<BrandingSettings>(path);

        Assert.Contains("Lofi Chess Café", File.ReadAllText(path));
    }
}
