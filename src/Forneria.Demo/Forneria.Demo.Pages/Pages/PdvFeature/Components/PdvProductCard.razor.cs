using Microsoft.AspNetCore.Components;

namespace Forneria.Demo.Pages.Pages.PdvFeature.Components;

public partial class PdvProductCard
{
    [Parameter, EditorRequired] public Product Product { get; set; } = default!;
    [Parameter] public EventCallback OnPick { get; set; }

    private static readonly System.Globalization.CultureInfo _ptBr = new("pt-BR");
}
