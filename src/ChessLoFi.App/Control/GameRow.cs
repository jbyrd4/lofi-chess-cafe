// One line in the Library tab's game list.

namespace ChessLoFi.App.Control;

public record GameRow(string White, string Black, string Year, string Event, string Result, int Moves, string Description);
