using Omni.Blazor.Components;
using Omni.Blazor.Models;

namespace Forneria.Demo.Pages.Pages.Showcase.Foundations.Examples;

public partial class CompareValidatorExample
{
    private readonly PlaygroundContact _contact = new();
    private OmniForm<PlaygroundContact>? _form;
    private string _reference = "Ana";
}
