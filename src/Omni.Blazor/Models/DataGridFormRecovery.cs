namespace Omni.Blazor.Models;

/// <summary>
/// A single, opt-in recovery slot. Supply a separate instance per authenticated user,
/// view and data source. The host owns its lifetime across circuits and must evict it
/// on sign-out. Never register this object as an application-wide singleton.
/// </summary>
public sealed class DataGridFormRecovery<TItem, TKey>
    where TItem : class
    where TKey : notnull
{
    private readonly object _sync = new();
    private readonly TimeSpan _maximumAge;
    private readonly TimeProvider _clock;
    private readonly Func<TItem, TItem> _clone;
    private DataGridFormRecoveryEntry<TItem, TKey>? _entry;
    private bool _attached;

    /// <summary>
    /// The clone function must copy mutable members and retain concurrency tokens.
    /// Ordinary drafts expire on access. Unconfirmed writes require reconciliation
    /// even after that interval and remain until resolved or evicted by the host.
    /// </summary>
    public DataGridFormRecovery(Func<TItem, TItem> clone, TimeSpan maximumAge, TimeProvider? clock = null)
    {
        ArgumentNullException.ThrowIfNull(clone);
        ArgumentOutOfRangeException.ThrowIfLessThanOrEqual(maximumAge, TimeSpan.Zero);
        _maximumAge = maximumAge;
        _clone = clone;
        _clock = clock ?? TimeProvider.System;
    }

    /// <summary>Whether the previous form left an unconsumed draft or receipt.</summary>
    public bool HasDraft => Peek() is not null;

    /// <summary>Identity of the interrupted write, when present.</summary>
    public Guid? PendingId => Peek()?.PendingId;

    internal void Attach()
    {
        lock (_sync)
        {
            if (_attached)
                throw new InvalidOperationException("A recovery slot can only serve one active form.");
            _attached = true;
        }
    }

    internal DataGridFormRecoveryEntry<TItem, TKey>? Peek()
    {
        lock (_sync)
        {
            if (_entry is { PendingId: null } entry && _clock.GetUtcNow() - entry.CapturedAt >= _maximumAge)
                _entry = null;
            return _entry;
        }
    }

    internal void Consume()
    {
        lock (_sync) _entry = null;
    }

    internal void Detach(DataGridFormOperation? operation, TKey? key, TItem? item, Guid? pendingId)
    {
        try
        {
            if (operation is null || item is null) return;
            var copy = _clone(item);
            if (copy is null || ReferenceEquals(copy, item))
                throw new InvalidOperationException("Recovery requires a detached copy.");
            lock (_sync)
                _entry = new(operation.Value, key, copy, pendingId, _clock.GetUtcNow());
        }
        finally
        {
            lock (_sync) _attached = false;
        }
    }
}
