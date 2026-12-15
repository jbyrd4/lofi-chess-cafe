// What the person asked for on the Session tab.

using ChessLoFi.Core.Settings;

namespace ChessLoFi.Core.Sessions;

public class SessionRequest
{
    public LeadMode LeadMode { get; set; } = LeadMode.Length;

    /// <summary>Wanted length (Length and Playlist lead). Ignored when speed leads.</summary>
    public double LengthSeconds { get; set; } = 3600;

    /// <summary>Wanted seconds per move (Length and Speed lead).</summary>
    public double SecondsPerMove { get; set; } = 2;

    public string? MusicStyle { get; set; }
    public string? GameFilter { get; set; }

    /// <summary>Shuffle seed; the same seed and library give the same session.</summary>
    public int Seed { get; set; }

    /// <summary>Allow playing a game twice when the filter runs out of games.</summary>
    public bool AllowRepeats { get; set; }

    public string Name { get; set; } = "";
}
