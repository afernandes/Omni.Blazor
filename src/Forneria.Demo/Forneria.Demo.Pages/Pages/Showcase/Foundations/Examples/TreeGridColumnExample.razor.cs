using Omni.Blazor.Models;

namespace Forneria.Demo.Pages.Pages.Showcase.Foundations.Examples;

public partial class TreeGridColumnExample
{
    private static readonly string[] Roots = ["Brasil"];
    private static IEnumerable<string> Branches(string item) => item == "Brasil" ? ["Recife", "Manaus"] : [];
}
