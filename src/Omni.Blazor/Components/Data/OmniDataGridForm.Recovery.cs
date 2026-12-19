using Microsoft.AspNetCore.Components;
using Omni.Blazor.Models;

namespace Omni.Blazor.Components;

public partial class OmniDataGridForm<TItem, TKey>
{
    private DataGridFormRecovery<TItem, TKey>? _attachedRecovery;
    private string? _originalVersion;

    /// <summary>Optional stable, nonempty row version captured before editing or deleting. Providers must also enforce concurrency atomically.</summary>
    [Parameter]
    public Func<TItem, string>? VersionSelector { get; set; }

    private string? ReadVersion(TItem item)
    {
        if (VersionSelector is null) return null;
        var version = VersionSelector(item);
        if (string.IsNullOrWhiteSpace(version))
            throw new InvalidOperationException("VersionSelector must return a nonempty row version.");
        return version;
    }

    private bool _restored;

    /// <summary>
    /// Optional host-owned recovery slot for this user, view and source. Keep it stable
    /// for the lifetime of this form. Reopen the matching row or call RestoreDraftAsync
    /// after verifying access and loading the current source row.
    /// </summary>
    [Parameter]
    public DataGridFormRecovery<TItem, TKey>? Recovery { get; set; }

    private void AttachRecovery()
    {
        if (ReferenceEquals(_attachedRecovery, Recovery)) return;
        if (_attachedRecovery is not null)
            throw new InvalidOperationException("Changing the recovery slot requires a new keyed form.");
        Recovery?.Attach();
        _attachedRecovery = Recovery;
    }

    private void DiscardSavedDraft()
    {
        if (_attachedRecovery?.Peek() is { PendingId: null })
        {
            _attachedRecovery.Consume();
            _attachedRecovery.CheckpointChanged?.Invoke(null);
        }
    }

    private void DetachRecovery()
    {
        var slot = _attachedRecovery;
        if (slot is null) return;
        _attachedRecovery = null;
        var pending = PendingMutation ?? _dispatching;
        var key = _editingSource is null ? default : ResolveKey(_editingSource);
        slot.Detach(pending?.Operation ?? _editorOperation,
            pending is null ? key : pending.Key, pending?.Item ?? _draft, pending?.Id, _originalVersion);
    }

    /// <summary>
    /// Reattach a detached draft without replaying a write. Pass the freshly authorized
    /// row for edits, or no row for creation. A pending deletion may use its saved row
    /// if the service has already removed it. Returns false for an expired or mismatched draft.
    /// </summary>
    public async Task<bool> RestoreDraftAsync(TItem? currentItem = null)
    {
        bool restored = false;
        await InvokeAsync(() =>
        {
            if (Volatile.Read(ref _disposeState) != 0 || _attachedRecovery?.Peek() is not { } entry)
                return;
            restored = Restore(entry, currentItem);
            if (restored) StateHasChanged();
        });
        return restored;
    }

    private bool Restore(DataGridFormRecoveryEntry<TItem, TKey> entry, TItem? current)
    {
        if (HasActiveOperation || WriteBlocked || _draft is not null || _confirmationItem is not null)
            return false;

        if (entry.Operation == DataGridFormOperation.Create)
        {
            if (current is not null || !CanCreate) return false;
        }
        else
        {
            if (entry.Operation == DataGridFormOperation.Delete) current ??= entry.Item;
            if (current is null || !EqualityComparer<TKey>.Default.Equals(ResolveKey(current), entry.Key!) ||
                !EqualityComparer<TKey>.Default.Equals(ResolveKey(entry.Item), entry.Key!))
                return false;
            if (entry.Operation == DataGridFormOperation.Delete ? !CanDelete(current) : !CanEdit(current))
                return false;
        }

        _originalVersion = entry.OriginalVersion;
        if (entry.Operation == DataGridFormOperation.Delete)
        {
            _confirmationItem = current;
        }
        else
        {
            _draft = entry.Item;
            _editingSource = current;
            _editorOperation = entry.Operation;
            _editorDirty = _restored = true;
        }
        if (entry.PendingId is { } id)
            PendingMutation = new(id, entry.Operation, entry.Key, entry.Item);

        _operationFailure = null;
        _attachedRecovery!.Consume();
        return true;
    }
}
