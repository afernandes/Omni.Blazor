using Microsoft.AspNetCore.Components.Web;
using Microsoft.JSInterop;

namespace Omni.Blazor.Components;

public partial class OmniPopover
{
    private async Task CloseFromKeyboardAsync()
    {
        if (!_open) return;
        try { await JS.InvokeVoidAsync("restorePopoverTrigger", _wrapRef); }
        catch (JSDisconnectedException) { }
        await CloseAsync();
    }

    // The trigger may receive Escape before the global JS registration completes.
    private Task HandleTriggerKeyAsync(KeyboardEventArgs args) =>
        _open && args.Key == "Escape" ? CloseAsync() : Task.CompletedTask;
}
