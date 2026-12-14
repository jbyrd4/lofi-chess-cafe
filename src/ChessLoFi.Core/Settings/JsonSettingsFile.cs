// Loads and saves the human-editable JSON files (settings.json, branding.json and later
// layouts and themes).
//
// The rules, so hand edits never break the app:
// - Missing file: it is created with every default written out, so there is something to edit.
// - Missing values: they keep their defaults, and the file is rewritten with them added,
//   so new settings from a newer version of the app show up in the file.
// - Broken file (a typo in the JSON): it is renamed to "<name>.broken-<time>.json" so the
//   edits aren't lost, and the app starts with defaults. The caller logs the problem.

using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace ChessLoFi.Core.Settings;

public static class JsonSettingsFile
{
    public static readonly JsonSerializerOptions Options = new()
    {
        WriteIndented = true,
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        PropertyNameCaseInsensitive = true,
        ReadCommentHandling = JsonCommentHandling.Skip,
        AllowTrailingCommas = true,
        // Write "Café" and "#FF5FA2" as-is instead of \u escapes, so the file reads naturally.
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
        Converters = { new JsonStringEnumConverter(JsonNamingPolicy.CamelCase) },
    };

    /// <summary>The settings that were loaded, plus a message if the file had to be replaced.</summary>
    public record LoadResult<T>(T Settings, string? Problem);

    public static LoadResult<T> Load<T>(string path) where T : new()
    {
        if (!File.Exists(path))
        {
            var defaults = new T();
            Save(path, defaults);
            return new LoadResult<T>(defaults, null);
        }

        T settings;
        try
        {
            string json = File.ReadAllText(path);
            settings = JsonSerializer.Deserialize<T>(json, Options) ?? new T();
        }
        catch (JsonException ex)
        {
            string backupPath = BackupBrokenFile(path);
            var defaults = new T();
            Save(path, defaults);
            string problem = $"{Path.GetFileName(path)} could not be read ({ex.Message}). " +
                             $"It was saved as {Path.GetFileName(backupPath)} and defaults were used.";
            return new LoadResult<T>(defaults, problem);
        }

        // Rewrite so any settings missing from the file appear in it with their defaults.
        Save(path, settings);
        return new LoadResult<T>(settings, null);
    }

    public static void Save<T>(string path, T settings)
    {
        string json = JsonSerializer.Serialize(settings, Options);
        File.WriteAllText(path, json + Environment.NewLine);
    }

    private static string BackupBrokenFile(string path)
    {
        string folder = Path.GetDirectoryName(path) ?? "";
        string name = Path.GetFileNameWithoutExtension(path);
        string stamp = DateTime.Now.ToString("yyyyMMdd-HHmmss");
        string backupPath = Path.Combine(folder, $"{name}.broken-{stamp}.json");
        File.Move(path, backupPath, overwrite: true);
        return backupPath;
    }
}
