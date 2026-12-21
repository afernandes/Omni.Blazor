using Microsoft.AspNetCore.Components;
using Omni.Blazor.Models;

namespace Omni.Blazor.Components;

public partial class OmniTreeGrid<TItem>
{
    /// <summary>Creates an independent editable copy with the same stable key.</summary>
    [Parameter] public Func<TItem, TItem>? EditCopy { get; set; }

    /// <summary>Receives the validated copy. Replace the source item after persistence.</summary>
    [Parameter] public EventCallback<TItem> RowUpdated { get; set; }

    private object? _editKey;
    private TItem? _draft;
    private bool _committing;
    private bool CanEdit => EditCopy is not null && RowUpdated.HasDelegate && _searchRows is null && _search is null;

    private int RowIndex(object key)
    {
        for (int i = 0; i < Rows.Count; i++)
            if (Equals(Rows[i].Key, key)) return i;
        return -1;
    }

    /// <summary>Start one edit for a visible, keyed row.</summary>
    public bool BeginEdit(TItem item)
    {
        if (IsDisposed || !CanEdit || _editKey is not null || _committing || _changing) return false;
        int index = RowIndex(_hierarchy.GetKey(item));
        if (index < 0) return false;
        var row = Rows[index];
        var copy = EditCopy!(row.Item);
        if (copy is null || ReferenceEquals(copy, row.Item) || !Equals(row.Key, _hierarchy.GetKey(copy)))
            throw new InvalidOperationException("EditCopy must return an independent copy with the original key.");
        _draft = copy;
        _editKey = row.Key;
        StateHasChanged();
        return true;
    }

    /// <summary>Discard the draft or cancel validation before commit.</summary>
    public void CancelEdit()
    {
        if (_committing || IsDisposed) return;
        DiscardEdit();
        StateHasChanged();
    }

    private void DiscardEdit()
    {
        _editKey = null;
        _draft = default;
        _editError = null;
        var validation = _validation;
        _validation = null;
        validation?.Cancel();
    }

    /// <summary>Persists a validated structural request. Supply refreshed Items or reload affected remote branches.</summary>
    [Parameter] public EventCallback<TreeGridChange<TItem>> ChangeRequested { get; set; }

    private bool _changing;

    /// <summary>Reject invalid visible changes, including moves into descendants. The provider validates the full tree.</summary>
    public async Task<bool> RequestChangeAsync(TreeGridChange<TItem> change)
    {
        if (IsDisposed || !ChangeRequested.HasDelegate || _changing || _editKey is not null ||
            !Enum.IsDefined(change.Operation) || change.Item is null || _search is not null || _searchRows is not null) return false;
        var key = _hierarchy.GetKey(change.Item);
        int source = RowIndex(key);
        int parent = change.ParentKey is null ? -1 : RowIndex(change.ParentKey);
        if ((change.ParentKey is not null && parent < 0) ||
            (change.Operation == TreeGridOperation.Insert ? source >= 0 : source < 0) ||
            (change.Operation == TreeGridOperation.Delete && parent >= 0)) return false;
        if (change.Operation == TreeGridOperation.Move)
        {
            for (int i = parent; i >= 0; i = ParentIndex(i))
                if (i == source) return false;
        }
        _changing = true;
        try
        {
            await ChangeRequested.InvokeAsync(source < 0 ? change : change with { Item = Rows[source].Item });
            return true;
        }
        finally { _changing = false; }
    }

    /// <summary>Return a validation message to keep the draft open, or null to allow commit.</summary>
    [Parameter] public Func<TItem, CancellationToken, ValueTask<string?>>? ValidateEditAsync { get; set; }

    private CancellationTokenSource? _validation;
    private string? _editError;

    /// <summary>Validate a snapshot and commit it once if the row and editor are still current.</summary>
    public async Task<bool> SaveEditAsync(CancellationToken cancellationToken = default)
    {
        if (IsDisposed || !CanEdit || _editKey is null || _draft is null || _validation is not null || _committing)
            return false;
        var key = _editKey;
        if (RowIndex(key) < 0) return false;
        var snapshot = EditCopy!(_draft);
        if (snapshot is null || ReferenceEquals(snapshot, _draft) || !Equals(key, _hierarchy.GetKey(snapshot)))
            return false;
        using var source = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        _validation = source;
        _editError = null;
        StateHasChanged();
        try
        {
            source.Token.ThrowIfCancellationRequested();
            var error = ValidateEditAsync is null ? null : await ValidateEditAsync(snapshot, source.Token);
            if (source.IsCancellationRequested || IsDisposed || _validation != source || RowIndex(key) < 0 ||
                !Equals(key, _hierarchy.GetKey(snapshot))) return false;
            if (!string.IsNullOrWhiteSpace(error))
            {
                _editError = error;
                return false;
            }
            _committing = true;
            await RowUpdated.InvokeAsync(snapshot);
            _editKey = null;
            _draft = default;
            return true;
        }
        catch (OperationCanceledException) when (source.IsCancellationRequested) { return false; }
        finally
        {
            if (_validation == source)
            {
                _validation = null;
                _committing = false;
                if (!IsDisposed) StateHasChanged();
            }
        }
    }
}
