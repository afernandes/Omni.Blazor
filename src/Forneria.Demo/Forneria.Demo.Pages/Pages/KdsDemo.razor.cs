using System.Globalization;
using Forneria.Demo.Pages.Pages.Cozinha;

namespace Forneria.Demo.Pages.Pages;

public partial class KdsDemo
{
    private const int T_PREP = 10 * 60;
    private const int T_DELAY = 20 * 60;
    private const int T_URGENT = 30 * 60;

    private string StatusOf(Order o) =>
        o.ForceStatus is not null ? o.ForceStatus :
        o.Delivered ? "delivered" :
        o.Elapsed >= T_URGENT ? "urgent" :
        o.Elapsed >= T_DELAY ? "delay" :
        o.Elapsed >= T_PREP ? "prep" : "new";

    private string StatusLabel(string s) => s switch
    {
        "new" => "🔔 NOVO",
        "prep" => "EM PREPARO",
        "delay" => "ATRASADO",
        "urgent" => "🔴 URGENTE",
        "ready" => "✓ PRONTO",
        _ => s.ToUpperInvariant(),
    };

    private string TypeLabel(Order o) => o.Type switch
    {
        "delivery" => "🛵 DELIVERY",
        "table" => $"🍽️ MESA {o.TableNum}",
        "counter" => "🏃 BALCÃO",
        _ => o.Type.ToUpperInvariant(),
    };

    private static string FmtTime(int secs)
    {
        var h = secs / 3600;
        var m = (secs % 3600) / 60;
        var s = secs % 60;
        return h > 0
            ? $"{h:D2}:{m:D2}:{s:D2}"
            : $"{m:D2}:{s:D2}";
    }

    // ─── State ───────────────────────────────────────
    private string _clock = DateTimeOffset.UtcNow.ToLocalTime().ToString("HH:mm:ss");
    private string _filter = "all";
    private readonly PeriodicTimer _ticker = new(TimeSpan.FromSeconds(1));
    private Task? _updates;
    private readonly List<Order> _orders = SeedOrders();
    private bool _recentFirst;
    private string _view = "Principal";
    private static readonly string[] Views = ["Principal", "Expedição", "Histórico"];
    private static readonly (string Id, string Label, string Tone)[] Filters =
    [
        ("all", "Todos", ""), ("new", "Novos", "info"), ("prep", "Em preparo", "warn"),
        ("delay", "Atrasados", "danger"), ("urgent", "Urgente", "urgent")
    ];

    private void ChangeView(string view)
    {
        _view = view;
        _filter = "all";
    }

    private int OpenCount => _orders.Count(o => !o.Delivered && StatusOf(o) != "ready");
    private IEnumerable<Order> CurrentOrders => _view switch
    {
        "Histórico" => _orders.Where(o => o.Delivered),
        "Expedição" => _orders.Where(o => !o.Delivered && StatusOf(o) == "ready"),
        _ => _orders.Where(o => !o.Delivered)
    };

    private IEnumerable<Order> VisibleOrders => CurrentOrders
        .Where(o => _filter == "all" || StatusOf(o) == _filter)
        .OrderBy(o => _recentFirst ? o.Elapsed : -o.Elapsed);

    private int Count(string filter) => CurrentOrders.Count(o => filter == "all" || StatusOf(o) == filter);

    private string PillCss(string filter, string tone) =>
        $"omni-k-pill {(string.IsNullOrEmpty(tone) ? "" : $"omni-k-pill-{tone}")} {(_filter == filter ? "omni-k-pill-on" : "")}";

    // ─── Actions ─────────────────────────────────────
    private void StartPrep(Order o)
    {
        // Pula elapsed para entrar em "prep" — efeito imediato no card
        o.Elapsed = Math.Max(o.Elapsed, T_PREP + 5);
    }
    private void MarkReady(Order o) => o.ForceStatus = "ready";
    private void Undo(Order o) => o.ForceStatus = null;
    private void Deliver(Order o) => o.Delivered = true;

    // ─── Lifecycle ───────────────────────────────────
    protected override void OnAfterRender(bool firstRender)
    {
        if (firstRender)
            _updates = UpdateClockAsync();
    }

    private async Task UpdateClockAsync()
    {
        while (await _ticker.WaitForNextTickAsync())
        {
            _clock = DateTimeOffset.UtcNow.ToLocalTime().ToString("HH:mm:ss");
            foreach (var order in _orders)
            {
                if (!order.Delivered && order.ForceStatus is null)
                    order.Elapsed++;
            }
            StateHasChanged();
        }
    }

    public async ValueTask DisposeAsync()
    {
        _ticker.Dispose();
        if (_updates is not null)
            await _updates;
    }

    // ─── Seed ────────────────────────────────────────
    private static List<Order> SeedOrders() => new()
    {
        new()
        {
            Id = 4725, Type = "delivery", Customer = "Carlos Mendes",
            Meta = "R. das Acácias, 142 · 2.4km",
            Obs = "Campainha não funciona, ligar ao chegar",
            Elapsed = 84,
            Items =
            {
                new Item { Name = "Pizza G · Calabresa + 4 Queijos", Qty = 1,
                           Mods = new() { "Borda Catupiry", "Meio a meio" },
                           Obs = "sem cebola na calabresa" },
                new Item { Name = "Pizza G · Portuguesa", Qty = 1,
                           Mods = new() { "Borda Cheddar" } },
                new Item { Name = "Coca-Cola 2L", Qty = 1 },
            },
        },
        new()
        {
            Id = 4724, Type = "table", TableNum = 12, Customer = "Mesa 12",
            Meta = "Garçom Ricardo · 3 pessoas",
            Elapsed = 168,
            Items =
            {
                new Item { Name = "Pizza M · Margherita", Qty = 2,
                           Mods = new() { "Mussarela de búfala" } },
                new Item { Name = "Heineken Long Neck", Qty = 1 },
                new Item { Name = "Bruschetta da Casa", Qty = 1, Obs = "servir antes da pizza" },
            },
        },
        new()
        {
            Id = 4723, Type = "counter", Customer = "João Silva",
            Meta = "Retirada · senha 23",
            Elapsed = 692,
            Items =
            {
                new Item { Name = "Pizza G · Pepperoni Picante", Qty = 1,
                           Mods = new() { "Borda tradicional" } },
                new Item { Name = "Suco de Laranja 500ml", Qty = 1, Done = true },
            },
        },
        new()
        {
            Id = 4722, Type = "delivery", Customer = "Maria Fernandes",
            Meta = "Av. Brasil, 2210 · ap 84 · 3.1km",
            Elapsed = 848,
            Items =
            {
                new Item { Name = "Pizza G · Quatro Queijos", Qty = 1, Done = true },
                new Item { Name = "Pizza M · Meio a meio", Qty = 1,
                           Mods = new() { "½ Frango c/ Catupiry", "½ Margherita", "Borda Catupiry" } },
                new Item { Name = "Coca-Cola Lata", Qty = 2 },
            },
        },
        new()
        {
            Id = 4720, Type = "table", TableNum = 7, Customer = "Mesa 07",
            Meta = "Garçom Ricardo M. · 3 pessoas",
            Elapsed = 1002,
            Items =
            {
                new Item { Name = "Pizza G · Calabresa", Qty = 2,
                           Mods = new() { "Borda Catupiry", "Sem azeitona" } },
                new Item { Name = "Pizza M · Margherita", Qty = 1 },
                new Item { Name = "Heineken Long Neck", Qty = 3, Done = true },
            },
        },
        new()
        {
            Id = 4719, Type = "delivery", Customer = "Pedro Lopes",
            Meta = "R. Cardoso, 45 · 1.8km",
            Elapsed = 1395,
            Items =
            {
                new Item { Name = "Pizza G · Vegetariana", Qty = 1,
                           Mods = new() { "Borda Catupiry" },
                           Obs = "caprichar no manjericão" },
                new Item { Name = "Pizza G · Búfala", Qty = 1 },
            },
        },
        new()
        {
            Id = 4716, Type = "table", TableNum = 5, Customer = "Mesa 05",
            Meta = "Garçom Felipe · 4 pessoas",
            Elapsed = 2092,
            Items =
            {
                new Item { Name = "Pizza G · Carbonara", Qty = 1,
                           Mods = new() { "Borda tradicional" } },
                new Item { Name = "Pizza G · Portuguesa", Qty = 1,
                           Mods = new() { "Sem ovo" },
                           Obs = "cliente alérgico" },
                new Item { Name = "Stella Artois 600ml", Qty = 2, Done = true },
            },
        },
        new()
        {
            Id = 4718, Type = "table", TableNum = 3, Customer = "Mesa 03",
            Meta = "Garçom Felipe · 2 pessoas",
            Elapsed = 1268,
            ForceStatus = "ready",
            Items =
            {
                new Item { Name = "Pizza G · Margherita", Qty = 2,
                           Mods = new() { "Borda Catupiry" }, Done = true },
            },
        },
    };
}
