using Microsoft.AspNetCore.Components;
using Omni.Blazor.Models;
using Omni.Blazor.Utilities;

namespace Omni.Blazor.Components;

public partial class OmniMultiLookup<TItem, TValue> where TItem : class
{
    /// <summary>Content shown while the first page is loading.</summary>
    [Parameter] public RenderFragment? LoadingTemplate { get; set; }

    /// <summary>Content shown when no matching option or creation action is available.</summary>
    [Parameter] public RenderFragment? EmptyTemplate { get; set; }

    /// <summary>Content for a failed query. RetryAsync is scoped to this failure and the open panel.</summary>
    [Parameter] public RenderFragment<OmniItemsProviderErrorContext>? ErrorTemplate { get; set; }

    private readonly IEqualityComparer<LookupOption<TItem, TValue>> _optionComparer;
    private long _sourceVersion;
    private bool _sourceInitialized;
    private bool _cascadeInitialized;
    private object? _previousCascade;

    /// <summary>Stable parent identity. A change closes the child and clears its selection. Initial values are preserved.</summary>
    [Parameter] public object? CascadeKey { get; set; }

    /// <summary>Wait for parent values before resolving the initial selection. Subsequent changes compare the last complete key.</summary>
    [Parameter] public bool CascadePending { get; set; }

    private bool ChangingParent => !CascadePending && _cascadeInitialized && !Equals(_previousCascade, CascadeKey);

    /// <summary>Tracks source identity independently of the bound key.</summary>
    public OmniMultiLookup()
    {
        _optionComparer = EqualityComparer<LookupOption<TItem, TValue>>.Create(
            (left, right) => left is null || right is null
                ? left is null && right is null
                : Comparer.Equals(left.Key, right.Key),
            option => option.Key is null ? 0 : Comparer.GetHashCode(option.Key));
        RegisterParameter<(object?, bool)>(nameof(CascadeKey))
            .WithParameter(() => (CascadeKey, CascadePending))
            .WithChangeHandler(async _ =>
            {
                if (CascadePending) return;
                var reset = ChangingParent;
                _previousCascade = CascadeKey;
                _cascadeInitialized = true;
                if (!reset) return;

                await SetValueAsync([]);
                StateHasChanged();
            })
            .Attach();
        RegisterParameter<object>("LookupSource")
            .WithParameter(() => (ItemsProvider, ResolveItems, ProviderVersion, ValueSelector, ValueComparer))
            .WithChangeHandler(_ =>
            {
                if (_sourceInitialized)
                {
                    _sourceVersion++;
                    StateHasChanged();
                }
                _sourceInitialized = true;
                return Task.CompletedTask;
            })
            .Attach();
    }

    /// <summary>Local objects. Mutually exclusive with ItemsProvider.</summary>
    [Parameter] public IEnumerable<TItem>? Items { get; set; }

    /// <summary>Loads a cancellable page of objects.</summary>
    [Parameter] public OmniItemsProvider<TItem>? ItemsProvider { get; set; }

    /// <summary>Projects the stable key stored by the parent form.</summary>
    [Parameter, EditorRequired] public Func<TItem, TValue> ValueSelector { get; set; } = default!;

    /// <summary>Returns the visible label for a loaded object.</summary>
    [Parameter, EditorRequired] public Func<TItem, string> TextSelector { get; set; } = default!;

    /// <summary>Names consecutive option groups in source order. Group headers are not selectable.</summary>
    [Parameter] public Func<TItem, string?>? GroupSelector { get; set; }

    /// <summary>Custom visual group heading. The selector still supplies the accessible name.</summary>
    [Parameter] public RenderFragment<string>? GroupHeaderTemplate { get; set; }

    /// <summary>Non-interactive option content. Custom rows use sequential rendering.</summary>
    [Parameter] public RenderFragment<TItem>? ItemTemplate { get; set; }

    /// <summary>Non-interactive content for the selected key. The text selector still provides its accessible label.</summary>
    [Parameter] public RenderFragment<TValue>? ChipTemplate { get; set; }

    /// <summary>Optional local search fields, operator, accent and case sensitivity. Remote filtering belongs to the provider.</summary>
    [Parameter] public OptionSearch<TItem>? SearchOptions { get; set; }

    /// <summary>Equality comparer for projected keys.</summary>
    [Parameter] public IEqualityComparer<TValue>? ValueComparer { get; set; }

    /// <summary>Resolves external keys that are not in the available page.</summary>
    [Parameter] public Func<IReadOnlyList<TValue>, CancellationToken, ValueTask<IReadOnlyList<TItem>>>? ResolveItems { get; set; }

    /// <summary>Reports an active key resolution failure.</summary>
    [Parameter] public EventCallback<Exception> ResolveFailed { get; set; }

    /// <summary>Reports an active page load failure.</summary>
    [Parameter] public EventCallback<Exception> ItemsProviderFailed { get; set; }

    /// <summary>Optional bounded retries for transient page failures. Disabled by default.</summary>
    [Parameter] public OptionRetryPolicy? RetryPolicy { get; set; }

    /// <summary>Invalidates retained provider data and labels.</summary>
    [Parameter] public long ProviderVersion { get; set; }

    /// <summary>Requested number of rows per page.</summary>
    [Parameter] public int ProviderPageSize { get; set; } = 50;

    /// <summary>Maximum number of retained page results.</summary>
    [Parameter] public int MaxProviderItems { get; set; } = 500;

    /// <summary>Request another page at the scroll boundary.</summary>
    [Parameter] public bool LoadMoreOnScroll { get; set; }

    /// <summary>Load remote options by absolute offset using fixed-height rows.</summary>
    [Parameter] public bool VirtualizeProvider { get; set; }

    /// <summary>Show a filter input inside the popup.</summary>
    [Parameter] public bool Searchable { get; set; }

    /// <summary>Maximum number of distinct keys the user can select.</summary>
    [Parameter] public int? MaxSelectedItems { get; set; }

    /// <summary>Maximum number of visible chips before the overflow counter.</summary>
    [Parameter] public int? MaxVisibleChips { get; set; }

    /// <summary>Use the compact chip layout.</summary>
    [Parameter] public bool CompactChips { get; set; }

    /// <summary>Accessible name for the combobox.</summary>
    [Parameter] public string? AriaLabel { get; set; }

    /// <summary>Text shown when no keys are selected.</summary>
    [Parameter] public string? Placeholder { get; set; }

    private OptionSearch<LookupOption<TItem, TValue>>? ProjectedSearch =>
        LookupOption<TItem, TValue>.ProjectSearch(SearchOptions);

    private RenderFragment<LookupOption<TItem, TValue>>? ProjectedItem =>
        ItemTemplate is { } itemTemplate ? option => itemTemplate(option.Item!) : null;

    private RenderFragment<LookupOption<TItem, TValue>>? ProjectedKey =>
        ChipTemplate is { } keyTemplate ? option => keyTemplate(option.Key) : null;

    private string RootCss => CssBuilder.Default("omni-multilookup")
        .AddClass("omni-invalid", IsInvalid)
        .AddClass(Class)
        .Build();

    private IEqualityComparer<TValue> Comparer => ValueComparer ?? EqualityComparer<TValue>.Default;
    private IEnumerable<LookupOption<TItem, TValue>>? Selection =>
        Value?.Select(key => new LookupOption<TItem, TValue>(key, null));
    private IEnumerable<LookupOption<TItem, TValue>>? LocalOptions => Items?.Select(Project);

    private LookupOption<TItem, TValue> Project(TItem item) => new(ValueSelector(item), item);

    private string? GroupOf(LookupOption<TItem, TValue> option) =>
        option.Item is { } item ? GroupSelector?.Invoke(item) : null;

    private string Label(LookupOption<TItem, TValue>? option) =>
        option?.Item is { } item ? TextSelector(item) : option is null ? string.Empty : option.Key?.ToString() ?? string.Empty;

    protected override bool IsSameValue(IEnumerable<TValue>? current, IEnumerable<TValue>? next) =>
        (current ?? []).SequenceEqual(next ?? [], Comparer);

    private Task CommitAsync(IEnumerable<LookupOption<TItem, TValue>>? options) =>
        Disabled || CascadePending || ReadOnly ? Task.CompletedTask
            : SetValueAsync(options?.Select(option => option.Key).Distinct(Comparer).ToArray() ?? []);

    private ValueTask<OmniItemsPage<LookupOption<TItem, TValue>>> LoadOptionsAsync(
        OmniItemsRequest request, CancellationToken token) =>
        LookupOption<TItem, TValue>.LoadOptionsAsync(ItemsProvider!, Project, request, token);

    private ValueTask<IReadOnlyList<LookupOption<TItem, TValue>>> ResolveOptionsAsync(
        IReadOnlyList<LookupOption<TItem, TValue>> keys, CancellationToken token) =>
        LookupOption<TItem, TValue>.ResolveOptionsAsync(ResolveItems!, Project, keys, token);

    private bool HasValidationTemplate =>
        LoadingTemplate is not null ||
        EmptyTemplate is not null ||
        ErrorTemplate is not null ||
        GroupHeaderTemplate is not null ||
        ItemTemplate is not null ||
        ChipTemplate is not null;
}
