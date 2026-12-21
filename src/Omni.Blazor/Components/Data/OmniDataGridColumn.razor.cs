using Microsoft.AspNetCore.Components;
using Omni.Blazor.Models;

namespace Omni.Blazor.Components;

public partial class OmniDataGridColumn<TItem>
{
    /// <summary>Cancellable paged distinct values for a Select filter. Mutually exclusive with FilterSelectOptions.</summary>
    [Parameter] public OmniItemsProvider<object>? FilterOptionsProvider { get; set; }

    /// <summary>Parse a persisted remote option key. Defaults to a string key.</summary>
    [Parameter] public Func<string, object?>? ParseFilterKey { get; set; }

    /// <summary>Allow an offscreen editor to unmount if its draft lives outside the editor component.
    /// The last focused editor stays mounted. Defaults to false to preserve component-local drafts.</summary>
    [Parameter] public bool VirtualizeEditor { get; set; }

    /// <summary>Minimum user-resized width in pixels. Defaults to 48.</summary>
    [Parameter] public int MinResizeWidth { get; set; } = 48;

    /// <summary>Maximum user-resized width in pixels.</summary>
    [Parameter] public int MaxResizeWidth { get; set; } = int.MaxValue;

    internal int ResizeWidth(double width) =>
        (int)Math.Clamp(Math.Round(width), Math.Max(1, MinResizeWidth), Math.Max(Math.Max(1, MinResizeWidth), MaxResizeWidth));

    /// <summary>Header content inside the native sort control.</summary>
    [Parameter] public RenderFragment? HeaderTemplate { get; set; }

    /// <summary>Additional content before the built-in typed editor.</summary>
    [Parameter] public RenderFragment? FilterTemplate { get; set; }

    /// <summary>Custom aggregate value in the table footer.</summary>
    [Parameter] public RenderFragment<object?>? FooterTemplate { get; set; }

    /// <summary>Custom aggregate value in each group footer.</summary>
    [Parameter] public RenderFragment<object?>? GroupFooterTemplate { get; set; }

    /// <summary>Optional local comparison value independent of display and grouping.</summary>
    [Parameter] public Func<TItem, object?>? SortSelector { get; set; }

    /// <summary>Optional local filter value independent of display and sorting.</summary>
    [Parameter] public Func<TItem, object?>? FilterSelector { get; set; }

    // This definition emits no markup. Parameter updates still run OnParametersSet,
    // which notifies the owning grid when visibility or frozen placement changes.
    protected override bool ShouldRender() => false;

    /// <summary>Search and select multiple distinct non-null keys. Requires Equals. For remote data supply FilterOptionsProvider or FilterSelectOptions.</summary>
    [Parameter] public bool DistinctFilter { get; set; }

    /// <summary>Optional adaptive priority. Higher numbers hide first when space is insufficient.
    /// Null keeps this column. Frozen, required and filtered columns remain visible.</summary>
    [Parameter] public int? ResponsivePriority { get; set; }

    /// <summary>For local distinct filters, count matching rows under other filters and combine null and empty strings.</summary>
    [Parameter] public bool ShowFilterCounts { get; set; }

    /// <summary>Searchable paged counts for DistinctFilter. The query excludes this column. Use ParseFilterKey for non-string keys.</summary>
    [Parameter]
    public Func<GridState<TItem>, OmniItemsRequest, CancellationToken,
        ValueTask<OmniItemsPage<GridFilterOption>>>? FilterCountsProvider
    { get; set; }

    internal OmniItemsProvider<object>? DistinctProvider => FilterCountsProvider is null ? FilterOptionsProvider : LoadCountsAsync;

    private async ValueTask<OmniItemsPage<object>> LoadCountsAsync(OmniItemsRequest request, CancellationToken token)
    {
        token.ThrowIfCancellationRequested();
        if (Parent is null || FilterCountsProvider is null || FilterOptionsProvider is not null || FilterSelectOptions is not null)
            throw new InvalidOperationException("Counted filters require exactly one option source.");
        var page = await FilterCountsProvider(Parent.FacetQuery(this), request, token);
        token.ThrowIfCancellationRequested();
        if (page.TotalCount < 0 || page.Items.Count > request.Take || page.Items.Any(x => x.Key is null || x.Count < 0) ||
            page.Items.Select(x => x.Key).Distinct().Count() != page.Items.Count)
            throw new InvalidOperationException("Invalid distinct counts page.");
        return new OmniItemsPage<object>(page.Items, page.TotalCount);
    }
}
