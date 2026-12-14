# ChessLoFi.Core

The app's logic, with no UI and no database, so all of it can be unit tested.

| Folder | What it holds |
| --- | --- |
| `Settings/` | `AppSettings` (settings.json), `BrandingSettings` (branding.json), `JsonSettingsFile` (load and save rules) |
| `Library/` | `LibraryFolder` (folder layout), `LibraryLocation` (remembers the chosen folder), `OpenLibrary` (startup steps) |
| `Logging/` | `Log`, a small daily text-file logger |

Coming next: `Chess/` (phase 1), `Sessions/` (phase 4), `Metadata/` (phase 4).

**Add a setting:** add a property with its default to the right class in `Settings/AppSettings.cs`. It appears in everyone's `settings.json` the next time the app starts.
