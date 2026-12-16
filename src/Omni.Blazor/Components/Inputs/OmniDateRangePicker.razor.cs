using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;

namespace Omni.Blazor.Components;

public partial class OmniDateRangePicker
{
    private Task HandlePopupKeyAsync(KeyboardEventArgs args) =>
        _open && args.Key == "Escape" ? CloseAndFocusAsync() : Task.CompletedTask;

    private ElementReference _trigger;

    private async Task CloseAndFocusAsync()
    {
        await CloseAsync();
        if (_open || Disabled) return;
        try { await _trigger.FocusAsync(preventScroll: true); }
        catch (Microsoft.JSInterop.JSDisconnectedException) { }
    }
}
