using Microsoft.AspNetCore.Components;
using Omni.Blazor.Models;

namespace Omni.Blazor.Components;

public partial class OmniTreeGrid<TItem>
{
    /// <summary>Enable named views in browser storage scoped by PreferenceKey. Does not store filters or records.</summary>
    [Parameter] public bool AllowSavedViews { get; set; }

    /// <summary>Override browser storage for named views. Supply a user-scoped PreferenceKey.</summary>
    [Parameter] public ITreeGridViewStore? ViewStore { get; set; }

    private CancellationTokenSource? _viewRequest;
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
        _viewRequest?.Cancel();
        _viewRequest = null;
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
        using var request = new CancellationTokenSource();
        _viewRequest = request;
        Dictionary<string, TreeGridLayout>? saved = null;
        try
        {
            saved = ViewStore is null ? await Storage.LoadTreeViewsAsync(PreferenceKey!)
                : await ViewStore.LoadAsync(PreferenceKey!, request.Token);
        }
        catch (OperationCanceledException) when (request.IsCancellationRequested) { return; }
        catch (Exception error)
        {
            if (!request.IsCancellationRequested) await NotifyLoadFailedAsync(error);
        }
        finally
        {
            if (_viewRequest == request) _viewRequest = null;
        }
        if (generation != _viewGeneration || IsDisposed) return;
        if (saved is { Count: <= 20 } && saved.All(pair => ValidViewName(pair.Key) && pair.Value is not null &&
            pair.Value.Version is >= 0 and <= TreeGridLayout.CurrentVersion) &&
            saved.Values.Count(view => view.IsDefault) <= 1 &&
            saved.Keys.Distinct(StringComparer.OrdinalIgnoreCase).Count() == saved.Count)
        {
            _views = new(saved, StringComparer.OrdinalIgnoreCase);
            _viewReady = true;
            var preferred = _views.FirstOrDefault(pair => pair.Value.IsDefault).Key;
            if (preferred is not null) ApplyView(preferred);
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
            var snapshot = new TreeGridLayout([], null, OrderedColumns.Select(column => column.Identity).ToArray())
            {
                Version = TreeGridLayout.CurrentVersion,
                HiddenColumns = [.. _hidden],
                IsDefault = next.GetValueOrDefault(name)?.IsDefault == true,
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
        return await PersistViewsAsync(next, delete);
    }

    /// <summary>Rename or copy a view without overwriting an existing name.</summary>
    public Task<bool> RenameViewAsync(string name, string destination, bool copy = false)
    {
        if (!CanUseViews || !ValidViewName(name) || !ValidViewName(destination) ||
            !_views.TryGetValue(name.Trim(), out var view) || _views.ContainsKey(destination.Trim()) ||
            (copy && _views.Count >= 20)) return Task.FromResult(false);
        var next = new Dictionary<string, TreeGridLayout>(_views, StringComparer.OrdinalIgnoreCase);
        if (!copy) next.Remove(name.Trim());
        next.Add(destination.Trim(), view with { IsDefault = !copy && view.IsDefault });
        return PersistViewsAsync(next, false);
    }

    /// <summary>Choose the initial presentation, or clear the preference with null.</summary>
    public Task<bool> SetDefaultViewAsync(string? name)
    {
        if (!CanUseViews || (name is not null && !_views.ContainsKey(name))) return Task.FromResult(false);
        return PersistViewsAsync(_views.ToDictionary(pair => pair.Key,
            pair => pair.Value with { IsDefault = StringComparer.OrdinalIgnoreCase.Equals(pair.Key, name) },
            StringComparer.OrdinalIgnoreCase), false);
    }

    /// <summary>Restore declared column order and widths without deleting named views.</summary>
    public void ResetPresentation()
    {
        if (!CanAnalyze) return;
        SetColumns(new([], null, _columns.Select(field => field.Identity).ToArray()));
        PreferencesChanged();
        StateHasChanged();
    }

    private async Task<bool> PersistViewsAsync(Dictionary<string, TreeGridLayout> next, bool delete)
    {
        var generation = _viewGeneration;
        using var request = new CancellationTokenSource();
        _viewRequest = request;
        _viewBusy = true;
        StateHasChanged();
        try
        {
            bool success = ViewStore is null ? await Storage.SaveTreeViewsAsync(PreferenceKey!, next)
                : await ViewStore.SaveAsync(PreferenceKey!, next, request.Token);
            if (generation != _viewGeneration || IsDisposed) return false;
            if (success)
            {
                _views = next;
                _viewName = null;
            }
            _viewMessage = !success ? Texts.GridViewUnavailable : delete ? Texts.GridViewRemoved : Texts.GridViewSaved;
            return success;
        }
        catch (OperationCanceledException) when (request.IsCancellationRequested) { return false; }
        catch (Exception error)
        {
            if (!request.IsCancellationRequested)
            {
                _viewMessage = Texts.GridViewUnavailable;
                await NotifyLoadFailedAsync(error);
            }
            return false;
        }
        finally
        {
            if (_viewRequest == request) _viewRequest = null;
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
