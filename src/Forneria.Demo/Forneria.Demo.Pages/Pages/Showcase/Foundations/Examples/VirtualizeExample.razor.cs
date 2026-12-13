using Omni.Blazor.Components;
using Omni.Blazor.Models;

namespace Forneria.Demo.Pages.Pages.Showcase.Foundations.Examples;

public partial class VirtualizeExample
{
    private static readonly string[] Products =
        Enumerable.Range(1, 1000).Select(index => $"Produto {index:0000}").ToArray();
}
