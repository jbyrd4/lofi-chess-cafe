// Decides whether an asset may be used, and whether it may appear in published output.
//
// The rules come from the design doc:
// - Licenses must allow commercial use: no "NC" (non-commercial), no "ND" (no derivatives;
//   crossfades and recoloring could breach it), no AGPL, and nothing without a license.
// - AI-made assets are refused outright. "Unknown" assets can be used while building but
//   can't be published until verified human. There is no setting to change this.
// - Placeholders can be used while building but can't be published.

namespace ChessLoFi.Core.Assets;

public record LicenseVerdict(bool CanUse, bool CanPublish, string? Reason);

public static class LicensePolicy
{
    // Compared after removing spaces, dashes and dots and upper-casing, so "CC BY-SA 4.0",
    // "cc-by-sa-4.0" and "CC BY SA 4.0" all match.
    private static readonly string[] AllowedLicenses =
    [
        "CC0", "CC010", "PUBLICDOMAIN",
        "MIT", "APACHE20", "APACHE2", "APACHELICENSE20", "BSD2CLAUSE", "BSD3CLAUSE",
        "CCBY", "CCBY30", "CCBY40", "CCBYSA", "CCBYSA30", "CCBYSA40",
        "GPLV2", "GPLV2+", "GPLV3", "GPLV3+", "GPL20", "GPL30",
        "SILOPENFONTLICENSE", "OFL", "OFL11",
        "YOUTUBEAUDIOLIBRARY", "PIXABAYLICENSE", "UNSPLASHLICENSE",
        "OWNWORK", "PAIDLICENSE", "COMMISSIONED",
    ];

    public static LicenseVerdict Check(LicenseRecord? record)
    {
        if (record == null)
            return new LicenseVerdict(false, false, "No license.json");

        string license = Normalize(record.License);
        if (license.Length == 0)
            return new LicenseVerdict(false, false, "The license is empty");
        if (license.Contains("NC"))
            return new LicenseVerdict(false, false, $"\"{record.License}\" is non-commercial");
        if (license.Contains("ND") && license.StartsWith("CC"))
            return new LicenseVerdict(false, false, $"\"{record.License}\" does not allow changes");
        if (license.Contains("AGPL"))
            return new LicenseVerdict(false, false, $"\"{record.License}\" (AGPL) is not allowed");
        if (!AllowedLicenses.Contains(license))
            return new LicenseVerdict(false, false, $"\"{record.License}\" is not on the allowed list");

        string ai = record.AiStatus.Trim().ToLowerInvariant();
        if (ai == "ai")
            return new LicenseVerdict(false, false, "AI-made assets are never used (No-AI promise)");

        if (record.IsPlaceholder)
            return new LicenseVerdict(true, false, "Placeholder: fine for testing, blocked from publishing");
        if (ai != "human")
            return new LicenseVerdict(true, false, "Not yet verified as human-made: waiting for review");

        return new LicenseVerdict(true, true, null);
    }

    private static string Normalize(string license) =>
        new string(license.Where(c => c is not (' ' or '-' or '.' or '_')).ToArray()).ToUpperInvariant();
}
