using Microsoft.AspNetCore.Components;
using Omni.Blazor.Models;

namespace Omni.Blazor.Components;

public partial class OmniDataGrid<TItem>
{
    /// <summary>Optional atomic write for staged cells. Takes precedence over CellsPasted only in batch mode.</summary>
    [Parameter] public Func<GridBatchCommit<TItem>, CancellationToken, ValueTask<GridBatchResult>>? CommitProvider { get; set; }

    /// <summary>Immutable row revision captured on the first staged change. Recheck inside the server transaction.</summary>
    [Parameter] public Func<TItem, object>? BatchVersionSelector { get; set; }

    /// <summary>Operation id to query on the server before allowing another write.</summary>
    public Guid? UnconfirmedOperation => _writeGuard.Pending;

    private readonly GridWriteGuard _writeGuard = new();
    private readonly Dictionary<int, object> _versions = [];
    private readonly Dictionary<(int Row, int Column), GridBatchIssue> _conflicts = [];
    private CancellationTokenSource? _commitRequest;
    private string? _batchMessage;
    private bool WriteBlocked => UnconfirmedOperation.HasValue || _conflicts.Count != 0;

    private void StageBatch(IReadOnlyList<DataGridCellChange<TItem>> changes)
    {
        if (CommitProvider is null)
        {
            _draft.Apply(changes.Select(c => (c.Row, c.Column, c.Text)));
            return;
        }
        var revisions = new Dictionary<int, object>();
        if (BatchVersionSelector is { } selector)
        {
            foreach (var cell in changes)
                if (!_versions.ContainsKey(cell.Row) && !revisions.ContainsKey(cell.Row))
                    revisions.Add(cell.Row, selector(cell.Item) ?? throw new InvalidOperationException("Missing row revision."));
        }
        _draft.Apply(changes.Select(c => (c.Row, c.Column, c.Text)));
        foreach (var revision in revisions) _versions.Add(revision.Key, revision.Value);
        _batchMessage = null;
    }

    private async Task<bool> PersistBatchAsync(IReadOnlyList<DataGridCellChange<TItem>> cells, int version)
    {
        if (CommitProvider is not { } provider)
        {
            await CellsPasted.InvokeAsync(cells);
            return true;
        }
        var versions = cells.Select(c => c.Row).Distinct().Where(_versions.ContainsKey)
            .ToDictionary(row => row, row => _versions[row]);
        if (BatchVersionSelector is not null && cells.Any(cell => !versions.ContainsKey(cell.Row)))
            throw new InvalidOperationException("Missing original revision.");
        var request = new GridBatchCommit<TItem>(Guid.NewGuid(), cells, versions);
        using var source = new CancellationTokenSource();
        _commitRequest = source;
        GridBatchResult? result;
        try
        {
            result = await provider(request, source.Token);
        }
        catch (Exception error)
        {
            if (_disposeState != 0) return false;
            _writeGuard.Block(request.OperationId);
            _batchMessage = Texts.DataGridFormOutcomeUnknown;
            await DataLoadFailed.InvokeAsync(error);
            return false;
        }
        finally { _commitRequest = null; }
        if (_disposeState != 0) return false;
        if (result is null || result.Status == GridBatchStatus.Unknown || !Enum.IsDefined(result.Status))
        {
            _writeGuard.Block(request.OperationId);
            _batchMessage = Texts.DataGridFormOutcomeUnknown;
            return false;
        }
        if (version != _rangeVersion) return false;
        if (result.Status == GridBatchStatus.Committed) return true;
        _batchMessage = result.Message ?? (result.Status == GridBatchStatus.Conflict
            ? Texts.DataGridFormConflict : Texts.NotificationError);
        var firstColumns = cells.GroupBy(cell => cell.Row).ToDictionary(group => group.Key, group => group.Min(cell => cell.Column));
        var revisions = new Dictionary<int, object>();
        foreach (var issue in result.Issues ?? [])
        {
            if (!firstColumns.TryGetValue(issue.Row, out var first) || string.IsNullOrWhiteSpace(issue.Message))
                throw new InvalidOperationException("Expected a pending row and an error message.");
            int column = issue.Column ?? first;
            if (_draft[issue.Row, column] is null)
                throw new InvalidOperationException("Expected a pending cell.");
            _cellErrors[(issue.Row, column)] = issue.Message;
            if (result.Status == GridBatchStatus.Conflict && issue.Column.HasValue &&
                issue.ServerText is not null && issue.Revision is not null)
            {
                if (revisions.TryGetValue(issue.Row, out var prior) && !Equals(prior, issue.Revision))
                    throw new InvalidOperationException("Conflicting revisions for the same row.");
                revisions[issue.Row] = issue.Revision;
                _conflicts[(issue.Row, column)] = issue;
            }
        }
        await PasteRejected.InvokeAsync(_batchMessage);
        return false;
    }

    /// <summary>Confirm an authoritative result for the pending operation. Never infer success from a timeout.</summary>
    public bool ReconcileBatch(Guid operationId, bool committed)
    {
        if (_disposeState != 0 || _pasting || !_writeGuard.Confirm(operationId)) return false;
        _batchMessage = null;
        if (committed) ClearDraft();
        StateHasChanged();
        return true;
    }

    /// <summary>Choose a conflicting value and rebase the staged row on the server revision before retrying.</summary>
    public bool ResolveCellConflict(int row, int column, bool keepLocal)
    {
        var address = (row, column);
        if (_disposeState != 0 || _pasting || !_conflicts.TryGetValue(address, out var issue)) return false;
        if (!keepLocal)
        {
            if (issue.ServerText!.IndexOfAny(['\r', '\n', '\t']) >= 0) return false;
            _draft.Apply([(row, column, issue.ServerText)]);
        }
        _draft.ForgetHistory();
        _versions[row] = issue.Revision!;
        _conflicts.Remove(address);
        _cellErrors.Remove(address);
        if (_conflicts.Count == 0)
        {
            _batchMessage = null;
            ValidateDraft();
        }
        StateHasChanged();
        return true;
    }

    private (int Row, int Column)? _issueFocus;

    /// <summary>Move the range and keyboard focus to a reported error, including virtualized columns.</summary>
    public async Task<bool> NavigateToErrorAsync(int row, int column)
    {
        if (_disposeState != 0 || !RangeEnabled || !_cellErrors.ContainsKey((row, column))) return false;
        _issueFocus = (row, column);
        await SelectRangeAsync(new(row, column, row, column));
        return true;
    }

    private async Task RevealIssueAsync()
    {
        if (_issueFocus is not { } cell || !_cellErrors.ContainsKey(cell)) return;
        _issueFocus = null;
        long left = 0;
        if (HasWindow)
            for (int i = 0; i < cell.Column; i++)
                if (!_logicalColumns[i].EffectiveFrozen.HasValue)
                    left += WindowPixels(_logicalColumns[i].EffectiveWidth) ?? 0;
        try
        {
            await GridInterop.FocusIssueAsync(_scroller, cell.Row, cell.Column, left, Virtualize ? RowHeight : 0);
        }
        catch (Microsoft.JSInterop.JSDisconnectedException) { }
    }
}
