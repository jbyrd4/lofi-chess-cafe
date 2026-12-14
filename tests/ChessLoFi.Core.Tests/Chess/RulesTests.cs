using ChessLoFi.Core.Chess;

namespace ChessLoFi.Core.Tests.Chess;

// The special rules, each checked on a small hand-made position.
public class RulesTests
{
    private static Board Play(Board board, params string[] sanMoves)
    {
        foreach (string san in sanMoves)
            board = board.MakeMove(San.Parse(board, san));
        return board;
    }

    [Fact]
    public void Fen_round_trips()
    {
        string fen = "r3k2r/p1ppqpb1/bn2pnp1/3PN3/1p2P3/2N2Q1p/PPPBBPPP/R3K2R w KQkq - 0 1";
        Assert.Equal(fen, Board.FromFen(fen).ToFen());
        Assert.Equal(Board.StartFen, Board.Start.ToFen());
    }

    [Fact]
    public void Kingside_castling_moves_king_and_rook()
    {
        var board = Play(Board.Start, "e4", "e5", "Nf3", "Nc6", "Bc4", "Bc5", "O-O");
        Assert.Equal(new Piece(PieceType.King, PieceColor.White), board["g1"]);
        Assert.Equal(new Piece(PieceType.Rook, PieceColor.White), board["f1"]);
        Assert.Null(board["h1"]);
        Assert.Equal(CastlingRights.BlackKingside | CastlingRights.BlackQueenside, board.Castling);
    }

    [Fact]
    public void Queenside_castling_moves_king_and_rook()
    {
        var board = Board.FromFen("r3k3/8/8/8/8/8/8/4K3 b q - 0 1");
        board = Play(board, "O-O-O");
        Assert.Equal(new Piece(PieceType.King, PieceColor.Black), board["c8"]);
        Assert.Equal(new Piece(PieceType.Rook, PieceColor.Black), board["d8"]);
    }

    [Fact]
    public void Cannot_castle_through_an_attacked_square()
    {
        // The black rook on f8 covers f1.
        var board = Board.FromFen("5r2/8/8/8/8/8/8/4K2R w K - 0 1");
        Assert.Throws<FormatException>(() => San.Parse(board, "O-O"));
    }

    [Fact]
    public void Cannot_castle_out_of_check()
    {
        var board = Board.FromFen("4r3/8/8/8/8/8/8/R3K2R w KQ - 0 1");
        Assert.DoesNotContain(MoveGenerator.LegalMoves(board), m => m.IsCastle);
    }

    [Fact]
    public void Moving_a_rook_loses_that_castling_right()
    {
        var board = Play(Board.FromFen("r3k2r/8/8/8/8/8/8/R3K2R w KQkq - 0 1"), "Rb1");
        Assert.Equal(CastlingRights.WhiteKingside | CastlingRights.BlackKingside | CastlingRights.BlackQueenside, board.Castling);
    }

    [Fact]
    public void En_passant_removes_the_passed_pawn()
    {
        var board = Play(Board.Start, "e4", "a6", "e5", "d5");
        Assert.Equal(Square.Parse("d6"), board.EnPassantSquare);

        Move move = San.Parse(board, "exd6");
        Assert.Equal(MoveKind.EnPassant, move.Kind);
        board = board.MakeMove(move);

        Assert.Null(board["d5"]);
        Assert.Equal(new Piece(PieceType.Pawn, PieceColor.White), board["d6"]);
    }

    [Fact]
    public void En_passant_is_only_allowed_right_away()
    {
        var board = Play(Board.Start, "e4", "a6", "e5", "d5", "Nf3", "a5");
        Assert.Throws<FormatException>(() => San.Parse(board, "exd6"));
    }

    [Fact]
    public void En_passant_that_exposes_the_king_is_illegal()
    {
        // Capturing on d6 would open the 5th rank between the black rook and the white king.
        var board = Board.FromFen("8/8/8/K2pP2r/8/8/8/7k w - d6 0 1");
        Assert.DoesNotContain(MoveGenerator.LegalMoves(board), m => m.Kind == MoveKind.EnPassant);
    }

    [Theory]
    [InlineData("e8=Q", PieceType.Queen)]
    [InlineData("e8=N", PieceType.Knight)]
    [InlineData("e8R", PieceType.Rook)]
    [InlineData("e8", PieceType.Queen)]
    public void Promotion(string san, PieceType expected)
    {
        var board = Board.FromFen("7k/4P3/8/8/8/8/8/K7 w - - 0 1");
        board = Play(board, san);
        Assert.Equal(new Piece(expected, PieceColor.White), board["e8"]);
    }

    [Fact]
    public void Promotion_by_capture_writes_file_x_square_equals_piece()
    {
        var board = Board.FromFen("3r3k/4P3/8/8/8/8/8/K7 w - - 0 1");
        Move move = San.Parse(board, "exd8=Q+");
        Assert.Equal("exd8=Q+", San.ToSan(board, move));
    }

    [Fact]
    public void Check_is_detected()
    {
        var board = Play(Board.Start, "e4", "f5", "Qh5");
        Assert.True(board.IsCheck);
        Assert.False(board.IsCheckmate);
    }

    [Fact]
    public void Fools_mate_is_checkmate()
    {
        var board = Play(Board.Start, "f3", "e5", "g4", "Qh4#");
        Assert.True(board.IsCheckmate);
        Assert.Empty(MoveGenerator.LegalMoves(board));
    }

    [Fact]
    public void Stalemate_is_not_checkmate()
    {
        var board = Board.FromFen("7k/5Q2/6K1/8/8/8/8/8 b - - 0 1");
        Assert.True(board.IsStalemate);
        Assert.False(board.IsCheckmate);
    }

    [Fact]
    public void Pinned_piece_cannot_move()
    {
        // The knight on e2 is pinned to the king by the rook on e8.
        var board = Board.FromFen("4r2k/8/8/8/8/8/4N3/4K3 w - - 0 1");
        Assert.DoesNotContain(MoveGenerator.LegalMoves(board), m => m.From == Square.Parse("e2"));
    }
}
