// The Stage window: plays a session (one or more games back to back), drawn every frame.
//
// Each frame asks the session which game is on, then that game's GameTimeline "what is on
// screen at this moment?", and draws that, so playback stays smooth at any speed, from 1 move
// every 30 seconds to 10 moves a second, and games change exactly when the plan says.
//
// Size: the window is made exactly the output size in real screen pixels (3840×2160 by default,
// 1920×1080 as the fallback), even on a smaller monitor or with Windows display scaling, so OBS
// Window Capture gets the full picture.

using System.Diagnostics;
using System.IO;
using System.Media;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using ChessLoFi.Core.Audio;
using ChessLoFi.Core.Chess;
using ChessLoFi.Core.Logging;
using ChessLoFi.Core.Playback;
using ChessLoFi.Core.Sessions;
using ChessLoFi.Core.Settings;

namespace ChessLoFi.App.Stage;

public partial class StageWindow : Window
{
    private const double BoardSize = 900; // in 1920×1080 design units; the border adds a little

    private readonly int pixelWidth;
    private readonly int pixelHeight;
    private readonly BoardView board = new(BoardSize);
    private readonly MoveListView moveList = new();
    private readonly Stopwatch clock = new();

    private SessionPlan? plan;
    private IReadOnlyList<StageGame> games = [];
    private int current = -1;
    private PlaybackSettings basis = new();
    private Notation notation;
    private bool moveClick;
    private double clickVolume;

    private StageGame? game;
    private SessionGame? planned;
    private GameTimeline? timeline;
    private PlaybackState lastState;
    private bool needsRedraw;
    private SoundPlayer? click;

    // What is on screen that might be a placeholder (No-AI promise: these show a tag).
    private bool piecesArePlaceholder;
    private bool musicIsPlaceholder;
    private bool backgroundIsPlaceholder;

    // The now-playing card shrinks to a single line after a few seconds.
    private readonly DispatcherTimer nowPlayingTimer = new();

    public StageWindow(int pixelWidth, int pixelHeight)
    {
        InitializeComponent();
        this.pixelWidth = pixelWidth;
        this.pixelHeight = pixelHeight;

        BoardHost.Content = board;
        moveList.TextBrush = new SolidColorBrush(Color.FromRgb(0xF4, 0xF1, 0xEA));
        moveList.NumberBrush = new SolidColorBrush(Color.FromRgb(0x8E, 0x89, 0xB0));
        moveList.HighlightBrush = new SolidColorBrush(Color.FromArgb(0x66, 0xFF, 0x5F, 0xA2));
        MoveListHost.Content = moveList;

        // Text on a scaled canvas: ideal mode keeps glyph shapes right at every size.
        TextOptions.SetTextFormattingMode(this, TextFormattingMode.Ideal);

        KeyDown += (_, e) => { if (e.Key == Key.Escape) Close(); };

        nowPlayingTimer.Tick += (_, _) =>
        {
            nowPlayingTimer.Stop();
            NowPlayingCard.Visibility = Visibility.Collapsed;
            NowPlayingLine.Visibility = Visibility.Visible;
        };
    }

    /// <summary>Raised when the last game has finished, including the pause after it.</summary>
    public event EventHandler? SessionFinished;

    public bool IsPlaying => clock.IsRunning;

    /// <summary>Seconds since the session started.</summary>
    public double SessionSeconds => clock.Elapsed.TotalSeconds;

    /// <summary>Plays one game on its own (the Library tab's Play button).</summary>
    public void Play(StageGame newGame, double secondsPerMove, PlaybackSettings playback, Notation notation,
                     StageLook look, bool moveClick, double clickVolume)
    {
        var single = new SessionPlan();
        single.Games.Add(new SessionGame
        {
            Label = newGame.Card.White + " vs " + newGame.Card.Black,
            Plies = newGame.PlyCount,
            SecondsPerMove = secondsPerMove,
            TitleCardSeconds = playback.TitleCardSeconds,
            FinalHoldSeconds = playback.FinalPositionHoldSeconds,
            DelaySeconds = playback.DelayBetweenGamesSeconds,
        });
        PlaySession(single, [newGame], playback, notation, look, moveClick, clickVolume);
    }

    /// <summary>Plays a whole session; games[i] is the library game for plan.Games[i].</summary>
    public void PlaySession(SessionPlan sessionPlan, IReadOnlyList<StageGame> sessionGames, PlaybackSettings playback,
                            Notation notation, StageLook look, bool moveClick, double clickVolume)
    {
        if (sessionGames.Count != sessionPlan.Games.Count)
            throw new ArgumentException("One Stage game is needed for every game in the plan");

        plan = sessionPlan;
        games = sessionGames;
        basis = playback;
        this.notation = notation;
        this.moveClick = moveClick;
        this.clickVolume = clickVolume;
        current = -1;

        ApplyLook(look);
        Log.Info($"Stage: playing a session of {plan.Games.Count} game(s), {plan.GamesSeconds:0.#} s");

        clock.Restart();
        CompositionTarget.Rendering -= OnFrame;
        CompositionTarget.Rendering += OnFrame;
    }

    private void LoadGame(int index)
    {
        current = index;
        game = games[index];
        planned = plan!.Games[index];
        timeline = new GameTimeline(planned.Plies, planned.SecondsPerMove, planned.Playback(basis));

        moveList.Load(MoveListRows.Build(game.Replay.StartPosition, game.Replay.SanMoves, notation));

        // Finale mode starts partway through; say so, as the design doc asks.
        string from = planned.FirstPly > 0 ? $"  ·  from move {planned.FirstPly / 2 + 1}" : "";
        WhiteName.Text = game.Card.White;
        BlackName.Text = game.Card.Black;
        EventLine.Text = game.Card.EventLine + from;
        ResultLine.Text = game.Card.ResultLine;
        TitleWhite.Text = game.Card.White;
        TitleBlack.Text = game.Card.Black;
        TitleEvent.Text = game.Card.EventLine + from;
        TitleDescription.Text = game.Card.Description ?? "";

        click = moveClick && GameTimeline.ClickAllowed(planned.SecondsPerMove, basis)
            ? new SoundPlayer(new MemoryStream(MoveClick.CreateWav(clickVolume)))
            : null;
        click?.Load();

        Log.Info($"Stage: game {index + 1} of {plan.Games.Count}: {game.Card.White} - {game.Card.Black}, " +
                 $"{planned.Plies} plies from ply {planned.FirstPly}, {planned.SecondsPerMove:0.###} s per move");

        lastState = new PlaybackState(PlaybackPhase.TitleCard, -1, 1);
        needsRedraw = true;
    }

    public void Stop()
    {
        clock.Stop();
        CompositionTarget.Rendering -= OnFrame;
    }

    /// <summary>Swaps pieces or board colors; takes effect on the next frame, even mid-game.</summary>
    public void ApplyLook(StageLook look)
    {
        board.ApplyLook(look);
        piecesArePlaceholder = look.HasPlaceholder;
        UpdatePlaceholderTag();
        needsRedraw = true;
    }

    /// <summary>Shows a background image with its credit, or the plain gradient when null.</summary>
    public void SetBackground(string? imageFile, string? credit, bool isPlaceholder)
    {
        if (imageFile == null)
        {
            BackgroundImage.Source = null;
            BackgroundImage.Visibility = Visibility.Collapsed;
            BackgroundWash.Visibility = Visibility.Collapsed;
            ArtCredit.Visibility = Visibility.Collapsed;
        }
        else
        {
            var image = new BitmapImage();
            image.BeginInit();
            image.UriSource = new Uri(imageFile, UriKind.Absolute);
            image.CacheOption = BitmapCacheOption.OnLoad;
            image.EndInit();
            image.Freeze();
            BackgroundImage.Source = image;
            BackgroundImage.Visibility = Visibility.Visible;
            BackgroundWash.Visibility = Visibility.Visible;
            ArtCredit.Text = credit ?? "";
            ArtCredit.Visibility = string.IsNullOrEmpty(credit) ? Visibility.Collapsed : Visibility.Visible;
        }
        backgroundIsPlaceholder = imageFile != null && isPlaceholder;
        UpdatePlaceholderTag();
    }

    /// <summary>
    /// A new track started: show the lower third for a few seconds, then keep a small credit
    /// line on screen (viewers of a stream can join at any time). Null clears it.
    /// </summary>
    public void ShowNowPlaying(string? title, string? creditLine, string? license, double cardSeconds, bool isPlaceholder)
    {
        nowPlayingTimer.Stop();
        musicIsPlaceholder = title != null && isPlaceholder;
        UpdatePlaceholderTag();

        if (title == null)
        {
            NowPlayingCard.Visibility = Visibility.Collapsed;
            NowPlayingLine.Visibility = Visibility.Collapsed;
            return;
        }

        NowPlayingTitle.Text = title;
        NowPlayingLicense.Text = license ?? "";
        NowPlayingLine.Text = creditLine ?? "";

        if (cardSeconds > 0)
        {
            NowPlayingCard.Visibility = Visibility.Visible;
            NowPlayingLine.Visibility = Visibility.Collapsed;
            nowPlayingTimer.Interval = TimeSpan.FromSeconds(cardSeconds);
            nowPlayingTimer.Start();
        }
        else
        {
            NowPlayingCard.Visibility = Visibility.Collapsed;
            NowPlayingLine.Visibility = Visibility.Visible;
        }
    }

    private void UpdatePlaceholderTag()
    {
        bool any = piecesArePlaceholder || musicIsPlaceholder || backgroundIsPlaceholder;
        PlaceholderTag.Visibility = any ? Visibility.Visible : Visibility.Collapsed;
    }

    private void OnFrame(object? sender, EventArgs e)
    {
        if (plan == null)
            return;

        double now = clock.Elapsed.TotalSeconds;
        int index = plan.GameAt(now);
        if (index < 0)
        {
            Stop();
            SessionFinished?.Invoke(this, EventArgs.Empty);
            return;
        }
        if (index != current)
            LoadGame(index);

        double local = now - planned!.StartSeconds;
        PlaybackState state = timeline!.StateAt(local);

        if (state != lastState || needsRedraw)
        {
            if (state.PliesPlayed > lastState.PliesPlayed && lastState.PliesPlayed >= 0)
                click?.Play();
            Draw(state, local);
            lastState = state;
            needsRedraw = false;
        }
        else if (state.Phase == PlaybackPhase.TitleCard)
        {
            Draw(state, local); // keep the fade moving
        }
    }

    private void Draw(PlaybackState state, double now)
    {
        ReplayResult replay = game!.Replay;
        int ply = planned!.FirstPly + state.PliesPlayed; // finale mode starts later in the game
        Board after = replay.Positions[ply];
        Board before = state.PliesPlayed > 0 ? replay.Positions[ply - 1] : after;
        Move? lastMove = state.PliesPlayed > 0 ? replay.Moves[ply - 1] : null;

        board.Show(before, after, lastMove, state.AnimationProgress);
        moveList.ShowUpTo(ply);

        ResultLine.Visibility = state.ShowResult ? Visibility.Visible : Visibility.Hidden;

        if (state.Phase == PlaybackPhase.TitleCard && timeline!.TitleCardSeconds > 0)
        {
            // Fade out over the last half second, so the board appears gently.
            double remaining = timeline.TitleCardSeconds - now;
            TitleCard.Opacity = Math.Clamp(remaining / 0.5, 0, 1);
            TitleCard.Visibility = Visibility.Visible;
        }
        else
        {
            TitleCard.Visibility = Visibility.Collapsed;
        }
    }

    protected override void OnClosed(EventArgs e)
    {
        Stop();
        nowPlayingTimer.Stop();
        base.OnClosed(e);
    }

    // ---------------------------------------------------------------- exact pixel size

    protected override void OnSourceInitialized(EventArgs e)
    {
        base.OnSourceInitialized(e);
        var source = (HwndSource)PresentationSource.FromVisual(this)!;
        source.AddHook(WindowMessages);

        // WPF measures in 1/96 inch units; divide by the display scale to get real pixels.
        DpiScale dpi = VisualTreeHelper.GetDpi(this);
        Width = pixelWidth / dpi.DpiScaleX;
        Height = pixelHeight / dpi.DpiScaleY;
    }

    private const int WmGetMinMaxInfo = 0x0024;

    [StructLayout(LayoutKind.Sequential)]
    private struct NativePoint
    {
        public int X;
        public int Y;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct MinMaxInfo
    {
        public NativePoint Reserved;
        public NativePoint MaxSize;
        public NativePoint MaxPosition;
        public NativePoint MinTrackSize;
        public NativePoint MaxTrackSize;
    }

    // Windows normally won't let a window be bigger than the screen. A 4K Stage on a smaller
    // monitor needs to be, so raise the limit to the Stage size.
    private IntPtr WindowMessages(IntPtr hwnd, int message, IntPtr wParam, IntPtr lParam, ref bool handled)
    {
        if (message == WmGetMinMaxInfo)
        {
            var info = Marshal.PtrToStructure<MinMaxInfo>(lParam);
            info.MaxTrackSize.X = Math.Max(info.MaxTrackSize.X, pixelWidth);
            info.MaxTrackSize.Y = Math.Max(info.MaxTrackSize.Y, pixelHeight);
            info.MaxSize = info.MaxTrackSize;
            Marshal.StructureToPtr(info, lParam, true);
            handled = true;
        }
        return IntPtr.Zero;
    }
}
