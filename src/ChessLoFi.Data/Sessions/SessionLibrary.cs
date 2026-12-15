// The session builder's view of the library: games and tracks matching the Session tab's
// filters, with their usage history, and recording what a session used.

using ChessLoFi.Core.Metadata;
using ChessLoFi.Core.Playback;
using ChessLoFi.Core.Sessions;
using ChessLoFi.Core.Settings;
using ChessLoFi.Data.Entities;
using Microsoft.EntityFrameworkCore;

namespace ChessLoFi.Data.Sessions;

/// <summary>Session tab filters. Empty or null means "any".</summary>
public record GameFilter(string? Player = null, string? Era = null, string? Event = null, string? Tag = null, bool IncludeOnline = false)
{
    /// <summary>The filter in words for titles: "Carlsen", "Romantic", "Carlsen · Modern".</summary>
    public string? Summary()
    {
        var parts = new[] { Player, Event, Tag, Era }.Where(p => !string.IsNullOrWhiteSpace(p)).Select(p => p!.Trim()).ToList();
        return parts.Count == 0 ? null : string.Join(" · ", parts);
    }
}

public class SessionLibrary
{
    private readonly LibraryDbContext db;

    public SessionLibrary(LibraryDbContext db) => this.db = db;

    public List<GameCandidate> Games(GameFilter filter)
    {
        IQueryable<Game> query = FilteredGames(filter);
        var rows = query
            .Select(g => new
            {
                g.Id,
                g.PlyCount,
                White = g.White.Name,
                Black = g.Black.Name,
                Event = g.Event == null ? null : g.Event.Name,
                g.Site,
                g.Year,
                LastUsed = db.GameUsages.Where(u => u.GameId == g.Id).Max(u => (DateTime?)u.PlayedAt),
            })
            .ToList();

        return rows
            .OrderBy(r => r.Id) // a stable order, so the seed gives the same shuffle every time
            .Select(r => new GameCandidate(r.Id, r.PlyCount, Label(r.White, r.Black, r.Event ?? r.Site, r.Year), r.LastUsed))
            .ToList();
    }

    /// <summary>Exactly these games, in this order (for Speed and Playlist lead).</summary>
    public List<GameCandidate> GamesById(IReadOnlyList<int> ids)
    {
        var rows = db.Games.AsNoTracking()
            .Where(g => ids.Contains(g.Id))
            .Select(g => new { g.Id, g.PlyCount, White = g.White.Name, Black = g.Black.Name, Event = g.Event == null ? null : g.Event.Name, g.Site, g.Year })
            .ToList()
            .ToDictionary(r => r.Id);
        return ids.Where(rows.ContainsKey)
            .Select(id => rows[id])
            .Select(r => new GameCandidate(r.Id, r.PlyCount, Label(r.White, r.Black, r.Event ?? r.Site, r.Year)))
            .ToList();
    }

    public List<TrackCandidate> Tracks(string? style)
    {
        IQueryable<Track> query = db.Tracks.AsNoTracking();
        if (!string.IsNullOrWhiteSpace(style))
            query = query.Where(t => t.Style == style);
        return query
            .OrderBy(t => t.Id)
            .Select(t => new TrackCandidate(t.Id, t.Title, t.Artist, t.DurationSeconds, t.LoudnessLufs, t.Energy, t.LastPlayed))
            .ToList();
    }

    public List<string> MusicStyles() =>
        db.Tracks.Where(t => t.Style != null).Select(t => t.Style!).Distinct().OrderBy(s => s).ToList();

    public List<string> TagNames() => db.Tags.Select(t => t.Name).OrderBy(n => n).ToList();

    /// <summary>Facts about the session's games for the YouTube title and tags.</summary>
    public List<GameFacts> Facts(SessionPlan plan)
    {
        var ids = plan.Games.Select(g => g.GameId).Distinct().ToList();
        var rows = db.Games.AsNoTracking()
            .Where(g => ids.Contains(g.Id))
            .Select(g => new { g.Id, White = g.White.Name, Black = g.Black.Name, Event = g.Event == null ? null : g.Event.Name, g.Year, g.OpeningName })
            .ToList()
            .ToDictionary(r => r.Id);
        return ids.Where(rows.ContainsKey).Select(id => rows[id])
            .Select(r => new GameFacts(GameCardText.DisplayName(r.White), GameCardText.DisplayName(r.Black), r.Event, r.Year, r.OpeningName))
            .ToList();
    }

    /// <summary>Remembers what a session used, so later sessions prefer other games and tracks.</summary>
    public void RecordUsage(SessionPlan plan, OutputMode mode, DateTime when)
    {
        foreach (int gameId in plan.Games.Select(g => g.GameId).Distinct())
            db.GameUsages.Add(new GameUsage { GameId = gameId, PlayedAt = when, OutputMode = mode.ToString(), SessionName = plan.Name });

        var trackIds = plan.Tracks.Select(t => t.TrackId).ToList();
        foreach (Track track in db.Tracks.Where(t => trackIds.Contains(t.Id)))
        {
            track.PlayCount += trackIds.Count(id => id == track.Id);
            track.LastPlayed = when;
        }
        db.SaveChanges();
    }

    /// <summary>"Morphy vs Duke of Brunswick, Paris 1858".</summary>
    public static string Label(string white, string black, string? place, int? year)
    {
        string label = $"{Surname(white)} vs {Surname(black)}";
        string where = string.Join(" ", new[] { place, year?.ToString() }.Where(p => !string.IsNullOrWhiteSpace(p)));
        return where.Length > 0 ? $"{label}, {where}" : label;
    }

    // "Morphy, Paul" → "Morphy"; "Duke of Brunswick" stays whole.
    private static string Surname(string pgnName)
    {
        int comma = pgnName.IndexOf(',');
        return comma > 0 ? pgnName[..comma].Trim() : pgnName.Trim();
    }

    private IQueryable<Game> FilteredGames(GameFilter filter)
    {
        IQueryable<Game> query = db.Games.AsNoTracking();
        if (!filter.IncludeOnline)
            query = query.Where(g => !g.IsOnline);

        if (!string.IsNullOrWhiteSpace(filter.Player))
        {
            string name = filter.Player.Trim().ToLower();
            query = query.Where(g =>
                g.White.Name.ToLower().Contains(name) || g.Black.Name.ToLower().Contains(name)
                || g.White.Aliases.Any(a => a.Alias.ToLower().Contains(name))
                || g.Black.Aliases.Any(a => a.Alias.ToLower().Contains(name)));
        }

        if (Era.Find(filter.Era) is Era era)
            query = query.Where(g => g.Year >= era.FromYear && g.Year <= era.ToYear);

        if (!string.IsNullOrWhiteSpace(filter.Event))
        {
            string name = filter.Event.Trim().ToLower();
            query = query.Where(g => (g.Event != null && g.Event.Name.ToLower().Contains(name)) || (g.Site != null && g.Site.ToLower().Contains(name)));
        }

        if (!string.IsNullOrWhiteSpace(filter.Tag))
        {
            string tag = filter.Tag.Trim().ToLower();
            query = query.Where(g => g.Tags.Any(t => t.Tag.Name.ToLower() == tag));
        }
        return query;
    }
}
