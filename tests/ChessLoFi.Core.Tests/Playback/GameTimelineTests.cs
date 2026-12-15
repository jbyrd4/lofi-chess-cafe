using ChessLoFi.Core.Playback;
using ChessLoFi.Core.Settings;

namespace ChessLoFi.Core.Tests.Playback;

public class GameTimelineTests
{
    private static readonly PlaybackSettings Defaults = new(); // 3 s title, 4 s hold, 2 s delay, 250 ms slide

    [Fact]
    public void Total_length_adds_up()
    {
        var timeline = new GameTimeline(plyCount: 10, secondsPerMove: 2, Defaults);
        Assert.Equal(3 + 10 * 2 + 4 + 2, timeline.TotalSeconds, 6);
    }

    [Fact]
    public void Title_card_then_moves_then_result_then_pause()
    {
        var timeline = new GameTimeline(10, 2, Defaults);

        Assert.Equal(new PlaybackState(PlaybackPhase.TitleCard, 0, 1), timeline.StateAt(0));
        Assert.Equal(PlaybackPhase.TitleCard, timeline.StateAt(2.99).Phase);

        Assert.Equal(1, timeline.StateAt(3.0).PliesPlayed);  // first move right after the title card
        Assert.Equal(1, timeline.StateAt(4.99).PliesPlayed);
        Assert.Equal(2, timeline.StateAt(5.0).PliesPlayed);
        Assert.Equal(10, timeline.StateAt(22.9).PliesPlayed);

        Assert.Equal(PlaybackPhase.Result, timeline.StateAt(23.0).Phase);
        Assert.True(timeline.StateAt(23.0).ShowResult);
        Assert.Equal(PlaybackPhase.BetweenGames, timeline.StateAt(27.5).Phase);
        Assert.Equal(PlaybackPhase.Finished, timeline.StateAt(29.0).Phase);
    }

    [Fact]
    public void Pieces_slide_then_land()
    {
        var timeline = new GameTimeline(10, 2, Defaults);

        Assert.Equal(0, timeline.StateAt(3.0).AnimationProgress, 6);
        Assert.Equal(0.5, timeline.StateAt(3.125).AnimationProgress, 6);
        Assert.Equal(1, timeline.StateAt(3.25).AnimationProgress, 6);
        Assert.False(timeline.StateAt(4.0).IsAnimating);
    }

    [Theory]
    [InlineData(30.0, 0.25)]  // 1 move per 30 s: the full 250 ms slide
    [InlineData(2.0, 0.25)]
    [InlineData(0.3, 0.18)]   // fast: capped at 60% of the time between moves
    [InlineData(0.1, 0.0)]    // 10 moves a second: pieces jump
    public void Slide_time_depends_on_speed(double secondsPerMove, double expected)
    {
        Assert.Equal(expected, GameTimeline.AnimationLength(secondsPerMove, Defaults), 6);
    }

    [Fact]
    public void Click_is_skipped_above_four_moves_a_second()
    {
        Assert.True(GameTimeline.ClickAllowed(0.25, Defaults));
        Assert.False(GameTimeline.ClickAllowed(0.1, Defaults));
    }

    [Fact]
    public void Ten_moves_a_second_reaches_every_ply_exactly_once()
    {
        var timeline = new GameTimeline(85, 0.1, Defaults);
        var seen = new List<int>();
        for (int frame = 0; frame < timeline.TotalSeconds * 60; frame++)
        {
            int plies = timeline.StateAt(frame / 60.0).PliesPlayed;
            if (seen.Count == 0 || seen[^1] != plies)
                seen.Add(plies);
        }
        Assert.Equal(Enumerable.Range(0, 86), seen);
    }

    [Fact]
    public void Zero_length_title_and_hold_are_allowed()
    {
        var settings = new PlaybackSettings { TitleCardSeconds = 0, FinalPositionHoldSeconds = 0, DelayBetweenGamesSeconds = 0 };
        var timeline = new GameTimeline(4, 1, settings);
        Assert.Equal(1, timeline.StateAt(0).PliesPlayed);
        Assert.Equal(PlaybackPhase.Finished, timeline.StateAt(4).Phase);
    }
}
