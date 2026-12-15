using ChessLoFi.Core.Library;
using ChessLoFi.Core.Logging;

namespace ChessLoFi.Core.Tests;

// Uses the static Log, so these tests must not run in parallel with LogTests.
[Collection("Log")]
public class LibraryTests
{
    [Fact]
    public void Open_creates_the_folder_layout_from_the_design_doc()
    {
        using var temp = new TempFolder();
        string root = Path.Combine(temp.Path, "LofiChessCafe");

        var library = OpenLibrary.Open(root);
        Log.Stop();

        foreach (string sub in new[] { "Layouts", "Themes", "Templates", "Inbox/Music", "Inbox/Images",
                                       "Inbox/Games", "Media", "Media/Pieces", "Media/Boards", "Media/Music", "Media/Images",
                                       "Sessions", "Exports", "Logs" })
        {
            Assert.True(Directory.Exists(Path.Combine(root, sub)), $"missing {sub}");
        }
        Assert.True(File.Exists(Path.Combine(root, "settings.json")));
        Assert.True(File.Exists(Path.Combine(root, "branding.json")));
        Assert.Equal(3, Directory.GetFiles(Path.Combine(root, "Media", "Boards"), "*.json").Length);
        Assert.Empty(library.Problems);
        Assert.Equal("Lofi Chess Café", library.Branding.ChannelName);
    }

    [Fact]
    public void Opening_again_keeps_existing_files()
    {
        using var temp = new TempFolder();
        OpenLibrary.Open(temp.Path);
        string inboxFile = Path.Combine(temp.Path, "Inbox", "Games", "mine.pgn");
        File.WriteAllText(inboxFile, "[Event \"Test\"]");
        string settingsFile = Path.Combine(temp.Path, "settings.json");
        File.WriteAllText(settingsFile, "{ \"output\": { \"framesPerSecond\": 30 } }");

        var library = OpenLibrary.Open(temp.Path);
        Log.Stop();

        Assert.True(File.Exists(inboxFile));
        Assert.Equal(30, library.Settings.Output.FramesPerSecond);
    }

    [Fact]
    public void Open_writes_to_the_log()
    {
        using var temp = new TempFolder();

        OpenLibrary.Open(temp.Path);
        string logFile = Log.CurrentFile!;
        Log.Stop();

        Assert.StartsWith(Path.Combine(temp.Path, "Logs"), logFile);
        Assert.Contains("Library opened", File.ReadAllText(logFile));
    }

    [Fact]
    public void A_typo_in_settings_is_reported_not_fatal()
    {
        using var temp = new TempFolder();
        File.WriteAllText(Path.Combine(temp.Path, "settings.json"), "{ not json");

        var library = OpenLibrary.Open(temp.Path);
        string log = File.ReadAllText(Log.CurrentFile!);
        Log.Stop();

        Assert.Single(library.Problems);
        Assert.Contains("WARN", log);
    }
}

public class LibraryLocationTests
{
    [Fact]
    public void First_run_has_no_saved_location()
    {
        using var temp = new TempFolder();
        var location = new LibraryLocation(temp.File("library-location.json"));

        Assert.Null(location.Load());
    }

    [Fact]
    public void Saved_location_is_remembered()
    {
        using var temp = new TempFolder();
        string library = Directory.CreateDirectory(Path.Combine(temp.Path, "My Library")).FullName;
        var location = new LibraryLocation(Path.Combine(temp.Path, "app", "library-location.json"));

        location.Save(library);

        Assert.Equal(library, location.Load());
    }

    [Fact]
    public void Missing_library_folder_means_ask_again()
    {
        using var temp = new TempFolder();
        var location = new LibraryLocation(temp.File("library-location.json"));
        location.Save(Path.Combine(temp.Path, "unplugged-drive"));

        Assert.Null(location.Load());
    }

    [Fact]
    public void Default_location_is_LofiChessCafe_in_Documents()
    {
        Assert.Equal("LofiChessCafe", Path.GetFileName(LibraryFolder.DefaultLocation()));
    }
}
