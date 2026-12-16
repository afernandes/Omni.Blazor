namespace Forneria.Demo.Pages.Pages.Cardapio;

internal sealed record Flavor(string Id, string Name, string Group, string Ing, string Tag,
                      Dictionary<string, decimal> PriceBySize);
