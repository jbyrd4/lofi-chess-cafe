using ChessLoFi.Core.Chess;

namespace ChessLoFi.Core.Tests.Chess;

public class SanTests
{
    [Theory]
    [InlineData("e4")]
    [InlineData("Nf3")]
    public void Writes_what_it_reads(string san)
    {
        var board = Board.FromFen("rnbqkbnr/pppppppp/8/8/8/8/PPPPPPPP/RNBQK1NR w KQkq - 0 1");
        Assert.Equal(san, San.ToSan(board, San.Parse(board, san)));
    }

    [Fact]
    public void Disambiguates_by_file_then_rank_then_both()
    {
        // Knights on b1 and f3 can both reach d2.
        var knights = Board.FromFen("4k3/8/8/8/8/5N2/8/1N2K3 w - - 0 1");
        Assert.Equal("Nbd2", San.ToSan(knights, San.Parse(knights, "Nbd2")));

        // Rooks on a1 and a5 share a file, so use the rank.
        var rooks = Board.FromFen("4k3/8/8/R7/8/8/8/R3K3 w - - 0 1");
        Assert.Equal("R1a3", San.ToSan(rooks, San.Parse(rooks, "R1a3")));

        // Three queens: file and rank both needed for h4 -> e1.
        var queens = Board.FromFen("2k5/8/8/8/4Q2Q/8/8/K6Q w - - 0 1");
        Assert.Equal("Qh4e1", San.ToSan(queens, San.Parse(queens, "Qh4e1")));
    }

    [Fact]
    public void Ambiguous_move_is_rejected()
    {
        var board = Board.FromFen("4k3/8/8/8/8/5N2/8/1N2K3 w - - 0 1");
        Assert.Throws<FormatException>(() => San.Parse(board, "Nd2"));
    }

    [Fact]
    public void Writes_and_reads_castling()
    {
        var board = Board.FromFen("r3k2r/8/8/8/8/8/8/R3K2R w KQkq - 0 1");
        Assert.Equal("O-O", San.ToSan(board, San.Parse(board, "O-O")));
        Assert.Equal("O-O-O", San.ToSan(board, San.Parse(board, "0-0-0")));
    }

    [Theory]
    [InlineData("Ng1f3")]
    [InlineData("Ngf3")]
    [InlineData("Nf3!?")]
    [InlineData("Nf3+")]
    public void Accepts_common_variations(string san)
    {
        var board = Board.FromFen("rnbqkbnr/pppppppp/8/8/8/8/PPPPPPPP/RNBQK1NR w KQkq - 0 1");
        San.Parse(board, san);
    }

    [Fact]
    public void Illegal_move_is_rejected()
    {
        Assert.Throws<FormatException>(() => San.Parse(Board.Start, "e5"));
        Assert.Throws<FormatException>(() => San.Parse(Board.Start, "Ke2"));
        Assert.Throws<FormatException>(() => San.Parse(Board.Start, "hello"));
    }

    [Theory]
    [InlineData("Nf3", "♘f3")]
    [InlineData("Qxd5+", "♕xd5+")]
    [InlineData("e8=Q", "e8=♕")]
    [InlineData("O-O", "O-O")]
    [InlineData("exd5", "exd5")]
    public void Figurine_notation(string san, string expected)
    {
        Assert.Equal(expected, San.ToFigurine(san));
    }
}
