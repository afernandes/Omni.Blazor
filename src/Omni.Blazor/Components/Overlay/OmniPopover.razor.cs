using Microsoft.AspNetCore.Components.Web;

namespace Omni.Blazor.Components;

public partial class OmniPopover
{
    // The trigger may receive Escape before the global JS registration completes.
    private Task HandleTriggerKeyAsync(KeyboardEventArgs args) =>
        _open && args.Key == "Escape" ? CloseAsync() : Task.CompletedTask;
}
