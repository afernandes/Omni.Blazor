using Microsoft.AspNetCore.Components;

namespace Forneria.Demo.Pages.Pages.Showcase.Foundations.Examples;

public partial class ExitPromptExample
{
    [Inject] private NavigationManager Navigation { get; set; } = default!;
    private bool _modified;
    private void ToggleModified() => _modified = !_modified;
    private void GoToSteps() => Navigation.NavigateTo("showcase/stepper");
}
