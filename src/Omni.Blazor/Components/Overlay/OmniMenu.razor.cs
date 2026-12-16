using Microsoft.AspNetCore.Components;
using Microsoft.JSInterop;

namespace Omni.Blazor.Components;

public partial class OmniMenu
{
    private ElementReference _root;
    private bool _disposed;
    private bool _attached;

    protected override async Task OnAfterRenderAsync(bool firstRender)
    {
        if (!firstRender || _disposed) return;
        try
        {
            await Overlay.InvokeVoidAsync("attachMenu", _root);
            _attached = true;
            if (_disposed) await DetachAsync();
        }
        catch (JSDisconnectedException) { }
    }

    public async ValueTask DisposeAsync()
    {
        if (_disposed) return;
        _disposed = true;
        await DetachAsync();
        GC.SuppressFinalize(this);
    }

    private async ValueTask DetachAsync()
    {
        if (!_attached) return;
        _attached = false;
        try { await Overlay.InvokeVoidAsync("detachMenu", _root); }
        catch (JSDisconnectedException) { }
        catch (ObjectDisposedException) { }
    }
}
