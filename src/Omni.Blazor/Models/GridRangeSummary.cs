namespace Omni.Blazor.Models;

/// <summary>Aggregates for unique numeric coordinates in all selected rectangles.</summary>
public sealed record GridRangeSummary(int Count, decimal Sum, decimal? Minimum, decimal? Maximum)
{
    public decimal? Average => Count == 0 ? null : Sum / Count;
}
