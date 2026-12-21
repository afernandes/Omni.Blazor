namespace Omni.Blazor.Models;

/// <summary>Selected field titles in declaration order. Use distinct stable titles for remote fields.</summary>
public sealed record PivotConfiguration(IReadOnlyList<string> Rows, IReadOnlyList<string> Columns,
    IReadOnlyList<string> Measures, string? Search, string? OrderBy, bool Descending)
{
    /// <summary>One aggregate per visible measure in display order.</summary>
    public IReadOnlyList<AggregateFunction> Aggregates { get; init; } = [];

    /// <summary>Filter-only dimensions and selected member captions. An empty list accepts every member.</summary>
    public IReadOnlyDictionary<string, string[]> Filters { get; init; } = new Dictionary<string, string[]>();

    /// <summary>Null keeps the host default.</summary>
    public bool? RowTotals { get; init; }
    /// <summary>Null keeps the host default.</summary>
    public bool? ColumnTotals { get; init; }
    /// <summary>Show aggregates in expanded row group headers.</summary>
    public bool Subtotals { get; init; }
}
