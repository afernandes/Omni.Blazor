using Microsoft.AspNetCore.Components;
using Microsoft.JSInterop;
using Omni.Blazor.Services;

namespace Omni.Blazor.Components;

/// <summary>Owns one DOM listener registration per element, including late interop responses.</summary>
internal sealed class ElementRegistration : IAsyncDisposable
{
    private IJSObjectReference? _handle;
    private bool _disposed;

    internal async Task AttachAsync(IOmniFeatureJsModule module, string operation, ElementReference element, object? receiver = null)
    {
        try
        {
            var handle = receiver is null
                ? await module.InvokeAsync<IJSObjectReference?>(operation, element)
                : await module.InvokeAsync<IJSObjectReference?>(operation, element, receiver);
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
