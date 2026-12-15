// The Music tab and music playback: import from the Inbox, list tracks, play a few back to
// back with the chosen transition, and keep the Stage's now-playing credit in step.

using System.Globalization;
using System.IO;
using System.Windows;
using System.Windows.Threading;
using ChessLoFi.Audio;
using ChessLoFi.Core.Logging;
using ChessLoFi.Core.Music;
using ChessLoFi.Core.Settings;
using ChessLoFi.Data.Entities;
using ChessLoFi.Data.Import;
using Microsoft.EntityFrameworkCore;

namespace ChessLoFi.App.Control;

public partial class MainWindow
{
    private const string AllStyles = "All styles";

    private readonly MusicPlayer player = new();
    private readonly DispatcherTimer musicClock = new() { Interval = TimeSpan.FromMilliseconds(250) };
    private List<Track> playingTracks = new();
    private int? nowPlayingIndex;

    private void LoadMusic()
    {
        List<Track> tracks = db.Tracks.AsNoTracking().OrderBy(t => t.Style).ThenBy(t => t.Artist).ThenBy(t => t.Title).ToList();
        TracksGrid.ItemsSource = tracks.Select(t => new TrackRow(
            t.Id, t.Title, t.Artist ?? "", t.Style ?? "",
            TimeSpan.FromSeconds(t.DurationSeconds).ToString(@"m\:ss"),
            t.LoudnessLufs.ToString("0.0", CultureInfo.InvariantCulture),
            t.License, t.AiStatus + (t.IsPlaceholder ? " (placeholder)" : ""), t.ContentIdRisk,
            CreditFor(t))).ToList();

        int minutes = (int)Math.Round(tracks.Sum(t => t.DurationSeconds) / 60);
        TrackCountText.Text = $"{tracks.Count} tracks, {minutes} minutes";

        loadingChoices = true;
        var styles = tracks.Select(t => t.Style).Where(s => !string.IsNullOrEmpty(s)).Distinct().Order().Cast<string>().ToList();
        StyleBox.ItemsSource = new[] { AllStyles }.Concat(styles).ToList();
        StyleBox.SelectedIndex = 0;
        TransitionBox.ItemsSource = Enum.GetValues<TrackTransition>();
        TransitionBox.SelectedItem = Settings.Audio.Transition;
        TransitionSecondsBox.Text = (Settings.Audio.Transition == TrackTransition.Crossfade
            ? Settings.Audio.CrossfadeSeconds : Settings.Audio.GapSeconds).ToString(CultureInfo.InvariantCulture);

        var backgrounds = new List<BackgroundChoice> { new(null, "None (gradient)") };
        backgrounds.AddRange(db.Images.AsNoTracking().OrderBy(i => i.Title).Select(i => new BackgroundChoice(i.Id, i.Title)));
        BackgroundBox.ItemsSource = backgrounds;
        BackgroundBox.SelectedIndex = 0;
        loadingChoices = false;

        musicClock.Tick -= OnMusicClock;
        musicClock.Tick += OnMusicClock;
    }

    private static string CreditFor(Track track) =>
        CreditText.MusicOrAttribution(track.Title, track.Artist, track.License, track.Attribution);

    private void ImportInbox_Click(object sender, RoutedEventArgs e)
    {
        Cursor = System.Windows.Input.Cursors.Wait;
        ImportReport music, images;
        try
        {
            var importer = new MediaImporter(db, library.Folder, new NAudioAnalyzer());
            music = importer.ImportMusic();
            images = importer.ImportImages();
        }
        finally
        {
            Cursor = null;
        }

        foreach (ImportReport report in new[] { music, images })
        {
            report.AppendToLog(library.Folder.LogsFolder, DateTime.Now);
            Log.Info($"Import: {report.Summary}");
        }
        LoadMusic();

        string message = $"{music.Summary}\n{images.Summary}";
        var refused = music.Failed.Concat(images.Failed).ToList();
        if (refused.Count > 0)
        {
            message += "\n\n" + string.Join("\n", refused.Take(8).Select(f => $"• {Path.GetFileName(f.Game)}: {f.Reason}"));
            if (refused.Count > 8)
                message += $"\n…and {refused.Count - 8} more in the import log.";
        }
        MessageBox.Show(this, message, "Import finished", MessageBoxButton.OK,
            refused.Count > 0 ? MessageBoxImage.Warning : MessageBoxImage.Information);
    }

    // ---------------------------------------------------------------- playback

    private void PlayMusic_Click(object sender, RoutedEventArgs e)
    {
        var transition = (TrackTransition)TransitionBox.SelectedItem;
        if (!double.TryParse(TransitionSecondsBox.Text, NumberStyles.Float, CultureInfo.InvariantCulture, out double seconds) || seconds < 0)
        {
            MessageBox.Show(this, "Seconds must be a number, such as 3.", Title);
            return;
        }
        int count = int.TryParse(TrackCountBox.Text, out int n) && n > 0 ? n : 10;

        // Remember the transition for next time (the session builder will use it too).
        Settings.Audio.Transition = transition;
        if (transition == TrackTransition.Crossfade)
            Settings.Audio.CrossfadeSeconds = Math.Clamp(seconds, 0, 6);
        else
            Settings.Audio.GapSeconds = Math.Clamp(seconds, 0, 3);
        JsonSettingsFile.Save(library.Folder.SettingsFile, Settings);

        // Selected tracks in list order, or else a shuffle of the chosen style.
        var selectedIds = TracksGrid.SelectedItems.Cast<TrackRow>().Select(r => r.Id).ToList();
        IQueryable<Track> query = db.Tracks.AsNoTracking();
        List<Track> tracks;
        if (selectedIds.Count > 1)
        {
            tracks = query.Where(t => selectedIds.Contains(t.Id)).ToList();
        }
        else
        {
            string style = (string)StyleBox.SelectedItem;
            if (style != AllStyles)
                query = query.Where(t => t.Style == style);
            tracks = query.ToList().OrderBy(_ => Random.Shared.Next()).Take(count).ToList();
        }

        if (tracks.Count == 0)
        {
            MessageBox.Show(this, "No tracks yet. Put music and a license.json in Inbox\\Music, then click Import from Inbox.", Title);
            return;
        }

        var timeline = new MusicTimeline(tracks.Select(t => t.DurationSeconds).ToList(), transition,
                                         Settings.Audio.CrossfadeSeconds, Settings.Audio.GapSeconds);
        StartMusic(tracks, tracks.Select(t => LoudnessMeter.GainToTarget(t.LoudnessLufs, Settings.Audio.LoudnessTargetLufs)).ToList(), timeline);
        Log.Info($"Music: playing {tracks.Count} tracks, {transition} {seconds:0.#} s, target {Settings.Audio.LoudnessTargetLufs} LUFS, " +
                 $"{TimeSpan.FromSeconds(timeline.TotalSeconds):h\\:mm\\:ss} total");
    }

    /// <summary>Plays tracks (with their gains in dB) on a timeline; also used by sessions.</summary>
    private void StartMusic(List<Track> tracks, IReadOnlyList<double> gainsDb, MusicTimeline timeline)
    {
        var playerTracks = tracks.Select((t, i) => new PlayerTrack(Path.Combine(library.Folder.Root, t.FilePath), gainsDb[i])).ToList();
        playingTracks = tracks;
        nowPlayingIndex = null;
        player.Play(playerTracks, timeline);
        musicClock.Start();
    }

    private void StopMusic_Click(object sender, RoutedEventArgs e) => StopMusic();

    // For testing: hear the end of one track, the transition and the start of the next.
    private void SkipTransition_Click(object sender, RoutedEventArgs e)
    {
        if (!player.SkipToNextTransition())
            NowPlayingText.Text = player.Timeline == null ? "Nothing is playing" : "This is the last track";
    }

    private void StopMusic()
    {
        musicClock.Stop();
        player.Stop();
        playingTracks = new();
        nowPlayingIndex = null;
        NowPlayingText.Text = "";
        stage?.ShowNowPlaying(null, null, null, 0, false);
    }

    // Four times a second: has a new track started? If so, update the credit everywhere.
    private void OnMusicClock(object? sender, EventArgs e)
    {
        if (player.Timeline == null)
            return;

        double position = player.PositionSeconds;
        if (position >= player.Timeline.TotalSeconds)
        {
            StopMusic();
            return;
        }

        int? index = player.Timeline.NowPlaying(position);
        if (index == nowPlayingIndex)
            return;

        nowPlayingIndex = index;
        ShowCurrentTrackOnStage(Settings.Playback.NowPlayingSeconds);
    }

    private void ShowCurrentTrackOnStage(double cardSeconds)
    {
        if (nowPlayingIndex is not int index || index >= playingTracks.Count)
        {
            NowPlayingText.Text = "";
            stage?.ShowNowPlaying(null, null, null, 0, false);
            return;
        }

        Track track = playingTracks[index];
        string credit = CreditFor(track);
        NowPlayingText.Text = $"Now playing {index + 1}/{playingTracks.Count}: {credit}";
        string title = string.IsNullOrEmpty(track.Artist) ? track.Title : $"{track.Title} — {track.Artist}";
        string license = string.IsNullOrWhiteSpace(track.Attribution) ? track.License : credit;
        stage?.ShowNowPlaying(title, credit, license, cardSeconds, track.IsPlaceholder);
    }

    // ---------------------------------------------------------------- background

    private void Background_Changed(object sender, RoutedEventArgs e)
    {
        if (!loadingChoices)
            ApplyBackground();
    }

    private void ApplyBackground()
    {
        if (stage == null)
            return;

        if (BackgroundBox.SelectedItem is not BackgroundChoice { Id: int id })
        {
            stage.SetBackground(null, null, false);
            return;
        }

        ImageAsset image = db.Images.AsNoTracking().Single(i => i.Id == id);
        string credit = string.IsNullOrWhiteSpace(image.Attribution)
            ? CreditText.Art(image.Title, image.Artist, image.License)
            : image.Attribution.Replace("{title}", image.Title);
        stage.SetBackground(Path.Combine(library.Folder.Root, image.FilePath), credit, image.IsPlaceholder);
    }
}
