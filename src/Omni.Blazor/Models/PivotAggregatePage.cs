namespace Omni.Blazor.Models;

/// <summary>Server-calculated matrix page and total row count at the requested drill-down level.</summary>
public sealed record PivotAggregatePage(IReadOnlyList<PivotAggregateColumn> Columns, IReadOnlyList<PivotAggregateRow> Rows, int TotalCount);
