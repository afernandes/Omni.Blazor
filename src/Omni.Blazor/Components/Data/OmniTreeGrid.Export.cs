namespace Omni.Blazor.Components;

public partial class OmniTreeGrid<TItem>
{
    /// <summary>Export the expanded filtered hierarchy in traversal order, including rows outside the viewport.
    /// The first column is the one-based depth. Remote data is limited to loaded pages.</summary>
    public IReadOnlyList<object?[]> GetExportTable(int maxCells = 100_000, CancellationToken cancellationToken = default)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(maxCells);
        cancellationToken.ThrowIfCancellationRequested();
        var columns = VisibleColumns;
        if (columns.Count == 0 || (long)(Rows.Count + 1) * (columns.Count + 1) > maxCells)
            throw new InvalidOperationException("No columns or tree grid export cell limit exceeded.");
        var result = new List<object?[]>(Rows.Count + 1)
        {
            new object?[] { Texts.HierarchyLevel }.Concat(columns.Select(column => column.Title)).ToArray()
        };
        foreach (var row in Rows)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var values = new object?[columns.Count + 1];
            values[0] = row.Level + 1;
            for (int i = 0; i < columns.Count; i++)
            {
                var column = columns[i];
                values[i + 1] = column.Property is null ? column.GetText(row.Item) : column.Property(row.Item);
            }
            result.Add(values);
        }
        return result;
    }
}
