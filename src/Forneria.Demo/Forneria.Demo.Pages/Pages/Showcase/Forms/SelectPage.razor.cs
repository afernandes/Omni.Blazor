using Microsoft.AspNetCore.Components;
using Omni.Blazor.Components;
using Omni.Blazor.Models;
using Omni.Blazor.Services;

namespace Forneria.Demo.Pages.Pages.Showcase.Forms;

public partial class SelectPage
{
    private static readonly int[] codigos = Enumerable.Range(1, 1000).ToArray();
    private int codigo = 1;
    private static readonly string[] products = codigos.Select(code => code.ToString("D4")).ToArray();
    private readonly TerminalOrder order = new();
    private OmniForm<TerminalOrder>? orderForm;
    private string? confirmation;

    private void ResetConfirmation() => confirmation = null;

    private void ConfirmOrder()
    {
        confirmation = $"Produto {order.Product} · Destinos {string.Join(", ", order.Destinations ?? [])}";
    }

    private bool _interactiveReady;

    private record Cidade(string Nome, string Uf, string Pop);

    private string? cat;
    private int ano = 2026;
    private readonly string[] categorias = new[] { "Pizzas", "Bebidas", "Sobremesas", "Lanches", "Entradas", "Outros" };
    private readonly int[] anos = new[] { 2024, 2025, 2026, 2027 };

    private readonly string[] produtosTodos = new[]
    {
        "Pizza Margherita", "Pizza Pepperoni", "Pizza Calabresa", "Pizza 4 Queijos",
        "Cheeseburger Duplo", "Burger da Casa", "Smash Bacon",
        "Coca-Cola 350ml", "Guaraná 2L", "Suco de Laranja",
        "Brownie", "Petit Gâteau", "Pudim da Casa",
    };
    private string? prodSel;
    private string? remoteCategory;

    private readonly List<Cidade> cidadesTodas = new()
    {
        new("São Paulo",     "SP", "12.3M"),  new("Rio de Janeiro","RJ", "6.7M"),
        new("Belo Horizonte","MG", "2.5M"),   new("Salvador",      "BA", "2.9M"),
        new("Curitiba",      "PR", "1.9M"),   new("Porto Alegre",  "RS", "1.5M"),
        new("Recife",        "PE", "1.6M"),   new("Fortaleza",     "CE", "2.7M"),
    };
    private Cidade? cidadeSel;
    private string? estado;
    private string? region;
    private string? dependentState;
    private string? gridState;
    private static readonly OptionSearch<Cidade> GridSearch = new()
    {
        Fields = city => [city.Nome, city.Uf, Region(city.Uf)]
    };

    private IEnumerable<Cidade> RegionCities => cidadesTodas.Where(city => Region(city.Uf) == region);
    private string? remoteCode;
    private string? suggestedCode;
    private IEnumerable<string>? remoteCodes;

    private static ValueTask<OmniItemsPage<string>> SearchCodesAsync(OmniItemsRequest request, CancellationToken token)
    {
        token.ThrowIfCancellationRequested();
        var prefix = request.Search ?? string.Empty;
        if (prefix.Length > 6 || prefix.Any(ch => !char.IsAsciiDigit(ch)))
            return ValueTask.FromResult(new OmniItemsPage<string>([], 0));

        var start = Math.Max(1, int.Parse(prefix.PadRight(6, '0')));
        var end = Math.Min(100000, int.Parse(prefix.PadRight(6, '9')));
        var total = Math.Max(0, end - start + 1);
        var rows = Enumerable.Range(start + request.Skip, Math.Clamp(total - request.Skip, 0, request.Take))
            .Select(n => n.ToString("D6")).ToArray();
        return ValueTask.FromResult(new OmniItemsPage<string>(rows, total));
    }

    private int requestedRows;
    private int largestOffset;

    private ValueTask<OmniItemsPage<string>> LoadRangeAsync(OmniItemsRequest request, CancellationToken token)
    {
        token.ThrowIfCancellationRequested();
        const int total = 100_000;
        var count = Math.Clamp(total - request.Skip, 0, request.Take);
        requestedRows += count;
        largestOffset = Math.Max(largestOffset, request.Skip);
        var rows = Enumerable.Range(request.Skip + 1, count).Select(n => n.ToString("D6")).ToArray();
        return ValueTask.FromResult(new OmniItemsPage<string>(rows, total));
    }

    private static readonly OptionSearch<Cidade> CitySearch = new()
    {
        Fields = city => [city.Nome, city.Uf],
        Mode = OptionMatchMode.StartsWith
    };
    private IEnumerable<string>? estados = ["SP"];

    private IEnumerable<Cidade> citiesByRegion => cidadesTodas.OrderBy(city => Region(city.Uf));

    private static string Region(string state) => state switch
    {
        "SP" or "RJ" or "MG" => "Sudeste",
        "PR" or "RS" => "Sul",
        _ => "Nordeste"
    };

    private string? asyncSel;

    private async ValueTask<OmniItemsPage<string>> LoadSelectAsync(
        OmniItemsRequest request,
        CancellationToken cancellationToken)
    {
        await Task.Delay(250, cancellationToken);
        return new OmniItemsPage<string>(
            produtosTodos.Skip(request.Skip).Take(request.Take).ToArray(),
            produtosTodos.Length);
    }

    private async ValueTask<OmniItemsPage<string>> LoadAsync(
        OmniItemsRequest request,
        CancellationToken cancellationToken)
    {
        await Task.Delay(350, cancellationToken);   // simulate API latency
        var filtered = string.IsNullOrWhiteSpace(request.Search)
            ? produtosTodos
            : produtosTodos.Where(p => p.Contains(request.Search, StringComparison.OrdinalIgnoreCase)).ToArray();
        return new OmniItemsPage<string>(
            filtered.Skip(request.Skip).Take(request.Take).ToArray(),
            filtered.Length);
    }

    protected override void OnAfterRender(bool firstRender)
    {
        if (!firstRender) return;

        _interactiveReady = true;
        StateHasChanged();
    }

    private IEnumerable<string>? selectedProducts = ["0998", "0999", "1000"];

    private static string? ProductCode(string? product) =>
        product?.StartsWith("Produto ", StringComparison.Ordinal) == true ? product[8..] : product;

    private static async ValueTask<OmniItemsPage<string>> LoadProductsAsync(
        OmniItemsRequest request, CancellationToken token)
    {
        await Task.Delay(100, token);
        var matches = products.Where(code => request.Search is null ||
            code.Contains(request.Search, StringComparison.OrdinalIgnoreCase)).ToArray();
        return new(matches.Skip(request.Skip).Take(request.Take)
            .Select(code => $"Produto {code}").ToArray(), matches.Length);
    }

    private static ValueTask<IReadOnlyList<string>> ResolveProductsAsync(
        IReadOnlyList<string> keys, CancellationToken token)
    {
        token.ThrowIfCancellationRequested();
        return ValueTask.FromResult<IReadOnlyList<string>>(
            keys.Where(code => products.Contains(code)).Select(code => $"Produto {code}").ToArray());
    }

    private OptionResultSelection<string>? codeSelection;

    private IEnumerable<string>? locations;

    private IEnumerable<string>? deliveryPoints;

    private ValueTask<OmniItemsPage<string>> LoadLocationsAsync(OmniItemsRequest request, CancellationToken token)
    {
        token.ThrowIfCancellationRequested();
        var points = new[] { $"{dependentState} Centro", $"{dependentState} Norte" }
            .Where(point => point.Contains(request.Search ?? string.Empty, StringComparison.OrdinalIgnoreCase))
            .ToArray();
        return ValueTask.FromResult(new OmniItemsPage<string>(
            points.Skip(request.Skip).Take(request.Take).ToArray(), points.Length));
    }

    private static readonly string[] Regions = ["Sul", "Sudeste", "Nordeste"];
    private IEnumerable<string>? selectedCities;
    private string? cityTerm;
    private IReadOnlyList<IReadOnlyList<string>>? cityPaths;

    private static bool IsRegion(string name) => Regions.Contains(name);

    private ValueTask<IReadOnlyList<string>> LoadCitiesAsync(string name, CancellationToken token)
    {
        token.ThrowIfCancellationRequested();
        return ValueTask.FromResult<IReadOnlyList<string>>(
            cidadesTodas.Where(city => Region(city.Uf) == name).Select(city => city.Nome).ToArray());
    }

    private void SearchCities(string? term)
    {
        cityTerm = term;
        cityPaths = string.IsNullOrWhiteSpace(term) ? null : cidadesTodas
            .Where(city => city.Nome.Contains(term.Trim(), StringComparison.CurrentCultureIgnoreCase))
            .Select(city => (IReadOnlyList<string>)[Region(city.Uf), city.Nome])
            .ToArray();
    }

    private readonly List<string> batchOptions = ["Café", "Chá", "Mel", "Café torrado"];
    private static readonly string[] batchFavorites = ["Mel"];
    private IReadOnlyList<string> batchRecent = [];
    private IEnumerable<string>? batchSelected;
    private static readonly OptionSearch<string> BatchSearch = new()
    {
        HighlightMatches = true,
        Relevance = (item, term) => -item.Length
    };

    private static string BatchCode(string item) => item switch
    {
        "Café" => "CAF",
        "Chá" => "CHA",
        "Mel" => "MEL",
        _ => item
    };

    private ValueTask<string> CreateBatchItemAsync(string term, CancellationToken token)
    {
        token.ThrowIfCancellationRequested();
        batchOptions.Add(term);
        return ValueTask.FromResult(term);
    }

    [Inject] private DialogService Dialog { get; set; } = default!;

    private async Task OpenChannelsAsync(bool side)
    {
        if (side)
            await Dialog.OpenSideAsync<SelectionChannelsGrid>("Canais de venda", null, new SideDialogOptions { Width = "440px" });
        else
            await Dialog.OpenAsync<SelectionChannelsGrid>("Canais de venda", null, new DialogOptions { Width = "560px" });
    }
}
