// Plays a game's moves from the start position (or its FEN tag) to prove every move is legal.
// The result holds every position, so the Stage can step through the game later.

namespace ChessLoFi.Core.Chess;

public class ReplayResult
{
    public required Board StartPosition { get; init; }

    /// <summary>The moves that were played legally, in order.</summary>
    public List<Move> Moves { get; } = new();

    /// <summary>Each move as clean SAN (with + and #), written by us rather than copied from the file.</summary>
    public List<string> SanMoves { get; } = new();

    /// <summary>Position after each move; Positions[0] is the start position.</summary>
    public List<Board> Positions { get; } = new();

    /// <summary>Null if the whole game replayed; otherwise what went wrong.</summary>
    public string? Error { get; set; }

    public bool IsLegal => Error == null;

    public Board FinalPosition => Positions[^1];
}

public static class GameReplay
{
    public static ReplayResult Replay(PgnGame game)
    {
        Board start;
        string? fen = game.Tag("FEN");
        try
        {
            start = fen == null ? Board.Start : Board.FromFen(fen);
        }
        catch (FormatException ex)
        {
            var failed = new ReplayResult { StartPosition = Board.Start, Error = $"Bad FEN tag: {ex.Message}" };
            failed.Positions.Add(Board.Start);
            return failed;
        }

        return Replay(start, game.Moves);
    }

    public static ReplayResult Replay(Board start, IEnumerable<string> sanMoves)
    {
        var result = new ReplayResult { StartPosition = start };
        result.Positions.Add(start);
        Board board = start;
        int index = 0;

        foreach (string san in sanMoves)
        {
            Move move;
            try
            {
                move = San.Parse(board, san);
            }
            catch (FormatException ex)
            {
                result.Error = $"Move {MoveLabel(board, index)}: {ex.Message}";
                return result;
            }

            result.SanMoves.Add(San.ToSan(board, move));
            result.Moves.Add(move);
            board = board.MakeMove(move);
            result.Positions.Add(board);
            index++;
        }

        return result;
    }

    // "23." for White's 23rd move, "23..." for Black's.
    private static string MoveLabel(Board board, int index) =>
        board.SideToMove == PieceColor.White ? $"{board.FullmoveNumber}." : $"{board.FullmoveNumber}...";
}
