// Remembers which library folder the user picked on first run.
//
// The choice is kept in a tiny JSON file outside the library (by default
// %LOCALAPPDATA%\LofiChessCafe\library-location.json), because the app needs it before it
// knows where the library is. Delete that file to see the first-run folder picker again.

using System.Text.Json;
using ChessLoFi.Core.Settings;

namespace ChessLoFi.Core.Library;

public class LibraryLocation
{
    private record LocationFile(string LibraryFolder);

    public LibraryLocation(string pointerFile)
    {
        PointerFile = pointerFile;
    }

    public string PointerFile { get; }

    public static string DefaultPointerFile()
    {
        string appData = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
        return Path.Combine(appData, LibraryFolder.DefaultFolderName, "library-location.json");
    }

    /// <summary>
    /// The saved library folder, or null on first run, or if the saved file is unreadable,
    /// or if the saved folder no longer exists (for example a removed USB drive).
    /// </summary>
    public string? Load()
    {
        if (!File.Exists(PointerFile))
            return null;

        try
        {
            var saved = JsonSerializer.Deserialize<LocationFile>(File.ReadAllText(PointerFile), JsonSettingsFile.Options);
            string? folder = saved?.LibraryFolder;
            return !string.IsNullOrWhiteSpace(folder) && Directory.Exists(folder) ? folder : null;
        }
        catch (JsonException)
        {
            return null;
        }
    }

    public void Save(string libraryFolder)
    {
        string? folder = Path.GetDirectoryName(PointerFile);
        if (!string.IsNullOrEmpty(folder))
            Directory.CreateDirectory(folder);

        string json = JsonSerializer.Serialize(new LocationFile(Path.GetFullPath(libraryFolder)), JsonSettingsFile.Options);
        File.WriteAllText(PointerFile, json);
    }
}
