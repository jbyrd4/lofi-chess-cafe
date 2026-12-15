// One line in the Library tab's game list.

namespace ChessLoFi.App.Control;

public record GameRow(int Id, string White, string Black, string Year, string Event, string Result, int Moves, string Description);
