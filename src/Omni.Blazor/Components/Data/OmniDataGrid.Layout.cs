using Microsoft.AspNetCore.Components;

using Omni.Blazor.Models;

namespace Omni.Blazor.Components;

public partial class OmniDataGrid<TItem>
{
    /// <summary>Allow moving columns with the settings buttons or by dragging a header.</summary>
    [Parameter] public bool AllowColumnReorder { get; set; }

    /// <summary>Positive page sizes available in the pager. Empty hides the selector.</summary>
    [Parameter] public IReadOnlyList<int>? PageSizeOptions { get; set; }

    /// <summary>Include paging in the view state. Off by default.</summary>
    [Parameter] public bool PersistPaging { get; set; }

    private int? _chosenSize;
    private OmniDataGridColumn<TItem>? _moving;
    private int ActivePageSize => _chosenSize is int size && PageSizeOptions?.Contains(size) == true ? size : PageSize;
    private IEnumerable<int> PageChoices => PageSizeOptions!.Append(PageSize).Where(size => size > 0).Distinct().Order();

    private async Task ChangeSizeAsync(int size)
    {
        if (size <= 0 || size == ActivePageSize || !PageChoices.Contains(size)) return;
        _chosenSize = size;
        _page = 0;
        await ApplyAndRenderAsync();
        if (PersistPaging) await NotifyViewStateChangedAsync();
    }

    private Task DropColumnAsync(OmniDataGridColumn<TItem> target)
    {
        var column = _moving;
        _moving = null;
        return column is null ? Task.CompletedTask : MoveColumnAsync(column, _columns.IndexOf(target));
    }

    private async Task MoveColumnAsync(OmniDataGridColumn<TItem> column, int index)
    {
        if (!AllowColumnReorder || index < 0 || index >= _columns.Count ||
            _columns[index] == column || !_columns.Remove(column)) return;
        _columns.Insert(index, column);
        RecomputeFrozenStyles();
        StateHasChanged();
        await NotifyViewStateChangedAsync();
    }

    /// <summary>Enable header actions by button, context click or Shift+F10.</summary>
    [Parameter] public bool AllowColumnMenu { get; set; }

    private OmniDataGridColumn<TItem>? _menuColumn;

    private void SetMenu(OmniDataGridColumn<TItem> column, bool open)
    {
        if (open && AllowColumnMenu) _menuColumn = column;
        else if (_menuColumn == column) _menuColumn = null;
    }

    /// <summary>Replaces the sort without restoring layout, filters or groups. None clears sorting.</summary>
    public Task SetSortAsync(string propertyName, SortDirection direction)
    {
        if (_disposeState != 0) return Task.CompletedTask;
        if (!Enum.IsDefined(direction)) throw new ArgumentOutOfRangeException(nameof(direction));
        var column = _columns.SingleOrDefault(c => c.ResolvedPropertyName == propertyName);
        if (!AllowSorting || column is not { Sortable: true })
            throw new ArgumentException("Expected a sortable column.", nameof(propertyName));
        if (direction == SortDirection.None ? _sorts.Count == 0 :
            _sorts.Count == 1 && _sorts[0] == (column, direction))
            return Task.CompletedTask;
        return SortColumnAsync(column, direction);
    }

    private async Task SortColumnAsync(OmniDataGridColumn<TItem> column, SortDirection direction)
    {
        _sorts.Clear();
        if (direction != SortDirection.None) _sorts.Add((column, direction));
        _page = 0;
        _shapeMutation++;
        await ApplyAndRenderAsync();
        await NotifyViewStateChangedAsync();
    }

    private async Task PinAsync(OmniDataGridColumn<TItem> column, FrozenPosition? edge)
    {
        column.SetFrozen(edge);
        RecomputeFrozenStyles();
        await NotifyViewStateChangedAsync();
    }

    private Task RunMenuAsync(Func<Task> action)
    {
        _menuColumn = null;
        return action();
    }

    /// <summary>Show the settings drawer for column visibility, grouping and active filters.</summary>
    [Parameter] public bool AllowSettingsPanel { get; set; }

    private bool _panelOpen;
    private string? _panelSearch;

    private IEnumerable<OmniDataGridColumn<TItem>> PanelColumns => _columns.Where(column =>
        (AllowColumnVisibility && column.CanHide || AllowGrouping && column.Groupable || _filters.ContainsKey(column)) &&
        (string.IsNullOrWhiteSpace(_panelSearch) || (column.Title ?? column.ResolvedPropertyName)
            .Contains(_panelSearch.Trim(), StringComparison.CurrentCultureIgnoreCase)));

    /// <summary>Measure rendered cells and resize the visible column within its declared limits.</summary>
    public async Task FitColumnAsync(int visibleIndex)
    {
        if (!AllowColumnResize || _disposeState != 0 || (uint)visibleIndex >= _logicalColumns.Length) return;
        var column = _logicalColumns[visibleIndex];
        if (!column.Resizable) return;
        var prior = column.EffectiveWidth;
        try
        {
            var width = await GridInterop.MeasureColumnAsync(_scroller, visibleIndex);
            if (width > 0 && _disposeState == 0 && AllowColumnResize && column.Resizable &&
                VisibleColumns.ElementAtOrDefault(visibleIndex) == column && column.EffectiveWidth == prior)
                await OnColumnResized(visibleIndex, width);
        }
        catch (Microsoft.JSInterop.JSDisconnectedException) { }
    }

    /// <summary>Remove the user override and restore the declared width, including relative units.</summary>
    public async Task ResetColumnWidthAsync(int visibleIndex)
    {
        if (!AllowColumnResize || _disposeState != 0 || (uint)visibleIndex >= _logicalColumns.Length) return;
        var column = _logicalColumns[visibleIndex];
        if (!column.Resizable) return;
        column.SetWidth(null);
        RecomputeFrozenStyles();
        StateHasChanged();
        await NotifyViewStateChangedAsync();
    }
}
