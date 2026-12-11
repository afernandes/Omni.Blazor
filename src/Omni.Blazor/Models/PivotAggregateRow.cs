namespace Omni.Blazor.Models;

/// <summary>One aggregated row. Values follow column order; null represents an empty cell, not zero.</summary>
public sealed record PivotAggregateRow(string Id, string Label, IReadOnlyList<decimal?> Values, bool HasChildren = false);
