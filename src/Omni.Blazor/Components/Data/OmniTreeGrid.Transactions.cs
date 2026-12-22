using Microsoft.AspNetCore.Components;
using Omni.Blazor.Models;

namespace Omni.Blazor.Components;

public partial class OmniTreeGrid<TItem>
{
    /// <summary>Atomic alternative to BatchUpdated. Return Unknown when a write cannot be confirmed.</summary>
    [Parameter] public Func<TreeGridCommit<TItem>, CancellationToken, ValueTask<TreeGridCommitResult<TItem>>>? CommitProvider { get; set; }

    /// <summary>Pending server reconciliation. Edits and retries remain blocked until resolved.</summary>
    public Guid? UnconfirmedOperation => _writeGuard.Pending;

    private readonly GridWriteGuard _writeGuard = new();

    /// <summary>Failures reported by the last transaction.</summary>
    public IReadOnlyList<TreeGridIssue> Issues { get; private set; } = [];

    private readonly Dictionary<object, TItem> _originals = [];
    private readonly Dictionary<object, TItem> _conflicts = [];
    private readonly HashSet<(object Key, string Field)> _localFields = [];
    private readonly Dictionary<object, List<TItem>> _ancestors = [];
    private readonly string _issueId = $"tree-{Guid.NewGuid():N}";
    private bool Staging => BatchUpdated.HasDelegate || CommitProvider is not null;

    private TItem Isolate(TItem item, object key)
    {
        var copy = EditCopy!(item);
        if (copy is null || ReferenceEquals(copy, item) || !Equals(key, _hierarchy.GetKey(copy)))
            throw new InvalidOperationException("EditCopy must preserve the row key and isolate the original.");
        return copy;
    }

    private void RememberRow(int index)
    {
        var row = Rows[index];
        if (_pending.ContainsKey(row.Key)) return;
        _originals[row.Key] = Isolate(row.Item, row.Key);
        var path = new List<TItem>();
        for (int i = ParentIndex(index); i >= 0; i = ParentIndex(i)) path.Add(Rows[i].Item);
        path.Reverse();
        _ancestors[row.Key] = path;
    }

    private async Task<bool> PersistAsync(IReadOnlyList<TItem> items, CancellationToken token)
    {
        if (CommitProvider is not { } provider)
        {
            await BatchUpdated.InvokeAsync(items);
            return true;
        }
        var request = new TreeGridCommit<TItem>(Guid.NewGuid(), items, new Dictionary<object, object>(_versions));
        TreeGridCommitResult<TItem> result;
        try
        {
            result = await provider(request, token);
        }
        catch (Exception error)
        {
            _writeGuard.Block(request.OperationId);
            _batchError = Texts.DataGridFormOutcomeUnknown;
            if (!IsDisposed) await NotifyLoadFailedAsync(error);
            return false;
        }
        if (IsDisposed) return false;
        if (result?.Status == TreeGridCommitStatus.Committed) return true;
        if (result is null || result.Status is not (TreeGridCommitStatus.Conflict or TreeGridCommitStatus.Rejected or TreeGridCommitStatus.Unavailable))
        {
            _writeGuard.Block(request.OperationId);
            _batchError = Texts.DataGridFormOutcomeUnknown;
            return false;
        }
        _batchError = result.Message ?? (result.Status == TreeGridCommitStatus.Conflict
            ? Texts.DataGridFormConflict : EffectiveLoadErrorText);
        if (result.Status == TreeGridCommitStatus.Conflict && result.Conflicts is not null)
        {
            foreach (var item in result.Conflicts)
            {
                var key = _hierarchy.GetKey(item);
                if (!_pending.TryGetValue(key, out var local)) continue;
                _conflicts[key] = Isolate(item, key);
                foreach (var field in _columns.Where(x => x.MergeField is not null))
                {
                    var original = FieldValue(field, _originals[key]);
                    if (Equals(original, FieldValue(field, item)) && !Equals(original, FieldValue(field, local)))
                        _localFields.Add((key, field.Identity));
                }
            }
            ConflictingKeys = _conflicts.Keys.ToArray();
        }
        Issues = result.Issues?.Where(issue => _pending.ContainsKey(issue.Key) &&
            !string.IsNullOrWhiteSpace(issue.Message)).ToArray() ?? [];
        if (Issues.Count > 0) await NavigateToIssueAsync(Issues[0]);
        return false;
    }

    private static object? FieldValue(OmniTreeGridColumn<TItem> column, TItem item)
        => column.Property is null ? column.GetText(item) : column.Property(item);

    /// <summary>After querying the server by operation id, clear a confirmed batch or allow retry of a known failure.</summary>
    public bool ReconcileBatch(Guid operationId, bool committed)
    {
        if (IsDisposed || _committing || !_writeGuard.Confirm(operationId)) return false;
        if (committed) ClearBatch();
        else ResetBatchFeedback();
        StateHasChanged();
        return true;
    }

    /// <summary>Rebase one staged row on its server revision, retaining only explicitly chosen local fields.</summary>
    public bool ResolveConflict(object key, params string[] keepLocal)
    {
        if (IsDisposed || _committing || _editKey is not null || !_conflicts.TryGetValue(key, out var remote) ||
            !ValidNames(keepLocal) || VersionSelector is null) return false;
        var merged = Isolate(remote, key);
        foreach (var id in keepLocal)
        {
            var field = _columns.Find(column => column.Identity == id);
            if (field?.MergeField is not { } merge) return false;
            merged = merge(merged, Isolate(_pending[key], key));
            if (merged is null || !Equals(_hierarchy.GetKey(merged), key)) return false;
        }
        if (VersionSelector(remote) is not { } version) return false;
        _versions[key] = version;
        _originals[key] = remote;
        _pending[key] = merged;
        _conflicts.Remove(key);
        _localFields.RemoveWhere(pair => Equals(pair.Key, key));
        ConflictingKeys = _conflicts.Keys.ToArray();
        if (_conflicts.Count == 0) _batchError = null;
        _history.Clear();
        _cursor = 0;
        StateHasChanged();
        return true;
    }

    private void ChooseField(object key, string field, bool local)
    {
        if (local) _localFields.Add((key, field));
        else _localFields.Remove((key, field));
    }

    private async Task NavigateToIssueAsync(TreeGridIssue issue)
    {
        if (!_ancestors.TryGetValue(issue.Key, out var parents)) return;
        foreach (var parent in parents)
        {
            if (!Issues.Contains(issue) || IsDisposed) return;
            if (!_hierarchy.IsExpanded(_hierarchy.GetKey(parent))) await ExpandAsync(parent);
        }
        int index = RowIndex(issue.Key);
        if (index < 0 || !Issues.Contains(issue) || IsDisposed) return;
        _focusedRow = issue.Key;
        _first = Math.Clamp(First, index - Capacity + 1, index);
        _pendingFocus = index;
        StateHasChanged();
    }

    private string? IssueLink(object key, string field, bool anchor)
    {
        for (int i = 0; i < Issues.Count; i++)
        {
            var issue = Issues[i];
            if (Equals(issue.Key, key) && (issue.Field == field || (anchor && issue.Field is null)))
                return $"{_issueId}-{i}";
        }
        return null;
    }
}
