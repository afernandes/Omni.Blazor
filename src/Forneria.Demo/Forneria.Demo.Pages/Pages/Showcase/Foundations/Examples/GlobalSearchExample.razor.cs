using Omni.Blazor.Models;

namespace Forneria.Demo.Pages.Pages.Showcase.Foundations.Examples;

public partial class GlobalSearchExample
{
    private static readonly GlobalSearchResult[] Destinations =
    [
        new("shortcuts", "Atalhos de teclado") { Icon = "keyboard", Url = "showcase/hotkeys" },
        new("steps", "Etapas do pedido") { Icon = "list", Url = "showcase/stepper" },
        new("exit", "Aviso de saída") { Icon = "alert-triangle", Url = "showcase/exit-prompt" }
    ];

    private string? _query;
    private string _status = "";
    private void SearchQueryChanged(string? query) => _query = query;
    private void DestinationSelected(GlobalSearchResult result) => _status = result.Title;
}
