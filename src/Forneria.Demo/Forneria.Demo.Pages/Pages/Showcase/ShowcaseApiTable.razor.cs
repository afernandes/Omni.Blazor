using Microsoft.AspNetCore.Components;

namespace Forneria.Demo.Pages.Pages.Showcase;

public partial class ShowcaseApiTable
{
    /// <summary>Group heading — e.g. "Parâmetros", "Eventos", "Slots", "Métodos".</summary>
    [Parameter] public string? Title { get; set; }

    /// <summary>Header of the first column. Default "Nome".</summary>
    [Parameter] public string NameHeader { get; set; } = "Nome";

    /// <summary>Whether to render the "Padrão" column. Disable for Events/Slots tables.</summary>
    [Parameter] public bool ShowDefault { get; set; } = true;

    /// <summary>The <c>ShowcaseApiRow</c> rows.</summary>
    [Parameter] public RenderFragment? ChildContent { get; set; }
}
