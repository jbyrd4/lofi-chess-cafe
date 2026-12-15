// Draws the board: squares, coordinates, last-move and check highlights, and the pieces,
// including pieces that are partway through a slide.
//
// It is built in code (not XAML) because it is a grid of 64 squares and up to 32 pieces
// that are repositioned every frame. Piece images are kept in a pool and reused, so drawing
// 60 frames a second creates no garbage.

using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Shapes;
using ChessLoFi.Core.Chess;
using ChessLoFi.Core.Playback;

namespace ChessLoFi.App.Stage;

public class BoardView : Grid
{
    private readonly double boardSize;
    private readonly double squareSize;
    private readonly Border frame = new();
    private readonly Canvas squares = new();
    private readonly Canvas highlights = new();
    private readonly Canvas pieces = new();
    private readonly Canvas coordinates = new();
    private readonly Rectangle[] squareShapes = new Rectangle[64];
    private readonly Rectangle lastFrom = new();
    private readonly Rectangle lastTo = new();
    private readonly Rectangle check = new();
    private readonly List<Image> piecePool = new();
    private StageLook? look;

    /// <param name="boardSize">Width and height of the 64 squares, in Stage units (the Stage is 1920×1080 units).</param>
    public BoardView(double boardSize)
    {
        this.boardSize = boardSize;
        squareSize = boardSize / 8;

        var inner = new Grid { Width = boardSize, Height = boardSize, ClipToBounds = false };
        inner.Children.Add(squares);
        inner.Children.Add(highlights);
        inner.Children.Add(pieces);
        inner.Children.Add(coordinates);
        frame.Child = inner;
        Children.Add(frame);

        for (int square = 0; square < 64; square++)
        {
            var shape = new Rectangle { Width = squareSize, Height = squareSize };
            Place(shape, square);
            squares.Children.Add(shape);
            squareShapes[square] = shape;
        }

        foreach (Rectangle highlight in new[] { lastFrom, lastTo, check })
        {
            highlight.Width = squareSize;
            highlight.Height = squareSize;
            highlight.Visibility = Visibility.Collapsed;
            highlights.Children.Add(highlight);
        }

        // Pieces are drawn from 512 px images at about 112 to 240 px, so smooth scaling matters.
        RenderOptions.SetBitmapScalingMode(pieces, BitmapScalingMode.HighQuality);
    }

    public void ApplyLook(StageLook newLook)
    {
        look = newLook;
        frame.Background = look.Border;
        frame.Padding = new Thickness(squareSize * look.Board.BorderWidth);
        frame.CornerRadius = new CornerRadius(squareSize * 0.08);

        for (int square = 0; square < 64; square++)
        {
            bool light = (Square.File(square) + Square.Rank(square)) % 2 == 1;
            squareShapes[square].Fill = light ? look.LightSquare : look.DarkSquare;
        }

        lastFrom.Fill = look.LastMove;
        lastTo.Fill = look.LastMove;
        check.Fill = look.Check;
        DrawCoordinates();
    }

    /// <summary>Shows a position, with the latest move's pieces partway along their slide.</summary>
    /// <param name="before">The position before the latest move (or the only position, if none).</param>
    /// <param name="after">The position after the latest move.</param>
    /// <param name="lastMove">The latest move, or null at the start.</param>
    /// <param name="progress">0 to 1 along the slide; 1 means the move has landed.</param>
    public void Show(Board before, Board after, Move? lastMove, double progress)
    {
        if (look == null)
            return;

        int used = 0;
        if (lastMove is Move move && progress < 1)
        {
            // Mid-slide: draw the old position without the moving pieces, then the moving
            // pieces in between. A captured piece stays visible until it is covered.
            List<SlidingPiece> sliding = MoveAnimation.For(before, move);
            var fromSquares = sliding.Select(s => s.From).ToHashSet();
            for (int square = 0; square < 64; square++)
            {
                if (before[square] is Piece piece && !fromSquares.Contains(square))
                    DrawPiece(ref used, piece, Square.File(square), Square.Rank(square));
            }

            double eased = MoveAnimation.Ease(progress);
            foreach (SlidingPiece slide in sliding)
            {
                double file = Square.File(slide.From) + (Square.File(slide.To) - Square.File(slide.From)) * eased;
                double rank = Square.Rank(slide.From) + (Square.Rank(slide.To) - Square.Rank(slide.From)) * eased;
                DrawPiece(ref used, slide.Piece, file, rank);
            }
        }
        else
        {
            for (int square = 0; square < 64; square++)
            {
                if (after[square] is Piece piece)
                    DrawPiece(ref used, piece, Square.File(square), Square.Rank(square));
            }
        }

        for (int i = used; i < piecePool.Count; i++)
            piecePool[i].Visibility = Visibility.Collapsed;

        ShowHighlights(after, lastMove, progress);
    }

    private void ShowHighlights(Board after, Move? lastMove, double progress)
    {
        if (lastMove is Move move)
        {
            Place(lastFrom, move.From);
            Place(lastTo, move.To);
            lastFrom.Visibility = Visibility.Visible;
            lastTo.Visibility = Visibility.Visible;
        }
        else
        {
            lastFrom.Visibility = Visibility.Collapsed;
            lastTo.Visibility = Visibility.Collapsed;
        }

        // The check highlight appears once the checking move has landed.
        int? king = progress >= 1 && after.IsCheck ? after.KingSquare(after.SideToMove) : null;
        if (king is int kingSquare)
        {
            Place(check, kingSquare);
            check.Visibility = Visibility.Visible;
        }
        else
        {
            check.Visibility = Visibility.Collapsed;
        }
    }

    // Board seen from White's side: file a on the left, rank 1 at the bottom.
    private void DrawPiece(ref int used, Piece piece, double file, double rank)
    {
        if (used == piecePool.Count)
        {
            var image = new Image { Width = squareSize, Height = squareSize };
            piecePool.Add(image);
            pieces.Children.Add(image);
        }

        Image slot = piecePool[used++];
        slot.Source = look!.Image(piece);
        slot.Visibility = Visibility.Visible;
        Canvas.SetLeft(slot, file * squareSize);
        Canvas.SetTop(slot, (7 - rank) * squareSize);
        Panel.SetZIndex(slot, used); // later pieces (the sliding ones) are drawn on top
    }

    private void Place(FrameworkElement element, int square)
    {
        Canvas.SetLeft(element, Square.File(square) * squareSize);
        Canvas.SetTop(element, (7 - Square.Rank(square)) * squareSize);
    }

    private void DrawCoordinates()
    {
        coordinates.Children.Clear();
        if (look == null || !look.ShowCoordinates)
            return;

        double fontSize = squareSize * 0.16;
        for (int i = 0; i < 8; i++)
        {
            // Files along the bottom edge, ranks along the left edge, inside the corner squares.
            var file = new TextBlock { Text = ((char)('a' + i)).ToString(), FontSize = fontSize, FontWeight = FontWeights.SemiBold, Foreground = look.Coordinates };
            Canvas.SetLeft(file, (i + 1) * squareSize - fontSize * 0.8);
            Canvas.SetTop(file, boardSize - fontSize * 1.35);
            coordinates.Children.Add(file);

            var rank = new TextBlock { Text = (8 - i).ToString(), FontSize = fontSize, FontWeight = FontWeights.SemiBold, Foreground = look.Coordinates };
            Canvas.SetLeft(rank, fontSize * 0.25);
            Canvas.SetTop(rank, i * squareSize + fontSize * 0.1);
            coordinates.Children.Add(rank);
        }
    }
}
