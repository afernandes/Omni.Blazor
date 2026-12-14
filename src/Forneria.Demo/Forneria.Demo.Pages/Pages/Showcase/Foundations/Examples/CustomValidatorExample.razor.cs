using Omni.Blazor.Components;
using Omni.Blazor.Models;

namespace Forneria.Demo.Pages.Pages.Showcase.Foundations.Examples;

public partial class CustomValidatorExample
{
    private readonly PlaygroundContact _contact = new();
    private OmniForm<PlaygroundContact>? _form;
    private static bool AcceptCode(string? value) => value?.StartsWith("OM-", StringComparison.Ordinal) == true;
}
