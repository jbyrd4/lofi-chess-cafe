// One music track in the library, with its license record copied in, so credits and the
// publish check never depend on the Inbox files still being there.

namespace ChessLoFi.Data.Entities;

public class Track
{
    public int Id { get; set; }
    public string Title { get; set; } = "";
    public string? Artist { get; set; }
    public string? Album { get; set; }

    /// <summary>Path inside the library's Media\Music folder, relative to the library root.</summary>
    public string FilePath { get; set; } = "";

    public double DurationSeconds { get; set; }
    public double? Bpm { get; set; }
    public string? MusicalKey { get; set; }

    /// <summary>Measured integrated loudness (LUFS). The player adjusts each track to the target.</summary>
    public double LoudnessLufs { get; set; }

    /// <summary>1 (calm) to 5 (lively), filled in by hand. Null until then.</summary>
    public int? Energy { get; set; }
    public bool HasVocals { get; set; }

    /// <summary>Primary style: chillhop, jazzy, rainy, cyberpunk, western, medieval, piano, ambient...</summary>
    public string? Style { get; set; }

    /// <summary>Space-separated mood tags: cozy, focus, melancholy, upbeat, night...</summary>
    public string? Moods { get; set; }

    // License record (from license.json at import time)
    public string Source { get; set; } = "";
    public string? SourceUrl { get; set; }
    public string License { get; set; } = "";
    public string? LicenseUrl { get; set; }
    public string? Attribution { get; set; }
    public bool RequiresAttribution { get; set; }

    /// <summary>"human", "ai" or "unknown". Only "human" tracks can be published.</summary>
    public string AiStatus { get; set; } = "unknown";
    public string? AiEvidence { get; set; }

    /// <summary>"low", "medium" or "high". Shorts only use low-risk tracks.</summary>
    public string ContentIdRisk { get; set; } = "medium";

    /// <summary>Saved license page or receipt, relative to the library root.</summary>
    public string? ProofFile { get; set; }

    public bool IsPlaceholder { get; set; }

    public int PlayCount { get; set; }
    public DateTime? LastPlayed { get; set; }
    public DateTime ImportedAt { get; set; }
}

public class MusicPlaylist
{
    public int Id { get; set; }
    public string Name { get; set; } = "";

    /// <summary>For smart playlists: the saved filter as JSON. Null for hand-picked lists.</summary>
    public string? FilterJson { get; set; }

    public List<MusicPlaylistItem> Items { get; set; } = new();
}

public class MusicPlaylistItem
{
    public int Id { get; set; }
    public int PlaylistId { get; set; }
    public MusicPlaylist Playlist { get; set; } = null!;
    public int TrackId { get; set; }
    public Track Track { get; set; } = null!;
    public int Position { get; set; }
}
