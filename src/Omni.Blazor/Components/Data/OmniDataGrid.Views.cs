using Microsoft.AspNetCore.Components;
using Omni.Blazor.Models;

namespace Omni.Blazor.Components;

public partial class OmniDataGrid<TItem>
{
    /// <summary>Named layout slots in browser storage, scoped by PersistKey. Requires stable column names.</summary>
    [Parameter] public IReadOnlyList<string>? ViewNames { get; set; }

    private readonly SemaphoreSlim _namedViewGate = new(1, 1);
    private string? _viewName;
    private string? _viewStatus;
    private int _viewRequest;
    private bool HasViews => !string.IsNullOrWhiteSpace(PersistKey) && ViewNames is { Count: > 0 };
    private string? CurrentView => _viewName is not null && ViewNames?.Contains(_viewName) == true ? _viewName : null;

    private string NamedKey(string name)
    {
        if (!HasViews || string.IsNullOrWhiteSpace(name) || !ViewNames!.Contains(name))
            throw new ArgumentException("Specify a configured view and PersistKey.", nameof(name));
        return $"views/{Uri.EscapeDataString(PersistKey!)}/{Uri.EscapeDataString(name)}";
    }

    /// <summary>Snapshot the current layout without changing other named views.</summary>
    public Task<bool> SaveViewAsync(string name) => WriteViewAsync(name, CaptureViewState());

    /// <summary>Remove a saved layout, leaving the active layout unchanged.</summary>
    public Task<bool> DeleteViewAsync(string name) => WriteViewAsync(name, null);

    private async Task<bool> WriteViewAsync(string name, DataGridViewState? state)
    {
        var key = NamedKey(name);
        var scope = PersistKey;
        ++_viewRequest;
        await _namedViewGate.WaitAsync();
        try
        {
            if (_disposeState != 0 || scope != PersistKey) return false;
            return state is null ? await StateStorage.RemoveAsync(key) : await StateStorage.SaveAsync(key, state);
        }
        finally { _namedViewGate.Release(); }
    }

    /// <summary>Apply a saved layout if it is still the latest requested view.</summary>
    public async Task<bool> LoadViewAsync(string name)
    {
        var key = NamedKey(name);
        var request = ++_viewRequest;
        var revision = _viewStatePersistSequence;
        DataGridViewState? state;
        await _namedViewGate.WaitAsync();
        try
        {
            if (_disposeState != 0 || request != _viewRequest) return false;
            state = await StateStorage.LoadAsync(key);
        }
        finally { _namedViewGate.Release(); }
        if (state is not { Columns: not null, Sort: not null, Filters: not null, Groups: not null } ||
            request != _viewRequest || revision != _viewStatePersistSequence || _disposeState != 0 ||
            _applyingViewState || ViewNames?.Contains(name) != true) return false;
        await ApplyViewStateAsync(state);
        return true;
    }

    private void ChooseView(string? name)
    {
        ++_viewRequest;
        _viewName = name;
        _viewStatus = null;
    }

    private async Task UseViewAsync(Func<string, Task<bool>> operation, string success)
    {
        if (CurrentView is not { } name) return;
        var task = operation(name);
        var request = _viewRequest;
        var ok = await task;
        if (request == _viewRequest) _viewStatus = ok ? success : Texts.GridViewUnavailable;
    }
}
