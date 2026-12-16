using Microsoft.AspNetCore.Components;
using Microsoft.JSInterop;
using Omni.Blazor.Services;

namespace Omni.Blazor.Components;

/// <summary>Owns one listbox registration per open cycle, including late interop responses.</summary>
internal sealed class OptionPanelRegistration : IAsyncDisposable
{
    private IJSObjectReference? _handle;
    private bool _disposed;

    internal async Task AttachAsync(IOmniOverlayJsModule module, ElementReference panel)
    {
        try
        {
            var handle = await module.InvokeAsync<IJSObjectReference?>("mountOptionPanel", panel);
            if (handle is null) return;
            if (_disposed) await ReleaseAsync(handle);
            else _handle = handle;
        }
        catch (JSDisconnectedException) { }
        catch (OperationCanceledException) when (_disposed) { }
    }

    public ValueTask DisposeAsync()
    {
        _disposed = true;
        var handle = Interlocked.Exchange(ref _handle, null);
        return handle is null ? ValueTask.CompletedTask : ReleaseAsync(handle);
    }

    private static async ValueTask ReleaseAsync(IJSObjectReference handle)
    {
        try
        {
            try { await handle.InvokeVoidAsync("dispose"); }
            finally { await handle.DisposeAsync(); }
        }
        catch (JSDisconnectedException) { }
        catch (OperationCanceledException) { }
    }
}
