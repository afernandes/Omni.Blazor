using Microsoft.AspNetCore.Components;

namespace Omni.Blazor.Components;

public partial class OmniTreeGrid<TItem>
{
    /// <summary>Opt into staging validated edits instead of RowUpdated. Persist the entire collection in one transaction.</summary>
    [Parameter] public EventCallback<IReadOnlyList<TItem>> BatchUpdated { get; set; }

    /// <summary>Immutable revision token captured at the first edit of a row.</summary>
    [Parameter] public Func<TItem, object>? VersionSelector { get; set; }

    /// <summary>Return conflicting record keys for the original revisions. Recheck atomically during persistence.</summary>
    [Parameter] public Func<IReadOnlyDictionary<object, object>, CancellationToken, ValueTask<IReadOnlyCollection<object>>>? CheckVersionsAsync { get; set; }

    /// <summary>Validate all staged rows together. Return a message to retain the draft without committing.</summary>
    [Parameter] public Func<IReadOnlyList<TItem>, CancellationToken, ValueTask<string?>>? ValidateBatchAsync { get; set; }

    /// <summary>Conflicting keys from the last preflight check.</summary>
    public IReadOnlyCollection<object> ConflictingKeys { get; private set; } = [];

    private string? _batchError;
    private object? _editVersion;
    private CancellationTokenSource? _batchValidation;
    private readonly Dictionary<object, object> _versions = [];
    private readonly Dictionary<object, TItem> _pending = [];
    private readonly List<(object Key, TItem? Before, bool Existed, TItem After, object? Version)> _history = [];
    private int _cursor;
    private bool BatchBusy => UnconfirmedOperation.HasValue || _conflicts.Count > 0 || _batchValidation is not null || _committing || _changing || _editKey is not null || IsDisposed;
    private TItem Presented(HierarchyRow<TItem> row) => _pending.TryGetValue(row.Key, out var value) ? value : row.Item;

    /// <summary>Number of distinct staged records.</summary>
    public int PendingCount => _pending.Count;

    private void Stage(object key, TItem value)
    {
        bool existed = _pending.TryGetValue(key, out var before);
        _pending[key] = value;
        _history.RemoveRange(_cursor, _history.Count - _cursor);
        if (_history.Count == 100) _history.RemoveAt(0);
        ResetBatchFeedback();
        if (!existed && _editVersion is not null) _versions[key] = _editVersion;
        _history.Add((key, before, existed, value, _versions.GetValueOrDefault(key)));
        _cursor = _history.Count;
    }

    /// <summary>Undo the latest staged edit, up to 100 actions.</summary>
    public bool UndoEdit()
    {
        if (BatchBusy || _cursor == 0) return false;
        var step = _history[--_cursor];
        if (step.Existed) _pending[step.Key] = step.Before!;
        else
        {
            _pending.Remove(step.Key);
            _versions.Remove(step.Key);
        }
        ResetBatchFeedback();
        StateHasChanged();
        return true;
    }

    /// <summary>Redo a staged edit until a new edit replaces the redo history.</summary>
    public bool RedoEdit()
    {
        if (BatchBusy || _cursor >= _history.Count) return false;
        var step = _history[_cursor++];
        _pending[step.Key] = step.After;
        if (step.Version is not null) _versions[step.Key] = step.Version;
        ResetBatchFeedback();
        StateHasChanged();
        return true;
    }

    private void ResetBatchFeedback()
    {
        Issues = [];
        _conflicts.Clear();
        _localFields.Clear();
        _batchError = null;
        ConflictingKeys = [];
    }

    private void ClearBatch()
    {
        var validation = _batchValidation;
        _batchValidation = null;
        validation?.Cancel();
        _versions.Clear();
        _originals.Clear();
        _ancestors.Clear();
        ResetBatchFeedback();
        _pending.Clear();
        _history.Clear();
        _cursor = 0;
    }

    /// <summary>Discard the current draft and all staged changes before persistence.</summary>
    public void CancelBatch()
    {
        if (_committing || UnconfirmedOperation.HasValue || IsDisposed) return;
        DiscardEdit();
        ClearBatch();
        StateHasChanged();
    }

    /// <summary>Send independent copies to BatchUpdated. A failure preserves staged changes for retry.</summary>
    public async Task<bool> CommitBatchAsync()
    {
        if (CommitProvider is not null && BatchUpdated.HasDelegate)
            throw new InvalidOperationException("Choose one batch persistence callback.");
        if (BatchBusy || !Staging || EditCopy is null || _pending.Count == 0) return false;
        var keys = _pending.Keys.ToArray();
        var changes = new List<TItem>(_pending.Count);
        foreach (var (key, item) in _pending)
        {
            var copy = EditCopy(item);
            if (copy is null || ReferenceEquals(copy, item) || !Equals(_hierarchy.GetKey(copy), key))
                throw new InvalidOperationException("EditCopy must preserve identity and isolate the batch.");
            changes.Add(copy);
        }
        ResetBatchFeedback();
        using var source = new CancellationTokenSource();
        _batchValidation = source;
        StateHasChanged();
        try
        {
            if (CheckVersionsAsync is { } check)
            {
                if (_versions.Count != _pending.Count)
                    throw new InvalidOperationException("VersionSelector must supply a revision for every record.");
                var conflicts = await check(new Dictionary<object, object>(_versions), source.Token);
                if (source.IsCancellationRequested || IsDisposed) return false;
                if (conflicts.Count != 0)
                {
                    ConflictingKeys = Array.AsReadOnly(conflicts.Distinct().ToArray());
                    _batchError = Texts.DataGridFormConflict;
                    return false;
                }
            }
            if (ValidateBatchAsync is { } validate)
            {
                var error = await validate(changes.AsReadOnly(), source.Token);
                if (source.IsCancellationRequested || IsDisposed) return false;
                if (!string.IsNullOrWhiteSpace(error))
                {
                    _batchError = error;
                    return false;
                }
            }
            if (changes.Where((item, index) => !Equals(_hierarchy.GetKey(item), keys[index])).Any())
                throw new InvalidOperationException("Batch validation changed a record key.");
            _committing = true;
            if (!await PersistAsync(changes.AsReadOnly(), source.Token)) return false;
            _batchValidation = null;
            ClearBatch();
            return true;
        }
        catch (OperationCanceledException) when (source.IsCancellationRequested) { return false; }
        finally
        {
            if (_batchValidation == source) _batchValidation = null;
            if (!source.IsCancellationRequested) _committing = false;
            if (!IsDisposed) StateHasChanged();
        }
    }
}
