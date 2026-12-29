using System.Runtime.ExceptionServices;
using Microsoft.AspNetCore.Components;
using Omni.Blazor.Models;

namespace Omni.Blazor.Components;

/// <summary>
/// Rich data grid with sorting, filtering, grouping, editing, virtualization
/// and optional hierarchical rows.
/// </summary>
public partial class OmniDataGrid<TItem>
{
    // Invalidate before cancellation. A provider may synchronously request another
    // refresh from its cancellation callback, in which case that refresh wins.
    private int InvalidateRemoteLoad()
    {
        var sequence = Interlocked.Increment(ref _loadSeq);
        _loading = false;
        _loadError = null;
        DataLimitReached = false;
        CancelSafely(Interlocked.Exchange(ref _loadCts, null));
        return sequence;
    }

    private bool IsCurrentLoad(int sequence)
        => Volatile.Read(ref _disposeState) == 0 && sequence == Volatile.Read(ref _loadSeq);

    private void ScheduleDebouncedApply()
    {
        if (Volatile.Read(ref _disposeState) != 0) return;
        var next = new CancellationTokenSource();
        CancelSafely(Interlocked.Exchange(ref _searchDebounceCts, next));
        var sequence = InvalidateRemoteLoad();
        if (IsCurrentLoad(sequence)) _loading = true;
        ObserveTask(ApplyAfterDebounceAsync(next), "OmniDataGrid.SearchDebounce");
    }

    private async Task ApplyAfterDebounceAsync(CancellationTokenSource debounceCts)
    {
        var token = debounceCts.Token;
        try
        {
            await Task.Delay(DebounceMs, token);
            token.ThrowIfCancellationRequested();
            await InvokeAsync(() =>
            {
                // An explicit refresh or a source change can consume the pending filter.
                if (Interlocked.CompareExchange(ref _searchDebounceCts, null, debounceCts) != debounceCts)
                    return Task.CompletedTask;

                return ApplyAndRenderAsync();
            });
        }
        catch (OperationCanceledException) when (token.IsCancellationRequested)
        {
            // Superseded search or component disposal.
        }
        catch (ObjectDisposedException) when (Volatile.Read(ref _disposeState) != 0)
        {
            // Renderer and component lifetime ended while the debounce resumed.
        }
        catch (InvalidOperationException) when (Volatile.Read(ref _disposeState) != 0)
        {
            // Renderer and component lifetime ended while the debounce resumed.
        }
        catch (Exception exception)
        {
            try
            {
                await DispatchExceptionAsync(exception);
            }
            catch when (Volatile.Read(ref _disposeState) != 0)
            {
                // The renderer was released while reporting the original failure.
            }
        }
        finally
        {
            Interlocked.CompareExchange(ref _searchDebounceCts, null, debounceCts);
            debounceCts.Dispose();
        }
    }

    private IEnumerable<TItem> FilterLocalRows(IEnumerable<TItem> rows, OmniDataGridColumn<TItem>? except = null)
    {
        if (!string.IsNullOrWhiteSpace(_search))
        {
            var query = _search.Trim();
            rows = rows.Where(row => MatchesSearch(row, query));
        }
        return ApplyColumnFilters(rows, except);
    }

    /// <summary>Local search fields and culture-aware operators. Provider queries retain their original search term.</summary>
    [Parameter] public OptionSearch<TItem>? SearchOptions { get; set; }

    private bool MatchesSearch(TItem row, string query)
    {
        if (SearchOptions is { Fields: not null } options)
            return options.Matches(row, query, FormattingCulture.CompareInfo, static _ => string.Empty);

        // Avoid allocating a predicate that captures the current row on every iteration.
        foreach (var column in _columns)
        {
            var text = column.GetCellText(row);
            if (text is null) continue;
            if (SearchOptions is null
                ? text.Contains(query, StringComparison.OrdinalIgnoreCase)
                : SearchOptions.MatchesText(text, query, FormattingCulture.CompareInfo))
                return true;
        }
        return false;
    }

    private void ApplyInMemory()
    {
        var rows = FilterLocalRows(Data ?? Enumerable.Empty<TItem>());
        if (IsGroupMode)
        {
            // Groups must be built over the complete result, before paging.
            ApplyInMemoryGrouped(ApplyMultiSort(rows).ToList());
            return;
        }

        _allGroups = null;
        if (!EffectivePaging)
        {
            _view = ApplyMultiSort(rows).ToList();
            _totalCount = _view.Count;
            _pageStart = _totalCount == 0 ? 0 : 1;
            _pageEnd = _totalCount;
            return;
        }

        // Keep OrderBy deferred until after Skip/Take. LINQ can then order just
        // the requested window. Never enumerate a lazy filter twice for Count.
        if (!rows.TryGetNonEnumeratedCount(out _totalCount))
        {
            var snapshot = rows.ToList();
            _totalCount = snapshot.Count;
            rows = snapshot;
        }

        _page = Math.Min(_page, Math.Max(0, TotalPages - 1));
        var offset = _page * ActivePageSize;
        var sorted = ApplyMultiSort(rows);
        _view = sorted is List<TItem> list
            ? list.GetRange(offset, Math.Min(ActivePageSize, list.Count - offset))
            : sorted.Skip(offset).Take(ActivePageSize).ToList();
        _pageStart = _totalCount == 0 ? 0 : offset + 1;
        _pageEnd = offset + _view.Count;
    }

    private object? GetAggregateForColumn(
        OmniDataGridColumn<TItem> column,
        ref IReadOnlyList<TItem>? aggregateRows)
    {
        if (DataProvider is not null)
        {
            return _serverAggregates is not null &&
                _serverAggregates.TryGetValue(column.ResolvedPropertyName, out var value)
                ? value : null;
        }

        // The footer owns this snapshot for a single render. Never retain it
        // between renders or compute totals from the current page alone.
        if (aggregateRows is null)
        {
            // Footer aggregates depend on the filtered set, independent of display order.
            var rows = FilterLocalRows(Data ?? Enumerable.Empty<TItem>());
            aggregateRows = rows is TItem[] or List<TItem> ? (IReadOnlyList<TItem>)rows : rows.ToList();
        }
        return ComputeAggregate(column, aggregateRows);
    }

    private static object? ComputeAggregate(OmniDataGridColumn<TItem> column, IReadOnlyList<TItem> items)
    {
        if (column.Aggregate is not { } function) return null;
        if (function == AggregateFunction.Count) return items.Count;
        if (function is not (AggregateFunction.Sum or AggregateFunction.Average or AggregateFunction.Min or AggregateFunction.Max))
            return null;

        decimal result = 0m;
        int count = 0;
        for (int i = 0; i < items.Count; i++)
        {
            if (column.GetAggregateValue(items[i]) is not { } value) continue;
            result = function switch
            {
                AggregateFunction.Min => count == 0 ? value : Math.Min(result, value),
                AggregateFunction.Max => count == 0 ? value : Math.Max(result, value),
                _ => result + value
            };
            count++;
        }

        if (count == 0) return null;
        return function == AggregateFunction.Average ? result / count : result;
    }

    /// <summary>Change this revision when external query criteria change without replacing DataProvider. RefreshAsync also forces a reload.</summary>
    [Parameter] public long QueryVersion { get; set; }

    private readonly record struct ProviderInputs(GridDataProvider<TItem> Provider, long Version, int? Count,
        bool Paging, int PageSize, int MaxRows, bool Remote, int Overscan, double Height, Func<TItem, object>? Key);

    private ProviderInputs? _providerInputs;

    private bool RequiresProviderLoad()
    {
        if (DataProvider is null || IsHierarchyMode)
        {
            _providerInputs = null;
            return true;
        }

        // Internal query changes (search, sort, filter, page, groups) already call
        // ApplyAndRenderAsync directly. Parent renders must not cancel those requests.
        var inputs = new ProviderInputs(DataProvider, QueryVersion, Count, EffectivePaging, PageSize,
            MaxUnpagedItems, RemoteVirtualize, OverscanCount, RowHeight, KeySelector);
        if (_providerInputs == inputs) return false;
        _providerInputs = inputs;
        return true;
    }

    private async Task ApplyAndRenderAsync(bool propagateLoadFailure = false)
    {
        if (Volatile.Read(ref _disposeState) != 0) return;
        await CheckResultScopeAsync();
        CheckRemoteMode();
        CancelSafely(Interlocked.Exchange(ref _searchDebounceCts, null));
        var sequence = InvalidateRemoteLoad();
        if (!IsCurrentLoad(sequence)) return;

        // External loading needs only column registration and a cheap render.
        // Do not enumerate/filter/group application data until it is ready.
        if (Loading && DataProvider is null)
        {
            _hasShape = false;
            StateHasChanged();
            return;
        }
        SynchronizeKeyboardRowIndex();
        if (_hasShape && CurrentShapeStamp() is { } atual && atual == _lastShape) return;
        ShapeApplyCount++;
        Exception? loadFailure = null;

        if (DataProvider is not null)
        {
            loadFailure = await ApplyServerSideAsync(sequence);
            if (!IsCurrentLoad(sequence)) return;
        }
        else
        {
            ApplyInMemory();
        }

        if (IsHierarchyMode)
        {
            await PrepareHierarchyAsync();
        }
        else
        {
            await DisableHierarchyAsync();
        }

        if (!IsCurrentLoad(sequence)) return;
        BuildGroups();
        RecomputeFrozenStyles();
        SynchronizeKeyboardRowIndex();
        StateHasChanged();

        // RefreshAsync reports the original error only after rendering the retry action.
        if (propagateLoadFailure && loadFailure is not null)
            ExceptionDispatchInfo.Throw(loadFailure);

        // Carimba DEPOIS do pipeline completo: se algo lançar no meio, o carimbo velho
        // não fica fingindo que o estado atual foi aplicado.
        var aplicado = CurrentShapeStamp();
        _hasShape = aplicado is not null;
        if (aplicado is { } carimbo) _lastShape = carimbo;
    }

    private async Task<Exception?> ApplyServerSideAsync(int sequence)
    {
        if (EffectivePaging) ArgumentOutOfRangeException.ThrowIfNegativeOrZero(ActivePageSize);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(MaxUnpagedItems);
        var skip = EffectivePaging ? _page * ActivePageSize : 0;
        var top = EffectivePaging ? ActivePageSize : MaxUnpagedItems;
        var state = CreateQuery(skip, top, ExpansionRequest(skip));

        if (RemoteVirtualize) return await ApplyRemoteQueryAsync(state, sequence);

        var currentCts = new CancellationTokenSource();
        _loadCts = currentCts;
        var token = currentCts.Token;
        _loading = true;
        GridLoadResult<TItem>? result = null;
        try
        {
            var pending = LoadWindowAsync(DataProvider!, state, EffectivePaging, token);
            if (!pending.IsCompleted && IsCurrentLoad(sequence)) StateHasChanged();
            var window = await pending;
            if (token.IsCancellationRequested || !IsCurrentLoad(sequence)) return null;
            result = window.Page;
            _serverGroups = IsGroupMode && result?.Groups is { } groups ? ReadServerGroups(groups, top) : null;
            if (EffectivePaging) _page = window.Offset / top;
        }
        catch (OperationCanceledException) when (token.IsCancellationRequested) { return null; }
        catch (Exception exception)
        {
            if (token.IsCancellationRequested || !IsCurrentLoad(sequence)) return null;
            _loadError = Texts.SearchFailed;
            _serverGroups = null;
            _serverAggregates = null;
            _allGroups = null;
            _view = new();
            _totalCount = 0;
            await DataLoadFailed.InvokeAsync(exception);
            return exception;
        }
        finally
        {
            if (IsCurrentLoad(sequence)) _loading = false;
            Interlocked.CompareExchange(ref _loadCts, null, currentCts);
            currentCts.Dispose();
        }

        // Server-side: só existe a janela devolvida pelo provider, então não há árvore
        // completa para paginar — o agrupamento vale para a página, e quem quiser grupos
        // fechados devolve GridLoadResult.Groups já calculados no servidor.
        _allGroups = null;

        if (result is null) { _view = new(); _totalCount = 0; _serverAggregates = null; return null; }
        _view = result.Items.Take(top).ToList();
        DataLimitReached = !EffectivePaging && result.TotalCount > MaxUnpagedItems;
        _totalCount = Count ?? result.TotalCount;
        _serverAggregates = SnapshotAggregates(result.Aggregates);
        if (EffectivePaging)
        {
            // Don't reset _page here — server controls pagination.
            _page = Math.Min(_page, Math.Max(0, TotalPages - 1));
            _pageStart = _totalCount == 0 ? 0 : _page * ActivePageSize + 1;
            _pageEnd = Math.Min(_totalCount, _page * ActivePageSize + _view.Count);
        }
        else
        {
            _pageStart = _view.Count == 0 ? 0 : 1;
            _pageEnd = _view.Count;
        }

        return null;
    }

    private async ValueTask<(GridLoadResult<TItem>? Page, int Offset)> LoadWindowAsync(
        GridDataProvider<TItem> provider, GridState<TItem> request, bool paged, CancellationToken token)
    {
        // A delete can remove the current page between requests. Always publish rows and
        // the offset from the same response. A second shrink falls back to the first page.
        for (var attempt = 0; ; attempt++)
        {
            token.ThrowIfCancellationRequested();
            var page = await provider(request, token);
            token.ThrowIfCancellationRequested();
            if (!paged || request.Skip == 0 || page is null)
                return (page, request.Skip);

            var total = Count ?? page.TotalCount;
            if (total <= 0) return (page, 0);
            if (request.Skip < total) return (page, request.Skip);
            var lastOffset = (total - 1) / request.Top * request.Top;
            request = request with { Skip = attempt == 0 ? lastOffset : 0 };
        }
    }

    /// <summary>
    /// Application-owned loading state, including in-memory Data populated outside
    /// the grid. Combined with provider activity; setting false never hides an
    /// active provider request. Use LoadingSkeleton for placeholders in cells.
    /// While true with Data and no DataProvider, defers shaping the pending data.
    /// </summary>
    [Parameter] public bool Loading { get; set; }

    private bool IsDataLoading => Loading || _loading;

    private bool ReserveSkeletonHeight => LoadingSkeleton && LoadingTemplate is null && !Virtualize;

    private readonly HierarchyState<TItem> _hierarchy;
    private object? _lastHierarchySource;
    private Func<TItem, object>? _lastKeySelector;
    private Func<TItem, IEnumerable<TItem>?>? _lastChildren;
    private Func<TItem, bool>? _lastHasChildren;
    private HierarchyChildrenProvider<TItem>? _lastChildrenProvider;
    private Func<TItem, bool>? _lastInitiallyExpanded;
    private IReadOnlyCollection<object>? _lastExpandedKeys;
    private (int Children, int Nodes, int Items, int Rows, int Depth, int Concurrent) _lastHierarchyLimits;
    private object? _focusedHierarchyKey;
    private bool _hierarchyConfigured;
    private readonly object _exportSync = new();
    private CancellationTokenSource? _exportCts;
    private int _exporting;
    private readonly SemaphoreSlim _viewStatePersistGate = new(1, 1);
    private DataGridViewState? _initialViewState;
    private DataGridViewState? _pendingViewState;
    private DataGridViewState? _lastViewStateParameter;
    private string? _lastPersistKeyParameter;
    private bool _viewStateInitialized;
    private bool _applyingViewState;
    private int _viewStatePersistSequence;

    /// <summary>Initializes the grid and its owned hierarchy state.</summary>
    public OmniDataGrid()
        => _hierarchy = new(
            RefreshHierarchyAsync,
            NotifyHierarchyExpandedAsync,
            NotifyHierarchyLoadFailedAsync,
            DispatchHierarchyAsync);

    /// <summary>
    /// Optional streaming source used only by CSV export. When omitted, the grid
    /// pages through <see cref="DataProvider"/> or exports its in-memory source.
    /// </summary>
    [Parameter] public GridExportProvider<TItem>? ExportProvider { get; set; }

    /// <summary>Hard cap applied to every export, including custom streaming providers.</summary>
    [Parameter] public int MaxExportRows { get; set; } = 10_000;

    /// <summary>SpreadsheetSafe neutralizes formula-like text in CSV. PreserveText exports exact text for trusted machine consumers.</summary>
    [Parameter] public CsvTextPolicy ExportTextPolicy { get; set; } = CsvTextPolicy.SpreadsheetSafe;

    /// <summary>Maximum remote rows when paging is disabled and RemoteVirtualize is false. Default 10,000.</summary>
    [Parameter] public int MaxUnpagedItems { get; set; } = 10_000;

    /// <summary>Diagnostic callback when a remote load fails. The grid displays a localized retry action.</summary>
    [Parameter] public EventCallback<Exception> DataLoadFailed { get; set; }

    /// <summary>True when an unpaged remote result exceeds the configured display limit.</summary>
    public bool DataLimitReached { get; private set; }

    private string? _loadError;

    /// <summary>Page size used while exporting through <see cref="DataProvider"/>.</summary>
    [Parameter] public int ExportBatchSize { get; set; } = 500;

    /// <summary>Raised when an export reaches <see cref="MaxExportRows"/>.</summary>
    [Parameter] public EventCallback<int> ExportTruncated { get; set; }

    /// <summary>Raised when an uncancelled export fails.</summary>
    [Parameter] public EventCallback<Exception> ExportFailed { get; set; }

    /// <summary>Whether a CSV export is currently being produced.</summary>
    public bool IsExporting => Volatile.Read(ref _exporting) != 0;

    /// <summary>Whether the most recently completed export reached the configured row cap.</summary>
    public bool LastExportWasTruncated { get; private set; }

    /// <summary>Stable unique key selector used by hierarchy expansion, cache and loading state.</summary>
    [Parameter] public Func<TItem, object>? KeySelector { get; set; }

    /// <summary>Synchronous child selector that enables hierarchy mode for in-memory trees.</summary>
    [Parameter] public Func<TItem, IEnumerable<TItem>?>? Children { get; set; }

    /// <summary>Predicate indicating whether a hierarchy item can be expanded.</summary>
    [Parameter] public Func<TItem, bool>? HasChildren { get; set; }

    /// <summary>Asynchronous, cancellable child source that enables lazy hierarchy mode.</summary>
    [Parameter] public HierarchyChildrenProvider<TItem>? ChildrenProvider { get; set; }

    /// <summary>Externally controlled expanded key set. Replace the collection when updating it.</summary>
    [Parameter] public IReadOnlyCollection<object>? ExpandedKeys { get; set; }

    /// <summary>Raised with an immutable snapshot after hierarchy expansion changes.</summary>
    [Parameter] public EventCallback<IReadOnlyCollection<object>?> ExpandedKeysChanged { get; set; }

    /// <summary>Optional predicate applied once when the hierarchy source changes.</summary>
    [Parameter] public Func<TItem, bool>? InitiallyExpanded { get; set; }

    /// <summary>Pixels of indentation per hierarchy level.</summary>
    [Parameter] public int IndentSize { get; set; } = 20;

    /// <summary>Maximum children retained from one lazy-load response.</summary>
    [Parameter] public int MaxChildrenPerNode { get; set; } = 1000;

    /// <summary>Maximum lazy-loaded parent nodes retained in the LRU cache.</summary>
    [Parameter] public int MaxCachedNodes { get; set; } = 500;

    /// <summary>Maximum total lazy-loaded child items retained in the LRU cache.</summary>
    [Parameter] public int MaxCachedItems { get; set; } = 10_000;

    /// <summary>Maximum hierarchy rows flattened before rendering or virtualization.</summary>
    [Parameter] public int MaxVisibleRows { get; set; } = 5000;

    /// <summary>Maximum hierarchy depth traversed, protecting against cycles and pathological input.</summary>
    [Parameter] public int MaxDepth { get; set; } = 64;

    /// <summary>Maximum number of lazy child requests executed concurrently.</summary>
    [Parameter] public int MaxConcurrentLoads { get; set; } = 4;

    /// <summary>Accessible label used when the table is rendered as a tree grid.</summary>
    [Parameter] public string? HierarchyAriaLabel { get; set; }

    /// <summary>Accessible label for expanding a hierarchy row.</summary>
    [Parameter] public string? ExpandText { get; set; }

    /// <summary>Accessible label for collapsing a hierarchy row.</summary>
    [Parameter] public string? CollapseText { get; set; }

    /// <summary>Message displayed when lazy child loading fails.</summary>
    [Parameter] public string? HierarchyLoadErrorText { get; set; }

    /// <summary>Label for retrying a failed lazy hierarchy load.</summary>
    [Parameter] public string? HierarchyRetryText { get; set; }

    /// <summary>Message displayed when the configured hierarchy row limit is reached.</summary>
    [Parameter] public string? HierarchyLimitReachedText { get; set; }

    private string EffectiveHierarchyAriaLabel => HierarchyAriaLabel ?? Texts.HierarchicalTable;
    private string EffectiveExpandText => ExpandText ?? Texts.Expand;
    private string EffectiveCollapseText => CollapseText ?? Texts.Collapse;
    private string EffectiveHierarchyLoadErrorText => HierarchyLoadErrorText ?? Texts.HierarchyLoadError;
    private string EffectiveHierarchyRetryText => HierarchyRetryText ?? Texts.Retry;
    private string EffectiveGroupPanelText => GroupPanelText ?? Texts.GroupPanel;

    /// <summary>Raised when an uncancelled lazy hierarchy load fails.</summary>
    [Parameter] public EventCallback<Exception> HierarchyLoadFailed { get; set; }

    /// <summary>Number of currently flattened hierarchy rows.</summary>
    public int VisibleHierarchyRowCount => _hierarchy.Rows.Count;

    /// <summary>Whether at least one lazy hierarchy request is active.</summary>
    public bool IsHierarchyLoading => _hierarchy.IsLoading;

    private IReadOnlyList<HierarchyRow<TItem>> HierarchyRows => _hierarchy.Rows;
    private ICollection<HierarchyRow<TItem>> HierarchyRowsCollection => _hierarchy.RowsCollection;
    private bool IsHierarchyMode => Children is not null || ChildrenProvider is not null;
    private bool HierarchyLimitReached => _hierarchy.LimitReached;
    private object? HierarchySourceIdentity => DataProvider is null ? Data : DataProvider;

    private OmniDataGridColumn<TItem>? HierarchyAnchorColumn =>
        IsHierarchyMode
            ? VisibleColumns.FirstOrDefault(column => column.IsHierarchyAnchor)
                ?? VisibleColumns.FirstOrDefault()
            : null;

    /// <summary>Expands one hierarchy item and awaits lazy loading when necessary.</summary>
    public Task ExpandAsync(TItem item, CancellationToken cancellationToken = default)
        => _hierarchy.ExpandAsync(item, cancellationToken);

    /// <summary>Collapses one hierarchy item and cancels requests in its visible subtree.</summary>
    public Task CollapseAsync(TItem item) => CollapseHierarchyItemAsync(item);

    /// <summary>Toggles one hierarchy item's expanded state.</summary>
    public Task ToggleAsync(TItem item, CancellationToken cancellationToken = default)
        => ToggleHierarchyItemAsync(item, cancellationToken);

    /// <summary>Expands all reachable hierarchy nodes within the configured safety limits.</summary>
    public Task ExpandAllAsync(CancellationToken cancellationToken = default)
        => _hierarchy.ExpandAllAsync(cancellationToken);

    /// <summary>Collapses every expanded hierarchy node and cancels pending requests.</summary>
    public Task CollapseAllAsync() => _hierarchy.CollapseAllAsync();

    /// <summary>Clears lazy hierarchy caches while preserving expansion state.</summary>
    public Task ReloadHierarchyAsync() => _hierarchy.ReloadAsync();

    /// <summary>Evicts and reloads one expanded hierarchy item's lazy children.</summary>
    public Task ReloadHierarchyAsync(TItem item, CancellationToken cancellationToken = default)
        => _hierarchy.ReloadAsync(item, cancellationToken);

    protected override async Task OnAfterRenderAsync(bool firstRender)
    {
        if (firstRender && AutoFocusSearch && AllowSearch) await FocusSearchAsync();

        if (ChildrenProvider is not null && Volatile.Read(ref _disposeState) == 0)
            ObserveHierarchyTask(_hierarchy.LoadPendingExpandedAsync());
        await InitializeOrApplyViewStateAsync();
        await ConfigureViewportAsync();
        if (Volatile.Read(ref _disposeState) != 0) return;

        if (_issueFocus.HasValue) await RevealIssueAsync();
        var keyboardEnabled = FlatKeyboardNavigationEnabled;
        if (keyboardEnabled != _keyboardInteropEnabled)
        {
            await GridInterop.ConfigureKeyboardNavigationAsync(Id, keyboardEnabled);
            _keyboardInteropEnabled = keyboardEnabled;
        }

        if (keyboardEnabled && _pendingKeyboardFocusIndex is { } rowIndex)
        {
            _pendingKeyboardFocusIndex = null;
            await GridInterop.FocusRowAsync(Id, rowIndex);
        }
    }

    private async Task InitializeOrApplyViewStateAsync()
    {
        if (Volatile.Read(ref _disposeState) != 0 || _columns.Count == 0) return;
        if (ViewState is null
            && _pendingViewState is null
            && string.IsNullOrWhiteSpace(PersistKey)
            && !ViewStateChanged.HasDelegate)
            return;
        _initialViewState ??= CaptureViewState();

        if (_pendingViewState is { } controlled)
        {
            _pendingViewState = null;
            _viewStateInitialized = true;
            await ApplyViewStateCoreAsync(controlled);
            return;
        }
        if (_viewStateInitialized) return;
        _viewStateInitialized = true;
        if (ViewState is not null || string.IsNullOrWhiteSpace(PersistKey)) return;

        string persistKey = PersistKey;
        DataGridViewState? persisted = await StateStorage.LoadAsync(persistKey);
        if (persisted is not null
            && Volatile.Read(ref _disposeState) == 0
            && ViewState is null
            && _pendingViewState is null
            && string.Equals(persistKey, PersistKey, StringComparison.Ordinal))
            await ApplyViewStateCoreAsync(persisted);
    }

    /// <summary>Captures normalized column, sort, filter, grouping and search preferences.</summary>
    public DataGridViewState CaptureViewState()
    {
        _ = BuildColumnMap();
        var columnStates = new DataGridColumnViewState[_columns.Count];
        for (int index = 0; index < _columns.Count; index++)
        {
            OmniDataGridColumn<TItem> column = _columns[index];
            columnStates[index] = new DataGridColumnViewState(
                column.ResolvedPropertyName,
                index,
                column.EffectiveWidth,
                column.VisibleInternal,
                column.EffectiveFrozen);
        }

        SortDescriptor[] sorts = [.. _sorts.Select(sort =>
            new SortDescriptor(sort.Col.ResolvedPropertyName, sort.Dir))];
        DataGridFilterViewState[] filters = [.. _filters.Select(filter =>
            new DataGridFilterViewState(
                filter.Key.ResolvedPropertyName,
                filter.Value.Operator,
                Convert.ToString(filter.Value.Value, System.Globalization.CultureInfo.InvariantCulture),
                Convert.ToString(filter.Value.SecondValue, System.Globalization.CultureInfo.InvariantCulture))
            {
                Values = filter.Value.Values?.Select(PersistKeyText).ToArray()
            })];
        DataGridGroupViewState[] groups = [.. _groupLevels.Select(group =>
            new DataGridGroupViewState(group.Column.ResolvedPropertyName, group.Interval))];
        return new DataGridViewState(columnStates, sorts, filters, groups, _search)
        {
            PageIndex = PersistPaging && EffectivePaging ? _page : null,
            PageSize = PersistPaging && EffectivePaging ? ActivePageSize : null
        };
    }

    /// <summary>Applies a view state and raises <see cref="ViewStateChanged"/>.</summary>
    public async Task ApplyViewStateAsync(DataGridViewState state)
    {
        ArgumentNullException.ThrowIfNull(state);
        _initialViewState ??= CaptureViewState();
        await ApplyViewStateCoreAsync(state);
        await NotifyViewStateChangedAsync();
    }

    /// <summary>Restores the initial declared layout and optionally clears browser persistence.</summary>
    public async Task ResetViewStateAsync(bool clearPersisted = true)
    {
        if (_columns.Count == 0) return;
        _initialViewState ??= CaptureViewState();
        string? key = PersistKey;
        int revision = Interlocked.Increment(ref _viewStatePersistSequence);
        await ApplyViewStateCoreAsync(_initialViewState);
        if (clearPersisted && !string.IsNullOrWhiteSpace(key))
            await PersistViewStateAsync(key, null, revision);
        if (ViewStateChanged.HasDelegate)
            await ViewStateChanged.InvokeAsync(CaptureViewState());
    }

    private async Task ApplyViewStateCoreAsync(DataGridViewState state)
    {
        if (_applyingViewState || Volatile.Read(ref _disposeState) != 0) return;
        if (state.Version != DataGridViewState.CurrentVersion)
            throw new ArgumentOutOfRangeException(
                nameof(state),
                state.Version,
                $"Unsupported DataGrid view-state version. Expected {DataGridViewState.CurrentVersion}.");
        Dictionary<string, OmniDataGridColumn<TItem>> columns = BuildColumnMap();
        var originalOrder = new Dictionary<OmniDataGridColumn<TItem>, int>(_columns.Count);
        for (int index = 0; index < _columns.Count; index++) originalOrder.Add(_columns[index], index);

        var requestedOrder = new Dictionary<OmniDataGridColumn<TItem>, int>();
        var seen = new HashSet<string>(StringComparer.Ordinal);
        foreach (DataGridColumnViewState columnState in state.Columns)
        {
            if (!seen.Add(columnState.Property))
                throw new InvalidOperationException($"DataGrid view state contains duplicate column '{columnState.Property}'.");
            if (!columns.TryGetValue(columnState.Property, out OmniDataGridColumn<TItem>? column)) continue;
            column.SetWidth(ParsePxWidth(columnState.Width) is int pixels &&
                (column.MinResizeWidth != 48 || column.MaxResizeWidth != int.MaxValue)
                ? $"{column.ResizeWidth(pixels)}px" : columnState.Width);
            column.SetFrozen(columnState.Frozen);
            column.VisibleInternal = !column.CanHide || columnState.Visible;
            requestedOrder[column] = columnState.Order;
        }
        _columns.Sort((left, right) =>
        {
            int leftOrder = requestedOrder.TryGetValue(left, out int leftRequested)
                ? leftRequested
                : int.MaxValue;
            int rightOrder = requestedOrder.TryGetValue(right, out int rightRequested)
                ? rightRequested
                : int.MaxValue;
            int comparison = leftOrder.CompareTo(rightOrder);
            return comparison != 0 ? comparison : originalOrder[left].CompareTo(originalOrder[right]);
        });

        _sorts.Clear();
        seen.Clear();
        foreach (SortDescriptor sort in state.Sort)
        {
            if (sort.Direction == SortDirection.None
                || !columns.TryGetValue(sort.Property, out OmniDataGridColumn<TItem>? column)
                || !column.Sortable
                || !seen.Add(sort.Property))
                continue;
            _sorts.Add((column, sort.Direction));
        }

        _draftFilters.Clear();
        _filters.Clear();
        foreach (DataGridFilterViewState filter in state.Filters)
        {
            if (!columns.TryGetValue(filter.Property, out OmniDataGridColumn<TItem>? column)
                || !column.Filterable || !FilterOptions(column).Contains(filter.Operator))
                continue;
            if (filter.Values is { } values)
            {
                if (column.DistinctFilter && filter.Operator == FilterOperator.Equals &&
                    RestoreKeys(column, values) is { Length: > 0 } keys)
                    _filters[column] = new FilterDescriptor(filter.Property, filter.Operator, null) { Values = Array.AsReadOnly(keys) };
                continue;
            }
            var first = Unary(filter.Operator) ? null : ParseBound(column, filter.Value);
            var second = RangeOperator(filter.Operator) ? ParseBound(column, filter.SecondValue) : null;
            if ((!Unary(filter.Operator) && Missing(first)) || (RangeOperator(filter.Operator) && Missing(second)))
                continue;
            _filters[column] = new FilterDescriptor(filter.Property, filter.Operator, first, second);
        }

        _groupLevels.Clear();
        if (!IsHierarchyMode)
        {
            var levels = new HashSet<DataGridGroupViewState>();
            foreach (DataGridGroupViewState group in state.Groups)
            {
                if (columns.TryGetValue(group.Property, out OmniDataGridColumn<TItem>? column)
                    && column.Groupable && levels.Add(group))
                    _groupLevels.Add(new GroupLevelSpec(column, group.Interval));
            }
        }
        _search = state.Search;
        _chosenSize = PersistPaging && state.PageSize is > 0 && PageSizeOptions?.Contains(state.PageSize.Value) == true
            ? state.PageSize : null;
        _page = PersistPaging && EffectivePaging && ActivePageSize > 0
            ? Math.Clamp(state.PageIndex ?? 0, 0, int.MaxValue / ActivePageSize) : 0;
        _shapeMutation++;
        _hasShape = false;
        _collapsedGroups.Clear();
        _autoCollapsePending = true;
        _applyingViewState = true;
        try
        {
            await ApplyAndRenderAsync();
        }
        finally
        {
            _applyingViewState = false;
        }
    }

    private Dictionary<string, OmniDataGridColumn<TItem>> BuildColumnMap()
    {
        var columns = new Dictionary<string, OmniDataGridColumn<TItem>>(_columns.Count, StringComparer.Ordinal);
        foreach (OmniDataGridColumn<TItem> column in _columns)
        {
            string property = column.ResolvedPropertyName;
            if (string.IsNullOrWhiteSpace(property))
                throw new InvalidOperationException(
                    "DataGrid view state requires a stable PropertyName on every column.");
            if (!columns.TryAdd(property, column))
                throw new InvalidOperationException(
                    $"DataGrid view state requires unique PropertyName values; '{property}' is duplicated.");
        }
        return columns;
    }

    private async Task NotifyViewStateChangedAsync()
    {
        if (_applyingViewState || Volatile.Read(ref _disposeState) != 0) return;

        // Capturing requires a stable PropertyName on every column. Only grids that opted
        // into view state should pay that: a template or actions column legitimately has no
        // property, and sorting one used to throw even when nothing consumed the state.
        // This mirrors the guard in InitializeOrApplyViewStateAsync.
        string? persistKey = PersistKey;
        bool notifies = ViewStateChanged.HasDelegate;
        if (!notifies && string.IsNullOrWhiteSpace(persistKey)) return;

        DataGridViewState state = CaptureViewState();
        // A parent callback can reenter the grid and finish a newer update first.
        int sequence = Interlocked.Increment(ref _viewStatePersistSequence);
        if (notifies) await ViewStateChanged.InvokeAsync(state);
        if (string.IsNullOrWhiteSpace(persistKey)) return;

        await PersistViewStateAsync(persistKey, state, sequence);
    }

    private async Task PersistViewStateAsync(string persistKey, DataGridViewState? state, int sequence)
    {
        await _viewStatePersistGate.WaitAsync();
        try
        {
            if (sequence != Volatile.Read(ref _viewStatePersistSequence)
                || Volatile.Read(ref _disposeState) != 0)
                return;

            if (state is null)
                await StateStorage.RemoveAsync(persistKey);
            else
                await StateStorage.SaveAsync(persistKey, state);
        }
        finally
        {
            _viewStatePersistGate.Release();
        }
    }

    private async Task PrepareHierarchyAsync()
    {
        ConfigureHierarchy();

        var sourceChanged = !_hierarchyConfigured
            || !ReferenceEquals(_lastHierarchySource, HierarchySourceIdentity)
            || !Equals(_lastKeySelector, KeySelector)
            || !Equals(_lastChildren, Children)
            || !Equals(_lastHasChildren, HasChildren)
            || !Equals(_lastChildrenProvider, ChildrenProvider)
            || !Equals(_lastInitiallyExpanded, InitiallyExpanded);

        var limits = (
            MaxChildrenPerNode,
            MaxCachedNodes,
            MaxCachedItems,
            MaxVisibleRows,
            MaxDepth,
            MaxConcurrentLoads);
        var limitsChanged = _hierarchyConfigured && limits != _lastHierarchyLimits;
        var expandedChanged = _hierarchyConfigured && !ReferenceEquals(_lastExpandedKeys, ExpandedKeys);

        _lastHierarchySource = HierarchySourceIdentity;
        _lastKeySelector = KeySelector;
        _lastChildren = Children;
        _lastHasChildren = HasChildren;
        _lastChildrenProvider = ChildrenProvider;
        _lastInitiallyExpanded = InitiallyExpanded;
        _lastHierarchyLimits = limits;
        _hierarchyConfigured = true;

        if (sourceChanged)
        {
            _hierarchy.ResetData(_view, ExpandedKeys, InitiallyExpanded);
        }
        else
        {
            if (expandedChanged) _hierarchy.SynchronizeExpandedKeys(ExpandedKeys);
            _hierarchy.UpdateItems(_view);
            if (limitsChanged) await _hierarchy.ApplyLimitsAsync();
        }

        _lastExpandedKeys = ExpandedKeys;
        EnsureHierarchyFocusKey();
    }
}
