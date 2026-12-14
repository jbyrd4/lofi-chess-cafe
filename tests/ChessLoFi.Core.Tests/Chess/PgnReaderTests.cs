using ChessLoFi.Core.Chess;

namespace ChessLoFi.Core.Tests.Chess;

public class PgnReaderTests
{
    private const string OperaGame = """
        [Event "Paris Opera"]
        [Site "Paris FRA"]
        [Date "1858.??.??"]
        [White "Paul Morphy"]
        [Black "Duke Karl / Count Isouard"]
        [Result "1-0"]

        1. e4 e5 2. Nf3 d6 3. d4 Bg4 {This is a weak move} 4. dxe5 Bxf3 5. Qxf3 dxe5
        6. Bc4 Nf6 7. Qb3 Qe7 8. Nc3 (8. Qxb7 Qb4+) 8... c6 9. Bg5 b5 10. Nxb5! cxb5
        11. Bxb5+ Nbd7 12. O-O-O Rd8 13. Rxd7 Rxd7 14. Rd1 Qe6 15. Bxd7+ Nxd7
        16. Qb8+ $1 Nxb8 17. Rd8# 1-0

        """;

    [Fact]
    public void Reads_tags_moves_and_result()
    {
        PgnGame game = Assert.Single(PgnReader.ReadString(OperaGame));

        Assert.Equal("Paul Morphy", game.Tag("White"));
        Assert.Equal("1-0", game.Result);
        Assert.Equal(33, game.Moves.Count);
        Assert.Equal("Rd8#", game.Moves[^1]);
        Assert.Empty(game.Problems);
    }

    [Fact]
    public void Strips_comments_variations_and_nags_but_keeps_marks()
    {
        PgnGame game = Assert.Single(PgnReader.ReadString(OperaGame));

        Assert.DoesNotContain(game.Moves, m => m.Contains('{') || m.Contains('(') || m.StartsWith('$'));
        Assert.Equal("Nc3", game.Moves[14]); // not the variation's Qxb7
        Assert.Equal("Nxb5", game.Moves[18]);
        Assert.Equal("!", game.MoveHints[18]);
    }

    [Fact]
    public void Opera_game_replays_to_checkmate()
    {
        PgnGame game = Assert.Single(PgnReader.ReadString(OperaGame));
        ReplayResult replay = GameReplay.Replay(game);

        Assert.True(replay.IsLegal, replay.Error);
        Assert.True(replay.FinalPosition.IsCheckmate);
        Assert.Equal(game.Moves, replay.SanMoves);
    }

    [Fact]
    public void Reads_several_games_and_glued_move_numbers()
    {
        string pgn = """
            [White "A"]
            [Black "B"]
            1.e4 e5 2.Nf3 1-0

            [White "C"]
            [Black "D"]
            1.d4 d5 2.c4 1/2-1/2
            """;

        var games = PgnReader.ReadString(pgn).ToList();

        Assert.Equal(2, games.Count);
        Assert.Equal(["e4", "e5", "Nf3"], games[0].Moves);
        Assert.Equal("1/2-1/2", games[1].Result);
        Assert.Equal(5, games[1].LineNumber);
    }

    [Fact]
    public void Game_without_result_is_flagged_as_cut_off()
    {
        string pgn = """
            [White "A"]
            [Black "B"]
            1. e4 e5 2. Nf3

            [White "C"]
            [Black "D"]
            1. d4 d5 1/2-1/2
            """;

        var games = PgnReader.ReadString(pgn).ToList();

        Assert.Equal(2, games.Count);
        Assert.NotEmpty(games[0].Problems);
        Assert.Empty(games[1].Problems);
    }

    [Fact]
    public void Tag_like_line_inside_a_comment_does_not_start_a_new_game()
    {
        string pgn = """
            [White "A"]
            1. e4 { a long comment
            [that looks like a tag] } e5 1-0
            """;

        PgnGame game = Assert.Single(PgnReader.ReadString(pgn));
        Assert.Equal(["e4", "e5"], game.Moves);
    }

    [Fact]
    public void Illegal_move_is_reported_with_its_move_number()
    {
        PgnGame game = Assert.Single(PgnReader.ReadString("1. e4 e5 2. Ke3 Nc6 1-0"));
        ReplayResult replay = GameReplay.Replay(game);

        Assert.False(replay.IsLegal);
        Assert.Contains("2.", replay.Error);
        Assert.Contains("Ke3", replay.Error);
        Assert.Equal(2, replay.Moves.Count);
    }

    [Fact]
    public void Game_from_a_fen_position()
    {
        string pgn = """
            [SetUp "1"]
            [FEN "7k/4P3/6K1/8/8/8/8/8 w - - 0 1"]
            1. e8=Q# 1-0
            """;

        ReplayResult replay = GameReplay.Replay(Assert.Single(PgnReader.ReadString(pgn)));
        Assert.True(replay.FinalPosition.IsCheckmate);
    }
}

public class PgnReaderFileTests
{
    [Fact]
    public void Comments_at_the_top_of_a_file_are_not_a_game()
    {
        string pgn = """
            ; A note about this file
            { and another }

            [White "A"]
            1. e4 1-0
            """;

        PgnGame game = Assert.Single(PgnReader.ReadString(pgn));
        Assert.Equal("A", game.Tag("White"));
    }

    [Fact]
    public void Every_starter_game_replays_legally()
    {
        string path = Path.Combine(AppContext.BaseDirectory, "starter-games.pgn");
        var games = PgnReader.ReadFile(path).ToList();

        Assert.Equal(50, games.Count);
        foreach (PgnGame game in games)
        {
            string name = $"{game.Tag("White")} - {game.Tag("Black")}, {game.Tag("Date")}";
            Assert.Empty(game.Problems);
            ReplayResult replay = GameReplay.Replay(game);
            Assert.True(replay.IsLegal, $"{name}: {replay.Error}");
            Assert.Equal(game.Tag("Result"), game.Result);
            Assert.NotNull(game.Tag("Description"));

            // A game that ends in checkmate must be scored as a win for the side that mated.
            if (replay.FinalPosition.IsCheckmate)
            {
                string winner = replay.FinalPosition.SideToMove == PieceColor.White ? "0-1" : "1-0";
                Assert.True(winner == game.Result, $"{name}: mate but result {game.Result}");
            }
        }
    }
}
