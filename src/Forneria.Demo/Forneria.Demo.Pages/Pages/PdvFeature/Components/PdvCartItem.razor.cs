using Microsoft.AspNetCore.Components;

namespace Forneria.Demo.Pages.Pages.PdvFeature.Components;

public partial class PdvCartItem
{
    [Parameter, EditorRequired] public CartItem Item { get; set; } = default!;

    private decimal LineTotal => Item.UnitPrice * Item.Qty;
    private static readonly System.Globalization.CultureInfo _ptBr = new("pt-BR");
}
