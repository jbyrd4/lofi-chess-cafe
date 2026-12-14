// A small file logger: one text file per day in the library's Logs folder
// (Logs\app-2026-12-14.log). Plain text on purpose, so a log can be opened in Notepad or
// pasted into a bug report.
//
// Call Log.Start(logsFolder) once at startup. Before that, messages are dropped silently,
// so logging never crashes the app.

namespace ChessLoFi.Core.Logging;

public static class Log
{
    private static readonly object WriteLock = new();
    private static string? logsFolder;

    /// <summary>Lets tests use a fixed clock. Uses local time, so log times match the PC's clock.</summary>
    public static Func<DateTime> Now { get; set; } = () => DateTime.Now;

    public static string? CurrentFile =>
        logsFolder == null ? null : Path.Combine(logsFolder, $"app-{Now():yyyy-MM-dd}.log");

    public static void Start(string folder)
    {
        Directory.CreateDirectory(folder);
        logsFolder = folder;
    }

    public static void Stop()
    {
        logsFolder = null;
    }

    public static void Info(string message) => Write("INFO ", message);

    public static void Warn(string message) => Write("WARN ", message);

    public static void Error(string message, Exception? exception = null)
    {
        Write("ERROR", exception == null ? message : $"{message}{Environment.NewLine}{exception}");
    }

    private static void Write(string level, string message)
    {
        string? file = CurrentFile;
        if (file == null)
            return;

        string line = $"{Now():yyyy-MM-dd HH:mm:ss.fff} {level} {message}{Environment.NewLine}";
        lock (WriteLock)
        {
            try
            {
                File.AppendAllText(file, line);
            }
            catch (IOException)
            {
                // A locked or full disk must not take the app (or a live stream) down.
            }
        }
    }
}
