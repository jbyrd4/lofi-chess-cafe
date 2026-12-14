# ChessLoFi — App Design Document (v0.1)

Dec 8, 2026 · Lofi Chess Café

## Instructions for Claude Code

This document is the complete spec for the Lofi Chess Café app (code name ChessLoFi). Build it phase by phase, following the Build plan section at the end.

1. **Work one phase at a time.** Finish a phase, meet its acceptance criteria, show the result, and wait for the owner's OK before starting the next phase.
2. **Follow the Code principles** in the Tech stack section: .NET 10, C#, WPF, few dependencies, plain names, settings in editable JSON, logic in `ChessLoFi.Core` with unit tests.
3. **Use the stated defaults.** Items marked **\[Default\]** or **\[Assumption\]** are decisions you may implement as written; keep each one easy to change in a settings file.
4. **Licensing is a hard rule.** Never add music, images, fonts or game data without a license record, and never put AI-generated music or images into published output (see No-AI promise). Never bundle third-party music in the repository. Never copy game annotations.
5. **Ask before:** adding a NuGet package not listed here, changing the database schema after phase 1, or changing any decision in the "Decided so far" list.
6. **Keep it runnable.** After every phase the app builds with `dotnet build`, the tests pass with `dotnet test`, and the README says how to run it.
7. **Tooling:** Visual Studio 2026 (or the `dotnet` CLI), Windows 10/11, Git from the first commit.

## Overview

ChessLoFi is a Windows desktop app that plays historical and modern chess games move by move over a lofi music playlist, laid out cleanly enough to capture with OBS for YouTube uploads and live streams. Everything it ships with must be free to use on a monetized channel.

**Goals**

- A searchable, tagged library of chess games (players, event, site, date, result, opening, moves) from the earliest recorded games to today.
- A tagged library of royalty-free, human-made music that is safe on monetized YouTube.
- A session builder: pick a length, a music mood, and a game playlist; the app pairs them so music and chess finish together.
- A playback screen with an animated board, a two-column move list (current move bold), and swappable layouts, boards and backgrounds.
- Output that OBS captures cleanly at 1080p (and 4K later), for both recorded videos and 24-hour live streams.

**Non-goals for v1**

- Uploading to YouTube (the app prepares the files and text; you upload in YouTube Studio).
- Playing chess against the user, or engine analysis of any kind.
- Mobile or web versions.

**How to use this doc.** Give the whole doc to Claude Code and start with "Build phase 1". The Instructions for Claude Code section above sets the rules.

## No-AI promise

**Every piece of music and every background, board and piece in the videos is made by people. No AI-generated music or images, ever.** This is a firm rule and a selling point of Lofi Chess Café, not a preference.

- **Where AI is allowed:** building the app (Claude Code) and running the video pipeline (session building, pairing, rendering, encoding, writing titles and descriptions).
- **Where AI is not allowed:** music, backgrounds, boards, piece sets, textures, fonts and any other content asset in a video or stream. Channel branding is the one exception (below).
- **Only verified human-made assets can be published.** Every asset has `ai_status` = human, AI or unknown. Only "human" assets, with the evidence noted in the license record (artist history, source's labeling, upload date before 2022, a purchase or commission contract), can appear in a recorded, exported or streamed session. "Unknown" assets wait in the review queue; "AI" assets are refused on import. There is no setting to turn this off.
- **Placeholders during development.** Placeholder images, sets or tracks are allowed while building and testing. They carry `is_placeholder = true`, the Stage shows a small "PLACEHOLDER" tag whenever one is on screen, and a **publish check** blocks Record, Export and Live stream until no placeholder or non-human asset is in the session.
- **Say it on the channel.** The description template includes a line such as "All music, boards, pieces and backgrounds made by human artists. No AI-generated music or images in our videos." (worded so it stays accurate alongside the branding exception) and the closing card can show it too.

**Branding exception (decided by Obediah).** The channel branding (logo, watermark, intro and closing cards, banner and thumbnail templates), including the AI-made knight in the logo, is a deliberate exception. The rule covers the video content: music, backgrounds, boards, pieces and textures.

## Tech stack recommendation

**Build it as a normal C# desktop app with WPF on .NET 10, in Visual Studio, not in Unity.** The app is Windows only, and WPF is Microsoft's own, most mature Windows UI framework: it has the most examples, the best Visual Studio designer, and Claude Code writes it fluently. The app is mostly lists, filters, databases and a 2D board with simple animation, which is exactly what WPF is good at, and it is all plain text code that Claude Code can read, write and test.

| Option | What it is | Fit for ChessLoFi | Verdict |
| --- | --- | --- | --- |
| **WPF** | Microsoft's Windows desktop UI framework, part of .NET, built into Visual Studio | Mature, huge body of examples, supports nearest-neighbor scaling for pixel art and pixel shaders for CRT/grain effects | **Recommended** (Windows only) |
| Avalonia UI | An open-source, cross-platform take on WPF (same XAML style, runs on Windows, Mac and Linux) | Very similar to WPF; its main advantage is Mac and Linux support, which you don't need | Only if you later want Mac |
| .NET MAUI | Microsoft's phone-first cross-platform framework | Weakest desktop support of the three | Not recommended |
| Unity | A game engine | Great for 3D. Weak for data-heavy screens, and its editor-only scene files are hard for Claude Code to edit or test | Overkill; only for 3D boards or camera moves |

**Supporting libraries \[Assumption: Claude Code verifies current versions and licenses before adding each\]**

- **Database:** SQLite through EF Core (or Dapper). One local file, no server, with FTS5 full-text search for player and event names.
- **Chess rules and notation:** a small in-house engine for move legality, SAN parsing ("Nf3", "exd5", "O-O") and PGN reading. This is well understood work and avoids license surprises. See Third-party libraries and resources below.
- **Audio:** NAudio (MIT) for playback, gapless crossfades and volume ducking. Avoid BASS, which needs a paid license for commercial use.
- **MVVM:** CommunityToolkit.Mvvm.
- **Tests:** xUnit, with PGN fixture files for the parser.

**Decided:** Windows 10 or 11 only, which is also where OBS runs.

**Hardware.** Two candidate machines: a laptop with an RTX 3070 and a desktop with an RTX 5070. Both have NVIDIA's hardware encoder (NVENC), so OBS encoding barely touches the CPU. **Recommendation:** run the 24/7 stream on the desktop (5070), since a laptop running hot for days is the weaker choice, and the 5070 can encode AV1, which YouTube accepts for live 4K at lower bitrates. YouTube recommends 10 to 35 Mbps for 4K60 in AV1/HEVC and 14 to 50 Mbps in H.264 ([YouTube Help](https://support.google.com/youtube/answer/2853702?hl=en)), so check that your upload speed comfortably exceeds that; 1440p60 (6 to 24 Mbps AV1) is the fallback. The laptop is fine for building, testing and recording uploads.

### Code principles (instructions for Claude Code)

The code must be easy for a person to read, change and maintain. Simplicity wins over cleverness whenever both deliver the feature.

- **.NET 10 and C# only**, one Visual Studio solution, no extra languages or build tools.
- **Few dependencies.** Add a NuGet package only when it saves real work (SQLite, NAudio, MVVM toolkit). Prefer the standard library otherwise.
- **Plain, descriptive names** (`SessionBuilder`, `PgnParser`, `MoveListView`), small classes, short methods, no deep inheritance or heavy design patterns.
- **Comments explain why**, not what. Each project and each non-obvious class gets a short header comment.
- **Settings, layouts, themes and sessions are human-editable JSON files**, so you can tweak them in a text editor without touching code.
- **Logic separate from UI:** chess rules, timing and pairing live in `ChessLoFi.Core` with unit tests; the WPF project only displays things.
- **A README per project** saying what it does and where to change common things (add a layout, add a visual style, add a music source).

### Third-party libraries and resources

Everything below is free and allowed on a monetized channel. Only permissive licenses (MIT, Apache 2.0, public domain) are used in code, so the app could even be sold later. Claude Code confirms each license on its NuGet page when adding it, and adds nothing outside this list without asking.

**Code dependencies**

| Component | Use | License | Commercial use |
| --- | --- | --- | --- |
| .NET 10 and WPF | Runtime and UI | MIT | Yes |
| Microsoft.EntityFrameworkCore.Sqlite | Database access | MIT | Yes |
| SQLite engine | Database file | Public domain | Yes |
| [NAudio 3.x](https://packages.nuget.org/packages/NAudio/) | Audio playback and crossfades; supports .NET 10 | MIT | Yes |
| CommunityToolkit.Mvvm | MVVM helpers | MIT | Yes |
| xUnit | Tests only | Apache 2.0 | Yes |
| Chess rules, SAN, PGN | Built in-house | Your code | Yes |
| OBS websocket client | Built in-house on .NET's `ClientWebSocket` (about 150 lines) | Your code | Yes |

**Avoid:** BASS audio (paid license for commercial use) and GPL or AGPL libraries (they would limit selling or sharing the app later).

**FFmpeg (for Export video).** The app runs `ffmpeg.exe` as a separate program rather than linking it into the code, and the user installs it (path set in `settings.json`). FFmpeg is LGPL 2.1 by default and becomes GPL only when optional GPL parts such as x264 are built in ([FFmpeg legal page](https://ffmpeg.org/legal.html)); NVENC encoding does not need those parts. For personal use and monetized videos either build is fine. If the app is ever sold or shared, ship it without FFmpeg (or with an LGPL build plus its source and a notice, per FFmpeg's checklist).

**Chess logic: build, don't buy.** Move generation, SAN and PGN are well specified, about 1,500 lines of readable C#, and fully testable with standard perft counts. Existing C# chess libraries are small and often unmaintained, so building it is simpler, safer for licensing, and easier to edit.

**What about Chess.com?** Chess.com does not offer a code library. Its [Published-Data API](https://chess.com/news/view/published-data-api) is a read-only feed of public player and game data. The page doesn't address commercial use; it asks developers to "respect our IP" and to contact Chess.com's legal team if unsure. ChessLoFi doesn't need it: Lichess (CC0) and the OTB databases cover modern and historical games. Also keep Chess.com's name, logo, boards and piece art out of videos, since they are its trademarks and artwork.

**Content and asset sources**

| Source | Type | License | Commercial use | Condition |
| --- | --- | --- | --- | --- |
| [Lichess database and broadcasts](https://database.lichess.org/) | Games | CC0 | Yes | None |
| Lumbra's Gigabase | Games | No license stated; moves are facts | Yes (low risk) | Strip annotations; keep source tag |
| Hand-written starter pack | Games | Facts | Yes | None |
| [YouTube Audio Library](https://support.google.com/youtube/answer/3376882) | Music | YouTube terms | Yes (monetization allowed) | Credit where marked |
| [Incompetech](https://incompetech.com/music/royalty-free/faq.html) | Music | CC BY 4.0 | Yes | Credit on screen and in description |
| Pixabay | Music, images, video | [Pixabay license](https://pixabay.com/sv/service/license/) | Yes | No standalone redistribution; watch for Content ID claims and AI tracks |
| Independent artists (FMA, Bandcamp) | Music | CC BY or CC0 only | Yes | Never "NC" (non-commercial) or "ND" (no derivatives, which crossfades could breach) |
| Paid music packs | Music | Per pack | Usually | Must allow monetized YouTube, live streams and music-led videos |
| [HollowLeaf ChessPieces](https://www.lichess.org/@/HollowLeaf/blog/open-source-chess-pieces-for-everyone/pFTzoFw4) | Piece sets (14) | MIT | Yes | Keep license file |
| [Pixel-art chess pieces by woodsmoke](https://opengameart.org/content/chess-pieces-pixel-art) | Pixel piece set | CC0 | Yes | Credit appreciated |
| [Cburnett-style pieces](https://opengameart.org/content/chess-pieces-and-board-squares) (Lichess's default look) | Piece set | GPLv2+ | Yes, in videos | Credit required; don't bundle in an app you sell |
| Google Fonts | Fonts | SIL Open Font License | Yes | Keep license file |
| Unsplash, CC0 image sites | Backgrounds | Their licenses / CC0 | Yes | Record source |
| Lofi Chess Café branding | Logo, cards, thumbnails | Your own (knight AI-generated by you) | Yes | None |

This is practical guidance, not legal advice; for large paid deals, read the full license text.

## Architecture

Three libraries feed one SQLite database; the session builder turns your choices into a fixed timeline that drives the Stage window and the audio engine, which OBS captures.

```
PGN game files      Music tracks (+license)     Visual assets
        \                  |                      /
                 Library (SQLite database)
                          |
                   Session builder
          (length + speed + filters -> timeline)
        /                 |                      \
 Stage window        Audio engine           Export folder
 (board, moves)      (NAudio)               (credits, chapters, youtube.txt)
        \                 /                        |
   OBS (record / stream) or direct MP4 export --> YouTube
```

The control window (library browser, session builder, settings) is separate from the Stage, so nothing but the video canvas is ever captured. All timing and pairing logic lives in a UI-free core project so it can be unit tested.

## Chess game database

The library imports standard PGN files into SQLite, normalizes player names, and tags each game so playlists can be built by player, era, event, opening or theme.

### Data sources and licensing

The moves of a game are facts, and courts have so far declined to protect them: in 2011 the Berlin Regional Court rejected the Bulgarian Chess Federation's claim against ChessBase over relaying a world championship match's moves ([Chess.com report](https://www.chess.com/news/view/bulgarian-chess-federation-vs-chessbase-0-1)). Annotations (commentary) and curated collections can still carry copyright or EU database rights, so the app stores moves and headers only and strips comments on import.

| Source | What it has | License / status | Use in ChessLoFi |
| --- | --- | --- | --- |
| [Lichess database](https://database.lichess.org/) | Billions of online games, monthly PGN files; also puzzles and engine evaluations | CC0, commercial use allowed | Online and modern games; puzzles for later features |
| Lichess broadcasts (same site) | Over-the-board tournament games relayed on Lichess, including elite events | CC0 per the database page **\[verify per file\]** | Modern elite events, e.g. recent Magnus Carlsen tournaments |
| [Lumbra's Gigabase](https://chess.com/blog/Lumbra74/lumbras-giga-base-free-massive-game-collection-in-scid-and-pgn-format) | 13.2 million OTB games merged from TWIC, PGN Mentor, Lichess Elite and others; annotations already stripped | No license stated; facts-only | Main historical and master-level source. Keep its SOURCE tag on every game |
| Hand-curated classics | Famous historical games (Immortal Game 1851, Opera Game 1858, etc.) | Public domain facts | A small starter pack written by hand with clean headers and descriptions |

**Rule:** never import ChessBase Mega Database or similar paid collections, and never copy annotations from books or websites.

### Realistic historical range

"Games from the 1400s" is not workable as a playlist. The oldest recorded game under modern rules is Castellví vs Vinyoles, Valencia, about 1475, preserved in the poem *Scachs d'amor* ([Wikipedia](https://en.wikipedia.org/wiki/List_of_chess_games)). It is essentially the only 15th-century game. Recorded games stay rare until the 1800s; the 1500s to 1700s give a few dozen (Lucena, Greco, Philidor era), and games become plentiful from about 1834 (La Bourdonnais vs McDonnell) onward.

**Proposed era buckets:** Origins (1475 to 1799, about 50 to 100 games, many composed or of uncertain date) · Romantic (1800 to 1879) · Classical (1880 to 1945) · Soviet era (1946 to 1990) · Computer era (1991 to 2010) · Modern (2011 to today). The app warns when a filter returns less music-time than requested and offers to loop games or widen the era.

### Data model (SQLite)

- **Game:** id, white\_id, black\_id, event\_id, site, date (with precision: year, month or day), round, result, ECO code, opening name, ply\_count, time\_control, white\_elo, black\_elo, moves (SAN text), source, source\_license, quality flags, notes.
- **Player:** id, canonical name, aliases ("Carlsen, M", "Magnus Carlsen", "DrNykterstein"), country, birth and death years, title.
- **Event:** id, name, type (match, round robin, Swiss, online, simul), city, country, start and end dates.
- **Tag** and **GameTag:** free tags such as "brilliancy", "queen sacrifice", "world championship", "miniature", "endgame classic".
- **GamePlaylist** and **GamePlaylistItem:** saved lists, ordered, either manual or a saved filter ("smart playlist").

### Import and categorization

1. Stream-parse PGN files (they can be many gigabytes), validate every move by replaying it, and reject illegal or truncated games into an import log.
2. Strip comments, variations and engine annotations; keep NAGs like "!" and "?" as optional display hints.
3. Match player names to canonical players through an alias table, with a review screen for uncertain matches.
4. Detect duplicates by players, date and a hash of the first 40 plies.
5. Auto-tag: era, ECO family, game length bucket, decisive or draw, "miniature" (under 25 moves), world championship match (from a curated event list).

**\[Assumption\]** The default install imports a curated subset (for example every game by the top 200 historical players, plus famous games) rather than all 13 million, to keep the app quick. A "full import" option stays available.

## Music library

The music library is a folder of tracks you download yourself, each with a license record the app keeps as proof. No free source is fully claim-proof, so the app tracks risk per track and writes the YouTube description credits for you.

### Sources and licensing

| Source | Cost / attribution | Monetized YouTube | Content ID risk | Notes |
| --- | --- | --- | --- | --- |
| [YouTube Audio Library](https://support.google.com/youtube/answer/3376882) | Free; some tracks need credit | Allowed for YouTube Partner Program channels | Lowest: YouTube says downloaded tracks are not claimed | Small lofi selection. **\[Verify\]** live-stream use and use in a video assembled outside YouTube |
| [Incompetech (Kevin MacLeod)](https://incompetech.com/music/royalty-free/faq.html) | Free under CC BY 4.0; credit required | Allowed with credit; streaming allowed with credit | Low; tracks have ISRC numbers to help settle disputes | Mostly not lofi, but chill and jazz pieces fit |
| Pixabay Music | Free, no credit required ([license summary](https://pixabay.com/sv/service/license/)) | Allowed | Medium: some contributors register tracks with Content ID, cleared with Pixabay's license certificate | Large lofi catalog, but a growing share is AI-made; check each artist |
| Free Music Archive and independent artists on Bandcamp | Varies; only CC BY or CC0, never "NC" (non-commercial) | Allowed for CC BY / CC0 | Low to medium | Best source of human-made niche styles (western, jazzy) |
| Paid lofi packs or a direct deal with a producer | One-time fee | Allowed by the pack license | Lowest when the producer whitelists your channel | Worth it for a 24/7 stream; not free |

**No AI music (firm rule).** No tool reliably detects AI music, so the app relies on evidence. Each track stores `ai_status` (human, AI, unknown) plus the evidence for "human": the artist's history, the source's labeling, a pack's license or contract, or a release date before 2022. Only "human" tracks can be published; see the No-AI promise. YouTube announced on December 4, 2026 that it will reduce recommendations of low-quality AI music ([Axios](https://www.axios.com/2026/12/04/youtube-ai-music-artist-protections)), which makes a human-made library a real advantage. When buying packs, prefer licenses that state the music is human-made.

**Proof of license.** On import, the app saves the source URL, license name and version, download date, attribution text, and a PDF or screenshot of the license page. Every session export includes a ready-to-paste credits block for the video description, with timestamps, covering both music and background art. Credits also appear on screen (see On-screen credits).

**Redistribution.** These licenses let you use tracks in your videos, not redistribute the files. If you ever share or sell the app, it ships without music.

**Paid music packs (approved).** Paid packs are allowed and are the best way to fill a 24/7 stream and niche styles. Before buying, check that the license covers: monetized YouTube videos, live streams of any length, and music-led content. Some royalty-free licenses forbid videos where the music is the main attraction ("compilations", "24/7 radio", "standalone music"), which a lofi channel could be judged as. Prefer producers who will whitelist your channel in Content ID. The app stores the license PDF and receipt with each track.

### Data model (SQLite)

- **Track:** id, title, artist, album, file path, duration, BPM, musical key, loudness (LUFS, for volume leveling), energy (1 to 5), has\_vocals, ai\_status, source, source URL, license, attribution text, requires\_attribution, content\_id\_risk (low, medium, high), proof file path, play count, last played.
- **Style tags:** one primary style (cyberpunk, western, jazzy, rainy, chillhop, ambient, medieval, piano) plus mood tags (cozy, focus, melancholy, upbeat, night).
- **MusicPlaylist** and **MusicPlaylistItem:** manual or smart (saved filter).

### Library size

A 4-hour video at about 3 minutes per track needs roughly 80 tracks without repeats; a 24-hour stream needs about 480. **\[Assumption\]** Niche styles will repeat; the app shuffles with a "no repeat within N tracks" rule and shows how many unique minutes a style has before you start.

## Visual assets

Boards, piece sets and backgrounds live in an asset library with the same license record as music. Each "theme" bundles a board, a piece set, a background, fonts and colors, and can be paired with a music style (a western theme for western lofi).

| Asset | Free sources | License to accept | Notes |
| --- | --- | --- | --- |
| Piece sets | [HollowLeaf ChessPieces](https://www.lichess.org/@/HollowLeaf/blog/open-source-chess-pieces-for-everyone/pFTzoFw4) (14 sets), [OpenGameArt chess pieces](https://opengameart.org/content/chess-pieces-and-board-squares), the Lichess piece sets | MIT, CC0, CC BY; CC BY-SA is fine for images used in video with credit | HollowLeaf sets are MIT. Lichess sets vary by license; the allowed ones are listed under Board and piece catalog |
| Boards | Generated by the app (two square colors, optional texture) | Your own work | Wood, marble and neon textures from Pixabay or a CC0 texture site |
| Backgrounds | Pixabay, Unsplash, CC0 sites, your own photos or commissioned art | Pixabay license, Unsplash license, CC0 | Animated loops (rain on a window, city at night) make lofi videos feel alive; Pixabay video works here |
| Fonts | Google Fonts | SIL Open Font License | For move list and titles |

### Board and piece catalog

Boards and piece sets are swappable from a catalog stored in the database, so any session, theme or layout can use any board with any piece set. The catalog starts with every commercially safe set listed below and grows by dropping new sets into the Inbox.

**How swapping works**

- The control window has a **Board & pieces** picker: a grid of previews (each set shown on a sample position), filtered by visual style (Crisp HD, Pixel), tag (classic, modern, fantasy, minimal, wood) and license.
- A session option picks a board and a piece set, or **Auto** (chosen from the theme or music style). An option can rotate the set per game or per track in long videos.
- Swapping takes effect on the next move, so it can be changed live during a stream.
- A theme stores its default board and piece set; you can override either.

**Data model**

- **PieceSet:** id, name, style (Crisp HD or Pixel), format (SVG, or PNG for pixel sets), folder path, 12 piece files (`wK, wQ, wR, wB, wN, wP, bK, bQ, bR, bB, bN, bP`), tags, author, source URL, license, attribution text, ai\_status, proof file, favorite, last used.
- **BoardTheme:** id, name, style, light-square color, dark-square color, optional texture image per square color, border color and width, coordinate color, last-move and check highlight colors, tags, plus the same license fields when a texture is used.
- Files: `Media\Pieces\<set-name>\wK.svg … bP.svg` plus `license.json`; `Media\Boards\<board-name>.json` plus any texture image.
- On import, the app checks that all 12 pieces exist and that the license is on the allowed list, and renders a preview thumbnail.

**Boards are generated, not downloaded.** A board is two colors (plus optional texture), which the app draws itself, so it ships with about 20 color schemes (classic green, brown wood, blue, gray, marble, night neon, pastel, sepia) at no license risk. Wood and marble textures come from CC0 or Pixabay sources. In Pixel style the board is drawn at low resolution and scaled up like everything else.

**Starter piece sets (commercial use allowed).** Licenses below are from [Lichess's license list](https://github.com/lichess-org/lila/blob/master/COPYING.md) and the authors' pages.

| Set | Style | License | Credit needed |
| --- | --- | --- | --- |
| HollowLeaf sets (14: Anime, Apollo, Artemis, Clash, Hades, Stone, …) | Crisp HD | MIT | License file |
| Fantasy, Spatial, Celtic (Maurizio Monge) | Crisp HD | MIT | License file |
| Staunton 3D (James Clarke) | Crisp HD, realistic | MIT | License file |
| Chessnut (Alexis Luengas) | Crisp HD | Apache 2.0 | License file |
| Firi, Kiwen-suwi, Totoy, Papercut | Crisp HD | CC BY 4.0 | Yes |
| Shapes (flugsio) | Minimal | CC BY-SA 4.0 | Yes |
| Cburnett, Merida, Mono (the classic look) | Crisp HD | GPLv2+ | Yes; fine in videos, don't bundle in an app you sell |
| RhosGFX | Pixel | CC0 | No |
| Pixel-art pieces by woodsmoke (OpenGameArt) | Pixel | CC0 | No |

**Excluded sets.** Most other Lichess sets are "NC" (non-commercial, for example California, Maestro, Staunty, Tatiana, Horsey), AGPL (Pixel, Letter, Pirouetti), or freeware with unclear commercial terms (Alpha, Leipzig, Companion). The importer refuses NC licenses outright.

**More pixel sets needed.** Crisp HD has plenty of choice; Pixel style starts with two sets. Claude finds more CC0 or CC BY pixel-art sets (OpenGameArt, itch.io), or a paid pixel-art pack with a commercial license, during data loading.

**No AI.** Every set has an `ai_status`; AI-made sets are refused on import and "unknown" sets wait in the review queue, per the No-AI promise.

### Material and themed sets

Boards and pieces come in materials and themes, not just colors: stone, marble, glass, metal, wood, bamboo, rugged or weathered, pixel, and settings such as Asian, island, medieval, western and cyberpunk. Most materials can be produced by rendering one 3D chess set in many CC0 materials; distinct themed shapes (Asian, island) need paid packs or a commissioned artist.

**Catalog tags (on every PieceSet and BoardTheme)**

- **Material:** wood, bamboo, stone, marble, glass, metal (gold, silver, bronze, iron), jade, ceramic, rugged/weathered, plastic, paper, neon.
- **Setting / theme:** classic, Asian, island/tropical, medieval, western, cyberpunk, café, fantasy, minimal.
- **Look:** Crisp HD flat, rendered (3D-looking), Pixel.
- Sessions and the picker filter on any mix, e.g. "bamboo + Asian", and themes pair a board and set by shared tags.

**Extra BoardTheme fields:** material tag, a tiling texture per square color (instead of flat color), an optional frame image (bamboo rim, stone border, driftwood edge) and an optional surround image the board sits on (a table, sand, a zen garden).

**How each material is sourced**

| Material / theme | Boards | Pieces | Source and license | Free? |
| --- | --- | --- | --- | --- |
| Wood, bamboo, stone, marble, metal, rugged | Tiled textures from [ambientCG](https://docs.ambientcg.com/license) | Rendered from one 3D set in matching materials (see below) | ambientCG textures are CC0, commercial use allowed, no credit needed | Yes |
| Glass, crystal, jade | Glass-look textures or a shader in the app | Rendered with glass or jade materials in Blender | Same pipeline; materials built from CC0 textures | Yes |
| Pixel | Drawn by the app at low resolution | RhosGFX, woodsmoke (CC0), more from itch.io or a paid pixel pack | CC0 / per-pack license | Partly |
| Asian (e.g. Japanese zen, xiangqi-inspired) | Bamboo, rice paper, stone textures (CC0) | Needs distinct piece shapes | No good free commercial set found. Paid 3D set (CGTrader, TurboSquid) or a commissioned artist | No |
| Island / tropical | Sand, driftwood, palm textures (CC0) | Needs tiki or shell-style pieces | No good free commercial set found. Paid pack or commission | No |
| Medieval, fantasy, western, cyberpunk | CC0 textures | Fantasy/Celtic (MIT) cover some; others need paid packs | Mixed | Partly |

**Rendered piece pipeline (offline tool, not part of the app).** A Blender script in `tools\PieceRenderer\` loads one 3D chess model, applies a material, and renders the 12 piece images at 4K-ready size with transparent backgrounds, plus a `license.json`. One model × 20 materials = 20 piece sets. Blender is free, and its license does not apply to renders you make with it. Starting model: [Low Poly Chess Set v2](https://opengameart.org/content/low-poly-chess-set-v2) (CC BY 4.0, credit gubbins and JustinARay), or a paid high-detail model for a premium look. Renders are made by a script from human-made models and textures, so they meet the no-AI rule.

**Paid 3D models.** TurboSquid's royalty-free license allows renders of purchased models in online video, with no credit required, but forbids redistributing the model files ([license FAQ](https://www.turbosquid.com/help/en/articles/9937423-royalty-free-license-faq)). Only the rendered images go into the library, so this fits. Avoid models marked "editorial use only". CGTrader and similar stores need the same check per purchase.

**Commissioned sets.** For signature themes (Asian, island), a human artist making a set under a written commercial license gives a unique channel look that nobody else has. Budget is an open question.

**Gaps to fill:** distinct Asian and island piece shapes, more pixel-art sets, and a convincing flat 2D glass set. Everything else can be made free with the render pipeline.

**Asset record:** id, type (board, pieces, background image, background video, font), file path, style tags, source URL, license, attribution text, ai\_status, proof file. Piece sets are SVG so they scale to 4K without blurring.

**No AI art.** Every visual asset follows the No-AI promise: only verified human-made images, sets and textures are published, and placeholders are flagged and blocked by the publish check.

## Data sourcing and import plan

Claude helps find sources, set up the databases and load the data; the app tags everything it can automatically, and a "Needs review" queue shows what is left for you to fill in by hand.

### Games

1. **Starter pack (phase 1):** about 50 famous games written as a clean PGN file with descriptions, so playback can be tested early.
2. **Main historical and master library (phase 5):** download Lumbra's Gigabase PGN, import with annotations stripped, keep its SOURCE tag on every game.
3. **Modern elite events:** Lichess broadcast PGNs (CC0), added monthly with the same importer.
4. **Player alias seed list:** Claude prepares a JSON file mapping common spellings and online handles to canonical names for the top few hundred players, so auto-matching works from day one.
5. **Curated lists:** JSON files listing world championship matches, famous games and well-known tournaments, used for automatic tags.

**Automatic game tags:** era (from date), ECO opening family (from the ECO header or the moves), length bucket, decisive or draw, miniature, player and event (from headers), world championship and famous-game tags (from curated lists), online vs over-the-board (from source).

### Music

1. Claude builds a shopping list per music style: free tracks first (YouTube Audio Library, Incompetech, CC BY artists), then paid packs to fill gaps, each with its license checked against the rules in the Music library section.
2. You download tracks into an **Inbox** folder, one subfolder per source or pack, with a small `license.json` (source, license, attribution, link to proof).
3. The importer reads each file and its license file, copies the proof into the library, and creates the track record.

**Automatic track tags:** duration and loudness (measured from the file), title and artist (from file tags), style (from the subfolder or pack name), credit text (from `license.json`). BPM, mood and energy are left for you, or filled by optional analysis later.

### Images

Same Inbox pattern as music: one subfolder per source with a `license.json`; style tags (Pixel, Crisp HD, theme) from the folder name; dimensions checked so only 4K-ready backgrounds are offered for 4K output.

### Review queue

A screen lists items with missing or uncertain fields (unmatched player names, undated games, tracks without a style, images without credit) so you can fix them quickly. Nothing missing a license record can be used in a session.

## Session builder: length, speed and pairing

Length and speed cannot both be fixed for an arbitrary set of games, so one of them leads and the app solves for the other. By default length leads: you set the video length and a target speed, and the app picks and paces games and tracks so both end together.

### The conflict, in numbers

A session's chess time is roughly: plies × seconds per move, plus about 10 seconds per game for the title card, the final-position hold and the transition. At 1 move per second, 2 minutes holds about 110 plies, which is one or two games. At 1 move per 30 seconds, 10 seconds holds no moves at all, and 24 hours at 10 moves per second needs about 860,000 plies, roughly 10,000 games. The builder shows this live so impossible combinations are obvious before you start.

### Sliders

- **Length:** 10 seconds to 24 hours on a logarithmic slider (equal space for 10 s to 1 min, 1 to 10 min, 10 min to 1 h, 1 to 24 h), with a typed box for exact values like 2:00:00.
- **Speed:** 1 move per 30 seconds to 10 moves per second (a 300× range), also logarithmic, labeled in both "seconds per move" and "moves per second".
- A third control picks which one leads.

**Session options.** The usual flow is: pick a length and a music style, and the app builds a matching games playlist automatically. Optional controls narrow it further: game category (player, era, event, tag), game speed, visual style (Pixel, Crisp HD), theme or background, layout, track transition (crossfade or gap), and delay between games. Any option left on "Auto" is chosen by the app to suit the music style. Changing speed simply adds or removes games to keep the length.

| Mode | You fix | App computes | Good for |
| --- | --- | --- | --- |
| **Length leads** (default) | Length, target speed, filters | Which games, exact speed (within ±20% of target) | Uploads with a planned length ("4 hours") |
| Speed leads | Speed, playlist | Length (slider locks and shows it) | "Play this playlist at 1 move/2 s" |
| Playlist leads | Exact games, length | Speed (warns if outside 1/30 s to 10/s) | A themed set that must fit a slot |

### Edge cases

- **Too short for one game** (for example 10 seconds): play the game's final moves only ("finale mode", starting from the last N plies) or a famous position, with an on-screen "from move 31" note.
- **Filter runs out** (for example 4 hours of Origins-era games): offer to repeat games, widen the era, or slow the speed, and show how much is missing.
- **Live stream (open-ended):** length is "endless"; the app keeps queuing games and tracks from the chosen filters with no-repeat rules.

### Pairing algorithm (length leads)

1. Compute target plies = (length − overheads) ÷ target seconds per move.
2. Pick games from the filter (shuffled by default, since order matters less than total length) until their plies reach the target. Swap the last game for a shorter or longer one to land within 5%.
3. Set the exact speed so the games end at the requested length; keep it within ±20% of the target, otherwise go back to step 2.
4. Build the music list: pick tracks from the style until total music time is at least the length, applying no-repeat and energy-flow rules (avoid two high-energy tracks in a row).
5. Fit the ending: fade the last track over its final 8 to 15 seconds so it ends exactly with the closing card. Between tracks use a crossfade (0 to 6 seconds) or a short gap of silence (0 to 3 seconds), set by an option. Between games there is no pause, only a short adjustable delay (default 2 seconds) showing the result.
6. **Optional "one game per track" mode:** pace each game to its own track's length (each game gets its own speed, still within the slider limits), so game changes land on song changes. This feels the most "lofi".
7. Save the result as a Session: a fixed timeline of game segments and track segments, so the same video can be replayed and re-recorded identically (a seed makes shuffles repeatable).

### Avoiding repeats

The app keeps a usage history of every game, track and background used in any session (recorded or streamed). When building a session it prefers items never used before, then items used longest ago. A game is never repeated within a video or within 24 hours of a stream, and a track not within its no-repeat window. If a filter is too small to avoid repeats, the builder says so before you start.

### Pacing options

- **Even pacing:** every move gets the same time.
- **Natural pacing \[Assumption: nice to have\]:** opening book moves go faster; captures, checks and the final moves slow down slightly. Average speed still matches the target.

## Playback screen and layouts

Playback runs in a separate "Stage" window at a fixed 3840×2160 (4K), with 1920×1080 as a fallback for slower PCs, with no window chrome, while you control it from the main window. OBS captures only the Stage, so menus and the mouse never appear on video.

### Stage elements

- **Board:** animated piece slides (150 to 400 ms, shortened automatically at high speeds), last-move highlight, check highlight, optional coordinates. At 10 moves per second animation is turned off and pieces jump.
- **Move list:** two columns (White, Black) with move numbers; each move appears as it is played and the current move is bold. The list auto-scrolls to keep the current move visible.
- **Game card:** players, ratings, event, site, date and result. Shown as a title card for 3 seconds at the start, then as a small header; the result shows only when the game ends. No chess clocks are shown.
- **Now playing:** track title and artist in a corner (needed anyway for CC BY credit on streams).
- **Optional extras \[Assumption: later phases\]:** captured pieces, a game progress bar, a session progress bar, a channel logo or watermark, a "next up" teaser.

**Move sound (optional):** a soft click on each move, off by default, with its own volume. It is skipped automatically above about 4 moves per second so it never becomes a buzz.

**Notation style (option):** standard letters (Nf3, Qxd5) or figurine notation with piece symbols (♘f3, ♕xd5), chosen per session or per theme.

### Layouts

A layout is a saved arrangement of these elements on the 16:9 canvas. Presets:

| Preset | Board | Move list | Background |
| --- | --- | --- | --- |
| Classic right | Left-center | Right column | Full-screen behind everything |
| Classic left | Right-center | Left column | Full-screen behind |
| Top / bottom | Center | One horizontal strip above or below | Full-screen behind |
| Split players | Center | White's moves on one side, Black's on the other | Full-screen behind |
| Side scene | One half of the screen | Under the game card | Other half as a framed scene (a café window, a desert at dusk) |
| Minimal | Center | Hidden | Full-screen, blurred |
| Vertical 9:16 Shorts (required) | Top | Bottom | Behind |

Each element's position, size, opacity, corner radius, shadow and font are adjustable, and a layout can be saved as a new preset. **\[Assumption\]** v1 ships presets with a few sliders; a full drag-and-drop layout editor comes later.

### Themes

A theme = layout + board + piece set + background + fonts + colors. Themes can be linked to a music style so "Cyberpunk lofi" automatically picks a neon board and a night-city background. The theme can rotate per game or per track during long videos to keep things visually fresh.

### Visual styles

A visual style changes how the whole Stage is drawn, independent of the layout and theme. v1 ships two styles; the others are proposed for later phases.

| Style | Look | How it is built | Phase |
| --- | --- | --- | --- |
| **Crisp HD** | Sharp vector pieces, smooth gradients, clean modern fonts, soft shadows | SVG pieces and boards drawn at full 1080p or 4K | v1 |
| **Pixel** | Chunky 16-bit pixel-art board, pieces and fonts; pieces snap rather than glide | The Stage is drawn on a small canvas (480×270) and scaled up 8× to 4K with nearest-neighbor scaling, so every pixel stays square. Needs pixel-art piece sets and backgrounds | v1 |
| Retro CRT / VHS | Scanlines, slight color bleed, film grain, a VHS timestamp | Crisp or Pixel style plus a post-processing shader layer | Later |
| Sketchbook | Hand-drawn ink pieces on paper texture, a pencil-written move list | Hand-drawn piece set, paper backgrounds, handwriting font | Later |
| Neon synthwave | Glowing outlines, dark grid board, purple and cyan palette | Crisp style plus glow effects; pairs with cyberpunk lofi | Later |
| Cozy tabletop | Photo-real wooden board and Staunton pieces, warm lamp light | Rendered piece images and wood textures | Later |

Each asset is tagged with the styles it suits (a pixel-art café background only appears in Pixel style), and fonts are chosen per style.

### On-screen credits

Every session credits music and background artists both on screen and in the description.

- **Now playing:** when each track starts, a lower-third shows "Music: Title by Artist" plus the license (for example "CC BY 4.0") for about 10 seconds, then shrinks to a small persistent line.
- **Background credit:** "Art: Title by Artist" in a corner, shown when a background appears, using the same pattern.
- **Closing card:** a short credit roll of every track and image used, at the end of recorded videos.
- **Live streams:** the persistent line stays on screen the whole time, since viewers join at any point.
- Credit text comes from each asset's attribution field; assets with no credit required can still be credited by choice.

### YouTube Shorts (required)

Shorts are a first-class output, not a later add-on. A Shorts session uses a vertical Stage and its own rules.

- **Canvas:** 2160×3840 (vertical 4K), 1080×1920 as a fallback. YouTube treats vertical or square videos up to **3 minutes** as Shorts ([YouTube Help](https://support.google.com/youtube/answer/15424877?hl=en)).
- **Length:** the length slider is capped at 3:00 in Shorts mode. Finale mode (the last moves of a famous game) and miniatures are the natural fit.
- **Layout:** board in the upper half, a compact move list below, game card at the top, credits and watermark kept clear of the areas YouTube covers with its buttons and caption.
- **Music rule:** YouTube blocks any Short over 1 minute that has an active copyright claim of any type, so Shorts only use tracks marked low Content ID risk (or whitelisted paid tracks). The builder enforces this.
- **Batch export \[nice to have\]:** queue several Shorts (for example ten famous finishes) and record them back to back, each with its own export folder.

## Output: recording, export and streaming

OBS captures the Stage window and the app's own audio; the app can also drive OBS directly so a session starts and stops recording by itself.

### Three output modes

The control window has an **Output** picker with three modes. All three play the same saved session timeline, so a video looks identical whichever way it is made.

| Mode | What happens | Buttons | Best for |
| --- | --- | --- | --- |
| **Record with OBS** | The app plays the session on the Stage in real time and tells OBS to start and stop recording | Record (Start/Stop disabled) | Seeing exactly what you get; same path as the stream |
| **Export video** | The app renders the session off-screen straight to an MP4 file, no OBS needed | Export, with a progress bar and Cancel | Long uploads and Shorts batches, unattended, PC stays usable |
| **Live stream** | Runs continuously in endless mode on the Stage while OBS streams | **Start** and **Stop**, enabled only in this mode | The 24/7 stream |

**Live stream controls.** Start begins endless mode and, if OBS automation is on, tells OBS to start streaming after the countdown. Stop offers "Stop after this game" (default, ends on the result card and fades the music) or "Stop now". Both buttons are greyed out in the other two modes, and switching modes is locked while a stream is running.

### Direct video export

1. **Frames:** the Stage is rendered off-screen at the output size (3840×2160 or 2160×3840 for Shorts) and frame rate, using the same drawing code as the live Stage. A frame is redrawn only when something changes (a piece moving, an overlay fading); unchanged frames are reused, so at normal speeds most frames cost almost nothing.
2. **Audio:** the session's tracks, crossfades, fades and optional move clicks are mixed offline with NAudio into one WAV file, leveled to −14 LUFS.
3. **Encoding:** frames are piped to FFmpeg, which encodes on the GPU with NVIDIA NVENC and muxes the audio into an MP4. Defaults: HEVC on the RTX 3070 laptop, AV1 or HEVC on the RTX 5070 desktop (RTX 30 cards cannot encode AV1), high-quality constant-quality mode, 60 fps.
4. **Output:** the MP4 lands in the session's export folder next to `youtube.txt`, credits and chapters.

**Speed \[estimate\]:** faster than real time at normal move speeds because static frames are reused; close to real time at 10 moves per second, where every frame changes. The acceptance test measures it.

**Reliability:** export writes to a temporary file and renames it only when finished, checks the output's duration against the session length, and keeps a log, so a failed or cancelled export never leaves a broken file that looks complete.

**Reliability tips for OBS recording:** record to MKV (a crash doesn't corrupt the file) and remux to MP4 afterwards; OBS can record and stream at the same time if you want a VOD of the stream.

### Setup the app expects

- **Video:** OBS "Window Capture" on the Stage window, canvas and output at 3840×2160 (4K), 60 fps by default, with 30 fps as an option for slower PCs or smaller files.
- **Audio:** OBS "Application Audio Capture" on ChessLoFi only, so system sounds and notifications never reach the video.
- **Loudness:** the app levels every track to about −14 LUFS (YouTube's playback target) so volume stays even across tracks.

### OBS automation

OBS 28 and later include obs-websocket. The app connects to it and, when you press Start, can: switch to a ChessLoFi scene, start recording or streaming, play the session, then stop recording a few seconds after the closing card. A 5-second countdown before playback gives OBS time to settle.

### Recorded videos

- After each session the app writes an export folder: the session file (to re-record identically), a credits block for the description, and YouTube chapter timestamps ("0:00 Morphy vs Duke of Brunswick, Paris 1858"), which help viewers and search.
- A 5-second countdown before playback and a few seconds of hold after the closing card give clean edit points.

### Automatic YouTube metadata

For every recorded video and Short the export folder also gets a ready-to-paste `youtube.txt`:

- **Title** (up to 100 characters) from a template per session type, e.g. "4 Hours of Western Lofi • Romantic-Era Chess Classics | Lofi Chess Café".
- **Description** (up to 5,000 characters): a short intro, chapters with timestamps, the full credit list, and the channel's standard links.
- **Tags** filled to YouTube's 500-character limit from the session's players, events, eras, openings, music style and evergreen terms ("lofi", "chess", "study music").
- **Hashtags:** 3 to 5 in the description; YouTube shows only the first three by the title and ignores all hashtags if a video has more than 60 ([YouTube Help](https://support.google.com/youtube/answer/6390658?hl=en)).
- Templates live in editable text files so wording can be tuned without code.

**\[Note\]** Tags are generally understood to play a small role in discovery compared with the title, thumbnail and description, so the title and thumbnail templates matter more. Automatic upload through the YouTube API is a possible later feature.

### Live streaming

- Endless mode keeps queuing games and tracks; the Stage never shows an empty state.
- The app must run unattended for 24+ hours: no memory growth, automatic recovery if a track file is missing, and a log of what played when (needed to answer any copyright claim).
- An optional text file or OBS text source shows "now playing" and the current game for viewers.
- **\[Verify\]** YouTube does not keep a replay of live streams longer than 12 hours, so long streams may need splitting if you want VODs.
- No viewer interaction in v1. Stretch goal: if ChessLoFi is ever hosted as a website, viewers could vote on the next era or style.

**Endless mode genre rotation.** The stream keeps building new sessions forever. Every so often (default every 2 hours, adjustable, or every N tracks) it moves to a different music style, and the matching theme, background and game category change with it, with a smooth crossfade. A rotation list says which styles to cycle through and in what order (or shuffled).

## Channel branding: Lofi Chess Café

The channel is **Lofi Chess Café**. The final logo, watermark, banner, cards and nine thumbnail templates are in the [branding page](https://claude.ai/artifact/2bo4FasVZ9utRDt4FjR7iP), with source files in the project's `branding` folder. The knight in the logo is AI-generated by Obediah: a deliberate exception to the No-AI promise, decided by Obediah, that covers all channel branding.

**Brand files the app uses** (copy into `ChessLoFi.App/Branding/`):

| Use | File in `branding/` | Size |
| --- | --- | --- |
| Logo (title and closing cards) | `logo/final/lofi-chess-cafe-logo.svg` (PNG at 98, 512, 800, 1024 px) | Vector |
| On-screen watermark | `logo/final/lofi-chess-cafe-watermark.svg` (PNG at 64, 150 px) | Vector |
| Intro card | `templates/intro-card-3840x2160.png` (HTML source at 1920×1080) | 4K |
| Closing card | `templates/end-card-3840x2160.png` | 4K |
| Shorts card | `templates/shorts-card-1080x1920.png` | Vertical |
| Channel banner | `templates/banner-2560x1440.png` | YouTube banner |
| Thumbnails | `templates/thumbnails/t1` to `t9` (sunset classic, night study, retro CRT, amber café, historical, long mix, versus, pastel study, championship) | 1280×720 |

The thumbnail templates are HTML, so the app can later fill in the game, players and length and render a thumbnail per video **\[later phase\]**.

**Slots in the app:** all branding lives in one editable `branding.json` plus the image files above: channel name, logo, watermark image, position (any corner), size and opacity, palette, and fonts. The watermark, title card, closing card and description template read from it.

## Defaults and file locations

Every value below is a **\[Default\]**: Claude Code implements it as written and stores it in `settings.json` so it can be changed without code.

### Default values

| Setting | Default | Range / options |
| --- | --- | --- |
| Output resolution | 3840×2160 landscape; 2160×3840 Shorts | 1920×1080 / 1080×1920 fallback |
| Frame rate | 60 fps | 30 or 60 |
| Session length | 1 hour (Shorts: 60 s) | 10 s to 24 h (Shorts: up to 3:00) |
| Game speed | 1 move every 2 s | 1 per 30 s to 10 per s |
| Lead mode | Length leads | Length, Speed, Playlist |
| Speed flex when fitting | ±20% | 0 to 50% |
| Title card per game | 3 s | 0 to 10 s |
| Final position + result hold | 4 s | 0 to 15 s |
| Delay before next game | 2 s | 0 to 10 s |
| Piece animation | 250 ms (off above 4 moves/s) | 0 to 600 ms |
| Track transition | Crossfade 3 s | Crossfade 0 to 6 s, or gap 0 to 3 s |
| Loudness target | −14 LUFS | −20 to −9 |
| Move click | Off | On / off, volume |
| Notation | Letters (Nf3) | Letters / figurines |
| Visual style | Crisp HD | Crisp HD, Pixel |
| Layout | Classic right | All presets |
| Track no-repeat window | 50 tracks | 0 to 500 |
| Game no-repeat | Never within a video; not within 24 h on stream; prefer never-used | Hours |
| Genre rotation (stream) | Every 2 h, shuffled | 30 min to 12 h, or every N tracks |
| AI assets | Excluded | Always excluded, no setting |
| "Unknown" AI status | Blocked from publishing until verified human | Fixed |
| Watermark | Bottom-right, 64 px tall at 1080p scale, 60% opacity | Any corner, size, opacity |
| Now-playing lower third | 10 s, then small persistent line | 0 to 30 s |
| OBS websocket | `localhost:4455`, password in settings | — |

**Output defaults:** mode Record with OBS; Export video uses MP4, HEVC on NVENC at constant quality (AV1 selectable on RTX 40/50 cards), 60 fps, audio AAC 320 kbps; Live stream stops "after this game" unless "Stop now" is chosen.

### File locations

All user data lives under one library folder, default `Documents\LofiChessCafe\`, chosen on first run:

```
LofiChessCafe\
  library.db            SQLite database (games, players, tracks, assets, history)
  settings.json         all defaults above
  branding.json         channel name, logo, watermark, palette, fonts
  Layouts\*.json        layout presets
  Themes\*.json         themes (layout + board + pieces + background + fonts)
  Templates\            YouTube title/description/tag templates (.txt)
  Inbox\Music\<source>\ new tracks + license.json
  Inbox\Images\<source>\ new images + license.json
  Inbox\Games\          PGN files to import
  Media\                imported tracks, images, piece sets, license proofs
  Sessions\*.json       saved session timelines (replayable)
  Exports\<date-title>\ youtube.txt, credits, chapters, session copy
  Logs\                 app log + play log (what played when)
```

### license.json format

```json
{
  "source": "Incompetech",
  "license": "CC BY 4.0",
  "licenseUrl": "https://creativecommons.org/licenses/by/4.0/",
  "attribution": "Music by Kevin MacLeod (incompetech.com), CC BY 4.0",
  "requiresAttribution": true,
  "aiStatus": "human",
  "contentIdRisk": "low",
  "proofFile": "license-page.pdf",
  "style": "jazzy"
}
```

One `license.json` per Inbox subfolder applies to every file in it; a file named `<track>.license.json` overrides it for one file.

## Decisions and open questions

No open question blocks the build. Each one below has a default that Claude Code uses until the owner says otherwise.

**Decided so far:** Windows only, WPF on .NET 10; code kept simple and human-readable; two visual styles minimum, Pixel and Crisp HD; credit music and background artists on screen and in the description; paid music packs are acceptable; three output modes: Record with OBS, Export video (direct MP4, its own phase after OBS recording works) and Live stream (run continuously, Start/Stop enabled only in that mode); 4K at 60 fps (30 optional); YouTube Shorts required; no AI-generated music or images in anything published, a firm rule and selling point (AI only for building the app and generating videos; flagged placeholders allowed during development); optional soft move click, off by default; branding done as Lofi Chess Café; on screen show players, event, date, now playing and the result at the end, no clocks; the app picks games to fit length and style (order doesn't matter); short delay between games, crossfade or gap option between tracks; no viewer interaction (stretch goal if hosted on a website); no engine analysis; auto-tagging with manual fill-in; Claude helps source and load games and music; 24/7 stream runs on the RTX 5070 desktop; endless mode rotates genres automatically; auto-generated YouTube title, description, chapters and maxed-out tags; letter or figurine notation option; avoid repeats; session presets are a stretch goal.

**Branding**

- [x] Channel name: Lofi Chess Café

**Chess content**

- [ ] Origins era (1475 to 1799). **Default:** included, with uncertain-date games flagged.
- [ ] Library size at first. **Default:** curated subset (famous games plus top players); full import available as an option.
- [ ] Short game descriptions on screen. **Default:** optional description field, empty unless filled in; shown on the title card when present.
- [ ] Online games. **Default:** imported and tagged "online"; session filters show over-the-board games only unless online is ticked.
- [ ] Finale mode for clips too short for a full game. **Default:** on.

**Music**

- [ ] Launch styles. **Default:** chillhop, jazzy, rainy, cyberpunk, western, medieval, piano (styles are just tags, so more can be added any time).
- [ ] Music pack budget. Not needed for the build; affects only what gets loaded.
- [ ] Budget for paid 3D piece sets or a commissioned artist for Asian and island themes. Not needed for the build. **Default:** start with the free render pipeline.

**Visuals and stream**

- [ ] Which later visual styles to build first. **Default:** Retro CRT/VHS (it reuses the existing styles plus one shader).
- [ ] YouTube Studio hand-off. **Default:** `youtube.txt` in the export folder plus a "Copy" button for each field.

## Build plan

Nine phases, each ending in something the owner can run and look at. A phase is done only when every acceptance criterion passes.

0. **Setup.** Solution and projects (structure below), Git repo, README, `settings.json` loading with all defaults, logging to `Logs\`, first-run library folder picker.
   - Accept: `dotnet build` and `dotnet test` pass; the app opens an empty control window; the library folder is created with the layout in File locations.
1. **Chess core.** Board model, legal move generator, SAN parser and writer, PGN reader (streaming), PGN tag mapping, SQLite schema for games, players and events; import of a 50-game starter pack.
   - Accept: move-generator perft tests match known counts from the start position to depth 4; castling, en passant, promotion and check/mate detection covered by tests; all 50 starter games replay legally; a malformed PGN lands in the import log without crashing.
2. **Stage playback.** 4K Stage window (separate, borderless), Crisp HD style, board with animation, two-column move list with the current move bold and auto-scroll, game card, result shown at the end, notation option, optional move click; PieceSet and BoardTheme loading with two piece sets and three board schemes, swappable from settings.
   - Accept: one game plays start to finish at 1 move/30 s, 1 move/2 s and 10 moves/s without stutter; OBS Window Capture at 3840×2160 60 fps shows only the Stage; 1080p fallback works.
3. **Music.** Inbox import with `license.json`, track table, loudness measurement, NAudio playback, crossfade or gap, now-playing lower third and background credit.
   - Accept: a file without a license record is refused with a clear message; 10 tracks play back to back with the chosen transition and even loudness; on-screen credit text matches each track's attribution.
4. **Session builder.** Length and speed sliders (logarithmic), three lead modes, session options, pairing algorithm, finale mode, repeat avoidance with usage history, saved session JSON, export folder with credits, chapters and `youtube.txt` (title, description, tags up to 500 characters, 3 to 5 hashtags).
   - Accept: "2 min, cyberpunk, Carlsen" and "4 h, western, Romantic era" both end within 1 second of the target; replaying a saved session gives the identical timeline; no game repeats inside a session; the generated tag list never exceeds 500 characters; the publish check blocks Record, Export and Live stream while any placeholder or non-human asset is in the session, and names it.
5. **Library at scale.** Lumbra's Gigabase and Lichess broadcast import, player alias matching with the seed list, duplicate detection, auto-tagging, smart playlists, library browser, review queue.
   - Accept: a 1-million-game PGN imports without running out of memory; a player search returns in under 1 second; duplicates are skipped; unmatched names appear in the review queue.
6. **Looks, Shorts and branding.** Layout presets, themes, Pixel style, full board and piece catalog (import, previews, picker, Auto and rotation, material and theme tags, textured boards with frames and surrounds), the Blender piece-render tool, background images and video loops, Shorts mode (vertical canvas, 3:00 cap, low-risk music only), `branding.json`, watermark, intro and closing cards from the branding files.
   - Accept: every layout preset renders correctly at 4K and in Shorts; Pixel style shows square pixels with no blur; a Shorts session refuses medium- or high-risk tracks; the watermark appears where `branding.json` says.
7. **OBS and 24/7 streaming.** Output picker with three modes (Record with OBS, Export video shown as coming in phase 8, Live stream), Start/Stop buttons enabled only in Live stream mode with "stop after this game" and "stop now", obs-websocket automation (scene, start/stop recording or streaming), countdown, endless mode with genre rotation, play log, recovery from missing files.
   - Accept: a 24-hour soak test on the RTX 5070 desktop runs with no crash, stable memory, no game repeated within 24 hours, and genre changes every 2 hours; a deleted track file is skipped and logged without stopping the stream.

8) **Direct video export.** New `ChessLoFi.Export` project: off-screen Stage rendering at 4K and Shorts sizes, frame reuse when nothing changes, offline audio mix with NAudio, FFmpeg pipe with NVENC (HEVC default, AV1 on RTX 40/50 cards), temp-file-then-rename, progress bar and Cancel, batch export of a queue of sessions.
   - Accept: a 10-minute 4K60 session exports to an MP4 whose duration is within 1 frame of the session length; audio and moves stay in sync start to end; the exported video matches an OBS recording of the same saved session side by side; a 4-hour export finishes on the RTX 5070 desktop faster than real time at 1 move per 2 s (speed reported in the log); Cancel leaves no partial MP4 behind; a 5-Short batch exports unattended.

**Later:** layout editor, saved session presets (stretch goal), automatic YouTube upload, viewer interaction (stretch goal, if hosted on a website).

### Solution structure

```
ChessLoFi.sln
  src\
    ChessLoFi.Core\        no UI, no database: the logic
      Chess\               Board, Move, MoveGenerator, SanParser, PgnReader
      Sessions\            SessionBuilder, PairingAlgorithm, Timeline, RepeatPolicy
      Metadata\            YouTubeTextBuilder, ChapterBuilder, CreditBuilder
      Settings\            AppSettings, BrandingSettings (JSON models)
    ChessLoFi.Data\        SQLite (EF Core): entities, LibraryDbContext, importers
      Import\              PgnImporter, MusicImporter, ImageImporter, AliasMatcher, AutoTagger
    ChessLoFi.Audio\       NAudio: Player, Crossfader, LoudnessMeter
    ChessLoFi.Obs\         obs-websocket client (small, optional at runtime)
    ChessLoFi.Export\      off-screen frames, audio mixdown, FFmpeg pipe (phase 8)
    ChessLoFi.App\         WPF
      Control\             main window: library, session builder, settings, review queue
      Stage\               Stage window, BoardView, MoveListView, GameCard, Overlays
      Styles\              CrispHd, Pixel (resource dictionaries + render settings)
      Branding\            logo, watermark, cards (copied from project branding files)
  tests\
    ChessLoFi.Core.Tests\  perft, SAN, PGN, pairing, timing, metadata limits
    ChessLoFi.Data.Tests\  import, aliases, duplicates
  samples\
    starter-games.pgn      50 famous games
    player-aliases.json    seed alias list
    curated-lists\         world championships, famous games, events
  docs\
    design.md              this document
```
