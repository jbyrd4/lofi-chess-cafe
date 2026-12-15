namespace ChessLoFi.Data.Entities;

public class Player
{
    public int Id { get; set; }

    /// <summary>The one spelling shown on screen, "Surname, First name" as PGN files use.</summary>
    public string Name { get; set; } = "";

    public string? Country { get; set; }
    public int? BirthYear { get; set; }
    public int? DeathYear { get; set; }

    /// <summary>"GM", "IM", "WGM"... when known.</summary>
    public string? Title { get; set; }

    public List<PlayerAlias> Aliases { get; set; } = new();
}

/// <summary>Another spelling or handle for a player: "Carlsen, M", "Magnus Carlsen", "DrNykterstein".</summary>
public class PlayerAlias
{
    public int Id { get; set; }
    public int PlayerId { get; set; }
    public Player Player { get; set; } = null!;
    public string Alias { get; set; } = "";
}
