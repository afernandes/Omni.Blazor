using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;

namespace Omni.Blazor.Components;

public partial class OmniDatePicker<TValue>
{
    private ElementReference _dateInput;
    private bool _restoringInputFocus;

    private void HandleInputFocus()
    {
        // The focus event can arrive after the interop call completes on Blazor Server.
        if (_restoringInputFocus)
        {
            _restoringInputFocus = false;
            return;
        }

        Open();
    }

    private async Task HandleDialogKeyAsync(KeyboardEventArgs args)
    {
        if (!_open || args.Key != "Escape") return;

        await CloseAndFocusAsync();
    }

    private async Task CloseAndFocusAsync()
    {
        await CloseAsync();
        if (_open || Disabled || Inline) return;
        _restoringInputFocus = true;
        try
        {
            await _dateInput.FocusAsync(preventScroll: true);
        }
        catch (Microsoft.JSInterop.JSDisconnectedException)
        {
            _restoringInputFocus = false;
        }
    }

    private Task HandlePopupKeyAsync(KeyboardEventArgs args) => args.Key switch
    {
        "Escape" when _open => CloseAsync(),
        "ArrowDown" when !_open => OpenAsync(),
        _ => Task.CompletedTask
    };
}
