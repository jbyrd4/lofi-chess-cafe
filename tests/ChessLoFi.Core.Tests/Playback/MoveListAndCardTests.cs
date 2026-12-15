using ChessLoFi.Core.Audio;
using ChessLoFi.Core.Chess;
using ChessLoFi.Core.Playback;
using ChessLoFi.Core.Settings;

namespace ChessLoFi.Core.Tests.Playback;

public class MoveListAndCardTests
{
    [Fact]
    public void Two_columns_with_ply_numbers()
    {
        var rows = MoveListRows.Build(Board.Start, ["e4", "e5", "Nf3"], Notation.Letters);

        Assert.Equal(2, rows.Count);
        Assert.Equal(new MoveListRow(1, "e4", "e5", 1, 2), rows[0]);
        Assert.Equal(new MoveListRow(2, "Nf3", "", 3, null), rows[1]);
    }

    [Fact]
    public void Figurines_replace_piece_letters()
    {
        var rows = MoveListRows.Build(Board.Start, ["Nf3", "Nf6"], Notation.Figurines);
        Assert.Equal("♘f3", rows[0].White);
        Assert.Equal("♘f6", rows[0].Black);
    }

    [Fact]
    public void Game_starting_with_black_to_move()
    {
        var start = Board.FromFen("4k3/8/8/8/8/8/4P3/4K3 b - - 0 12");
        var rows = MoveListRows.Build(start, ["Kd7", "e4"], Notation.Letters);

        Assert.Equal(new MoveListRow(12, "…", "Kd7", null, 1), rows[0]);
        Assert.Equal(new MoveListRow(13, "e4", "", 2, null), rows[1]);
    }

    [Fact]
    public void Castling_slides_king_and_rook()
    {
        var board = Board.FromFen("4k3/8/8/8/8/8/8/R3K2R w KQ - 0 1");
        var pieces = MoveAnimation.For(board, San.Parse(board, "O-O-O"));

        Assert.Equal(2, pieces.Count);
        Assert.Equal(new SlidingPiece(new Piece(PieceType.Rook, PieceColor.White), 0, 3), pieces[1]);
    }

    [Fact]
    public void Card_text_reads_naturally()
    {
        var info = new GameInfo
        {
            White = "Anderssen, Adolf",
            Black = "Kieseritzky, Lionel",
            BlackElo = 2300,
            Event = "London",
            Site = "London ENG",
            Date = new PartialDate(1851, 6, 21),
            Result = "1-0",
        };

        GameCardText card = GameCardText.Build(info);

        Assert.Equal("Adolf Anderssen", card.White);
        Assert.Equal("Lionel Kieseritzky (2300)", card.Black);
        Assert.Equal("London  ·  London ENG  ·  21 June 1851", card.EventLine);
        Assert.Equal("1–0  ·  White wins", card.ResultLine);
    }

    [Theory]
    [InlineData("Deep Blue", "Deep Blue")]
    [InlineData("Legall de Kermeur, Francois Antoine", "Francois Antoine Legall de Kermeur")]
    [InlineData("Saint Brie", "Saint Brie")]
    public void Display_names(string pgn, string expected)
    {
        Assert.Equal(expected, GameCardText.DisplayName(pgn));
    }

    [Fact]
    public void Click_sound_is_a_valid_short_wav()
    {
        byte[] wav = MoveClick.CreateWav(0.5);

        Assert.Equal("RIFF", System.Text.Encoding.ASCII.GetString(wav, 0, 4));
        Assert.Equal("WAVE", System.Text.Encoding.ASCII.GetString(wav, 8, 4));
        Assert.Equal(44 + 44100 * 45 / 1000 * 2, wav.Length);
        Assert.Equal(wav, MoveClick.CreateWav(0.5)); // the same click every time
    }
}
