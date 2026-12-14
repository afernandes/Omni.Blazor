namespace Forneria.Demo.Pages.Pages.Showcase.Foundations.Examples;

public partial class StepperExample
{
    private int _step;
    private string _status = "";

    private void CompleteOrder() => _status = "Pedido confirmado";
}
