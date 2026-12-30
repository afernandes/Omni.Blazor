using System.Collections;
using Microsoft.AspNetCore.Components.Web.Virtualization;
using Omni.Blazor.Models;

namespace Omni.Blazor.Components;

// The owner supplies the first page and invalidates this window when its query changes.
// Enumeration exposes only retained rows. Keyboard and ARIA indices are absolute.
internal sealed class RemoteOptionWindow<T>(
    List<T> rows, int total, string? search, int pageSize,
    OmniItemsProvider<T> provider, ItemsProviderCoordinator<T> coordinator,
    OptionRetryPolicy? retries, Func<bool> current, Action<bool> loading,
    Func<Exception, Task> failed) : IReadOnlyList<T>
{
    private long _request;
    private bool _pending;
    public int Count => rows.Count;
    public T this[int index] => rows[index];
    public IEnumerator<T> GetEnumerator() => rows.GetEnumerator();
    IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();

    internal int Start { get; private set; }
    internal int Total { get; private set; } = total;
    internal bool ContainsIndex(int index) => (uint)(index - Start) < (uint)Count;

    internal async ValueTask<ItemsProviderResult<int>> LoadAsync(ItemsProviderRequest request)
    {
        if (!current()) return new([], 0);
        var start = request.StartIndex;
        var count = Math.Clamp(Total - start, 0, Math.Min(request.Count, OptionWindow.MaxRows));
        var token = request.CancellationToken;
        token.ThrowIfCancellationRequested();
        var sequence = ++_request;
        if (start >= Start && start + count <= Start + Count)
        {
            if (_pending)
            {
                _pending = false;
                coordinator.CancelCurrent();
                loading(false);
            }
            return new(Enumerable.Range(start, count), Total);
        }

        _pending = true;
        loading(true);
        try
        {
            var next = new List<T>(count);
            var limit = Total;
            while (next.Count < count && start + next.Count < limit)
            {
                var remaining = Math.Min(count - next.Count, limit - start - next.Count);
                var take = Math.Min(remaining, Math.Clamp(pageSize, 1, 1000));
                var page = await coordinator.LoadAsync(provider,
                    new OmniItemsRequest(search, start + next.Count, take), TimeSpan.Zero, token, retries);
                if (page is null || sequence != _request || !current()) return new([], 0);
                limit = page.TotalCount;
                if (page.Items.Count == 0) break;
                next.AddRange(page.Items);
            }

            token.ThrowIfCancellationRequested();
            rows.Clear();
            rows.AddRange(next);
            Start = start;
            Total = limit;
            return new(Enumerable.Range(start, Count), Total);
        }
        catch (OperationCanceledException) when (token.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception error)
        {
            if (sequence == _request && current() && !token.IsCancellationRequested)
                await failed(error);
            return new([], 0);
        }
        finally
        {
            if (sequence == _request)
            {
                _pending = false;
                if (current()) loading(false);
            }
        }
    }
}
