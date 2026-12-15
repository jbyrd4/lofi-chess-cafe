// On-screen and description credits, built from each asset's license record.
// "Music: Fluffing a Duck by Kevin MacLeod · CC BY 4.0" and "Art: Rainy Window by Ana Lee".

namespace ChessLoFi.Core.Music;

public static class CreditText
{
    public static string Music(string title, string? artist, string license) =>
        $"Music: {title}{(string.IsNullOrWhiteSpace(artist) ? "" : $" by {artist}")}  ·  {license}";

    public static string Art(string title, string? artist, string license) =>
        $"Art: {title}{(string.IsNullOrWhiteSpace(artist) ? "" : $" by {artist}")}  ·  {license}";

    /// <summary>
    /// The license's own credit line when it has one (Incompetech asks for exact wording),
    /// otherwise the standard line.
    /// </summary>
    public static string MusicOrAttribution(string title, string? artist, string license, string? attribution) =>
        string.IsNullOrWhiteSpace(attribution) ? Music(title, artist, license) : attribution.Replace("{title}", title);
}
