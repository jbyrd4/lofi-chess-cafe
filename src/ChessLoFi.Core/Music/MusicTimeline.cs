// When each track in a playlist starts and how loud it is at any moment, for crossfades or gaps.
//
// Crossfade: the next track starts CrossfadeSeconds before the current one ends, and the two
// blend with an equal-power curve (so the overall level doesn't dip in the middle).
// Gap: the next track starts GapSeconds after the current one ends, with no fades.
//
// Like GameTimeline, everything is worked out from a time in seconds, so the live player and
// the video export (phase 8) produce exactly the same mix.

using ChessLoFi.Core.Settings;

namespace ChessLoFi.Core.Music;

public class MusicTimeline
{
    private readonly double[] starts;
    private readonly double[] durations;

    public MusicTimeline(IReadOnlyList<double> trackSeconds, TrackTransition transition, double crossfadeSeconds, double gapSeconds)
    {
        Transition = transition;
        durations = trackSeconds.ToArray();
        starts = new double[durations.Length];

        double time = 0;
        for (int i = 0; i < durations.Length; i++)
        {
            if (i > 0)
            {
                // A crossfade can't be longer than half of either track it joins.
                double overlap = transition == TrackTransition.Crossfade
                    ? Math.Min(crossfadeSeconds, Math.Min(durations[i - 1], durations[i]) / 2)
                    : -Math.Max(0, gapSeconds);
                time -= overlap;
            }
            starts[i] = time;
            time += durations[i];
        }
        TotalSeconds = durations.Length == 0 ? 0 : time;
        CrossfadeSeconds = transition == TrackTransition.Crossfade ? Math.Max(0, crossfadeSeconds) : 0;
    }

    public TrackTransition Transition { get; }
    public double CrossfadeSeconds { get; }
    public double TotalSeconds { get; private set; }

    /// <summary>Seconds of fade-out at the very end (0 = none). Set by EndAt.</summary>
    public double EndFadeSeconds { get; private set; }

    /// <summary>
    /// Cuts the music off at a set moment (the end of a session), fading out over the last
    /// few seconds so it finishes cleanly with the games instead of mid-phrase.
    /// </summary>
    public MusicTimeline EndAt(double seconds, double fadeSeconds)
    {
        TotalSeconds = Math.Max(0, Math.Min(seconds, TotalSeconds));
        EndFadeSeconds = Math.Clamp(fadeSeconds, 0, TotalSeconds);
        return this;
    }
    public int Count => durations.Length;

    public double StartOf(int track) => starts[track];
    public double EndOf(int track) => starts[track] + durations[track];

    /// <summary>The track whose credit should be on screen: the newest one that has started.</summary>
    public int? NowPlaying(double seconds)
    {
        for (int i = durations.Length - 1; i >= 0; i--)
        {
            if (seconds >= starts[i] && seconds < EndOf(i) && seconds < TotalSeconds)
                return i;
        }
        return null;
    }

    /// <summary>
    /// When the track playing at a moment starts handing over to the next one: the start of the
    /// crossfade, or the end of the track before a gap. Null on the last track.
    /// Used by "Skip to next transition" so transitions can be checked without waiting.
    /// </summary>
    public double? NextTransition(double seconds)
    {
        int? current = NowPlaying(seconds);
        if (current is not int track || track >= durations.Length - 1)
            return null;
        return Math.Min(EndOf(track), StartOf(track + 1));
    }

    /// <summary>Volume multiplier (0 to 1) for one track at a moment; 0 when it isn't playing.</summary>
    public double VolumeAt(int track, double seconds)
    {
        double start = starts[track];
        double end = EndOf(track);
        if (seconds < start || seconds >= end || seconds >= TotalSeconds)
            return 0;

        double volume = 1;
        if (EndFadeSeconds > 0 && seconds > TotalSeconds - EndFadeSeconds)
            volume = (TotalSeconds - seconds) / EndFadeSeconds;
        if (Transition != TrackTransition.Crossfade)
            return volume;

        if (track > 0)
        {
            double overlapIn = EndOf(track - 1) - start;
            if (overlapIn > 0 && seconds < start + overlapIn)
                volume *= Math.Sin((seconds - start) / overlapIn * Math.PI / 2);
        }
        if (track < durations.Length - 1)
        {
            double overlapOut = end - starts[track + 1];
            if (overlapOut > 0 && seconds > starts[track + 1])
                volume *= Math.Cos((seconds - starts[track + 1]) / overlapOut * Math.PI / 2);
        }
        return volume;
    }
}
