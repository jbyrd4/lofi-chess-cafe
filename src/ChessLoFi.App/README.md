# ChessLoFi.App

The WPF app (Windows only). It only displays things; logic lives in ChessLoFi.Core.

| Folder | What it holds |
| --- | --- |
| `App.xaml(.cs)` | Startup: first-run folder picker, open the library, show the control window. Brand colors are in `App.xaml`. |
| `Control/` | `FirstRunWindow` (pick the library folder) and `MainWindow` (the control window, empty in phase 0) |
| `Branding/` | Logo, watermark and cards, copied from the project's branding files |

Coming next: `Stage/` (the window OBS captures, phase 2) and `Styles/` (Crisp HD and Pixel, phases 2 and 6).

The project sets `EnableWindowsTargeting` so it also compiles on Linux build machines; it only runs on Windows.
