using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.JSInterop;
using Omni.Blazor.Models;
using Omni.Blazor.Utilities;

namespace Omni.Blazor.Components;

/// <summary>Single-choice select with bounded local or cancellable server-side options.</summary>
public partial class OmniSelect<TValue>
{
    /// <summary>Optional keyboard search within loaded choices. Defaults to accent-insensitive prefix navigation. Local relevance chooses the active row without reordering options.</summary>
    [Parameter] public OptionSearch<TValue>? SearchOptions { get; set; }

    private readonly SelectedItemsResolver<TValue> _resolver = new();

    /// <summary>Resolves missing bound values to full options in one cancellable batch without opening the menu.</summary>
    [Parameter] public Func<IReadOnlyList<TValue>, CancellationToken, ValueTask<IReadOnlyList<TValue>>>? ResolveItems { get; set; }

    /// <summary>Receives failures from the active resolution. Unresolved values retain their fallback text.</summary>
    [Parameter] public EventCallback<Exception> ResolveFailed { get; set; }

    /// <summary>Names consecutive option groups in source order. Group headers are not selectable.</summary>
    [Parameter] public Func<TValue, string?>? GroupSelector { get; set; }

    /// <summary>Custom visual group heading. The selector still supplies the accessible name.</summary>
    [Parameter] public RenderFragment<string>? GroupHeaderTemplate { get; set; }

    /// <summary>Non-interactive option content. Custom rows use sequential rendering.</summary>
    [Parameter] public RenderFragment<TValue>? ItemTemplate { get; set; }

    /// <summary>Non-interactive content for the selected key. The text selector still provides its accessible label.</summary>
    [Parameter] public RenderFragment<TValue>? ValueTemplate { get; set; }

    /// <summary>Compares bound values for selection. Defaults to the type's equality comparer.</summary>
    [Parameter] public IEqualityComparer<TValue>? ValueComparer { get; set; }

    private IEqualityComparer<TValue> Comparer => ValueComparer ?? EqualityComparer<TValue>.Default;

    protected override bool IsSameValue(TValue? current, TValue? next) => Comparer.Equals(current, next);

    private readonly string _id = $"sel-{Guid.NewGuid():N}";
    private readonly ItemsProviderCoordinator<TValue> _providerCoordinator = new();
    private DotNetObjectReference<OmniSelect<TValue>>? _dotnetReference;
    private IAsyncDisposable? _clickOutsideHandle;
    private List<TValue> _items = [];
    private OmniItemsProvider<TValue>? _lastItemsProvider;
    private long _lastProviderVersion;
    private (int PageSize, int Limit, bool Range) _lastLimits;
    private int _windowStart => _window?.Start ?? 0;
    private RemoteOptionWindow<TValue>? _window;
    private bool RangeMode => VirtualizeProvider && ItemsProvider is not null
        && GroupSelector is null && ItemTemplate is null && MaxProviderItems >= OptionWindow.MaxRows;
    private int OptionCount => RangeMode ? _providerTotalCount : _items.Count;
    private bool _open;
    private bool _loading;
    private bool _suppressNextTriggerClick;
    private readonly ElementRegistration _triggerKeys = new();
    private ElementReference _trigger;
    private int _highlightedIndex;

    private bool HasFixedRows => RangeMode || GroupSelector is null && ItemTemplate is null
        && (ItemsProvider is null
            ? _items.Count > OptionWindow.Threshold
            : LoadMoreOnScroll && Math.Max(_items.Count, _providerTotalCount) > OptionWindow.Threshold);

    private bool IsVirtual => RangeMode || HasFixedRows && _items.Count > OptionWindow.Threshold;

    private string OptionId(int index) => $"{_id}-option-{index}";

    private string? ActiveOptionId => _open && _providerError is null && (uint)_highlightedIndex < (uint)_items.Count
        ? OptionId(_highlightedIndex)
        : null;

    protected override async Task OnAfterRenderAsync(bool firstRender)
    {
        await base.OnAfterRenderAsync(firstRender);
        if (firstRender && !IsDisposed)
            await _triggerKeys.AttachAsync(Overlay, "mountSelectTrigger", _trigger);
    }

    private int _providerTotalCount;
    private string _typeBuffer = string.Empty;
    private DateTimeOffset _lastTypeUtc;
    private Exception? _providerError;
    private long _providerVersion;
    private long _opening;
    private int _disposeState;

    /// <summary>Initializes the JavaScript callback reference.</summary>
    public OmniSelect() => _dotnetReference = DotNetObjectReference.Create(this);

    /// <summary>Text shown when no value is selected.</summary>
    [Parameter] public string? Placeholder { get; set; }

    /// <summary>
    /// Accessible name applied to the combobox trigger. When omitted, the
    /// component falls back to <c>Name</c>, <see cref="Placeholder"/>
    /// or the selected option text, in that order.
    /// </summary>
    [Parameter] public string? AriaLabel { get; set; }

    /// <summary>Synchronous options. Mutually exclusive with <see cref="ItemsProvider"/>.</summary>
    [Parameter] public IEnumerable<TValue>? Items { get; set; }

    /// <summary>Asynchronous, cancellable and paged option source.</summary>
    [Parameter] public OmniItemsProvider<TValue>? ItemsProvider { get; set; }

    /// <summary>
    /// Explicit provider invalidation version. Changing it cancels the current
    /// request and clears retained provider items.
    /// </summary>
    [Parameter] public long ProviderVersion { get; set; }

    /// <summary>Request the next page at the scroll boundary, also keeping the manual action.</summary>
    [Parameter] public bool LoadMoreOnScroll { get; set; }

    /// <summary>Maximum options requested per provider page.</summary>
    [Parameter] public int ProviderPageSize { get; set; } = 50;

    /// <summary>Hard limit for options retained from the provider.</summary>
    [Parameter] public int MaxProviderItems { get; set; } = 500;

    /// <summary>Raised when an uncancelled provider request fails.</summary>
    [Parameter] public EventCallback<Exception> ItemsProviderFailed { get; set; }

    /// <summary>Optional bounded retries for transient page failures. Disabled by default.</summary>
    [Parameter] public OptionRetryPolicy? RetryPolicy { get; set; }

    /// <summary>Extracts the bound value from an option.</summary>
    [Parameter] public Func<TValue?, TValue?>? ValueSelector { get; set; }

    /// <summary>Maps an option to display text.</summary>
    [Parameter] public Func<TValue?, string>? TextSelector { get; set; }

    /// <summary>Visual size of the input.</summary>
    [Parameter] public ComponentSize Size { get; set; } = ComponentSize.Md;

    /// <summary>Whether a selected value can be cleared.</summary>
    [Parameter] public bool Clearable { get; set; }

    /// <summary>Text shown when there are no options.</summary>
    [Parameter] public string? EmptyText { get; set; }

    /// <summary>Text shown while options are loading.</summary>
    [Parameter] public string? LoadingText { get; set; }

    /// <summary>Text shown when the provider fails.</summary>
    [Parameter] public string? LoadErrorText { get; set; }

    /// <summary>Provider retry action text.</summary>
    [Parameter] public string? RetryText { get; set; }

    /// <summary>Action text for requesting another provider page.</summary>
    [Parameter] public string? LoadMoreText { get; set; }

    /// <summary>Custom content shown while the first provider page is loading.</summary>
    [Parameter] public RenderFragment? LoadingTemplate { get; set; }

    /// <summary>Custom content shown when the provider has no options.</summary>
    [Parameter] public RenderFragment? EmptyTemplate { get; set; }

    /// <summary>Custom retry-capable content shown after a provider failure.</summary>
    [Parameter] public RenderFragment<OmniItemsProviderErrorContext>? ErrorTemplate { get; set; }

    private bool IsDisposed => Volatile.Read(ref _disposeState) != 0;
    /// <summary>Request fixed-height options by absolute offset. Requires an accurate total and at least 38 retained items. Groups and custom items use sequential paging.</summary>
    [Parameter] public bool VirtualizeProvider { get; set; }

    private bool CanLoadMore => !RangeMode && ItemsProvider is not null
        && _items.Count < Math.Min(_providerTotalCount, Math.Max(1, MaxProviderItems));
    private string EffectiveEmptyText => EmptyText ?? Texts.NoOptions;
    private string EffectiveLoadingText => LoadingText ?? Texts.Loading;
    private string EffectiveLoadErrorText => LoadErrorText ?? Texts.LoadOptionsError;
    private string EffectiveRetryText => RetryText ?? Texts.Retry;
    private string EffectiveLoadMoreText => LoadMoreText ?? Texts.LoadMore;

    protected override void OnParametersSet()
    {
        base.OnParametersSet();
        if (_open && (Disabled || ReadOnly))
            ObserveTask(CloseAsync(), "OmniSelect.Close");

        if (!Equals(_lastItemsProvider, ItemsProvider)
            || _lastProviderVersion != ProviderVersion
            || (ItemsProvider is not null && _lastLimits != (ProviderPageSize, MaxProviderItems, RangeMode)))
        {
            CancelProviderRequest();
            _items.Clear();
            _providerTotalCount = 0;
            _providerError = null;
            if (!Equals(_lastItemsProvider, ItemsProvider) || _lastProviderVersion != ProviderVersion)
                _remoteSelection = null;
            _lastItemsProvider = ItemsProvider;
            _lastProviderVersion = ProviderVersion;
            _window = null;
            _lastLimits = (ProviderPageSize, MaxProviderItems, RangeMode);
            _highlightedIndex = 0;
            if (_open && ItemsProvider is not null)
                ObserveTask(LoadProviderPageAsync(append: false), "OmniSelect.RefreshSource");
        }

        if (ItemsProvider is not null)
        {
            // A new key selector can remap a saved item while the bound key stays the same.
            if (_remoteSelection is { } saved && !Comparer.Equals(ValueOf(saved.Item), Value))
                _remoteSelection = null;
            ResolveSelection();
            return;
        }

        var hasActive = _open && (uint)_highlightedIndex < (uint)_items.Count;
        var activeValue = hasActive ? ValueOf(_items[_highlightedIndex]) : Value;

        // Refresh even when the parent mutated the same collection. Reuse only
        // an exact-size buffer so a small replacement never retains a large array.
        if (Items is ICollection<TValue> source && source.Count == _items.Capacity)
        {
            _items.Clear();
            _items.AddRange(source);
        }
        else
        {
            _items = Items is null ? [] : [.. Items];
        }

        if (_open) _highlightedIndex = IndexOfValue(activeValue);
        ResolveSelection();
    }

    private void ResolveSelection()
    {
        if (ResolveItems is null || Value is null)
        {
            _resolver.Reset();
            return;
        }
        IEnumerable<TValue> loaded = _items.Count == 0 && _remoteSelection is { } saved
            && Comparer.Equals(saved.Key, Value) ? [saved.Item] : _items;
        ObserveTask(_resolver.RefreshAsync([Value], loaded, ValueOf, Comparer, ResolveItems,
            (ItemsProvider, ProviderVersion, ResolveItems, ValueSelector, Comparer),
            StateHasChanged, ResolveFailed.InvokeAsync), "OmniSelect.Resolve");
    }

    private TValue? ValueOf(TValue item) => ValueSelector is null ? item : ValueSelector(item);

    private int IndexOfValue(TValue? value)
    {
        if (value is null) return 0;
        var index = _items.FindIndex(item => Comparer.Equals(ValueOf(item), value));
        return Math.Max(0, index);
    }

    private string RootCss => CssBuilder.Default("omni-input-group")
        .AddClass("omni-input-group-right")
        .AddClass("omni-select")
        .AddClass("omni-input-sm", Size == ComponentSize.Sm)
        .AddClass("omni-input-lg", Size == ComponentSize.Lg)
        .AddClass("omni-select-open", _open)
        .AddClass("omni-invalid", IsInvalid)
        .AddClass(Class)
        .Build();

    private const string OptionClass = "omni-select-option";

    private static string OptionCss(bool active, bool selected) =>
        !active && !selected ? OptionClass : CssBuilder.Default(OptionClass)
            .AddClass("omni-active", active)
            .AddClass("omni-selected", selected)
            .Build();

    private string TextOf(TValue? item) =>
        (TextSelector is not null ? TextSelector(item) : item?.ToString()) ?? string.Empty;

    private (TValue? Key, TValue Item)? _remoteSelection;

    private string? SelectedText
    {
        get
        {
            if (_remoteSelection is { } saved && (Value is null || !Comparer.Equals(saved.Key, Value)))
                _remoteSelection = null;
            if (Value is null) return null;
            foreach (var item in _items)
            {
                var value = ValueOf(item);
                if (!Comparer.Equals(value, Value)) continue;
                if (ItemsProvider is not null) _remoteSelection = (value, item);
                return TextOf(item);
            }
            if (_remoteSelection is { } previous) return TextOf(previous.Item);
            return TextOf(_resolver.Items.Count == 0 ? Value : _resolver.Items[0]);
        }
    }

    private string EffectiveAriaLabel(string? selectedText) =>
        AriaLabel ?? Name ?? Placeholder ?? selectedText ?? Texts.SelectOption;

    private Task ToggleAsync()
    {
        if (_suppressNextTriggerClick)
        {
            _suppressNextTriggerClick = false;
            return Task.CompletedTask;
        }
        return _open ? CloseAsync() : OpenFromTriggerAsync();
    }

    private async Task OpenFromTriggerAsync()
    {
        if (Disabled || ReadOnly || IsDisposed) return;
        // WebKit does not focus a button on pointer activation. Keyboard events belong to this trigger.
        try
        {
            await _trigger.FocusAsync(preventScroll: true);
        }
        catch (JSDisconnectedException)
        {
            return;
        }
        await OpenAsync();
    }

    private async Task OpenAsync()
    {
        if (Disabled || ReadOnly || _open || IsDisposed) return;
        if (ItemsProvider is not null)
        {
            _items.Clear();
            _window = null;
            _providerTotalCount = 0;
        }
        _highlightedIndex = IndexOfValue(Value);
        _typeBuffer = string.Empty;
        var opening = ++_opening;
        var version = Volatile.Read(ref _providerVersion);
        _open = true;
        StateHasChanged();

        await RegisterClickOutsideAsync(opening);
        if (ItemsProvider is not null && _open && !IsDisposed && opening == _opening &&
            version == Volatile.Read(ref _providerVersion))
            await LoadProviderPageAsync(append: false);
    }

    private async Task RegisterClickOutsideAsync(long opening)
    {
        await ReleaseClickOutsideAsync();
        var receiver = _dotnetReference;
        if (receiver is null || !_open || opening != _opening) return;
        var handle = await ClickOutside.RegisterAsync(
            $"{_id}-{opening}",
            $"[data-omni-scid=\"{_id}\"]",
            receiver,
            nameof(OnClickOutsideAsync));
        if (!_open || IsDisposed || opening != _opening)
        {
            if (handle is not null) await handle.DisposeAsync();
            return;
        }
        _clickOutsideHandle = handle;
    }

    [JSInvokable]
    public Task OnClickOutsideAsync() => CloseAsync();

    private async Task CloseAsync()
    {
        if (!_open && _clickOutsideHandle is null) return;
        _open = false;
        CancelProviderRequest();
        if (ItemsProvider is not null)
        {
            // The trigger needs only the selected label, never the entire last page.
            if (Value is not null)
            {
                var index = _items.FindIndex(item => Comparer.Equals(ValueOf(item), Value));
                if (index >= 0) _remoteSelection = (Value, _items[index]);
            }
            _items.Clear();
            _providerTotalCount = 0;
            _providerError = null;
        }
        var outside = Interlocked.Exchange(ref _clickOutsideHandle, null);
        if (outside is not null) await outside.DisposeAsync();
        if (!IsDisposed) StateHasChanged();
    }

    private async Task SelectAsync(TValue? value)
    {
        if (Disabled || ReadOnly || IsDisposed) return;
        _resolver.Reset();
        await SetValueAsync(value);
        await CloseAsync();
    }

    private async Task ClearAsync()
    {
        if (Disabled || ReadOnly || IsDisposed) return;
        _resolver.Reset();
        await SetValueAsync(default);
        await CloseAsync();
    }

    private async Task OnKeyDownAsync(KeyboardEventArgs args)
    {
        if (Disabled || ReadOnly || IsDisposed || args.IsComposing || args.AltKey || args.CtrlKey || args.MetaKey) return;
        if (!_open)
        {
            if (args.Key is "Enter" or " ") _suppressNextTriggerClick = true;
            if (args.Key is "ArrowDown" or "ArrowUp" or "Enter" or " ") await OpenAsync();
            return;
        }

        switch (args.Key)
        {
            case "ArrowDown":
                if (!_loading && _providerError is null && CanLoadMore && _highlightedIndex == _items.Count - 1)
                {
                    await LoadProviderPageAsync(append: true, advance: true);
                    return;
                }
                _highlightedIndex = Math.Min(OptionCount - 1, _highlightedIndex + 1);
                break;
            case "ArrowUp":
                _highlightedIndex = Math.Max(0, _highlightedIndex - 1);
                break;
            case "Home":
                _highlightedIndex = 0;
                break;
            case "End":
                _highlightedIndex = Math.Max(0, OptionCount - 1);
                break;
            case "Enter":
            case " ":
                _suppressNextTriggerClick = true;
                if (_providerError is not null)
                {
                    await RetryProviderAsync();
                    return;
                }
                var local = _highlightedIndex - _windowStart;
                if ((uint)local < (uint)_items.Count)
                {
                    var item = _items[local];
                    await SelectAsync(ValueOf(item));
                }
                return;
            case "Escape":
            case "Tab":
                await CloseAsync();
                return;
            default:
                if (args.Key.Length == 1 && !char.IsControl(args.Key[0])) TypeAhead(args.Key);
                else return;
                break;
        }
        StateHasChanged();
    }

    private void TypeAhead(string key)
    {
        var now = DateTimeOffset.UtcNow;
        if ((now - _lastTypeUtc).TotalMilliseconds > 700) _typeBuffer = string.Empty;
        _lastTypeUtc = now;
        _typeBuffer += key;
        var compare = FormattingCulture.CompareInfo;
        var options = SearchOptions ?? OptionSearch<TValue>.Prefix;
        var match = -1;
        var bestScore = int.MinValue;
        Func<TValue, string> label = TextOf;
        for (var index = 0; index < _items.Count; index++)
        {
            var item = _items[index];
            if (!options.Matches(item, _typeBuffer, compare, label)) continue;
            if (ItemsProvider is not null || options.Relevance is null)
            {
                match = index;
                break;
            }
            var score = options.Relevance(item, _typeBuffer);
            if (match >= 0 && score <= bestScore) continue;
            bestScore = score;
            match = index;
        }
        if (match >= 0) _highlightedIndex = _windowStart + match;
    }

    private Task LoadMoreAsync() =>
        !_open || _loading || !CanLoadMore || _providerError is not null || Disabled || ReadOnly
            ? Task.CompletedTask
            : LoadProviderPageAsync(append: true);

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
            : LoadProviderPageAsync(append: false);

    private async Task LoadProviderPageAsync(bool append, bool advance = false)
    {
        var provider = ItemsProvider;
        if (provider is null || IsDisposed) return;
        var maxItems = Math.Clamp(MaxProviderItems, 1, 10_000);
        var skip = append ? _items.Count : 0;
        if (skip >= maxItems) return;
        var take = Math.Min(Math.Clamp(ProviderPageSize, 1, 1000), maxItems - skip);
        if (RangeMode) take = Math.Min(take, OptionWindow.MaxRows);
        var version = Interlocked.Increment(ref _providerVersion);
        if (!append)
        {
            _window = null;
            _items.Clear();
            _providerTotalCount = 0;
        }
        _loading = true;
        _providerError = null;
        StateHasChanged();

        try
        {
            var page = await _providerCoordinator.LoadAsync(
                provider,
                new OmniItemsRequest(null, skip, take),
                TimeSpan.Zero, retryPolicy: RetryPolicy);
            if (page is null || version != Volatile.Read(ref _providerVersion) || IsDisposed) return;
            _items.AddRange(page.Items);
            if (!append) _highlightedIndex = IndexOfValue(Value);
            if (advance && _highlightedIndex == skip - 1 && _items.Count > skip)
                _highlightedIndex = skip;
            _providerTotalCount = RangeMode ? page.TotalCount : Math.Min(maxItems, page.TotalCount);
            if (RangeMode)
            {
                _window = new(_items, page.TotalCount, null, ProviderPageSize,
                    provider, _providerCoordinator, RetryPolicy,
                    () => _open && !IsDisposed && version == _providerVersion,
                    OnWindowLoading, OnWindowFailedAsync);
            }
            _highlightedIndex = Math.Clamp(_highlightedIndex, 0, Math.Max(0, _items.Count - 1));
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
        _highlightedIndex = Math.Clamp(_highlightedIndex, 0, Math.Max(0, _providerTotalCount - 1));
        StateHasChanged();
    }

    private Task OnWindowFailedAsync(Exception error)
    {
        _providerError = error;
        return ItemsProviderFailed.InvokeAsync(error);
    }

    private void CancelProviderRequest()
    {
        _window = null;
        Interlocked.Increment(ref _providerVersion);
        _providerCoordinator.CancelCurrent();
        _loading = false;
    }

    private async ValueTask ReleaseClickOutsideAsync()
    {
        var handle = Interlocked.Exchange(ref _clickOutsideHandle, null);
        if (handle is not null) await handle.DisposeAsync();
    }

    /// <inheritdoc />
    public override void Dispose()
    {
        if (!TryDispose(out var handle, out var reference)) return;
        base.Dispose();
        TaskObserver.Observe(
            ReleaseOwnedResourcesAsync(handle, reference),
            operation: "OmniSelect.Dispose");
    }

    /// <inheritdoc />
    public async ValueTask DisposeAsync()
    {
        if (!TryDispose(out var handle, out var reference)) return;
        base.Dispose();
        await ReleaseOwnedResourcesAsync(handle, reference);
    }

    private bool TryDispose(
        out IAsyncDisposable? handle,
        out DotNetObjectReference<OmniSelect<TValue>>? reference)
    {
        if (Interlocked.Exchange(ref _disposeState, 1) != 0)
        {
            handle = null;
            reference = null;
            return false;
        }

        _resolver.Dispose();
        _providerCoordinator.Dispose();
        Interlocked.Increment(ref _providerVersion);
        handle = Interlocked.Exchange(ref _clickOutsideHandle, null);
        reference = Interlocked.Exchange(ref _dotnetReference, null);
        return true;
    }

    private async Task ReleaseOwnedResourcesAsync(
        IAsyncDisposable? handle,
        DotNetObjectReference<OmniSelect<TValue>>? reference)
    {
        try
        {
            if (handle is not null) await handle.DisposeAsync();
        }
        finally
        {
            reference?.Dispose();
            await _triggerKeys.DisposeAsync();
        }
    }

    private bool HasValidationTemplate =>
        GroupHeaderTemplate is not null ||
        ItemTemplate is not null ||
        ValueTemplate is not null ||
        LoadingTemplate is not null ||
        EmptyTemplate is not null ||
        ErrorTemplate is not null;
}
