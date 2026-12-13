using Omni.Blazor.Models;

namespace Forneria.Demo.Pages.Pages.Showcase.Foundations.Examples;

public partial class MultiSelectExample
{
    private static readonly string[] Cities = ["Recife", "Curitiba", "Manaus", "Belém", "Fortaleza"];
    private IEnumerable<string> SelectedCities { get; set; } = [];
    private void CitiesChanged(IEnumerable<string>? values) => SelectedCities = values ?? [];
}
