using Omni.Blazor.Models;

namespace Forneria.Demo.Pages.Pages.Showcase.Foundations.Examples;

public partial class NumericExample
{
    private decimal Quantity { get; set; } = 2m;
    private void NumberChanged(decimal value) => Quantity = value;
}
