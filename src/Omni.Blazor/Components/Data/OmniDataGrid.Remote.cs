using Microsoft.AspNetCore.Components;
using Microsoft.JSInterop;
using Omni.Blazor.Models;

namespace Omni.Blazor.Components;

public partial class OmniDataGrid<TItem>
{
    /// <summary>
    /// With Virtualize and DataProvider, request a bounded window of flat, fixed-height rows
    /// as the user scrolls. Supply KeySelector for editing or selection. The provider must
    /// honor Skip and Top and return the full filtered TotalCount. RefreshAsync invalidates
    /// the current window. Grouping, hierarchy, detail rows and cell ranges are unsupported.
    /// </summary>
    [Parameter] public bool RemoteVirtualize { get; set; }

    // A million normal rows exceed the CSS layout height limit in several engines.
    // Only the unmounted spacers are compressed. Rendered rows retain their real height.
    private const int ScrollExtent = 8_000_000;
    private int _windowOffset, _windowRevision, _firstVisible, _visibleCount;
    private double _measuredHeight;
    private GridDataProvider<TItem>? _windowSource;
    private Func<TItem, object>? _windowKey;
    private long _windowVersion;
    private GridState<TItem>? _windowQuery;
    private (int Skip, int Top)? _pendingWindow;

    private double RemoteRowHeight => _measuredHeight > 0 ? _measuredHeight : RowHeight;
    private double SpacerSpace => Math.Max(0, Math.Min(ScrollExtent, _totalCount * RemoteRowHeight)
        - _view.Count * RemoteRowHeight);
    private double BeforeWindow
    {
        get
        {
            double h = RemoteRowHeight;
            if (_totalCount * h <= ScrollExtent) return _windowOffset * h;
            // Keep the previous window at its own position until the new rows arrive.
            int anchor = Math.Clamp(_firstVisible, _windowOffset,
                _windowOffset + Math.Max(0, _view.Count - _visibleCount));
            double position = anchor / (double)Math.Max(1, _totalCount - _visibleCount);
            return Math.Clamp(position * (ScrollExtent - _visibleCount * h)
                - (anchor - _windowOffset) * h, 0, SpacerSpace);
        }
    }

    private static string SpacerStyle(double height) =>
        FormattableString.Invariant($"height:{height:0.###}px;padding:0;border:0;line-height:0");

    private void CheckRemoteMode()
    {
        if (!RemoteVirtualize)
        {
            if (_windowQuery is not null) ResetRemoteWindow();
            return;
        }
        if (!Virtualize || DataProvider is null)
            throw new InvalidOperationException("RemoteVirtualize requires Virtualize and DataProvider.");
        if (IsGroupMode || AllowGrouping || IsHierarchyMode || DetailTemplate is not null || AllowCellRange)
            throw new InvalidOperationException("RemoteVirtualize requires flat rows without groups, details or cell ranges.");
        if ((AllowMultiSelection || AllowKeyboardNavigation || EditMode != DataGridEditMode.None) && KeySelector is null)
            throw new InvalidOperationException("Remote editing and selection require KeySelector.");
        if (!float.IsFinite(RowHeight) || RowHeight <= 0)
            throw new ArgumentOutOfRangeException(nameof(RowHeight));
        if (OverscanCount is < 0 or > 1024)
            throw new ArgumentOutOfRangeException(nameof(OverscanCount));
    }

    private void ResetRemoteWindow()
    {
        _windowRevision++;
        _windowOffset = _firstVisible = _visibleCount = 0;
        _measuredHeight = 0;
        _windowQuery = null;
        _windowSource = null;
        _windowKey = null;
        _pendingWindow = null;
        _view = [];
        _totalCount = 0;
        CancelEdit();
    }

    private async Task<Exception?> ApplyRemoteQueryAsync(GridState<TItem> query, int sequence)
    {
        if (_windowVersion != QueryVersion || _windowQuery is not { } old || !Equals(_windowSource, DataProvider) || !Equals(_windowKey, KeySelector)
            || old.AdvancedFilter != query.AdvancedFilter || old.Search != query.Search || !old.Sort.SequenceEqual(query.Sort) || !old.Filters.SequenceEqual(query.Filters))
        {
            ResetRemoteWindow();
        }

        _windowVersion = QueryVersion;
        _windowQuery = query;
        _windowSource = DataProvider;
        _windowKey = KeySelector;
        int take = _visibleCount == 0 ? 32 : _visibleCount + 2 * OverscanCount;
        return await LoadRemoteRowsAsync(sequence, Math.Max(0, _firstVisible - OverscanCount), take);
    }

    /// <summary>Receives the current scroll window from the scoped grid observer.</summary>
    [JSInvokable]
    public Task GridRowsChanged(int generation, int revision, int first, int visible, double height) =>
        InvokeAsync(async () =>
        {
            if (_disposeState != 0 || !_observingGrid || generation != _viewportGeneration ||
                revision != _windowRevision || !RemoteVirtualize || _windowQuery is null ||
                _searchDebounceCts is not null || _totalCount <= 0 || first < 0 ||
                visible is < 1 or > 4096 || !double.IsFinite(height) || height <= 0) return;

            int start = Math.Clamp(first, 0, Math.Max(0, _totalCount - visible));
            int skip = Math.Max(0, start - OverscanCount);
            int take = visible + 2 * OverscanCount;
            bool resized = _measuredHeight != height || _visibleCount != visible;
            bool moved = _firstVisible != start;
            _firstVisible = start;
            _visibleCount = visible;
            _measuredHeight = height;
            long end = Math.Min((long)_totalCount, (long)start + visible);
            bool cached = start >= _windowOffset && end <= (long)_windowOffset + _view.Count;
            if (!cached && _pendingWindow is { } pending && start >= pending.Skip &&
                end <= (long)pending.Skip + pending.Top) return;
            if (cached && _pendingWindow is null && (!moved || _loadError is null))
            {
                if (resized || (moved && _totalCount * height > ScrollExtent))
                    StateHasChanged();
                return;
            }
            int sequence = InvalidateRemoteLoad();
            if (!IsCurrentLoad(sequence)) return;
            if (cached)
                _pendingWindow = null;
            else
                await LoadRemoteRowsAsync(sequence, skip, take);
            if (IsCurrentLoad(sequence)) StateHasChanged();
        });

    private async Task<Exception?> LoadRemoteRowsAsync(int sequence, int skip, int take)
    {
        var query = _windowQuery! with { Skip = skip, Top = take };
        using var source = new CancellationTokenSource();
        _loadCts = source;
        _pendingWindow = (skip, take);
        try
        {
            var load = LoadWindowAsync(_windowSource!, query, true, source.Token);
            if (!load.IsCompleted && IsCurrentLoad(sequence)) StateHasChanged();
            var (page, offset) = await load;
            if (!IsCurrentLoad(sequence)) return null;
            int total = Count ?? page?.TotalCount ?? 0;
            if (total < 0 || page is null || page.Items.Count < Math.Min(take, Math.Max(0, total - offset)))
                throw new InvalidOperationException("Incomplete DataProvider window or invalid TotalCount.");
            var rows = page.Items.Take(Math.Min(take, Math.Max(0, total - offset))).ToList();
            if (KeySelector is { } key)
            {
                HashSet<object> seen = [];
                int? editing = null;
                for (int i = 0; i < rows.Count; i++)
                {
                    var identity = key(rows[i]);
                    if (identity is null || !seen.Add(identity))
                        throw new InvalidOperationException("Remote rows require distinct non-null keys.");
                    if (_editingRowIndex.HasValue && _editingRow is not null && Equals(key(_editingRow), identity))
                    {
                        rows[i] = _editingRow;
                        editing = offset + i;
                    }
                }
                if (editing.HasValue) _editingRowIndex = editing;
            }
            int focused = _windowOffset + _keyboardRowIndex;
            _windowOffset = offset;
            _firstVisible = Math.Clamp(_firstVisible, 0, Math.Max(0, total - _visibleCount));
            _view = rows;
            _totalCount = total;
            if (AllowKeyboardNavigation)
            {
                _keyboardRowIndex = focused - offset;
                if (_keyboardRowIndex < 0 || _keyboardRowIndex >= rows.Count)
                {
                    // Fractional scroll positions can leave the first row partly
                    // behind the sticky header. Tab into a fully visible row.
                    int entry = _firstVisible > 0 && _visibleCount > 1 ? _firstVisible + 1 : _firstVisible;
                    _keyboardRowIndex = FindSelectableRowIndex(Math.Max(0, entry - offset), 1);
                }
                SynchronizeKeyboardRowIndex();
            }
            _serverAggregates = SnapshotAggregates(page.Aggregates);
            _allGroups = null;
            return null;
        }
        catch (Exception error)
        {
            if (!IsCurrentLoad(sequence) || source.IsCancellationRequested) return null;
            _loadError = Texts.SearchFailed;
            await DataLoadFailed.InvokeAsync(error);
            return error;
        }
        finally
        {
            if (IsCurrentLoad(sequence)) _pendingWindow = null;
            Interlocked.CompareExchange(ref _loadCts, null, source);
        }
    }

    private async Task MoveRemoteFocusAsync(int current, string key)
    {
        if (_windowQuery is null || _searchDebounceCts is not null || _disposeState != 0) return;
        int direction = key is "ArrowUp" or "End" ? -1 : 1;
        int target = key switch
        {
            "Home" => 0,
            "End" => _totalCount - 1,
            _ => current + direction
        };
        if ((uint)target >= (uint)_totalCount) return;

        int local = FindSelectableRowIndex(target - _windowOffset, direction);
        if (local < 0)
        {
            // Never walk an unbounded number of pages for a RowSelectable predicate.
            if (target >= _windowOffset && target < _windowOffset + _view.Count)
                target = direction > 0 ? _windowOffset + _view.Count : _windowOffset - 1;
            if ((uint)target >= (uint)_totalCount) return;
            int visible = Math.Max(1, _visibleCount);
            int take = _visibleCount == 0 ? 32 : visible + 2 * OverscanCount;
            int skip = Math.Clamp(direction > 0 ? target - OverscanCount : target - take + 1 + OverscanCount,
                0, Math.Max(0, _totalCount - take));
            int sequence = InvalidateRemoteLoad();
            if (!IsCurrentLoad(sequence)) return;
            _firstVisible = Math.Clamp(direction > 0 ? target : target - visible + 1, 0, Math.Max(0, _totalCount - visible));
            var failure = await LoadRemoteRowsAsync(sequence, skip, take);
            if (failure is not null || !IsCurrentLoad(sequence)) return;
            local = FindSelectableRowIndex(target - _windowOffset, direction);
            if (local < 0) return;
        }
        else if (_pendingWindow.HasValue || _loadError is not null)
        {
            // A cached Home/arrow is newer than a pending End or scroll.
            int sequence = InvalidateRemoteLoad();
            if (!IsCurrentLoad(sequence)) return;
            _pendingWindow = null;
        }

        int absolute = _windowOffset + local;
        int span = Math.Max(1, _visibleCount);
        _firstVisible = Math.Clamp(_firstVisible, Math.Max(0, absolute - span + 1),
            Math.Min(absolute, Math.Max(0, _totalCount - span)));
        _keyboardRowIndex = local;
        _pendingKeyboardFocusIndex = absolute;
        if (SelectionFollowsFocus) await SelectSingleRowAsync(_view[local]);
    }

    private bool SameIdentity(TItem left, TItem right) => RemoteVirtualize && KeySelector is { } key
        ? Equals(key(left), key(right))
        : EqualityComparer<TItem>.Default.Equals(left, right);

    private HashSet<object>? _selectedKeys;

    private string SelectionScope => RemoteVirtualize ? Texts.GridSelectWindow
        : EffectivePaging ? Texts.GridSelectPage : Texts.SelectAllRows;

    private void IndexSelection()
    {
        // SelectedItems can be mutated in place, even with unchanged Count.
        if (!RemoteVirtualize || !AllowMultiSelection)
        {
            _selectedKeys = null;
            return;
        }
        _selectedKeys ??= [];
        _selectedKeys.Clear();
        foreach (var item in Selection) _selectedKeys.Add(KeySelector!(item));
    }

    private bool IsSelectedRow(TItem item) => SelectingResults
        ? !_exclusions.Contains(KeySelector!(item))
        : RemoteVirtualize
        ? _selectedKeys is { Count: > 0 } && _selectedKeys.Contains(KeySelector!(item))
        : Selection.Contains(item);

    private void SetRowSelected(TItem item, bool selected)
    {
        if (RemoteVirtualize)
            Selection.RemoveWhere(current => SameIdentity(current, item));
        if (selected) Selection.Add(item);
        else if (!RemoteVirtualize) Selection.Remove(item);
    }

    /// <summary>Capture filters, grouping and ordering for a flat window. Use top zero for query-only operations. Expanded paths are specific to screen loads.</summary>
    public GridState<TItem> CaptureQuery(int skip, int top)
        => CreateQuery(skip, top, []);

    private GridState<TItem> CreateQuery(int skip, int top, IReadOnlyList<IReadOnlyList<object?>> paths)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(skip);
        ArgumentOutOfRangeException.ThrowIfNegative(top);
        SortDescriptor[] sorts = _sorts.Count == 0 ? [] : _sorts.Where(sort => sort.Dir != SortDirection.None)
            .Select(sort => new SortDescriptor(sort.Col.ResolvedPropertyName, sort.Dir)).ToArray();
        return new(skip, top, GridFilterRules.Search(_search), Array.AsReadOnly(sorts),
            Array.AsReadOnly(_filters.Values.ToArray()), Array.AsReadOnly(GroupProperties()))
        {
            GroupLevels = Array.AsReadOnly(QueryGroups()),
            AdvancedFilter = _lastAdvanced,
            ExpandedGroupPaths = paths
        };
    }
}
