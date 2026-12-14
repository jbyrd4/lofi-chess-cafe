// First-run folder picker. Shown when no library folder has been chosen yet,
// or when the saved one is gone (for example an unplugged drive).

using System.IO;
using System.Windows;
using Microsoft.Win32;

namespace ChessLoFi.App.Control;

public partial class FirstRunWindow : Window
{
    public FirstRunWindow(string suggestedFolder)
    {
        InitializeComponent();
        FolderBox.Text = suggestedFolder;
    }

    /// <summary>The folder the user confirmed, or null if they cancelled.</summary>
    public string? ChosenFolder { get; private set; }

    private void Browse_Click(object sender, RoutedEventArgs e)
    {
        var dialog = new OpenFolderDialog { Title = "Choose the library folder" };

        // Start the dialog at the nearest folder that exists, since the suggested one may not yet.
        string? start = FolderBox.Text;
        while (!string.IsNullOrEmpty(start) && !Directory.Exists(start))
            start = Path.GetDirectoryName(start);
        if (!string.IsNullOrEmpty(start))
            dialog.InitialDirectory = start;

        if (dialog.ShowDialog(this) == true)
            FolderBox.Text = dialog.FolderName;
    }

    private void UseFolder_Click(object sender, RoutedEventArgs e)
    {
        string folder = FolderBox.Text.Trim();
        if (folder.Length == 0 || !Path.IsPathFullyQualified(folder))
        {
            MessageBox.Show(this, "Please enter a full folder path, such as C:\\Users\\You\\Documents\\LofiChessCafe.",
                Title, MessageBoxButton.OK, MessageBoxImage.Information);
            return;
        }

        ChosenFolder = folder;
        DialogResult = true;
    }
}
