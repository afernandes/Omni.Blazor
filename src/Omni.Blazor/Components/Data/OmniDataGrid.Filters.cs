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

    private DataFilterSchema<TItem>? _lastSchema;
    private DataFilterQuery<TItem>? _lastAdvanced;
    private Func<TItem, bool>? _advancedPredicate;

    private void PrepareAdvancedFilter()
    {
        if (AdvancedFilter == _lastAdvanced && FilterSchema == _lastSchema) return;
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
        column.FilterOperators is { Length: > 0 } options ? options : DataFilterOperatorDefaults.For(column.FilterType);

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

    private IEnumerable<object>? DistinctKeys(OmniDataGridColumn<TItem> column)
    {
        if (column.FilterOptionsProvider is not null) return null;
        return (column.FilterSelectOptions ?? Data?.Select(item => FilterKey(column, item)).OfType<object>()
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

    private async Task ApplyColumnFilterAsync(OmniDataGridColumn<TItem> col, FilterDescriptor? next)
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
        if (DataProvider is not null && DebounceMs > 0) ScheduleDebouncedApply();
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
            ColumnFilterType.Select when column.FilterOptionsProvider is not null =>
                column.ParseFilterKey is null ? text : column.ParseFilterKey(text),
            ColumnFilterType.Select => column.FilterSelectOptions?.FirstOrDefault(option => Convert.ToString(option, culture) == text),
            _ => text
        };
    }
}
