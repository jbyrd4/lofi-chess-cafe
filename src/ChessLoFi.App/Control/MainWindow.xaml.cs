// The control window: library browser, session builder, review queue and settings.
// Phase 1 fills the Library tab with a simple game list and an Import PGN button.

using System.Diagnostics;
using System.Windows;
using ChessLoFi.Core.Library;
using ChessLoFi.Core.Logging;
using ChessLoFi.Data;
using ChessLoFi.Data.Import;
using Microsoft.EntityFrameworkCore;
using Microsoft.Win32;

namespace ChessLoFi.App.Control;

public partial class MainWindow : Window
{
    private readonly OpenLibrary library;
    private readonly LibraryDbContext db;

    public MainWindow(OpenLibrary library, LibraryDbContext db)
    {
        InitializeComponent();
        this.library = library;
        this.db = db;

        ChannelNameText.Text = library.Branding.ChannelName;
        LibraryPathText.Text = $"Library: {library.Folder.Root}";
        LoadGames();
    }

    private void LoadGames()
    {
        List<GameRow> rows = db.Games.AsNoTracking()
            .OrderBy(g => g.Year)
            .Select(g => new GameRow(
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
    }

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
        db.Dispose();
        base.OnClosed(e);
    }
}
