using Omni.Blazor.Models;

namespace Forneria.Demo.Pages.Pages.Showcase.Foundations.Examples;

public partial class ChartExample
{
    private static readonly ChartSeries[] Orders =
    [
        new()
        {
            Title = "Pedidos",
            Type = ChartSeriesType.Column,
            Points = [new() { Category = "Seg", Value = 12 }, new() { Category = "Ter", Value = 19 },
                      new() { Category = "Qua", Value = 15 }]
        }
    ];
}
