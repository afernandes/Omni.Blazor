using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.JSInterop;
using Omni.Blazor.Models;
using Omni.Blazor.State;
using Omni.Blazor.Utilities;

namespace Omni.Blazor.Components;

/// <summary>Search-as-you-type selection with bounded local or cancellable server-side data.</summary>
public partial class OmniAutoComplete<TItem>
{
    /// <summary>Names consecutive option groups in source order. Group headers are not selectable.</summary>
    [Parameter] public Func<TItem, string?>? GroupSelector { get; set; }

    /// <summary>Custom visual group heading. The selector still supplies the accessible name.</summary>
    [Parameter] public RenderFragment<string>? GroupHeaderTemplate { get; set; }

    /// <summary>Optional local search fields, operator, accent and case sensitivity. Remote filtering belongs to the provider.</summary>
    [Parameter] public OptionSearch<TItem>? SearchOptions { get; set; }

    /// <summary>Compares bound values for selection. Defaults to the type's equality comparer.</summary>
    [Parameter] public IEqualityComparer<TItem>? ValueComparer { get; set; }

    private IEqualityComparer<TItem> Comparer => ValueComparer ?? EqualityComparer<TItem>.Default;

    protected override bool IsSameValue(TItem? current, TItem? next) => Comparer.Equals(current, next);

    /// <summary>Content shown while the first page is loading.</summary>
    [Parameter] public RenderFragment? LoadingTemplate { get; set; }

    /// <summary>Content shown when no matching option or creation action is available.</summary>
    [Parameter] public RenderFragment? EmptyTemplate { get; set; }

    /// <summary>Content for a failed query. RetryAsync is scoped to this failure and the open panel.</summary>
    [Parameter] public RenderFragment<OmniItemsProviderErrorContext>? ErrorTemplate { get; set; }

    private readonly string _id = $"ac-{Guid.NewGuid():N}";
    private readonly ItemsProviderCoordinator<TItem> _providerCoordinator = new();
    private readonly ParameterState<TItem?> _valueState;
    private DotNetObjectReference<OmniAutoComplete<TItem>>? _dotnetReference;
    private IAsyncDisposable? _clickOutsideHandle;
    private bool _open;
    private bool _loading;
    private string _searchText = string.Empty;
    private List<TItem> _filtered = [];
    private int _highlightedIndex;
    private ElementReference _trigger;
    private readonly ElementRegistration _triggerKeys = new();

    // A consumer template can have variable height.
    private bool HasFixedRows => RangeMode || GroupSelector is null
        && ItemTemplate is null
        && (ItemsProvider is null
            ? _filtered.Count > OptionWindow.Threshold
            : LoadMoreOnScroll && Math.Max(_filtered.Count, _providerTotalCount) > OptionWindow.Threshold);

    private int OptionCount => _window?.Total ?? _filtered.Count;
    private int WindowStart => _window?.Start ?? 0;
    private bool IsVirtual => RangeMode || HasFixedRows && _filtered.Count > OptionWindow.Threshold;

    private string OptionId(int index) => $"{_id}-option-{index}";

    private string? ActiveOptionId => _open && _providerError is null && (uint)(_highlightedIndex - WindowStart) < (uint)_filtered.Count
        ? OptionId(_highlightedIndex)
        : null;

    protected override async Task OnAfterRenderAsync(bool firstRender)
    {
        await base.OnAfterRenderAsync(firstRender);
        if (firstRender && !IsDisposed)
            await _triggerKeys.AttachAsync(Overlay, "mountAutoCompleteTrigger", _trigger);
    }

    private int _providerTotalCount;
    private long _providerVersion;
    private long _opening;
    private int _disposeState;
    private Exception? _providerError;

    /// <summary>Initializes parameter tracking and the JavaScript callback reference.</summary>
    public OmniAutoComplete()
    {
        _dotnetReference = DotNetObjectReference.Create(this);
        _valueState = RegisterParameter<TItem?>(nameof(Value))
            .WithParameter(() => Value)
            .WithChangeHandler(_ => SyncSearchTextFromValueAsync())
            .Attach();
        RegisterParameter<bool>("InteractionBlocked")
            .WithParameter(() => Disabled || ReadOnly)
            .WithChangeHandler(_ => Disabled || ReadOnly ? CloseAsync() : Task.CompletedTask)
            .Attach();
        RegisterParameter<(IEnumerable<TItem>?, OmniItemsProvider<TItem>?, int, int, int, OptionSearch<TItem>?, bool)>("SearchSource")
            .WithParameter(() => (Items, ItemsProvider, MinSearchLength, ProviderPageSize, MaxProviderItems, ItemsProvider is null ? SearchOptions : null, RangeMode))
            .WithChangeHandler(_ => RefreshSourceAsync())
            .Attach();
    }

    private async Task RefreshSourceAsync()
    {
        CancelProviderRequest();
        _providerError = null;
        _providerTotalCount = 0;
        _filtered.Clear();
        _highlightedIndex = 0;
        if (!_open || IsDisposed) return;
        await TriggerSearchAsync();
        if (!IsDisposed) StateHasChanged();
    }

    /// <summary>Placeholder text shown in the search input.</summary>
    [Parameter] public string? Placeholder { get; set; }

    /// <summary>Visual size of the input.</summary>
    [Parameter] public ComponentSize Size { get; set; } = ComponentSize.Md;

    /// <summary>Whether to show a clear button when a value is selected.</summary>
    [Parameter] public bool Clearable { get; set; } = true;

    /// <summary>Text shown when no option matches.</summary>
    [Parameter] public string? EmptyText { get; set; }

    /// <summary>Text shown while an asynchronous page is loading.</summary>
    [Parameter] public string? LoadingText { get; set; }

    /// <summary>Text shown when the asynchronous provider fails.</summary>
    [Parameter] public string? LoadErrorText { get; set; }

    /// <summary>Text of the provider retry action.</summary>
    [Parameter] public string? RetryText { get; set; }

    /// <summary>Text of the action that requests the next provider page.</summary>
    [Parameter] public string? LoadMoreText { get; set; }

    /// <summary>Synchronous option source. Mutually exclusive with <see cref="ItemsProvider"/>.</summary>
    [Parameter] public IEnumerable<TItem>? Items { get; set; }

    /// <summary>Asynchronous, cancellable and paged option source.</summary>
    [Parameter] public OmniItemsProvider<TItem>? ItemsProvider { get; set; }

    /// <summary>Request the next page at the scroll boundary, also keeping the manual action.</summary>
    [Parameter] public bool LoadMoreOnScroll { get; set; }

    /// <summary>Maximum number of options requested per provider page.</summary>
    [Parameter] public int ProviderPageSize { get; set; } = 50;

    /// <summary>Hard limit for options retained from one provider search.</summary>
    [Parameter] public int MaxProviderItems { get; set; } = 500;

    /// <summary>Raised when an uncancelled provider request fails.</summary>
    [Parameter] public EventCallback<Exception> ItemsProviderFailed { get; set; }

    /// <summary>Optional bounded retries for transient page failures. Disabled by default.</summary>
    [Parameter] public OptionRetryPolicy? RetryPolicy { get; set; }

    /// <summary>Required mapping from an option to its display text.</summary>
    [Parameter, EditorRequired]
    public Func<TItem, string> TextSelector { get; set; } = item => item?.ToString() ?? string.Empty;

    /// <summary>Reports manually entered text when the input commits a change. Selecting an option uses ValueChanged.</summary>
    [Parameter] public EventCallback<string> SearchTextCommitted { get; set; }

    private Task CommitSearchTextAsync(ChangeEventArgs args)
    {
        return SearchTextCommitted.InvokeAsync(args.Value?.ToString() ?? string.Empty);
    }

    /// <summary>Optional option template.</summary>
    [Parameter] public RenderFragment<TItem>? ItemTemplate { get; set; }

    /// <summary>Minimum characters required before searching.</summary>
    [Parameter] public int MinSearchLength { get; set; }

    /// <summary>Debounce window applied to asynchronous searches.</summary>
    [Parameter] public int DebounceMs { get; set; } = 220;

    internal int RecomputeCount { get; private set; }

    private bool IsDisposed => Volatile.Read(ref _disposeState) != 0;
    /// <summary>Load fixed-height remote rows by absolute offset. Requires an accurate total and room for at least 38 items.</summary>
    [Parameter] public bool VirtualizeProvider { get; set; }

    private RemoteOptionWindow<TItem>? _window;
    private bool RangeMode => VirtualizeProvider && ItemsProvider is not null
        && GroupSelector is null && ItemTemplate is null
        && MaxProviderItems >= OptionWindow.MaxRows;

    private bool CanLoadMore => !RangeMode && ItemsProvider is not null
        && _filtered.Count < Math.Min(_providerTotalCount, Math.Max(1, MaxProviderItems));
    private string EffectivePlaceholder => Placeholder ?? Texts.SearchPlaceholder;
    private string EffectiveEmptyText => EmptyText ?? Texts.NoResults;
    private string EffectiveLoadingText => LoadingText ?? Texts.Searching;
    private string EffectiveLoadErrorText => LoadErrorText ?? Texts.LoadOptionsError;
    private string EffectiveRetryText => RetryText ?? Texts.Retry;
    private string EffectiveLoadMoreText => LoadMoreText ?? Texts.LoadMore;

    private string RootCss => CssBuilder.Default("omni-input-group")
        .AddClass("omni-input-group-right")
        .AddClass("omni-autocomplete")
        .AddClass("omni-input-sm", Size == ComponentSize.Sm)
        .AddClass("omni-input-lg", Size == ComponentSize.Lg)
        .AddClass("omni-autocomplete-open", _open)
        .AddClass("omni-invalid", IsInvalid)
        .AddClass(Class)
        .Build();

    private const string OptionClass = "omni-autocomplete-option";

    private static string AutoOptionCss(bool active, bool selected) =>
        !active && !selected ? OptionClass : CssBuilder.Default(OptionClass)
            .AddClass("omni-active", active)
            .AddClass("omni-selected", selected)
            .Build();

    private string ResolveText(TItem item) => TextSelector(item);

    private Task SyncSearchTextFromValueAsync()
    {
        _searchText = Value is null ? string.Empty : TextSelector(Value);
        RecomputeCount++;
        return CloseAsync();
    }

    private async Task OnInputAsync(string? textValue)
    {
        if (Disabled || ReadOnly || IsDisposed) return;
        _searchText = textValue ?? string.Empty;
        _highlightedIndex = 0;
        if (!_open) await OpenAsync();
        else await TriggerSearchAsync();
    }

    private async Task TriggerSearchAsync()
    {
        var search = _searchText.Trim();
        if (search.Length < Math.Max(0, MinSearchLength))
        {
            CancelProviderRequest();
            _filtered.Clear();
            _providerTotalCount = 0;
            _providerError = null;
            return;
        }

        if (ItemsProvider is not null)
        {
            await LoadProviderPageAsync(append: false, applyDebounce: true);
            return;
        }

        CancelProviderRequest();
        if (Items is null)
        {
            _filtered.Clear();
            return;
        }

        var compare = FormattingCulture.CompareInfo;
        var options = SearchOptions ?? OptionSearch<TItem>.Default;
        _filtered = search.Length == 0
            ? [.. Items]
            : [.. options.Filter(Items, search, compare, TextSelector)];
    }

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

    private async Task LoadProviderPageAsync(bool append, bool applyDebounce, bool advance = false)
    {
        var provider = ItemsProvider;
        if (provider is null || IsDisposed) return;

        var maxItems = Math.Clamp(MaxProviderItems, 1, 10_000);
        var skip = append ? _filtered.Count : 0;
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
            _filtered.Clear();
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

            _filtered.AddRange(page.Items);
            if (advance && _highlightedIndex == skip - 1 && _filtered.Count > skip)
                _highlightedIndex = skip;
            _providerTotalCount = RangeMode ? page.TotalCount : Math.Min(maxItems, page.TotalCount);
            if (RangeMode)
            {
                _window = new(_filtered, page.TotalCount, request.Search, ProviderPageSize,
                    provider, _providerCoordinator, RetryPolicy,
                    () => _open && !IsDisposed && version == _providerVersion,
                    OnWindowLoading, OnWindowFailedAsync);
            }
            _highlightedIndex = Math.Clamp(_highlightedIndex, 0, Math.Max(0, _filtered.Count - 1));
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

    private async Task SelectAsync(TItem item)
    {
        if (Disabled || ReadOnly || IsDisposed) return;
        _searchText = TextSelector(item);
        await SetValueAsync(item);
        await CloseAsync();
    }

    private async Task ClearAsync()
    {
        if (Disabled || ReadOnly || IsDisposed) return;
        _searchText = string.Empty;
        _filtered.Clear();
        await SetValueAsync(default);
        await CloseAsync();
    }

    private async Task OnKeyDownAsync(KeyboardEventArgs args)
    {
        if (Disabled || ReadOnly || IsDisposed || args.IsComposing) return;
        if (!_open && args.Key is "ArrowDown" or "Enter")
        {
            await OpenAsync();
            return;
        }
        if (!_open) return;

        switch (args.Key)
        {
            case "ArrowDown":
                // Focus may still be registering click-outside before local choices are populated.
                if (OptionCount == 0) break;
                if (!_loading && _providerError is null && CanLoadMore && _highlightedIndex == _filtered.Count - 1)
                {
                    await LoadProviderPageAsync(append: true, applyDebounce: false, advance: true);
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
                if (_providerError is not null)
                {
                    await RetryProviderAsync();
                    return;
                }
                if (ActiveOptionId is not null)
                    await SelectAsync(_filtered[_highlightedIndex - WindowStart]);
                break;
            case "Tab":
            case "Escape":
                await CloseAsync();
                break;
        }
    }

    private async Task OpenAsync()
    {
        if (Disabled || ReadOnly || _open || IsDisposed) return;
        _filtered.Clear();
        _highlightedIndex = 0;
        var opening = ++_opening;
        var version = Volatile.Read(ref _providerVersion);
        _open = true;
        StateHasChanged();

        await ReleaseClickOutsideAsync();
        var receiver = _dotnetReference;
        if (receiver is null || !_open || opening != _opening) return;
        var handle = await ClickOutside.RegisterAsync(
            $"{_id}-{opening}",
            $"[data-omni-acid=\"{_id}\"]",
            receiver,
            nameof(OnClickOutsideAsync));
        if (!_open || IsDisposed || opening != _opening)
        {
            if (handle is not null) await handle.DisposeAsync();
            return;
        }
        _clickOutsideHandle = handle;
        // A newer input or source refresh may already have started the query.
        if (version == Volatile.Read(ref _providerVersion)) await TriggerSearchAsync();
    }

    [JSInvokable]
    public Task OnClickOutsideAsync() => CloseAsync();

    private async Task CloseAsync()
    {
        if (!_open && _clickOutsideHandle is null) return;
        _open = false;
        CancelProviderRequest();
        _filtered.Clear();
        _providerError = null;
        _providerTotalCount = 0;
        var outside = Interlocked.Exchange(ref _clickOutsideHandle, null);
        if (outside is not null) await outside.DisposeAsync();
        if (!IsDisposed) StateHasChanged();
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
            operation: "OmniAutoComplete.Dispose");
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
        out DotNetObjectReference<OmniAutoComplete<TItem>>? reference)
    {
        if (Interlocked.Exchange(ref _disposeState, 1) != 0)
        {
            handle = null;
            reference = null;
            return false;
        }

        _providerCoordinator.Dispose();
        Interlocked.Increment(ref _providerVersion);
        handle = Interlocked.Exchange(ref _clickOutsideHandle, null);
        reference = Interlocked.Exchange(ref _dotnetReference, null);
        return true;
    }

    private async Task ReleaseOwnedResourcesAsync(
        IAsyncDisposable? handle,
        DotNetObjectReference<OmniAutoComplete<TItem>>? reference)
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
        LoadingTemplate is not null ||
        EmptyTemplate is not null ||
        ErrorTemplate is not null ||
        ItemTemplate is not null;
}
