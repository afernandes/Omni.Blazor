namespace Forneria.Demo.Pages.Pages.Cardapio;

internal sealed record CartItem(string Key, string Display, string Detail, string? Obs, decimal UnitCents,
                        int Qty);
