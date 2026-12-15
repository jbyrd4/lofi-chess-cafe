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

## Build a session and press Start

The **Session builder** tab plays several games with music, from one button.

1. Pick a **Length** (drag the slider, or type `2:00:00`, `4:30`, `90` or `1h30m`) and a **Speed**.
2. Pick a **Music** style and, if you like, a **Player**, **Era**, **Event** or **Tag** to narrow the games.
3. Press **▶ Start**. The app picks games that fill the length, sets the exact speed (within 20% of
   yours) so the last game ends right on time, picks tracks of that style to cover it, and fades
   the music out with the last game. Games you have used before go to the back of the queue.

The lists below the buttons show what will play and when. **Build again** reshuffles. **Lead**
changes what is fixed: *Speed leads* and *Playlist leads* play the games you selected on the
Library tab (Ctrl+click to pick several), at your speed or squeezed into your length. A session
shorter than one game plays the ending of a game ("from move 31").

Before playing, the **publish check** looks for placeholders and anything not verified as
human-made (music, background, pieces). If it finds one it names it, and offers a preview that
isn't saved or counted. Otherwise Start also writes:

- `Sessions\<date> <title>.json`: the session, to play again identically with **Load session…**
- `Exports\<date> <title>\`: `youtube.txt` (title, description with chapters and credits, tags up to
  500 characters, hashtags), `credits.txt`, `chapters.txt` and a copy of the session.

The YouTube wording comes from `Templates\title.txt` and `Templates\description.txt` in the library,
created with defaults the first time; edit them to change the wording.

## Add music and background art

The app never ships music. You add tracks yourself, each with a license record, so every video can
credit them and nothing unlicensed gets in.

1. In the library folder, make a folder per source under `Inbox\Music\`, for example
   `Inbox\Music\Incompetech\`, and put the MP3 or WAV files in it.
2. Add a `license.json` to that folder. It covers every file in it; a file called
   `<track>.mp3.license.json` overrides it for one track. Example:

   ```json
   {
     "source": "Incompetech",
     "license": "CC BY 4.0",
     "licenseUrl": "https://creativecommons.org/licenses/by/4.0/",
     "author": "Kevin MacLeod",
     "sourceUrl": "https://incompetech.com",
     "attribution": "\"{title}\" Kevin MacLeod (incompetech.com), Licensed under CC BY 4.0",
     "requiresAttribution": true,
     "aiStatus": "human",
     "aiEvidence": "Composer's site; released before 2020",
     "proofFile": "license-screenshot.png",
     "style": "jazz"
   }
   ```

   `{title}` is replaced with each track's title. `aiStatus` must be `human` for the track to be
   publishable; `unknown` plays but blocks publishing, and `ai` is refused. NC and ND Creative
   Commons licenses are refused too. Set `isPlaceholder: true` for test files.
3. On the **Music** tab, press **Import from Inbox**. Each file is checked, measured for loudness
   and moved to `Media\Music\<source>\`. A file without a license record stays in the Inbox and
   the report says why.
4. Background images work the same way under `Inbox\Images\<source>\`, and then appear in the
   **Background** list on the Play panel. Their credit shows in the Stage's bottom-left corner.

On the Music tab, pick tracks (or leave none selected to shuffle a style), choose **Crossfade**
or **Gap** and its seconds, and press **Play tracks**. Tracks are leveled to the loudness in
`settings.json` (`audio.loudnessTargetLufs`, -14 by default). The Stage shows a now-playing card
when each track starts, then keeps a one-line credit at the bottom right.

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
4. For sound, add an **Application Audio Capture** source and pick `LofiChessCafe.exe`, so only the
   app's music and clicks are recorded, not other sounds on the PC.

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
| YouTube title and description wording | `Templates\title.txt` and `Templates\description.txt` in the library |
| Loudness target, crossfade or gap | The Music tab, or `audio` in `settings.json` |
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
| `src/ChessLoFi.Audio` | Audio playback with NAudio (Windows): the playlist mixer and loudness analysis. See its README. |
| `tests/ChessLoFi.Core.Tests` | xUnit tests for Core: perft, rules, SAN, PGN, settings. |
| `tests/ChessLoFi.Data.Tests` | xUnit tests for the database and importers. |
| `tests/ChessLoFi.Audio.Tests` | xUnit tests for the playlist mix (even loudness, gaps, missing files). |
| `samples/` | The starter pack of 50 famous games. |

`ChessLoFi.Obs` and `ChessLoFi.Export` are added in the phases that need them (7 and 8).

## Rules this project follows

- **No AI-generated music or images in any video or stream.** Placeholders are allowed during development but are flagged and block publishing. Channel branding is the one exception. See "No-AI promise" in the design doc.
- **Code dependencies are MIT, Apache 2.0 or public domain only.** See [THIRD-PARTY-NOTICES.md](THIRD-PARTY-NOTICES.md).
- **No third-party music in this repository**, ever. Music goes in the library's `Inbox\Music` folder with a `license.json`.
