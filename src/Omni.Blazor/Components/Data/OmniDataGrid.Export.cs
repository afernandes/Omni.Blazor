using System.IO.Pipelines;
using System.Runtime.CompilerServices;
using System.Runtime.ExceptionServices;
using Omni.Blazor.Models;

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
            var iteration = new GridExportIteration();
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

    private async Task ExportCsvAsync()
    {
        if (!TryBeginExport(out var exportSource)) return;

        var iteration = new GridExportIteration();
        try
        {
            LastExportWasTruncated = false;
            await InvokeAsync(StateHasChanged);

            var maxRows = Math.Clamp(MaxExportRows, 1, 1_000_000);
            var batchSize = Math.Clamp(ExportBatchSize, 1, Math.Min(maxRows, 10_000));
            OmniDataGridColumn<TItem>[] columns = [.. _columns.Where(IsConfiguredColumn)];
            var state = CreateExportState(skip: 0, top: batchSize);
            var rows = CreateExportRows(columns, state, maxRows, batchSize, iteration, exportSource.Token);

            await DownloadCsvAsync(columns, rows, exportSource);

            LastExportWasTruncated = iteration.Truncated;
            if (iteration.Truncated && ExportTruncated.HasDelegate)
                await ExportTruncated.InvokeAsync(maxRows);
        }
        catch (OperationCanceledException) when (exportSource.IsCancellationRequested)
        {
        }
        catch (Exception exception)
        {
            if (ExportFailed.HasDelegate)
                await ExportFailed.InvokeAsync(exception);
            else if (Volatile.Read(ref _disposeState) == 0)
                await DispatchExceptionAsync(exception);
        }
        finally
        {
            CompleteExport(exportSource);
            if (Volatile.Read(ref _disposeState) == 0)
                await InvokeAsync(StateHasChanged);
        }
    }

    private bool TryBeginExport(out CancellationTokenSource source)
    {
        lock (_exportSync)
        {
            if (Volatile.Read(ref _disposeState) != 0 || _exportCts is not null)
            {
                source = null!;
                return false;
            }

            source = new CancellationTokenSource();
            _exportCts = source;
            Volatile.Write(ref _exporting, 1);
            return true;
        }
    }

    private void CompleteExport(CancellationTokenSource source)
    {
        lock (_exportSync)
        {
            if (ReferenceEquals(_exportCts, source))
                _exportCts = null;
            Volatile.Write(ref _exporting, 0);
        }
        source.Dispose();
    }

    private void CancelExport()
    {
        CancellationTokenSource? source;
        lock (_exportSync)
        {
            source = _exportCts;
        }
        CancelSafely(source);
    }

    private GridState<TItem> CreateExportState(int skip, int top)
    {
        SortDescriptor[] sorts = [.. _sorts
            .Where(sort => sort.Dir != SortDirection.None)
            .Select(sort => new SortDescriptor(sort.Col.ResolvedPropertyName, sort.Dir))];
        FilterDescriptor[] filters = [.. _filters.Values];
        return new(
            skip,
            top,
            string.IsNullOrWhiteSpace(_search) ? null : _search.Trim(),
            sorts,
            filters,
            GroupProperties())
        { GroupLevels = QueryGroups(), AdvancedFilter = _lastAdvanced };
    }

    private IAsyncEnumerable<TItem> CreateExportRows(
        IReadOnlyList<OmniDataGridColumn<TItem>> columns,
        GridState<TItem> state,
        int maxRows,
        int batchSize,
        GridExportIteration iteration,
        CancellationToken cancellationToken)
    {
        if (ExportProvider is { } exportProvider)
            return EnumerateCustomExportAsync(
                exportProvider,
                state with { Top = maxRows + 1 },
                maxRows,
                iteration,
                cancellationToken);

        if (DataProvider is { } dataProvider)
            return EnumeratePagedExportAsync(dataProvider, state, maxRows, batchSize, iteration, cancellationToken);

        var snapshot = SnapshotInMemoryExport(columns, maxRows, iteration);
        return EnumerateSnapshotAsync(snapshot, cancellationToken);
    }

    private TItem[] SnapshotInMemoryExport(
        IReadOnlyList<OmniDataGridColumn<TItem>> columns,
        int maxRows,
        GridExportIteration iteration)
    {
        IEnumerable<TItem> source = Data ?? [];
        if (!string.IsNullOrWhiteSpace(_search))
        {
            var search = _search.Trim();
            source = source.Where(item => columns.Any(column =>
                column.GetCellText(item)?.Contains(search, StringComparison.OrdinalIgnoreCase) == true));
        }
        source = ApplyColumnFilters(source);
        source = ApplyMultiSort(source);

        var rows = new List<TItem>(Math.Min(maxRows, 1024));
        foreach (var item in source)
        {
            if (rows.Count >= maxRows)
            {
                iteration.Truncated = true;
                break;
            }
            rows.Add(item);
        }
        return [.. rows];
    }

    private static async IAsyncEnumerable<TItem> EnumerateSnapshotAsync(
        IReadOnlyList<TItem> rows,
        [EnumeratorCancellation] CancellationToken cancellationToken)
    {
        await Task.CompletedTask.ConfigureAwait(false);
        foreach (var row in rows)
        {
            cancellationToken.ThrowIfCancellationRequested();
            yield return row;
        }
    }

    private static async IAsyncEnumerable<TItem> EnumerateCustomExportAsync(
        GridExportProvider<TItem> provider,
        GridState<TItem> state,
        int maxRows,
        GridExportIteration iteration,
        [EnumeratorCancellation] CancellationToken cancellationToken)
    {
        var source = provider(state, cancellationToken)
            ?? throw new InvalidOperationException("The grid export provider returned a null sequence.");
        await foreach (var item in source.WithCancellation(cancellationToken).ConfigureAwait(false))
        {
            if (iteration.Rows >= maxRows)
            {
                iteration.Truncated = true;
                yield break;
            }
            iteration.Rows++;
            yield return item;
        }
    }

    private static async IAsyncEnumerable<TItem> EnumeratePagedExportAsync(
        GridDataProvider<TItem> provider,
        GridState<TItem> baseState,
        int maxRows,
        int batchSize,
        GridExportIteration iteration,
        [EnumeratorCancellation] CancellationToken cancellationToken)
    {
        var skip = 0;
        while (iteration.Rows < maxRows)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var take = Math.Min(batchSize, maxRows - iteration.Rows);
            var page = await provider(
                baseState with { Skip = skip, Top = take },
                cancellationToken).ConfigureAwait(false)
                ?? throw new InvalidOperationException("The grid data provider returned null.");
            var items = page.Items
                ?? throw new InvalidOperationException("The grid data provider returned a null item page.");
            if (items.Count == 0) yield break;

            var consumed = 0;
            foreach (var item in items)
            {
                if (iteration.Rows >= maxRows)
                {
                    iteration.Truncated = true;
                    yield break;
                }
                iteration.Rows++;
                consumed++;
                yield return item;
            }

            skip += consumed;
            var totalCount = Math.Max(0, page.TotalCount);
            // Remote services can cap page size below Top. Advance by the actual rows returned.
            if (skip >= totalCount) yield break;
            if (iteration.Rows >= maxRows)
            {
                iteration.Truncated = skip < totalCount;
                yield break;
            }
        }
    }

    private async Task DownloadCsvAsync(
        IReadOnlyList<OmniDataGridColumn<TItem>> columns,
        IAsyncEnumerable<TItem> rows,
        CancellationTokenSource exportSource)
    {
        var pipe = new Pipe(new PipeOptions(
            pauseWriterThreshold: 64 * 1024,
            resumeWriterThreshold: 32 * 1024,
            useSynchronizationContext: false));
        var producer = GridCsvWriter<TItem>.ProduceCsvAsync(pipe.Writer, columns, rows, ExportTextPolicy, exportSource.Token);
        Exception? downloadFailure = null;
        Exception? producerFailure = null;

        await using var stream = pipe.Reader.AsStream(leaveOpen: true);
        try
        {
            await Downloads.DownloadAsync(
                ExportFilename,
                stream,
                "text/csv;charset=utf-8",
                exportSource.Token);
        }
        catch (Exception exception)
        {
            downloadFailure = exception;
            CancelSafely(exportSource);
        }

        try
        {
            await producer.ConfigureAwait(false);
        }
        catch (Exception exception)
        {
            producerFailure = exception;
        }
        await pipe.Reader.CompleteAsync(producerFailure ?? downloadFailure).ConfigureAwait(false);

        var failure = producerFailure ?? downloadFailure;
        if (failure is not null) ExceptionDispatchInfo.Capture(failure).Throw();
    }
}
