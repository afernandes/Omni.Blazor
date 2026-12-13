using Omni.Blazor.Models;

namespace Forneria.Demo.Pages.Pages.Showcase.Data;

public partial class DashboardPage
{
    private DashboardLayout _layout = new([new("orders", "Pedidos"), new("sales", "Vendas"), new("stock", "Estoque")]);
    private int _store = 1;
    private DateTimeOffset _updated = DateTimeOffset.UtcNow;
    private string Value(string id) => id switch
    {
        "orders" => (132 * _store).ToString(),
        "sales" => (2750.25m * _store).ToString("C2"),
        _ => (1280 / _store).ToString()
    };

    private Task RefreshAsync(CancellationToken token)
    {
        token.ThrowIfCancellationRequested();
        _updated = DateTimeOffset.UtcNow;
        return Task.CompletedTask;
    }
}
