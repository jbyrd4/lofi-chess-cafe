namespace ChessLoFi.Data.Entities;

/// <summary>A saved list of games: either picked by hand, or a saved filter ("smart playlist").</summary>
public class GamePlaylist
{
    public int Id { get; set; }
    public string Name { get; set; } = "";

    /// <summary>For smart playlists: the saved filter as JSON. Null for hand-picked lists.</summary>
    public string? FilterJson { get; set; }

    public List<GamePlaylistItem> Items { get; set; } = new();
}

public class GamePlaylistItem
{
    public int Id { get; set; }
    public int PlaylistId { get; set; }
    public GamePlaylist Playlist { get; set; } = null!;
    public int GameId { get; set; }
    public Game Game { get; set; } = null!;
    public int Position { get; set; }
}
