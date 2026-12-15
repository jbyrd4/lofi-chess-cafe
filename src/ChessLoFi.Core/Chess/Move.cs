// One move: where a piece goes from and to, plus what is special about it.

namespace ChessLoFi.Core.Chess;

public enum MoveKind
{
    Normal,
    DoublePawnPush,
    EnPassant,
    CastleKingside,
    CastleQueenside,
}

public readonly record struct Move(int From, int To, MoveKind Kind = MoveKind.Normal, PieceType? Promotion = null)
{
    public bool IsCastle => Kind is MoveKind.CastleKingside or MoveKind.CastleQueenside;

    /// <summary>Long algebraic form such as "e2e4" or "e7e8q", handy in logs and tests.</summary>
    public override string ToString()
    {
        string promotion = Promotion switch
        {
            PieceType.Queen => "q",
            PieceType.Rook => "r",
            PieceType.Bishop => "b",
            PieceType.Knight => "n",
            _ => "",
        };
        return Square.Name(From) + Square.Name(To) + promotion;
    }
}
