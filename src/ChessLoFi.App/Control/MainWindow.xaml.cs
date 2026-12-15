// The control window: library browser, session builder, review queue and settings.
// Phase 2 adds the Play panel: pick a game, a speed and a look, and play it on the Stage.
// Choices of pieces, board, notation and click are saved to settings.json.

using System.Diagnostics;
using System.Windows;
using System.Windows.Controls;
using ChessLoFi.App.Stage;
using ChessLoFi.Core.Assets;
using ChessLoFi.Core.Library;
using ChessLoFi.Core.Logging;
using ChessLoFi.Core.Settings;
using ChessLoFi.Data;
using ChessLoFi.Data.Import;
using Microsoft.EntityFrameworkCore;
using Microsoft.Win32;

namespace ChessLoFi.App.Control;

public partial class MainWindow : Window
{
    // Music playback and the Music tab are in MainWindow.Music.cs; the Session builder tab is in
    // MainWindow.Session.cs.

    private readonly OpenLibrary library;
    private readonly LibraryDbContext db;
    private readonly List<PieceSet> pieceSets;
    private readonly List<BoardTheme> boardThemes;
    private StageWindow? stage;
    private bool loadingChoices;

    public MainWindow(OpenLibrary library, LibraryDbContext db, List<PieceSet> pieceSets, List<BoardTheme> boardThemes)
    {
        InitializeComponent();
        this.library = library;
        this.db = db;
        this.pieceSets = pieceSets;
        this.boardThemes = boardThemes;

        ChannelNameText.Text = library.Branding.ChannelName;
        LibraryPathText.Text = $"Library: {library.Folder.Root}";
        LoadChoices();
        LoadGames();
        LoadMusic();
        LoadSessionChoices();
    }

    private AppSettings Settings => library.Settings;

    private void LoadChoices()
    {
        loadingChoices = true;

        SpeedBox.ItemsSource = SpeedChoice.Standard(Settings.Session.SecondsPerMove);
        SpeedBox.SelectedIndex = 0;

        var sizes = new[] { $"{Settings.Output.Width}×{Settings.Output.Height}", "1920×1080" }.Distinct().ToList();
        StageSizeBox.ItemsSource = sizes;
        StageSizeBox.SelectedIndex = 0;

        PieceSetBox.ItemsSource = pieceSets.Select(s => s.Name).ToList();
        PieceSetBox.SelectedItem = pieceSets.Any(s => s.Name == Settings.Look.PieceSet) ? Settings.Look.PieceSet : pieceSets.FirstOrDefault()?.Name;

        BoardBox.ItemsSource = boardThemes.Select(t => t.Name).ToList();
        BoardBox.SelectedItem = boardThemes.Any(t => t.Name == Settings.Look.BoardTheme) ? Settings.Look.BoardTheme : boardThemes.FirstOrDefault()?.Name;

        NotationBox.ItemsSource = Enum.GetValues<Notation>();
        NotationBox.SelectedItem = Settings.Look.Notation;

        CoordinatesBox.IsChecked = Settings.Look.ShowCoordinates;
        ClickBox.IsChecked = Settings.Audio.MoveClick;

        loadingChoices = false;
    }

    private void LoadGames()
    {
        List<GameRow> rows = db.Games.AsNoTracking()
            .OrderBy(g => g.Year)
            .Select(g => new GameRow(
                g.Id,
                g.White.Name,
                g.Black.Name,
                g.Year == null ? "" : g.Year.ToString()!,
                g.Event == null ? "" : g.Event.Name,
                g.Result,
                (g.PlyCount + 1) / 2,
                g.Description ?? ""))
            .ToList();

        GamesGrid.ItemsSource = rows;
        GameCountText.Text = $"{rows.Count} games";
        if (rows.Count > 0)
            GamesGrid.SelectedIndex = 0;
    }

    // ---------------------------------------------------------------- playing

    private StageLook? CurrentLook()
    {
        PieceSet? pieces = pieceSets.FirstOrDefault(s => s.Name == (string?)PieceSetBox.SelectedItem);
        BoardTheme? board = boardThemes.FirstOrDefault(t => t.Name == (string?)BoardBox.SelectedItem);
        if (pieces == null || board == null)
            return null;
        return new StageLook(pieces, board, CoordinatesBox.IsChecked == true);
    }

    private void Play_Click(object sender, RoutedEventArgs e)
    {
        if (GamesGrid.SelectedItem is not GameRow row)
            return;

        StageLook? look = CurrentLook();
        if (look == null)
        {
            MessageBox.Show(this, "No usable piece set or board was found. See the log for details.", Title);
            return;
        }

        var game = db.Games.AsNoTracking()
            .Include(g => g.White).Include(g => g.Black).Include(g => g.Event)
            .Single(g => g.Id == row.Id);
        StageGame stageGame = StageGame.FromLibrary(game);

        var speed = (SpeedChoice)SpeedBox.SelectedItem;
        OpenStage().Play(stageGame, speed.SecondsPerMove, Settings.Playback, (Notation)NotationBox.SelectedItem,
                   look, ClickBox.IsChecked == true, Settings.Audio.MoveClickVolume);
    }

    /// <summary>The Stage window, opened at the chosen size if it isn't open yet.</summary>
    private StageWindow OpenStage()
    {
        if (stage != null)
            return stage;

        var (width, height) = SelectedStageSize();
        stage = new StageWindow(width, height);
        stage.Closed += (_, _) => { stage = null; OnStageClosed(); };
        stage.SessionFinished += (_, _) => OnStageFinished();
        stage.Show();
        ApplyBackground();
        ShowCurrentTrackOnStage(cardSeconds: 0);
        Activate(); // keep the control window in front; OBS captures the Stage even when it's behind
        Log.Info($"Stage opened at {width}×{height}");
        return stage;
    }

    private (int Width, int Height) SelectedStageSize()
    {
        string[] parts = ((string)StageSizeBox.SelectedItem).Split('×');
        return (int.Parse(parts[0]), int.Parse(parts[1]));
    }

    private void CloseStage_Click(object sender, RoutedEventArgs e) => stage?.Close();

    // A new size needs a new window; the next Play opens it.
    private void StageSize_Changed(object sender, SelectionChangedEventArgs e)
    {
        if (!loadingChoices)
            stage?.Close();
    }

    private void Look_Changed(object sender, RoutedEventArgs e)
    {
        if (loadingChoices)
            return;

        Settings.Look.PieceSet = (string?)PieceSetBox.SelectedItem ?? Settings.Look.PieceSet;
        Settings.Look.BoardTheme = (string?)BoardBox.SelectedItem ?? Settings.Look.BoardTheme;
        Settings.Look.Notation = NotationBox.SelectedItem is Notation notation ? notation : Settings.Look.Notation;
        Settings.Look.ShowCoordinates = CoordinatesBox.IsChecked == true;
        Settings.Audio.MoveClick = ClickBox.IsChecked == true;
        JsonSettingsFile.Save(library.Folder.SettingsFile, Settings);

        // Pieces and board colors change live; notation and click apply from the next game.
        if (stage != null && CurrentLook() is StageLook look)
            stage.ApplyLook(look);
    }

    // ---------------------------------------------------------------- importing

    private void ImportPgn_Click(object sender, RoutedEventArgs e)
    {
        var dialog = new OpenFileDialog
        {
            Title = "Import PGN games",
            Filter = "PGN files (*.pgn)|*.pgn|All files (*.*)|*.*",
            InitialDirectory = library.Folder.GameInbox,
        };
        if (dialog.ShowDialog(this) != true)
            return;

        Cursor = System.Windows.Input.Cursors.Wait;
        ImportReport report;
        try
        {
            report = new PgnImporter(db).ImportFile(dialog.FileName, source: "Imported file", sourceLicense: "Unknown");
        }
        finally
        {
            Cursor = null;
        }

        report.AppendToLog(library.Folder.LogsFolder, DateTime.Now);
        Log.Info($"Import: {report.Summary}");
        LoadGames();

        string message = report.Summary;
        if (report.Failed.Count > 0)
            message += "\n\nRejected games are listed in the import log in the Logs folder.";
        MessageBox.Show(this, message, "Import finished", MessageBoxButton.OK,
            report.Failed.Count > 0 ? MessageBoxImage.Warning : MessageBoxImage.Information);
    }

    private void OpenLibraryFolder_Click(object sender, RoutedEventArgs e)
    {
        Process.Start(new ProcessStartInfo("explorer.exe", library.Folder.Root) { UseShellExecute = true });
    }

    protected override void OnClosed(EventArgs e)
    {
        StopMusic();
        stage?.Close();
        db.Dispose();
        base.OnClosed(e);
    }
}
