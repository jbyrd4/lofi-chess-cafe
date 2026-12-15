// The license.json that goes with every piece set, board texture, image or music track.
// See "license.json format" in docs/design.md. Nothing is used without one.

namespace ChessLoFi.Core.Assets;

public class LicenseRecord
{
    /// <summary>Where it came from: "Lichess (chessnut piece set)", "Incompetech", a pack name...</summary>
    public string Source { get; set; } = "";

    /// <summary>The license name, e.g. "MIT", "Apache 2.0", "CC BY 4.0", "CC0".</summary>
    public string License { get; set; } = "";

    public string? LicenseUrl { get; set; }

    /// <summary>Who made it.</summary>
    public string? Author { get; set; }

    public string? SourceUrl { get; set; }

    /// <summary>Credit text shown on screen and in the description, e.g. "Pieces: Chessnut by Alexis Luengas (Apache 2.0)".</summary>
    public string? Attribution { get; set; }

    public bool RequiresAttribution { get; set; }

    /// <summary>"human", "ai" or "unknown". Only "human" can be published (No-AI promise).</summary>
    public string AiStatus { get; set; } = "unknown";

    /// <summary>Why we believe it is human-made: artist history, publish date before 2022, a contract...</summary>
    public string? AiEvidence { get; set; }

    /// <summary>"low", "medium" or "high" (music only).</summary>
    public string? ContentIdRisk { get; set; }

    /// <summary>A saved copy of the license page or receipt, next to this file.</summary>
    public string? ProofFile { get; set; }

    public string? Style { get; set; }

    /// <summary>True for stand-in assets used while building. They show a PLACEHOLDER tag and block publishing.</summary>
    public bool IsPlaceholder { get; set; }
}
