using Microsoft.AspNetCore.Components;
using Omni.Blazor.Models;
using Omni.Blazor.Services;

namespace Omni.Blazor.Components;

public partial class OmniTreeGrid<TItem>
{
    [Inject] private DataGridStateStorageService Storage { get; set; } = default!;

    /// <summary>Optional per-user browser key for column order, width and freezing. Does not store records or selection.</summary>
    [Parameter] public string? PreferenceKey { get; set; }

    private long _preferenceVersion;
    private bool _restorePending;
    private bool _writing;
    private TreeGridLayout? _pendingColumns;

    private void ResetPreferences()
    {
        _preferenceVersion++;
        _columnOrder = null;
        _hidden.Clear();
        _columnSearch = null;
        _menuColumn = null;
        if (_sorts.Length > 0 || _groups.Length > 0)
        {
            SetGroups([]);
            _sorts = [];
            RefreshAnalysis();
        }
        _widths.Clear();
        _frozen = 0;
        _pendingColumns = null;
        _restorePending = !string.IsNullOrWhiteSpace(PreferenceKey);
    }

    private void PreferencesChanged()
    {
        _preferenceVersion++;
        _restorePending = false;
        if (string.IsNullOrWhiteSpace(PreferenceKey)) return;
        _pendingColumns = new([], null, OrderedColumns.Select(column => column.Identity).ToArray())
        {
            Version = TreeGridLayout.CurrentVersion,
            HiddenColumns = [.. _hidden],
            Sorts = [.. _sorts],
            Widths = new(_widths, StringComparer.Ordinal),
            FrozenColumns = _frozen
        };
    }

    private async Task SynchronizePreferencesAsync()
    {
        if (IsDisposed || string.IsNullOrWhiteSpace(PreferenceKey) || _columns.Count == 0) return;
        if (_restorePending)
        {
            _restorePending = false;
            long version = _preferenceVersion;
            var saved = await Storage.LoadTreeColumnsAsync(PreferenceKey);
            if (!IsDisposed && version == _preferenceVersion && saved is not null &&
                saved.Columns?.Length == _columns.Count && ValidColumns(saved))
            {
                SetColumns(saved);
                StateHasChanged();
            }
        }
        if (_writing || IsDisposed) return;
        _writing = true;
        try
        {
            while (!IsDisposed && _pendingColumns is { } columns && !string.IsNullOrWhiteSpace(PreferenceKey))
            {
                _pendingColumns = null;
                await Storage.SaveTreeColumnsAsync(PreferenceKey, columns);
            }
        }
        finally { _writing = false; }
    }
}
