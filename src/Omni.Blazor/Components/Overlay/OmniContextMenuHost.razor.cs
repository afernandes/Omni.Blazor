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
        ObserveTask(InvokeAsync(StateHasChanged), "OmniContextMenuHost.Refresh");
    }

    private async Task ActivateAsync(ContextMenuItem item, int revision)
    {
        if (!IsCurrent(revision) || item.Disabled || item.IsSeparator) return;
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
