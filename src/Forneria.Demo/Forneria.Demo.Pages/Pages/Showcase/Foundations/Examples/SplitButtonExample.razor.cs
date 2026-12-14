namespace Forneria.Demo.Pages.Pages.Showcase.Foundations.Examples;

public partial class SplitButtonExample
{
    private string _status = "";
    private void Clicked() => _status = "Ação confirmada";
    private void ShowOrders() => _status = "Pedidos selecionados";
    private void RefreshList() => _status = "Lista atualizada";
}
