using Omni.Blazor.Models;

namespace Forneria.Demo.Pages.Pages.Showcase.Data;

public partial class PivotGridPage
{
    private static ValueTask<PivotAggregatePage> LoadAggregatePageAsync(PivotAggregateRequest request, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        PivotAggregateRow[] rows = request.ParentId switch
        {
            null => [new("sudeste", "Sudeste", [1200.50m, 1500m], true), new("sul", "Sul", [900m, 1100m], true)],
            "sudeste" => [new("sp", "São Paulo", [800.50m, 1000m]), new("rj", "Rio de Janeiro", [400m, 500m])],
            "sul" => [new("pr", "Paraná", [400m, 600m]), new("sc", "Santa Catarina", [500m, 500m])],
            _ => []
        };
        return ValueTask.FromResult(new PivotAggregatePage([new("ago", "Agosto"), new("set", "Setembro")], rows.Skip(request.Skip).Take(request.Take).ToArray(), rows.Length));
    }

    private PivotDrillThrough<Sale>? _details;
    private void ShowDetails(PivotDrillThrough<Sale> details) => _details = details;
}
