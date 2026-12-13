using Omni.Blazor.Models;

namespace Forneria.Demo.Pages.Pages.Showcase.Foundations.Examples;

public partial class TreeGridExample
{
    private static readonly string[] Cities = ["Recife", "Curitiba", "Manaus", "Belém", "Fortaleza"];
    private static readonly string[] Roots = ["Brasil"];
    private static IEnumerable<string> Branches(string item) => item == "Brasil" ? Cities : [];
    private string? _region;
    private void RegionChanged(string? value) => _region = value;
}
