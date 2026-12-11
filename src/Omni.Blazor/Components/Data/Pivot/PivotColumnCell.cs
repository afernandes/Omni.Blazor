using System.Globalization;
using Omni.Blazor.Models;

namespace Omni.Blazor.Components;

internal sealed class PivotColumnCell
{
    public string Text = "";
    public int ColSpan, RowSpan;
    public bool HasChildren, Collapsed;
    public string PathKey = "";
}
