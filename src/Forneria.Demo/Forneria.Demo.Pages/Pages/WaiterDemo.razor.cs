using System.Globalization;
using Forneria.Demo.Pages.Pages.Atendimento;

namespace Forneria.Demo.Pages.Pages;

public partial class WaiterDemo
{
    // ─── mesas ───────────────────────────────────────────────────────
    private static readonly Mesa[] _mesas =
    {
        new("01", "free",      "Livre",    false, "", 0m,       4),
        new("02", "busy",      "Ocupada",  true,  "00:42", 184m, 0),
        new("03", "busy",      "Ocupada",  true,  "00:18", 76m,  0),
        new("04", "free",      "Livre",    false, "", 0m,       2),
        new("05", "attention", "Chamou",   true,  "01:12", 312m, 0),
        new("06", "busy",      "Ocupada",  true,  "00:32", 142m, 0),
        new("07", "busy",      "Ocupada",  true,  "00:24", 156m, 0, Selected: true),
        new("08", "bill",      "Conta",    true,  "01:38", 248m, 0),
        new("09", "free",      "Livre",    false, "", 0m,       4),
        new("10", "busy",      "Ocupada",  true,  "00:08", 28m,  0),
        new("11", "attention", "Chamou",   true,  "00:54", 98m,  0),
        new("12", "free",      "Livre",    false, "", 0m,       6),
    };

    private string MesaCss(Mesa m) =>
        $"omni-gx-mesa omni-gx-mesa-{m.State}" + (m == Atual ? " omni-gx-mesa-selected" : "");

    // ─── categorias ──────────────────────────────────────────────────
    private static readonly string[] Categorias = ["Todas", "Tradicionais", "Especiais", "Vegetarianas"];
    private string _categoria = "Todas";
    private string? _query;
    private Mesa Atual { get; set; } = _mesas.First(m => m.Selected);
    private readonly Dictionary<string, int> _pessoas = new() { ["07"] = 3 };
    private readonly Dictionary<string, List<Linha>> _pedidos = _mesas.ToDictionary(m => m.Numero,
        m => m.Selected ? _linhas.ToList() : m.IsOpen
            ? [new Linha(1, "Consumo anterior", m.Total, "Enviado", "omni-gx-line-status-sent", [])]
            : new List<Linha>());

    private int Pessoas
    {
        get => _pessoas.GetValueOrDefault(Atual.Numero, 1);
        set => _pessoas[Atual.Numero] = value;
    }

    private static string Comanda(Mesa mesa) => (240 + int.Parse(mesa.Numero, CultureInfo.InvariantCulture)).ToString("D4");

    private IEnumerable<Mesa> MesasVisiveis => _mesas.Where(m => string.IsNullOrWhiteSpace(_query)
        || $"Mesa {m.Numero} {Status(m)} #{Comanda(m)}".Contains(_query.Trim(), StringComparison.OrdinalIgnoreCase));

    private static IEnumerable<Prod> Produtos(string categoria) => categoria switch
    {
        "Vegetarianas" => _prods.Where(p => p.Tag == "Vegetariana"),
        "Tradicionais" => _prods.Take(3),
        "Especiais" => _prods.Skip(3),
        _ => _prods
    };

    private static readonly CultureInfo PtBr = CultureInfo.GetCultureInfo("pt-BR");
    private static string Moeda(decimal valor) => valor.ToString("C", PtBr);
    private List<Linha> Linhas(Mesa mesa) => _pedidos[mesa.Numero];
    private decimal Soma(Mesa mesa) => Linhas(mesa).Sum(l => l.Price);
    private string Status(Mesa mesa) => !mesa.IsOpen && Linhas(mesa).Count > 0 ? "Ocupada" : mesa.StatusLabel;
    private string TotalMesa(Mesa mesa) => Soma(mesa).ToString("N2", PtBr);
    private decimal Subtotal => Soma(Atual);
    private decimal Servico => Math.Round(Subtotal * 0.10m, 2, MidpointRounding.ToEven);
    private int Pendentes => Linhas(Atual).Count(l => l.StatusCls == Draft);
    private const string Draft = "omni-gx-line-status-draft";

    private void Adicionar(Prod produto)
    {
        var itens = Linhas(Atual);
        var index = itens.FindIndex(l => l.Name == produto.Name && l.StatusCls == Draft);
        if (index < 0)
            itens.Add(new Linha(1, produto.Name, produto.Price, "Adicionar", Draft, []));
        else
        {
            var item = itens[index];
            var quantidade = item.Qty + 1;
            itens[index] = item with { Qty = quantidade, Price = quantidade * produto.Price };
        }
    }

    private void Limpar() => Linhas(Atual).RemoveAll(l => l.StatusCls == Draft);

    private void Enviar()
    {
        var itens = Linhas(Atual);
        for (var i = 0; i < itens.Count; i++)
        {
            if (itens[i].StatusCls == Draft)
                itens[i] = itens[i] with { StatusText = "Enviado · simulação", StatusCls = "omni-gx-line-status-sent" };
        }
    }

    private static readonly Prod[] _prods =
    {
        new("Margherita",         "Mussarela de búfala, manjericão, San Marzano.",          56.90m, "Vegetariana", "omni-gx-prod-tag-veg"),
        new("Calabresa",          "Calabresa fatiada, cebola, mussarela e azeitona preta.", 58.90m),
        new("Portuguesa",         "Presunto, ovos, cebola, ervilha, azeitona e mussarela.", 64.90m),
        new("Pepperoni Picante",  "Pepperoni curado, mussarela, óleo de pimenta calabresa.", 68.90m, "Nova", "omni-gx-prod-tag-new"),
        new("Quatro Queijos",     "Mussarela, gorgonzola, parmesão e provolone.",            72.90m),
        new("Frango c/ Catupiry", "Frango desfiado, catupiry original e milho.",            62.90m),
        new("Carbonara",          "Bacon, gema curada, parmesão e pimenta-do-reino.",       70.90m),
        new("Vegetariana",        "Abobrinha, berinjela, pimentão, tomate-cereja, cebola roxa.", 60.90m, "Vegetariana", "omni-gx-prod-tag-veg"),
        new("Búfala",             "Mussarela de búfala, tomate-cereja, manjericão.",        66.90m),
    };

    // ─── comanda ─────────────────────────────────────────────────────
    private static readonly Linha[] _linhas =
    {
        new(2, "Pizza Calabresa Grande", 137.80m, "Enviado · 12min", "omni-gx-line-status-sent", new[]
        {
            new Mod("Borda de catupiry"),
            new Mod("Sem azeitona", "omni-gx-line-mod-minus"),
        }),
        new(1, "Pizza Margherita Média", 48.90m, "Enviado · 12min", "omni-gx-line-status-sent", Array.Empty<Mod>()),
        new(3, "Heineken Long Neck",     35.70m, "Enviado · 18min", "omni-gx-line-status-sent", Array.Empty<Mod>()),
        new(1, "Bruschetta da Casa",     28.00m, "Adicionar",       "omni-gx-line-status-draft", new[]
        {
            new Mod("Servir antes das pizzas", "omni-gx-line-mod-note"),
        }),
        new(2, "Petit Gâteau",           44.00m, "Adicionar",       "omni-gx-line-status-draft", Array.Empty<Mod>()),
    };
}
