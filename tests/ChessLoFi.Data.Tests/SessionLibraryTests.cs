using ChessLoFi.Core.Sessions;
using ChessLoFi.Core.Settings;
using ChessLoFi.Data.Entities;
using ChessLoFi.Data.Sessions;

namespace ChessLoFi.Data.Tests;

public class SessionLibraryTests : IDisposable
{
    private readonly TempFolder temp = new();
    private readonly LibraryDbContext db;
    private readonly SessionLibrary library;

    public SessionLibraryTests()
    {
        db = LibraryDbContext.Open(temp.File("library.db"));
        Import.StarterPack.ImportIfLibraryIsEmpty(db, Path.Combine(AppContext.BaseDirectory, "starter-games.pgn"));
        library = new SessionLibrary(db);
    }

    public void Dispose()
    {
        db.Dispose();
        Microsoft.Data.Sqlite.SqliteConnection.ClearAllPools();
        temp.Dispose();
    }

    [Fact]
    public void Filters_by_player_and_era()
    {
        List<GameCandidate> morphy = library.Games(new GameFilter(Player: "morphy"));
        Assert.NotEmpty(morphy);
        Assert.All(morphy, g => Assert.Contains("Morphy", g.Label));

        List<GameCandidate> romantic = library.Games(new GameFilter(Era: "Romantic"));
        Assert.NotEmpty(romantic);
        Assert.True(romantic.Count < 50);
        Assert.Contains(romantic, g => g.Label.Contains("1851"));
    }

    [Fact]
    public void Label_reads_like_a_chapter_title()
    {
        Assert.Equal("Morphy vs Duke of Brunswick, Paris 1858", SessionLibrary.Label("Morphy, Paul", "Duke of Brunswick", "Paris", 1858));
    }

    [Fact]
    public void Used_games_move_to_the_back_of_the_queue()
    {
        var request = new SessionRequest { LengthSeconds = 600, SecondsPerMove = 1, Seed = 3, Name = "first" };
        var builder = new SessionBuilder(new AppSettings());
        SessionPlan first = builder.Build(request, library.Games(new GameFilter()), []);
        library.RecordUsage(first, OutputMode.RecordWithObs, DateTime.Now);

        SessionPlan second = builder.Build(request, library.Games(new GameFilter()), []);

        Assert.Empty(first.Games.Select(g => g.GameId).Intersect(second.Games.Select(g => g.GameId)));
        Assert.Equal(first.Games.Select(g => g.GameId).Distinct().Count(), db.GameUsages.Count());
    }
}
