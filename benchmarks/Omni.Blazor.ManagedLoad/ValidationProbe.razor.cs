using Microsoft.AspNetCore.Components;

namespace Forneria.Demo.Pages.ManagedLoad;

public partial class ValidationProbe
{
    [Parameter, EditorRequired] public Func<Task<int>> Check { get; set; } = default!;
    private int _errors, _pass;

    private async Task ValidateAsync()
    {
        _errors = await Check();
        _pass++;
    }
}
