using Microsoft.AspNetCore.Components;

namespace Omni.Blazor.Components;

public partial class OmniDataGridColumn<TItem>
{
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
}
