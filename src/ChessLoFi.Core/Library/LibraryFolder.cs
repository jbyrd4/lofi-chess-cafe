// The library folder holds all of the user's data (default Documents\LofiChessCafe).
// This class knows its layout and creates any missing parts. Creating is safe to repeat:
// existing files and folders are never touched.
//
// library.db is not created here; the database arrives in phase 1.

namespace ChessLoFi.Core.Library;

public class LibraryFolder
{
    public const string DefaultFolderName = "LofiChessCafe";

    /// <summary>Every subfolder of the library, relative to its root.</summary>
    public static readonly string[] Subfolders =
    [
        "Layouts",
        "Themes",
        "Templates",
        Path.Combine("Inbox", "Music"),
        Path.Combine("Inbox", "Images"),
        Path.Combine("Inbox", "Games"),
        "Media",
        Path.Combine("Media", "Pieces"),
        Path.Combine("Media", "Boards"),
        Path.Combine("Media", "Music"),
        Path.Combine("Media", "Images"),
        "Sessions",
        "Exports",
        "Logs",
    ];

    public LibraryFolder(string root)
    {
        Root = Path.GetFullPath(root);
    }

    public string Root { get; }

    public string DatabaseFile => Path.Combine(Root, "library.db");
    public string SettingsFile => Path.Combine(Root, "settings.json");
    public string BrandingFile => Path.Combine(Root, "branding.json");
    public string LayoutsFolder => Path.Combine(Root, "Layouts");
    public string ThemesFolder => Path.Combine(Root, "Themes");
    public string TemplatesFolder => Path.Combine(Root, "Templates");
    public string MusicInbox => Path.Combine(Root, "Inbox", "Music");
    public string ImageInbox => Path.Combine(Root, "Inbox", "Images");
    public string GameInbox => Path.Combine(Root, "Inbox", "Games");
    public string MediaFolder => Path.Combine(Root, "Media");
    public string PiecesFolder => Path.Combine(Root, "Media", "Pieces");
    public string BoardsFolder => Path.Combine(Root, "Media", "Boards");
    public string MusicFolder => Path.Combine(Root, "Media", "Music");
    public string ImagesFolder => Path.Combine(Root, "Media", "Images");
    public string SessionsFolder => Path.Combine(Root, "Sessions");
    public string ExportsFolder => Path.Combine(Root, "Exports");
    public string LogsFolder => Path.Combine(Root, "Logs");

    /// <summary>The suggested location on first run: Documents\LofiChessCafe.</summary>
    public static string DefaultLocation()
    {
        string documents = Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments);
        return Path.Combine(documents, DefaultFolderName);
    }

    /// <summary>Creates the root and every missing subfolder. Returns the folders it created.</summary>
    public List<string> CreateMissingFolders()
    {
        var created = new List<string>();
        foreach (string folder in new[] { "" }.Concat(Subfolders))
        {
            string path = Path.Combine(Root, folder);
            if (!Directory.Exists(path))
            {
                Directory.CreateDirectory(path);
                created.Add(path);
            }
        }
        return created;
    }
}
