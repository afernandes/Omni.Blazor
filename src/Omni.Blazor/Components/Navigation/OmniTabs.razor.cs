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

    /// <summary>Asynchronous close guard. Return false to retain the tab and its state.</summary>
    [Parameter] public Func<OmniTabItem, CancellationToken, Task<bool>>? CanCloseAsync { get; set; }

    /// <summary>Raised after removal. Remove the corresponding keyed declaration from dynamic collections.</summary>
    [Parameter] public EventCallback<OmniTabItem> OnClosed { get; set; }

    /// <summary>Allow moving unpinned tabs by drag or Ctrl+Shift+Left/Right.</summary>
    [Parameter] public bool Reorderable { get; set; }

    /// <summary>Reports the original and final display indexes after a move.</summary>
    [Parameter] public EventCallback<(int From, int To)> OnReordered { get; set; }

    private CancellationTokenSource? _closing;
    private OmniTabItem? _pending;
    private DotNetObjectReference<OmniTabs>? _reference;
    private bool _disposed;
    private ElementReference _bar;
    private bool _interactive;

    protected override async Task OnAfterRenderAsync(bool firstRender)
    {
        if (_disposed || (!firstRender && Reorderable == (_reference is not null))) return;
        if (_interactive) await NavigationJS.InvokeVoidAsync("detachTabs", _bar);
        if (_disposed) return;
        _reference?.Dispose();
        _reference = Reorderable ? DotNetObjectReference.Create(this) : null;
        _interactive = true;
        if (_reference is null) await NavigationJS.InvokeVoidAsync("attachTabs", _bar);
        else await NavigationJS.InvokeVoidAsync("attachTabs", _bar, _reference);
    }

    public async ValueTask DisposeAsync()
    {
        _disposed = true;
        _closing?.Cancel();
        _reference?.Dispose();
        _reference = null;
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

    private int PinnedCount => _tabs.TakeWhile(tab => tab.Pinned).Count();

    internal void RefreshHeader(OmniTabItem tab, bool pinChanged)
    {
        if (pinChanged && _tabs.Remove(tab))
        {
            _tabs.Insert(PinnedCount, tab);
            if (ActiveIndex >= 0 && ActiveIndex < _tabs.Count) _active = _tabs[ActiveIndex];
        }
        StateHasChanged();
    }

    internal void Register(OmniTabItem tab)
    {
        if (_tabs.Contains(tab)) return;
        if (tab.Pinned) _tabs.Insert(PinnedCount, tab);
        else _tabs.Add(tab);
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
        if (_pending == tab) _closing?.Cancel();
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

    private int SelectedIndex => _active is null ? -1 : _tabs.IndexOf(_active);

    /// <summary>Close an eligible tab by display index, honoring the close guard.</summary>
    public Task CloseAsync(int index) => (uint)index < (uint)_tabs.Count
        ? CloseTabAsync(_tabs[index]) : Task.CompletedTask;

    private async Task CloseTabAsync(OmniTabItem tab)
    {
        if (_disposed || _closing is not null || !tab.Closable || tab.Pinned || !_tabs.Contains(tab)) return;
        using var request = new CancellationTokenSource();
        _closing = request;
        _pending = tab;
        try
        {
            if (CanCloseAsync is not null && !await CanCloseAsync(tab, request.Token)) return;
            if (request.IsCancellationRequested || !tab.Closable || tab.Pinned || !_tabs.Contains(tab)) return;
            var previous = SelectedIndex;
            var wasActive = tab == _active;
            _pending = null;
            Unregister(tab);
            if (wasActive || previous != SelectedIndex) await ActiveIndexChanged.InvokeAsync(SelectedIndex);
            if (!_disposed) await OnClosed.InvokeAsync(tab);
        }
        catch (OperationCanceledException) when (request.IsCancellationRequested) { }
        finally
        {
            _pending = null;
            _closing = null;
        }
    }

    /// <summary>Move an unpinned tab by stable header identity, preserving the active panel.</summary>
    [JSInvokable]
    public async Task MoveTabAsync(string sourceId, string targetId)
    {
        if (_disposed || !Reorderable || _closing is not null) return;
        var from = _tabs.FindIndex(tab => !tab.Pinned && TabId(tab) == sourceId);
        var to = _tabs.FindIndex(tab => !tab.Pinned && TabId(tab) == targetId);
        if (from < 0 || to < 0 || from == to) return;
        var previous = SelectedIndex;
        var tab = _tabs[from];
        _tabs.RemoveAt(from);
        _tabs.Insert(to, tab);
        StateHasChanged();
        if (previous != SelectedIndex) await ActiveIndexChanged.InvokeAsync(SelectedIndex);
        if (!_disposed) await OnReordered.InvokeAsync((from, to));
    }

    private string? Shortcuts(OmniTabItem tab)
    {
        if (tab.Pinned) return null;
        const string move = "Control+Shift+ArrowLeft Control+Shift+ArrowRight";
        return Reorderable ? (tab.Closable ? "Delete " + move : move) : tab.Closable ? "Delete" : null;
    }
}
