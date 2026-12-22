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

    /// <summary>Application-owned layouts. Bind an empty list to enable creating personal views.</summary>
    [Parameter] public IReadOnlyList<GridPersonalView>? PersonalViews { get; set; }

    /// <summary>Updated collection after a successful change. Use with bind-PersonalViews.</summary>
    [Parameter] public EventCallback<IReadOnlyList<GridPersonalView>> PersonalViewsChanged { get; set; }

    /// <summary>Optional remote atomic write. Compare the expected list with stored revisions before accepting the replacement.</summary>
    [Parameter]
    public Func<IReadOnlyList<GridPersonalView>, IReadOnlyList<GridPersonalView>, CancellationToken,
        ValueTask<bool>>? PersistPersonalViewsAsync
    { get; set; }

    private CancellationTokenSource? _viewWrite;
    private string? _personalName;
    private Guid? _personalId;
    private string? _personalStatus;
    private GridPersonalView? Personal => PersonalViews?.FirstOrDefault(v => v.Id == _personalId);

    private void SelectPersonal(GridPersonalView? view)
    {
        _personalId = view?.Id;
        _personalName = view?.Name;
        _personalStatus = null;
    }

    /// <summary>Create a snapshot or update the metadata of an existing layout. Pass replaceLayout to save current settings.</summary>
    public Task<bool> SavePersonalViewAsync(string name, bool favorite, Guid? id = null, bool replaceLayout = false)
    {
        var original = PersonalViews?.FirstOrDefault(v => v.Id == id);
        if (!GridViewNames.IsValid(name?.Trim(), 80) || name is null || PersonalViews is null ||
            (id.HasValue && original is null) || PersonalViews.Any(v => v.Id != id &&
                string.Equals(v.Name, name.Trim(), StringComparison.OrdinalIgnoreCase)))
            return RejectViewAsync();
        var view = new GridPersonalView(id ?? Guid.NewGuid(), name.Trim(),
            original is null || replaceLayout ? CaptureViewState() : original.Layout, favorite);
        return ChangePersonalAsync(view.Id, view);
    }

    /// <summary>Duplicate an existing layout with a new identity. Omit search and filter values by default.</summary>
    public Task<bool> CopyPersonalViewAsync(Guid id, string name, bool includeCriteria = false)
    {
        if (PersonalViews is not { } views || views.FirstOrDefault(v => v.Id == id) is not { } original ||
            name is null || !GridViewNames.IsValid(name.Trim(), 80) ||
            views.Any(v => string.Equals(v.Name, name.Trim(), StringComparison.OrdinalIgnoreCase)))
            return RejectViewAsync();
        var source = original.Layout;
        var layout = source with
        {
            Columns = source.Columns.ToArray(),
            Sort = source.Sort.ToArray(),
            Groups = source.Groups.ToArray(),
            Search = includeCriteria ? source.Search : null,
            Filters = includeCriteria ? source.Filters.Select(filter => filter with
                { Values = filter.Values?.ToArray() }).ToArray() : [],
            PageIndex = null
        };
        var copy = new GridPersonalView(Guid.NewGuid(), name.Trim(), layout);
        return ChangePersonalAsync(copy.Id, copy);
    }

    /// <summary>Delete a personal view, keeping the active layout intact.</summary>
    public Task<bool> DeletePersonalViewAsync(Guid id) => PersonalViews?.Any(v => v.Id == id) == true
        ? ChangePersonalAsync(id, null) : RejectViewAsync();

    private Task<bool> RejectViewAsync()
    {
        _personalStatus = Texts.GridViewUnavailable;
        return Task.FromResult(false);
    }

    private async Task<bool> ChangePersonalAsync(Guid id, GridPersonalView? view)
    {
        if (_disposeState != 0 || _viewWrite is not null || PersonalViews is not { } current ||
            !PersonalViewsChanged.HasDelegate) return false;
        using var source = new CancellationTokenSource();
        _viewWrite = source;
        var scope = PersistKey;
        try
        {
            var before = Array.AsReadOnly(current.ToArray());
            var next = before.Where(v => v.Id != id).ToList();
            if (view is not null) next.Add(view);
            var result = next.AsReadOnly();
            if (PersistPersonalViewsAsync is { } persist && !await persist(before, result, source.Token))
                return await RejectViewAsync();
            if (source.IsCancellationRequested || _disposeState != 0 || scope != PersistKey ||
                PersonalViews is null || !before.SequenceEqual(PersonalViews)) return false;
            await PersonalViewsChanged.InvokeAsync(result);
            SelectPersonal(view);
            _personalStatus = view is null ? Texts.GridViewRemoved : Texts.GridViewSaved;
            return true;
        }
        catch (OperationCanceledException) when (source.IsCancellationRequested) { return false; }
        finally { _viewWrite = null; }
    }
}
