using Omni.Blazor.Models;

namespace Forneria.Demo.Pages.Pages.Showcase;

public partial class GridForecast
{
    private static readonly FilterOperator[] Equality = [FilterOperator.Equals];
    private static readonly string[] Views = ["Compras", "Planejamento"];
    private static readonly int[] Sizes = [2, 4];
    private readonly int[] _codes = [1, 10, 21, 2];
    private readonly Dictionary<int, string> _names = new() { [1] = "Café", [10] = "Chá", [21] = "Leite", [2] = "Água" };
    private IReadOnlyList<GridPersonalView> _personal = [];
    private bool _extended;
    private ForecastEditor? _editor;

    private void Save(int code)
    {
        if (_editor?.Draft is { } draft) _names[code] = draft;
    }
}
