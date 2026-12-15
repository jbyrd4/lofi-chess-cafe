using ChessLoFi.Core.Metadata;
using ChessLoFi.Core.Sessions;
using ChessLoFi.Core.Settings;

namespace ChessLoFi.Core.Tests.Sessions;

// Phase 4 acceptance: sessions end within 1 second of the target, replay identically, never
// repeat a game, keep tags under 500 characters, and the publish check names what blocks.
public class SessionBuilderTests
{
    private static List<GameCandidate> Games(int count, int seed = 3)
    {
        var random = new Random(seed);
        return Enumerable.Range(1, count)
            .Select(i => new GameCandidate(i, random.Next(20, 140), $"Player {i} vs Player {i + 100}, Event {i} {1850 + i}"))
            .ToList();
    }

    private static List<TrackCandidate> Tracks(int count, string style = "western") =>
        Enumerable.Range(1, count)
            .Select(i => new TrackCandidate(1000 + i, $"{style} song {i}", "Ana Lee", 150 + i * 7, -18 + i % 5, Energy: i % 3 == 0 ? 5 : 2))
            .ToList();

    private static SessionPlan Build(SessionRequest request, List<GameCandidate> games, List<TrackCandidate> tracks, AppSettings? settings = null) =>
        new SessionBuilder(settings ?? new AppSettings()).Build(request, games, tracks);

    [Fact]
    public void Two_minutes_of_Carlsen_ends_within_a_second()
    {
        var request = new SessionRequest { LengthSeconds = 120, SecondsPerMove = 2, MusicStyle = "cyberpunk", GameFilter = "Carlsen", Seed = 1 };
        SessionPlan plan = Build(request, Games(12), Tracks(8, "cyberpunk"));

        Assert.InRange(plan.GamesSeconds, 119, 121);
        Assert.NotEmpty(plan.Tracks);
        Assert.InRange(plan.MusicTimeline().TotalSeconds, plan.GamesSeconds - 0.001, plan.GamesSeconds + 0.001);
    }

    [Fact]
    public void Four_hours_of_Romantic_games_ends_within_a_second_without_repeats()
    {
        var request = new SessionRequest { LengthSeconds = 4 * 3600, SecondsPerMove = 2, MusicStyle = "western", GameFilter = "Romantic", Seed = 9 };
        SessionPlan plan = Build(request, Games(400), Tracks(70));

        Assert.InRange(plan.GamesSeconds, 4 * 3600 - 1, 4 * 3600 + 1);
        Assert.Equal(plan.Games.Count, plan.Games.Select(g => g.GameId).Distinct().Count());
        Assert.All(plan.Games, g => Assert.InRange(g.SecondsPerMove, 1.6, 2.4));
        Assert.Empty(plan.Warnings);
        Assert.True(plan.Tracks.Sum(t => t.DurationSeconds) >= plan.GamesSeconds);
    }

    [Theory]
    [InlineData(10)]
    [InlineData(45)]
    [InlineData(600)]
    [InlineData(3 * 3600 + 17)]
    public void Any_length_is_hit(double seconds)
    {
        var request = new SessionRequest { LengthSeconds = seconds, SecondsPerMove = 1, Seed = 4 };
        SessionPlan plan = Build(request, Games(300), Tracks(40));
        Assert.InRange(plan.GamesSeconds, seconds - 1, seconds + 1);
    }

    [Fact]
    public void Ten_seconds_uses_finale_mode()
    {
        var request = new SessionRequest { LengthSeconds = 10, SecondsPerMove = 2, Seed = 2 };
        SessionPlan plan = Build(request, Games(5), Tracks(3));

        SessionGame game = Assert.Single(plan.Games);
        Assert.True(game.FirstPly > 0);
        Assert.InRange(plan.GamesSeconds, 9.999, 10.001);
    }

    [Fact]
    public void Same_seed_and_library_give_the_same_session()
    {
        var request = new SessionRequest { LengthSeconds = 1800, SecondsPerMove = 1.5, Seed = 77 };
        SessionPlan a = Build(request, Games(100), Tracks(20));
        SessionPlan b = Build(request, Games(100), Tracks(20));

        Assert.Equal(a.Games.Select(g => (g.GameId, g.FirstPly, g.Plies)), b.Games.Select(g => (g.GameId, g.FirstPly, g.Plies)));
        Assert.Equal(a.Tracks.Select(t => t.TrackId), b.Tracks.Select(t => t.TrackId));
    }

    [Fact]
    public void Saved_session_replays_the_identical_timeline()
    {
        using var temp = new TempFolder();
        var request = new SessionRequest { LengthSeconds = 1800, SecondsPerMove = 1.5, Seed = 5, Name = "test: 30/min?" };
        SessionPlan plan = Build(request, Games(100), Tracks(20));
        string path = Path.Combine(temp.Path, SessionFile.FileNameFor(plan));

        SessionFile.Save(plan, path);
        SessionPlan loaded = SessionFile.Load(path);

        Assert.Equal(plan.Games.Count, loaded.Games.Count);
        for (int i = 0; i < plan.Games.Count; i++)
        {
            Assert.Equal(plan.Games[i].GameId, loaded.Games[i].GameId);
            Assert.Equal(plan.Games[i].StartSeconds, loaded.Games[i].StartSeconds);
            Assert.Equal(plan.Games[i].SecondsPerMove, loaded.Games[i].SecondsPerMove);
        }
        Assert.Equal(plan.MusicTimeline().TotalSeconds, loaded.MusicTimeline().TotalSeconds);
        for (int i = 0; i < plan.Tracks.Count; i++)
            Assert.Equal(plan.MusicTimeline().StartOf(i), loaded.MusicTimeline().StartOf(i));
    }

    [Fact]
    public void Never_used_games_come_first()
    {
        var games = Games(30).Select(g => g with { LastUsed = DateTime.Now }).ToList();
        games[17] = games[17] with { LastUsed = null };
        var request = new SessionRequest { LengthSeconds = 300, SecondsPerMove = 1, Seed = 1 };
        SessionPlan plan = Build(request, games, Tracks(5));
        Assert.Equal(games[17].Id, plan.Games[0].GameId);
    }

    [Fact]
    public void Running_out_of_games_is_a_warning_not_a_repeat()
    {
        var request = new SessionRequest { LengthSeconds = 4 * 3600, SecondsPerMove = 1, Seed = 1 };
        SessionPlan plan = Build(request, Games(5), Tracks(5));

        Assert.Equal(5, plan.Games.Select(g => g.GameId).Distinct().Count());
        Assert.Contains(plan.Warnings, w => w.Contains("ran out"));
    }

    [Fact]
    public void Playlist_leads_solves_the_speed()
    {
        var games = Games(3);
        var request = new SessionRequest { LeadMode = LeadMode.Playlist, LengthSeconds = 600, Seed = 1 };
        SessionPlan plan = Build(request, games, Tracks(5));

        Assert.Equal(games.Select(g => g.Id), plan.Games.Select(g => g.GameId));
        Assert.InRange(plan.GamesSeconds, 599, 601);
    }

    [Fact]
    public void Speed_leads_keeps_the_speed()
    {
        var request = new SessionRequest { LeadMode = LeadMode.Speed, SecondsPerMove = 3, Seed = 1 };
        SessionPlan plan = Build(request, Games(2), Tracks(5));
        Assert.All(plan.Games, g => Assert.Equal(3, g.SecondsPerMove));
    }

    [Fact]
    public void Music_ends_with_a_fade_at_the_last_game()
    {
        var request = new SessionRequest { LengthSeconds = 900, SecondsPerMove = 2, Seed = 1 };
        SessionPlan plan = Build(request, Games(50), Tracks(10));
        var music = plan.MusicTimeline();
        int last = music.Count - 1;

        Assert.InRange(plan.EndFadeSeconds, 8, 15);
        Assert.Equal(0, music.VolumeAt(last, plan.GamesSeconds), 3);
        Assert.InRange(music.VolumeAt(last, plan.GamesSeconds - plan.EndFadeSeconds / 2), 0.4, 0.6);
    }

    [Fact]
    public void Two_high_energy_tracks_are_not_played_in_a_row()
    {
        var tracks = new List<TrackCandidate>
        {
            new(1, "a", null, 100, -14, 5), new(2, "b", null, 100, -14, 5), new(3, "c", null, 100, -14, 1),
            new(4, "d", null, 100, -14, 4), new(5, "e", null, 100, -14, 2),
        };
        var order = SessionBuilder.AvoidEnergyRuns(tracks);
        for (int i = 1; i < order.Count; i++)
            Assert.False(order[i - 1].Energy >= 4 && order[i].Energy >= 4, $"{order[i - 1].Title} then {order[i].Title}");
    }

    [Fact]
    public void Tags_never_exceed_500_characters()
    {
        var request = new SessionRequest { LengthSeconds = 4 * 3600, SecondsPerMove = 2, MusicStyle = "western", GameFilter = "Romantic", Seed = 9 };
        SessionPlan plan = Build(request, Games(400), Tracks(30));
        var facts = plan.Games.Select(g => new GameFacts($"Very Long Player Name Number {g.GameId}", "Another Long Opponent", $"Grand Tournament {g.GameId}", 1860, "Sicilian Defense")).ToList();

        YouTubeText text = YouTubeText.Build(plan, facts, ["Music: x"], "Lofi Chess Café");

        Assert.InRange(YouTubeText.TagsLength(text.Tags), 400, 500);
        Assert.InRange(text.Hashtags.Count, 3, 5);
        Assert.True(text.Title.Length <= 100);
        Assert.Equal("4 Hours of Western Lofi • Romantic-Era Chess Classics | Lofi Chess Café", text.Title);
        Assert.StartsWith("0:00 ", text.Chapters);
        Assert.Contains("Music: x", text.Description);
    }

    [Fact]
    public void Publish_check_names_placeholders_and_unverified_assets()
    {
        var problems = PublishCheck.Problems(
        [
            new AssetUse("Music", "Rain", false, "human"),
            new AssetUse("Music", "Test beat", true, "human"),
            new AssetUse("Background", "Cafe", false, "unknown"),
        ]);

        Assert.Equal(2, problems.Count);
        Assert.Contains(problems, p => p.Contains("Test beat") && p.Contains("placeholder"));
        Assert.Contains(problems, p => p.Contains("Cafe") && p.Contains("unknown"));
    }

    [Theory]
    [InlineData("2:00:00", 7200)]
    [InlineData("4:30", 270)]
    [InlineData("90", 90)]
    [InlineData("1h30m", 5400)]
    [InlineData("2h", 7200)]
    [InlineData("45m", 2700)]
    public void Reads_typed_lengths(string text, double seconds) => Assert.Equal(seconds, SpeedLimits.ParseLength(text));

    [Fact]
    public void Sliders_are_logarithmic_and_round_trip()
    {
        Assert.Equal(10, SpeedLimits.LengthFromSlider(0), 3);
        Assert.Equal(60, SpeedLimits.LengthFromSlider(0.25), 3);
        Assert.Equal(3600, SpeedLimits.LengthFromSlider(0.75), 3);
        Assert.Equal(86400, SpeedLimits.LengthFromSlider(1), 3);
        Assert.Equal(0.6, SpeedLimits.SliderFromLength(SpeedLimits.LengthFromSlider(0.6)), 6);
        Assert.Equal(30, SpeedLimits.SpeedFromSlider(0), 6);
        Assert.Equal(0.1, SpeedLimits.SpeedFromSlider(1), 6);
        Assert.Equal(0.3, SpeedLimits.SliderFromSpeed(SpeedLimits.SpeedFromSlider(0.3)), 6);
    }
}
