using Omni.Blazor.Models;

namespace Forneria.Demo.Pages.Pages.Showcase.Foundations.Examples;

public partial class TreeExample
{
    private static readonly string[] Cities = ["Recife", "Curitiba", "Manaus", "Belém", "Fortaleza"];
    private object? _node;
    private void NodeChanged(object? value) => _node = value;
}
