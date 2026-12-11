namespace Omni.Blazor.Models;

/// <summary>Bounded aggregate-page request. ParentId identifies a drill-down node; null requests the root.</summary>
public sealed record PivotAggregateRequest(string? ParentId, int Skip, int Take, int MaxColumns, int MaxCells);
