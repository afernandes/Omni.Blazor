namespace Omni.Blazor.Components;

// Owned by one component and accessed only on its renderer's synchronization context.
// Each operation disposes its own token source, even when a provider ignores cancellation.
internal sealed class SelectedItemsResolver<T> : IDisposable
{
    private CancellationTokenSource? _pending;
    private T[] _keys = [];
    private object? _source;
    private bool _disposed;

    internal IReadOnlyList<T> Items { get; private set; } = [];

    internal async Task RefreshAsync(
        IEnumerable<T> selected,
        IEnumerable<T> loaded,
        Func<T, T?> keyOf,
        IEqualityComparer<T> comparer,
        Func<IReadOnlyList<T>, CancellationToken, ValueTask<IReadOnlyList<T>>> resolve,
        object source,
        Action changed,
        Func<Exception, Task> failed)
    {
        if (_disposed) return;
        var keys = selected.Where(key => key is not null).Distinct(comparer).ToArray();
        if (Equals(_source, source) && keys.SequenceEqual(_keys, comparer)) return;

        Reset();
        _source = source;
        _keys = keys;
        if (keys.Length == 0) return;

        var missing = keys.ToHashSet(comparer);
        foreach (var item in loaded)
        {
            if (keyOf(item) is { } key) missing.Remove(key);
            if (missing.Count == 0) return;
        }

        using var request = new CancellationTokenSource();
        _pending = request;
        try
        {
            var result = await resolve(keys.Where(missing.Contains).ToArray(), request.Token);
            if (request.IsCancellationRequested) return;
            var matches = new List<T>(missing.Count);
            foreach (var item in result)
            {
                if (keyOf(item) is { } key && missing.Remove(key)) matches.Add(item);
                if (missing.Count == 0) break;
            }
            Items = matches;
        }
        catch (Exception error)
        {
            if (!request.IsCancellationRequested) await failed(error);
            return;
        }
        finally
        {
            if (ReferenceEquals(_pending, request)) _pending = null;
        }
        if (!_disposed && !request.IsCancellationRequested) changed();
    }

    internal void Reset()
    {
        var pending = _pending;
        _pending = null;
        Items = [];
        _keys = [];
        _source = null;
        pending?.Cancel();
    }

    public void Dispose()
    {
        _disposed = true;
        Reset();
    }
}
