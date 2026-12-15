// The two-column move list: move number, White's move, Black's move. The current move is
// bold with a soft highlight, and the list scrolls to keep it in view.

using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using ChessLoFi.Core.Playback;

namespace ChessLoFi.App.Stage;

public class MoveListView : ScrollViewer
{
    private const double RowHeight = 46;
    private const double FontSizeMoves = 30;

    private readonly StackPanel rows = new();
    private readonly Dictionary<int, Border> plyCells = new();
    private readonly Dictionary<int, int> plyRow = new();
    private int currentPly;

    public MoveListView()
    {
        VerticalScrollBarVisibility = ScrollBarVisibility.Hidden;
        HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled;
        Content = rows;
        Focusable = false;
    }

    public Brush TextBrush { get; set; } = Brushes.White;
    public Brush NumberBrush { get; set; } = Brushes.Gray;
    public Brush HighlightBrush { get; set; } = Brushes.Transparent;

    public void Load(IReadOnlyList<MoveListRow> moveRows)
    {
        rows.Children.Clear();
        plyCells.Clear();
        plyRow.Clear();
        currentPly = 0;

        for (int i = 0; i < moveRows.Count; i++)
        {
            MoveListRow row = moveRows[i];
            var line = new Grid { Height = RowHeight };
            line.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(90) });
            line.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            line.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });

            var number = new TextBlock
            {
                Text = $"{row.Number}.",
                FontSize = FontSizeMoves * 0.85,
                Foreground = NumberBrush,
                VerticalAlignment = VerticalAlignment.Center,
                HorizontalAlignment = HorizontalAlignment.Right,
                Margin = new Thickness(0, 0, 18, 0),
            };
            line.Children.Add(number);

            AddCell(line, 1, row.White, row.WhitePly, i);
            AddCell(line, 2, row.Black, row.BlackPly, i);
            rows.Children.Add(line);
        }

        ScrollToVerticalOffset(0);
    }

    // Moves appear only once they are played; the cell is laid out from the start so the
    // columns never jump around.
    private void AddCell(Grid line, int column, string text, int? ply, int rowIndex)
    {
        var block = new TextBlock
        {
            Text = text,
            FontSize = FontSizeMoves,
            Foreground = TextBrush,
            VerticalAlignment = VerticalAlignment.Center,
        };
        var cell = new Border
        {
            Child = block,
            Padding = new Thickness(14, 0, 14, 0),
            Margin = new Thickness(0, 3, 12, 3),
            CornerRadius = new CornerRadius(8),
            HorizontalAlignment = HorizontalAlignment.Left,
        };
        Grid.SetColumn(cell, column);
        line.Children.Add(cell);

        if (ply is int p)
        {
            cell.Visibility = Visibility.Hidden;
            plyCells[p] = cell;
            plyRow[p] = rowIndex;
        }
    }

    /// <summary>Shows moves up to and including "ply", with that one highlighted.</summary>
    public void ShowUpTo(int ply)
    {
        if (ply == currentPly)
            return;

        foreach (var (cellPly, cell) in plyCells)
        {
            cell.Visibility = cellPly <= ply ? Visibility.Visible : Visibility.Hidden;
            bool isCurrent = cellPly == ply;
            cell.Background = isCurrent ? HighlightBrush : Brushes.Transparent;
            ((TextBlock)cell.Child).FontWeight = isCurrent ? FontWeights.Bold : FontWeights.Normal;
        }
        currentPly = ply;

        // Keep the current row a little above the middle, so upcoming rows have room.
        if (plyRow.TryGetValue(ply, out int row))
            ScrollToVerticalOffset(Math.Max(0, row * RowHeight - ViewportHeight * 0.4));
        else
            ScrollToVerticalOffset(0);
    }
}
