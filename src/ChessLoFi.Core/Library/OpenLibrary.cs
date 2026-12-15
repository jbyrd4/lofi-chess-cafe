// Everything the app does with the library folder at startup, in one place so it can be
// tested without the UI: create missing folders, start logging, then load settings.json
// and branding.json (creating them with defaults if needed).

using ChessLoFi.Core.Logging;
using ChessLoFi.Core.Settings;

namespace ChessLoFi.Core.Library;

public class OpenLibrary
{
    private OpenLibrary(LibraryFolder folder, AppSettings settings, BrandingSettings branding, List<string> problems)
    {
        Folder = folder;
        Settings = settings;
        Branding = branding;
        Problems = problems;
    }

    public LibraryFolder Folder { get; }
    public AppSettings Settings { get; }
    public BrandingSettings Branding { get; }

    /// <summary>Things the user should hear about, such as a settings file that had a typo.</summary>
    public IReadOnlyList<string> Problems { get; }

    public static OpenLibrary Open(string root)
    {
        var folder = new LibraryFolder(root);
        List<string> created = folder.CreateMissingFolders();

        Log.Start(folder.LogsFolder);
        Log.Info($"Library opened: {folder.Root}");
        foreach (string path in created)
            Log.Info($"Created folder {path}");

        var problems = new List<string>();

        var settings = JsonSettingsFile.Load<AppSettings>(folder.SettingsFile);
        if (settings.Problem != null)
        {
            Log.Warn(settings.Problem);
            problems.Add(settings.Problem);
        }

        var branding = JsonSettingsFile.Load<BrandingSettings>(folder.BrandingFile);
        if (branding.Problem != null)
        {
            Log.Warn(branding.Problem);
            problems.Add(branding.Problem);
        }

        // Board color schemes live as editable JSON files; write the defaults on first run.
        Assets.BoardTheme.EnsureDefaults(folder.BoardsFolder);

        Log.Info("Settings and branding loaded");
        return new OpenLibrary(folder, settings.Settings, branding.Settings, problems);
    }
}
