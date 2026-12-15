// Which pieces slide for a move. Usually one; for castling the rook slides too.

using ChessLoFi.Core.Chess;

namespace ChessLoFi.Core.Playback;

public readonly record struct SlidingPiece(Piece Piece, int From, int To);

public static class MoveAnimation
{
    public static List<SlidingPiece> For(Board before, Move move)
    {
        Piece moving = before[move.From] ?? throw new ArgumentException($"No piece on {Square.Name(move.From)}");
        var pieces = new List<SlidingPiece> { new(moving, move.From, move.To) };

        int rank = Square.Rank(move.From);
        if (move.Kind == MoveKind.CastleKingside)
            pieces.Add(new SlidingPiece(new Piece(PieceType.Rook, moving.Color), Square.At(7, rank), Square.At(5, rank)));
        else if (move.Kind == MoveKind.CastleQueenside)
            pieces.Add(new SlidingPiece(new Piece(PieceType.Rook, moving.Color), Square.At(0, rank), Square.At(3, rank)));

        return pieces;
    }

    /// <summary>Eases in and out, so a slide starts and stops gently instead of jerking.</summary>
    public static double Ease(double progress)
    {
        double t = Math.Clamp(progress, 0, 1);
        return t * t * (3 - 2 * t);
    }
}
