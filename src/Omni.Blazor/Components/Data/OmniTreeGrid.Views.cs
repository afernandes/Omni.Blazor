using Microsoft.AspNetCore.Components;
using Omni.Blazor.Models;

namespace Omni.Blazor.Components;

public partial class OmniTreeGrid<TItem>
{
    /// <summary>Enable named views in browser storage scoped by PreferenceKey. Does not store filters or records.</summary>
    [Parameter] public bool AllowSavedViews { get; set; }

    private Dictionary<string, TreeGridLayout> _views = new(StringComparer.OrdinalIgnoreCase);
    private long _viewGeneration;
    private bool _loadViews;
    private bool _viewBusy;
    private bool _viewReady;
    private string? _viewName;
    private string? _viewMessage;
    private bool ViewsEnabled => AllowSavedViews && !string.IsNullOrWhiteSpace(PreferenceKey);
    private bool CanUseViews => CanAnalyze && ViewsEnabled && _viewReady && !_viewBusy;

    private void ResetViews()
    {
        _viewGeneration++;
        _views.Clear();
        _viewName = _viewMessage = null;
        _viewReady = false;
        _viewBusy = false;
        _loadViews = ViewsEnabled;
    }

    private static bool ValidViewName(string? name) =>
        !string.IsNullOrWhiteSpace(name) && name.Length <= 64 && !name.Any(char.IsControl);

    private async Task RestoreViewsAsync()
    {
        if (!_loadViews || !ViewsEnabled || IsDisposed || _columns.Count == 0) return;
        _loadViews = false;
        var generation = _viewGeneration;
        var saved = await Storage.LoadTreeViewsAsync(PreferenceKey!);
        if (generation != _viewGeneration || IsDisposed) return;
        if (saved is { Count: <= 20 } && saved.All(pair => ValidViewName(pair.Key) && pair.Value is not null &&
            pair.Value.Version is >= 0 and <= TreeGridLayout.CurrentVersion) &&
            saved.Keys.Distinct(StringComparer.OrdinalIgnoreCase).Count() == saved.Count)
        {
            _views = new(saved, StringComparer.OrdinalIgnoreCase);
            _viewReady = true;
        }
        else _viewMessage = Texts.GridViewUnavailable;
        StateHasChanged();
    }

    /// <summary>Create or replace a named presentation. At most twenty names are stored per preference key.</summary>
    public Task<bool> SaveViewAsync(string name) => WriteViewAsync(name, false);

    /// <summary>Remove a saved presentation without changing the current tree.</summary>
    public Task<bool> DeleteViewAsync(string name) => WriteViewAsync(name, true);

    private async Task<bool> WriteViewAsync(string name, bool delete)
    {
        if (!CanUseViews || !ValidViewName(name)) return false;
        name = name.Trim();
        var next = new Dictionary<string, TreeGridLayout>(_views, StringComparer.OrdinalIgnoreCase);
        if (delete)
        {
            if (!next.Remove(name)) return false;
        }
        else
        {
            var snapshot = new TreeGridLayout([], null, VisibleColumns.Select(column => column.Identity).ToArray())
            {
                Version = TreeGridLayout.CurrentVersion,
                Widths = new(_widths, StringComparer.Ordinal),
                FrozenColumns = _frozen,
                Sorts = [.. _sorts],
                GroupColumns = [.. _groups]
            };
            if (!ValidColumns(snapshot) || (next.Count >= 20 && !next.ContainsKey(name)))
            {
                _viewMessage = Texts.GridViewUnavailable;
                StateHasChanged();
                return false;
            }
            next[name] = snapshot;
        }
        var generation = _viewGeneration;
        _viewBusy = true;
        StateHasChanged();
        try
        {
            bool success = await Storage.SaveTreeViewsAsync(PreferenceKey!, next);
            if (generation != _viewGeneration || IsDisposed) return false;
            if (success)
            {
                _views = next;
                _viewName = null;
            }
            _viewMessage = !success ? Texts.GridViewUnavailable : delete ? Texts.GridViewRemoved : Texts.GridViewSaved;
            return success;
        }
        finally
        {
            if (generation == _viewGeneration && !IsDisposed)
            {
                _viewBusy = false;
                StateHasChanged();
            }
        }
    }

    /// <summary>Restore columns, ordering and grouping. Keep current data, filters and selection.</summary>
    public bool ApplyView(string name)
    {
        if (!CanUseViews || !ValidViewName(name)) return false;
        if (!_views.TryGetValue(name.Trim(), out var view) || view.Columns?.Length != _columns.Count || !ValidColumns(view))
        {
            _viewMessage = Texts.GridViewUnavailable;
            StateHasChanged();
            return false;
        }
        SetColumns(view);
        PreferencesChanged();
        _viewMessage = Texts.GridViewApplied;
        StateHasChanged();
        return true;
    }
}
