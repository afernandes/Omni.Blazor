using Omni.Blazor.Components;
using Omni.Blazor.Models;

namespace Forneria.Demo.Pages.Pages.Showcase.Foundations.Examples;

public partial class SegmentedControlExample
{
    private static readonly OmniSegmentedControl<string>.Item[] Periods =
        [new("Dia", "Dia"), new("Semana", "Semana"), new("Mês", "Mês")];
    private string _period = "Dia";
}
