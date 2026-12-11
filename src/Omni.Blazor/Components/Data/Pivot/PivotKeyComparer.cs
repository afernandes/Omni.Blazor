using System.Globalization;
using Omni.Blazor.Models;

namespace Omni.Blazor.Components;

internal sealed class PivotKeyComparer : IComparer<object?>
{
    public static readonly PivotKeyComparer Instance = new();
    public int Compare(object? x, object? y)
    {
        if (x is null && y is null) return 0;
        if (x is null) return 1;
        if (y is null) return -1;
        if (x is IComparable cx && x.GetType() == y.GetType()) return cx.CompareTo(y);
        return string.Compare(x.ToString(), y.ToString(), StringComparison.CurrentCulture);
    }
}
