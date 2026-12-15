// Reads the width and height of a PNG or JPEG from its header, without loading the image,
// so the importer can tell which backgrounds are big enough for 4K.

namespace ChessLoFi.Core.Assets;

public static class ImageSize
{
    public static (int Width, int Height)? Read(string path)
    {
        using var file = File.OpenRead(path);
        var header = new byte[26];
        if (file.Read(header, 0, header.Length) < 24)
            return null;

        // PNG: 8-byte signature, then the IHDR chunk with width and height as big-endian ints.
        if (header[0] == 0x89 && header[1] == 'P' && header[2] == 'N' && header[3] == 'G')
            return (BigEndian32(header, 16), BigEndian32(header, 20));

        // JPEG: walk the segments until a "start of frame" marker, which holds the size.
        if (header[0] == 0xFF && header[1] == 0xD8)
        {
            file.Position = 2;
            var buffer = new byte[9];
            while (file.Read(buffer, 0, 4) == 4)
            {
                if (buffer[0] != 0xFF)
                    return null;
                int marker = buffer[1];
                int length = (buffer[2] << 8) | buffer[3];
                bool isStartOfFrame = marker is >= 0xC0 and <= 0xCF and not 0xC4 and not 0xC8 and not 0xCC;
                if (isStartOfFrame)
                {
                    if (file.Read(buffer, 0, 5) < 5)
                        return null;
                    return ((buffer[3] << 8) | buffer[4], (buffer[1] << 8) | buffer[2]);
                }
                file.Position += length - 2;
            }
        }
        return null;
    }

    private static int BigEndian32(byte[] b, int i) => (b[i] << 24) | (b[i + 1] << 16) | (b[i + 2] << 8) | b[i + 3];
}
