using Forneria.Demo.Pages.Pages.PdvFeature;

namespace Forneria.Demo.Pages.Pages;

public partial class Pdv
{
    private const string DemoOnly = "Indisponível na demonstração";
    private static readonly System.Globalization.CultureInfo _ptBr = new("pt-BR");

    private string? _query;

    private void SelectMode(OrderMode mode)
    {
        if (Order.Mode != mode)
            Order.SetMode(mode);
    }

    // Mode icons — 5 modos exibidos como icon buttons compactos
    private static readonly (OrderMode Mode, string Label, string Icon)[] _modeIcons =
    {
        new(OrderMode.Balcao,   "Balcão",   "package"),
        new(OrderMode.Delivery, "Delivery", "truck"),
        new(OrderMode.Retirada, "Retirada", "shopping-cart"),
        new(OrderMode.Mesa,     "Mesa",     "grid"),
        new(OrderMode.Comanda,  "Comanda",  "file-text"),
    };

    protected override void OnInitialized()
    {
        Order.OnChange += StateHasChanged;
        // Pré-popular com cenário Anthropic mock: pizza G meio-a-meio
        // (Calabresa / Quatro Queijos) em modo Delivery — para a tela demo
        // abrir já fiel ao screenshot.
        if (Order.Cart.Count == 0)
        {
            var halves = new[]
            {
                new PizzaHalf("Calabresa",      "Calabresa fatiada, muçarela, cebola, orégano"),
                new PizzaHalf("Quatro Queijos", "Muçarela, provolone, gorgonzola, parmesão"),
            };
            Order.AddComposite(
                productId: "pg-meio",
                name: "Grande",
                unitPrice: 68.00m,
                halves: halves,
                qty: 1);

            Order.SetCustomer(PdvMockData.Customers.First(c => c.Id == "c1"));
            Order.LoyaltyCode = "BEM-VINDO15";

            Order.SetMode(OrderMode.Delivery);
            Order.ModeDetails.Hood = PdvMockData.Hoods.First(h => h.Name == "Vila Madalena");
            Order.ModeDetails.ZipCode = "";
            Order.ModeDetails.Address = "R. das Laranjeiras, 412 — Centro";
            Order.NotifyModeDetailsChanged();
        }
    }
    public void Dispose() => Order.OnChange -= StateHasChanged;

    private static string ProductTag(string productId)
    {
        // IDs sintéticos para itens compostos do PDV (pizza meio-a-meio etc.)
        if (productId.StartsWith("pg-meio") || productId == "pg-meio") return "PIZZA";

        var p = PdvMockData.Products.FirstOrDefault(x => x.Id == productId);
        if (p is null) return "";
        return p.Category switch
        {
            "burgers"    => "BURGER",
            "pizza-g"    => "G",
            "pizza-m"    => "M",
            "pizza-doce" => "DOCE",
            "bebidas"    => p.Name.Contains("Lata") || p.Name.Contains("350") ? "LATA" : "",
            "sobremesa"  => "DOCE",
            _            => "",
        };
    }

    private async Task HandleCheckout()
    {
        var lines = new List<string> { $"Itens: {Order.ItemCount}" };
        if (Order.Customer is { } c) lines.Add($"Cliente: {c.Name}");
        if (Order.Discount > 0)      lines.Add($"Desconto {Order.LoyaltyCode}: − {Order.Discount.ToString("C", _ptBr)}");
        lines.Add($"TOTAL: {Order.Total.ToString("C", _ptBr)}");

        var ok = await Dialog.Confirm(string.Join("\n", lines), "Finalizar pedido");
        if (ok == true)
        {
            Toast.Success($"Pedido finalizado — {Order.Total.ToString("C", _ptBr)}");
            Order.Clear();
        }
    }
}
