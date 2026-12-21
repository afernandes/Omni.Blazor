using System.Globalization;
using Omni.Blazor.Models;

namespace Omni.Blazor.Components;

internal sealed class PivotRowCell
{
    public object?[] Subtotals = [];
    public string Text = "";
    public int RowSpan, ColSpan, Indent;
    public bool HasChildren, Collapsed;
    public string PathKey = "";
}
