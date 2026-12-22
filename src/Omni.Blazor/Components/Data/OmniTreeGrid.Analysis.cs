using Microsoft.AspNetCore.Components;
using Omni.Blazor.Models;

namespace Omni.Blazor.Components;

public partial class OmniTreeGrid<TItem>
{
    /// <summary>Show per-column filtering, sibling sorting and grouping for the local view.</summary>
    [Parameter] public bool AllowAnalysis { get; set; }

    private FilterDescriptor[] _criteria = [];
    private readonly Dictionary<string, FilterDescriptor> _filterDrafts = new(StringComparer.Ordinal);
    private bool Filtering => Filter is not null || _criteria.Length != 0;
    private bool CanAnalyze => !IsDisposed && !_committing && _pending.Count == 0 && _editKey is null && !_changing && _searchRows is null && _search is null;
    private static readonly FilterOperator[] Operators = Enum.GetValues<FilterOperator>();

    private OmniTreeGridColumn<TItem>? Field(string name) =>
        _columns.Find(column => column.Title == name && (column.Property is not null || column.TextSelector is not null));

    private object? ReadField(string name, TItem item)
    {
        var field = Field(name);
        return field?.Property is { } read ? read(item) : field?.GetText(item);
    }

    /// <summary>Combine typed column rules with AND. Names are unique column titles. Distinct values within a rule use OR.</summary>
    public bool SetColumnFilters(params FilterDescriptor[] filters)
    {
        if (!CanAnalyze || filters is null || filters.Any(rule => rule is null ||
            !ValidField(rule.Property) || !Enum.IsDefined(rule.Operator) ||
            (rule.Operator is FilterOperator.Between or FilterOperator.NotBetween &&
                (rule.Value is null || rule.SecondValue is null)))) return false;
        _criteria = filters.Select(rule => rule with { Values = rule.Values?.ToArray() }).ToArray();
        _filterDrafts.Clear();
        foreach (var rule in _criteria) _filterDrafts[rule.Property] = rule;
        RefreshAnalysis();
        StateHasChanged();
        return true;
    }

    private bool ValidField(string title) => !string.IsNullOrWhiteSpace(title) &&
        Field(title) is not null && _columns.Count(column => column.Title == title) == 1;

    private bool MatchesCriteria(TItem item)
    {
        if (Filter?.Invoke(item) == false) return false;
        foreach (var rule in _criteria)
        {
            var actual = ReadField(rule.Property, item);
            if (rule.Values is { } choices)
            {
                if (!choices.Any(choice => MatchesValue(actual, FilterOperator.Equals, choice, null))) return false;
            }
            else if (!MatchesValue(actual, rule.Operator, rule.Value, rule.SecondValue)) return false;
        }
        return true;
    }

    private bool MatchesValue(object? actual, FilterOperator op, object? expected, object? upper)
    {
        if (actual is decimal amount && decimal.TryParse(Convert.ToString(expected, FormattingCulture),
            System.Globalization.NumberStyles.Number, FormattingCulture, out var value))
        {
            if (op is FilterOperator.Between or FilterOperator.NotBetween)
            {
                if (!decimal.TryParse(Convert.ToString(upper, FormattingCulture),
                    System.Globalization.NumberStyles.Number, FormattingCulture, out var end)) return false;
                return (amount >= value && amount <= end) == (op == FilterOperator.Between);
            }
            return op switch
            {
                FilterOperator.Equals => amount == value,
                FilterOperator.NotEquals => amount != value,
                FilterOperator.LessThan => amount < value,
                FilterOperator.GreaterThan => amount > value,
                FilterOperator.LessOrEqual => amount <= value,
                FilterOperator.GreaterOrEqual => amount >= value,
                _ => DataFilterEvaluator.Matches(actual, op, expected, upper)
            };
        }
        return DataFilterEvaluator.Matches(actual, op, expected, upper);
    }

    private void RefreshAnalysis()
    {
        ResetViewport();
        _hierarchy.Filter = _criteria.Length == 0 ? Filter : MatchesCriteria;
        _hierarchy.SortLevel = _sorts.Length == 0 && _group is null ? LevelComparer : CompareLevel;
        _hierarchy.RefreshView();
    }

    private void ApplyCriterion(string title, bool clear)
    {
        var next = _criteria.Where(rule => rule.Property != title).ToList();
        if (!clear) next.Add(_filterDrafts.GetValueOrDefault(title) ?? new(title, FilterOperator.Contains, ""));
        SetColumnFilters(next.ToArray());
    }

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

    private SortDescriptor[] _sorts = [];
    private string? _group;

    private bool ValidSorts(SortDescriptor[]? sorts) => sorts is not null && sorts.Length <= _columns.Count &&
        sorts.All(sort => sort is not null && ValidField(sort.Property) &&
            sort.Direction is SortDirection.Ascending or SortDirection.Descending) &&
        ValidNames(sorts.Select(sort => sort.Property).ToArray());

    /// <summary>Sort siblings by ordered column titles, using LevelComparer for ties. An empty array clears sorting.</summary>
    public bool SetSorts(params SortDescriptor[] sorts)
    {
        if (!CanAnalyze || !ValidSorts(sorts)) return false;
        _sorts = [.. sorts];
        RefreshAnalysis();
        PreferencesChanged();
        StateHasChanged();
        return true;
    }

    private void ToggleSort(string title)
    {
        var sorts = _sorts.ToList();
        int index = sorts.FindIndex(sort => sort.Property == title);
        if (index < 0) sorts.Add(new(title, SortDirection.Ascending));
        else if (sorts[index].Direction == SortDirection.Ascending) sorts[index] = new(title, SortDirection.Descending);
        else sorts.RemoveAt(index);
        SetSorts(sorts.ToArray());
    }

    private IComparer<TItem> CompareLevel(int level)
    {
        var fallback = LevelComparer?.Invoke(level);
        return Comparer<TItem>.Create((left, right) =>
        {
            if (_group is not null)
            {
                int group = StringComparer.OrdinalIgnoreCase.Compare(GroupLabel(left), GroupLabel(right));
                if (group != 0) return group;
            }
            foreach (var sort in _sorts)
            {
                var x = ReadField(sort.Property, left);
                var y = ReadField(sort.Property, right);
                int comparison = x is null ? y is null ? 0 : -1 : y is null ? 1 :
                    x is string || x.GetType() != y.GetType() || x is not IComparable comparable
                        ? StringComparer.OrdinalIgnoreCase.Compare(x.ToString(), y.ToString())
                        : comparable.CompareTo(y);
                if (comparison != 0) return sort.Direction == SortDirection.Descending ? -Math.Sign(comparison) : comparison;
            }
            return fallback?.Compare(left, right) ?? 0;
        });
    }

    /// <summary>Group siblings independently by displayed field value. Null restores normal sibling order.</summary>
    public bool GroupByColumn(string? title)
    {
        if (!CanAnalyze || (title is not null && !ValidField(title))) return false;
        _group = title;
        RefreshAnalysis();
        StateHasChanged();
        return true;
    }

    private string GroupLabel(TItem item) => Convert.ToString(ReadField(_group!, item), FormattingCulture) ?? "";

    private Dictionary<int, (string Label, int Count)>? GroupStarts()
    {
        if (_group is null || _searchRows is not null) return null;
        var groups = new Dictionary<int, (string Label, int Count)>();
        var path = new List<int>();
        foreach (var row in Rows)
        {
            if (path.Count > row.Level + 1) path.RemoveRange(row.Level + 1, path.Count - row.Level - 1);
            var label = GroupLabel(row.Item);
            if (path.Count == row.Level || !StringComparer.OrdinalIgnoreCase.Equals(groups[path[row.Level]].Label, label))
            {
                if (path.Count == row.Level) path.Add(row.Index);
                else path[row.Level] = row.Index;
                groups[row.Index] = (label, 1);
            }
            else
            {
                int start = path[row.Level];
                groups[start] = (label, groups[start].Count + 1);
            }
        }
        return groups;
    }
}
