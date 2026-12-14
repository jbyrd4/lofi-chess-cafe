// Standard Algebraic Notation (SAN): "e4", "Nf3", "exd5", "O-O", "e8=Q+", "Qxf7#".
//
// ToSan writes a move the way books and PGN files do. Parse reads one back, and is lenient
// about the variations found in real PGN files: "0-0" for castling, "e8Q" without "=",
// extra disambiguation ("Ngf3" when "Nf3" would do), "e.p." suffixes, and "!"/"?" marks.

using System.Text.RegularExpressions;

namespace ChessLoFi.Core.Chess;

public static partial class San
{
    // ---------------------------------------------------------------- writing

    public static string ToSan(Board board, Move move)
    {
        string san = ToSanWithoutCheck(board, move);

        Board after = board.MakeMove(move);
        if (after.IsCheckmate)
            return san + "#";
        if (after.IsCheck)
            return san + "+";
        return san;
    }

    private static string ToSanWithoutCheck(Board board, Move move)
    {
        if (move.Kind == MoveKind.CastleKingside)
            return "O-O";
        if (move.Kind == MoveKind.CastleQueenside)
            return "O-O-O";

        Piece piece = board[move.From] ?? throw new ArgumentException($"No piece on {Square.Name(move.From)}");
        bool isCapture = board[move.To] != null || move.Kind == MoveKind.EnPassant;
        string destination = Square.Name(move.To);

        if (piece.Type == PieceType.Pawn)
        {
            string pawnMove = isCapture ? $"{(char)('a' + Square.File(move.From))}x{destination}" : destination;
            return move.Promotion is PieceType promotion ? $"{pawnMove}={Letter(promotion)}" : pawnMove;
        }

        return $"{Letter(piece.Type)}{Disambiguation(board, move, piece)}{(isCapture ? "x" : "")}{destination}";
    }

    // When two pieces of the same kind can reach the same square, add the file of the moving
    // piece if that is enough, else its rank, else both ("Nbd2", "R1e2", "Qh4e1").
    private static string Disambiguation(Board board, Move move, Piece piece)
    {
        List<int> others = MoveGenerator.LegalMoves(board)
            .Where(m => m.To == move.To && m.From != move.From && board[m.From] == piece)
            .Select(m => m.From)
            .ToList();

        if (others.Count == 0)
            return "";

        string fromName = Square.Name(move.From);
        bool fileIsUnique = others.All(sq => Square.File(sq) != Square.File(move.From));
        if (fileIsUnique)
            return fromName[..1];

        bool rankIsUnique = others.All(sq => Square.Rank(sq) != Square.Rank(move.From));
        if (rankIsUnique)
            return fromName[1..];

        return fromName;
    }

    public static char Letter(PieceType type) => type switch
    {
        PieceType.Knight => 'N',
        PieceType.Bishop => 'B',
        PieceType.Rook => 'R',
        PieceType.Queen => 'Q',
        PieceType.King => 'K',
        _ => 'P',
    };

    /// <summary>"Nf3" becomes "♘f3" for figurine notation. Pawn moves and castling are unchanged.</summary>
    public static string ToFigurine(string san)
    {
        if (san.Length == 0)
            return san;
        string? figurine = san[0] switch
        {
            'K' => "♔",
            'Q' => "♕",
            'R' => "♖",
            'B' => "♗",
            'N' => "♘",
            _ => null,
        };
        string result = figurine == null ? san : figurine + san[1..];

        // Promotions: "e8=Q" -> "e8=♕"
        int equals = result.IndexOf('=');
        if (equals >= 0 && equals + 1 < result.Length)
            result = result[..(equals + 1)] + ToFigurine(result[(equals + 1)..]);
        return result;
    }

    // ---------------------------------------------------------------- reading

    // Piece letter, optional from-file, optional from-rank, optional "x", destination, optional promotion.
    [GeneratedRegex("^(?<piece>[NBRQK])?(?<file>[a-h])?(?<rank>[1-8])?x?(?<to>[a-h][1-8])(=?(?<promo>[NBRQ]))?$")]
    private static partial Regex SanPattern();

    /// <summary>Finds the legal move that a SAN string describes.</summary>
    /// <exception cref="FormatException">The text is not a legal move in this position, or is ambiguous.</exception>
    public static Move Parse(Board board, string san)
    {
        string text = Clean(san);
        List<Move> legal = MoveGenerator.LegalMoves(board);

        if (text is "O-O" or "O-O-O")
        {
            MoveKind kind = text == "O-O" ? MoveKind.CastleKingside : MoveKind.CastleQueenside;
            foreach (Move move in legal)
            {
                if (move.Kind == kind)
                    return move;
            }
            throw new FormatException($"Castling \"{san}\" is not legal here");
        }

        Match match = SanPattern().Match(text);
        if (!match.Success)
            throw new FormatException($"\"{san}\" is not a move");

        PieceType pieceType = match.Groups["piece"].Success ? FromLetter(match.Groups["piece"].Value[0]) : PieceType.Pawn;
        int? fromFile = match.Groups["file"].Success ? match.Groups["file"].Value[0] - 'a' : null;
        int? fromRank = match.Groups["rank"].Success ? match.Groups["rank"].Value[0] - '1' : null;
        int to = Square.Parse(match.Groups["to"].Value)!.Value;
        PieceType? promotion = match.Groups["promo"].Success ? FromLetter(match.Groups["promo"].Value[0]) : null;

        // A pawn reaching the last rank with no piece named is taken as a queen, as many old PGN files assume.
        if (pieceType == PieceType.Pawn && promotion == null && (Square.Rank(to) == 7 || Square.Rank(to) == 0))
            promotion = PieceType.Queen;

        var candidates = legal.Where(m =>
                m.To == to
                && board[m.From]?.Type == pieceType
                && m.Promotion == promotion
                && !m.IsCastle
                && (fromFile == null || Square.File(m.From) == fromFile)
                && (fromRank == null || Square.Rank(m.From) == fromRank))
            .ToList();

        return candidates.Count switch
        {
            1 => candidates[0],
            0 => throw new FormatException($"\"{san}\" is not legal here"),
            _ => throw new FormatException($"\"{san}\" is ambiguous here"),
        };
    }

    /// <summary>Removes check marks, annotation marks and "e.p.", and normalizes castling.</summary>
    public static string Clean(string san)
    {
        string text = san.Trim().Replace("e.p.", "").Replace("ep", "").Trim();
        text = text.TrimEnd('+', '#', '!', '?');
        return text.Replace('0', 'O');
    }

    private static PieceType FromLetter(char letter) => letter switch
    {
        'N' => PieceType.Knight,
        'B' => PieceType.Bishop,
        'R' => PieceType.Rook,
        'Q' => PieceType.Queen,
        'K' => PieceType.King,
        _ => PieceType.Pawn,
    };
}
