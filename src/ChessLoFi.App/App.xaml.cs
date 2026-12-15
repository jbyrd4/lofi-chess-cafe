// Startup: find the library folder (asking on first run), open it, then show the control window.

using System.IO;
using System.Windows;
using System.Windows.Threading;
using ChessLoFi.App.Control;
using ChessLoFi.Core.Assets;
using ChessLoFi.Core.Library;
using ChessLoFi.Core.Logging;
using ChessLoFi.Data;
using ChessLoFi.Data.Import;

namespace ChessLoFi.App;

public partial class App : Application
{
    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);
        DispatcherUnhandledException += OnUnhandledException;

        var location = new LibraryLocation(LibraryLocation.DefaultPointerFile());
        string? libraryRoot = location.Load();

        if (libraryRoot == null)
        {
            var picker = new FirstRunWindow(LibraryFolder.DefaultLocation());
            if (picker.ShowDialog() != true || picker.ChosenFolder == null)
            {
                Shutdown();
                return;
            }
            libraryRoot = picker.ChosenFolder;
        }

        OpenLibrary library;
        try
        {
            library = OpenLibrary.Open(libraryRoot);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            MessageBox.Show($"The library folder could not be created or opened:\n{libraryRoot}\n\n{ex.Message}",
                "Lofi Chess Café", MessageBoxButton.OK, MessageBoxImage.Error);
            Shutdown();
            return;
        }

        location.Save(library.Folder.Root);

        foreach (string problem in library.Problems)
            MessageBox.Show(problem, "Lofi Chess Café", MessageBoxButton.OK, MessageBoxImage.Warning);

        LibraryDbContext db;
        try
        {
            db = LibraryDbContext.Open(library.Folder.DatabaseFile);
            Log.Info($"Database opened: {library.Folder.DatabaseFile}");
            ImportStarterPackIfEmpty(db, library);
        }
        catch (Exception ex)
        {
            Log.Error("The library database could not be opened", ex);
            MessageBox.Show($"The library database could not be opened:\n{library.Folder.DatabaseFile}\n\n{ex.Message}\n\nDetails are in the Logs folder.",
                "Lofi Chess Café", MessageBoxButton.OK, MessageBoxImage.Error);
            Shutdown();
            return;
        }

        // Piece sets: the built-in ones next to the app, plus any the user added to Media\Pieces.
        var (pieceSets, pieceProblems) = PieceSet.LoadAll(
            Path.Combine(AppContext.BaseDirectory, "Assets", "Pieces"), library.Folder.PiecesFolder);
        var (boardThemes, boardProblems) = BoardTheme.LoadAll(library.Folder.BoardsFolder);
        foreach (string problem in pieceProblems.Concat(boardProblems))
            Log.Warn(problem);
        Log.Info($"{pieceSets.Count} piece sets, {boardThemes.Count} board schemes");

        var mainWindow = new MainWindow(library, db, pieceSets, boardThemes);
        MainWindow = mainWindow;
        ShutdownMode = ShutdownMode.OnMainWindowClose;
        mainWindow.Show();
    }

    private static void ImportStarterPackIfEmpty(LibraryDbContext db, OpenLibrary library)
    {
        string starterPack = Path.Combine(AppContext.BaseDirectory, "Samples", StarterPack.FileName);
        ImportReport? report = StarterPack.ImportIfLibraryIsEmpty(db, starterPack);
        if (report != null)
        {
            Log.Info($"Starter pack: {report.Summary}");
            report.AppendToLog(library.Folder.LogsFolder, DateTime.Now);
        }
    }

    protected override void OnExit(ExitEventArgs e)
    {
        Log.Info("App closed");
        Log.Stop();
        base.OnExit(e);
    }

    private void OnUnhandledException(object sender, DispatcherUnhandledExceptionEventArgs e)
    {
        Log.Error("Unhandled error", e.Exception);
        MessageBox.Show($"Something went wrong:\n{e.Exception.Message}\n\nDetails are in the Logs folder.",
            "Lofi Chess Café", MessageBoxButton.OK, MessageBoxImage.Error);
        e.Handled = true;
    }
}
