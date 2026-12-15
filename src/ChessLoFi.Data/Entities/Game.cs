// One chess game in the library. Moves are stored as SAN text ("e4 e5 Nf3 ..."), the same
// notation the Stage shows, written by our own SAN writer after replaying the game.

namespace ChessLoFi.Data.Entities;

public class Game
{
    public int Id { get; set; }

    public int WhiteId { get; set; }
    public Player White { get; set; } = null!;

    public int BlackId { get; set; }
    public Player Black { get; set; } = null!;

    public int? EventId { get; set; }
    public Event? Event { get; set; }

    public string? Site { get; set; }

    // The date is split in three because old games often have only a year.
    public int? Year { get; set; }
    public int? Month { get; set; }
    public int? Day { get; set; }

    /// <summary>True when historians are unsure of the date (common before 1800).</summary>
    public bool DateIsUncertain { get; set; }

    public string? Round { get; set; }

    /// <summary>"1-0", "0-1", "1/2-1/2" or "*".</summary>
    public string Result { get; set; } = "*";

    public string? Eco { get; set; }
    public string? OpeningName { get; set; }
    public int PlyCount { get; set; }
    public string? TimeControl { get; set; }
    public int? WhiteElo { get; set; }
    public int? BlackElo { get; set; }

    /// <summary>Space-separated SAN moves.</summary>
    public string Moves { get; set; } = "";

    /// <summary>"!" and "?" marks as "plyIndex:mark" pairs ("18:! 31:!!"). Optional display hints.</summary>
    public string? MoveHints { get; set; }

    /// <summary>Start position for games that don't begin from the normal setup.</summary>
    public string? StartFen { get; set; }

    /// <summary>Where the game came from: "Starter pack", "Lichess", "Lumbra's Gigabase"...</summary>
    public string Source { get; set; } = "";
    public string SourceLicense { get; set; } = "";

    /// <summary>Online games are left out of sessions unless asked for.</summary>
    public bool IsOnline { get; set; }

    /// <summary>Short text for the title card. Empty unless filled in.</summary>
    public string? Description { get; set; }

    public string? Notes { get; set; }

    /// <summary>Players + date + first 40 plies, hashed. Two games with the same key are duplicates.</summary>
    public string DuplicateKey { get; set; } = "";

    public DateTime ImportedAt { get; set; }

    public List<GameTag> Tags { get; set; } = new();
}
