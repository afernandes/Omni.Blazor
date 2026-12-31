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

    /// <summary>Show a keyboard accessible list of open tabs alongside the scrollable tab bar.</summary>
    [Parameter] public bool ShowTabList { get; set; }

    /// <summary>Accessible label for the open tabs list trigger.</summary>
    [Parameter] public string? TabListLabel { get; set; }

    /// <summary>Optional list command label to close eligible tabs other than the active one.</summary>
    [Parameter] public string? CloseOthersText { get; set; }

    /// <summary>Optional list command label to close eligible tabs following the active one in display order.</summary>
    [Parameter] public string? CloseFollowingText { get; set; }

    private bool _listOpen;
    private bool _focusSelection;
    private CancellationTokenSource? _closing;
    private OmniTabItem? _pending;
    private DotNetObjectReference<OmniTabs>? _reference;
    private bool _disposed;
    private ElementReference _bar;
    private bool _interactive;

    protected override async Task OnAfterRenderAsync(bool firstRender)
    {
        if (_focusSelection && !_disposed)
        {
            _focusSelection = false;
            await NavigationJS.InvokeVoidAsync("focusSelectedTab", _bar);
        }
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
    private bool _closingGroup;

    private void SetActive(OmniTabItem? tab)
    {
        if (_active == tab) return;
        _active = tab;
        if (_closingGroup && _pending is not null) _closing?.Cancel();
    }

    private string RootCss => CssBuilder.Default("omni-tabs")
        .AddClass("omni-tabs-with-list", ShowTabList)
        .AddClass(Class)
        .Build();

    private static string TabCss(bool active) => CssBuilder.Default("omni-tab")
        .AddClass("omni-active", active)
        .Build();

    private static string TabId(OmniTabItem tab) => $"{tab.Id}-tab";

    private static string PanelId(OmniTabItem tab) => $"{tab.Id}-panel";

    protected override void OnInitialized()
    {
        RegisterParameter<bool>(nameof(ShowTabList))
            .WithParameter(() => ShowTabList)
            .WithChangeHandler(change =>
            {
                if (!change.Value) _listOpen = false;
            })
            .Attach();
    }

    protected override void OnParametersSet()
    {
        if (ActiveIndex >= 0 && ActiveIndex < _tabs.Count)
        {
            SetActive(_tabs[ActiveIndex]);
        }
    }

    private int PinnedCount => _tabs.TakeWhile(tab => tab.Pinned).Count();

    internal void RefreshHeader(OmniTabItem tab, bool pinChanged)
    {
        if (pinChanged && _tabs.Remove(tab))
        {
            _tabs.Insert(PinnedCount, tab);
            if (ActiveIndex >= 0 && ActiveIndex < _tabs.Count) SetActive(_tabs[ActiveIndex]);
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
            SetActive(_tabs[ActiveIndex]);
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
        if (_tabs.Count == 0) _listOpen = false;
        if (_active == tab)
        {
            SetActive(_tabs.Count == 0 ? null : _tabs[Math.Min(index, _tabs.Count - 1)]);
        }
        StateHasChanged();
    }

    internal bool IsActive(OmniTabItem tab) => _active == tab;

    private async Task ActivateAsync(OmniTabItem tab)
    {
        if (_disposed || _active == tab || !_tabs.Contains(tab)) return;
        SetActive(tab);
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

    private async Task SelectFromListAsync(OmniTabItem tab)
    {
        if (_disposed || !_tabs.Contains(tab)) return;
        _listOpen = false;
        _focusSelection = true;
        await ActivateAsync(tab);
    }

    private IEnumerable<OmniTabItem> ClosingCandidates(bool following)
    {
        if (_active is null) return [];
        var start = following ? SelectedIndex + 1 : 0;
        return _tabs.Skip(start).Where(tab => tab != _active && tab.Closable && !tab.Pinned);
    }

    /// <summary>Close other eligible tabs in order, stopping at a veto or a change of active tab.</summary>
    public Task CloseOthersAsync() => CloseGroupAsync(false);

    /// <summary>Close eligible tabs after the active tab in display order, stopping at a veto.</summary>
    public Task CloseFollowingAsync() => CloseGroupAsync(true);

    private async Task CloseGroupAsync(bool following)
    {
        if (_disposed || _closing is not null || _active is null) return;
        var active = _active;
        _listOpen = false;
        _focusSelection = true;
        StateHasChanged();
        foreach (var tab in ClosingCandidates(following).ToArray())
        {
            if (_disposed || _active != active) break;
            if (!_tabs.Contains(tab) || !tab.Closable || tab.Pinned) continue;
            _closingGroup = true;
            try
            {
                await CloseTabAsync(tab);
            }
            finally
            {
                _closingGroup = false;
            }
            if (_tabs.Contains(tab)) break;
        }
    }
}
