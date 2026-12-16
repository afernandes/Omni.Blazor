using Microsoft.AspNetCore.Components.Web;
using Microsoft.JSInterop;

namespace Omni.Blazor.Components;

public partial class OmniPopover
{
    internal string PanelId => $"{_id}-panel";

    private bool _closingFromKeyboard;

    private Task HandlePanelKeyAsync(KeyboardEventArgs args) =>
        args.Key == "Escape" ? CloseFromKeyboardAsync() : Task.CompletedTask;

    private async Task CloseFromKeyboardAsync()
    {
        // Both the local handler and the global registration may see the same key.
        if (!_open || _closingFromKeyboard) return;
        _closingFromKeyboard = true;
        try
        {
            try { await JS.InvokeVoidAsync("restorePopoverTrigger", _wrapRef); }
            catch (JSDisconnectedException) { }
            await CloseAsync();
        }
        finally
        {
            _closingFromKeyboard = false;
        }
    }

    // The trigger may receive Escape before the global JS registration completes.
    private Task HandleTriggerKeyAsync(KeyboardEventArgs args) =>
        _open && args.Key == "Escape" ? CloseAsync() : Task.CompletedTask;
}
