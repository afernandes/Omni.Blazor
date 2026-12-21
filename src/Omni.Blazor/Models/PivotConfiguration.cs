namespace Omni.Blazor.Models;

/// <summary>Selected field titles in declaration order. Use distinct stable titles for remote fields.</summary>
public sealed record PivotConfiguration(IReadOnlyList<string> Rows, IReadOnlyList<string> Columns,
    IReadOnlyList<string> Measures, string? Search, string? OrderBy, bool Descending)
{
    /// <summary>One aggregate per visible measure in display order.</summary>
    public IReadOnlyList<AggregateFunction> Aggregates { get; init; } = [];
}
