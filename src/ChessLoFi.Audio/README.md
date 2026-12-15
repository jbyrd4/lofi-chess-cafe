# ChessLoFi.Audio

Sound output with NAudio (MIT). Windows only, but its tests also run on Linux because they mix
to memory instead of a sound card.

| File | What it does |
| --- | --- |
| `PlaylistSampleProvider.cs` | Mixes a list of tracks into one 48 kHz stereo stream, following a `MusicTimeline` (crossfade or gap) and each track's loudness gain |
| `MusicPlayer.cs` | Plays that stream on the default sound device and reports the position, so the Stage can show what is playing |
| `NAudioAnalyzer.cs` | Reads an MP3 or WAV file and measures its length and loudness for the importer |

Which track plays when is decided in `ChessLoFi.Core/Music/MusicTimeline.cs`, so the video
export in phase 8 can use the same timing.
