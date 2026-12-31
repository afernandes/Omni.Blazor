using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Routing;
using Omni.Blazor.Models;
using Omni.Blazor.Utilities;

namespace Omni.Blazor.Components;

public partial class OmniPanelMenuItem
{
    [CascadingParameter] public OmniLayout? Layout { get; set; }
    [CascadingParameter] public OmniDrawer? Drawer { get; set; }
    /// <summary>
    /// Non-fixed cascade emitted by <see cref="OmniDrawer"/>. Reading this
    /// (instead of <c>Drawer?.IsCollapsed</c>) lets descendants subscribe to
    /// collapse-state changes — Blazor diffs the bool value and triggers a
    /// re-render here when the drawer toggles. Without it, the `Value="this"`
    /// cascade with IsFixed=true would never notify us, leaving
    /// <c>data-pm-trigger</c> stale after a hamburger click.
    /// </summary>
    [CascadingParameter(Name = "DrawerCollapsed")] public bool? DrawerCollapsed { get; set; }
    [CascadingParameter(Name = "PanelMenuDepth")] public int Depth { get; set; }
    [CascadingParameter] public OmniPanelMenuItem? ParentItem { get; set; }

    /// <summary>Label.</summary>
    [Parameter] public string Text { get; set; } = "";

    /// <summary>Optional rich label (e.g. with highlighted matches). Falls back to <see cref="Text"/>.</summary>
    [Parameter] public RenderFragment? TextContent { get; set; }

    /// <summary>Optional icon name.</summary>
    [Parameter] public string? Icon { get; set; }

    /// <summary>Navigation URL (leaf items only).</summary>
    [Parameter] public string? Path { get; set; }

    /// <summary>Match mode for the active-route highlight.</summary>
    [Parameter] public NavLinkMatch Match { get; set; } = NavLinkMatch.Prefix;

    /// <summary>Disables the item.</summary>
    [Parameter] public bool Disabled { get; set; }

    /// <summary>Numeric count pill (e.g. unread, items in queue).</summary>
    [Parameter] public int? Count { get; set; }

    /// <summary>String count pill (e.g. "!", "74%", "NEW") — alternative to <see cref="Count"/>.</summary>
    [Parameter] public string? CountText { get; set; }

    /// <summary>Color of the count pill.</summary>
    [Parameter] public MenuMetaKind CountKind { get; set; } = MenuMetaKind.Neutral;

    /// <summary>Inline-accordion state for items with children (expanded sidebar mode).</summary>
    [Parameter] public bool Expanded { get; set; }

    /// <summary>Raised when the inline-accordion expanded state toggles, carrying the new value.</summary>
    [Parameter] public EventCallback<bool> ExpandedChanged { get; set; }

    /// <summary>Click handler for leaf items without a <see cref="Path"/>.</summary>
    [Parameter] public EventCallback OnClick { get; set; }

    /// <summary>Optional unique local storage key for manual inline expansion.</summary>
    [Parameter] public string? ExpansionKey { get; set; }

    [CascadingParameter(Name = "MenuFilter")] private string? Filter { get; set; }
    [CascadingParameter(Name = "MenuDiscover")] private bool Discover { get; set; }

    private bool Filtering => !string.IsNullOrEmpty(Filter);
    private bool MatchesFilter => !Filtering ||
        System.Globalization.CultureInfo.CurrentCulture.CompareInfo.IndexOf(Text, Filter!,
            System.Globalization.CompareOptions.IgnoreCase | System.Globalization.CompareOptions.IgnoreNonSpace) >= 0 ||
        _children.Any(child => child.MatchesFilter);

    private bool EffectiveExpanded => Filtering ? _children.Any(child => child.MatchesFilter)
        : _expanded || (Discover && !_manualCollapse && ContainsActiveDescendant());

    private string? StorageKey => HasChildren && !string.IsNullOrWhiteSpace(ExpansionKey)
        ? $"omni.menu.{ExpansionKey}" : null;

    private string? _loaded;
    private int _revision;
    private bool _manualCollapse;
    private bool _expanded;
    private bool _subscribed;
    private readonly List<OmniPanelMenuItem> _children = new();

    private bool HasChildren => ChildContent is not null;

    /// <summary>True when the surrounding drawer is in icon-only mode.
    /// Reads the named, non-fixed `DrawerCollapsed` cascade first — that's
    /// what makes `data-pm-trigger` update reactively when the user toggles
    /// the hamburger. Falls back to the reference cascade when the named
    /// one isn't provided, or to false when used standalone without a
    /// Drawer wrapper.</summary>
    private bool IsCollapsed =>
        DrawerCollapsed
        ?? Drawer?.IsCollapsed
        ?? false;

    /// <summary>True at Depth 0 with children while the sidebar is collapsed —
    /// this is the item that opens a side flyout instead of an inline accordion.</summary>
    private bool IsCollapsedTrigger => HasChildren && Depth == 0 && IsCollapsed;

    protected override void OnInitialized()
    {
        _expanded = Expanded;
        RegisterParameter<bool>(nameof(Expanded))
            .WithParameter(() => Expanded)
            .WithChangeHandler(change =>
            {
                _revision++;
                _manualCollapse = false;
                _expanded = change.Value;
            })
            .Attach();
        RegisterParameter<(string, string?)>(nameof(Text))
            .WithParameter(() => (Text, Path))
            .WithChangeHandler(_ => ParentItem?.RefreshTrail())
            .Attach();
        Nav.LocationChanged += OnLocationChanged;
        _subscribed = true;
        ParentItem?.RegisterChild(this);
    }

    protected override void OnParametersSet()
    {
        // Auto-expand the trail to the active descendant when in non-collapsed mode
        // (matches the design's `containsActive` effect).
        if (!Discover && !Filtering && !_expanded && !IsCollapsed && HasChildren && ContainsActiveDescendant())
        {
            _expanded = true;
        }
    }

    internal void RegisterChild(OmniPanelMenuItem child)
    {
        if (_children.Contains(child)) return;
        _children.Add(child);
        RefreshTrail();
    }

    private void RefreshTrail()
    {
        if (!_subscribed) return;
        ObserveTask(InvokeAsync(StateHasChanged), "OmniPanelMenuItem.Render");
        if (Discover || Filtering) ParentItem?.RefreshTrail();
    }

    internal void UnregisterChild(OmniPanelMenuItem child)
    {
        if (_children.Remove(child) && (Discover || Filtering)) RefreshTrail();
    }

    protected override async Task OnAfterRenderAsync(bool firstRender)
    {
        var key = StorageKey;
        if (_loaded == key) return;
        _loaded = key;
        var revision = ++_revision;
        _expanded = Expanded;
        _manualCollapse = false;
        if (key is not null)
        {
            try
            {
                var value = await CoreJS.InvokeAsync<string?>("storageGet", key);
                if (!_subscribed || revision != _revision || key != StorageKey) return;
                if (value is "0" or "1") _expanded = value == "1";
            }
            catch (Microsoft.JSInterop.JSException) { }
        }
        if (_subscribed) StateHasChanged();
    }

    private void OnLocationChanged(object? _, Microsoft.AspNetCore.Components.Routing.LocationChangedEventArgs args)
    {
        ObserveTask(InvokeAsync(() =>
        {
            _manualCollapse = false;
            StateHasChanged();
        }), "OmniPanelMenuItem.Render");
    }

    /// <summary>True when this item's own <see cref="Path"/> matches the current route.</summary>
    public bool IsActiveSelf() => MatchesRoute(Match == NavLinkMatch.All);

    private bool MatchesRoute(bool exact)
    {
        if (string.IsNullOrWhiteSpace(Path)) return false;
        var current = new Uri(Nav.Uri);
        var baseUri = new Uri(Nav.BaseUri);
        if (!Uri.TryCreate(baseUri, Path, out var target) ||
            !current.Scheme.Equals(target.Scheme, StringComparison.OrdinalIgnoreCase) ||
            !current.Authority.Equals(target.Authority, StringComparison.OrdinalIgnoreCase)) return false;

        var path = current.AbsolutePath.TrimEnd('/');
        var prefix = target.AbsolutePath.TrimEnd('/');
        if (path.Equals(prefix, StringComparison.OrdinalIgnoreCase)) return true;
        return !exact && prefix.Length > 0 &&
            !prefix.Equals(baseUri.AbsolutePath.TrimEnd('/'), StringComparison.OrdinalIgnoreCase) &&
            path.StartsWith(prefix + "/", StringComparison.OrdinalIgnoreCase);
    }

    /// <summary>True when any descendant item matches the current route.</summary>
    public bool ContainsActiveDescendant()
        => _children.Any(c => c.IsActiveSelf() || c.ContainsActiveDescendant());

    private async Task ToggleExpanded()
    {
        // In the collapsed-trigger case, opening/closing is handled by the JS
        // flyout helper on hover; a click is left as a no-op (or a select on
        // mobile where hover doesn't apply — handled by :focus-within in CSS).
        if (Disabled || IsCollapsedTrigger || Filtering) return;

        var revision = ++_revision;
        _expanded = !EffectiveExpanded;
        _manualCollapse = !_expanded;
        var expanded = _expanded;
        var key = StorageKey;
        if (key is not null)
        {
            try { await CoreJS.InvokeVoidAsync("storageSet", key, expanded ? "1" : "0"); }
            catch (Microsoft.JSInterop.JSException) { }
        }
        if (_subscribed && revision == _revision && key == StorageKey)
            await ExpandedChanged.InvokeAsync(expanded);
    }

    private Task HandleClickAsync()
        => OnClick.HasDelegate ? OnClick.InvokeAsync() : Task.CompletedTask;

    private string WrapCss => CssBuilder.Default("omni-panel-menu-item-wrap")
        .AddClass("omni-expanded", EffectiveExpanded)
        .AddClass("omni-has-children", HasChildren)
        .AddClass("omni-in-trail", ContainsActiveDescendant() && !IsActiveSelf())
        .AddClass(Class)
        .Build();

    private string ItemCss => CssBuilder.Default("omni-panel-menu-item")
        .AddClass("omni-active", IsActiveSelf())
        .AddClass("omni-in-trail", !IsActiveSelf() && ContainsActiveDescendant())
        .Build();

    private string CountCss => CssBuilder.Default("omni-panel-menu-count")
        .AddClass($"omni-meta-{CountKind.ToString().ToLowerInvariant()}", CountKind != MenuMetaKind.Neutral)
        .Build();

    /// <summary>True when every direct child item lacks an icon — the children
    /// container can then drop its reserved icon column and reclaim the space
    /// for labels. Matches the design's `.no-icons` modifier.</summary>
    private bool AllChildrenLackIcons
        => _children.Count > 0 && _children.All(c => string.IsNullOrEmpty(c.Icon));

    private string ChildrenCss => CssBuilder.Default("omni-panel-menu-children")
        .AddClass("omni-no-icons", AllChildrenLackIcons)
        .Build();

    private string FlyoutBodyCss => CssBuilder.Default("omni-panel-menu-flyout-body")
        .AddClass("omni-no-icons", AllChildrenLackIcons)
        .Build();

    /// <summary>Value used by the collapsed-mode badge (data-badge ::before).</summary>
    private string? BadgeAttr
    {
        get
        {
            if (!IsCollapsed) return null;
            if (Count.HasValue) return Count.Value > 99 ? "99+" : Count.Value.ToString();
            if (!string.IsNullOrEmpty(CountText)) return CountText;
            return null;
        }
    }

    public void Dispose()
    {
        if (_subscribed)
        {
            Nav.LocationChanged -= OnLocationChanged;
            _subscribed = false;
        }
        ParentItem?.UnregisterChild(this);
    }
}
