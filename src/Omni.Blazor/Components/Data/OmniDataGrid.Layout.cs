using Microsoft.AspNetCore.Components;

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
}
