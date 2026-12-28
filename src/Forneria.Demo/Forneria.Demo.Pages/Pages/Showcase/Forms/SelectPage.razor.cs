using Omni.Blazor.Components;
using Omni.Blazor.Models;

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
}
