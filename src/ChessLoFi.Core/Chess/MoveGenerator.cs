// Finds every legal move in a position.
//
// The approach is the simplest one that is correct: list every move the pieces could make
// ("pseudo-legal"), then throw away the ones that leave your own king in check.
// Correctness is checked by the perft tests, which count moves to a fixed depth and compare
// with numbers the chess programming community has verified.

namespace ChessLoFi.Core.Chess;

public static class MoveGenerator
{
    private static readonly (int File, int Rank)[] KnightSteps =
        [(1, 2), (2, 1), (2, -1), (1, -2), (-1, -2), (-2, -1), (-2, 1), (-1, 2)];

    private static readonly (int File, int Rank)[] KingSteps =
        [(1, 0), (1, 1), (0, 1), (-1, 1), (-1, 0), (-1, -1), (0, -1), (1, -1)];

    private static readonly (int File, int Rank)[] RookDirections = [(1, 0), (-1, 0), (0, 1), (0, -1)];

    private static readonly (int File, int Rank)[] BishopDirections = [(1, 1), (1, -1), (-1, 1), (-1, -1)];

    private static readonly PieceType[] PromotionPieces =
        [PieceType.Queen, PieceType.Rook, PieceType.Bishop, PieceType.Knight];

    public static List<Move> LegalMoves(Board board)
    {
        var legal = new List<Move>();
        PieceColor us = board.SideToMove;
        foreach (Move move in PseudoLegalMoves(board))
        {
            if (!board.MakeMove(move).IsInCheck(us))
                legal.Add(move);
        }
        return legal;
    }

    /// <summary>Counts move sequences to the given depth. Used to prove the generator is right.</summary>
    public static long Perft(Board board, int depth)
    {
        if (depth == 0)
            return 1;

        List<Move> moves = LegalMoves(board);
        if (depth == 1)
            return moves.Count;

        long count = 0;
        foreach (Move move in moves)
            count += Perft(board.MakeMove(move), depth - 1);
        return count;
    }

    /// <summary>True if any piece of the given color attacks the square.</summary>
    public static bool IsAttacked(Board board, int square, PieceColor byColor)
    {
        int file = Square.File(square);
        int rank = Square.Rank(square);

        // Pawns attack diagonally forward, so look one rank "behind" the square from their side.
        int pawnRank = byColor == PieceColor.White ? rank - 1 : rank + 1;
        foreach (int df in new[] { -1, 1 })
        {
            if (IsPiece(board, file + df, pawnRank, PieceType.Pawn, byColor))
                return true;
        }

        foreach (var (df, dr) in KnightSteps)
        {
            if (IsPiece(board, file + df, rank + dr, PieceType.Knight, byColor))
                return true;
        }

        foreach (var (df, dr) in KingSteps)
        {
            if (IsPiece(board, file + df, rank + dr, PieceType.King, byColor))
                return true;
        }

        return SlidingAttack(board, file, rank, RookDirections, PieceType.Rook, byColor)
            || SlidingAttack(board, file, rank, BishopDirections, PieceType.Bishop, byColor);
    }

    // ---------------------------------------------------------------- pseudo-legal moves

    private static List<Move> PseudoLegalMoves(Board board)
    {
        var moves = new List<Move>();
        PieceColor us = board.SideToMove;

        for (int from = 0; from < 64; from++)
        {
            if (board[from] is not Piece piece || piece.Color != us)
                continue;

            switch (piece.Type)
            {
                case PieceType.Pawn:
                    AddPawnMoves(board, from, moves);
                    break;
                case PieceType.Knight:
                    AddStepMoves(board, from, KnightSteps, moves);
                    break;
                case PieceType.Bishop:
                    AddSlidingMoves(board, from, BishopDirections, moves);
                    break;
                case PieceType.Rook:
                    AddSlidingMoves(board, from, RookDirections, moves);
                    break;
                case PieceType.Queen:
                    AddSlidingMoves(board, from, RookDirections, moves);
                    AddSlidingMoves(board, from, BishopDirections, moves);
                    break;
                case PieceType.King:
                    AddStepMoves(board, from, KingSteps, moves);
                    AddCastlingMoves(board, from, moves);
                    break;
            }
        }
        return moves;
    }

    private static void AddPawnMoves(Board board, int from, List<Move> moves)
    {
        PieceColor us = board.SideToMove;
        int forward = us == PieceColor.White ? 1 : -1;
        int startRank = us == PieceColor.White ? 1 : 6;
        int lastRank = us == PieceColor.White ? 7 : 0;
        int file = Square.File(from);
        int rank = Square.Rank(from);
        int oneAhead = rank + forward;

        if (!Square.IsOnBoard(file, oneAhead))
            return;

        // Straight ahead, one or two squares, only onto empty squares.
        int to = Square.At(file, oneAhead);
        if (board[to] == null)
        {
            AddPawnMove(from, to, oneAhead == lastRank, moves);

            int twoAhead = rank + 2 * forward;
            if (rank == startRank && board[Square.At(file, twoAhead)] == null)
                moves.Add(new Move(from, Square.At(file, twoAhead), MoveKind.DoublePawnPush));
        }

        // Diagonal captures, including en passant.
        foreach (int df in new[] { -1, 1 })
        {
            if (!Square.IsOnBoard(file + df, oneAhead))
                continue;

            int target = Square.At(file + df, oneAhead);
            if (board[target] is Piece victim && victim.Color != us)
                AddPawnMove(from, target, oneAhead == lastRank, moves);
            else if (target == board.EnPassantSquare)
                moves.Add(new Move(from, target, MoveKind.EnPassant));
        }
    }

    private static void AddPawnMove(int from, int to, bool promotes, List<Move> moves)
    {
        if (!promotes)
        {
            moves.Add(new Move(from, to));
            return;
        }
        foreach (PieceType piece in PromotionPieces)
            moves.Add(new Move(from, to, MoveKind.Normal, piece));
    }

    private static void AddStepMoves(Board board, int from, (int File, int Rank)[] steps, List<Move> moves)
    {
        int file = Square.File(from);
        int rank = Square.Rank(from);
        foreach (var (df, dr) in steps)
        {
            if (!Square.IsOnBoard(file + df, rank + dr))
                continue;
            int to = Square.At(file + df, rank + dr);
            if (board[to] is not Piece target || target.Color != board.SideToMove)
                moves.Add(new Move(from, to));
        }
    }

    private static void AddSlidingMoves(Board board, int from, (int File, int Rank)[] directions, List<Move> moves)
    {
        foreach (var (df, dr) in directions)
        {
            int file = Square.File(from) + df;
            int rank = Square.Rank(from) + dr;
            while (Square.IsOnBoard(file, rank))
            {
                int to = Square.At(file, rank);
                if (board[to] is Piece target)
                {
                    if (target.Color != board.SideToMove)
                        moves.Add(new Move(from, to));
                    break;
                }
                moves.Add(new Move(from, to));
                file += df;
                rank += dr;
            }
        }
    }

    // Castling needs: the right still held, empty squares between king and rook, and the king
    // not in check, not passing through an attacked square, not landing on one.
    private static void AddCastlingMoves(Board board, int from, List<Move> moves)
    {
        PieceColor us = board.SideToMove;
        PieceColor them = us.Opponent();
        int homeRank = us == PieceColor.White ? 0 : 7;
        if (from != Square.At(4, homeRank) || IsAttacked(board, from, them))
            return;

        var kingside = us == PieceColor.White ? CastlingRights.WhiteKingside : CastlingRights.BlackKingside;
        var queenside = us == PieceColor.White ? CastlingRights.WhiteQueenside : CastlingRights.BlackQueenside;

        if (board.Castling.HasFlag(kingside)
            && board[Square.At(7, homeRank)] == new Piece(PieceType.Rook, us)
            && board[Square.At(5, homeRank)] == null
            && board[Square.At(6, homeRank)] == null
            && !IsAttacked(board, Square.At(5, homeRank), them)
            && !IsAttacked(board, Square.At(6, homeRank), them))
        {
            moves.Add(new Move(from, Square.At(6, homeRank), MoveKind.CastleKingside));
        }

        if (board.Castling.HasFlag(queenside)
            && board[Square.At(0, homeRank)] == new Piece(PieceType.Rook, us)
            && board[Square.At(1, homeRank)] == null
            && board[Square.At(2, homeRank)] == null
            && board[Square.At(3, homeRank)] == null
            && !IsAttacked(board, Square.At(3, homeRank), them)
            && !IsAttacked(board, Square.At(2, homeRank), them))
        {
            moves.Add(new Move(from, Square.At(2, homeRank), MoveKind.CastleQueenside));
        }
    }

    // ---------------------------------------------------------------- helpers

    private static bool IsPiece(Board board, int file, int rank, PieceType type, PieceColor color) =>
        Square.IsOnBoard(file, rank) && board[Square.At(file, rank)] == new Piece(type, color);

    // Looks along each direction for the first piece; a rook-like (or bishop-like) piece or a
    // queen of the attacking color there means the square is attacked.
    private static bool SlidingAttack(Board board, int file, int rank, (int File, int Rank)[] directions,
                                      PieceType sliderType, PieceColor byColor)
    {
        foreach (var (df, dr) in directions)
        {
            int f = file + df;
            int r = rank + dr;
            while (Square.IsOnBoard(f, r))
            {
                if (board[Square.At(f, r)] is Piece piece)
                {
                    if (piece.Color == byColor && (piece.Type == sliderType || piece.Type == PieceType.Queen))
                        return true;
                    break;
                }
                f += df;
                r += dr;
            }
        }
        return false;
    }
}
