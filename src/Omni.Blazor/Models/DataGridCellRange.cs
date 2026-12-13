namespace Omni.Blazor.Models;

/// <summary>Zero-based coordinates in the current flat view, including the anchor and focus cells.</summary>
public readonly record struct DataGridCellRange(int AnchorRow, int AnchorColumn, int Row, int Column)
{
    public int Top => Math.Min(AnchorRow, Row);
    public int Bottom => Math.Max(AnchorRow, Row);
    public int Left => Math.Min(AnchorColumn, Column);
    public int Right => Math.Max(AnchorColumn, Column);

    public bool Contains(int row, int column) =>
        row >= Top && row <= Bottom && column >= Left && column <= Right;
}
