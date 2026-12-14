# Notes for Claude Code

- The spec is `docs/design.md`. Follow its "Instructions for Claude Code" and build one phase at a time; stop after each phase for the owner's review.
- WPF on .NET 10, Windows only. Keep code simple and readable; logic goes in `ChessLoFi.Core` with tests.
- Code dependencies: MIT, Apache 2.0 or public domain only. Ask before adding a package not listed in the design doc, and record it in `THIRD-PARTY-NOTICES.md`.
- No AI-generated music or images in video content. Placeholders must be flagged (`is_placeholder`) and block publishing.
- On Linux, `dotnet build` compiles the WPF project (thanks to `EnableWindowsTargeting`) but it can't run; `dotnet test` runs the Core tests.
- Database: EF Core migrations in `src/ChessLoFi.Data/Migrations`. Run `dotnet tool restore` before `dotnet ef`. Schema changes after phase 1 need the owner's OK.
