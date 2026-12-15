# Lofi Chess Café (ChessLoFi)

A Windows desktop app that plays famous and modern chess games move by move over human-made lofi music, laid out for recording with OBS, exporting straight to video, or running a 24/7 YouTube live stream.

The full spec is in [docs/design.md](docs/design.md). The app is built one phase at a time; **phases 0 (setup), 1 (chess core) and 2 (Stage playback)** are done.

## What you need

- Windows 10 or 11
- [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0)
- Visual Studio 2026 (with the ".NET desktop development" workload), or just the `dotnet` command line

## Run it

From the repository folder:

```
dotnet build
dotnet test
dotnet run --project src/ChessLoFi.App
```

Or open `ChessLoFi.sln` in Visual Studio, set **ChessLoFi.App** as the startup project and press F5.

On the first run the app asks where to keep its library folder (default `Documents\LofiChessCafe`). It then creates this layout and opens the control window:

```
LofiChessCafe\
  settings.json          every setting, with defaults (edit in any text editor)
  branding.json          channel name, watermark, palette, fonts
  Layouts\  Themes\  Templates\
  Inbox\Music\  Inbox\Images\  Inbox\Games\
  Media\  Sessions\  Exports\  Logs\
```

It also creates `library.db` (the game database) and loads the 50-game starter pack into it, so the Library tab has games from the first run. **Import PGN…** on the Library tab adds more games; anything rejected (illegal moves, cut-off games) is listed in `Logs\import-YYYY-MM-DD.log`.

## Play a game on the Stage

On the Library tab, pick a game, then choose a speed, Stage size, piece set, board, notation and
whether to play the soft move click, and press **Play selected game** (or double-click the game).
The Stage opens as a separate borderless window at exactly the chosen size in real pixels
(3840×2160 by default, 1920×1080 as the fallback), even if the monitor is smaller. Press
**Esc** on the Stage, or **Close Stage**, to close it. Pieces and board colors can be changed
while a game plays; notation and the click apply from the next game.

### Capture it with OBS

1. In OBS, set **Settings > Video** Base and Output resolution to 3840×2160 (or 1920×1080) and
   60 FPS.
2. Add a **Window Capture** source, pick `[LofiChessCafe.exe]: Lofi Chess Café Stage`, and set
   **Capture Method** to **Windows 10 (1903 and up)**. This method captures the whole Stage even
   when it is behind other windows or larger than the screen.
3. Untick **Capture Cursor** (the Stage hides the mouse anyway).

Only the Stage is captured, never the control window.

## Common changes

| To change… | Edit |
| --- | --- |
| A setting (speed, length, fps, crossfade…) | `settings.json` in the library folder, then restart the app |
| A default for new installs | `src/ChessLoFi.Core/Settings/AppSettings.cs` |
| Channel name, watermark, colors, fonts | `branding.json` in the library folder |
| The library folder | Delete `%LOCALAPPDATA%\LofiChessCafe\library-location.json`; the app asks again on next start |
| Logs | `Logs\app-YYYY-MM-DD.log` and `Logs\import-YYYY-MM-DD.log` in the library folder |
| Piece set, board colors, notation, coordinates, move click | The Play panel, or `look` and `audio` in `settings.json` |
| Board colors themselves | `Media\Boards\<name>.json` in the library (add a file to add a scheme) |
| Add a piece set | A folder in `Media\Pieces` with 12 PNGs and a `license.json` (see `src/ChessLoFi.App/Assets/Pieces/README.md`) |
| Stage layout | `src/ChessLoFi.App/Stage/StageWindow.xaml` (1920×1080 design units, scaled up for 4K) |
| The starter games | `samples/starter-games.pgn` (only loaded into an empty library) |
| The database schema | An entity in `src/ChessLoFi.Data/Entities/`, then `dotnet tool restore` and `dotnet ef migrations add <Name> --project src/ChessLoFi.Data` |

If `settings.json` has a typo, the app keeps your file as `settings.broken-<time>.json`, starts with defaults and tells you.

## Projects

| Project | What it is |
| --- | --- |
| `src/ChessLoFi.Core` | All logic, no UI and no database. Unit tested. See its README. |
| `src/ChessLoFi.Data` | The SQLite library database (EF Core) and the PGN importer. See its README. |
| `src/ChessLoFi.App` | The WPF app. Only displays things. See its README. |
| `tests/ChessLoFi.Core.Tests` | xUnit tests for Core: perft, rules, SAN, PGN, settings. |
| `tests/ChessLoFi.Data.Tests` | xUnit tests for the database and importer. |
| `samples/` | The starter pack of 50 famous games. |

`ChessLoFi.Audio`, `ChessLoFi.Obs` and `ChessLoFi.Export` are added in the phases that need them (3, 7 and 8).

## Rules this project follows

- **No AI-generated music or images in any video or stream.** Placeholders are allowed during development but are flagged and block publishing. Channel branding is the one exception. See "No-AI promise" in the design doc.
- **Code dependencies are MIT, Apache 2.0 or public domain only.** See [THIRD-PARTY-NOTICES.md](THIRD-PARTY-NOTICES.md).
- **No third-party music in this repository**, ever. Music goes in the library's `Inbox\Music` folder with a `license.json`.
