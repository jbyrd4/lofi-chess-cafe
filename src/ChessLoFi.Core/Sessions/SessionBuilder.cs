// Turns a request ("2 minutes, cyberpunk, Carlsen") into a SessionPlan: which games, at what
// exact speed, and which tracks, so the chess and the music finish together.
//
// Length leads (the default):
//   1. Put the games in order: never used first, then used longest ago (shuffled within that).
//   2. Fill the length with whole games at the target speed, skipping games that don't fit.
//   3. If time is left over, play the ending of one more game ("finale mode", from move N).
//   4. Set the exact speed so the games end exactly at the length. It stays within the
//      flex (±20%) of the target unless the filter ran out of games, which becomes a warning.
// Speed leads: the chosen games at the chosen speed; the length follows.
// Playlist leads: the chosen games in the chosen length; the speed follows.
// Then music: tracks of the style, least recently played first, avoiding two high-energy tracks
// in a row, until they cover the length. The last track fades out with the last game.

using ChessLoFi.Core.Music;
using ChessLoFi.Core.Settings;

namespace ChessLoFi.Core.Sessions;

public class SessionBuilder
{
    /// <summary>The fewest plies a finale shows; anything shorter isn't worth a title card.</summary>
    public const int MinFinalePlies = 2;

    /// <summary>The title card, final hold and delay never take more than this share of a short session.</summary>
    private const double MaxOverheadShare = 0.6;

    private readonly AppSettings settings;

    public SessionBuilder(AppSettings settings) => this.settings = settings;

    public SessionPlan Build(SessionRequest request, IReadOnlyList<GameCandidate> games, IReadOnlyList<TrackCandidate> tracks)
    {
        var plan = new SessionPlan
        {
            Name = request.Name,
            CreatedAt = DateTime.Now,
            Seed = request.Seed,
            LeadMode = request.LeadMode,
            MusicStyle = request.MusicStyle,
            GameFilter = request.GameFilter,
            TargetSecondsPerMove = Math.Clamp(request.SecondsPerMove, SpeedLimits.MinSecondsPerMove, SpeedLimits.MaxSecondsPerMove),
            Transition = settings.Audio.Transition,
            CrossfadeSeconds = settings.Audio.CrossfadeSeconds,
            GapSeconds = settings.Audio.GapSeconds,
        };

        if (games.Count == 0)
        {
            plan.Warnings.Add("No games match the filter.");
            return plan;
        }

        switch (request.LeadMode)
        {
            case LeadMode.Length:
                FillLength(plan, request, games);
                break;
            case LeadMode.Speed:
                PlayAtSpeed(plan, games, plan.TargetSecondsPerMove);
                break;
            case LeadMode.Playlist:
                FitPlaylist(plan, request, games);
                break;
        }

        plan.LengthSeconds = plan.GamesSeconds;
        AddMusic(plan, request, tracks);
        return plan;
    }

    // ------------------------------------------------------------------ games

    private void FillLength(SessionPlan plan, SessionRequest request, IReadOnlyList<GameCandidate> games)
    {
        double length = Math.Clamp(request.LengthSeconds, SpeedLimits.MinLengthSeconds, SpeedLimits.MaxLengthSeconds);
        double spm = plan.TargetSecondsPerMove;
        Overheads overheads = OverheadsFor(length);
        double flex = settings.Session.SpeedFlexPercent / 100.0;

        List<GameCandidate> order = InPreferredOrder(games, request.Seed);
        var picked = new List<(GameCandidate Game, int FirstPly, int Plies)>();
        double used = 0;

        // Whole games that fit at the target speed. With repeats allowed, go round again.
        int rounds = request.AllowRepeats ? 50 : 1;
        for (int round = 0; round < rounds && length - used > overheads.Total + MinFinalePlies * spm; round++)
        {
            bool addedAny = false;
            foreach (GameCandidate game in order)
            {
                double cost = overheads.Total + game.Plies * spm;
                if (game.Plies > 0 && used + cost <= length)
                {
                    picked.Add((game, 0, game.Plies));
                    used += cost;
                    addedAny = true;
                }
            }
            if (!addedAny)
                break;
        }

        // Time left over that the speed flex can't absorb: play the ending of one more game.
        double left = length - used;
        double playedPlies = picked.Sum(p => p.Plies);
        bool flexCanAbsorb = playedPlies > 0 && left <= playedPlies * spm * flex;
        if (left > 0.01 && !flexCanAbsorb && settings.Session.FinaleMode)
        {
            int finalePlies = (int)Math.Floor((left - overheads.Total) / spm);
            GameCandidate? spare = order.FirstOrDefault(g => picked.All(p => p.Game.Id != g.Id) && g.Plies >= MinFinalePlies)
                                   ?? (request.AllowRepeats || picked.Count == 0 ? order.FirstOrDefault(g => g.Plies >= MinFinalePlies) : null);
            if (spare != null && finalePlies >= MinFinalePlies)
            {
                int plies = Math.Min(finalePlies, spare.Plies);
                picked.Add((spare, spare.Plies - plies, plies));
            }
            else if (spare != null && picked.Count == 0)
            {
                // Too short even for a finale at this speed: show the last moves faster.
                int plies = Math.Min(spare.Plies, MinFinalePlies);
                picked.Add((spare, spare.Plies - plies, plies));
            }
        }

        if (picked.Count == 0)
        {
            plan.Warnings.Add("None of the games fit. Try a longer length or a faster speed.");
            return;
        }

        // The exact speed that ends the games right on the requested length.
        double movesTime = length - picked.Count * overheads.Total;
        int totalPlies = picked.Sum(p => p.Plies);
        double exact = Math.Clamp(movesTime / totalPlies, SpeedLimits.MinSecondsPerMove, SpeedLimits.MaxSecondsPerMove);

        if (Math.Abs(exact / spm - 1) > flex + 1e-9)
        {
            bool ranOut = picked.Count >= games.Count && !request.AllowRepeats;
            double shortBy = length - (picked.Count * overheads.Total + totalPlies * spm * (1 + flex));
            plan.Warnings.Add(ranOut && shortBy > 0
                ? $"The filter ran out of games: about {SpeedLimits.LengthText(shortBy)} short at your speed, so moves are slowed to {SpeedLimits.SpeedText(exact)}. Widen the filter or allow repeats to keep your speed."
                : $"The speed had to change more than {settings.Session.SpeedFlexPercent}% to fit: {SpeedLimits.SpeedText(exact)}.");
        }

        double start = 0;
        foreach (var (game, firstPly, plies) in picked)
        {
            var sessionGame = NewGame(game, firstPly, plies, exact, overheads, start);
            plan.Games.Add(sessionGame);
            start += sessionGame.TotalSeconds;
        }
    }

    private void PlayAtSpeed(SessionPlan plan, IReadOnlyList<GameCandidate> games, double spm)
    {
        Overheads overheads = OverheadsFor(double.MaxValue);
        double start = 0;
        foreach (GameCandidate game in games.Where(g => g.Plies > 0))
        {
            var sessionGame = NewGame(game, 0, game.Plies, spm, overheads, start);
            plan.Games.Add(sessionGame);
            start += sessionGame.TotalSeconds;
        }
    }

    private void FitPlaylist(SessionPlan plan, SessionRequest request, IReadOnlyList<GameCandidate> games)
    {
        double length = Math.Clamp(request.LengthSeconds, SpeedLimits.MinLengthSeconds, SpeedLimits.MaxLengthSeconds);
        var playable = games.Where(g => g.Plies > 0).ToList();
        Overheads overheads = OverheadsFor(length / Math.Max(1, playable.Count));
        int plies = playable.Sum(g => g.Plies);
        double wanted = (length - playable.Count * overheads.Total) / Math.Max(1, plies);
        double spm = Math.Clamp(wanted, SpeedLimits.MinSecondsPerMove, SpeedLimits.MaxSecondsPerMove);
        if (Math.Abs(spm - wanted) > 1e-9)
        {
            plan.Warnings.Add(wanted < SpeedLimits.MinSecondsPerMove
                ? "These games need more than 10 moves a second to fit; they play at 10 moves/s and run longer."
                : "These games would need slower than one move per 30 seconds; they play at that speed and end early.");
        }

        double start = 0;
        foreach (GameCandidate game in playable)
        {
            var sessionGame = NewGame(game, 0, game.Plies, spm, overheads, start);
            plan.Games.Add(sessionGame);
            start += sessionGame.TotalSeconds;
        }
    }

    private static SessionGame NewGame(GameCandidate game, int firstPly, int plies, double spm, Overheads overheads, double start) => new()
    {
        GameId = game.Id,
        Label = game.Label,
        FirstPly = firstPly,
        Plies = plies,
        SecondsPerMove = spm,
        TitleCardSeconds = overheads.TitleCard,
        FinalHoldSeconds = overheads.FinalHold,
        DelaySeconds = overheads.Delay,
        StartSeconds = start,
    };

    private record Overheads(double TitleCard, double FinalHold, double Delay)
    {
        public double Total => TitleCard + FinalHold + Delay;
    }

    /// <summary>Title card, final hold and delay, shrunk for very short sessions.</summary>
    private Overheads OverheadsFor(double length)
    {
        PlaybackSettings p = settings.Playback;
        var full = new Overheads(Math.Max(0, p.TitleCardSeconds), Math.Max(0, p.FinalPositionHoldSeconds), Math.Max(0, p.DelayBetweenGamesSeconds));
        double allowed = length * MaxOverheadShare;
        if (full.Total <= allowed || full.Total == 0)
            return full;
        double scale = allowed / full.Total;
        return new Overheads(full.TitleCard * scale, full.FinalHold * scale, full.Delay * scale);
    }

    /// <summary>Never used first, then used longest ago; ties shuffled by the seed.</summary>
    private static List<GameCandidate> InPreferredOrder(IReadOnlyList<GameCandidate> games, int seed)
    {
        var random = new Random(seed);
        return games
            .Select(g => (Game: g, Shuffle: random.Next()))
            .OrderBy(x => x.Game.LastUsed ?? DateTime.MinValue)
            .ThenBy(x => x.Shuffle)
            .Select(x => x.Game)
            .ToList();
    }

    // ------------------------------------------------------------------ music

    private void AddMusic(SessionPlan plan, SessionRequest request, IReadOnlyList<TrackCandidate> tracks)
    {
        double length = plan.GamesSeconds;
        if (length <= 0)
            return;

        var usable = tracks.Where(t => t.DurationSeconds >= 1).ToList();
        if (usable.Count == 0)
        {
            plan.Warnings.Add(request.MusicStyle == null ? "No music in the library; the session is silent." : $"No \"{request.MusicStyle}\" music in the library; the session is silent.");
            return;
        }

        var random = new Random(request.Seed + 1);
        List<TrackCandidate> order = usable
            .Select(t => (Track: t, Shuffle: random.Next()))
            .OrderBy(x => x.Track.LastPlayed ?? DateTime.MinValue)
            .ThenBy(x => x.Shuffle)
            .Select(x => x.Track)
            .ToList();

        var chosen = new List<TrackCandidate>();
        bool repeated = false;
        while (MusicLength(chosen) < length)
        {
            var round = new List<TrackCandidate>(order);
            // Don't start a new round with the track that just played.
            if (chosen.Count > 0 && round.Count > 1 && round[0].Id == chosen[^1].Id)
                (round[0], round[1]) = (round[1], round[0]);
            if (chosen.Count > 0)
                repeated = true;

            foreach (TrackCandidate track in AvoidEnergyRuns(round, chosen.LastOrDefault()))
            {
                chosen.Add(track);
                if (MusicLength(chosen) >= length)
                    break;
            }
        }
        if (repeated)
            plan.Warnings.Add($"Not enough {(request.MusicStyle is { } style ? $"\"{style}\" " : "")}music for this length, so some tracks play twice. Add more tracks to avoid repeats.");

        double target = settings.Audio.LoudnessTargetLufs;
        plan.Tracks = chosen.Select(t => new SessionTrack
        {
            TrackId = t.Id,
            Title = t.Title,
            Artist = t.Artist,
            DurationSeconds = t.DurationSeconds,
            GainDb = LoudnessMeter.GainToTarget(t.LoudnessLufs, target),
        }).ToList();

        // Fade the last track over 8-15 seconds, less for very short sessions.
        plan.EndFadeSeconds = Math.Min(Math.Clamp(length * 0.02, 8, 15), length / 4);
    }

    private double MusicLength(List<TrackCandidate> chosen) =>
        new MusicTimeline(chosen.Select(t => t.DurationSeconds).ToList(), settings.Audio.Transition,
                          settings.Audio.CrossfadeSeconds, settings.Audio.GapSeconds).TotalSeconds;

    /// <summary>Energy 4-5 counts as high. Moves a high-energy track back if the one before was high too.</summary>
    public static List<TrackCandidate> AvoidEnergyRuns(IReadOnlyList<TrackCandidate> order, TrackCandidate? before = null)
    {
        static bool High(TrackCandidate? t) => t?.Energy >= 4;
        var pending = order.ToList();
        var result = new List<TrackCandidate>();
        TrackCandidate? previous = before;
        while (pending.Count > 0)
        {
            int pick = High(previous) ? pending.FindIndex(t => !High(t)) : 0;
            if (pick < 0)
                pick = 0; // only high-energy tracks left
            previous = pending[pick];
            result.Add(previous);
            pending.RemoveAt(pick);
        }
        return result;
    }
}
