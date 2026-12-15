namespace Omni.Blazor.Components;

public partial class OmniDataGridColumn<TItem>
{
    // This definition emits no markup. Parameter updates still run OnParametersSet,
    // which notifies the owning grid when visibility or frozen placement changes.
    protected override bool ShouldRender() => false;
}
