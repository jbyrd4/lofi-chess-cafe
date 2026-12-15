using ChessLoFi.Data.Entities;
using ChessLoFi.Data.Import;
using Microsoft.EntityFrameworkCore;

namespace ChessLoFi.Data.Tests;

public class PgnImporterTests : IDisposable
{
    private readonly TempFolder temp = new();
    private readonly LibraryDbContext db;

    public PgnImporterTests()
    {
        db = LibraryDbContext.Open(temp.File("library.db"));
    }

    public void Dispose()
    {
        db.Dispose();
        Microsoft.Data.Sqlite.SqliteConnection.ClearAllPools(); // release the file so it can be deleted
        temp.Dispose();
    }

    private static string StarterPack => Path.Combine(AppContext.BaseDirectory, "starter-games.pgn");

    [Fact]
    public void Starter_pack_imports_all_50_games()
    {
        ImportReport? report = Import.StarterPack.ImportIfLibraryIsEmpty(db, StarterPack);

        Assert.NotNull(report);
        Assert.Equal(50, report.Imported);
        Assert.Empty(report.Failed);
        Assert.Equal(50, db.Games.Count());

        Game immortal = db.Games.Include(g => g.White).Include(g => g.Black).Include(g => g.Event)
            .Single(g => g.Year == 1851);
        Assert.Equal("Anderssen, Adolf", immortal.White.Name);
        Assert.Equal("Kieseritzky, Lionel", immortal.Black.Name);
        Assert.Equal("London", immortal.Event?.Name);
        Assert.Equal(6, immortal.Month);
        Assert.Equal(45, immortal.PlyCount);
        Assert.StartsWith("e4 e5 f4 exf4 Bc4 Qh4+", immortal.Moves);
        Assert.EndsWith("Be7#", immortal.Moves);
        Assert.Equal("1-0", immortal.Result);
        Assert.NotNull(immortal.Description);
    }

    [Fact]
    public void Players_are_shared_between_games()
    {
        Import.StarterPack.ImportIfLibraryIsEmpty(db, StarterPack);

        Player morphy = db.Players.Single(p => p.Name == "Morphy, Paul");
        int morphyGames = db.Games.Count(g => g.WhiteId == morphy.Id || g.BlackId == morphy.Id);
        Assert.Equal(4, morphyGames);
    }

    [Fact]
    public void Starter_pack_is_not_imported_twice()
    {
        Import.StarterPack.ImportIfLibraryIsEmpty(db, StarterPack);
        Assert.Null(Import.StarterPack.ImportIfLibraryIsEmpty(db, StarterPack));

        ImportReport again = new PgnImporter(db).ImportFile(StarterPack, "test", "test");
        Assert.Equal(0, again.Imported);
        Assert.Equal(50, again.Duplicates);
        Assert.Equal(50, db.Games.Count());
    }

    [Fact]
    public void Malformed_pgn_lands_in_the_import_log_without_crashing()
    {
        string path = temp.File("bad.pgn");
        File.WriteAllText(path, """
            [White "Good"]
            [Black "Game"]
            1. e4 e5 2. Nf3 Nc6 1-0

            [White "Illegal"]
            [Black "Move"]
            1. e4 e5 2. Ke3 1-0

            [White "Nonsense"]
            [Black "Text"]
            1. hello world 0-1

            [White "Cut"]
            [Black "Off"]
            1. d4 d5 2. c4

            [White "Bad"]
            [FEN "this is not a position"]
            1. e4 1-0

            [White "Another"]
            [Black "Good one"]
            1. d4 Nf6 0-1
            """);

        ImportReport report = new PgnImporter(db).ImportFile(path, "test", "test");

        Assert.Equal(2, report.Imported);
        Assert.Equal(4, report.Failed.Count);
        Assert.Contains(report.Failed, f => f.Game == "Illegal - Move" && f.Reason.Contains("Ke3") && f.LineNumber == 5);
        Assert.Contains(report.Failed, f => f.Game == "Cut - Off" && f.Reason.Contains("cut off"));

        string logFile = report.AppendToLog(temp.File("Logs"), new DateTime(2026, 12, 14, 10, 0, 0));
        string log = File.ReadAllText(logFile);
        Assert.EndsWith("import-2026-12-14.log", logFile);
        Assert.Contains("bad.pgn: 2 imported, 0 duplicates skipped, 4 rejected", log);
        Assert.Contains("line 5: Illegal - Move", log);
    }

    [Fact]
    public void Empty_and_garbage_files_do_not_crash()
    {
        string empty = temp.File("empty.pgn");
        File.WriteAllText(empty, "");
        string garbage = temp.File("garbage.pgn");
        File.WriteAllBytes(garbage, [0xFF, 0x00, 0x7B, 0x5B, 0x28, 0x0A, 0x31, 0x2E]);

        var importer = new PgnImporter(db);
        Assert.Equal(0, importer.ImportFile(empty, "test", "test").Imported);
        Assert.Equal(0, importer.ImportFile(garbage, "test", "test").Imported);
    }

    [Fact]
    public void Same_game_with_differently_spelled_names_is_a_duplicate()
    {
        Import.StarterPack.ImportIfLibraryIsEmpty(db, StarterPack);
        string path = temp.File("opera.pgn");
        File.WriteAllText(path, """
            [Event "Paris"]
            [Date "1858.11.02"]
            [White "Paul Morphy"]
            [Black "Duke Karl / Count Isouard"]
            1.e4 e5 2.Nf3 d6 3.d4 Bg4 4.dxe5 Bxf3 5.Qxf3 dxe5 6.Bc4 Nf6 7.Qb3 Qe7
            8.Nc3 c6 9.Bg5 b5 10.Nxb5 cxb5 11.Bxb5+ Nbd7 12.O-O-O Rd8 13.Rxd7 Rxd7
            14.Rd1 Qe6 15.Bxd7+ Nxd7 16.Qb8+ Nxb8 17.Rd8# 1-0

            [White "Paul Morphy"]
            [Black "Somebody Else"]
            [Date "1858.??.??"]
            1.e4 e5 2.Nf3 d6 1-0
            """);

        ImportReport report = new PgnImporter(db).ImportFile(path, "test", "test");

        Assert.Equal(1, report.Duplicates);
        Assert.Equal(1, report.Imported);
    }

    [Fact]
    public void Duplicate_key_ignores_name_spelling()
    {
        var a = new Core.Chess.GameInfo { White = "Morphy, Paul", Black = "Anderssen, Adolf" };
        var b = new Core.Chess.GameInfo { White = "morphy paul", Black = "ANDERSSEN, ADOLF" };
        string[] moves = ["e4", "e5"];

        Assert.Equal(PgnImporter.DuplicateKey(a, moves), PgnImporter.DuplicateKey(b, moves));
    }
}
