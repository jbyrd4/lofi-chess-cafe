// Era buckets from the design doc, worked out from a game's year.

namespace ChessLoFi.Core.Sessions;

public record Era(string Name, int FromYear, int ToYear)
{
    public static readonly IReadOnlyList<Era> All =
    [
        new("Origins", 1400, 1799),
        new("Romantic", 1800, 1879),
        new("Classical", 1880, 1945),
        new("Soviet era", 1946, 1990),
        new("Computer era", 1991, 2010),
        new("Modern", 2011, 9999),
    ];

    public static Era? Of(int? year) => year is int y ? All.FirstOrDefault(e => y >= e.FromYear && y <= e.ToYear) : null;

    public static Era? Find(string? name) =>
        All.FirstOrDefault(e => string.Equals(e.Name, name?.Trim(), StringComparison.OrdinalIgnoreCase));
}
