using Omni.Blazor.Components;

namespace Forneria.Demo.Pages.Pages.Showcase.Navigation;

public partial class BreadcrumbPage
{
    private static readonly OmniBreadcrumb.Item[] Trail =
    [
        new("Catálogo", "showcase/tabs"),
        new("Menus", "showcase/panel-menu"),
        new("Ações", "showcase/context-menu"),
        new("Navegação atual")
    ];
}
