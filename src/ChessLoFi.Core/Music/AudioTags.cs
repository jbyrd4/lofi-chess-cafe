// Reads title, artist and album from a music file, so imported tracks are named correctly.
//
// Supports ID3v2 tags (MP3) — the common case for downloaded music. Anything else falls back to
// the file name, read as "Artist - Title". A full tag library would add a dependency (the
// popular one is LGPL), and this covers what the Inbox needs.

using System.Text;

namespace ChessLoFi.Core.Music;

public record AudioTags(string Title, string? Artist, string? Album)
{
    public static AudioTags Read(string path)
    {
        var fromFile = FromFileName(path);
        try
        {
            if (Path.GetExtension(path).Equals(".mp3", StringComparison.OrdinalIgnoreCase))
            {
                var id3 = ReadId3v2(path);
                if (id3 != null)
                {
                    return new AudioTags(
                        id3.GetValueOrDefault("TIT2") ?? fromFile.Title,
                        id3.GetValueOrDefault("TPE1") ?? fromFile.Artist,
                        id3.GetValueOrDefault("TALB"));
                }
            }
        }
        catch (IOException)
        {
            // Unreadable tags are not a reason to refuse a track.
        }
        return fromFile;
    }

    /// <summary>"Kevin MacLeod - Fluffing a Duck.mp3" gives artist and title; otherwise the name is the title.</summary>
    public static AudioTags FromFileName(string path)
    {
        string name = Path.GetFileNameWithoutExtension(path).Replace('_', ' ').Trim();
        int dash = name.IndexOf(" - ", StringComparison.Ordinal);
        return dash > 0
            ? new AudioTags(name[(dash + 3)..].Trim(), name[..dash].Trim(), null)
            : new AudioTags(name, null, null);
    }

    private static Dictionary<string, string>? ReadId3v2(string path)
    {
        using var file = File.OpenRead(path);
        var header = new byte[10];
        if (file.Read(header, 0, 10) < 10 || header[0] != 'I' || header[1] != 'D' || header[2] != '3')
            return null;

        int version = header[3]; // 3 = ID3v2.3, 4 = ID3v2.4
        int tagSize = SyncSafe(header, 6);
        var tag = new byte[tagSize];
        int read = file.Read(tag, 0, tagSize);

        var frames = new Dictionary<string, string>();
        int pos = 0;
        while (pos + 10 <= read)
        {
            string id = Encoding.ASCII.GetString(tag, pos, 4);
            if (id[0] == '\0')
                break; // padding
            int size = version >= 4 ? SyncSafe(tag, pos + 4) : BigEndian(tag, pos + 4);
            int dataStart = pos + 10;
            if (size <= 0 || dataStart + size > read)
                break;

            if (id is "TIT2" or "TPE1" or "TALB")
                frames[id] = DecodeText(tag.AsSpan(dataStart, size));
            pos = dataStart + size;
        }
        return frames.Count > 0 ? frames : null;
    }

    private static string DecodeText(ReadOnlySpan<byte> data)
    {
        if (data.Length < 2)
            return "";
        Encoding encoding = data[0] switch
        {
            1 => Encoding.Unicode,           // UTF-16 with byte order mark
            2 => Encoding.BigEndianUnicode,
            3 => Encoding.UTF8,
            _ => Encoding.Latin1,
        };
        string text = encoding.GetString(data[1..]);
        return text.Trim('\0', '﻿', ' ');
    }

    private static int SyncSafe(byte[] b, int i) => (b[i] << 21) | (b[i + 1] << 14) | (b[i + 2] << 7) | b[i + 3];

    private static int BigEndian(byte[] b, int i) => (b[i] << 24) | (b[i + 1] << 16) | (b[i + 2] << 8) | b[i + 3];
}
