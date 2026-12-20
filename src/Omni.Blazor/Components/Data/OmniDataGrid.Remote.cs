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
        if (_windowQuery is not { } old || !Equals(_windowSource, DataProvider) || !Equals(_windowKey, KeySelector)
            || old.Search != query.Search || !old.Sort.SequenceEqual(query.Sort) || !old.Filters.SequenceEqual(query.Filters))
        {
            ResetRemoteWindow();
        }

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
            _windowOffset = offset;
            _firstVisible = Math.Clamp(_firstVisible, 0, Math.Max(0, total - _visibleCount));
            _view = rows;
            _totalCount = total;
            _serverAggregates = page.Aggregates;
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

    private bool SameIdentity(TItem left, TItem right) => RemoteVirtualize && KeySelector is { } key
        ? Equals(key(left), key(right))
        : EqualityComparer<TItem>.Default.Equals(left, right);

    private bool IsSelectedRow(TItem item) => RemoteVirtualize
        ? Selection.Any(selected => SameIdentity(selected, item))
        : Selection.Contains(item);

    private void SetRowSelected(TItem item, bool selected)
    {
        if (RemoteVirtualize)
            Selection.RemoveWhere(current => SameIdentity(current, item));
        if (selected) Selection.Add(item);
        else if (!RemoteVirtualize) Selection.Remove(item);
    }
}
