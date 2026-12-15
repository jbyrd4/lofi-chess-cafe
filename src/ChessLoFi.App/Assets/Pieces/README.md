# Built-in piece sets

Each folder is one set: 12 PNG images (`wK.png` … `bP.png`, 512×512, transparent), a
`license.json` and the license text. The `source/` folder keeps the artist's original SVGs.

The PNGs were rendered from those SVGs with a headless browser at 512 px, which stays sharp on
a 4K board (a square there is about 240 px). WPF can't draw SVG without an extra library, so
using PNGs keeps the app free of one.

| Set | Artist | License |
| --- | --- | --- |
| chessnut | Alexis Luengas | Apache 2.0 |
| fantasy | Maurizio Monge | MIT |

To add a set without changing code, put a folder with the same layout in the library's
`Media\Pieces` folder; it appears in the piece set list on the next start. Sets with a
non-commercial ("NC"), no-derivatives ("ND") or AGPL license, or marked as AI-made, are refused.
