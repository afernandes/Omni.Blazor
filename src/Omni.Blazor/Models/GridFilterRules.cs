namespace Omni.Blazor.Models;

internal static class GridFilterRules
{
    private static readonly IReadOnlyList<FilterOperator> Ordered = Array.AsReadOnly<FilterOperator>(
        [.. DataFilterOperatorDefaults.For(ColumnFilterType.Number), FilterOperator.Between, FilterOperator.NotBetween]);

    internal static IReadOnlyList<FilterOperator> Operators(ColumnFilterType type) =>
        type is ColumnFilterType.Number or ColumnFilterType.Date ? Ordered : DataFilterOperatorDefaults.For(type);

    internal static object? DateValue(object? value) => value switch
    {
        DateOnly day => day.ToDateTime(TimeOnly.MinValue),
        DateTimeOffset stamp => stamp.Date,
        DateTime stamp => stamp.Date,
        _ => value
    };

    internal static string? Search(string? text) => string.IsNullOrWhiteSpace(text) ? null : text.Trim();
}
