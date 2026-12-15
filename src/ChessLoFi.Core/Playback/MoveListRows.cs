// The two-column move list: "1. e4  e5", "2. Nf3  Nc6", ...
// Handles games that start with Black to move (the first row shows "…" for White).

using ChessLoFi.Core.Chess;
using ChessLoFi.Core.Settings;

namespace ChessLoFi.Core.Playback;

public record MoveListRow(int Number, string White, string Black, int? WhitePly, int? BlackPly);

public static class MoveListRows
{
    /// <param name="sanMoves">Moves in SAN, as GameReplay writes them.</param>
    /// <returns>Rows; WhitePly/BlackPly are 1-based ply numbers so the Stage can find the current move.</returns>
    public static List<MoveListRow> Build(Board start, IReadOnlyList<string> sanMoves, Notation notation)
    {
        var rows = new List<MoveListRow>();
        int number = start.FullmoveNumber;
        int index = 0;

        if (start.SideToMove == PieceColor.Black && sanMoves.Count > 0)
        {
            rows.Add(new MoveListRow(number, "…", Show(sanMoves[0], notation), null, 1));
            index = 1;
            number++;
        }

        for (; index < sanMoves.Count; index += 2)
        {
            string white = Show(sanMoves[index], notation);
            bool hasBlack = index + 1 < sanMoves.Count;
            string black = hasBlack ? Show(sanMoves[index + 1], notation) : "";
            rows.Add(new MoveListRow(number, white, black, index + 1, hasBlack ? index + 2 : null));
            number++;
        }
        return rows;
    }

    public static string Show(string san, Notation notation) =>
        notation == Notation.Figurines ? San.ToFigurine(san) : san;
}
