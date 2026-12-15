// A chess position: where the pieces are, whose turn it is, castling rights and en passant.
//
// A Board never changes once made. MakeMove returns a new Board, which keeps the code easy
// to follow (no undo logic) and is plenty fast for replaying games.

using System.Text;

namespace ChessLoFi.Core.Chess;

[Flags]
public enum CastlingRights
{
    None = 0,
    WhiteKingside = 1,
    WhiteQueenside = 2,
    BlackKingside = 4,
    BlackQueenside = 8,
    All = WhiteKingside | WhiteQueenside | BlackKingside | BlackQueenside,
}

public sealed class Board
{
    public const string StartFen = "rnbqkbnr/pppppppp/8/8/8/8/PPPPPPPP/RNBQKBNR w KQkq - 0 1";

    private readonly Piece?[] squares;

    private Board(Piece?[] squares, PieceColor sideToMove, CastlingRights castling, int? enPassantSquare,
                  int halfmoveClock, int fullmoveNumber)
    {
        this.squares = squares;
        SideToMove = sideToMove;
        Castling = castling;
        EnPassantSquare = enPassantSquare;
        HalfmoveClock = halfmoveClock;
        FullmoveNumber = fullmoveNumber;
    }

    public static Board Start { get; } = FromFen(StartFen);

    public PieceColor SideToMove { get; }
    public CastlingRights Castling { get; }

    /// <summary>The square a pawn just skipped over with a double step, if any.</summary>
    public int? EnPassantSquare { get; }

    /// <summary>Half-moves since the last capture or pawn move (for the 50-move rule).</summary>
    public int HalfmoveClock { get; }

    public int FullmoveNumber { get; }

    public Piece? this[int square] => squares[square];

    public Piece? this[string squareName] =>
        squares[Square.Parse(squareName) ?? throw new ArgumentException($"Not a square: {squareName}")];

    // ---------------------------------------------------------------- FEN

    /// <summary>Reads a position in FEN, the standard one-line position format.</summary>
    public static Board FromFen(string fen)
    {
        string[] parts = fen.Trim().Split(' ', StringSplitOptions.RemoveEmptyEntries);
        if (parts.Length < 4)
            throw new FormatException($"FEN needs at least 4 fields: \"{fen}\"");

        var squares = new Piece?[64];
        string[] ranks = parts[0].Split('/');
        if (ranks.Length != 8)
            throw new FormatException($"FEN board needs 8 ranks: \"{fen}\"");

        for (int i = 0; i < 8; i++)
        {
            int rank = 7 - i; // FEN lists rank 8 first
            int file = 0;
            foreach (char c in ranks[i])
            {
                if (char.IsDigit(c))
                {
                    file += c - '0';
                    continue;
                }
                Piece piece = Piece.FromFenLetter(c) ?? throw new FormatException($"Bad piece '{c}' in FEN \"{fen}\"");
                if (file > 7)
                    throw new FormatException($"Too many squares on a rank in FEN \"{fen}\"");
                squares[Square.At(file, rank)] = piece;
                file++;
            }
            if (file != 8)
                throw new FormatException($"Rank {rank + 1} does not have 8 squares in FEN \"{fen}\"");
        }

        PieceColor side = parts[1] switch
        {
            "w" => PieceColor.White,
            "b" => PieceColor.Black,
            _ => throw new FormatException($"Side to move must be w or b in FEN \"{fen}\""),
        };

        var castling = CastlingRights.None;
        foreach (char c in parts[2])
        {
            castling |= c switch
            {
                'K' => CastlingRights.WhiteKingside,
                'Q' => CastlingRights.WhiteQueenside,
                'k' => CastlingRights.BlackKingside,
                'q' => CastlingRights.BlackQueenside,
                '-' => CastlingRights.None,
                _ => throw new FormatException($"Bad castling letter '{c}' in FEN \"{fen}\""),
            };
        }

        int? enPassant = parts[3] == "-" ? null : Square.Parse(parts[3]);
        int halfmove = parts.Length > 4 && int.TryParse(parts[4], out int h) ? h : 0;
        int fullmove = parts.Length > 5 && int.TryParse(parts[5], out int f) ? f : 1;

        return new Board(squares, side, castling, enPassant, halfmove, fullmove);
    }

    public string ToFen()
    {
        var fen = new StringBuilder();
        for (int rank = 7; rank >= 0; rank--)
        {
            int empty = 0;
            for (int file = 0; file < 8; file++)
            {
                Piece? piece = squares[Square.At(file, rank)];
                if (piece == null)
                {
                    empty++;
                    continue;
                }
                if (empty > 0)
                    fen.Append(empty);
                empty = 0;
                fen.Append(piece.Value.FenLetter);
            }
            if (empty > 0)
                fen.Append(empty);
            if (rank > 0)
                fen.Append('/');
        }

        fen.Append(SideToMove == PieceColor.White ? " w " : " b ");

        string castling = "";
        if (Castling.HasFlag(CastlingRights.WhiteKingside)) castling += "K";
        if (Castling.HasFlag(CastlingRights.WhiteQueenside)) castling += "Q";
        if (Castling.HasFlag(CastlingRights.BlackKingside)) castling += "k";
        if (Castling.HasFlag(CastlingRights.BlackQueenside)) castling += "q";
        fen.Append(castling.Length > 0 ? castling : "-");

        fen.Append(' ').Append(EnPassantSquare == null ? "-" : Square.Name(EnPassantSquare.Value));
        fen.Append(' ').Append(HalfmoveClock).Append(' ').Append(FullmoveNumber);
        return fen.ToString();
    }

    // ---------------------------------------------------------------- making moves

    /// <summary>
    /// Plays a move and returns the new position. The move is assumed to come from
    /// MoveGenerator (or SanParser), so it is not checked for legality here.
    /// </summary>
    public Board MakeMove(Move move)
    {
        var next = (Piece?[])squares.Clone();
        Piece moving = squares[move.From] ?? throw new InvalidOperationException($"No piece on {Square.Name(move.From)}");
        bool isCapture = squares[move.To] != null || move.Kind == MoveKind.EnPassant;

        next[move.From] = null;
        next[move.To] = move.Promotion is PieceType promotion ? new Piece(promotion, moving.Color) : moving;

        if (move.Kind == MoveKind.EnPassant)
        {
            // The captured pawn sits beside the moving pawn, not on the destination square.
            int capturedPawn = Square.At(Square.File(move.To), Square.Rank(move.From));
            next[capturedPawn] = null;
        }
        else if (move.Kind == MoveKind.CastleKingside)
        {
            int rank = Square.Rank(move.From);
            next[Square.At(5, rank)] = next[Square.At(7, rank)];
            next[Square.At(7, rank)] = null;
        }
        else if (move.Kind == MoveKind.CastleQueenside)
        {
            int rank = Square.Rank(move.From);
            next[Square.At(3, rank)] = next[Square.At(0, rank)];
            next[Square.At(0, rank)] = null;
        }

        int? enPassant = move.Kind == MoveKind.DoublePawnPush ? (move.From + move.To) / 2 : null;
        int halfmove = moving.Type == PieceType.Pawn || isCapture ? 0 : HalfmoveClock + 1;
        int fullmove = SideToMove == PieceColor.Black ? FullmoveNumber + 1 : FullmoveNumber;

        return new Board(next, SideToMove.Opponent(), UpdatedCastling(move), enPassant, halfmove, fullmove);
    }

    // A king move loses both castling rights; a rook leaving (or being captured on) its
    // corner loses that side's right.
    private CastlingRights UpdatedCastling(Move move)
    {
        CastlingRights rights = Castling;
        foreach (int square in new[] { move.From, move.To })
        {
            rights &= square switch
            {
                4 => ~(CastlingRights.WhiteKingside | CastlingRights.WhiteQueenside),  // e1
                60 => ~(CastlingRights.BlackKingside | CastlingRights.BlackQueenside), // e8
                0 => ~CastlingRights.WhiteQueenside,   // a1
                7 => ~CastlingRights.WhiteKingside,    // h1
                56 => ~CastlingRights.BlackQueenside,  // a8
                63 => ~CastlingRights.BlackKingside,   // h8
                _ => CastlingRights.All,
            };
        }
        return rights;
    }

    // ---------------------------------------------------------------- check and game end

    public int? KingSquare(PieceColor color)
    {
        for (int square = 0; square < 64; square++)
        {
            if (squares[square] is { Type: PieceType.King } piece && piece.Color == color)
                return square;
        }
        return null;
    }

    public bool IsInCheck(PieceColor color)
    {
        int? king = KingSquare(color);
        return king != null && MoveGenerator.IsAttacked(this, king.Value, color.Opponent());
    }

    /// <summary>True if the side to move is in check.</summary>
    public bool IsCheck => IsInCheck(SideToMove);

    public bool IsCheckmate => IsCheck && MoveGenerator.LegalMoves(this).Count == 0;

    public bool IsStalemate => !IsCheck && MoveGenerator.LegalMoves(this).Count == 0;
}
