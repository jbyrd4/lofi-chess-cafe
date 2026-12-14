// Channel branding read from branding.json: name, logo, watermark, palette and fonts.
// The watermark, title card, closing card and YouTube description all read from here,
// so rebranding means editing branding.json and swapping image files, not code.

namespace ChessLoFi.Core.Settings;

public class BrandingSettings
{
    public string ChannelName { get; set; } = "Lofi Chess Café";

    /// <summary>Logo image, relative to the library folder or a full path. Empty uses the built-in logo.</summary>
    public string LogoFile { get; set; } = "";

    public WatermarkSettings Watermark { get; set; } = new();
    public BrandPalette Palette { get; set; } = new();
    public BrandFonts Fonts { get; set; } = new();
}

public enum ScreenCorner
{
    TopLeft,
    TopRight,
    BottomLeft,
    BottomRight,
}

public class WatermarkSettings
{
    public bool Show { get; set; } = true;

    /// <summary>Watermark image. Empty uses the built-in watermark.</summary>
    public string ImageFile { get; set; } = "";

    public ScreenCorner Corner { get; set; } = ScreenCorner.BottomRight;

    /// <summary>Height in pixels at 1080p; scaled up for 4K.</summary>
    public int HeightAt1080p { get; set; } = 64;

    /// <summary>0.0 (invisible) to 1.0 (solid).</summary>
    public double Opacity { get; set; } = 0.6;
}

// Colors taken from the final logo (synthwave sunset, pink outline, purple record).
public class BrandPalette
{
    public string Background { get; set; } = "#1A1828";
    public string Surface { get; set; } = "#24223A";
    public string Accent { get; set; } = "#FF5FA2";
    public string AccentAlt { get; set; } = "#8B5CF6";
    public string Warm { get; set; } = "#FFC56B";
    public string Text { get; set; } = "#FFFFFF";
}

// Fonts used by the branding templates. Both are SIL Open Font License (Google Fonts).
public class BrandFonts
{
    public string Heading { get; set; } = "Fraunces";
    public string Body { get; set; } = "Space Grotesk";
}
