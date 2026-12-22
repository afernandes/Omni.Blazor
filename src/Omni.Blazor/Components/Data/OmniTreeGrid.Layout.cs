using Omni.Blazor.Models;

namespace Omni.Blazor.Components;

public partial class OmniTreeGrid<TItem>
{
    private string[]? _columnOrder;

    private IReadOnlyList<OmniTreeGridColumn<TItem>> VisibleColumns => _hidden.Count == 0
        ? OrderedColumns : OrderedColumns.Where(column => !_hidden.Contains(column.Identity)).ToArray();

    private IReadOnlyList<OmniTreeGridColumn<TItem>> OrderedColumns
    {
        get
        {
            if (_columnOrder is null) return _columns;
            var result = _columnOrder.Select(name => _columns.Find(column => column.Identity == name))
                .OfType<OmniTreeGridColumn<TItem>>().ToArray();
            return result.Length == 0 ? _columns : result;
        }
    }

    /// <summary>Capture a serializable snapshot. Supply a stable encoder for non-string keys.</summary>
    public TreeGridLayout CaptureLayout(Func<object, string>? encode = null)
    {
        encode ??= key => key as string ?? throw new InvalidOperationException("Supply a key encoder.");
        var columns = OrderedColumns.Select(column => column.Identity).ToArray();
        var keys = _hierarchy.ExpandedSnapshot().Select(encode).ToArray();
        if (!ValidNames(columns) || !ValidNames(keys))
            throw new InvalidOperationException("Unique column identifiers and stable keys are required.");
        var selected = SelectedItem is null ? null : encode(_hierarchy.GetKey(SelectedItem));
        return new(keys, selected, columns)
        {
            Version = TreeGridLayout.CurrentVersion,
            HiddenColumns = [.. _hidden],
            Sorts = [.. _sorts],
            GroupColumns = [.. _groups],
            Widths = new(_widths, StringComparer.Ordinal),
            FrozenColumns = _frozen
        };
    }

    private static bool ValidNames(string[] names) =>
        !names.Any(string.IsNullOrWhiteSpace) && names.Distinct(StringComparer.Ordinal).Count() == names.Length;

    /// <summary>Restore an explicit snapshot. Resolve selection against current records and decode non-string keys.</summary>
    public async Task<bool> ApplyLayoutAsync(TreeGridLayout layout, Func<string, TItem?> resolveSelection,
        Func<string, object>? decode = null)
    {
        if (IsDisposed || layout is not { Columns.Length: > 0, ExpandedKeys: not null } ||
            layout.ExpandedKeys.Length > MaxVisibleRows || !ValidNames(layout.Columns) || !ValidNames(layout.ExpandedKeys) ||
            !ValidColumns(layout))
            return false;

        decode ??= key => key;
        var keys = layout.ExpandedKeys.Select(decode).ToArray();
        if (keys.Any(key => key is null) || keys.Distinct().Count() != keys.Length) return false;
        var selected = layout.SelectedKey is null ? default : resolveSelection(layout.SelectedKey);
        if (layout.SelectedKey is not null && (selected is null ||
            !Equals(_hierarchy.GetKey(selected), decode(layout.SelectedKey)))) return false;

        SetColumns(layout);
        PreferencesChanged();
        SelectedItem = selected;
        ResetViewport();
        _focusedRow = null;
        _hierarchy.SynchronizeExpandedKeys(keys);
        StateHasChanged();
        await NotifyExpandedAsync(Array.AsReadOnly(keys));
        if (!IsDisposed) await SelectedItemChanged.InvokeAsync(selected);
        return true;
    }
}
