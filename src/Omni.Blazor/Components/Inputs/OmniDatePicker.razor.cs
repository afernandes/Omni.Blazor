using Microsoft.AspNetCore.Components.Web;

namespace Omni.Blazor.Components;

public partial class OmniDatePicker<TValue>
{
    private Task HandlePopupKeyAsync(KeyboardEventArgs args) =>
        _open && args.Key == "Escape" ? CloseAsync() : Task.CompletedTask;
}
