// Every setting the app reads from settings.json, with the defaults from the design doc
// ("Defaults and file locations"). Each value here is the default used when settings.json
// is missing or leaves the value out, so changing a default means changing one line below.
//
// Durations are stored as plain seconds or milliseconds (not TimeSpan) so the JSON file
// stays easy to edit by hand.
//
// There is deliberately no setting for AI assets: AI-made music and images are always
// excluded, and "unknown" assets are always blocked from publishing (No-AI promise).

namespace ChessLoFi.Core.Settings;

public class AppSettings
{
    public OutputSettings Output { get; set; } = new();
    public SessionSettings Session { get; set; } = new();
    public PlaybackSettings Playback { get; set; } = new();
    public AudioSettings Audio { get; set; } = new();
    public LookSettings Look { get; set; } = new();
    public RepeatSettings Repeats { get; set; } = new();
    public StreamSettings Stream { get; set; } = new();
    public ObsSettings Obs { get; set; } = new();
    public ExportSettings Export { get; set; } = new();
}

public enum OutputMode
{
    RecordWithObs,
    ExportVideo,
    LiveStream,
}

public enum LeadMode
{
    Length,
    Speed,
    Playlist,
}

public enum TrackTransition
{
    Crossfade,
    Gap,
}

public enum Notation
{
    Letters,
    Figurines,
}

public enum VisualStyle
{
    CrispHd,
    Pixel,
}

public class OutputSettings
{
    /// <summary>Record with OBS, Export video (phase 8) or Live stream.</summary>
    public OutputMode Mode { get; set; } = OutputMode.RecordWithObs;

    /// <summary>Landscape Stage size. 1920x1080 is the fallback for slower PCs.</summary>
    public int Width { get; set; } = 3840;
    public int Height { get; set; } = 2160;

    /// <summary>Vertical Stage size for YouTube Shorts. 1080x1920 is the fallback.</summary>
    public int ShortsWidth { get; set; } = 2160;
    public int ShortsHeight { get; set; } = 3840;

    /// <summary>30 or 60.</summary>
    public int FramesPerSecond { get; set; } = 60;
}

public class SessionSettings
{
    /// <summary>10 seconds to 24 hours.</summary>
    public int LengthSeconds { get; set; } = 60 * 60;

    /// <summary>Shorts: up to 3:00.</summary>
    public int ShortsLengthSeconds { get; set; } = 60;

    /// <summary>1 move per 30 s up to 10 moves per second.</summary>
    public double SecondsPerMove { get; set; } = 2.0;

    public LeadMode LeadMode { get; set; } = LeadMode.Length;

    /// <summary>How far the speed may stretch to make games fit the length, 0 to 50 percent.</summary>
    public int SpeedFlexPercent { get; set; } = 20;

    /// <summary>Plays the last moves of a game when a clip is too short for the whole game.</summary>
    public bool FinaleMode { get; set; } = true;

    /// <summary>Online games are left out of sessions unless this is ticked.</summary>
    public bool IncludeOnlineGames { get; set; } = false;
}

public class PlaybackSettings
{
    /// <summary>Title card at the start of each game, 0 to 10 s.</summary>
    public double TitleCardSeconds { get; set; } = 3.0;

    /// <summary>Final position and result shown at the end of each game, 0 to 15 s.</summary>
    public double FinalPositionHoldSeconds { get; set; } = 4.0;

    /// <summary>Pause before the next game starts, 0 to 10 s.</summary>
    public double DelayBetweenGamesSeconds { get; set; } = 2.0;

    /// <summary>Piece slide time, 0 to 600 ms.</summary>
    public int PieceAnimationMs { get; set; } = 250;

    /// <summary>Above this many moves per second pieces jump instead of sliding.</summary>
    public double AnimationOffAboveMovesPerSecond { get; set; } = 4.0;

    /// <summary>Now-playing lower third, 0 to 30 s, then a small persistent line.</summary>
    public double NowPlayingSeconds { get; set; } = 10.0;
}

public class AudioSettings
{
    public TrackTransition Transition { get; set; } = TrackTransition.Crossfade;

    /// <summary>0 to 6 s.</summary>
    public double CrossfadeSeconds { get; set; } = 3.0;

    /// <summary>0 to 3 s, used when Transition is Gap.</summary>
    public double GapSeconds { get; set; } = 0.0;

    /// <summary>-20 to -9 LUFS.</summary>
    public double LoudnessTargetLufs { get; set; } = -14.0;

    /// <summary>Soft click on each move. Off by default; skipped above about 4 moves per second.</summary>
    public bool MoveClick { get; set; } = false;

    /// <summary>0.0 to 1.0.</summary>
    public double MoveClickVolume { get; set; } = 0.3;
}

public class LookSettings
{
    public Notation Notation { get; set; } = Notation.Letters;
    public VisualStyle VisualStyle { get; set; } = VisualStyle.CrispHd;

    /// <summary>File name (without .json) of a layout in the Layouts folder.</summary>
    public string Layout { get; set; } = "classic-right";

    /// <summary>Folder name of a piece set (built in, or in Media\Pieces).</summary>
    public string PieceSet { get; set; } = "chessnut";

    /// <summary>File name (without .json) of a board scheme in Media\Boards.</summary>
    public string BoardTheme { get; set; } = "classic-green";

    /// <summary>Show a-h and 1-8 around the board.</summary>
    public bool ShowCoordinates { get; set; } = true;
}

public class RepeatSettings
{
    /// <summary>A track is not played again until this many other tracks have played, 0 to 500.</summary>
    public int TrackNoRepeatWindow { get; set; } = 50;

    /// <summary>On a live stream, a game is not repeated within this many hours.</summary>
    public int StreamGameNoRepeatHours { get; set; } = 24;

    /// <summary>Prefer games that have never been used in any video or stream.</summary>
    public bool PreferNeverUsedGames { get; set; } = true;

    // Games never repeat within one video. That is a fixed rule, not a setting.
}

public class StreamSettings
{
    /// <summary>Endless mode switches music genre this often, 30 minutes to 12 hours.</summary>
    public int GenreRotationMinutes { get; set; } = 120;

    /// <summary>If above 0, rotate every N tracks instead of by time.</summary>
    public int GenreRotationEveryTracks { get; set; } = 0;

    public bool ShuffleGenres { get; set; } = true;

    /// <summary>Stop clicked during a stream waits for the current game to finish, unless "Stop now" is chosen.</summary>
    public bool StopAfterCurrentGame { get; set; } = true;
}

public class ObsSettings
{
    public string Host { get; set; } = "localhost";
    public int Port { get; set; } = 4455;
    public string Password { get; set; } = "";
}

public class ExportSettings
{
    /// <summary>Full path to ffmpeg.exe, installed by the user (phase 8).</summary>
    public string FfmpegPath { get; set; } = "";

    /// <summary>hevc_nvenc by default; av1_nvenc on RTX 40/50 cards.</summary>
    public string VideoCodec { get; set; } = "hevc_nvenc";

    public int AudioBitrateKbps { get; set; } = 320;
}
