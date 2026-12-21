using Omni.Blazor.Components;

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
        var report = new GridPdfReport(options, data[0]);
        using var document = report.Render(data, cancellationToken);
        await document.CopyToAsync(destination, cancellationToken);
    }
}
