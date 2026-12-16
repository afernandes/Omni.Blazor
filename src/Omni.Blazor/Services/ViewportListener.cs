using Microsoft.JSInterop;

namespace Omni.Blazor.Services;

// One identity per non-empty group of subscribers. A late release cannot
// remove the next group's listener, even when both belong to one circuit.
internal sealed class ViewportListener(IOmniResponsiveJsModule js, BreakpointService owner) : IAsyncDisposable
{
    private readonly string _key = $"viewport-{Guid.NewGuid():N}";
    private DotNetObjectReference<ViewportListener>? _reference;
    private bool _disposed;
    private bool _connected;

    [JSInvokable]
    public Task ChangedAsync(string name) => _disposed ? Task.CompletedTask : owner.OnBreakpointChanged(name);

    internal async Task<string?> ConnectAsync()
    {
        _reference = DotNetObjectReference.Create(this);
        try
        {
            var initial = await js.InvokeAsync<string>("subscribeViewport", _key, _reference, nameof(ChangedAsync));
            _connected = true;
            if (_disposed) await DisposeAsync();
            return initial;
        }
        catch
        {
            _reference?.Dispose();
            _reference = null;
            return null; // Pre-rendering or disconnected circuit.
        }
    }

    public async ValueTask DisposeAsync()
    {
        _disposed = true;
        // Keep the receiver valid but inert until JavaScript has detached it.
        var reference = _reference;
        _reference = null;
        try
        {
            if (!_connected) return;
            _connected = false;
            await js.InvokeVoidAsync("unsubscribeViewport", _key);
        }
        catch (JSDisconnectedException) { }
        catch (JSException) { }
        catch (InvalidOperationException) { }
        catch (OperationCanceledException) { }
        finally { reference?.Dispose(); }
    }
}
