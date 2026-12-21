namespace Omni.Blazor.Spreadsheet;

public sealed partial class Worksheet
{
    private readonly Dictionary<int, int> _widths = [];
    public int RowHeight { get; private set; } = 44;

    public void ResizeRows(int pixels)
    {
        if (pixels is < 32 or > 240) throw new ArgumentOutOfRangeException(nameof(pixels));
        if (RowHeight != pixels) _history.Record(() => (RowHeight, pixels) = (pixels, RowHeight));
    }

    public int ColumnWidth(int column) => _widths.GetValueOrDefault(column, 120);

    public void ResizeColumn(int column, int pixels)
    {
        if ((uint)column >= Columns) throw new ArgumentOutOfRangeException(nameof(column));
        if (pixels is < 48 or > 720) throw new ArgumentOutOfRangeException(nameof(pixels));
        SetDimensions(column, pixels, RowHeight);
    }

    private void SetDimensions(int column, int width, int height)
    {
        if (ColumnWidth(column) == width && RowHeight == height) return;
        _history.Record(() =>
        {
            int previous = ColumnWidth(column);
            if (width == 120) _widths.Remove(column);
            else _widths[column] = width;
            width = previous;
            (RowHeight, height) = (height, RowHeight);
        });
    }

    /// <summary>Estimate the width of a column and uniform height of multiline rows from sparse data.</summary>
    public void FitContents(int column)
    {
        if ((uint)column >= Columns) throw new ArgumentOutOfRangeException(nameof(column));
        int width = 48;
        int height = 44;
        foreach (var address in Used)
        {
            if (address.Column != column && !Raw(address).Contains('\n')) continue;
            var lines = Display(address).ReplaceLineEndings("\n").Split('\n');
            if (address.Column == column)
                width = Math.Max(width, 32 + 9 * lines.Max(line => line.Length));
            height = Math.Max(height, 18 + lines.Length * 22);
        }
        SetDimensions(column, Math.Min(720, width), Math.Min(240, height));
    }

    internal IEnumerable<KeyValuePair<int, int>> Widths => _widths.OrderBy(pair => pair.Key);
    internal IEnumerable<KeyValuePair<CellAddress, int>> Merges => _merges.Where(pair => pair.Value > 1);
}
