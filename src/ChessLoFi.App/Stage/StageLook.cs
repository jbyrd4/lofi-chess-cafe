// The current look of the Stage: piece images and board colors, ready for WPF to draw.
// Images are loaded once and frozen, which makes them cheap to draw 60 times a second.

using System.Windows.Media;
using System.Windows.Media.Imaging;
using ChessLoFi.Core.Assets;
using ChessLoFi.Core.Chess;

namespace ChessLoFi.App.Stage;

public class StageLook
{
    private readonly Dictionary<Piece, ImageSource> pieceImages = new();

    public StageLook(PieceSet pieces, BoardTheme board, bool showCoordinates)
    {
        PieceSet = pieces;
        Board = board;
        ShowCoordinates = showCoordinates;

        foreach (PieceColor color in Enum.GetValues<PieceColor>())
        {
            foreach (PieceType type in Enum.GetValues<PieceType>())
            {
                var piece = new Piece(type, color);
                var image = new BitmapImage();
                image.BeginInit();
                image.UriSource = new Uri(pieces.ImageFile(piece), UriKind.Absolute);
                image.CacheOption = BitmapCacheOption.OnLoad; // read now, don't keep the file locked
                image.EndInit();
                image.Freeze();
                pieceImages[piece] = image;
            }
        }

        LightSquare = Brush(board.LightSquare);
        DarkSquare = Brush(board.DarkSquare);
        Border = Brush(board.Border);
        Coordinates = Brush(board.Coordinates);
        LastMove = Brush(board.LastMoveHighlight);
        Check = Brush(board.CheckHighlight);
    }

    public PieceSet PieceSet { get; }
    public BoardTheme Board { get; }
    public bool ShowCoordinates { get; }

    public Brush LightSquare { get; }
    public Brush DarkSquare { get; }
    public Brush Border { get; }
    public Brush Coordinates { get; }
    public Brush LastMove { get; }
    public Brush Check { get; }

    /// <summary>True if anything on screen is a placeholder, so the Stage shows the PLACEHOLDER tag.</summary>
    public bool HasPlaceholder => PieceSet.IsPlaceholder;

    public ImageSource Image(Piece piece) => pieceImages[piece];

    private static Brush Brush(string color)
    {
        var brush = new SolidColorBrush((Color)ColorConverter.ConvertFromString(color));
        brush.Freeze();
        return brush;
    }
}
