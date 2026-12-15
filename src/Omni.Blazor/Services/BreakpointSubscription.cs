using Omni.Blazor.Models;

namespace Omni.Blazor.Services;

internal sealed class BreakpointSubscription(BreakpointService owner, Func<Breakpoint, Task> handler) : IAsyncDisposable
{
    private Func<Breakpoint, Task>? _handler = handler;

    internal Task InitializeAsync() => owner.InitializeAsync(this);

    internal async Task NotifyAsync(Breakpoint value)
    {
        if (_handler is null) return;
        try { await _handler(value); }
        catch { /* Isolate failures between subscribers. */ }
    }

    internal void Detach() => _handler = null;

    public ValueTask DisposeAsync()
    {
        Detach();
        return owner.RemoveAsync(this);
    }
}
