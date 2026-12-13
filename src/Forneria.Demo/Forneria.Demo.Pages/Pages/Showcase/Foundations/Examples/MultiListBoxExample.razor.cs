using Omni.Blazor.Models;

namespace Forneria.Demo.Pages.Pages.Showcase.Foundations.Examples;

public partial class MultiListBoxExample
{
    private static readonly string[] Cities = ["Recife", "Curitiba", "Manaus", "Belém", "Fortaleza"];
    private IEnumerable<string> Selection { get; set; } = [];
}
