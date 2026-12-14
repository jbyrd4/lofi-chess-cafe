// Turns PGN tag pairs into clean values for the database: names, a date that may be only
// partly known, ratings and so on. Unknown values ("?", "????.??.??") become null.

using System.Globalization;

namespace ChessLoFi.Core.Chess;

/// <summary>A date where the month or day may be unknown, as is common for old games.</summary>
public readonly record struct PartialDate(int Year, int? Month = null, int? Day = null)
{
    /// <summary>Reads PGN dates: "1851.06.21", "1851.??.??", "1851". Null when the year is unknown.</summary>
    public static PartialDate? Parse(string? text)
    {
        if (string.IsNullOrWhiteSpace(text))
            return null;

        string[] parts = text.Trim().Split('.', '-', '/');
        if (!int.TryParse(parts[0], NumberStyles.None, CultureInfo.InvariantCulture, out int year) || year < 1000)
            return null;

        int? month = parts.Length > 1 && int.TryParse(parts[1], out int m) && m is >= 1 and <= 12 ? m : null;
        int? day = month != null && parts.Length > 2 && int.TryParse(parts[2], out int d) && d is >= 1 and <= 31 ? d : null;
        return new PartialDate(year, month, day);
    }

    /// <summary>Back to PGN form, with "??" for unknown parts.</summary>
    public override string ToString() =>
        $"{Year:0000}.{(Month is int m ? m.ToString("00") : "??")}.{(Day is int d ? d.ToString("00") : "??")}";
}

public class GameInfo
{
    public string White { get; init; } = "?";
    public string Black { get; init; } = "?";
    public string? Event { get; init; }
    public string? Site { get; init; }
    public PartialDate? Date { get; init; }
    public string? Round { get; init; }
    public string Result { get; init; } = "*";
    public int? WhiteElo { get; init; }
    public int? BlackElo { get; init; }
    public string? Eco { get; init; }
    public string? Opening { get; init; }
    public string? TimeControl { get; init; }
    public string? StartFen { get; init; }

    /// <summary>Short text for the title card. Not a standard PGN tag; our starter pack uses it.</summary>
    public string? Description { get; init; }

    /// <summary>Where the game came from (PGN "Source" tag), if the file says.</summary>
    public string? Source { get; init; }

    public static GameInfo FromPgn(PgnGame game) => new()
    {
        White = Known(game.Tag("White")) ?? "?",
        Black = Known(game.Tag("Black")) ?? "?",
        Event = Known(game.Tag("Event")),
        Site = Known(game.Tag("Site")),
        Date = PartialDate.Parse(game.Tag("Date")) ?? PartialDate.Parse(game.Tag("EventDate")),
        Round = Known(game.Tag("Round")),
        Result = game.Result is string r && r != "*" ? r : Known(game.Tag("Result")) ?? "*",
        WhiteElo = Number(game.Tag("WhiteElo")),
        BlackElo = Number(game.Tag("BlackElo")),
        Eco = Known(game.Tag("ECO")),
        Opening = Known(game.Tag("Opening")),
        TimeControl = Known(game.Tag("TimeControl")),
        StartFen = Known(game.Tag("FEN")),
        Description = Known(game.Tag("Description")),
        Source = Known(game.Tag("Source")),
    };

    // PGN uses "?" and "-" for unknown values.
    private static string? Known(string? value)
    {
        string? trimmed = value?.Trim();
        return string.IsNullOrEmpty(trimmed) || trimmed.All(c => c is '?' or '-' or '.') ? null : trimmed;
    }

    private static int? Number(string? value) =>
        int.TryParse(value, NumberStyles.None, CultureInfo.InvariantCulture, out int n) && n > 0 ? n : null;
}
