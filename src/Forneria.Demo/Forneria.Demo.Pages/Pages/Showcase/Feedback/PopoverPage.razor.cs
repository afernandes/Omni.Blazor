using Microsoft.AspNetCore.Components.Web;

namespace Forneria.Demo.Pages.Pages.Showcase.Feedback;

public partial class PopoverPage
{
    private string? newName;
    private bool _instructions;

    private void ToggleInstructions(MouseEventArgs args) => _instructions = !_instructions;
}
