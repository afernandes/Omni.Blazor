namespace Forneria.Demo.Pages.Pages.Showcase.Foundations.Examples;

public partial class FabMenuExample
{
    private string _status = "";
    private bool _open;
    private void ShowOrders() => _status = "Pedidos selecionados";
    private void RefreshList() => _status = "Lista atualizada";
}
