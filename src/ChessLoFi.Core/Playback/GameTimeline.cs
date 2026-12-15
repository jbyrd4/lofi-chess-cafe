// When each thing happens while one game plays: title card, each move, the final position
// with the result, then a short pause before the next game.
//
// Everything is worked out from a time in seconds, not from timer ticks, so the Stage can
// draw any moment exactly. That keeps playback smooth at any frame rate, and lets the video
// export (phase 8) render frame N without playing the game in real time.
//
//   0 ............ title card ............ (TitleCardSeconds)
//   then move 1, move 2, ... one every SecondsPerMove (each move slides for AnimationSeconds)
//   then the final position and result     (FinalPositionHoldSeconds)
//   then the pause before the next game     (DelayBetweenGamesSeconds)

using ChessLoFi.Core.Settings;

namespace ChessLoFi.Core.Playback;

public enum PlaybackPhase
{
    TitleCard,
    Playing,
    Result,
    BetweenGames,
    Finished,
}

/// <param name="PliesPlayed">Moves started so far (0 = start position).</param>
/// <param name="AnimationProgress">
/// For the latest move: 0 when it starts sliding, 1 when it has landed. Always 1 when animation is off.
/// </param>
public readonly record struct PlaybackState(PlaybackPhase Phase, int PliesPlayed, double AnimationProgress)
{
    public bool ShowResult => Phase is PlaybackPhase.Result or PlaybackPhase.BetweenGames or PlaybackPhase.Finished;
    public bool IsAnimating => AnimationProgress < 1;
}

public class GameTimeline
{
    public GameTimeline(int plyCount, double secondsPerMove, PlaybackSettings settings)
    {
        if (plyCount < 0)
            throw new ArgumentOutOfRangeException(nameof(plyCount));
        if (secondsPerMove <= 0)
            throw new ArgumentOutOfRangeException(nameof(secondsPerMove));

        PlyCount = plyCount;
        SecondsPerMove = secondsPerMove;
        TitleCardSeconds = Math.Max(0, settings.TitleCardSeconds);
        FinalHoldSeconds = Math.Max(0, settings.FinalPositionHoldSeconds);
        DelaySeconds = Math.Max(0, settings.DelayBetweenGamesSeconds);
        AnimationSeconds = AnimationLength(secondsPerMove, settings);
    }

    public int PlyCount { get; }
    public double SecondsPerMove { get; }
    public double TitleCardSeconds { get; }
    public double FinalHoldSeconds { get; }
    public double DelaySeconds { get; }

    /// <summary>How long each piece slides. 0 means pieces jump.</summary>
    public double AnimationSeconds { get; }

    public double MovesPerSecond => 1 / SecondsPerMove;

    public double MovesEndAt => TitleCardSeconds + PlyCount * SecondsPerMove;
    public double ResultEndsAt => MovesEndAt + FinalHoldSeconds;
    public double TotalSeconds => ResultEndsAt + DelaySeconds;

    /// <summary>When move number "ply" (1 = White's first move) starts.</summary>
    public double MoveStartsAt(int ply) => TitleCardSeconds + (ply - 1) * SecondsPerMove;

    public PlaybackState StateAt(double seconds)
    {
        if (seconds < TitleCardSeconds)
            return new PlaybackState(PlaybackPhase.TitleCard, 0, 1);

        if (seconds < MovesEndAt)
        {
            // Small epsilon so a time that lands exactly on a move boundary counts as that move.
            int plies = Math.Min(PlyCount, (int)Math.Floor((seconds - TitleCardSeconds) / SecondsPerMove + 1e-9) + 1);
            double sinceMove = seconds - MoveStartsAt(plies);
            double progress = AnimationSeconds <= 0 ? 1 : Math.Clamp(sinceMove / AnimationSeconds, 0, 1);
            return new PlaybackState(PlaybackPhase.Playing, plies, progress);
        }

        if (seconds < ResultEndsAt)
            return new PlaybackState(PlaybackPhase.Result, PlyCount, 1);
        if (seconds < TotalSeconds)
            return new PlaybackState(PlaybackPhase.BetweenGames, PlyCount, 1);
        return new PlaybackState(PlaybackPhase.Finished, PlyCount, 1);
    }

    /// <summary>
    /// The slide time: the setting, but never more than 60% of the time between moves, and
    /// none at all above the "animation off" speed (4 moves a second by default).
    /// </summary>
    public static double AnimationLength(double secondsPerMove, PlaybackSettings settings)
    {
        if (1 / secondsPerMove > settings.AnimationOffAboveMovesPerSecond)
            return 0;
        double wanted = Math.Max(0, settings.PieceAnimationMs) / 1000.0;
        return Math.Min(wanted, secondsPerMove * 0.6);
    }

    /// <summary>The soft click plays only at calm speeds, so it never turns into a buzz.</summary>
    public static bool ClickAllowed(double secondsPerMove, PlaybackSettings settings) =>
        1 / secondsPerMove <= settings.AnimationOffAboveMovesPerSecond;
}
