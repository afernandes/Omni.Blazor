using Omni.Blazor.Models;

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
            result.Add(ExportRow(columns, row.Item, row.Level));
        }
        return result;
    }

    private static object?[] ExportRow(IReadOnlyList<OmniTreeGridColumn<TItem>> columns, TItem item, int level)
    {
        var values = new object?[columns.Count + 1];
        values[0] = level + 1;
        for (int i = 0; i < columns.Count; i++)
        {
            var column = columns[i];
            values[i + 1] = column.Property is null ? column.GetText(item) : column.Property(item);
        }
        return values;
    }

    /// <summary>Read every remote page in preorder, independently of expanded nodes. Reject incomplete or inconsistent pages.</summary>
    public async Task<IReadOnlyList<object?[]>> GetRemoteExportTableAsync(
        OmniItemsProvider<TreeGridExportRow<TItem>> provider, int pageSize = 250, int maxCells = 100_000,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(provider);
        if (pageSize is < 1 or > 1000) throw new ArgumentOutOfRangeException(nameof(pageSize));
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(maxCells);
        var columns = VisibleColumns.ToArray();
        if (columns.Length == 0 || columns.Length + 1 > maxCells)
            throw new InvalidOperationException("Invalid tree export width.");
        List<object?[]> result = [[Texts.HierarchyLevel, .. columns.Select(column => column.Title)]];
        var keys = new HashSet<object>();
        int? total = null;
        int previous = -1;
        string? search = _query;
        using var source = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken, _exportLifetime.Token);
        do
        {
            source.Token.ThrowIfCancellationRequested();
            var request = new OmniItemsRequest(search, result.Count - 1, pageSize);
            var page = await provider(request, source.Token);
            source.Token.ThrowIfCancellationRequested();
            total ??= page.TotalCount;
            if (page.TotalCount < 0 || total != page.TotalCount ||
                ((long)page.TotalCount + 1) * (columns.Length + 1) > maxCells ||
                page.Items.Count > request.Take || page.Items.Count > page.TotalCount - request.Skip ||
                (page.Items.Count == 0 && request.Skip < page.TotalCount))
                throw new InvalidOperationException("Invalid or oversized tree export page.");
            foreach (var row in page.Items)
            {
                source.Token.ThrowIfCancellationRequested();
                if (row.Item is null || row.Level < 0 || row.Level >= MaxDepth || row.Level > previous + 1 ||
                    !keys.Add(_hierarchy.GetKey(row.Item)))
                    throw new InvalidOperationException("Invalid hierarchy in tree export.");
                result.Add(ExportRow(columns, row.Item, row.Level));
                previous = row.Level;
            }
        } while (result.Count - 1 < total);
        return result;
    }

    private readonly CancellationTokenSource _exportLifetime = new();
}
