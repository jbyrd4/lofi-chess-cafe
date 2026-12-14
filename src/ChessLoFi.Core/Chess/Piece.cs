// Pieces, colors and square names.
//
// Squares are numbered 0 to 63: a1 = 0, b1 = 1, ... h1 = 7, a2 = 8, ... h8 = 63.
// So file = square % 8 and rank = square / 8 (both counted from 0).

namespace ChessLoFi.Core.Chess;

public enum PieceColor
{
    White,
    Black,
}

public enum PieceType
{
    Pawn,
    Knight,
    Bishop,
    Rook,
    Queen,
    King,
}

public readonly record struct Piece(PieceType Type, PieceColor Color)
{
    /// <summary>FEN letter: uppercase for White (K, Q, R, B, N, P), lowercase for Black.</summary>
    public char FenLetter
    {
        get
        {
            char letter = Type switch
            {
                PieceType.Pawn => 'p',
                PieceType.Knight => 'n',
                PieceType.Bishop => 'b',
                PieceType.Rook => 'r',
                PieceType.Queen => 'q',
                _ => 'k',
            };
            return Color == PieceColor.White ? char.ToUpperInvariant(letter) : letter;
        }
    }

    public static Piece? FromFenLetter(char letter)
    {
        PieceColor color = char.IsUpper(letter) ? PieceColor.White : PieceColor.Black;
        PieceType? type = char.ToLowerInvariant(letter) switch
        {
            'p' => PieceType.Pawn,
            'n' => PieceType.Knight,
            'b' => PieceType.Bishop,
            'r' => PieceType.Rook,
            'q' => PieceType.Queen,
            'k' => PieceType.King,
            _ => null,
        };
        return type == null ? null : new Piece(type.Value, color);
    }
}

public static class PieceColorExtensions
{
    public static PieceColor Opponent(this PieceColor color) =>
        color == PieceColor.White ? PieceColor.Black : PieceColor.White;
}

public static class Square
{
    public static int File(int square) => square % 8;

    public static int Rank(int square) => square / 8;

    public static int At(int file, int rank) => rank * 8 + file;

    public static bool IsOnBoard(int file, int rank) => file is >= 0 and < 8 && rank is >= 0 and < 8;

    /// <summary>"e4" for square 28.</summary>
    public static string Name(int square) => $"{(char)('a' + File(square))}{Rank(square) + 1}";

    /// <summary>28 for "e4", or null if the text is not a square name.</summary>
    public static int? Parse(string name)
    {
        if (name.Length != 2)
            return null;
        int file = name[0] - 'a';
        int rank = name[1] - '1';
        return IsOnBoard(file, rank) ? At(file, rank) : null;
    }
}
