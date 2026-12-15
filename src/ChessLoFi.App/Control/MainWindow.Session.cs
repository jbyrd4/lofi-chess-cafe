// The Session builder tab: pick a length, a speed, a music style and optional game filters,
// press Start, and the games and music play together on the Stage, ending at the same moment.
//
// Start builds the session (if the choices changed), runs the publish check, saves the session
// file and the export folder (youtube.txt, credits, chapters), records what was used, and plays.
// Speed and Playlist lead use the games selected on the Library tab.

using System.Globalization;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using ChessLoFi.App.Stage;
using ChessLoFi.Core.Logging;
using ChessLoFi.Core.Metadata;
using ChessLoFi.Core.Music;
using ChessLoFi.Core.Sessions;
using ChessLoFi.Core.Settings;
using ChessLoFi.Data.Entities;
using ChessLoFi.Data.Sessions;
using Microsoft.EntityFrameworkCore;
using Microsoft.Win32;

namespace ChessLoFi.App.Control;

public partial class MainWindow
{
    private const string Any = "Any";

    private SessionPlan? sessionPlan;
    private bool sessionPlanIsCurrent; // false once a choice changes
    private bool sessionIsPreview;
    private bool sessionPlaying;
    private int sessionSeed = Environment.TickCount;
    private double averagePlies = 80;

    private record LeadChoice(LeadMode Mode, string Label, string Hint)
    {
        public override string ToString() => Label;
    }

    private static readonly LeadChoice[] LeadChoices =
    [
        new(LeadMode.Length, "Length leads (pick games to fit)", "The app picks games from the filters and sets the exact speed."),
        new(LeadMode.Speed, "Speed leads (selected games)", "Plays the games selected on the Library tab at this speed; the length follows."),
        new(LeadMode.Playlist, "Playlist leads (selected games)", "Fits the games selected on the Library tab into this length; the speed follows."),
    ];

    private record SessionGameRow(string Starts, string Label, string Moves, string Speed);
    private record SessionTrackRow(string Starts, string Title, string Length);

    private void LoadSessionChoices()
    {
        loadingChoices = true;
        var sessionLibrary = new SessionLibrary(db);

        LeadBox.ItemsSource = LeadChoices;
        LeadBox.SelectedItem = LeadChoices.First(c => c.Mode == Settings.Session.LeadMode);

        LengthSlider.Value = SpeedLimits.SliderFromLength(Settings.Session.LengthSeconds);
        LengthBox.Text = SpeedLimits.LengthText(Settings.Session.LengthSeconds);
        SpeedSlider.Value = SpeedLimits.SliderFromSpeed(Settings.Session.SecondsPerMove);
        SpeedText.Text = SpeedLimits.SpeedText(Settings.Session.SecondsPerMove);

        SessionStyleBox.ItemsSource = new[] { Any }.Concat(sessionLibrary.MusicStyles()).ToList();
        SessionStyleBox.SelectedIndex = 0;
        DelayBox.Text = Settings.Playback.DelayBetweenGamesSeconds.ToString(CultureInfo.InvariantCulture);
        EraBox.ItemsSource = new[] { Any }.Concat(Era.All.Select(e => e.Name)).ToList();
        EraBox.SelectedIndex = 0;
        TagBox.ItemsSource = new[] { Any }.Concat(sessionLibrary.TagNames()).ToList();
        TagBox.SelectedIndex = 0;

        var games = db.Games.AsNoTracking().Select(g => g.PlyCount).ToList();
        averagePlies = games.Count > 0 ? games.Average() : 80;
        loadingChoices = false;
        UpdateSessionHints();
    }

    // ---------------------------------------------------------------- choices

    private LeadMode SelectedLead => (LeadBox.SelectedItem as LeadChoice)?.Mode ?? LeadMode.Length;

    private double SelectedLength => SpeedLimits.LengthFromSlider(LengthSlider.Value);

    private double SelectedSpeed => SpeedLimits.SpeedFromSlider(SpeedSlider.Value);

    private static string? Choice(ComboBox box) => box.SelectedItem is string s && s != Any ? s : null;

    private static string? Text(TextBox box) => string.IsNullOrWhiteSpace(box.Text) ? null : box.Text.Trim();

    private GameFilter SelectedFilter() =>
        new(Text(PlayerFilterBox), Choice(EraBox), Text(EventFilterBox), Choice(TagBox), Settings.Session.IncludeOnlineGames);

    private void SessionChoice_Changed(object sender, RoutedEventArgs e)
    {
        if (!loadingChoices)
        {
            sessionPlanIsCurrent = false;
            UpdateSessionHints();
        }
    }

    private void LengthSlider_Changed(object sender, RoutedPropertyChangedEventArgs<double> e)
    {
        if (loadingChoices || LengthBox == null) // also fires while the window is being created
            return;
        LengthBox.Text = SpeedLimits.LengthText(SelectedLength);
        SessionChoice_Changed(sender, e);
    }

    private void SpeedSlider_Changed(object sender, RoutedPropertyChangedEventArgs<double> e)
    {
        if (loadingChoices || SpeedText == null)
            return;
        SpeedText.Text = SpeedLimits.SpeedText(SelectedSpeed);
        SessionChoice_Changed(sender, e);
    }

    private void LengthBox_KeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key == Key.Enter)
            LengthBox_Changed(sender, e);
    }

    private void LengthBox_Changed(object sender, RoutedEventArgs e)
    {
        if (SpeedLimits.ParseLength(LengthBox.Text) is double seconds)
        {
            seconds = Math.Clamp(seconds, SpeedLimits.MinLengthSeconds, SpeedLimits.MaxLengthSeconds);
            loadingChoices = true;
            LengthSlider.Value = SpeedLimits.SliderFromLength(seconds);
            loadingChoices = false;
            // Keep the exact typed value; the slider only approximates it.
            LengthBox.Text = SpeedLimits.LengthText(seconds);
            LengthBox.Tag = seconds;
        }
        else
        {
            LengthBox.Text = SpeedLimits.LengthText(SelectedLength);
        }
        SessionChoice_Changed(sender, e);
    }

    /// <summary>The length to build: the typed value if it matches the slider, else the slider.</summary>
    private double RequestedLength()
    {
        if (LengthBox.Tag is double typed && SpeedLimits.LengthText(typed) == LengthBox.Text)
            return typed;
        return Math.Round(SelectedLength);
    }

    // The design doc asks for a live estimate so impossible combinations are obvious early.
    private void UpdateSessionHints()
    {
        LeadChoice lead = LeadChoices.First(c => c.Mode == SelectedLead);
        LeadHint.Text = lead.Hint;
        LengthSlider.IsEnabled = LengthBox.IsEnabled = SelectedLead != LeadMode.Speed;
        SpeedSlider.IsEnabled = SelectedLead != LeadMode.Playlist;

        double overheads = Settings.Playback.TitleCardSeconds + Settings.Playback.FinalPositionHoldSeconds + Settings.Playback.DelayBetweenGamesSeconds;
        double perGame = overheads + averagePlies * SelectedSpeed;
        double games = RequestedLength() / perGame;
        string transition = Settings.Audio.Transition == TrackTransition.Crossfade
            ? $"{Settings.Audio.CrossfadeSeconds:0.#} s crossfade" : $"{Settings.Audio.GapSeconds:0.#} s gap";
        TransitionNote.Text = $"Tracks: {transition} (change it on the Music tab)";
        SessionStatus.Text = SelectedLead == LeadMode.Length
            ? games < 1 ? "Shorter than one game at this speed: the ending of a game will play (finale mode)."
                        : $"About {games:0.#} games fit at this speed."
            : "";
    }

    // ---------------------------------------------------------------- building

    private void Rebuild_Click(object sender, RoutedEventArgs e)
    {
        sessionSeed = Environment.TickCount;
        BuildSession();
    }

    private SessionPlan? BuildSession()
    {
        if (double.TryParse(DelayBox.Text, NumberStyles.Float, CultureInfo.InvariantCulture, out double delay) && delay >= 0)
            Settings.Playback.DelayBetweenGamesSeconds = Math.Min(delay, 30);
        Settings.Session.LeadMode = SelectedLead;
        Settings.Session.LengthSeconds = (int)RequestedLength();
        Settings.Session.SecondsPerMove = Math.Round(SelectedSpeed, 3);
        JsonSettingsFile.Save(library.Folder.SettingsFile, Settings);

        var sessionLibrary = new SessionLibrary(db);
        GameFilter filter = SelectedFilter();
        string? style = Choice(SessionStyleBox);

        List<GameCandidate> games;
        if (SelectedLead == LeadMode.Length)
        {
            games = sessionLibrary.Games(filter);
        }
        else
        {
            var ids = GamesGrid.SelectedItems.Cast<GameRow>().Select(r => r.Id).ToList();
            if (ids.Count == 0)
            {
                MessageBox.Show(this, "Select the games to play on the Library tab first (Ctrl+click picks several).", Title);
                return null;
            }
            games = sessionLibrary.GamesById(ids);
        }

        var request = new SessionRequest
        {
            LeadMode = SelectedLead,
            LengthSeconds = RequestedLength(),
            SecondsPerMove = SelectedSpeed,
            MusicStyle = style,
            GameFilter = SelectedLead == LeadMode.Length ? filter.Summary() : null,
            Seed = sessionSeed,
            AllowRepeats = AllowRepeatsBox.IsChecked == true,
        };
        SessionPlan plan = new SessionBuilder(Settings).Build(request, games, sessionLibrary.Tracks(style));
        plan.Name = YouTubeText.Build(plan, sessionLibrary.Facts(plan), [], library.Branding.ChannelName).Title;
        ShowSession(plan);
        Log.Info($"Session built: {plan.Name}, {plan.Games.Count} games, {plan.Tracks.Count} tracks, {plan.GamesSeconds:0.#} s");
        return plan;
    }

    private void ShowSession(SessionPlan plan)
    {
        sessionPlan = plan;
        sessionPlanIsCurrent = true;

        SessionGamesGrid.ItemsSource = plan.Games.Select(g => new SessionGameRow(
            SpeedLimits.LengthText(g.StartSeconds),
            g.Label,
            g.FirstPly > 0 ? $"{(g.Plies + 1) / 2} (from {g.FirstPly / 2 + 1})" : $"{(g.Plies + 1) / 2}",
            g.SecondsPerMove >= 1 ? $"{g.SecondsPerMove:0.##} s/move" : $"{1 / g.SecondsPerMove:0.#} moves/s")).ToList();

        MusicTimeline music = plan.MusicTimeline();
        SessionTracksGrid.ItemsSource = plan.Tracks.Select((t, i) => new SessionTrackRow(
            SpeedLimits.LengthText(music.StartOf(i)), t.Title, SpeedLimits.LengthText(t.DurationSeconds))).ToList();

        var notes = new List<string>(plan.Warnings);
        notes.AddRange(PublishProblems(plan));
        SessionWarnings.Text = string.Join("\n", notes);
        SessionStatus.Text = plan.Games.Count == 0 ? "Nothing to play." :
            $"{plan.Name}  ·  {plan.Games.Count} games, {plan.Tracks.Count} tracks, {SpeedLimits.LengthText(plan.GamesSeconds)}";
    }

    // ---------------------------------------------------------------- publish check

    private List<string> PublishProblems(SessionPlan plan)
    {
        var ids = plan.Tracks.Select(t => t.TrackId).Distinct().ToList();
        var assets = db.Tracks.AsNoTracking().Where(t => ids.Contains(t.Id)).ToList()
            .Select(t => new AssetUse("Music", t.Title, t.IsPlaceholder, t.AiStatus)).ToList();

        if (BackgroundBox.SelectedItem is BackgroundChoice { Id: int imageId } && db.Images.Find(imageId) is ImageAsset image)
            assets.Add(new AssetUse("Background", image.Title, image.IsPlaceholder, image.AiStatus));
        if (CurrentLook() is StageLook look)
            assets.Add(new AssetUse("Piece set", look.PieceSet.Name, look.PieceSet.IsPlaceholder, look.PieceSet.License.AiStatus));

        return PublishCheck.Problems(assets).Select(p => "Can't publish: " + p).ToList();
    }

    // ---------------------------------------------------------------- start and stop

    private void StartSession_Click(object sender, RoutedEventArgs e)
    {
        SessionPlan? plan = sessionPlanIsCurrent ? sessionPlan : BuildSession();
        if (plan == null || plan.Games.Count == 0)
        {
            if (plan != null)
                MessageBox.Show(this, string.Join("\n", plan.Warnings.DefaultIfEmpty("No games to play.")), Title);
            return;
        }

        StageLook? look = CurrentLook();
        if (look == null)
        {
            MessageBox.Show(this, "No usable piece set or board was found. See the log for details.", Title);
            return;
        }

        // The publish check: Record, Export and Live stream are blocked while a placeholder or an
        // unverified asset is in the session. A preview still plays, but nothing is saved or counted.
        List<string> problems = PublishProblems(plan);
        sessionIsPreview = problems.Count > 0;
        if (sessionIsPreview)
        {
            var answer = MessageBox.Show(this,
                "This session can't be published yet:\n\n" + string.Join("\n", problems) +
                "\n\nPlay it as a preview? Nothing is exported and it isn't counted as used.",
                "Publish check", MessageBoxButton.YesNo, MessageBoxImage.Warning);
            if (answer != MessageBoxResult.Yes)
                return;
        }

        List<StageGame> stageGames;
        try
        {
            stageGames = LoadStageGames(plan);
        }
        catch (Exception ex)
        {
            Log.Error("A session game can't be played", ex);
            MessageBox.Show(this, $"A game in this session can't be played: {ex.Message}", Title);
            return;
        }

        List<Track> tracks = SessionTracks(plan);
        if (!sessionIsPreview)
            SaveForPublishing(plan);

        StopMusic();
        StageWindow stageWindow = OpenStage();
        stageWindow.PlaySession(plan, stageGames, Settings.Playback, (Notation)NotationBox.SelectedItem,
                                look, ClickBox.IsChecked == true, Settings.Audio.MoveClickVolume);
        if (tracks.Count > 0)
            StartMusic(tracks, plan.Tracks.Select(t => t.GainDb).ToList(), plan.MusicTimeline());

        sessionPlaying = true;
        SessionStatus.Text = (sessionIsPreview ? "Preview playing: " : "Playing: ") + plan.Name;
        Log.Info($"Session started{(sessionIsPreview ? " (preview)" : "")}: {plan.Name}");
    }

    private List<StageGame> LoadStageGames(SessionPlan plan)
    {
        var ids = plan.Games.Select(g => g.GameId).Distinct().ToList();
        var byId = db.Games.AsNoTracking()
            .Include(g => g.White).Include(g => g.Black).Include(g => g.Event)
            .Where(g => ids.Contains(g.Id))
            .ToList()
            .ToDictionary(g => g.Id, StageGame.FromLibrary);

        var missing = ids.Where(id => !byId.ContainsKey(id)).ToList();
        if (missing.Count > 0)
            throw new InvalidOperationException($"{missing.Count} game(s) are no longer in the library");
        return plan.Games.Select(g => byId[g.GameId]).ToList();
    }

    // Tracks in session order (a track can appear twice when music runs short).
    private List<Track> SessionTracks(SessionPlan plan)
    {
        var ids = plan.Tracks.Select(t => t.TrackId).Distinct().ToList();
        var byId = db.Tracks.AsNoTracking().Where(t => ids.Contains(t.Id)).ToDictionary(t => t.Id);
        if (plan.Tracks.Any(t => !byId.ContainsKey(t.TrackId)))
        {
            Log.Warn("Some session tracks are no longer in the library; the session plays without music.");
            return new();
        }
        return plan.Tracks.Select(t => byId[t.TrackId]).ToList();
    }

    private void StopSession_Click(object sender, RoutedEventArgs e)
    {
        sessionPlaying = false;
        stage?.Stop();
        StopMusic();
        SessionStatus.Text = "Stopped.";
    }

    private void OnStageFinished()
    {
        if (!sessionPlaying)
            return;
        sessionPlaying = false;
        SessionStatus.Text = "Finished: " + sessionPlan?.Name;
    }

    // Closing the Stage (Esc) mid-session stops its music too.
    private void OnStageClosed()
    {
        if (sessionPlaying)
        {
            sessionPlaying = false;
            StopMusic();
            SessionStatus.Text = "Stopped (the Stage was closed).";
        }
    }

    // ---------------------------------------------------------------- saving and exporting

    /// <summary>Session file, export folder and usage history, for a session that will be published.</summary>
    private void SaveForPublishing(SessionPlan plan)
    {
        var sessionLibrary = new SessionLibrary(db);
        try
        {
            string sessionFile = Path.Combine(library.Folder.SessionsFolder, SessionFile.FileNameFor(plan));
            SessionFile.Save(plan, sessionFile);

            string exportFolder = WriteExportFolder(plan, sessionLibrary, sessionFile);
            sessionLibrary.RecordUsage(plan, Settings.Output.Mode, DateTime.Now);
            Log.Info($"Session saved to {sessionFile}; export folder {exportFolder}");
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            Log.Error("Could not save the session or its export folder", ex);
            MessageBox.Show(this, $"The session plays, but its files could not be saved: {ex.Message}", Title);
        }
    }

    private string WriteExportFolder(SessionPlan plan, SessionLibrary sessionLibrary, string sessionFile)
    {
        string folder = Path.Combine(library.Folder.ExportsFolder, $"{plan.CreatedAt:yyyy-MM-dd HHmm} {SessionFile.SafeName(plan.Name)}");
        Directory.CreateDirectory(folder);

        List<string> credits = SessionCredits(plan);
        var (titleTemplate, descriptionTemplate) = YouTubeTemplates();
        YouTubeText text = YouTubeText.Build(plan, sessionLibrary.Facts(plan), credits, library.Branding.ChannelName,
                                             titleTemplate, descriptionTemplate);

        File.WriteAllText(Path.Combine(folder, "youtube.txt"), text.ToFileText());
        File.WriteAllText(Path.Combine(folder, "credits.txt"), string.Join(Environment.NewLine, credits) + Environment.NewLine);
        File.WriteAllText(Path.Combine(folder, "chapters.txt"),
            text.Chapters.Length > 0 ? text.Chapters : "YouTube needs at least 3 games of 10 seconds or more for chapters." + Environment.NewLine);
        File.Copy(sessionFile, Path.Combine(folder, "session.json"), overwrite: true);
        return folder;
    }

    /// <summary>Every credit the description needs: music, background art and pieces.</summary>
    private List<string> SessionCredits(SessionPlan plan)
    {
        var credits = SessionTracks(plan).Select(CreditFor).Distinct().ToList();
        if (BackgroundBox.SelectedItem is BackgroundChoice { Id: int imageId } && db.Images.Find(imageId) is ImageAsset image)
        {
            credits.Add(string.IsNullOrWhiteSpace(image.Attribution)
                ? CreditText.Art(image.Title, image.Artist, image.License)
                : image.Attribution.Replace("{title}", image.Title));
        }
        if (CurrentLook() is StageLook look && look.PieceSet.License.Author is { Length: > 0 } author)
            credits.Add($"Chess pieces: {look.PieceSet.Name} by {author} ({look.PieceSet.License.License})");
        return credits;
    }

    // Editable wording in the library's Templates folder; written with the defaults the first time.
    private (string Title, string Description) YouTubeTemplates()
    {
        Directory.CreateDirectory(library.Folder.TemplatesFolder);
        string titleFile = Path.Combine(library.Folder.TemplatesFolder, "title.txt");
        string descriptionFile = Path.Combine(library.Folder.TemplatesFolder, "description.txt");
        if (!File.Exists(titleFile))
            File.WriteAllText(titleFile, YouTubeText.DefaultTitleTemplate);
        if (!File.Exists(descriptionFile))
            File.WriteAllText(descriptionFile, YouTubeText.DefaultDescriptionTemplate);
        return (File.ReadAllText(titleFile).Trim(), File.ReadAllText(descriptionFile));
    }

    private void SaveSession_Click(object sender, RoutedEventArgs e)
    {
        SessionPlan? plan = sessionPlanIsCurrent ? sessionPlan : BuildSession();
        if (plan == null || plan.Games.Count == 0)
            return;
        string path = Path.Combine(library.Folder.SessionsFolder, SessionFile.FileNameFor(plan));
        SessionFile.Save(plan, path);
        SessionStatus.Text = "Saved: " + Path.GetFileName(path);
    }

    private void LoadSession_Click(object sender, RoutedEventArgs e)
    {
        var dialog = new OpenFileDialog
        {
            Title = "Load a saved session",
            Filter = "Sessions (*.json)|*.json",
            InitialDirectory = library.Folder.SessionsFolder,
        };
        if (dialog.ShowDialog(this) != true)
            return;

        try
        {
            ShowSession(SessionFile.Load(dialog.FileName));
        }
        catch (Exception ex) when (ex is IOException or System.Text.Json.JsonException or InvalidDataException)
        {
            MessageBox.Show(this, $"That session can't be read: {ex.Message}", Title);
        }
    }
}
