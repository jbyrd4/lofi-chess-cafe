// What happened during one import: how many games went in, which were skipped, and why.
// Failures are written to Logs\import-YYYY-MM-DD.log so a bad file never goes unnoticed.

using System.Text;

namespace ChessLoFi.Data.Import;

public record ImportFailure(int LineNumber, string Game, string Reason);

public class ImportReport
{
    public required string FileName { get; init; }
    public int Imported { get; set; }
    public int Duplicates { get; set; }
    public List<ImportFailure> Failed { get; } = new();

    public string Summary =>
        $"{FileName}: {Imported} imported, {Duplicates} duplicates skipped, {Failed.Count} rejected";

    /// <summary>Appends this report to Logs\import-YYYY-MM-DD.log and returns that file's path.</summary>
    public string AppendToLog(string logsFolder, DateTime now)
    {
        Directory.CreateDirectory(logsFolder);
        string path = Path.Combine(logsFolder, $"import-{now:yyyy-MM-dd}.log");

        var text = new StringBuilder();
        text.AppendLine($"{now:yyyy-MM-dd HH:mm:ss} {Summary}");
        foreach (ImportFailure failure in Failed)
            text.AppendLine($"    line {failure.LineNumber}: {failure.Game}: {failure.Reason}");

        File.AppendAllText(path, text.ToString());
        return path;
    }
}
