using Omni.Blazor.Components;
using Omni.Blazor.Models;

namespace Omni.Blazor.Reporting;

public static class GridPdfExtensions
{
    /// <summary>Write a bounded PDF with repeated headings, optional grouping and decimal sums. The stream stays open.</summary>
    public static async Task ExportPdfAsync<TItem>(this OmniDataGrid<TItem> grid, Stream destination,
        GridPdfOptions options, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(grid);
        ArgumentNullException.ThrowIfNull(destination);
        ArgumentNullException.ThrowIfNull(options);
        ArgumentException.ThrowIfNullOrWhiteSpace(options.Title);
        var data = await grid.GetExportTableAsync(cancellationToken: cancellationToken);
        await WriteTableAsync(data, destination, options, cancellationToken);
    }

    /// <summary>Export the full bounded remote preorder after validating all pages.</summary>
    public static async Task ExportRemotePdfAsync<TItem>(this OmniTreeGrid<TItem> grid, Stream destination,
        OmniItemsProvider<TreeGridExportRow<TItem>> provider,
        GridPdfOptions options, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(grid);
        ArgumentNullException.ThrowIfNull(destination);
        ArgumentNullException.ThrowIfNull(options);
        ArgumentException.ThrowIfNullOrWhiteSpace(options.Title);
        await WriteTableAsync(await grid.GetRemoteExportTableAsync(provider, cancellationToken: cancellationToken), destination, options, cancellationToken);
    }

    /// <summary>Export the expanded view with a final measure column, branch subtotals and grand total.</summary>
    public static Task ExportHierarchyPdfAsync<TItem>(this OmniTreeGrid<TItem> grid, Stream destination,
        GridPdfOptions options, string measureTitle, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(grid);
        ArgumentNullException.ThrowIfNull(destination);
        ArgumentNullException.ThrowIfNull(options);
        ArgumentException.ThrowIfNullOrWhiteSpace(options.Title);
        if (options.GroupColumn.HasValue || options.SumColumns.Count != 0)
            throw new ArgumentException("Hierarchy reports use the tree measure instead of flat grouping.", nameof(options));
        var table = grid.GetSummaryExportTable(measureTitle, options.SubtotalLabel, options.TotalLabel,
            cancellationToken: cancellationToken);
        return WriteTableAsync(table, destination, options, cancellationToken);
    }

    /// <summary>Export the expanded tree with depth and loaded rows beyond the viewport.</summary>
    public static Task ExportPdfAsync<TItem>(this OmniTreeGrid<TItem> grid, Stream destination,
        GridPdfOptions options, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(grid);
        ArgumentNullException.ThrowIfNull(destination);
        ArgumentNullException.ThrowIfNull(options);
        ArgumentException.ThrowIfNullOrWhiteSpace(options.Title);
        return WriteTableAsync(grid.GetExportTable(cancellationToken: cancellationToken), destination, options, cancellationToken);
    }

    /// <summary>Export the current pivot matrix or remote page with numeric values and visible totals.</summary>
    public static Task ExportPdfAsync<TItem>(this OmniPivotGrid<TItem> grid, Stream destination,
        GridPdfOptions options, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(grid);
        ArgumentNullException.ThrowIfNull(destination);
        ArgumentNullException.ThrowIfNull(options);
        ArgumentException.ThrowIfNullOrWhiteSpace(options.Title);
        return WriteTableAsync(grid.GetExportTable(cancellationToken: cancellationToken), destination, options, cancellationToken);
    }

    private static async Task WriteTableAsync(IReadOnlyList<object?[]> data, Stream destination,
        GridPdfOptions options, CancellationToken cancellationToken)
    {
        var font = options.TrueTypeFont.IsEmpty ? null : new GridPdfFont(options.TrueTypeFont);
        var pages = new List<string>();
        int size = 0;
        int count = data[0].Length;
        if (count <= 12)
        {
            new GridPdfReport(options, data[0], font, pages).Render(data, ref size, cancellationToken);
        }
        else
        {
            if (options.GroupColumn is < 0 || options.GroupColumn >= count ||
                options.SumColumns.Contains(options.GroupColumn ?? -1) ||
                options.SumColumns.Concat(options.Formats.Keys).Any(i => i < 0 || i >= count))
                throw new ArgumentException("Invalid PDF column position.", nameof(options));
            int anchor = options.GroupColumn ?? 0;
            foreach (var panel in Enumerable.Range(0, count).Where(i => i != anchor).Chunk(11))
            {
                cancellationToken.ThrowIfCancellationRequested();
                var indices = panel.Prepend(anchor).ToArray();
                var projected = options with
                {
                    Title = $"{options.Title} ({panel[0] + 1}–{panel[^1] + 1})",
                    GroupColumn = options.GroupColumn.HasValue ? 0 : null,
                    SumColumns = indices.Select((i, position) => options.SumColumns.Contains(i) ? position : -1)
                        .Where(position => position >= 0).ToArray(),
                    Formats = options.Formats.Where(pair => indices.Contains(pair.Key))
                        .ToDictionary(pair => Array.IndexOf(indices, pair.Key), pair => pair.Value)
                };
                var table = data.Select(row => indices.Select(i => row[i]).ToArray()).ToList();
                new GridPdfReport(projected, table[0], font, pages).Render(table, ref size, cancellationToken);
            }
        }
        using var document = GridPdfWriter.Write(pages, font, cancellationToken);
        await document.CopyToAsync(destination, cancellationToken);
    }
}
