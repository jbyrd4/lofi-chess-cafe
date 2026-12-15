// A board color scheme, stored as Media\Boards\<name>.json. Boards are drawn by the app from
// these colors, so they carry no license risk. Textures and frames come in phase 6.
//
// Colors are "#RRGGBB" or "#AARRGGBB" (AA = opacity, used for highlights).

using ChessLoFi.Core.Settings;

namespace ChessLoFi.Core.Assets;

public class BoardTheme
{
    public string Name { get; set; } = "";
    public string LightSquare { get; set; } = "#EEEED2";
    public string DarkSquare { get; set; } = "#769656";
    public string Border { get; set; } = "#2B2B2B";

    /// <summary>Border width as a share of one square (0.1 = a tenth of a square).</summary>
    public double BorderWidth { get; set; } = 0.12;

    public string Coordinates { get; set; } = "#CCFFFFFF";
    public string LastMoveHighlight { get; set; } = "#66F6F669";
    public string CheckHighlight { get; set; } = "#99FF3B3B";

    /// <summary>The three schemes written to Media\Boards on first run. More come in phase 6.</summary>
    public static List<BoardTheme> Defaults() =>
    [
        new BoardTheme
        {
            Name = "classic-green",
            LightSquare = "#EEEED2", DarkSquare = "#769656", Border = "#3B4A2C",
            Coordinates = "#CCF5F5E8", LastMoveHighlight = "#70F6F669", CheckHighlight = "#99FF3B3B",
        },
        new BoardTheme
        {
            Name = "brown-wood",
            LightSquare = "#F0D9B5", DarkSquare = "#B58863", Border = "#5C3D24",
            Coordinates = "#CCF7E8D0", LastMoveHighlight = "#66CDD26A", CheckHighlight = "#99FF3B3B",
        },
        new BoardTheme
        {
            // Matches the Lofi Chess Café logo colors.
            Name = "night-neon",
            LightSquare = "#B9A7E8", DarkSquare = "#4B3A8C", Border = "#24223A",
            Coordinates = "#CCFFC56B", LastMoveHighlight = "#80FF5FA2", CheckHighlight = "#B3FF3B3B",
        },
    ];

    /// <summary>Writes the default schemes into the folder if it has none yet.</summary>
    public static void EnsureDefaults(string boardsFolder)
    {
        Directory.CreateDirectory(boardsFolder);
        if (Directory.GetFiles(boardsFolder, "*.json").Length > 0)
            return;

        foreach (BoardTheme theme in Defaults())
            JsonSettingsFile.Save(Path.Combine(boardsFolder, theme.Name + ".json"), theme);
    }

    /// <summary>Loads every *.json in the folder; the file name is the theme's name.</summary>
    public static (List<BoardTheme> Themes, List<string> Problems) LoadAll(string boardsFolder)
    {
        var themes = new List<BoardTheme>();
        var problems = new List<string>();
        if (!Directory.Exists(boardsFolder))
            return (themes, problems);

        foreach (string file in Directory.GetFiles(boardsFolder, "*.json").OrderBy(f => f))
        {
            var result = JsonSettingsFile.Load<BoardTheme>(file);
            result.Settings.Name = Path.GetFileNameWithoutExtension(file);
            themes.Add(result.Settings);
            if (result.Problem != null)
                problems.Add(result.Problem);
        }
        return (themes, problems);
    }
}
