using ChessLoFi.Core.Logging;

namespace ChessLoFi.Core.Tests;

[Collection("Log")]
public class LogTests
{
    [Fact]
    public void Writes_one_file_per_day_with_level_and_time()
    {
        using var temp = new TempFolder();
        Log.Now = () => new DateTime(2026, 12, 14, 9, 30, 0);
        try
        {
            Log.Start(temp.Path);
            Log.Info("hello");
            Log.Error("it broke", new InvalidOperationException("bad state"));
            Log.Stop();
        }
        finally
        {
            Log.Now = () => DateTime.Now;
        }

        string text = File.ReadAllText(Path.Combine(temp.Path, "app-2026-12-14.log"));
        Assert.Contains("2026-12-14 09:30:00.000 INFO  hello", text);
        Assert.Contains("ERROR it broke", text);
        Assert.Contains("bad state", text);
    }

    [Fact]
    public void Logging_before_start_does_nothing()
    {
        Log.Stop();
        Log.Info("nowhere to go");
        Assert.Null(Log.CurrentFile);
    }
}
