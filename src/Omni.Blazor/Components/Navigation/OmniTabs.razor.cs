using Microsoft.AspNetCore.Components;
using Microsoft.JSInterop;
using Omni.Blazor.Utilities;

namespace Omni.Blazor.Components;

public partial class OmniTabs
{
    /// <summary>Zero-based index of the active tab. Two-way bindable via <c>@bind-ActiveIndex</c>.
    /// Default <c>-1</c> — uncontrolled: the first registered tab becomes active, unchanged from
    /// before this parameter existed.</summary>
    [Parameter] public int ActiveIndex { get; set; } = -1;

    /// <summary>Raised when the active tab changes (click or a controlled <see cref="ActiveIndex"/>
    /// update), carrying the new zero-based index.</summary>
    [Parameter] public EventCallback<int> ActiveIndexChanged { get; set; }

    /// <summary>Keep all tab panels mounted, including inactive ones, to preserve child state. Defaults to false.</summary>
    [Parameter] public bool KeepAlive { get; set; }

    private ElementReference _bar;
    private bool _interactive;

    protected override async Task OnAfterRenderAsync(bool firstRender)
    {
        if (!firstRender) return;
        _interactive = true;
        await NavigationJS.InvokeVoidAsync("attachTabs", _bar);
    }

    public async ValueTask DisposeAsync()
    {
        if (!_interactive) return;
        _interactive = false;
        try
        {
            await NavigationJS.InvokeVoidAsync("detachTabs", _bar);
        }
        catch (JSDisconnectedException) { }
        catch (ObjectDisposedException) { }
    }

    private readonly List<OmniTabItem> _tabs = new();
    private OmniTabItem? _active;

    private string RootCss => CssBuilder.Default("omni-tabs")
        .AddClass(Class)
        .Build();

    private static string TabCss(bool active) => CssBuilder.Default("omni-tab")
        .AddClass("omni-active", active)
        .Build();

    private static string TabId(OmniTabItem tab) => $"{tab.Id}-tab";

    private static string PanelId(OmniTabItem tab) => $"{tab.Id}-panel";

    protected override void OnParametersSet()
    {
        if (ActiveIndex >= 0 && ActiveIndex < _tabs.Count)
        {
            _active = _tabs[ActiveIndex];
        }
    }

    internal void RefreshHeader() => StateHasChanged();

    internal void Register(OmniTabItem tab)
    {
        if (_tabs.Contains(tab)) return;
        _tabs.Add(tab);
        if (ActiveIndex >= 0 && ActiveIndex < _tabs.Count)
        {
            _active = _tabs[ActiveIndex];
        }
        else
        {
            _active ??= tab;
        }
        StateHasChanged();
    }

    internal void Unregister(OmniTabItem tab)
    {
        var index = _tabs.IndexOf(tab);
        if (index < 0) return;
        _tabs.RemoveAt(index);
        if (_active == tab)
        {
            _active = _tabs.Count == 0 ? null : _tabs[Math.Min(index, _tabs.Count - 1)];
        }
        StateHasChanged();
    }

    internal bool IsActive(OmniTabItem tab) => _active == tab;

    private async Task ActivateAsync(OmniTabItem tab)
    {
        if (_active == tab || !_tabs.Contains(tab)) return;
        _active = tab;
        StateHasChanged();
        if (ActiveIndexChanged.HasDelegate) await ActiveIndexChanged.InvokeAsync(_tabs.IndexOf(tab));
    }
}
