using System.Globalization;
using Microsoft.AspNetCore.Components;
using Omni.Blazor.Components;
using Omni.Blazor.Models;
using Omni.Blazor.Reporting;
using Omni.Blazor.Services;

namespace Forneria.Demo.Pages.Pages.Showcase;

public partial class GridReportExample
{
    private static readonly int[] Rows = Enumerable.Range(1, 100).ToArray();
    private OmniDataGrid<int>? _grid;
    [Inject] private FileDownloadService Downloads { get; set; } = default!;

    private static string Category(int id) => id <= 60 ? "Café (A)" : "Chá";

    private static ValueTask<OmniItemsPage<GridFilterOption>> LoadCounts(
        GridState<int> state, OmniItemsRequest request, CancellationToken token)
    {
        token.ThrowIfCancellationRequested();
        var counts = Rows.GroupBy(Category)
            .Where(group => group.Key.Contains(request.Search ?? "", StringComparison.CurrentCultureIgnoreCase))
            .Select(group => new GridFilterOption(group.Key, group.Count())).ToArray();
        return new(new OmniItemsPage<GridFilterOption>(
            counts.Skip(request.Skip).Take(request.Take).ToArray(), counts.Length));
    }

    private async Task DownloadAsync()
    {
        using var stream = new MemoryStream();
        await _grid!.ExportPdfAsync(stream, new GridPdfOptions("Vendas por categoria")
        {
            GroupColumn = 0,
            SumColumns = [2],
            Formats = new Dictionary<int, string> { [2] = "N2" },
            Culture = CultureInfo.GetCultureInfo("pt-BR")
        });
        stream.Position = 0;
        await Downloads.DownloadAsync("vendas.pdf", stream, "application/pdf");
    }
}
