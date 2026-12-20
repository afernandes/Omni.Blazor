using Microsoft.AspNetCore.Components;
using Omni.Blazor.Models;

namespace Omni.Blazor.Components;

public partial class OmniDataGrid<TItem>
{
    /// <summary>Allow selecting all server results with exclusions. Requires multi-selection and a unique KeySelector.</summary>
    [Parameter] public bool AllowSelectAllResults { get; set; }

    /// <summary>Receives the complete query selection or null when cleared. SelectedItems represents explicit rows only.</summary>
    [Parameter] public EventCallback<GridResultSelection<TItem>?> ResultSelectionChanged { get; set; }

    private readonly HashSet<object> _exclusions = [];
    private GridState<TItem>? _resultQuery;
    private (GridDataProvider<TItem>? Provider, Func<TItem, object>? Key, long Version, long Shape, string? Search) _resultScope;
    private bool CanSelectResults => AllowSelectAllResults && AllowMultiSelection && DataProvider is not null && KeySelector is not null;
    private bool SelectingResults => _resultQuery is not null;

    /// <summary>Current server selection without materializing pages.</summary>
    public GridResultSelection<TItem>? ResultSelection => _resultQuery is null ? null :
        new(_resultQuery, _resultScope.Version, Array.AsReadOnly(_exclusions.ToArray()));

    /// <summary>Replace explicit rows with all results of the active query.</summary>
    public async Task SelectAllResultsAsync()
    {
        if (!CanSelectResults || _disposeState != 0) return;
        _resultScope = (DataProvider, KeySelector, QueryVersion, _shapeMutation, _search);
        _resultQuery = CreateExportState(0, 0);
        _exclusions.Clear();
        if (Selection.Count > 0)
        {
            Selection.Clear();
            await NotifySelectionChangedAsync();
        }
        await PublishResultsAsync();
    }

    /// <summary>Exit query selection without enumerating the data provider.</summary>
    public Task ClearResultSelectionAsync()
    {
        if (!SelectingResults) return Task.CompletedTask;
        _resultQuery = null;
        _resultScope = default;
        _exclusions.Clear();
        return PublishResultsAsync();
    }

    private Task CheckResultScopeAsync() =>
        SelectingResults && (!CanSelectResults || _resultScope != (DataProvider, KeySelector, QueryVersion, _shapeMutation, _search))
            ? ClearResultSelectionAsync() : Task.CompletedTask;

    private Task PublishResultsAsync()
    {
        if (_disposeState != 0) return Task.CompletedTask;
        StateHasChanged();
        return ResultSelectionChanged.InvokeAsync(ResultSelection);
    }

    private void IncludeResult(TItem item, bool include)
    {
        var key = KeySelector!(item) ?? throw new InvalidOperationException("Result selection requires non-null keys.");
        if (include) _exclusions.Remove(key);
        else _exclusions.Add(key);
    }
}
