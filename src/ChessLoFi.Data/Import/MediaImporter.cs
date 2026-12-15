// Imports music and background images from the Inbox.
//
// Layout: Inbox\Music\<source>\<files> and Inbox\Images\<source>\<files>, each folder with a
// license.json (or a "<file>.license.json" for one file). For each file:
//   1. find its license record; no record means the file is refused, with a clear reason;
//   2. check the license (no NC/ND/AGPL) and the AI status (AI-made is refused);
//   3. measure it (music: length and loudness; images: size);
//   4. move it into Media\Music\<source>\ or Media\Images\<source>\, copy the license file and
//      proof next to it, and add it to the library.
// Refused files stay in the Inbox so they can be fixed and imported again.

using ChessLoFi.Core.Assets;
using ChessLoFi.Core.Library;
using ChessLoFi.Core.Music;
using ChessLoFi.Data.Entities;

namespace ChessLoFi.Data.Import;

public class MediaImporter
{
    public static readonly string[] MusicExtensions = [".mp3", ".wav", ".flac", ".m4a", ".aac", ".wma", ".aiff"];
    public static readonly string[] ImageExtensions = [".png", ".jpg", ".jpeg"];

    private readonly LibraryDbContext db;
    private readonly LibraryFolder library;
    private readonly IAudioAnalyzer analyzer;

    public MediaImporter(LibraryDbContext db, LibraryFolder library, IAudioAnalyzer analyzer)
    {
        this.db = db;
        this.library = library;
        this.analyzer = analyzer;
    }

    public ImportReport ImportMusic()
    {
        var report = new ImportReport { FileName = "Inbox\\Music" };
        foreach (string file in InboxFiles(library.MusicInbox, MusicExtensions, report))
        {
            var (license, licenseFile) = CheckLicense(file, report);
            if (license == null)
                continue;

            AudioAnalysis analysis;
            try
            {
                analysis = analyzer.Analyze(file);
            }
            catch (Exception ex) when (ex is InvalidDataException or IOException or FormatException or NotSupportedException
                                           or InvalidOperationException or System.Runtime.InteropServices.COMException)
            {
                report.Failed.Add(new ImportFailure(0, Relative(file), $"Can't be played: {ex.Message}"));
                continue;
            }
            if (analysis.DurationSeconds < 1)
            {
                report.Failed.Add(new ImportFailure(0, Relative(file), "Shorter than one second"));
                continue;
            }

            string target = MoveIntoMedia(file, library.MusicInbox, library.MusicFolder, licenseFile, license);
            AudioTags tags = AudioTags.Read(target);
            db.Tracks.Add(new Track
            {
                Title = tags.Title,
                Artist = tags.Artist ?? license.Author,
                Album = tags.Album,
                FilePath = Path.GetRelativePath(library.Root, target),
                DurationSeconds = analysis.DurationSeconds,
                LoudnessLufs = double.IsFinite(analysis.LoudnessLufs) ? analysis.LoudnessLufs : -70,
                Style = license.Style ?? SourceFolderName(file, library.MusicInbox).ToLowerInvariant(),
                Source = license.Source,
                SourceUrl = license.SourceUrl,
                License = license.License,
                LicenseUrl = license.LicenseUrl,
                Attribution = license.Attribution,
                RequiresAttribution = license.RequiresAttribution,
                AiStatus = license.AiStatus.ToLowerInvariant(),
                AiEvidence = license.AiEvidence,
                ContentIdRisk = license.ContentIdRisk?.ToLowerInvariant() ?? "medium",
                ProofFile = ProofPath(target, license),
                IsPlaceholder = license.IsPlaceholder,
                ImportedAt = DateTime.UtcNow,
            });
            db.SaveChanges();
            report.Imported++;
        }
        return report;
    }

    public ImportReport ImportImages()
    {
        var report = new ImportReport { FileName = "Inbox\\Images" };
        foreach (string file in InboxFiles(library.ImageInbox, ImageExtensions, report))
        {
            var (license, licenseFile) = CheckLicense(file, report);
            if (license == null)
                continue;

            var size = ImageSize.Read(file);
            if (size == null)
            {
                report.Failed.Add(new ImportFailure(0, Relative(file), "Not a readable PNG or JPEG"));
                continue;
            }

            string target = MoveIntoMedia(file, library.ImageInbox, library.ImagesFolder, licenseFile, license);
            AudioTags name = AudioTags.FromFileName(target); // same "Artist - Title" naming as music
            db.Images.Add(new ImageAsset
            {
                Title = name.Title,
                Artist = name.Artist ?? license.Author,
                FilePath = Path.GetRelativePath(library.Root, target),
                Width = size.Value.Width,
                Height = size.Value.Height,
                Tags = license.Style,
                Source = license.Source,
                SourceUrl = license.SourceUrl,
                License = license.License,
                LicenseUrl = license.LicenseUrl,
                Attribution = license.Attribution,
                RequiresAttribution = license.RequiresAttribution,
                AiStatus = license.AiStatus.ToLowerInvariant(),
                AiEvidence = license.AiEvidence,
                ProofFile = ProofPath(target, license),
                IsPlaceholder = license.IsPlaceholder,
                ImportedAt = DateTime.UtcNow,
            });
            db.SaveChanges();
            report.Imported++;
        }
        return report;
    }

    // Media files in the inbox and its subfolders. Other files (license.json, proof PDFs) are
    // skipped quietly; anything else unexpected is reported so it isn't silently ignored.
    private IEnumerable<string> InboxFiles(string inbox, string[] extensions, ImportReport report)
    {
        if (!Directory.Exists(inbox))
            yield break;

        foreach (string file in Directory.GetFiles(inbox, "*", SearchOption.AllDirectories).OrderBy(f => f))
        {
            string extension = Path.GetExtension(file).ToLowerInvariant();
            if (extensions.Contains(extension))
            {
                // A license-page screenshot sits next to the media; it is proof, not media.
                if (!InboxLicense.IsLicenseOrProof(file, InboxLicense.Find(file).Record))
                    yield return file;
            }
            else if (extension is not (".json" or ".pdf" or ".txt" or ".html" or ".htm" or ".png" or ".jpg" or ".jpeg" or ".md"))
                report.Failed.Add(new ImportFailure(0, Relative(file), $"\"{extension}\" files can't be imported here"));
        }
    }

    private (LicenseRecord? License, string? LicenseFile) CheckLicense(string file, ImportReport report)
    {
        var (license, problem, licenseFile) = InboxLicense.Find(file);
        if (license == null)
        {
            report.Failed.Add(new ImportFailure(0, Relative(file), $"Refused: {problem}. Every file needs a license record."));
            return (null, null);
        }

        LicenseVerdict verdict = LicensePolicy.Check(license);
        if (!verdict.CanUse)
        {
            report.Failed.Add(new ImportFailure(0, Relative(file), $"Refused: {verdict.Reason}"));
            return (null, null);
        }
        return (license, licenseFile);
    }

    private string MoveIntoMedia(string file, string inbox, string mediaFolder, string? licenseFile, LicenseRecord license)
    {
        string relative = Path.GetRelativePath(inbox, file);
        string target = Path.Combine(mediaFolder, relative);
        string targetFolder = Path.GetDirectoryName(target)!;
        Directory.CreateDirectory(targetFolder);

        if (File.Exists(target))
            target = Path.Combine(targetFolder, $"{Path.GetFileNameWithoutExtension(target)} ({DateTime.Now:yyyyMMddHHmmss}){Path.GetExtension(target)}");
        File.Move(file, target);

        // Keep the license record and proof next to the media, as the design asks.
        if (licenseFile != null)
            File.Copy(licenseFile, Path.Combine(targetFolder, Path.GetFileName(licenseFile)), overwrite: true);
        if (license.ProofFile != null)
        {
            string proof = Path.Combine(Path.GetDirectoryName(file)!, license.ProofFile);
            if (File.Exists(proof))
                File.Copy(proof, Path.Combine(targetFolder, license.ProofFile), overwrite: true);
        }
        return target;
    }

    private string? ProofPath(string target, LicenseRecord license) =>
        license.ProofFile == null ? null : Path.GetRelativePath(library.Root, Path.Combine(Path.GetDirectoryName(target)!, license.ProofFile));

    private static string SourceFolderName(string file, string inbox)
    {
        string relative = Path.GetRelativePath(inbox, file);
        int separator = relative.IndexOfAny(['\\', '/']);
        return separator > 0 ? relative[..separator] : "unsorted";
    }

    private string Relative(string file) => Path.GetRelativePath(library.Root, file);
}
