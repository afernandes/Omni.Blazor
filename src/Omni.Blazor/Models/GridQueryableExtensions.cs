using System.Linq.Expressions;

namespace Omni.Blazor.Models;

/// <summary>Composable server-side filtering and deterministic ordering for DataGrid providers.</summary>
public static class GridQueryableExtensions
{
    /// <summary>
    /// Validates column and advanced filters against the server schema. Field IDs must match column
    /// property names. The caller owns search, authorization, grouping and paging.
    /// </summary>
    public static IQueryable<TItem> ApplyGridFilters<TItem>(this IQueryable<TItem> source,
        GridState<TItem> state, DataFilterSchema<TItem> schema)
    {
        ArgumentNullException.ThrowIfNull(source);
        ArgumentNullException.ThrowIfNull(state);
        ArgumentNullException.ThrowIfNull(schema);
        if (state.Filters.Count > schema.MaximumRules)
            throw new InvalidOperationException("Too many column filters.");
        if (state.AdvancedFilter is { } advanced) source = advanced.Apply(source, schema);
        if (state.Filters.Count == 0) return source;

        var rules = new List<DataFilterQueryRule>(state.Filters.Count);
        var remaining = schema.MaximumRules;
        foreach (var filter in state.Filters)
        {
            if (!schema.TryGetField(filter.Property, out var field) || field is null ||
                !field.Operators.Contains(filter.Operator))
                throw new InvalidOperationException("Unknown grid filter or disallowed operator.");

            DataFilterValue? Bound(object? value)
            {
                if (value is null) return null;
                var type = Nullable.GetUnderlyingType(field.ValueType) ?? field.ValueType;
                if (value is decimal number && decimal.Truncate(number) != number &&
                    Type.GetTypeCode(type) is >= TypeCode.SByte and <= TypeCode.UInt64)
                    throw new InvalidOperationException("Fractional bounds cannot be rounded to an integer.");
                return field.SerializeValue(value);
            }

            remaining -= filter.Values?.Count ?? 1;
            if (remaining < 0) throw new InvalidOperationException("Too many column filters.");
            if (filter.Values is { } keys)
            {
                if (filter.Operator != FilterOperator.Equals || keys.Count == 0 || keys.Any(key => key is null))
                    throw new InvalidOperationException("Invalid distinct filter.");
                rules.Add(DataFilterQueryRule.Nested(new DataFilterQueryGroup(FilterLogic.Or,
                    keys.Select(key => DataFilterQueryRule.Condition(field.Id, FilterOperator.Equals, Bound(key))).ToArray())));
                continue;
            }

            rules.Add(DataFilterQueryRule.Condition(field.Id, filter.Operator,
                Bound(filter.Value), Bound(filter.SecondValue)));
        }
        var query = new DataFilterQuery<TItem>(DataFilterQuery<TItem>.CurrentVersion, new(FilterLogic.And, rules));
        return query.Apply(source, schema);
    }

    /// <summary>
    /// Applies allowed sort selectors in request order, then a unique key as a stable tie breaker.
    /// Use before Skip and Take. The map is supplied by the server, never by the client.
    /// </summary>
    public static IOrderedQueryable<TItem> ApplyGridSort<TItem, TKey>(this IQueryable<TItem> source,
        GridState<TItem> state, IReadOnlyDictionary<string, Expression<Func<TItem, object?>>> selectors,
        Expression<Func<TItem, TKey>> uniqueKey)
    {
        ArgumentNullException.ThrowIfNull(source);
        ArgumentNullException.ThrowIfNull(state);
        ArgumentNullException.ThrowIfNull(selectors);
        ArgumentNullException.ThrowIfNull(uniqueKey);
        var used = new HashSet<string>(StringComparer.Ordinal);
        IOrderedQueryable<TItem>? ordered = null;
        foreach (var sort in state.Sort)
        {
            if (!used.Add(sort.Property) || !selectors.TryGetValue(sort.Property, out var selector))
                throw new InvalidOperationException("Unknown or repeated grid sort.");
            ordered = sort.Direction switch
            {
                SortDirection.Ascending => ordered is null ? source.OrderBy(selector) : ordered.ThenBy(selector),
                SortDirection.Descending => ordered is null ? source.OrderByDescending(selector) : ordered.ThenByDescending(selector),
                _ => throw new InvalidOperationException("Invalid grid sort direction.")
            };
        }
        return ordered is null ? source.OrderBy(uniqueKey) : ordered.ThenBy(uniqueKey);
    }
}
