using Microsoft.AspNetCore.Components;
using Omni.Blazor.Models;

namespace Omni.Blazor.Components;

public partial class OmniPivotGrid<TItem>
{
    /// <summary>Offer a field chooser, dimension search and row ordering by measure. Remote providers receive the requested configuration.</summary>
    [Parameter] public bool AllowConfiguration { get; set; }

    private readonly List<OmniPivotRow<TItem>> _registeredRows = [];
    private readonly List<OmniPivotColumn<TItem>> _registeredCols = [];
    private readonly List<OmniPivotValue<TItem>> _registeredValues = [];
    private readonly HashSet<OmniPivotFieldBase<TItem>> _moved = [];
    private readonly HashSet<OmniPivotFieldBase<TItem>> _hidden = [];
    private OmniPivotValue<TItem>? _sortMeasure;
    private bool _descending;
    private string? _filter;

    private IEnumerable<OmniPivotFieldBase<TItem>> AvailableFields =>
        _registeredRows.Cast<OmniPivotFieldBase<TItem>>().Concat(_registeredCols).Concat(_registeredValues);

    private string FieldName(OmniPivotFieldBase<TItem> field)
    {
        if (!string.IsNullOrWhiteSpace(field.Title)) return field.Title;
        return field switch
        {
            OmniPivotRow<TItem> row => $"{Texts.PivotRows} {_registeredRows.IndexOf(row) + 1}",
            OmniPivotColumn<TItem> col => $"{Texts.PivotColumns} {_registeredCols.IndexOf(col) + 1}",
            OmniPivotValue<TItem> measure => $"{measure.Aggregate} {_registeredValues.IndexOf(measure) + 1}",
            _ => string.Empty
        };
    }

    private void ConfigureFields()
    {
        _rows.Clear();
        _cols.Clear();
        _values.Clear();
        foreach (var field in Dimensions)
        {
            if (AllowConfiguration && (_hidden.Contains(field) || _filterAxis.Contains(field))) continue;
            (IsRowAxis(field) ? _rows : _cols).Add(field);
        }
        _values.AddRange(Measures.Where(x => !AllowConfiguration || !_hidden.Contains(x)));
    }

    private IEnumerable<OmniPivotFieldBase<TItem>> Dimensions =>
        _registeredRows.Cast<OmniPivotFieldBase<TItem>>().Concat(_registeredCols).OrderBy(Position);

    private IEnumerable<OmniPivotValue<TItem>> Measures => _registeredValues.OrderBy(Position);

    private bool IsRowAxis(OmniPivotFieldBase<TItem> field) =>
        (!AllowConfiguration || !_filterAxis.Contains(field)) &&
        ((field is OmniPivotRow<TItem>) != (AllowConfiguration && _moved.Contains(field)));

    private Task MoveAxisAsync(OmniPivotFieldBase<TItem> field)
    {
        if (!AllowConfiguration || _hidden.Contains(field) || IsLastRequired(field) || !Dimensions.Contains(field))
            return Task.CompletedTask;
        return PlaceAsync(field, !IsRowAxis(field));
    }

    private Task PlaceAsync(OmniPivotFieldBase<TItem> field, bool? rows)
    {
        if (!AllowConfiguration || !Dimensions.Contains(field) || _hidden.Contains(field) || IsLastRequired(field))
            return Task.CompletedTask;
        _members.Remove(field);
        if (rows is null) _filterAxis.Add(field);
        else _filterAxis.Remove(field);
        if (rows.HasValue && (field is OmniPivotRow<TItem>) != rows.Value) _moved.Add(field);
        else _moved.Remove(field);
        return ConfigurationChangedAsync();
    }

    private bool IsLastRequired(OmniPivotFieldBase<TItem> field) => !_hidden.Contains(field) && field switch
    {
        _ when IsRowAxis(field) => Dimensions.Count(x => IsRowAxis(x) && !_hidden.Contains(x)) <= 1,
        OmniPivotValue<TItem> => _registeredValues.Count(x => !_hidden.Contains(x)) <= 1,
        _ => false
    };

    private IEnumerable<int> SortChoices => _registeredValues.SelectMany((v, i) =>
        _hidden.Contains(v) ? Array.Empty<int>() : new[] { i + 1, -i - 1 }).Prepend(0);

    private int SortIndex => _sortMeasure is null ? 0 : (_registeredValues.IndexOf(_sortMeasure) + 1) * (_descending ? -1 : 1);

    private string SortTitle(int index) => index == 0 ? Texts.ChartCategory :
        $"{FieldName(_registeredValues[Math.Abs(index) - 1])} {(index < 0 ? "↓" : "↑")}";

    private Task SortAsync(int index)
    {
        if (!SortChoices.Contains(index)) return Task.CompletedTask;
        _sortMeasure = index == 0 ? null : _registeredValues[Math.Abs(index) - 1];
        _descending = index < 0;
        return ConfigurationChangedAsync();
    }

    private Task FilterAsync(string? text)
    {
        _filter = text;
        return ConfigurationChangedAsync();
    }

    private Task ToggleFieldAsync(OmniPivotFieldBase<TItem> field, bool enabled)
    {
        if (!enabled && IsLastRequired(field)) return Task.CompletedTask;
        if (enabled) _hidden.Remove(field);
        else _hidden.Add(field);
        if (_hidden.Contains(field) && _sortMeasure == field) _sortMeasure = null;
        return ConfigurationChangedAsync();
    }

    private Task ConfigurationChangedAsync()
    {
        _configurationVersion++;
        _collapsedRows.Clear();
        _collapsedCols.Clear();
        _aggregateParents.Clear();
        _aggregateParent = null;
        _aggregatePageIndex = 0;
        MarkDirty();
        return AggregateProvider is null ? Task.CompletedTask : RefreshAggregatesAsync();
    }

    private PivotConfiguration? CurrentConfiguration() => !AllowConfiguration ? null : new(
        Dimensions.Where(x => IsRowAxis(x) && !_hidden.Contains(x)).Select(FieldName).ToArray(),
        Dimensions.Where(x => !IsRowAxis(x) && !_filterAxis.Contains(x) && !_hidden.Contains(x)).Select(FieldName).ToArray(),
        Measures.Where(x => !_hidden.Contains(x)).Select(FieldName).ToArray(),
        _filter?.Trim(), SortIndex == 0 ? null : FieldName(_sortMeasure!), _descending)
    {
        RowTotals = RowsTotalVisible,
        ColumnTotals = ColumnsTotalVisible,
        Subtotals = _subtotals,
        Filters = Dimensions.Where(x => _filterAxis.Contains(x) && !_hidden.Contains(x))
            .ToDictionary(FieldName, x => SelectedMembers(x).ToArray(), StringComparer.Ordinal),
        Aggregates = Measures.Where(x => !_hidden.Contains(x)).Select(Function).ToArray()
    };

    private static readonly bool[] AxisTargets = [true, false];
    private OmniPivotFieldBase<TItem>? _dragged;

    private readonly HashSet<OmniPivotFieldBase<TItem>> _filterAxis = [];

    private Task DropDimensionAsync(bool? rows)
    {
        var field = _dragged;
        _dragged = null;
        if (field is null || (rows is null ? _filterAxis.Contains(field) :
            !_filterAxis.Contains(field) && IsRowAxis(field) == rows)) return Task.CompletedTask;
        return PlaceAsync(field, rows);
    }

    private Task DropMeasureAsync(OmniPivotValue<TItem> target)
    {
        var source = _dragged;
        _dragged = null;
        if (source is not OmniPivotValue<TItem> measure || measure == target) return Task.CompletedTask;
        var peers = Peers(target);
        if (!peers.Contains(measure) || !peers.Contains(target)) return Task.CompletedTask;
        return ShiftAsync(measure, peers.IndexOf(target) - peers.IndexOf(measure));
    }

    private Task ResetConfigurationAsync()
    {
        _rowTotals = _columnTotals = null;
        _subtotals = false;
        _members.Clear();
        _filterAxis.Clear();
        _positions.Clear();
        _functions.Clear();
        _hidden.Clear();
        _moved.Clear();
        _dragged = null;
        _filter = null;
        _sortMeasure = null;
        _descending = false;
        _layoutStatus = null;
        return ConfigurationChangedAsync();
    }

    /// <summary>Member captions by unique dimension title for remote filtering.</summary>
    [Parameter] public IReadOnlyDictionary<string, string[]>? FilterOptions { get; set; }

    private readonly Dictionary<OmniPivotFieldBase<TItem>, HashSet<string>> _members = [];

    private IEnumerable<string> SelectedMembers(OmniPivotFieldBase<TItem> field) =>
        _members.TryGetValue(field, out var members) ? members : [];

    private IEnumerable<string> Options(OmniPivotFieldBase<TItem> field)
    {
        if (AggregateProvider is not null) return FilterOptions?.GetValueOrDefault(FieldName(field)) ?? [];
        if (Data is null || Data.Count > MaxDataItems || LimitExceeded) return [];
        return Data.Select(item => field.KeyText(field.GetValue(item))).Distinct(StringComparer.Ordinal).Order().ToArray();
    }

    private Task SelectMembersAsync(OmniPivotFieldBase<TItem> field, IEnumerable<string>? values)
    {
        if (!AllowConfiguration || !_filterAxis.Contains(field)) return Task.CompletedTask;
        _members[field] = new(values ?? [], StringComparer.Ordinal);
        return ConfigurationChangedAsync();
    }

    private bool? _rowTotals, _columnTotals;
    private bool _subtotals;
    private bool RowsTotalVisible => AllowConfiguration ? _rowTotals ?? ShowRowTotals : ShowRowTotals;
    private bool ColumnsTotalVisible => AllowConfiguration ? _columnTotals ?? ShowColumnTotals : ShowColumnTotals;
}
