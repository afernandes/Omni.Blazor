using System.Globalization;
using Microsoft.AspNetCore.Components;
using Omni.Blazor.Models;

namespace Omni.Blazor.Components;

public partial class OmniDataGrid<TItem>
{
    /// <summary>Schema used to validate and evaluate AdvancedFilter.</summary>
    [Parameter] public DataFilterSchema<TItem>? FilterSchema { get; set; }

    /// <summary>Immutable query from OmniDataFilter. Combined with column filters using AND.</summary>
    [Parameter] public DataFilterQuery<TItem>? AdvancedFilter { get; set; }

    /// <summary>Show the visual query editor when FilterSchema is provided.</summary>
    [Parameter] public bool ShowFilterBuilder { get; set; }

    /// <summary>Receives the validated query after editing the visual filter.</summary>
    [Parameter] public EventCallback<DataFilterQuery<TItem>> AdvancedFilterChanged { get; set; }

    private DataFilterQuery<TItem>? _externalFilter;

    private async Task EditAdvancedAsync(DataFilterQuery<TItem> query)
    {
        if (query == _lastAdvanced || FilterSchema is null) return;
        _advancedPredicate = query.Compile(FilterSchema);
        _lastAdvanced = query;
        _shapeMutation++;
        _page = 0;
        await CheckResultScopeAsync();
        if (DataProvider is not null && DebounceMs > 0) ScheduleDebouncedApply();
        else await ApplyAndRenderAsync();
        if (_lastAdvanced == query) await AdvancedFilterChanged.InvokeAsync(query);
    }

    private DataFilterSchema<TItem>? _lastSchema;
    private DataFilterQuery<TItem>? _lastAdvanced;
    private Func<TItem, bool>? _advancedPredicate;

    private void PrepareAdvancedFilter()
    {
        if (AdvancedFilter == _externalFilter && FilterSchema == _lastSchema) return;
        _externalFilter = AdvancedFilter;
        if (_lastAdvanced == AdvancedFilter && _lastSchema == FilterSchema) return;
        _advancedPredicate = AdvancedFilter?.Compile(FilterSchema ??
            throw new InvalidOperationException("AdvancedFilter requires FilterSchema."));
        _lastSchema = FilterSchema;
        _lastAdvanced = AdvancedFilter;
        _providerInputs = null;
        _shapeMutation++;
        _page = 0;
    }

    private static readonly bool[] BothBounds = [false, true];
    private static readonly bool[] FirstBound = [false];
    private static readonly object[] TruthValues = [true, false];
    private readonly Dictionary<OmniDataGridColumn<TItem>, FilterDescriptor> _draftFilters = new();

    private static IReadOnlyList<FilterOperator> FilterOptions(OmniDataGridColumn<TItem> column) =>
        column.FilterOperators is { Length: > 0 } options ? options : GridFilterRules.Operators(column.FilterType);

    private static bool Unary(FilterOperator op) => op is FilterOperator.IsEmpty or FilterOperator.IsNotEmpty;
    private static bool RangeOperator(FilterOperator op) => op is FilterOperator.Between or FilterOperator.NotBetween;

    private string FilterOptionText(object? value) => value is bool flag
        ? (flag ? Texts.Yes : Texts.No) : value?.ToString() ?? string.Empty;

    private string OperatorLabel(FilterOperator? op) => op switch
    {
        FilterOperator.Contains => Texts.FilterContains,
        FilterOperator.NotContains => Texts.FilterNotContains,
        FilterOperator.Equals => Texts.FilterEquals,
        FilterOperator.NotEquals => Texts.FilterNotEquals,
        FilterOperator.StartsWith => Texts.FilterStartsWith,
        FilterOperator.EndsWith => Texts.FilterEndsWith,
        FilterOperator.GreaterThan => Texts.FilterGreaterThan,
        FilterOperator.GreaterOrEqual => Texts.FilterGreaterThanOrEqual,
        FilterOperator.LessThan => Texts.FilterLessThan,
        FilterOperator.LessOrEqual => Texts.FilterLessThanOrEqual,
        FilterOperator.Between => Texts.FilterBetween,
        FilterOperator.NotBetween => Texts.FilterNotBetween,
        FilterOperator.IsEmpty => Texts.FilterIsEmpty,
        FilterOperator.IsNotEmpty => Texts.FilterIsNotEmpty,
        _ => Texts.FilterPlaceholder
    };

    private Task ChangeOperatorAsync(OmniDataGridColumn<TItem> column, FilterOperator? op)
    {
        var prior = _draftFilters.GetValueOrDefault(column) ?? _filters.GetValueOrDefault(column);
        return SetFilterAsync(column, op, prior?.Value, prior?.SecondValue);
    }

    private Task UpdateFilterAsync(OmniDataGridColumn<TItem> column, FilterOperator op, object? value, bool upper)
    {
        var prior = _draftFilters.GetValueOrDefault(column) ?? _filters.GetValueOrDefault(column);
        return SetFilterAsync(column, op, upper ? prior?.Value : value, upper ? value : prior?.SecondValue);
    }

    private static bool Missing(object? value) => value is null || value is string text && string.IsNullOrWhiteSpace(text);

    private async Task SetFilterAsync(OmniDataGridColumn<TItem> col, FilterOperator? op, object? first, object? second)
    {
        _draftFilters.Remove(col);
        FilterDescriptor? next = null;
        if (op is { } selected && FilterOptions(col).Contains(selected))
        {
            var descriptor = new FilterDescriptor(col.ResolvedPropertyName, selected,
                Unary(selected) ? null : first, RangeOperator(selected) ? second : null);
            if (!Unary(selected) && (Missing(first) || (RangeOperator(selected) && Missing(second))))
                _draftFilters[col] = descriptor;
            else
                next = descriptor;
        }
        await ApplyColumnFilterAsync(col, next);
    }

    private static object? FilterKey(OmniDataGridColumn<TItem> column, TItem item) =>
        column.FilterSelector is not null ? column.FilterSelector(item) :
        column.Property is not null ? column.Property(item) : column.GetCellText(item);

    internal GridState<TItem> FacetQuery(OmniDataGridColumn<TItem> column) =>
        CaptureQuery(0, 0) with { Filters = _filters.Where(pair => pair.Key != column).Select(pair => pair.Value).ToArray() };

    private static object? FacetValue(object? option) => option is GridFilterOption facet ? facet.Key : option;

    private Dictionary<object, int>? Facets(OmniDataGridColumn<TItem> column)
    {
        if (!column.ShowFilterCounts || DataProvider is not null || Data is null ||
            column.DistinctProvider is not null || column.FilterSelectOptions is not null) return null;
        var counts = new Dictionary<object, int>();
        foreach (var item in FilterLocalRows(Data, column))
        {
            var key = FilterKey(column, item) ?? string.Empty;
            counts[key] = counts.GetValueOrDefault(key) + 1;
        }
        if (_filters.GetValueOrDefault(column)?.Values is { } selected)
            foreach (var key in selected) counts.TryAdd(key, 0);
        return counts;
    }

    private string FacetText(object? key, Dictionary<object, int>? counts)
    {
        if (key is GridFilterOption option)
            return $"{option.Label ?? FilterOptionText(option.Key)} ({option.Count})";
        if (key is null || counts is null) return FilterOptionText(key);
        var text = key is "" ? Texts.FilterIsEmpty : FilterOptionText(key);
        return $"{text} ({counts.GetValueOrDefault(key)})";
    }

    private IEnumerable<object>? DistinctKeys(OmniDataGridColumn<TItem> column)
    {
        if (column.DistinctProvider is not null) return null;
        return (column.FilterSelectOptions ?? Data?.Select(item => FilterKey(column, item) ?? (column.ShowFilterCounts ? "" : null)).OfType<object>()
            ?? throw new InvalidOperationException("Remote distinct filters require an options source.")).Distinct().ToArray();
    }

    private Task SelectKeysAsync(OmniDataGridColumn<TItem> column, IEnumerable<object>? selection)
    {
        var keys = selection?.OfType<object>().Distinct().ToArray();
        return ApplyColumnFilterAsync(column, keys is not { Length: > 0 } ? null :
            new FilterDescriptor(column.ResolvedPropertyName, FilterOperator.Equals, null) { Values = Array.AsReadOnly(keys) });
    }

    private static string PersistKeyText(object key) => key is DateTime date
        ? date.ToString("O", CultureInfo.InvariantCulture) : Convert.ToString(key, CultureInfo.InvariantCulture) ?? "";

    private object[] RestoreKeys(OmniDataGridColumn<TItem> column, IReadOnlyList<string> values)
    {
        if (DistinctKeys(column) is { } options)
            return options.Where(key => values.Contains(PersistKeyText(key))).ToArray();
        return values.Select(value => column.ParseFilterKey is null ? value : column.ParseFilterKey(value))
            .OfType<object>().Distinct().ToArray();
    }

    /// <summary>Applies a single column filter immediately using invariant view-state values. A null operator clears it.</summary>
    public Task SetColumnFilterAsync(string propertyName, FilterOperator? op, string? value = null, string? secondValue = null)
    {
        if (_disposeState != 0) return Task.CompletedTask;
        var column = _columns.SingleOrDefault(c => c.ResolvedPropertyName == propertyName);
        if (!AllowColumnFilter || column is not { Filterable: true })
            throw new ArgumentException("Expected a filterable column.", nameof(propertyName));
        FilterDescriptor? next = null;
        if (op is { } selected)
        {
            if (!FilterOptions(column).Contains(selected)) throw new ArgumentOutOfRangeException(nameof(op));
            var first = Unary(selected) ? null : ParseBound(column, value);
            var second = RangeOperator(selected) ? ParseBound(column, secondValue) : null;
            if (!Unary(selected) && Missing(first)) throw new ArgumentException("Invalid filter value.", nameof(value));
            if (RangeOperator(selected) && Missing(second)) throw new ArgumentException("Invalid upper bound.", nameof(secondValue));
            next = new FilterDescriptor(propertyName, selected, first, second);
        }
        _draftFilters.Remove(column);
        return ApplyColumnFilterAsync(column, next, immediate: true);
    }

    private async Task ApplyColumnFilterAsync(OmniDataGridColumn<TItem> col, FilterDescriptor? next, bool immediate = false)
    {
        if (_filters.GetValueOrDefault(col) == next)
        {
            StateHasChanged();
            return;
        }
        if (next is null) _filters.Remove(col);
        else _filters[col] = next;
        _page = 0;
        _shapeMutation++;
        await CheckResultScopeAsync();
        if (!immediate && DataProvider is not null && DebounceMs > 0) ScheduleDebouncedApply();
        else await ApplyAndRenderAsync();
        await NotifyViewStateChangedAsync();
    }

    private static object? ParseBound(OmniDataGridColumn<TItem> column, string? text)
    {
        if (string.IsNullOrWhiteSpace(text)) return null;
        var culture = CultureInfo.InvariantCulture;
        return column.FilterType switch
        {
            ColumnFilterType.Number => decimal.TryParse(text, NumberStyles.Float, culture, out var number) ? number : null,
            ColumnFilterType.Date => DateTime.TryParse(text, culture, DateTimeStyles.None, out var date) ? date.Date : null,
            ColumnFilterType.Boolean => bool.TryParse(text, out var flag) ? flag : null,
            ColumnFilterType.Select when column.DistinctProvider is not null =>
                column.ParseFilterKey is null ? text : column.ParseFilterKey(text),
            ColumnFilterType.Select => column.FilterSelectOptions?.FirstOrDefault(option => Convert.ToString(option, culture) == text),
            _ => text
        };
    }

    private static int ConditionCount(DataFilterQueryGroup? group) =>
        group?.Rules.Sum(rule => rule.Group is null ? 1 : ConditionCount(rule.Group)) ?? 0;
}
