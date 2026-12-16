using Microsoft.AspNetCore.Components;
using Omni.Blazor.Components;
using Omni.Blazor.Models;

namespace Omni.Templates.Pages.Templates.Dashboard;

public partial class DashboardTemplate
{
    private readonly List<ChartSeries> _revenue = new()
    {
        new ChartSeries
        {
            Title = "Receita",
            Type = ChartSeriesType.Area,
            AreaOpacity = 0.22,
            Points = new[]
            {
                new ChartDataPoint { Category = "Seg", Value = 32800 },
                new ChartDataPoint { Category = "Ter", Value = 35100 },
                new ChartDataPoint { Category = "Qua", Value = 34200 },
                new ChartDataPoint { Category = "Qui", Value = 38900 },
                new ChartDataPoint { Category = "Sex", Value = 45200 },
                new ChartDataPoint { Category = "Sáb", Value = 52800 },
                new ChartDataPoint { Category = "Dom", Value = 48200 },
            }
        }
    };

    private readonly List<ChartSeries> _channels = new()
    {
        new ChartSeries
        {
            Title = "Canal",
            Type = ChartSeriesType.Donut,
            Points = new[]
            {
                new ChartDataPoint { Category = "Delivery", Value = 46000 },
                new ChartDataPoint { Category = "Balcão", Value = 28000 },
                new ChartDataPoint { Category = "Salão", Value = 15000 },
            }
        }
    };
}
