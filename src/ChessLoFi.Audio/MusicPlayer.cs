// Plays a playlist on the default sound device. OBS picks it up with an Application Audio
// Capture source pointed at the app (or Desktop Audio).

using ChessLoFi.Core.Logging;
using ChessLoFi.Core.Music;
using NAudio.Wave;

namespace ChessLoFi.Audio;

public sealed class MusicPlayer : IDisposable
{
    private WaveOut? output;
    private PlaylistSampleProvider? playlist;

    public MusicTimeline? Timeline { get; private set; }

    /// <summary>Seconds into the playlist, as heard (corrected for the sound card's buffer).</summary>
    public double PositionSeconds
    {
        get
        {
            if (playlist == null || output == null)
                return 0;
            double buffered = output.CurrentLatency.TotalSeconds;
            return Math.Max(0, playlist.PositionSeconds - buffered);
        }
    }

    public bool IsPlaying => output?.PlaybackState == PlaybackState.Playing;

    /// <summary>Raised on the UI thread's synchronization context when the playlist ends or is stopped.</summary>
    public event EventHandler? Finished;

    public void Play(IReadOnlyList<PlayerTrack> tracks, MusicTimeline timeline)
    {
        Stop();
        Timeline = timeline;
        playlist = new PlaylistSampleProvider(tracks, timeline);
        playlist.TrackFailed += (index, ex) => Log.Warn($"Track skipped, can't be played: {tracks[index].FilePath} ({ex.Message})");

        output = new WaveOut { BufferMilliseconds = 100, NumberOfBuffers = 2 };
        output.Init(playlist);
        output.PlaybackStopped += (_, _) => Finished?.Invoke(this, EventArgs.Empty);
        output.Play();
    }

    /// <summary>
    /// Jumps to a few seconds before the next crossfade or gap, to check transitions and volume
    /// matching quickly. Returns false on the last track.
    /// </summary>
    public bool SkipToNextTransition(double leadInSeconds = 8)
    {
        if (playlist == null || Timeline == null)
            return false;
        double? next = Timeline.NextTransition(PositionSeconds);
        if (next == null)
            return false;
        playlist.SeekTo(Math.Max(PositionSeconds, next.Value - leadInSeconds));
        return true;
    }

    public void Stop()
    {
        output?.Stop();
        output?.Dispose();
        output = null;
        playlist?.Dispose();
        playlist = null;
    }

    public void Dispose() => Stop();
}
