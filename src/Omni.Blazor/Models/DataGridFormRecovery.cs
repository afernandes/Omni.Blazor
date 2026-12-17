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

    /// <summary>
    /// Optional synchronous handoff of detached changes to a host-owned queue. Null clears
    /// the saved checkpoint. The host must process changes in order, isolate users and
    /// sources, and protect stored data. Do not perform blocking I/O in this callback.
    /// </summary>
    public Action<DataGridFormRecoveryEntry<TItem, TKey>?>? CheckpointChanged { get; init; }

    /// <summary>Imports one authorized checkpoint into an empty, unattached slot without renewing its age.</summary>
    public bool TryImport(DataGridFormRecoveryEntry<TItem, TKey> entry)
    {
        ArgumentNullException.ThrowIfNull(entry);
        var now = _clock.GetUtcNow();
        if (entry.Item is null || entry.CapturedAt > now || entry.PendingId == Guid.Empty ||
            entry.Operation is not (DataGridFormOperation.Create or DataGridFormOperation.Edit or DataGridFormOperation.Delete) ||
            (entry.Operation != DataGridFormOperation.Create && entry.Key is null) ||
            (entry.Operation == DataGridFormOperation.Delete && entry.PendingId is null) ||
            (entry.PendingId is null && now - entry.CapturedAt >= _maximumAge))
            return false;

        var detached = entry with { Item = Copy(entry.Item) };
        lock (_sync)
        {
            if (_attached || _entry is not null) return false;
            _entry = detached;
            return true;
        }
    }

    internal void Publish(DataGridFormOperation operation, TKey? key, TItem item, Guid? pendingId = null, string? originalVersion = null)
        => CheckpointChanged?.Invoke(new(operation, key, Copy(item), pendingId, _clock.GetUtcNow(), originalVersion));

    private TItem Copy(TItem item)
    {
        var copy = _clone(item);
        if (copy is null || ReferenceEquals(copy, item))
            throw new InvalidOperationException("Recovery requires a detached copy.");
        return copy;
    }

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

    internal void Detach(DataGridFormOperation? operation, TKey? key, TItem? item, Guid? pendingId, string? originalVersion = null)
    {
        try
        {
            if (operation is null || item is null) return;
            var copy = Copy(item);
            lock (_sync)
                _entry = new(operation.Value, key, copy, pendingId, _clock.GetUtcNow(), originalVersion);
        }
        finally
        {
            lock (_sync) _attached = false;
        }
    }
}
