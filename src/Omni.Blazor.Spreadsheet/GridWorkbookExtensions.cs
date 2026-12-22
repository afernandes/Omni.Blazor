using System.Globalization;
using Omni.Blazor.Components;
using Omni.Blazor.Models;

namespace Omni.Blazor.Spreadsheet;

public static class GridWorkbookExtensions
{
    /// <summary>Write visible columns and the filtered result to XLSX. Strings are always literal, including numeric identifiers and formula-like input.</summary>
    public static async Task ExportXlsxAsync<TItem>(this OmniDataGrid<TItem> grid, Stream destination,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(grid);
        ArgumentNullException.ThrowIfNull(destination);
        var table = await grid.GetExportTableAsync(cancellationToken: cancellationToken);
        WriteTable(table, destination, cancellationToken);
    }

    /// <summary>Stream remote rows into a single XLSX worksheet. Discard the destination after cancellation or failure.</summary>
    public static Task ExportStreamingXlsxAsync<TItem>(this OmniTreeGrid<TItem> grid, Stream destination,
        OmniItemsProvider<TreeGridExportRow<TItem>> provider, int pageSize = 250, int maxCells = 100_000,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(grid);
        ArgumentNullException.ThrowIfNull(destination);
        ArgumentNullException.ThrowIfNull(provider);
        return WorkbookExchange.WriteRowsAsync(destination,
            grid.ReadRemoteRowsAsync(provider, pageSize, maxCells, cancellationToken), cancellationToken);
    }

    /// <summary>Export the full bounded remote preorder after validating all pages.</summary>
    public static async Task ExportRemoteXlsxAsync<TItem>(this OmniTreeGrid<TItem> grid, Stream destination,
        OmniItemsProvider<TreeGridExportRow<TItem>> provider,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(grid);
        ArgumentNullException.ThrowIfNull(destination);
        WriteTable(await grid.GetRemoteExportTableAsync(provider, cancellationToken: cancellationToken), destination, cancellationToken);
    }

    /// <summary>Export the expanded tree with depth and loaded rows beyond the viewport.</summary>
    public static Task ExportXlsxAsync<TItem>(this OmniTreeGrid<TItem> grid, Stream destination,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(grid);
        ArgumentNullException.ThrowIfNull(destination);
        WriteTable(grid.GetExportTable(cancellationToken: cancellationToken), destination, cancellationToken);
        return Task.CompletedTask;
    }

    /// <summary>Export the current pivot matrix or remote page with numeric values and visible totals.</summary>
    public static Task ExportXlsxAsync<TItem>(this OmniPivotGrid<TItem> grid, Stream destination,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(grid);
        ArgumentNullException.ThrowIfNull(destination);
        WriteTable(grid.GetExportTable(cancellationToken: cancellationToken), destination, cancellationToken);
        return Task.CompletedTask;
    }

    private static void WriteTable(IReadOnlyList<object?[]> table, Stream destination,
        CancellationToken cancellationToken)
    {
        if (table[0].Length > 16_384) throw new InvalidOperationException("Too many XLSX columns.");
        WorkbookExchange.WriteSheets([("Data", ReadCells())], destination);

        IEnumerable<(CellAddress, object?)> ReadCells()
        {
            for (var row = 0; row < table.Count; row++)
            {
                cancellationToken.ThrowIfCancellationRequested();
                for (var column = 0; column < table[row].Length; column++)
                {
                    yield return (new CellAddress(row, column), CellValue(table[row][column]));
                }
            }
        }
    }

    internal static object? CellValue(object? value) =>
        value is byte or sbyte or short or ushort or int or uint or long or ulong or float or double
            ? Convert.ToDecimal(value, CultureInfo.InvariantCulture) : value;

    /// <summary>Write styled headers, numeric formats, optional outlined groups, subtotals and grand totals.</summary>
    public static async Task ExportFormattedXlsxAsync<TItem>(this OmniDataGrid<TItem> grid, Stream destination,
        GridXlsxOptions options, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(grid);
        ArgumentNullException.ThrowIfNull(destination);
        ArgumentNullException.ThrowIfNull(options);
        var table = await grid.GetExportTableAsync(cancellationToken: cancellationToken);
        if (table[0].Length > 16_384) throw new InvalidOperationException("Too many XLSX columns.");
        var report = new GridXlsxReport(options, table[0].Length);
        WorkbookExchange.WriteSheets([("Data", report.Cells(table, cancellationToken))], destination, report);
    }
}
