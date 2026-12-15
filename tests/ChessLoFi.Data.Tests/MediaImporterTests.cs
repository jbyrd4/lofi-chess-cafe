using ChessLoFi.Core.Library;
using ChessLoFi.Core.Music;
using ChessLoFi.Data.Import;

namespace ChessLoFi.Data.Tests;

public class MediaImporterTests : IDisposable
{
    private readonly TempFolder temp = new();
    private readonly LibraryFolder library;
    private readonly LibraryDbContext db;

    public MediaImporterTests()
    {
        library = new LibraryFolder(temp.Path);
        library.CreateMissingFolders();
        db = LibraryDbContext.Open(library.DatabaseFile);
    }

    public void Dispose()
    {
        db.Dispose();
        Microsoft.Data.Sqlite.SqliteConnection.ClearAllPools();
        temp.Dispose();
    }

    private MediaImporter Importer => new(db, library, new WavAnalyzer());

    private static void WriteTone(string path, double seconds, double amplitude = 0.1)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        int rate = 44100;
        var samples = new float[(int)(seconds * rate) * 2];
        for (int i = 0; i < samples.Length / 2; i++)
            samples[2 * i] = samples[2 * i + 1] = (float)(amplitude * Math.Sin(2 * Math.PI * 440 * i / rate));
        WavFile.Write16Bit(path, samples, rate, 2);
    }

    private string Inbox(params string[] parts) => Path.Combine([library.MusicInbox, .. parts]);

    [Fact]
    public void File_without_a_license_is_refused_with_a_clear_message()
    {
        WriteTone(Inbox("Mystery", "Unknown Artist - Song.wav"), 2);

        ImportReport report = Importer.ImportMusic();

        Assert.Equal(0, report.Imported);
        ImportFailure failure = Assert.Single(report.Failed);
        Assert.Contains("Refused", failure.Reason);
        Assert.Contains("license", failure.Reason);
        Assert.True(File.Exists(Inbox("Mystery", "Unknown Artist - Song.wav"))); // left in place to fix
    }

    [Fact]
    public void Licensed_tracks_are_measured_moved_and_recorded()
    {
        WriteTone(Inbox("Incompetech", "Kevin MacLeod - Quiet Song.wav"), 3, amplitude: 0.05);
        WriteTone(Inbox("Incompetech", "Kevin MacLeod - Loud Song.wav"), 3, amplitude: 0.5);
        File.WriteAllText(Inbox("Incompetech", "license.json"), """
            {
              "source": "Incompetech",
              "license": "CC BY 4.0",
              "attribution": "\"{title}\" Kevin MacLeod (incompetech.com), CC BY 4.0",
              "requiresAttribution": true,
              "aiStatus": "human",
              "contentIdRisk": "low",
              "style": "jazzy",
              "proofFile": "license-page.pdf"
            }
            """);
        File.WriteAllText(Inbox("Incompetech", "license-page.pdf"), "proof");

        ImportReport report = Importer.ImportMusic();

        Assert.Empty(report.Failed);
        Assert.Equal(2, report.Imported);

        var tracks = db.Tracks.OrderBy(t => t.Title).ToList();
        Assert.Equal(["Loud Song", "Quiet Song"], tracks.Select(t => t.Title));
        Assert.All(tracks, t => Assert.Equal("Kevin MacLeod", t.Artist));
        Assert.All(tracks, t => Assert.Equal("jazzy", t.Style));
        Assert.All(tracks, t => Assert.Equal("low", t.ContentIdRisk));
        Assert.Equal(3, tracks[0].DurationSeconds, 2);
        Assert.Equal(20, tracks[0].LoudnessLufs - tracks[1].LoudnessLufs, 0); // 10x amplitude = 20 dB

        // Moved into Media, with the license and proof copied alongside.
        Assert.True(File.Exists(Path.Combine(library.Root, tracks[0].FilePath)));
        Assert.True(File.Exists(Path.Combine(library.MusicFolder, "Incompetech", "license.json")));
        Assert.True(File.Exists(Path.Combine(library.Root, tracks[0].ProofFile!)));
        Assert.False(File.Exists(Inbox("Incompetech", "Kevin MacLeod - Loud Song.wav")));
    }

    [Theory]
    [InlineData("CC BY-NC 4.0", "human", "non-commercial")]
    [InlineData("CC BY 4.0", "ai", "AI-made")]
    public void Non_commercial_and_ai_tracks_are_refused(string license, string ai, string reason)
    {
        WriteTone(Inbox("Pack", "song.wav"), 2);
        File.WriteAllText(Inbox("Pack", "license.json"), $$"""{ "source": "x", "license": "{{license}}", "aiStatus": "{{ai}}" }""");

        ImportReport report = Importer.ImportMusic();

        Assert.Equal(0, report.Imported);
        Assert.Contains(reason, Assert.Single(report.Failed).Reason);
    }

    [Fact]
    public void Images_are_imported_with_their_size_and_credit()
    {
        string folder = Path.Combine(library.ImageInbox, "Unsplash");
        Directory.CreateDirectory(folder);
        byte[] png = [0x89, (byte)'P', (byte)'N', (byte)'G', 13, 10, 26, 10, 0, 0, 0, 13, (byte)'I', (byte)'H', (byte)'D', (byte)'R',
                      0, 0, 0x0F, 0x00, 0, 0, 0x08, 0x70, 8, 6];
        File.WriteAllBytes(Path.Combine(folder, "Ana Lee - Rainy Window.png"), png);
        File.WriteAllBytes(Path.Combine(folder, "license-screenshot.png"), png);
        File.WriteAllText(Path.Combine(folder, "license.json"),
            """{ "source": "Unsplash", "license": "Unsplash License", "aiStatus": "human", "proofFile": "license-screenshot.png" }""");

        ImportReport report = Importer.ImportImages();

        Assert.Empty(report.Failed);
        var image = Assert.Single(db.Images.ToList());
        Assert.Equal("Rainy Window", image.Title);
        Assert.Equal("Ana Lee", image.Artist);
        Assert.Equal((3840, 2160), (image.Width, image.Height));
    }
}
