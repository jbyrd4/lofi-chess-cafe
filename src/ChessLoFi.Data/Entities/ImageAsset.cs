// A background image (later also textures and frames), with its license record.

namespace ChessLoFi.Data.Entities;

public class ImageAsset
{
    public int Id { get; set; }
    public string Title { get; set; } = "";
    public string? Artist { get; set; }

    /// <summary>"background" for now; "texture", "frame" and "surround" come with phase 6.</summary>
    public string Kind { get; set; } = "background";

    /// <summary>Path inside the library's Media\Images folder, relative to the library root.</summary>
    public string FilePath { get; set; } = "";

    public int Width { get; set; }
    public int Height { get; set; }

    /// <summary>Space-separated style tags: crispHd, pixel, rainy, cafe, night...</summary>
    public string? Tags { get; set; }

    public string Source { get; set; } = "";
    public string? SourceUrl { get; set; }
    public string License { get; set; } = "";
    public string? LicenseUrl { get; set; }
    public string? Attribution { get; set; }
    public bool RequiresAttribution { get; set; }
    public string AiStatus { get; set; } = "unknown";
    public string? AiEvidence { get; set; }
    public string? ProofFile { get; set; }
    public bool IsPlaceholder { get; set; }
    public DateTime ImportedAt { get; set; }
}
