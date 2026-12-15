// A piece set is a folder with 12 images (wK, wQ, wR, wB, wN, wP, bK, ... bP) and a
// license.json. Images are PNG (rendered from the artist's SVG at 512 px, which stays sharp
// at 4K) so the app needs no SVG library. The folder name is the set's name in settings.json.

using System.Text.Json;
using ChessLoFi.Core.Chess;
using ChessLoFi.Core.Settings;

namespace ChessLoFi.Core.Assets;

public class PieceSet
{
    public static readonly string[] PieceCodes = ["wK", "wQ", "wR", "wB", "wN", "wP", "bK", "bQ", "bR", "bB", "bN", "bP"];

    private PieceSet(string name, string folder, LicenseRecord license, LicenseVerdict verdict)
    {
        Name = name;
        Folder = folder;
        License = license;
        Verdict = verdict;
    }

    public string Name { get; }
    public string Folder { get; }
    public LicenseRecord License { get; }
    public LicenseVerdict Verdict { get; }

    public bool IsPlaceholder => License.IsPlaceholder;

    /// <summary>"wN" for a white knight.</summary>
    public static string Code(Piece piece) =>
        (piece.Color == PieceColor.White ? "w" : "b") + char.ToUpperInvariant(piece.FenLetter);

    public string ImageFile(Piece piece) => Path.Combine(Folder, Code(piece) + ".png");

    /// <summary>Loads a set, or explains why it can't be used.</summary>
    public static (PieceSet? Set, string? Problem) Load(string folder)
    {
        string name = Path.GetFileName(Path.TrimEndingDirectorySeparator(folder));

        string[] missing = PieceCodes.Where(code => !File.Exists(Path.Combine(folder, code + ".png"))).ToArray();
        if (missing.Length > 0)
            return (null, $"Piece set \"{name}\" is missing {string.Join(", ", missing)}");

        string licenseFile = Path.Combine(folder, "license.json");
        LicenseRecord? license = null;
        if (File.Exists(licenseFile))
        {
            try
            {
                license = JsonSerializer.Deserialize<LicenseRecord>(File.ReadAllText(licenseFile), JsonSettingsFile.Options);
            }
            catch (JsonException ex)
            {
                return (null, $"Piece set \"{name}\": license.json can't be read ({ex.Message})");
            }
        }

        LicenseVerdict verdict = LicensePolicy.Check(license);
        if (!verdict.CanUse)
            return (null, $"Piece set \"{name}\" refused: {verdict.Reason}");

        return (new PieceSet(name, folder, license!, verdict), null);
    }

    /// <summary>Loads every set found in the given folders. Later folders win on name clashes.</summary>
    public static (List<PieceSet> Sets, List<string> Problems) LoadAll(params string[] parentFolders)
    {
        var sets = new Dictionary<string, PieceSet>(StringComparer.OrdinalIgnoreCase);
        var problems = new List<string>();
        foreach (string parent in parentFolders.Where(Directory.Exists))
        {
            foreach (string folder in Directory.GetDirectories(parent).OrderBy(f => f))
            {
                var (set, problem) = Load(folder);
                if (set != null)
                    sets[set.Name] = set;
                if (problem != null)
                    problems.Add(problem);
            }
        }
        return (sets.Values.OrderBy(s => s.Name).ToList(), problems);
    }
}
