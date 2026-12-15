// Imports PGN files into the library.
//
// Each game is replayed move by move. Games with an illegal move, a bad position or a
// missing result are rejected into the import report (and from there the import log)
// instead of stopping the import. Duplicates (same players, year and first 40 plies) are
// skipped, so importing the same file twice is harmless.
//
// The PGN reader streams the file, and saved games are released from memory in batches,
// so large files can be imported.

using System.Security.Cryptography;
using System.Text;
using ChessLoFi.Core.Chess;
using ChessLoFi.Data.Entities;
using Microsoft.EntityFrameworkCore;

namespace ChessLoFi.Data.Import;

public class PgnImporter
{
    private const int BatchSize = 500;

    private readonly LibraryDbContext db;
    private readonly Dictionary<string, int> playerIds = new(StringComparer.OrdinalIgnoreCase);
    private readonly Dictionary<(string Name, int? Year), int> eventIds = new();
    private readonly HashSet<string> keysInThisImport = new();
    private readonly HashSet<string> movesInThisImport = new();

    public PgnImporter(LibraryDbContext db)
    {
        this.db = db;
    }

    /// <param name="source">Shown in the library and credits, e.g. "Starter pack" or "Lichess".</param>
    /// <param name="sourceLicense">e.g. "CC0" or "Public domain (game moves are facts)".</param>
    public ImportReport ImportFile(string path, string source, string sourceLicense, bool isOnline = false)
    {
        return Import(PgnReader.ReadFile(path), Path.GetFileName(path), source, sourceLicense, isOnline);
    }

    public ImportReport Import(IEnumerable<PgnGame> games, string fileName, string source, string sourceLicense,
                               bool isOnline = false)
    {
        var report = new ImportReport { FileName = fileName };
        int pending = 0;

        foreach (PgnGame pgn in games)
        {
            string label = $"{pgn.Tag("White") ?? "?"} - {pgn.Tag("Black") ?? "?"}";

            if (pgn.Problems.Count > 0)
            {
                report.Failed.Add(new ImportFailure(pgn.LineNumber, label, string.Join("; ", pgn.Problems)));
                continue;
            }

            ReplayResult replay = GameReplay.Replay(pgn);
            if (!replay.IsLegal)
            {
                report.Failed.Add(new ImportFailure(pgn.LineNumber, label, replay.Error!));
                continue;
            }
            if (replay.Moves.Count == 0)
            {
                report.Failed.Add(new ImportFailure(pgn.LineNumber, label, "The game has no moves"));
                continue;
            }

            GameInfo info = GameInfo.FromPgn(pgn);
            string key = DuplicateKey(info, replay.SanMoves);
            if (IsDuplicate(key, info, replay.SanMoves))
            {
                report.Duplicates++;
                continue;
            }

            db.Games.Add(ToEntity(pgn, info, replay, key, source, sourceLicense, isOnline));
            report.Imported++;

            if (++pending >= BatchSize)
            {
                SaveAndRelease();
                pending = 0;
            }
        }

        SaveAndRelease();
        return report;
    }

    // Two checks, because sources spell names differently ("Morphy, Paul" vs "Paul Morphy",
    // "Duke Karl / Count Isouard" vs "Duke of Brunswick and Count Isouard"):
    // 1. same players, year and opening moves (the design doc's duplicate key), or
    // 2. the same year and exactly the same moves from start to finish, whatever the names.
    private bool IsDuplicate(string key, GameInfo info, List<string> sanMoves)
    {
        string moves = string.Join(' ', sanMoves);
        int? year = info.Date?.Year;
        bool seenInThisFile = !keysInThisImport.Add(key) | !movesInThisImport.Add($"{year}|{moves}");
        if (seenInThisFile)
            return true;

        return db.Games.Any(g => g.DuplicateKey == key)
            || db.Games.Any(g => g.Year == year && g.PlyCount == sanMoves.Count && g.Moves == moves);
    }

    /// <summary>Players + year + first 40 plies, hashed. Spelling and case of names are ignored.</summary>
    public static string DuplicateKey(GameInfo info, IEnumerable<string> sanMoves)
    {
        string text = $"{Simplify(info.White)}|{Simplify(info.Black)}|{info.Date?.Year}|{string.Join(' ', sanMoves.Take(40))}";
        byte[] hash = SHA256.HashData(Encoding.UTF8.GetBytes(text));
        return Convert.ToHexString(hash, 0, 12);
    }

    private static string Simplify(string name) =>
        new string(name.Where(char.IsLetter).ToArray()).ToLowerInvariant();

    private Game ToEntity(PgnGame pgn, GameInfo info, ReplayResult replay, string key, string source,
                          string sourceLicense, bool isOnline)
    {
        return new Game
        {
            WhiteId = PlayerId(info.White),
            BlackId = PlayerId(info.Black),
            EventId = info.Event == null ? null : EventId(info.Event, info.Date?.Year, info.Site),
            Site = info.Site,
            Year = info.Date?.Year,
            Month = info.Date?.Month,
            Day = info.Date?.Day,
            // Before 1800 most dates come from later reports and are often approximate.
            DateIsUncertain = info.Date == null || (info.Date.Value.Year < 1800 && info.Date.Value.Month == null),
            Round = info.Round,
            Result = info.Result,
            Eco = info.Eco,
            OpeningName = info.Opening,
            PlyCount = replay.Moves.Count,
            TimeControl = info.TimeControl,
            WhiteElo = info.WhiteElo,
            BlackElo = info.BlackElo,
            Moves = string.Join(' ', replay.SanMoves),
            MoveHints = pgn.MoveHints.Count == 0 ? null : string.Join(' ', pgn.MoveHints.Select(h => $"{h.Key}:{h.Value}")),
            StartFen = info.StartFen,
            Source = info.Source ?? source,
            SourceLicense = sourceLicense,
            IsOnline = isOnline,
            Description = info.Description,
            DuplicateKey = key,
            ImportedAt = DateTime.UtcNow,
        };
    }

    // Finds a player by name or alias, creating one if needed. Phase 5 adds fuzzy alias matching.
    private int PlayerId(string name)
    {
        if (playerIds.TryGetValue(name, out int id))
            return id;

        Player? player = db.Players.AsNoTracking().FirstOrDefault(p => p.Name == name)
            ?? db.PlayerAliases.AsNoTracking().Where(a => a.Alias == name).Select(a => a.Player).FirstOrDefault();

        if (player == null)
        {
            player = new Player { Name = name };
            db.Players.Add(player);
            db.SaveChanges();
        }

        playerIds[name] = player.Id;
        return player.Id;
    }

    private int EventId(string name, int? year, string? site)
    {
        if (eventIds.TryGetValue((name, year), out int id))
            return id;

        Event? found = db.Events.AsNoTracking().FirstOrDefault(e => e.Name == name && e.StartYear == year);
        if (found == null)
        {
            found = new Event { Name = name, StartYear = year, City = site };
            db.Events.Add(found);
            db.SaveChanges();
        }

        eventIds[(name, year)] = found.Id;
        return found.Id;
    }

    // Saving in batches and forgetting saved games keeps memory flat on big files.
    private void SaveAndRelease()
    {
        db.SaveChanges();
        db.ChangeTracker.Clear();
    }
}
