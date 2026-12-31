using Microsoft.AspNetCore.Components;
using Microsoft.JSInterop;
using Omni.Blazor.Services;

namespace Omni.Blazor.Components;

public partial class OmniContextMenuHost
{
    private ElementReference _root;
    private DotNetObjectReference<OmniContextMenuHost>? _self;
    private bool _wasOpen;
    private int _positionedRevision = -1;
    private int _disposeState;
    private readonly Stack<(IReadOnlyList<ContextMenuItem> Items, string? Label, int Index)> _parents = new();
    private IReadOnlyList<ContextMenuItem>? _current;
    private string? _label;
    private int _level;
    private int? _focusIndex;

    protected override void OnInitialized()
    {
        base.OnInitialized();
        Menu.OnChange += Refresh;
        _self = DotNetObjectReference.Create(this);
    }

    protected override async Task OnAfterRenderAsync(bool firstRender)
    {
        if (Volatile.Read(ref _disposeState) != 0) return;
        if (Menu.IsOpen && Menu.Revision != _positionedRevision && _self is not null)
        {
            _wasOpen = true;
            _positionedRevision = Menu.Revision;
            await Interop.OpenAsync(
                Menu.Id,
                _root,
                Menu.X,
                Menu.Y,
                Menu.PositionMode,
                Menu.AlignEnd,
                _self);
        }
        else if (Menu.IsOpen && _focusIndex is int index)
        {
            _focusIndex = null;
            await Interop.FocusLevelAsync(Menu.Id, Menu.Revision, _level, index);
        }
        else if (!Menu.IsOpen && _wasOpen)
        {
            _wasOpen = false;
            await Interop.CloseAsync(Menu.Id, Menu.RestoreFocusOnClose);
        }
    }

    [JSInvokable]
    public void OnClickOutside() => OnDismiss(_positionedRevision, restoreFocus: false);

    [JSInvokable]
    public void OnTab() => OnDismiss(_positionedRevision, restoreFocus: false);

    [JSInvokable]
    public void OnEsc() => OnDismiss(_positionedRevision, restoreFocus: true);

    [JSInvokable]
    public void OnDismiss(int revision, bool restoreFocus)
    {
        if (IsCurrent(revision)) Menu.Close(restoreFocus);
    }

    private bool IsCurrent(int revision) =>
        Volatile.Read(ref _disposeState) == 0 && Menu.IsOpen && Menu.Revision == revision;

    private void Refresh()
    {
        if (Volatile.Read(ref _disposeState) != 0) return;
        ObserveTask(InvokeAsync(() =>
        {
            _parents.Clear();
            _current = null;
            _focusIndex = null;
            _label = null;
            _level++;
            StateHasChanged();
        }), "OmniContextMenuHost.Refresh");
    }

    private void Back(int revision, int level)
    {
        if (!IsCurrent(revision) || level != _level || !_parents.TryPop(out var parent)) return;
        _current = parent.Items;
        _label = parent.Label;
        _focusIndex = parent.Index;
        _level++;
    }

    private async Task ActivateAsync(ContextMenuItem item, int revision, int level)
    {
        if (!IsCurrent(revision) || level != _level || item.Disabled || item.IsSeparator) return;
        if (item.Children is { Count: > 0 } children)
        {
            var items = _current ?? Menu.Items;
            var index = items.Where(command => !command.IsSeparator).TakeWhile(command => command != item).Count();
            _parents.Push((items, _label, index));
            _current = children.ToArray();
            _label = item.Text;
            _focusIndex = -1;
            _level++;
            return;
        }

        Menu.Close(restoreFocus: true);
        if (item.OnClick is not null) await item.OnClick();
    }

    public async ValueTask DisposeAsync()
    {
        if (Interlocked.Exchange(ref _disposeState, 1) != 0) return;
        Menu.OnChange -= Refresh;
        try
        {
            if (_wasOpen)
                await Interop.CloseAsync(Menu.Id, restoreFocus: false);
        }
        catch { /* circuit already gone */ }
        finally
        {
            Interlocked.Exchange(ref _self, null)?.Dispose();
        }
    }
}
