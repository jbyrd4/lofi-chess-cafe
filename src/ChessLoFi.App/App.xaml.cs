// Startup: find the library folder (asking on first run), open it, then show the control window.

using System.IO;
using System.Windows;
using System.Windows.Threading;
using ChessLoFi.App.Control;
using ChessLoFi.Core.Library;
using ChessLoFi.Core.Logging;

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

        var mainWindow = new MainWindow(library);
        MainWindow = mainWindow;
        ShutdownMode = ShutdownMode.OnMainWindowClose;
        mainWindow.Show();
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
