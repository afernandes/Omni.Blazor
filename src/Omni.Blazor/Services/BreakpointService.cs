using Microsoft.JSInterop;
using Omni.Blazor.Models;

namespace Omni.Blazor.Services;

/// <summary>
/// Tracks the current responsive breakpoint by subscribing to a debounced
/// <c>window.resize</c> listener in JS. Scoped: one instance per circuit /
/// per WASM app. A single JS listener is shared across all subscribers so we
/// don't pay 1 callback per consumer.
///
/// Typical usage in code-behind:
/// <code>
/// var sub = await Breakpoints.SubscribeAsync(bp => isMobile = bp &lt;= Breakpoint.Sm);
/// // ... later
/// await sub.DisposeAsync();
/// </code>
///
/// Or declaratively wrap a tree with <c>OmniBreakpointProvider</c>.
/// </summary>
public sealed class BreakpointService : IAsyncDisposable
{
    private readonly IOmniResponsiveJsModule _js;

    // Access is serialized by the Blazor renderer. Every await may re-enter.
    private readonly List<BreakpointSubscription> _subscribers = [];
    private ViewportListener? _listener;
    private Task? _connecting;
    private long _revision;
    private Breakpoint _current = Breakpoint.Md;
    private bool _disposed;

    internal BreakpointService(IOmniResponsiveJsModule js) => _js = js;

    /// <summary>Last known breakpoint. Defaults to Md until the first resize event.</summary>
    public Breakpoint Current => _current;

    /// <summary>Number of active subscribers (for leak tests).</summary>
    public int SubscriberCount => _subscribers.Count;

    /// <summary>
    /// Subscribe to breakpoint changes. The handler fires once immediately with
    /// the current breakpoint (so consumers don't have to deal with an
    /// uninitialized first frame) and on every change thereafter.
    /// </summary>
    public async Task<IAsyncDisposable> SubscribeAsync(Func<Breakpoint, Task> handler)
    {
        var subscription = Register(handler);
        await subscription.InitializeAsync();
        return subscription;
    }

    // Components retain the handle before yielding to JavaScript or user callbacks.
    internal BreakpointSubscription Register(Action<Breakpoint> handler)
        => Register(bp => { handler(bp); return Task.CompletedTask; });

    internal BreakpointSubscription Register(Func<Breakpoint, Task> handler)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        ArgumentNullException.ThrowIfNull(handler);
        var subscription = new BreakpointSubscription(this, handler);
        _subscribers.Add(subscription);
        return subscription;
    }

    internal async Task InitializeAsync(BreakpointSubscription subscription)
    {
        var revision = _revision;
        if (_listener is null)
        {
            _listener = new ViewportListener(_js, this);
            _connecting = ConnectAsync(_listener, revision);
        }

        if (_connecting is not null) await _connecting;
        if (!_disposed && revision == _revision)
            await subscription.NotifyAsync(_current);
    }

    private async Task ConnectAsync(ViewportListener listener, long revision)
    {
        var initial = await listener.ConnectAsync();
        if (_listener != listener) return;
        if (initial is null)
        {
            _listener = null;
            await listener.DisposeAsync();
        }
        else if (_revision == revision)
        {
            _current = Parse(initial);
        }
    }

    /// <summary>Convenience overload taking a synchronous action.</summary>
    public Task<IAsyncDisposable> SubscribeAsync(Action<Breakpoint> handler)
        => SubscribeAsync(bp => { handler(bp); return Task.CompletedTask; });

    [JSInvokable]
    public async Task OnBreakpointChanged(string name)
    {
        if (_disposed) return;
        var bp = Parse(name);
        if (bp == _current) return;
        _current = bp;
        var revision = ++_revision;
        foreach (var subscriber in _subscribers.ToArray())
        {
            if (_disposed || revision != _revision) break;
            await subscriber.NotifyAsync(bp);
        }
    }

    private static Breakpoint Parse(string name) => name switch
    {
        "xs" => Breakpoint.Xs,
        "sm" => Breakpoint.Sm,
        "md" => Breakpoint.Md,
        "lg" => Breakpoint.Lg,
        "xl" => Breakpoint.Xl,
        "xxl" => Breakpoint.Xxl,
        _ => Breakpoint.Md
    };

    internal ValueTask RemoveAsync(BreakpointSubscription subscription)
    {
        if (!_subscribers.Remove(subscription) || _subscribers.Count != 0) return ValueTask.CompletedTask;
        return DisconnectAsync();
    }

    private ValueTask DisconnectAsync()
    {
        var listener = _listener;
        _listener = null;
        _connecting = null;
        return listener?.DisposeAsync() ?? ValueTask.CompletedTask;
    }

    public ValueTask DisposeAsync()
    {
        _disposed = true;
        foreach (var subscriber in _subscribers) subscriber.Detach();
        _subscribers.Clear();
        return DisconnectAsync();
    }
}

/// <summary>Convenience comparisons on <see cref="Breakpoint"/>.</summary>
public static class BreakpointExtensions
{
    public static bool IsMobile(this Breakpoint bp) => bp <= Breakpoint.Sm;
    public static bool IsTablet(this Breakpoint bp) => bp == Breakpoint.Md;
    public static bool IsDesktop(this Breakpoint bp) => bp >= Breakpoint.Lg;
    public static bool AtLeast(this Breakpoint bp, Breakpoint min) => bp >= min;
    public static bool AtMost(this Breakpoint bp, Breakpoint max) => bp <= max;
}
