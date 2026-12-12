using Microsoft.JSInterop;
using Omni.Blazor.Services;

namespace Omni.Blazor.Components;

// A unique identity per attempt prevents a late unsubscribe from removing a newer listener.
internal sealed class MediaQuerySubscription(
    string query, Func<MediaQuerySubscription, bool, Task> receive) : IAsyncDisposable
{
    private readonly string _key = $"mq-{Guid.NewGuid():N}";
    private DotNetObjectReference<MediaQuerySubscription>? _reference;
    private IOmniResponsiveJsModule? _module;
    private bool _disposed;

    internal string Query { get; } = query;
    internal bool HasEvent { get; private set; }

    internal async Task<bool> ConnectAsync(IOmniResponsiveJsModule module)
    {
        _reference = DotNetObjectReference.Create(this);
        try
        {
            var initial = await module.InvokeAsync<bool>(
                "subscribeMediaQuery", _key, Query, _reference, nameof(ChangedAsync));
            _module = module;
            if (_disposed) await DisposeAsync();
            return initial;
        }
        catch
        {
            _reference?.Dispose();
            _reference = null;
            throw;
        }
    }

    [JSInvokable]
    public Task ChangedAsync(bool matches)
    {
        if (_disposed) return Task.CompletedTask;
        HasEvent = true;
        return receive(this, matches);
    }

    public async ValueTask DisposeAsync()
    {
        _disposed = true;
        var module = _module;
        _module = null;
        try
        {
            if (module is not null) await module.InvokeVoidAsync("unsubscribeMediaQuery", _key);
        }
        catch (JSDisconnectedException) { }
        catch (ObjectDisposedException) { }
        finally
        {
            _reference?.Dispose();
            _reference = null;
        }
    }
}
