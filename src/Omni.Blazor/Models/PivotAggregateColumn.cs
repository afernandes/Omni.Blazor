namespace Omni.Blazor.Models;

/// <summary>Stable identity and display label of one remotely aggregated measure/column.</summary>
public sealed record PivotAggregateColumn(string Id, string Title);
