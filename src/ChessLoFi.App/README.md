# ChessLoFi.App

The WPF app (Windows only). It only displays things; logic lives in ChessLoFi.Core.

| Folder | What it holds |
| --- | --- |
| `App.xaml(.cs)` | Startup: first-run folder picker, open the library, show the control window. Brand colors are in `App.xaml`. |
| `Control/` | `FirstRunWindow` (pick the library folder) and `MainWindow` (the control window: game list, Import PGN, Play panel; `MainWindow.Music.cs` is the Music tab, `MainWindow.Session.cs` the Session builder tab) |
| `Stage/` | `StageWindow` (the window OBS captures; plays a session of games, drawn from the timeline every frame), `BoardView` (board, highlights, sliding pieces), `MoveListView` (two-column list), `StageLook` (piece images and board colors), `StageGame` (a library game ready to play) |
| `Assets/Pieces/` | Built-in piece sets with their licenses |
| `Branding/` | Logo, watermark and cards, copied from the project's branding files |

Coming next: `Styles/` (Pixel style, phase 6), layouts and themes.

The project sets `EnableWindowsTargeting` so it also compiles on Linux build machines; it only runs on Windows.
