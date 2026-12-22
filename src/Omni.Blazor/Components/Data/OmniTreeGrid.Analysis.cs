using Microsoft.AspNetCore.Components;
using Omni.Blazor.Models;

namespace Omni.Blazor.Components;

public partial class OmniTreeGrid<TItem>
{
    /// <summary>Show per-column filtering, sibling sorting and grouping for the local view.</summary>
    [Parameter] public bool AllowAnalysis { get; set; }

    private TreeGridFilterGroup[] _criteria = [];
    private FilterLogic _logic;
    private readonly Dictionary<string, TreeGridFilterGroup> _drafts = new(StringComparer.Ordinal);
    private bool Filtering => QueryProvider is null && (Filter is not null || _criteria.Length != 0);
    private bool CanAnalyze => !IsDisposed && !_committing && _pending.Count == 0 && _editKey is null && !_changing && _searchRows is null && _search is null;
    private static readonly object[] TruthOptions = [true, false];
    private static readonly FilterLogic[] Connectors = [FilterLogic.And, FilterLogic.Or];

    private OmniTreeGridColumn<TItem>? Field(string name)
    {
        foreach (var column in _columns)
            if (column.Identity == name && (column.Property is not null || column.TextSelector is not null))
                return column;
        return null;
    }

    private object? ReadField(string name, TItem item)
    {
        var field = Field(name);
        return field?.Property is { } read ? read(item) : field?.GetText(item);
    }

    /// <summary>Combine typed column rules with AND. Names are unique column identifiers. Distinct values within a rule use OR.</summary>
    public bool SetColumnFilters(params FilterDescriptor[] filters)
    {
        if (filters is null || filters.Any(rule => rule is null)) return false;
        return SetFilterGroups(FilterLogic.And, filters.GroupBy(rule => rule.Property)
            .Select(group => new TreeGridFilterGroup(FilterLogic.And, group.ToArray())).ToArray());
    }

    /// <summary>Combine per-column groups with AND or OR. Invalid rules leave the previous query untouched.</summary>
    public bool SetFilterGroups(FilterLogic logic, params TreeGridFilterGroup[] groups)
    {
        if (!CanAnalyze || !Enum.IsDefined(logic) || groups is null || groups.Length > _columns.Count) return false;
        var fields = new HashSet<string>(StringComparer.Ordinal);
        foreach (var group in groups)
        {
            if (group?.Rules is not { Count: > 0 } || !Enum.IsDefined(group.Logic) ||
                group.Rules[0] is not { } first || !ValidField(first.Property) || !fields.Add(first.Property)) return false;
            foreach (var rule in group.Rules)
                if (rule is null || rule.Property != first.Property || !Enum.IsDefined(rule.Operator) ||
                    (IsRange(rule) && (rule.Value is null || rule.SecondValue is null))) return false;
        }
        _collapsed.Clear();
        _logic = logic;
        _criteria = groups.Select(CopyGroup).ToArray();
        _drafts.Clear();
        foreach (var group in _criteria) _drafts[group.Rules[0].Property] = group;
        RefreshAnalysis();
        StateHasChanged();
        return true;
    }

    private static TreeGridFilterGroup CopyGroup(TreeGridFilterGroup group) => group with
    {
        Rules = group.Rules.Select(rule => rule with { Values = rule.Values?.ToArray() }).ToArray()
    };

    private bool ValidField(string title) => !string.IsNullOrWhiteSpace(title) &&
        Field(title) is not null && _columns.Count(column => column.Identity == title) == 1;

    private bool MatchesCriteria(TItem item)
    {
        if (Filter?.Invoke(item) == false) return false;
        foreach (var group in _criteria)
        {
            var name = group.Rules[0].Property;
            var actual = ReadField(name, item);
            bool date = Field(name)?.FilterType == ColumnFilterType.Date;
            if (date) actual = GridFilterRules.DateValue(actual);
            bool matched = group.Logic == FilterLogic.And;
            foreach (var rule in group.Rules)
            {
                matched = rule.Values is { } choices
                    ? choices.Any(choice => MatchesValue(actual, FilterOperator.Equals, choice, null))
                    : MatchesValue(actual, rule.Operator, date ? GridFilterRules.DateValue(rule.Value) : rule.Value,
                        date ? GridFilterRules.DateValue(rule.SecondValue) : rule.SecondValue);
                if (matched == (group.Logic == FilterLogic.Or)) break;
            }
            if (matched == (_logic == FilterLogic.Or)) return matched;
        }
        return _logic == FilterLogic.And;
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
        InvalidateSummary();
        ResetViewport();
        ApplyAnalysis();
        if (QueryProvider is not null) ResetRoots();
        else _hierarchy.RefreshView();
    }

    private void ApplyAnalysis()
    {
        _hierarchy.Filter = QueryProvider is not null ? null : _criteria.Length == 0 ? Filter : MatchesCriteria;
        _hierarchy.SortLevel = QueryProvider is not null ? null : _sorts.Length == 0 ? LevelComparer : CompareLevel;
        _hierarchy.GroupOrder = QueryProvider is not null || _groups.Length == 0 ? null : OrderGroups;
        _hierarchy.ProjectRows = _groups.Length == 0 ? null : ProjectGroups;
    }

    private static bool IsRange(FilterDescriptor rule) =>
        rule.Operator is FilterOperator.Between or FilterOperator.NotBetween;

    private static IReadOnlyList<FilterOperator> OperatorsFor(ColumnFilterType type) =>
        GridFilterRules.Operators(type);

    private static FilterDescriptor NewRule(OmniTreeGridColumn<TItem> field) =>
        new(field.Identity, OperatorsFor(field.FilterType)[0], field.FilterType == ColumnFilterType.Text ? "" : null);

    private TreeGridFilterGroup Draft(OmniTreeGridColumn<TItem> field) =>
        _drafts.GetValueOrDefault(field.Identity) ?? new(FilterLogic.And, [NewRule(field)]);

    private void ChangeRule(OmniTreeGridColumn<TItem> field, int index, FilterDescriptor rule)
    {
        var draft = Draft(field);
        var rules = draft.Rules.ToArray();
        rules[index] = rule;
        _drafts[field.Identity] = draft with { Rules = rules };
    }

    private void ApplyCriterion(OmniTreeGridColumn<TItem> field, bool clear)
    {
        var title = field.Identity;
        var next = _criteria.Where(group => group.Rules[0].Property != title).ToList();
        if (!clear) next.Add(Draft(field));
        var keep = _drafts.Where(pair => pair.Key != title).ToArray();
        if (SetFilterGroups(_logic, next.ToArray()))
            foreach (var pair in keep) _drafts[pair.Key] = pair.Value;
    }

    private string LogicLabel(FilterLogic logic) => logic == FilterLogic.And ? Texts.And : Texts.Or;
    private string ChoiceLabel(object value) => value is bool flag ? flag ? Texts.Yes : Texts.No : value?.ToString() ?? "";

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

    private bool ValidSorts(SortDescriptor[]? sorts) => sorts is not null && sorts.Length <= _columns.Count &&
        sorts.All(sort => sort is not null && ValidField(sort.Property) &&
            sort.Direction is SortDirection.Ascending or SortDirection.Descending) &&
        ValidNames(sorts.Select(sort => sort.Property).ToArray());

    /// <summary>Sort siblings by ordered column identifiers, using LevelComparer for ties. An empty array clears sorting.</summary>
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
}
