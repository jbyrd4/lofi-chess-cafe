namespace ChessLoFi.Data.Entities;

/// <summary>
/// Each time a game is used in a video or stream. The session builder (phase 4) reads this to
/// avoid repeats: never twice in one video, not within 24 hours on a stream, never-used first.
/// </summary>
public class GameUsage
{
    public int Id { get; set; }
    public int GameId { get; set; }
    public Game Game { get; set; } = null!;
    public DateTime PlayedAt { get; set; }

    /// <summary>"RecordWithObs", "ExportVideo" or "LiveStream".</summary>
    public string OutputMode { get; set; } = "";

    /// <summary>Name of the saved session file, so a usage can be traced back.</summary>
    public string? SessionName { get; set; }
}
