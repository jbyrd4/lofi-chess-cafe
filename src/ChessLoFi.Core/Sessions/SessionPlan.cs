// A built session: exactly which games and tracks play, when, and how fast.
//
// It is saved as JSON in the library's Sessions folder, so the same video can be played and
// recorded again identically. Nothing in it is random any more: the builder's choices are
// written down, not re-made.

using ChessLoFi.Core.Music;
using ChessLoFi.Core.Settings;

namespace ChessLoFi.Core.Sessions;

public class SessionPlan
{
    public string Name { get; set; } = "";
    public DateTime CreatedAt { get; set; }

    /// <summary>The shuffle seed the builder used (kept for reference).</summary>
    public int Seed { get; set; }

    public LeadMode LeadMode { get; set; }
    public string? MusicStyle { get; set; }

    /// <summary>The game filter in words, e.g. "Carlsen" or "Romantic era". Used in titles.</summary>
    public string? GameFilter { get; set; }

    public double LengthSeconds { get; set; }
    public double TargetSecondsPerMove { get; set; }

    public TrackTransition Transition { get; set; }
    public double CrossfadeSeconds { get; set; }
    public double GapSeconds { get; set; }
    public double EndFadeSeconds { get; set; }

    public List<SessionGame> Games { get; set; } = new();
    public List<SessionTrack> Tracks { get; set; } = new();

    /// <summary>Things the builder had to compromise on, in plain words.</summary>
    public List<string> Warnings { get; set; } = new();

    /// <summary>Total length of the games, which is the session's real length.</summary>
    public double GamesSeconds => Games.Count == 0 ? 0 : Games[^1].StartSeconds + Games[^1].TotalSeconds;

    /// <summary>The music's timeline, cut and faded to end with the last game.</summary>
    public MusicTimeline MusicTimeline() =>
        new MusicTimeline(Tracks.Select(t => t.DurationSeconds).ToList(), Transition, CrossfadeSeconds, GapSeconds)
            .EndAt(GamesSeconds, EndFadeSeconds);

    /// <summary>The game playing at a moment, or -1 after the end.</summary>
    public int GameAt(double seconds)
    {
        for (int i = Games.Count - 1; i >= 0; i--)
        {
            if (seconds >= Games[i].StartSeconds)
                return seconds < Games[i].StartSeconds + Games[i].TotalSeconds ? i : -1;
        }
        return Games.Count > 0 ? 0 : -1;
    }
}

public class SessionGame
{
    public int GameId { get; set; }

    /// <summary>"Morphy vs Duke of Brunswick, Paris 1858": the chapter title.</summary>
    public string Label { get; set; } = "";

    /// <summary>Plies already on the board when the game starts (finale mode); 0 normally.</summary>
    public int FirstPly { get; set; }

    /// <summary>Plies actually played on screen.</summary>
    public int Plies { get; set; }

    public double SecondsPerMove { get; set; }
    public double TitleCardSeconds { get; set; }
    public double FinalHoldSeconds { get; set; }
    public double DelaySeconds { get; set; }

    /// <summary>When the game's title card appears, in session seconds.</summary>
    public double StartSeconds { get; set; }

    public double TotalSeconds => TitleCardSeconds + Plies * SecondsPerMove + FinalHoldSeconds + DelaySeconds;

    /// <summary>The settings for this game's GameTimeline.</summary>
    public PlaybackSettings Playback(PlaybackSettings basis) => new()
    {
        TitleCardSeconds = TitleCardSeconds,
        FinalPositionHoldSeconds = FinalHoldSeconds,
        DelayBetweenGamesSeconds = DelaySeconds,
        PieceAnimationMs = basis.PieceAnimationMs,
        AnimationOffAboveMovesPerSecond = basis.AnimationOffAboveMovesPerSecond,
        NowPlayingSeconds = basis.NowPlayingSeconds,
    };
}

public class SessionTrack
{
    public int TrackId { get; set; }
    public string Title { get; set; } = "";
    public string? Artist { get; set; }
    public double DurationSeconds { get; set; }

    /// <summary>Volume change to reach the loudness target, in dB.</summary>
    public double GainDb { get; set; }
}
