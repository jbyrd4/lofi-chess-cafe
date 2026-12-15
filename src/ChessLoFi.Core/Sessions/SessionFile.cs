// Saves and loads sessions as JSON in the library's Sessions folder.

using System.Text.Json;
using ChessLoFi.Core.Settings;

namespace ChessLoFi.Core.Sessions;

public static class SessionFile
{
    public static void Save(SessionPlan plan, string path)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        File.WriteAllText(path, JsonSerializer.Serialize(plan, JsonSettingsFile.Options));
    }

    public static SessionPlan Load(string path) =>
        JsonSerializer.Deserialize<SessionPlan>(File.ReadAllText(path), JsonSettingsFile.Options)
        ?? throw new InvalidDataException($"{Path.GetFileName(path)} is empty");

    /// <summary>A file name made from the session name: "4h western lofi" → "2026-12-15 4h western lofi.json".</summary>
    public static string FileNameFor(SessionPlan plan) => $"{plan.CreatedAt:yyyy-MM-dd HHmm} {SafeName(plan.Name)}.json";

    public static string SafeName(string name)
    {
        var invalid = Path.GetInvalidFileNameChars().Concat(['\\', '/', ':', '*', '?', '"', '<', '>', '|']).ToHashSet();
        string safe = new string(name.Select(c => invalid.Contains(c) ? ' ' : c).ToArray()).Trim();
        safe = string.Join(' ', safe.Split(' ', StringSplitOptions.RemoveEmptyEntries));
        return safe.Length == 0 ? "session" : safe.Length > 80 ? safe[..80].Trim() : safe;
    }
}
