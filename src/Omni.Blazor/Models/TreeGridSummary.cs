namespace Omni.Blazor.Models;

/// <summary>Aggregate over non-null measures of a node and its visible descendants.</summary>
public readonly record struct TreeGridSummary(int Count, decimal Sum, decimal? Minimum, decimal? Maximum)
{
    /// <summary>Mean of participating values, or null when no value was supplied.</summary>
    public decimal? Average => Count == 0 ? null : Sum / Count;

    internal TreeGridSummary Merge(TreeGridSummary other) =>
        Count == 0 ? other : other.Count == 0 ? this : new(Count + other.Count, Sum + other.Sum,
            Math.Min(Minimum!.Value, other.Minimum!.Value), Math.Max(Maximum!.Value, other.Maximum!.Value));
}
