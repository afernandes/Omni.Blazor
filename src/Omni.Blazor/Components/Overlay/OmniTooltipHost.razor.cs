using Microsoft.AspNetCore.Components;
using Microsoft.JSInterop;

namespace Omni.Blazor.Components;

public partial class OmniTooltipHost
{
    private ElementReference _tip;
    private DotNetObjectReference<OmniTooltipHost>? _self;
    private bool _disposed;
    private long _renderedRevision;

    protected override void OnInitialized() => Tooltip.OnChange += Refresh;

    protected override async Task OnAfterRenderAsync(bool firstRender)
    {
        if (_disposed || !Tooltip.IsOpen || Tooltip.Revision != _renderedRevision) return;

        try
        {
            var receiver = Tooltip.Anchor.HasValue ? _self ??= DotNetObjectReference.Create(this) : null;
            await Overlay.InvokeVoidAsync("showTooltip", _tip, Tooltip.X, Tooltip.Y, Tooltip.Anchor, receiver, _renderedRevision);
        }
        catch (JSDisconnectedException)
        {
            // The circuit closed while the tooltip was mounting.
        }
    }

    [JSInvokable]
    public void OnAnchorLost(long revision)
    {
        if (!_disposed && Tooltip.Revision == revision && Tooltip.Anchor.HasValue) Tooltip.Close();
    }

    public void Dispose()
    {
        _disposed = true;
        Tooltip.OnChange -= Refresh;
        _self?.Dispose();
    }

    private void Refresh() => ObserveTask(InvokeAsync(StateHasChanged), "OmniTooltipHost.Refresh");

    private string Position => FormattableString.Invariant(
        $"--omni-tip-x:{Tooltip.X}px; --omni-tip-y:{Tooltip.Y + 10}px;");
}
