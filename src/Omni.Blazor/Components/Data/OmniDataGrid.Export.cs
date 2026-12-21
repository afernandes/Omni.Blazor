namespace Omni.Blazor.Components;

public partial class OmniDataGrid<TItem>
{
    /// <summary>Returns the ordered, visible, typed data for bounded document exports. Use CSV streaming for larger results.</summary>
    public async Task<IReadOnlyList<object?[]>> GetExportTableAsync(int maxCells = 100_000, CancellationToken cancellationToken = default)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(maxCells);
        cancellationToken.ThrowIfCancellationRequested();
        if (!TryBeginExport(out var source)) throw new InvalidOperationException("Grid export unavailable.");
        try
        {
            using var linked = CancellationTokenSource.CreateLinkedTokenSource(source.Token, cancellationToken);
            var columns = _columns.Where(IsConfiguredColumn).ToArray();
            if (columns.Length == 0 || columns.Length > maxCells)
                throw new InvalidOperationException("Export requires visible columns within the cell budget.");
            var result = new List<object?[]> { columns.Select(col => (object?)(col.Title ?? col.ResolvedPropertyName)).ToArray() };
            var iteration = new ExportIterationState();
            int limit = Math.Min(Math.Clamp(MaxExportRows, 1, 1_000_000), maxCells / columns.Length - 1);
            if (limit < 1) throw new InvalidOperationException("No room for data in the export budget.");
            var batch = Math.Clamp(ExportBatchSize, 1, Math.Min(limit, 10_000));
            var rows = CreateExportRows(columns, CreateExportState(0, batch), limit, batch, iteration, linked.Token);
            await foreach (var row in rows.WithCancellation(linked.Token))
            {
                linked.Token.ThrowIfCancellationRequested();
                var values = new object?[columns.Length];
                for (int i = 0; i < values.Length; i++)
                    values[i] = columns[i].Property is { } selector ? selector(row) : columns[i].GetCellText(row);
                result.Add(values);
            }
            linked.Token.ThrowIfCancellationRequested();
            LastExportWasTruncated = iteration.Truncated;
            if (iteration.Truncated)
            {
                await ExportTruncated.InvokeAsync(limit);
                throw new InvalidOperationException("Export exceeds the configured row or cell budget.");
            }
            return result;
        }
        finally
        {
            CompleteExport(source);
        }
    }
}
