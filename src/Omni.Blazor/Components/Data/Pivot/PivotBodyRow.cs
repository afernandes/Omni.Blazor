using System.Globalization;
using Omni.Blazor.Models;

namespace Omni.Blazor.Components;

internal sealed class PivotBodyRow
{
    public string ChartCategory = "";
    public List<PivotRowCell> Headers = new();
    public object?[] Values = System.Array.Empty<object?>();
    public object?[] RowTotals = System.Array.Empty<object?>();
}
