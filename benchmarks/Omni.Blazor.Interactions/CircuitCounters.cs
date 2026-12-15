using System.Collections.Concurrent;
using Microsoft.AspNetCore.Components.Server.Circuits;

namespace Omni.Blazor.Interactions;

internal sealed class CircuitCounters : CircuitHandler
{
    // Only counts for this benchmark run are retained, never circuit objects.
    private readonly ConcurrentDictionary<string, int> _connections = new();
    private int _disposed;
    private int _opened;
    private int _connected;
    private int _closed;

    public int Disposed => Volatile.Read(ref _disposed);
    public int Opened => Volatile.Read(ref _opened);
    public int Connected => Volatile.Read(ref _connected);
    public int Closed => Volatile.Read(ref _closed);

    internal void RecordDisposal() => Interlocked.Increment(ref _disposed);

    public override Task OnCircuitOpenedAsync(Circuit circuit, CancellationToken cancellationToken)
    {
        Interlocked.Increment(ref _opened);
        return Task.CompletedTask;
    }

    public override Task OnConnectionUpAsync(Circuit circuit, CancellationToken cancellationToken)
    {
        _connections.AddOrUpdate(circuit.Id, 1, static (_, previous) => previous + 1);
        Interlocked.Increment(ref _connected);
        return Task.CompletedTask;
    }

    public override Task OnCircuitClosedAsync(Circuit circuit, CancellationToken cancellationToken)
    {
        Interlocked.Increment(ref _closed);
        return Task.CompletedTask;
    }

    public async Task VerifyAsync(int clients)
    {
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(30));
        while ((Closed < clients || Disposed < clients) && !timeout.IsCancellationRequested)
            await Task.Delay(100);
        if (Opened != clients || Closed != clients || Disposed != clients ||
            _connections.Count != clients || _connections.Values.Any(count => count != 2))
        {
            throw new InvalidOperationException(
                $"Expected one reconnect per client. Opened={Opened}, connected={Connected}, closed={Closed}, disposed={Disposed}.");
        }
    }
}
