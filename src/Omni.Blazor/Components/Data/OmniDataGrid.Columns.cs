using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.JSInterop;
using Omni.Blazor.Models;

namespace Omni.Blazor.Components;

public partial class OmniDataGrid<TItem> : IAsyncDisposable
{
    /// <summary>Render only columns near the viewport plus frozen columns. Supports px, rem and percentages of the viewport. Stateful editor columns stay mounted by default.</summary>
    [Parameter] public bool VirtualizeColumns { get; set; }

    /// <summary>Extra pixels to render on each side of the horizontal viewport. Defaults to 240.</summary>
    [Parameter] public int ColumnOverscan { get; set; } = 240;

    private readonly List<GridColumnSlot<TItem>> _slots = [];
    private OmniDataGridColumn<TItem>[] _logicalColumns = [];
    private int _scrollLeft;
    private int _viewportWidth = 1024;
    private CancellationTokenSource? _viewportLifetime;
    private int _viewportGeneration;
    private bool _observingRows;
    private bool _observingGrid;
    private bool _observingColumns;
    private long _minLeft, _maxLeft, _minRight, _maxRight;
    private ElementReference _scroller;
    private string? _windowStyle;
    private bool HasWindow => _windowStyle is not null;
    private int PrefixCount => (AllowMultiSelection ? 1 : 0) + (DetailTemplate is not null ? 1 : 0);
    private bool IndexedRows => (HasWindow || RangeEnabled) && !IsHierarchyMode && !IsGroupMode &&
        DetailTemplate is null;
    private int HeaderRows => 1 + (ColumnGroup is not null && _slots.Count > 0 ? 1 : 0)
        + (AllowColumnFilter && _columns.Any(c => c.Filterable) ? 1 : 0);
    private bool HasAggregateFooter => ShowAggregateRow && _columns.Any(c => c.Aggregate.HasValue);

    private int? AccessibleRowCount
    {
        get
        {
            if (IsDataLoading || !(RemoteVirtualize || IndexedRows || IsHierarchyMode || FlatKeyboardNavigationEnabled)) return null;

            var count = RemoteVirtualize ? _totalCount : IsHierarchyMode ? HierarchyRows.Count : _view.Count;
            if (DetailTemplate is not null && _expanded.Count > 0)
            {
                count += IsHierarchyMode
                    ? HierarchyRows.Count(row => _expanded.Contains(row.Item))
                    : _view.Count(row => _expanded.Contains(row));
            }

            // The empty message occupies one real row. Virtual spacers are not data.
            return HeaderRows + Math.Max(1, count) + (HasAggregateFooter ? 1 : 0);
        }
    }

    // Firefox can omit Shift from the synthesized button click. Keep the modifier
    // only for keyboard activation of this header, until its click or focus loss.
    private OmniDataGridColumn<TItem>? _shiftSortColumn;

    private void TrackSortKey(OmniDataGridColumn<TItem> column, KeyboardEventArgs key)
        => _shiftSortColumn = key.ShiftKey && key.Key is "Enter" or " " ? column : null;

    private void ClearSortKey() => _shiftSortColumn = null;

    private string? PrimarySortDirection(OmniDataGridColumn<TItem> column)
    {
        if (!AllowSorting || !column.Sortable || _sorts.Count == 0 || _sorts[0].Col != column) return null;
        return _sorts[0].Dir == SortDirection.Ascending ? "ascending" : "descending";
    }

    private string? TableStyle
    {
        get
        {
            if (HasWindow || !AllowColumnResize) return _windowStyle;

            // Reserve room for each flexible column. The filler is only needed once all widths are explicit.
            long fixedPixels = 36 * PrefixCount + (EditMode == DataGridEditMode.None ? 0 : 110);
            var flexible = 0;
            foreach (var column in _logicalColumns)
            {
                var width = column.EffectiveWidth;
                if (string.IsNullOrWhiteSpace(width) || width == "auto") flexible++;
                else if (ParsePxWidth(width) is int pixels) fixedPixels += pixels;
                else return null; // Preserve layouts with explicit relative units.
            }
            return flexible == 0 ? null : $"min-width:calc({fixedPixels}px + {8 * flexible}rem)";
        }
    }

    private string? HeaderId(int index) =>
        HasWindow || RangeEnabled || IsHierarchyMode ? $"{Id}-header-{index}" : null;

    private string? CellHeaders(int index, int span)
    {
        if (span <= 1 || HeaderId(index) is null) return HeaderId(index);
        return string.Join(" ", _slots.Where(slot => slot.Column is not null &&
            slot.Index >= index && slot.Index - index < span).Select(slot => HeaderId(slot.Index)));
    }

    private int? LogicalIndex(int index) => HasWindow || RangeEnabled ? PrefixCount + index + 1 : null;

    private bool _pendingFrozenLayout;

    private bool _usesPercent;
    private double _rootFontPixels = 16;
    private OmniDataGridColumn<TItem>? _focusedEditor;

    private EventCallback<FocusEventArgs> EditorFocus(OmniDataGridColumn<TItem> column, bool editing)
        => editing && VirtualizeColumns && column.VirtualizeEditor && column.EditTemplate is not null
            ? EventCallback.Factory.Create<FocusEventArgs>(this, () => { _focusedEditor = column; })
            : default;

    private int? WindowPixels(string? width)
    {
        if (ParsePxWidth(width) is int pixels) return pixels;
        var text = width.AsSpan().Trim();
        if (!VirtualizeColumns && !AdaptiveColumns) return null;
        int suffix = text.EndsWith("%") ? 1
            : text.EndsWith("rem", StringComparison.OrdinalIgnoreCase) ? 3
            : text.EndsWith("px", StringComparison.OrdinalIgnoreCase) ? 2 : 0;
        if (suffix == 0 || !double.TryParse(text[..^suffix], System.Globalization.NumberStyles.AllowDecimalPoint,
            System.Globalization.CultureInfo.InvariantCulture, out var amount) || !(amount > 0)) return null;
        double unit = suffix switch { 1 => _viewportWidth / 100d, 3 => _rootFontPixels, _ => 1d };
        var scaled = Math.Round(amount * unit);
        return scaled <= int.MaxValue ? Math.Max(1, (int)scaled) : null;
    }

    private readonly HashSet<OmniDataGridColumn<TItem>> _adaptiveHidden = [];
    private bool AdaptiveColumns => !AllowCellRange && _columns.Exists(c => c.ResponsivePriority.HasValue);
    private bool MeasureColumns => VirtualizeColumns || AdaptiveColumns;

    private void FitColumns()
    {
        _adaptiveHidden.Clear();
        if (!AdaptiveColumns || _editingRowIndex.HasValue) return;
        var columns = _columns.Where(IsConfiguredColumn).ToArray();
        int Width(OmniDataGridColumn<TItem> column) =>
            WindowPixels(column.EffectiveWidth) ?? Math.Max(144, column.MinResizeWidth);
        long required = columns.Sum(column => (long)Width(column)) + PrefixCount * 36L +
            (EditMode == DataGridEditMode.None ? 0 : 110);
        if (required <= _viewportWidth) return;
        foreach (var column in columns.Reverse().Where(column => column.ResponsivePriority.HasValue &&
            column.CanHide && !column.EffectiveFrozen.HasValue && !column.IsHierarchyAnchor &&
            !_filters.ContainsKey(column) && !_draftFilters.ContainsKey(column))
            .OrderByDescending(column => column.ResponsivePriority))
        {
            if (required <= _viewportWidth || _adaptiveHidden.Count >= columns.Length - 1) break;
            _adaptiveHidden.Add(column);
            required -= Width(column);
        }
    }

    private void PrepareColumns()
    {
        if (_adaptiveHidden.Count != 0 || AdaptiveColumns)
        {
            FitColumns();
            _pendingFrozenLayout = true;
        }
        if (_pendingFrozenLayout)
        {
            _pendingFrozenLayout = false;
            RecomputeFrozenStyles();
        }
        var columns = VisibleColumns.ToArray();
        ReconcileRowEdit();
        SynchronizeRange(columns);
        _logicalColumns = columns;
        _slots.Clear();
        _windowStyle = null;
        _usesPercent = VirtualizeColumns && columns.Any(c => c.EffectiveWidth?.TrimEnd().EndsWith('%') == true);
        if (!VirtualizeColumns || columns.Length == 0 ||
            columns.Any(c => WindowPixels(c.EffectiveWidth) is not > 0))
        {
            for (var i = 0; i < columns.Length; i++)
                _slots.Add(new(columns[i], i));
            return;
        }

        _minLeft = _minRight = long.MinValue;
        _maxLeft = _maxRight = long.MaxValue;
        long offset = 36 * PrefixCount;
        long gap = 0;
        var extra = Math.Max(0, ColumnOverscan);
        for (var i = 0; i < columns.Length; i++)
        {
            var column = columns[i];
            var width = WindowPixels(column.EffectiveWidth)!.Value;
            if (!column.EffectiveFrozen.HasValue)
            {
                // Crossing either edge changes the set of mounted columns.
                var end = offset + width + extra;
                var start = offset - extra;
                if (end <= _scrollLeft) _minLeft = Math.Max(_minLeft, end);
                else _maxLeft = Math.Min(_maxLeft, end);
                if (start < _scrollLeft + (long)_viewportWidth) _minRight = Math.Max(_minRight, start);
                else _maxRight = Math.Min(_maxRight, start);
            }
            var visible = column.EffectiveFrozen.HasValue ||
                (_editingRowIndex.HasValue && EditMode != DataGridEditMode.None && column.EditTemplate is not null &&
                    (!column.VirtualizeEditor || column == _focusedEditor)) ||
                (offset + (long)width > _scrollLeft - (long)extra &&
                 offset < _scrollLeft + (long)_viewportWidth + extra);
            if (visible)
            {
                if (gap > 0) _slots.Add(new(null, i, gap));
                gap = 0;
                _slots.Add(new(column, i));
            }
            else
            {
                gap += width;
            }
            offset += width;
        }
        if (gap > 0) _slots.Add(new(null, columns.Length, gap));
        if (EditMode != DataGridEditMode.None) offset += 110;
        _windowStyle = $"width:max(100%, {offset}px)";
    }

    private async ValueTask ConfigureViewportAsync()
    {
        if (Volatile.Read(ref _disposeState) != 0) return;
        var enabled = RemoteVirtualize || MeasureColumns || RangeEnabled || FrozenRows > 0;
        if (_observingGrid == enabled && _observingColumns == MeasureColumns && _observingRows == RemoteVirtualize) return;
        _observingRows = RemoteVirtualize;
        _observingColumns = MeasureColumns;
        _observingGrid = enabled;
        _selfRef ??= DotNetObjectReference.Create(this);
        _viewportLifetime ??= new CancellationTokenSource();
        var token = _viewportLifetime.Token;
        try
        {
            await GridInterop.ObserveAsync(_scroller, _selfRef, ++_viewportGeneration, enabled, token);
        }
        catch (OperationCanceledException) when (token.IsCancellationRequested) { }
        catch (ObjectDisposedException) when (token.IsCancellationRequested) { }
    }

    /// <summary>Updates the measured viewport for the current observer.</summary>
    [JSInvokable]
    public Task GridViewportChanged(int generation, int left, int width)
        => GridViewportMeasured(generation, left, width, _rootFontPixels);

    /// <summary>Updates viewport and root font size from the same observer measurement.</summary>
    [JSInvokable]
    public Task GridViewportMeasured(int generation, int left, int width, double rootFontPixels) => InvokeAsync(() =>
    {
        if (!_observingGrid || generation != _viewportGeneration || _disposeState != 0 ||
            !MeasureColumns || width <= 0 || left < 0 || !double.IsFinite(rootFontPixels) || rootFontPixels <= 0) return;
        bool fontChanged = _rootFontPixels != rootFontPixels;
        if (!fontChanged && _scrollLeft == left && _viewportWidth == width) return;
        _rootFontPixels = rootFontPixels;
        bool resized = fontChanged || ((_usesPercent || AdaptiveColumns) && _viewportWidth != width);
        if (resized) _pendingFrozenLayout = true;
        _scrollLeft = left;
        _viewportWidth = width;
        var right = left + (long)width;
        if ((AdaptiveColumns && resized) || HasWindow && (resized || left < _minLeft || left >= _maxLeft || right <= _minRight || right > _maxRight))
            StateHasChanged();
    });

    public async ValueTask DisposeAsync()
    {
        var detach = _observingGrid;
        _observingGrid = false;
        Dispose();
        if (!detach) return;
        try
        {
            await GridInterop.DetachAsync(_scroller);
        }
        catch (JSDisconnectedException) { }
        catch (ObjectDisposedException) { }
        GC.SuppressFinalize(this);
    }
}
