using Microsoft.AspNetCore.Components;

namespace Omni.Blazor.Components;

public partial class OmniTreeGrid<TItem>
{
    /// <summary>Opt into staging validated edits instead of RowUpdated. Persist the entire collection in one transaction.</summary>
    [Parameter] public EventCallback<IReadOnlyList<TItem>> BatchUpdated { get; set; }

    private readonly Dictionary<object, TItem> _pending = [];
    private readonly List<(object Key, TItem? Before, bool Existed, TItem After)> _history = [];
    private int _cursor;
    private bool BatchBusy => _committing || _changing || _editKey is not null || IsDisposed;
    private TItem Presented(HierarchyRow<TItem> row) => _pending.TryGetValue(row.Key, out var value) ? value : row.Item;

    /// <summary>Number of distinct staged records.</summary>
    public int PendingCount => _pending.Count;

    private void Stage(object key, TItem value)
    {
        bool existed = _pending.TryGetValue(key, out var before);
        _pending[key] = value;
        _history.RemoveRange(_cursor, _history.Count - _cursor);
        if (_history.Count == 100) _history.RemoveAt(0);
        _history.Add((key, before, existed, value));
        _cursor = _history.Count;
    }

    /// <summary>Undo the latest staged edit, up to 100 actions.</summary>
    public bool UndoEdit()
    {
        if (BatchBusy || _cursor == 0) return false;
        var step = _history[--_cursor];
        if (step.Existed) _pending[step.Key] = step.Before!;
        else _pending.Remove(step.Key);
        StateHasChanged();
        return true;
    }

    /// <summary>Redo a staged edit until a new edit replaces the redo history.</summary>
    public bool RedoEdit()
    {
        if (BatchBusy || _cursor >= _history.Count) return false;
        var step = _history[_cursor++];
        _pending[step.Key] = step.After;
        StateHasChanged();
        return true;
    }

    private void ClearBatch()
    {
        _pending.Clear();
        _history.Clear();
        _cursor = 0;
    }

    /// <summary>Discard the current draft and all staged changes before persistence.</summary>
    public void CancelBatch()
    {
        if (_committing || IsDisposed) return;
        DiscardEdit();
        ClearBatch();
        StateHasChanged();
    }

    /// <summary>Send independent copies to BatchUpdated. A failure preserves staged changes for retry.</summary>
    public async Task<bool> CommitBatchAsync()
    {
        if (BatchBusy || !BatchUpdated.HasDelegate || EditCopy is null || _pending.Count == 0) return false;
        var changes = new List<TItem>(_pending.Count);
        foreach (var (key, item) in _pending)
        {
            var copy = EditCopy(item);
            if (copy is null || ReferenceEquals(copy, item) || !Equals(_hierarchy.GetKey(copy), key))
                throw new InvalidOperationException("EditCopy must preserve identity and isolate the batch.");
            changes.Add(copy);
        }
        _committing = true;
        StateHasChanged();
        try
        {
            await BatchUpdated.InvokeAsync(changes.AsReadOnly());
            ClearBatch();
            return true;
        }
        finally
        {
            _committing = false;
            if (!IsDisposed) StateHasChanged();
        }
    }
}
