using Omni.Blazor.Components;
using Omni.Blazor.Models;

namespace Forneria.Demo.Pages.Pages.Showcase.Foundations.Examples;

public partial class BreadcrumbExample
{
    private static readonly OmniBreadcrumb.Item[] Trail =
        [new("Catálogo", "showcase"), new("Componentes", "showcase/playground"), new("Detalhes")];
}
