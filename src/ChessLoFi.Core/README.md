# ChessLoFi.Core

The app's logic, with no UI and no database, so all of it can be unit tested.

| Folder | What it holds |
| --- | --- |
| `Chess/` | `Board` (position, FEN, making moves), `MoveGenerator` (legal moves, perft), `San` (read and write "Nf3", figurines), `PgnReader` (streams PGN files, strips comments and variations), `GameReplay` (proves a game is legal), `GameInfo` (PGN tags to clean values) |
| `Playback/` | `GameTimeline` (what is on screen at any moment: title card, moves, slides, result, pause), `MoveListRows`, `MoveAnimation`, `GameCardText` |
| `Assets/` | `LicenseRecord` (license.json), `LicensePolicy` (allowed licenses, No-AI rules), `InboxLicense` (finds a file's license.json), `ImageSize`, `PieceSet`, `BoardTheme` |
| `Music/` | `LoudnessMeter` (LUFS, as YouTube measures it), `MusicTimeline` (which track plays when, crossfade or gap volumes), `AudioTags` (title and artist), `CreditText` (on-screen credits), `WavFile` |
| `Sessions/` | `SessionBuilder` (picks games and tracks to fill a length, exact speed, finale mode, repeat avoidance), `SessionPlan` (the saved, replayable result), `SessionFile`, `SpeedLimits` (slider ranges and log scales), `Era`, `PublishCheck` |
| `Metadata/` | `YouTubeText` (title, description, chapters, tags and hashtags within YouTube's limits) |
| `Audio/` | `MoveClick`, the synthesized move sound |
| `Settings/` | `AppSettings` (settings.json), `BrandingSettings` (branding.json), `JsonSettingsFile` (load and save rules) |
| `Library/` | `LibraryFolder` (folder layout), `LibraryLocation` (remembers the chosen folder), `OpenLibrary` (startup steps) |
| `Logging/` | `Log`, a small daily text-file logger |



**Add a setting:** add a property with its default to the right class in `Settings/AppSettings.cs`. It appears in everyone's `settings.json` the next time the app starts.
