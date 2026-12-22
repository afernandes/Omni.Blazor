using Microsoft.AspNetCore.Components;
using Microsoft.JSInterop;
using Omni.Blazor.Models;
using Omni.Blazor.Utilities;

namespace Omni.Blazor.Components;

public partial class OmniTreeGrid<TItem>
{
    /// <summary>Expose keyboard-accessible ordering, sizing and freezing for uniquely identified columns.</summary>
    [Parameter] public bool AllowColumnSettings { get; set; }

    private Dictionary<string, int> _widths = new(StringComparer.Ordinal);
    private int _frozen;
    private bool FixedColumns => _widths.Count > 0 || _frozen > 0;

    private bool ValidColumns(TreeGridLayout layout) =>
        layout.Version is >= 0 and <= TreeGridLayout.CurrentVersion &&
        layout.Columns is { Length: > 0 } && ValidNames(layout.Columns) &&
        ValidGroups(layout.GroupColumns) && layout.GroupColumns.All(layout.Columns.Contains) &&
        ValidSorts(layout.Sorts) && layout.Sorts.All(sort => layout.Columns.Contains(sort.Property)) &&
        layout.FrozenColumns >= 0 && layout.FrozenColumns <= layout.Columns.Length &&
        layout.Widths is not null && layout.Widths.All(pair => pair.Value is >= 96 and <= 1200 &&
            layout.Columns.Contains(pair.Key, StringComparer.Ordinal)) &&
        layout.Columns.All(name => _columns.Count(column => column.Identity == name) == 1);

    private void SetColumns(TreeGridLayout layout)
    {
        _columnOrder = [.. layout.Columns];
        _widths = new(layout.Widths, StringComparer.Ordinal);
        _frozen = layout.FrozenColumns;
        _sorts = [.. layout.Sorts];
        SetGroups(layout.GroupColumns);
        RefreshAnalysis();
    }

    private int Pixels(OmniTreeGridColumn<TItem> column)
    {
        if (_widths.TryGetValue(column.Identity, out int size)) return size;
        return column.Width is { } width && width.EndsWith("px", StringComparison.OrdinalIgnoreCase) &&
            int.TryParse(width.AsSpan(0, width.Length - 2), out int value) ? Math.Clamp(value, 96, 1200) : 200;
    }

    private string? ColumnWidth(OmniTreeGridColumn<TItem> column) => FixedColumns
        ? $"width:{Pixels(column)}px" : string.IsNullOrWhiteSpace(column.Width) ? null : $"width:{column.Width}";

    private string? TableSize(IReadOnlyList<OmniTreeGridColumn<TItem>> columns)
    {
        if (!FixedColumns) return null;
        int width = columns.Sum(Pixels);
        return StyleBuilder.Empty().AddStyle("width", $"{width}px").AddStyle("min-width", $"{width}px").Build();
    }

    private Dictionary<OmniTreeGridColumn<TItem>, string>? StickyOffsets(IReadOnlyList<OmniTreeGridColumn<TItem>> columns)
    {
        if (_frozen == 0) return null;
        var offsets = new Dictionary<OmniTreeGridColumn<TItem>, string>();
        int left = 0;
        foreach (var column in columns.Take(_frozen))
        {
            offsets[column] = $"inset-inline-start:{left}px";
            left += Pixels(column);
        }
        return offsets;
    }

    private void MoveColumn(int index, int delta)
    {
        var names = VisibleColumns.Select(column => column.Identity).ToArray();
        int target = index + delta;
        if ((uint)target >= names.Length || (uint)index >= names.Length) return;
        (names[index], names[target]) = (names[target], names[index]);
        _columnOrder = names;
        PreferencesChanged();
    }

    private void ResizeColumn(OmniTreeGridColumn<TItem> column, int delta)
    {
        _widths[column.Identity] = Math.Clamp(Pixels(column) + delta, 96, 1200);
        PreferencesChanged();
    }

    private void Freeze(int count)
    {
        _frozen = _frozen == count ? 0 : count;
        PreferencesChanged();
    }

    /// <summary>Apply the final pixel width or destination header from the scoped pointer listener.</summary>
    [JSInvokable]
    public void ApplyTreeColumnGesture(string title, string? destination, int width)
    {
        if (IsDisposed || !AllowColumnSettings) return;
        var names = VisibleColumns.Select(column => column.Identity).ToArray();
        if (!ValidNames(names)) return;
        int from = Array.IndexOf(names, title);
        if (from < 0) return;
        if (destination is null)
        {
            _widths[title] = Math.Clamp(width, 96, 1200);
        }
        else
        {
            int to = Array.IndexOf(names, destination);
            if (to < 0 || from == to) return;
            var ordered = names.ToList();
            ordered.RemoveAt(from);
            ordered.Insert(to, title);
            _columnOrder = ordered.ToArray();
        }
        PreferencesChanged();
        StateHasChanged();
    }
}
