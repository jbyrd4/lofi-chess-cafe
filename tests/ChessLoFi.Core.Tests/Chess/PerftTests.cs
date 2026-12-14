using ChessLoFi.Core.Chess;

namespace ChessLoFi.Core.Tests.Chess;

// Perft counts every legal move sequence to a fixed depth. These positions and counts are the
// standard ones from the Chess Programming Wiki ("Perft Results"); a single rule mistake
// (castling through check, en passant pins, promotions) changes the numbers.
public class PerftTests
{
    [Theory]
    [InlineData(1, 20)]
    [InlineData(2, 400)]
    [InlineData(3, 8_902)]
    [InlineData(4, 197_281)]
    public void Start_position(int depth, long expected)
    {
        Assert.Equal(expected, MoveGenerator.Perft(Board.Start, depth));
    }

    // "Kiwipete": castling, en passant, promotions and pins all at once.
    [Theory]
    [InlineData(1, 48)]
    [InlineData(2, 2_039)]
    [InlineData(3, 97_862)]
    public void Kiwipete(int depth, long expected)
    {
        var board = Board.FromFen("r3k2r/p1ppqpb1/bn2pnp1/3PN3/1p2P3/2N2Q1p/PPPBBPPP/R3K2R w KQkq - 0 1");
        Assert.Equal(expected, MoveGenerator.Perft(board, depth));
    }

    // Rook endgame full of discovered checks and en passant pins.
    [Theory]
    [InlineData(1, 14)]
    [InlineData(2, 191)]
    [InlineData(3, 2_812)]
    [InlineData(4, 43_238)]
    public void Position3(int depth, long expected)
    {
        var board = Board.FromFen("8/2p5/3p4/KP5r/1R3p1k/8/4P1P1/8 w - - 0 1");
        Assert.Equal(expected, MoveGenerator.Perft(board, depth));
    }

    [Theory]
    [InlineData(1, 6)]
    [InlineData(2, 264)]
    [InlineData(3, 9_467)]
    public void Position4_promotions_and_checks(int depth, long expected)
    {
        var board = Board.FromFen("r3k2r/Pppp1ppp/1b3nbN/nP6/BBP1P3/q4N2/Pp1P2PP/R2Q1RK1 w kq - 0 1");
        Assert.Equal(expected, MoveGenerator.Perft(board, depth));
    }

    [Theory]
    [InlineData(1, 44)]
    [InlineData(2, 1_486)]
    [InlineData(3, 62_379)]
    public void Position5(int depth, long expected)
    {
        var board = Board.FromFen("rnbq1k1r/pp1Pbppp/2p5/8/2B5/8/PPP1NnPP/RNBQK2R w KQ - 1 8");
        Assert.Equal(expected, MoveGenerator.Perft(board, depth));
    }
}
