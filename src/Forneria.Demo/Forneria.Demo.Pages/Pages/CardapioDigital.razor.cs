using System.Globalization;
using Forneria.Demo.Pages.Pages.Cardapio;
using Microsoft.AspNetCore.Components;
using Omni.Blazor.Components;

namespace Forneria.Demo.Pages.Pages;

public partial class CardapioDigital
{
    private OmniButton? _cartButton;
    private ElementReference _cartHeading;
    private bool _moveCartFocus;

    private void GoCart()
    {
        _screen = Screen.Cart;
        _moveCartFocus = true;
    }

    private void GoHome()
    {
        _screen = Screen.Home;
        _moveCartFocus = CartItemCount > 0;
    }

    protected override async Task OnAfterRenderAsync(bool firstRender)
    {
        if (!_moveCartFocus)
            return;

        _moveCartFocus = false;
        if (_screen == Screen.Cart)
            await _cartHeading.FocusAsync();
        else if (_screen == Screen.Home && _cartButton is not null)
            await _cartButton.Element.FocusAsync();
    }

    private enum Screen { Home, Sizes, Flavors, Preview, Cart }
    private Screen _screen = Screen.Home;

    // ─── Static data (adaptado de pizza-data.jsx) ──────────────────
    private static readonly PizzaSize[] _sizes =
    {
        new("g", "Pizza Grande", "40cm · 8 fatias", 2, 5900),
        new("b", "Pizza Broto",  "25cm · 4 fatias", 2, 3900),
    };

    private static readonly Flavor[] _flavors =
    {
        new("cal", "Calabresa",          "Tradicionais", "Calabresa fatiada, muçarela, cebola, orégano", "",    new(){ ["g"]=5900, ["b"]=3900 }),
        new("mar", "Margherita",         "Tradicionais", "Molho, muçarela, tomate fresco, manjericão",   "veg", new(){ ["g"]=6400, ["b"]=4400 }),
        new("4q",  "4 Queijos",          "Especiais",    "Muçarela, gorgonzola, parmesão, catupiry",     "veg", new(){ ["g"]=7400, ["b"]=5200 }),
        new("fc",  "Frango c/ Catupiry", "Tradicionais", "Frango desfiado, catupiry, orégano",           "",    new(){ ["g"]=6900, ["b"]=4800 }),
        new("por", "Portuguesa",         "Tradicionais", "Presunto, ovos, cebola, azeitona, muçarela",   "",    new(){ ["g"]=6900, ["b"]=4800 }),
        new("pep", "Pepperoni",          "Especiais",    "Pepperoni curado, muçarela, orégano",          "",    new(){ ["g"]=7400, ["b"]=5200 }),
        new("nap", "Napolitana",         "Tradicionais", "Tomate, muçarela, alho, manjericão, azeite",   "veg", new(){ ["g"]=6400, ["b"]=4400 }),
        new("atu", "Atum",               "Especiais",    "Atum, cebola, azeitona, muçarela",             "",    new(){ ["g"]=6400, ["b"]=4400 }),
        new("3qs", "3 Queijos Scala",    "Especiais",    "Muçarela, gorgonzola, parmesão gratinado",     "veg", new(){ ["g"]=7900, ["b"]=5500 }),
        new("bcr", "Bacon Crocante",     "Especiais",    "Bacon, cheddar, muçarela, orégano",            "",    new(){ ["g"]=6900, ["b"]=4800 }),
        new("fch", "Frango c/ Cheddar",  "Especiais",    "Frango, cheddar, cebola caramelizada",         "",    new(){ ["g"]=7200, ["b"]=5000 }),
        new("brb", "Brócolis c/ Bacon",  "Especiais",    "Brócolis, bacon, muçarela, alho",              "",    new(){ ["g"]=6700, ["b"]=4700 }),
    };

    private static readonly Borda[] _bordas =
    {
        new("no", "Sem borda",                  0),
        new("fi", "Fina",                       0),
        new("tr", "Tradicional",                0),
        new("ca", "Recheada com Catupiry",   1000),
        new("ch", "Recheada com Cheddar",    1000),
        new("cc", "Recheada com Cream Cheese", 1200),
    };

    private static readonly Drink[] _drinks =
    {
        new("d1", "Coca-Cola 2L",                 "Gelada, ideal para a pizza grande.", 1400),
        new("d2", "Suco Natural de Laranja 500ml","Espremido na hora, sem açúcar.",     1250),
        new("d3", "Heineken Long Neck 330ml",     "Long neck gelado.",                  1190),
        new("d4", "Água Mineral c/ Gás 500ml",    "Crystal com gás.",                   700),
    };

    private static readonly (string Id, string Name, string Emoji)[] _categories =
    {
        ("todos", "Todos", "🔥"),
        ("salgadas", "Pizzas", "🍕"),
        ("vegetarianas", "Vegetarianas", "🌱"),
        ("bebidas", "Bebidas", "🥤"),
    };

    // ─── Flow state ────────────────────────────────────────────────
    private string _activeCat = "todos";
    private PizzaSize? _selectedSize;
    private List<string> _selectedFlavors = new();
    private string _flavorFilter = "Todos";
    private string? _flavorQuery;
    private string? _query;
    private string? _initialFlavor;
    private Borda _selectedBorda = _bordas.First(b => b.Id == "tr");
    private string? _obs;

    // Cart
    private List<CartItem> _cart = new();
    private string? _coupon;
    private string _mode = "delivery";

    // ─── Helpers ───────────────────────────────────────────────────
    private static readonly CultureInfo _ptBr = new("pt-BR");
    private static string Brl(decimal cents) => $"R$ {(cents / 100m).ToString("N2", _ptBr)}";

    private decimal FlavorPrice(Flavor f) =>
        _selectedSize is null ? 0 : f.PriceBySize.GetValueOrDefault(_selectedSize.Id, 0);

    // Strategy: cobra o sabor mais caro (highest)
    private decimal CombinedFlavorsPrice =>
        _selectedSize is null || _selectedFlavors.Count == 0 ? 0 :
        _selectedFlavors
            .Select(id => _flavors.First(f => f.Id == id))
            .Max(f => f.PriceBySize.GetValueOrDefault(_selectedSize.Id, 0));

    private Flavor? PriorityFlavor =>
        _selectedSize is null || _selectedFlavors.Count == 0 ? null :
        _selectedFlavors
            .Select(id => _flavors.First(f => f.Id == id))
            .OrderByDescending(f => f.PriceBySize.GetValueOrDefault(_selectedSize.Id, 0))
            .First();

    private decimal CartSubtotal => _cart.Sum(i => i.UnitCents * i.Qty);
    private int CartItemCount => _cart.Sum(i => i.Qty);
    private decimal CartDelivery => _mode == "delivery" ? 800 : 0;
    private decimal CartDiscount =>
        CouponValid ? Math.Round(CartSubtotal * 0.10m, MidpointRounding.ToEven) : 0m;
    private bool CouponValid => string.Equals(_coupon?.Trim(), "PIZZA10", StringComparison.OrdinalIgnoreCase);
    private decimal CartTotal => CartSubtotal + CartDelivery - CartDiscount;

    // ─── Navigation ────────────────────────────────────────────────
    private static bool Matches(string text, string? query) =>
        string.IsNullOrWhiteSpace(query) || _ptBr.CompareInfo.IndexOf(text, query.Trim(),
            CompareOptions.IgnoreCase | CompareOptions.IgnoreNonSpace) >= 0;

    private bool ShowPizza(Flavor flavor) =>
        _activeCat != "bebidas" && (_activeCat != "vegetarianas" || flavor.Tag == "veg")
        && Matches($"Pizza {flavor.Name} {flavor.Ing}", _query);

    private bool ShowDrink(Drink drink) =>
        _activeCat is "todos" or "bebidas" && Matches($"Bebida {drink.Name} {drink.Desc}", _query);

    private void GoSizes(Flavor flavor)
    {
        _initialFlavor = flavor.Id;
        _selectedFlavors.Clear();
        _selectedSize = null;
        _flavorQuery = null;
        _flavorFilter = "Todos";
        _selectedBorda = _bordas.First(b => b.Id == "tr");
        _obs = null;
        _screen = Screen.Sizes;
    }

    private void GoFlavors(PizzaSize size)
    {
        _selectedSize = size;
        if (_initialFlavor is not null && _selectedFlavors.Count == 0)
            _selectedFlavors.Add(_initialFlavor);
        _screen = Screen.Flavors;
    }

    private void GoPreview() => _screen = Screen.Preview;

    private void Back()
    {
        _screen = _screen switch
        {
            Screen.Sizes => Screen.Home,
            Screen.Flavors => Screen.Sizes,
            Screen.Preview => Screen.Flavors,
            Screen.Cart => Screen.Home,
            _ => Screen.Home,
        };
    }

    // ─── Flavor selection ──────────────────────────────────────────
    private void ToggleFlavor(Flavor f)
    {
        if (_selectedFlavors.Contains(f.Id))
            _selectedFlavors.Remove(f.Id);
        else if (_selectedSize is not null && _selectedFlavors.Count < _selectedSize.MaxFlavors)
            _selectedFlavors.Add(f.Id);
    }

    private bool IsFlavorVisible(Flavor f)
    {
        if (_flavorFilter != "Todos"
            && f.Group != _flavorFilter
            && !(_flavorFilter == "Vegetarianos" && f.Tag == "veg"))
            return false;
        return Matches($"{f.Name} {f.Ing}", _flavorQuery);
    }

    // ─── Add to cart ───────────────────────────────────────────────
    private void AddPizzaToCart()
    {
        if (_selectedSize is null || _selectedFlavors.Count == 0) return;
        var flavorNames = string.Join(" + ",
            _selectedFlavors.Select(id => _flavors.First(f => f.Id == id).Name));

        var basePrice = CombinedFlavorsPrice;
        var bordaPrice = _selectedBorda.Cents;
        var total = basePrice + bordaPrice;

        var detail = $"{_selectedSize.Name} · {flavorNames}";
        if (_selectedBorda.Cents > 0)
            detail += $" · Borda {_selectedBorda.Name.Replace("Recheada com ", "")}";

        _cart.Add(new CartItem(
            Key: Guid.NewGuid().ToString("N"),
            Display: $"🍕 {_selectedSize.Name}",
            Detail: detail,
            Obs: string.IsNullOrWhiteSpace(_obs) ? null : _obs,
            UnitCents: total,
            Qty: 1));
        GoCart();
    }

    private void AddDrinkToCart(Drink d)
    {
        var existing = _cart.FirstOrDefault(c => c.Key == d.Id);
        if (existing is not null)
        {
            _cart[_cart.IndexOf(existing)] = existing with { Qty = existing.Qty + 1 };
        }
        else
        {
            _cart.Add(new CartItem(
                Key: d.Id,
                Display: $"🥤 {d.Name}",
                Detail: d.Desc,
                Obs: null,
                UnitCents: d.Cents,
                Qty: 1));
        }
    }

    private void SetQty(CartItem item, int newQty)
    {
        var idx = _cart.IndexOf(item);
        if (idx < 0) return;
        _cart[idx] = item with { Qty = Math.Max(1, newQty) };
    }

    private void RemoveCartItem(CartItem item)
    {
        _cart.Remove(item);
        if (_cart.Count == 0)
            _coupon = null;
    }

    private async Task FinishAsync()
    {
        if (_cart.Count == 0) return;
        var confirmed = await Dialog.Confirm($"Simular pedido de {Brl(CartTotal)}? Nenhum pedido ou pagamento será enviado.",
            "Finalizar demonstração");
        if (confirmed != true) return;
        _cart.Clear();
        _coupon = null;
        _mode = "delivery";
        _query = null;
        _activeCat = "todos";
        GoHome();
        Toast.Success("Pedido simulado com sucesso.");
    }

    // ─── Render fragments (cada screen é um RenderFragment para clareza) ────
}
