using Microsoft.AspNetCore.Components;
using Microsoft.JSInterop;

namespace Omni.Blazor.Components;

public partial class OmniTooltipHost
{
    private ElementReference _tip;

    protected override void OnInitialized() => Tooltip.OnChange += Refresh;

    protected override async Task OnAfterRenderAsync(bool firstRender)
    {
        if (!Tooltip.IsOpen) return;

        try
        {
            await Overlay.InvokeVoidAsync("showTooltip", _tip);
        }
        catch (JSDisconnectedException)
        {
            // The circuit closed while the tooltip was mounting.
        }
    }

    public void Dispose() => Tooltip.OnChange -= Refresh;

    private void Refresh() => InvokeAsync(StateHasChanged);

    private string Position => FormattableString.Invariant(
        $"--omni-tip-x:{Tooltip.X}px; --omni-tip-y:{Tooltip.Y + 10}px;");
}
