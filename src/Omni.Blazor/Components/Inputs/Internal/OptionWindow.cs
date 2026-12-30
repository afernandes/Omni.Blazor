namespace Omni.Blazor.Components;

internal static class OptionWindow
{
    internal static readonly string RowStyle = $"height:{RowHeight}px";
    internal const int Threshold = 200;
    internal const int RowHeight = 36;
    internal const int MaxRows = 38; // 32 visible rows plus three overscan rows per side.

    // Virtualize updates Items in place, preserving the viewport when another page arrives.
    // On .NET 10 Range exposes an indexed collection without allocating one entry per option.
    internal static ICollection<int> Indices(int count)
    {
        var indices = Enumerable.Range(0, count);
        return indices as ICollection<int> ?? indices.ToArray();
    }
}
