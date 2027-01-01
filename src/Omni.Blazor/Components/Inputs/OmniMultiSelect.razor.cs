using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
using Omni.Blazor.Models;
using Omni.Blazor.Services;
using Omni.Blazor.Utilities;

namespace Omni.Blazor.Components;

/// <summary>Multiple selection with chips and bounded local or cancellable server-side options.</summary>
public partial class OmniMultiSelect<TValue> : IAsyncDisposable
{
    /// <summary>Content shown while the first page is loading.</summary>
    [Parameter] public RenderFragment? LoadingTemplate { get; set; }

    /// <summary>Content shown when no matching option or creation action is available.</summary>
    [Parameter] public RenderFragment? EmptyTemplate { get; set; }

    /// <summary>Content for a failed query. RetryAsync is scoped to this failure and the open panel.</summary>
    [Parameter] public RenderFragment<OmniItemsProviderErrorContext>? ErrorTemplate { get; set; }

    private readonly SelectedItemsResolver<TValue> _resolver = new();

    /// <summary>Resolves missing bound values to full options in one cancellable batch without opening the menu.</summary>
    [Parameter] public Func<IReadOnlyList<TValue>, CancellationToken, ValueTask<IReadOnlyList<TValue>>>? ResolveItems { get; set; }

    /// <summary>Receives failures from the active resolution. Unresolved values retain their fallback text.</summary>
    [Parameter] public EventCallback<Exception> ResolveFailed { get; set; }

    /// <summary>Maximum distinct values a user may select. Null means unlimited. Existing values are never truncated.</summary>
    [Parameter] public int? MaxSelectedItems { get; set; }

    /// <summary>Names consecutive option groups in source order. Group headers are not selectable.</summary>
    [Parameter] public Func<TValue, string?>? GroupSelector { get; set; }

    /// <summary>Custom visual group heading. The selector still supplies the accessible name.</summary>
    [Parameter] public RenderFragment<string>? GroupHeaderTemplate { get; set; }

    /// <summary>Non-interactive option content. Custom rows use sequential rendering.</summary>
    [Parameter] public RenderFragment<TValue>? ItemTemplate { get; set; }

    /// <summary>Non-interactive content for the selected key. The text selector still provides its accessible label.</summary>
    [Parameter] public RenderFragment<TValue>? ChipTemplate { get; set; }

    /// <summary>Optional local search fields, operator, accent and case sensitivity. Remote filtering belongs to the provider.</summary>
    [Parameter] public OptionSearch<TValue>? SearchOptions { get; set; }

    /// <summary>Compares bound values for selection. Defaults to the type's equality comparer.</summary>
    [Parameter] public IEqualityComparer<TValue>? ValueComparer { get; set; }

    private IEqualityComparer<TValue> Comparer => ValueComparer ?? EqualityComparer<TValue>.Default;

    [Inject] private IOmniInputsJsModule Inputs { get; set; } = default!;
    private readonly ElementRegistration _keys = new();
    private ElementReference _choiceRoot;
    private ElementReference _choiceTrigger;

    private async Task CloseSheetAsync()
    {
        if (!_open || _popover is null) return;
        await _popover.OnEscAsync();
        // Touch on WebKit does not necessarily focus the close button.
        if (!_open && !IsDisposed && !Disabled)
        {
            try { await _choiceTrigger.FocusAsync(preventScroll: true); }
            catch (Microsoft.JSInterop.JSDisconnectedException) { }
        }
    }


    protected override async Task OnAfterRenderAsync(bool firstRender)
    {
        await base.OnAfterRenderAsync(firstRender);
        if (firstRender) await _keys.AttachAsync(Inputs, "mountChoiceKeys", _choiceRoot);
    }

    async ValueTask IAsyncDisposable.DisposeAsync()
    {
        Dispose();
        await _keys.DisposeAsync();
    }

    private readonly ItemsProviderCoordinator<TValue> _providerCoordinator = new();
    private readonly List<TValue> _availableItems = [];
    private OmniPopover? _popover;
    private string ChoiceLabel => Attributes?.GetValueOrDefault("aria-label")?.ToString()
        ?? Placeholder ?? Texts.SelectOption;
    private IReadOnlyDictionary<string, object> SearchAttributes => new Dictionary<string, object>
    {
        ["aria-label"] = $"{SearchPlaceholder ?? Texts.SearchPlaceholder} {ChoiceLabel}"
    };

    private bool _open;
    private bool _loading;
    private string? _searchText;
    private int _providerTotalCount;
    private long _providerVersion;
    private int _disposeState;
    private Exception? _providerError;

    /// <summary>Tracks remote source changes independently of the selected values.</summary>
    public OmniMultiSelect()
    {
        RegisterParameter<object>("ResultScope")
            .WithParameter(() => (ItemsProvider, ProviderVersion, CanSelectResults, ValueSelector, ValueComparer, _excluded is not null && Value?.Any() == true))
            .WithChangeHandler(_ => ResetResultsAsync())
            .Attach();
        RegisterParameter<object>("ChoiceActions")
            .WithParameter(() => (ItemsProvider, ProviderVersion, ResolvePastedItems, AllowPaste, PasteKey,
                ValueSelector, ValueComparer, CreateItem, ItemsProvider is null ? Items : null, Searchable))
            .WithChangeHandler(_ => CancelAction())
            .Attach();
        RegisterParameter<bool>("InteractionBlocked")
            .WithParameter(() => Disabled || ReadOnly)
            .WithChangeHandler(_ =>
            {
                if (_open && (Disabled || ReadOnly))
                {
                    _open = false;
                    CancelAction();
                    CancelProviderRequest();
                    StateHasChanged();
                }
            })
            .Attach();
        RegisterParameter<(OmniItemsProvider<TValue>?, int, int, long, bool)>("SearchSource")
            .WithParameter(() => (ItemsProvider, ProviderPageSize, MaxProviderItems, ProviderVersion, RangeMode))
            .WithChangeHandler(_ => RefreshSourceAsync())
            .Attach();
    }

    private OmniItemsProvider<TValue>? _labelSource;
    private long _labelVersion;

    /// <summary>Changing this version invalidates provider pages and resolved labels.</summary>
    [Parameter] public long ProviderVersion { get; set; }

    protected override void OnParametersSet()
    {
        base.OnParametersSet();
        if (_pendingKeys is not null && !_pendingKeys.SequenceEqual(Value ?? [], Comparer))
            CancelAction();
        ResolveSelection();
    }

    private void ResolveSelection()
    {
        if (ResolveItems is null || Value is null)
        {
            _resolver.Reset();
            return;
        }
        var sameSource = Equals(_labelSource, ItemsProvider) && _labelVersion == ProviderVersion;
        IEnumerable<TValue> loaded = ItemsProvider is null ? Items ?? [] :
            sameSource ? _availableItems.Concat(_selectedOptions) : [];
        ObserveTask(_resolver.RefreshAsync(Value, loaded, BoundValue, Comparer, ResolveItems,
            (ItemsProvider, ProviderVersion, ResolveItems, ValueSelector, Comparer),
            StateHasChanged, ResolveFailed.InvokeAsync), "OmniMultiSelect.Resolve");
    }

    private readonly List<TValue> _selectedOptions = [];

    private async Task RefreshSourceAsync()
    {
        if (!Equals(_labelSource, ItemsProvider) || _labelVersion != ProviderVersion)
        {
            _labelSource = ItemsProvider;
            _labelVersion = ProviderVersion;
            _selectedOptions.Clear();
        }
        CancelProviderRequest();
        _providerError = null;
        _providerTotalCount = 0;
        _availableItems.Clear();
        if (!_open || IsDisposed) return;
        if (ItemsProvider is not null)
            await LoadProviderPageAsync(append: false, applyDebounce: false);
        else
            StateHasChanged();
    }

    /// <summary>Synchronous options. Mutually exclusive with <see cref="ItemsProvider"/>.</summary>
    [Parameter] public IEnumerable<TValue>? Items { get; set; }

    /// <summary>Asynchronous, cancellable and paged option source.</summary>
    [Parameter] public OmniItemsProvider<TValue>? ItemsProvider { get; set; }

    /// <summary>Request the next page at the scroll boundary, also keeping the manual action.</summary>
    [Parameter] public bool LoadMoreOnScroll { get; set; }

    /// <summary>Maximum options requested per provider page.</summary>
    [Parameter] public int ProviderPageSize { get; set; } = 50;

    /// <summary>Hard limit for options retained from one provider search.</summary>
    [Parameter] public int MaxProviderItems { get; set; } = 500;

    /// <summary>Debounce applied to provider-backed searches.</summary>
    [Parameter] public int DebounceMs { get; set; } = 220;

    /// <summary>Raised when an uncancelled provider request fails.</summary>
    [Parameter] public EventCallback<Exception> ItemsProviderFailed { get; set; }

    /// <summary>Optional bounded retries for transient page failures. Disabled by default.</summary>
    [Parameter] public OptionRetryPolicy? RetryPolicy { get; set; }

    // Value / ValueChanged / ValueExpression (the selected values), Name, Disabled,
    // Required, Validation and the EditContext wiring all come from
    // FormComponent<IEnumerable<TValue>> — the shared multi-value contract.

    /// <summary>Extracts the bound value from an option.</summary>
    [Parameter] public Func<TValue?, TValue?>? ValueSelector { get; set; }

    /// <summary>Maps an option to primary text.</summary>
    [Parameter] public Func<TValue?, string>? TextSelector { get; set; }

    /// <summary>Maps an option to secondary text.</summary>
    [Parameter] public Func<TValue?, string?>? DescriptionSelector { get; set; }

    /// <summary>Maps an option to an icon name.</summary>
    [Parameter] public Func<TValue?, string?>? IconSelector { get; set; }

    /// <summary>Determines whether an option is disabled.</summary>
    [Parameter] public Func<TValue?, bool>? DisabledSelector { get; set; }

    /// <summary>Text displayed when nothing is selected.</summary>
    [Parameter] public string? Placeholder { get; set; }

    /// <summary>Whether to display a search input.</summary>
    [Parameter] public bool Searchable { get; set; }

    /// <summary>Search input placeholder.</summary>
    [Parameter] public string? SearchPlaceholder { get; set; }

    /// <summary>Whether to display the clear-all action.</summary>
    [Parameter] public bool ShowClearAll { get; set; } = true;

    /// <summary>Popover width.</summary>
    [Parameter] public string? PopoverWidth { get; set; }

    /// <summary>Maximum list height.</summary>
    [Parameter] public string PopoverMaxHeight { get; set; } = "280px";

    /// <summary>Text shown while options are loading.</summary>
    [Parameter] public string? LoadingText { get; set; }

    /// <summary>Text shown when the provider fails.</summary>
    [Parameter] public string? LoadErrorText { get; set; }

    /// <summary>Provider retry action text.</summary>
    [Parameter] public string? RetryText { get; set; }

    /// <summary>Action text for requesting another provider page.</summary>
    [Parameter] public string? LoadMoreText { get; set; }

    private bool IsDisposed => Volatile.Read(ref _disposeState) != 0;
    private bool HasFixedPages => LoadMoreOnScroll && ItemsProvider is not null
        && GroupSelector is null && DescriptionSelector is null && ItemTemplate is null
        && _providerTotalCount > OptionWindow.Threshold;

    /// <summary>Load fixed-height remote rows by absolute offset. Requires an accurate total and room for at least 38 items.</summary>
    [Parameter] public bool VirtualizeProvider { get; set; }

    private RemoteOptionWindow<TValue>? _window;
    private bool RangeMode => VirtualizeProvider && ItemsProvider is not null
        && GroupSelector is null && ItemTemplate is null && DescriptionSelector is null
        && MaxProviderItems >= OptionWindow.MaxRows;

    private bool CanLoadMore => !RangeMode && ItemsProvider is not null
        && _availableItems.Count < Math.Min(_providerTotalCount, Math.Max(1, MaxProviderItems));
    private string EffectiveLoadingText => LoadingText ?? Texts.Loading;
    private string EffectiveLoadErrorText => LoadErrorText ?? Texts.LoadOptionsError;
    private string EffectiveRetryText => RetryText ?? Texts.Retry;
    private string EffectiveLoadMoreText => LoadMoreText ?? Texts.LoadMore;

    /// <summary>Maximum chips displayed before the overflow counter. Null shows all chips.</summary>
    [Parameter] public int? MaxVisibleChips { get; set; }

    /// <summary>Use compact chip styling without shrinking the remove action.</summary>
    [Parameter] public bool CompactChips { get; set; }

    /// <summary>Use a bottom panel on narrow screens with a visible close action and safe-area padding.</summary>
    [Parameter] public bool AdaptivePanel { get; set; }

    private string RootCss => CssBuilder.Default("omni-multiselect")
        .AddClass("omni-multiselect-disabled", Disabled)
        .AddClass("omni-multiselect-compact", CompactChips)
        .AddClass(Class)
        .Build();

    private string TriggerCss => CssBuilder.Default("omni-multiselect-trigger")
        .AddClass("omni-multiselect-trigger-open", _open)
        .AddClass("omni-multiselect-trigger-disabled", Disabled)
        .Build();

    private IEnumerable<TValue>? FilteredItems
    {
        get
        {
            if (ItemsProvider is not null) return _window is null ? _availableItems : _window;
            if (Items is null) return null;
            if (string.IsNullOrWhiteSpace(_searchText)) return Items;
            var search = _searchText.Trim();
            var compare = FormattingCulture.CompareInfo;
            var options = SearchOptions ?? OptionSearch<TValue>.Default;
            Func<TValue, string> label = ItemText;
            return options.Filter(Items, search, compare, label);
        }
    }

    private string ItemText(TValue? value) =>
        (TextSelector is not null ? TextSelector(value) : value?.ToString()) ?? string.Empty;

    private TValue? BoundValue(TValue item) => ValueSelector is null ? item : ValueSelector(item);

    private string[] ResolveLabels(TValue[] values)
    {
        if (values.Length == 0)
        {
            _selectedOptions.Clear();
            return [];
        }

        // Nullable component values are valid but null is never a dictionary key.
#pragma warning disable CS8714
        var positions = new Dictionary<TValue, int>(values.Length, Comparer);
#pragma warning restore CS8714
        var labels = new string[values.Length];
        for (var index = 0; index < values.Length; index++)
        {
            if (values[index] is { } key) positions.Add(key, index);
            else labels[index] = ItemText(values[index]);
        }

        // Prefer the newest page. Retain only options that still back a chip.
        var remote = ItemsProvider is not null;
        var matches = remote ? new List<TValue>(values.Length) : null;
        var source = remote ? _availableItems.Concat(_selectedOptions) : Items;

        if (source is not null)
        {
            foreach (var item in source)
            {
                if (BoundValue(item) is not { } key || !positions.Remove(key, out var index)) continue;
                labels[index] = ItemText(item);
                matches?.Add(item);
                if (positions.Count == 0) break;
            }
        }
        foreach (var item in _resolver.Items)
        {
            if (BoundValue(item) is { } key && positions.Remove(key, out var index))
                labels[index] = ItemText(item);
        }
        foreach (var entry in positions) labels[entry.Value] = ItemText(entry.Key);
        _selectedOptions.Clear();
        if (matches is not null) _selectedOptions.AddRange(matches);
        return labels;
    }

    // Before the isolated module is mounted, Blazor can already receive keyboard events.
    private Task HandleTriggerKeyAsync(KeyboardEventArgs args)
    {
        if (_open || Disabled || ReadOnly || IsDisposed || args.Repeat ||
            args.AltKey || args.CtrlKey || args.MetaKey || args.IsComposing)
            return Task.CompletedTask;

        return args.Key is "Enter" or "ArrowDown" or " " ? OnOpenChangedAsync(true) : Task.CompletedTask;
    }

    private async Task OnOpenChangedAsync(bool open)
    {
        _open = open && !Disabled && !ReadOnly && !IsDisposed;
        if (!_open)
        {
            CancelAction();
            _pasteText = null;
            CancelProviderRequest();
            return;
        }

        if (ItemsProvider is not null)
            await LoadProviderPageAsync(append: false, applyDebounce: false);
    }

    private async Task OnSearchChangedAsync(string? search)
    {
        if (_searchText != search) CancelAction();
        _searchText = search;
        if (_excluded is not null && Query != ResultSelection?.Search)
        {
            CancelProviderRequest();
            var version = _providerVersion;
            await ResetResultsAsync();
            // A replacement source may already have loaded and paged the same query.
            if (version != _providerVersion || _searchText != search || IsDisposed) return;
        }
        if (ItemsProvider is not null && _open)
            await LoadProviderPageAsync(append: false, applyDebounce: true);
    }

    private async Task OnListChangedAsync(IEnumerable<TValue>? next)
    {
        if (Disabled || ReadOnly || IsDisposed) return;
        if (_pendingKeys is not null) CancelAction();
        if (_excluded is not null)
        {
            var selected = new HashSet<TValue>(next ?? [], Comparer);
            foreach (var key in LoadedKeys())
            {
                if (selected.Contains(key)) _excluded.Remove(key);
                else _excluded.Add(key);
            }
            await NotifyResultsAsync();
            return;
        }
        await CommitChoicesAsync(next ?? []);
        if (!IsDisposed && ResolveItems is not null) ResolveSelection();
    }

    private Task RemoveAsync(TValue value)
    {
        var next = Value?.Where(item => !Comparer.Equals(item, value)).ToArray()
            ?? [];
        return OnListChangedAsync(next);
    }

    private Task ClearAllAsync() => OnListChangedAsync([]);

    private Task LoadMoreAsync() =>
        !_open || _loading || !CanLoadMore || _providerError is not null || Disabled || ReadOnly
            ? Task.CompletedTask
            : LoadProviderPageAsync(append: true, applyDebounce: false);

    private OmniItemsProviderErrorContext ErrorContext(Exception error)
    {
        var version = _providerVersion;
        return new(error, () => IsDisposed ? Task.CompletedTask : InvokeAsync(() =>
            version == _providerVersion && ReferenceEquals(error, _providerError)
                ? RetryProviderAsync()
                : Task.CompletedTask));
    }

    private Task RetryProviderAsync() =>
        !_open || _loading || _providerError is null || IsDisposed || Disabled || ReadOnly
            ? Task.CompletedTask
            : LoadProviderPageAsync(append: false, applyDebounce: false);

    private async Task LoadProviderPageAsync(bool append, bool applyDebounce)
    {
        var provider = ItemsProvider;
        if (provider is null || IsDisposed) return;
        var maxItems = Math.Clamp(MaxProviderItems, 1, 10_000);
        var skip = append ? _availableItems.Count : 0;
        if (skip >= maxItems) return;
        var take = Math.Min(Math.Clamp(ProviderPageSize, 1, 1000), maxItems - skip);
        if (RangeMode) take = Math.Min(take, OptionWindow.MaxRows);
        var request = new OmniItemsRequest(
            string.IsNullOrWhiteSpace(_searchText) ? null : _searchText.Trim(),
            skip,
            take);
        var version = Interlocked.Increment(ref _providerVersion);
        if (!append)
        {
            _window = null;
            _availableItems.Clear();
            _providerTotalCount = 0;
        }
        _loading = true;
        _providerError = null;
        StateHasChanged();

        try
        {
            var page = await _providerCoordinator.LoadAsync(
                provider,
                request,
                applyDebounce ? TimeSpan.FromMilliseconds(Math.Max(0, DebounceMs)) : TimeSpan.Zero,
                retryPolicy: RetryPolicy);
            if (page is null || version != Volatile.Read(ref _providerVersion) || IsDisposed) return;
            _resultTotal = page.TotalCount;
            _availableItems.AddRange(page.Items);
            _providerTotalCount = RangeMode ? page.TotalCount : Math.Min(maxItems, page.TotalCount);
            if (RangeMode)
            {
                _window = new(_availableItems, page.TotalCount, request.Search, ProviderPageSize,
                    provider, _providerCoordinator, RetryPolicy,
                    () => _open && !IsDisposed && version == _providerVersion,
                    OnWindowLoading, OnWindowFailedAsync);
            }
        }
        catch (Exception exception)
        {
            if (version != Volatile.Read(ref _providerVersion) || IsDisposed) return;
            _providerError = exception;
            if (ItemsProviderFailed.HasDelegate)
                await ItemsProviderFailed.InvokeAsync(exception);
        }
        finally
        {
            if (version == Volatile.Read(ref _providerVersion) && !IsDisposed)
            {
                _loading = false;
                StateHasChanged();
            }
        }
    }

    private void OnWindowLoading(bool loading)
    {
        _loading = loading;
        if (_window is not null) _providerTotalCount = _window.Total;
        StateHasChanged();
    }

    private Task OnWindowFailedAsync(Exception error)
    {
        _providerError = error;
        return ItemsProviderFailed.InvokeAsync(error);
    }

    private void CancelProviderRequest()
    {
        if (!_open)
        {
            _availableItems.Clear();
            _providerTotalCount = 0;
            _providerError = null;
        }
        _window = null;
        Interlocked.Increment(ref _providerVersion);
        _providerCoordinator.CancelCurrent();
        _loading = false;
    }

    /// <inheritdoc />
    public override void Dispose()
    {
        // Guarded so a second Dispose doesn't re-cancel the coordinator; the base
        // handles form-registry removal, EditContext detach and validation cancellation.
        if (Interlocked.Exchange(ref _disposeState, 1) == 0)
        {
            CancelAction();
            _resolver.Dispose();
            _providerCoordinator.Dispose();
            Interlocked.Increment(ref _providerVersion);
        }

        base.Dispose();
    }

    /// <summary>Enable query-wide selection for providers without disabled rows or selection limits. Requires ResultSelectionChanged.</summary>
    [Parameter] public bool AllowSelectAllResults { get; set; }

    /// <summary>Receives query snapshots, or null when cleared. Value contains explicit keys only.</summary>
    [Parameter] public EventCallback<OptionResultSelection<TValue>?> ResultSelectionChanged { get; set; }

    /// <summary>Active query-wide selection, independent of the currently loaded page.</summary>
    public OptionResultSelection<TValue>? ResultSelection { get; private set; }

    private long _resultRevision;
    private int _resultTotal;
    private HashSet<TValue>? _excluded;
    private string? Query => string.IsNullOrWhiteSpace(_searchText) ? null : _searchText.Trim();
    private bool CanSelectResults => AllowSelectAllResults && ItemsProvider is not null
        && ResultSelectionChanged.HasDelegate && MaxSelectedItems is null && DisabledSelector is null;

    private IEnumerable<TValue> LoadedKeys()
    {
        foreach (var item in _availableItems)
            if (BoundValue(item) is { } key) yield return key;
    }

    private IEnumerable<TValue> ListSelection => _excluded is { } excluded
        ? LoadedKeys().Where(key => !excluded.Contains(key)).ToArray()
        : Value ?? [];

    private async Task ToggleResultsAsync()
    {
        if (!CanSelectResults || Disabled || ReadOnly || IsDisposed) return;
        if (_excluded is not null)
        {
            await ResetResultsAsync();
            return;
        }
        if (_loading || _providerError is not null || _resultTotal <= 0) return;
        if (!await PrepareResultSelectionAsync() || Disabled || ReadOnly) return;
        CancelAction();
        _excluded = new(Comparer);
        await NotifyResultsAsync();
    }

    private Task NotifyResultsAsync()
    {
        ResultSelection = new(Query, ProviderVersion, ResultSelection?.TotalCount ?? _resultTotal,
            Array.AsReadOnly(_excluded!.ToArray()));
        var snapshot = ResultSelection;
        return NotifyEditAsync(() => ResultSelectionChanged.InvokeAsync(snapshot));
    }

    private async Task<bool> PrepareResultSelectionAsync()
    {
        // Clearing explicit keys can await both a binding callback and form validation.
        // Never replace a newer edit, a reset or a different query when that work resumes.
        var revision = ++_resultRevision;
        var version = _providerVersion;
        if (Value?.Any() == true) await SetValueAsync([]);
        return !IsDisposed && revision == _resultRevision && version == _providerVersion
            && CanSelectResults && Value?.Any() != true;
    }

    private Task ResetResultsAsync()
    {
        ++_resultRevision;
        if (_excluded is null) return Task.CompletedTask;
        _excluded = null;
        ResultSelection = null;
        StateHasChanged();
        return NotifyEditAsync(() => ResultSelectionChanged.InvokeAsync(null));
    }

    /// <summary>Optional minimum count for explicit and query-wide selections in an EditContext.</summary>
    [Parameter] public int? MinSelectedItems { get; set; }

    /// <summary>Optional maximum count for query-wide selections during form validation.</summary>
    [Parameter] public int? MaxSelectedResults { get; set; }

    private protected override bool HasFieldValue(IEnumerable<TValue>? value) =>
        ResultSelection is { } scope ? scope.SelectedCount > 0 : base.HasFieldValue(value);

    private protected override string? SelectionError(IEnumerable<TValue>? value)
    {
        if (MinSelectedItems is int min && (ResultSelection?.SelectedCount ?? value?.Distinct(Comparer).Count() ?? 0) < min)
            return string.Format(FormattingCulture, Texts.DataFormMinimumItems, min);
        if (MaxSelectedResults is int max && ResultSelection?.SelectedCount > max)
            return string.Format(FormattingCulture, Texts.DataFormMaximumItems, max);
        return null;
    }

    /// <summary>Restore a snapshot for the current provider version, or clear it with null.</summary>
    public async Task RestoreResultsAsync(OptionResultSelection<TValue>? snapshot)
    {
        if (IsDisposed) return;
        if (snapshot is null)
        {
            await ResetResultsAsync();
            return;
        }
        if (!CanSelectResults || snapshot.ProviderVersion != ProviderVersion || snapshot.TotalCount < 0)
            throw new ArgumentException(nameof(snapshot));

        var keys = new HashSet<TValue>(snapshot.ExcludedKeys, Comparer);
        if (keys.Count > snapshot.TotalCount) throw new ArgumentException(nameof(snapshot));
        if (!await PrepareResultSelectionAsync() || snapshot.ProviderVersion != ProviderVersion) return;
        CancelProviderRequest();
        _availableItems.Clear();
        CancelAction();
        _searchText = snapshot.Search;
        _resultTotal = snapshot.TotalCount;
        ResultSelection = null;
        _excluded = keys;
        var revision = _resultRevision;
        await NotifyResultsAsync();
        if (IsDisposed || revision != _resultRevision) return;
        if (_open) await LoadProviderPageAsync(append: false, applyDebounce: false);
        StateHasChanged();
    }

    private RenderFragment<string>? HighlightedLabel =>
        SearchOptions is { HighlightMatches: true } options && Query is { } term
            ? label => OptionHighlight.Render(label, term, FormattingCulture.CompareInfo, options)
            : null;

    private bool HasValidationTemplate =>
        LoadingTemplate is not null ||
        EmptyTemplate is not null ||
        ErrorTemplate is not null ||
        GroupHeaderTemplate is not null ||
        ItemTemplate is not null ||
        ChipTemplate is not null;
}
