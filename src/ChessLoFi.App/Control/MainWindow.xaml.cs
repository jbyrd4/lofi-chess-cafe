// The control window: library browser, session builder, review queue and settings.
// Empty in phase 0 apart from the header and the library location.

using System.Diagnostics;
using System.Windows;
using ChessLoFi.Core.Library;

namespace ChessLoFi.App.Control;

public partial class MainWindow : Window
{
    private readonly OpenLibrary library;

    public MainWindow(OpenLibrary library)
    {
        InitializeComponent();
        this.library = library;

        ChannelNameText.Text = library.Branding.ChannelName;
        LibraryPathText.Text = $"Library: {library.Folder.Root}";
    }

    private void OpenLibraryFolder_Click(object sender, RoutedEventArgs e)
    {
        Process.Start(new ProcessStartInfo("explorer.exe", library.Folder.Root) { UseShellExecute = true });
    }
}
