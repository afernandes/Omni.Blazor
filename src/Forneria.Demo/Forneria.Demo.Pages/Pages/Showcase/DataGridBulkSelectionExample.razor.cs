using Forneria.Demo.Pages.Services;
using Omni.Blazor.Models;

namespace Forneria.Demo.Pages.Pages.Showcase;

public partial class DataGridBulkSelectionExample
{
    private List<Order> _inMemory = [];
    private HashSet<Order> _selected = [];

    protected override void OnInitialized() => _inMemory = CreateInMemoryOrders();

    private void OnBulkCancel()
    {
        _inMemory = _inMemory.Select(order => _selected.Contains(order)
            ? order with { Status = "Cancelado" }
            : order).ToList();
        Toast.Notify(NotificationSeverity.Success, "Pedidos atualizados",
            $"{_selected.Count} pedidos marcados como cancelados.");
        _selected.Clear();
    }
}
