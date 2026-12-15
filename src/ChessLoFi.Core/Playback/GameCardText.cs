// The words on the game card and title card: players, ratings, event, place, date, result.

using System.Globalization;
using ChessLoFi.Core.Chess;

namespace ChessLoFi.Core.Playback;

public record GameCardText(string White, string Black, string EventLine, string? Description, string ResultLine)
{
    public static GameCardText Build(GameInfo info)
    {
        string white = DisplayName(info.White) + Rating(info.WhiteElo);
        string black = DisplayName(info.Black) + Rating(info.BlackElo);

        var parts = new List<string>();
        if (info.Event != null) parts.Add(info.Event);
        if (info.Site != null && info.Site != info.Event) parts.Add(info.Site);
        if (info.Date is PartialDate date) parts.Add(DisplayDate(date));

        return new GameCardText(white, black, string.Join("  ·  ", parts), info.Description, ResultText(info.Result));
    }

    /// <summary>"Anderssen, Adolf" becomes "Adolf Anderssen". Names without a comma are kept.</summary>
    public static string DisplayName(string pgnName)
    {
        int comma = pgnName.IndexOf(',');
        if (comma < 0)
            return pgnName.Trim();
        string surname = pgnName[..comma].Trim();
        string given = pgnName[(comma + 1)..].Trim();
        return given.Length == 0 ? surname : $"{given} {surname}";
    }

    /// <summary>"21 June 1851", "June 1851" or "1851".</summary>
    public static string DisplayDate(PartialDate date)
    {
        if (date.Month is not int month)
            return date.Year.ToString(CultureInfo.InvariantCulture);
        string monthName = CultureInfo.InvariantCulture.DateTimeFormat.GetMonthName(month);
        return date.Day is int day ? $"{day} {monthName} {date.Year}" : $"{monthName} {date.Year}";
    }

    public static string ResultText(string result) => result switch
    {
        "1-0" => "1–0  ·  White wins",
        "0-1" => "0–1  ·  Black wins",
        "1/2-1/2" => "½–½  ·  Draw",
        _ => "Unfinished",
    };

    private static string Rating(int? elo) => elo is int e ? $" ({e})" : "";
}
