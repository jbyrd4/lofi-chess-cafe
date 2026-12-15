// Writes the ready-to-paste YouTube text for a session: title, description (intro, chapters,
// credits, hashtags) and tags.
//
// YouTube's limits: title 100 characters, description 5,000, tags 500 in total (a tag with a
// space counts its quote marks too), and hashtags work only when there are 60 or fewer; the
// first three show above the title. Chapters need the first at 0:00, at least three, and each
// at least 10 seconds long, otherwise YouTube ignores them, so they are left out.
//
// The wording comes from two editable files in the library's Templates folder, so it can be
// tuned without code: title.txt and description.txt (created with the defaults below).

using System.Text;
using ChessLoFi.Core.Sessions;

namespace ChessLoFi.Core.Metadata;

/// <summary>Facts about the session's games that feed titles and tags.</summary>
public record GameFacts(string White, string Black, string? Event, int? Year, string? Opening);

public record YouTubeText(string Title, string Description, IReadOnlyList<string> Tags, IReadOnlyList<string> Hashtags, string Chapters)
{
    public const int MaxTitle = 100;
    public const int MaxDescription = 5000;
    public const int MaxTagCharacters = 500;

    public const string DefaultTitleTemplate = "{length} of {style}Lofi • {games} | {channel}";

    public const string DefaultDescriptionTemplate =
        """
        {length} of {style}lofi music with {games_lower}, played move by move. Study, relax or follow along.

        {chapters}
        Music
        {credits}

        Made by {channel}. All music and art in our videos is made by people, never by AI.

        {hashtags}
        """;

    // Always useful search terms, added after the session's own.
    private static readonly string[] EvergreenTags =
    [
        "lofi", "chess", "lofi chess", "study music", "chess games", "lofi hip hop", "relaxing music",
        "chill music", "focus music", "classic chess games", "chess history", "music to study to",
    ];

    public static YouTubeText Build(SessionPlan plan, IReadOnlyList<GameFacts> games, IReadOnlyList<string> credits,
                                    string channel, string? titleTemplate = null, string? descriptionTemplate = null)
    {
        string length = LengthWords(plan.GamesSeconds);
        string style = plan.MusicStyle is { Length: > 0 } s ? TitleCase(s) + " " : "";
        string gamesPhrase = GamesPhrase(plan, games);

        string title = Fill(titleTemplate ?? DefaultTitleTemplate, length, style, gamesPhrase, channel);
        if (title.Length > MaxTitle)
            title = Fill("{length} of {style}Lofi • {games}", length, style, gamesPhrase, channel);
        if (title.Length > MaxTitle)
            title = title[..(MaxTitle - 1)].TrimEnd() + "…";

        string chapters = ChapterList(plan);
        List<string> hashtags = HashtagList(plan);
        string description = Fill(descriptionTemplate ?? DefaultDescriptionTemplate, length, style, gamesPhrase, channel)
            .Replace("{chapters}", chapters.Length > 0 ? "Games\n" + chapters + "\n" : "")
            .Replace("{credits}", string.Join("\n", credits.Distinct()))
            .Replace("{hashtags}", string.Join(" ", hashtags))
            .Replace("\r\n", "\n");
        if (description.Length > MaxDescription)
            description = description[..(MaxDescription - 1)] + "…";

        return new YouTubeText(title, description, TagList(plan, games), hashtags, chapters);
    }

    /// <summary>The whole file: title, description and tags, with headings.</summary>
    public string ToFileText() =>
        $"TITLE\n{Title}\n\nDESCRIPTION\n{Description}\n\nTAGS\n{string.Join(", ", Tags)}\n";

    private static string Fill(string template, string length, string style, string games, string channel) => template
        .Replace("{length}", length)
        .Replace("{style}", style)
        .Replace("{games}", games)
        .Replace("{games_lower}", games.ToLowerInvariant())
        .Replace("{channel}", channel)
        .Trim();

    /// <summary>"4 Hours", "1 Hour 30 Minutes", "2 Minutes", "45 Seconds".</summary>
    public static string LengthWords(double seconds)
    {
        var time = TimeSpan.FromSeconds(Math.Round(seconds / 60) * 60);
        if (seconds < 60)
            return $"{Math.Round(seconds)} Seconds";
        string Plural(int n, string word) => n == 1 ? $"1 {word}" : $"{n} {word}s";
        int hours = (int)time.TotalHours;
        return hours == 0 ? Plural(time.Minutes, "Minute")
            : time.Minutes == 0 ? Plural(hours, "Hour")
            : $"{Plural(hours, "Hour")} {Plural(time.Minutes, "Minute")}";
    }

    private static string GamesPhrase(SessionPlan plan, IReadOnlyList<GameFacts> games)
    {
        if (Era.Find(plan.GameFilter) is Era era)
            return $"{era.Name}-Era Chess Classics".Replace("era-Era", "Era");
        if (plan.GameFilter is { Length: > 0 } filter)
            return $"{TitleCase(filter)} Chess Games";
        if (games.Count == 1)
            return $"{games[0].White} vs {games[0].Black}";
        return "Classic Chess Games";
    }

    /// <summary>"0:00 Morphy vs Duke of Brunswick, Paris 1858", one per line, or "" when YouTube would ignore them.</summary>
    public static string ChapterList(SessionPlan plan)
    {
        if (plan.Games.Count < 3 || plan.Games.Any(g => g.TotalSeconds < 10))
            return "";
        var text = new StringBuilder();
        foreach (SessionGame game in plan.Games)
        {
            var at = TimeSpan.FromSeconds(Math.Floor(game.StartSeconds));
            string stamp = at.TotalHours >= 1 ? $"{(int)at.TotalHours}:{at:mm\\:ss}" : $"{(int)at.TotalMinutes}:{at:ss}";
            text.AppendLine($"{stamp} {game.Label}");
        }
        return text.ToString().TrimEnd() + "\n";
    }

    public static List<string> HashtagList(SessionPlan plan)
    {
        var tags = new List<string> { "#lofi", "#chess" };
        if (plan.MusicStyle is { Length: > 0 } style)
            tags.Add("#" + new string(style.Where(char.IsLetterOrDigit).ToArray()).ToLowerInvariant() + "lofi");
        tags.Add("#studymusic");
        if (Era.Find(plan.GameFilter) is null && plan.GameFilter is { Length: > 0 } filter)
            tags.Add("#" + new string(filter.Where(char.IsLetterOrDigit).ToArray()).ToLowerInvariant());
        return tags.Where(t => t.Length > 1).Distinct().Take(5).ToList();
    }

    /// <summary>Session tags first (style, players, events, eras, openings), then evergreen ones, up to 500 characters.</summary>
    public static List<string> TagList(SessionPlan plan, IReadOnlyList<GameFacts> games)
    {
        var wanted = new List<string>();
        if (plan.MusicStyle is { Length: > 0 } style)
        {
            wanted.Add($"{style} lofi");
            wanted.Add($"{style} music");
        }
        if (plan.GameFilter is { Length: > 0 } filter)
            wanted.Add(Era.Find(filter) is Era era ? EraTag(era) : filter);

        foreach (GameFacts game in games)
        {
            wanted.Add(game.White);
            wanted.Add(game.Black);
        }
        wanted.AddRange(games.Select(g => g.Event).OfType<string>());
        wanted.AddRange(games.Select(g => Era.Of(g.Year)).OfType<Era>().Select(EraTag));
        wanted.AddRange(games.Select(g => g.Opening).OfType<string>());
        wanted.AddRange(EvergreenTags);

        var tags = new List<string>();
        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        int used = 0;
        foreach (string raw in wanted)
        {
            string tag = Clean(raw);
            if (tag.Length < 2 || !seen.Add(tag))
                continue;
            int cost = TagCost(tag) + (tags.Count > 0 ? 1 : 0); // plus the comma
            if (used + cost > MaxTagCharacters)
                continue; // a shorter tag later may still fit
            tags.Add(tag);
            used += cost;
        }
        return tags;
    }

    private static string EraTag(Era era) =>
        era.Name.EndsWith("era", StringComparison.OrdinalIgnoreCase) ? $"{era.Name} chess" : $"{era.Name} era chess";

    /// <summary>How YouTube counts a tag: its length, plus 2 for the quote marks a space adds.</summary>
    public static int TagCost(string tag) => tag.Length + (tag.Contains(' ') ? 2 : 0);

    public static int TagsLength(IReadOnlyList<string> tags) => tags.Sum(TagCost) + Math.Max(0, tags.Count - 1);

    // YouTube refuses tags with < or > and very long ones.
    private static string Clean(string tag)
    {
        string clean = new string(tag.Where(c => c != '<' && c != '>' && c != ',' && c != '"').ToArray()).Trim();
        return clean.Length > 100 ? clean[..100].Trim() : clean;
    }

    private static string TitleCase(string text) =>
        string.Join(' ', text.Split(' ', StringSplitOptions.RemoveEmptyEntries).Select(w => char.ToUpperInvariant(w[0]) + w[1..]));
}
