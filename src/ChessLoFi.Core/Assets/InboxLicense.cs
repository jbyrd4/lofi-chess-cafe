// Finds the license record for a file in an Inbox folder.
//
// One license.json in a folder covers every file in it. A file named "<file>.license.json"
// (for example "Rainy Night.mp3.license.json") overrides it for that file alone.

using System.Text.Json;
using ChessLoFi.Core.Settings;

namespace ChessLoFi.Core.Assets;

public static class InboxLicense
{
    /// <returns>The record, or null with a message saying what is missing or broken.</returns>
    public static (LicenseRecord? Record, string? Problem, string? LicenseFile) Find(string file)
    {
        string own = file + ".license.json";
        string folder = Path.Combine(Path.GetDirectoryName(file) ?? "", "license.json");
        string? path = File.Exists(own) ? own : File.Exists(folder) ? folder : null;

        if (path == null)
            return (null, "No license.json in its folder and no " + Path.GetFileName(own), null);

        try
        {
            var record = JsonSerializer.Deserialize<LicenseRecord>(File.ReadAllText(path), JsonSettingsFile.Options);
            return record == null ? (null, $"{Path.GetFileName(path)} is empty", path) : (record, null, path);
        }
        catch (JsonException ex)
        {
            return (null, $"{Path.GetFileName(path)} can't be read: {ex.Message}", path);
        }
    }

    /// <summary>License files and proof documents are not media, so the importers skip them.</summary>
    public static bool IsLicenseOrProof(string file, LicenseRecord? record = null)
    {
        string name = Path.GetFileName(file);
        return name.EndsWith(".json", StringComparison.OrdinalIgnoreCase)
            || (record?.ProofFile != null && name.Equals(record.ProofFile, StringComparison.OrdinalIgnoreCase));
    }
}
