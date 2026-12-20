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
            if (AllowConfiguration && _hidden.Contains(field)) continue;
            (IsRowAxis(field) ? _rows : _cols).Add(field);
        }
        _values.AddRange(Measures.Where(x => !AllowConfiguration || !_hidden.Contains(x)));
    }

    private IEnumerable<OmniPivotFieldBase<TItem>> Dimensions =>
        _registeredRows.Cast<OmniPivotFieldBase<TItem>>().Concat(_registeredCols).OrderBy(Position);

    private IEnumerable<OmniPivotValue<TItem>> Measures => _registeredValues.OrderBy(Position);

    private bool IsRowAxis(OmniPivotFieldBase<TItem> field) =>
        (field is OmniPivotRow<TItem>) != (AllowConfiguration && _moved.Contains(field));

    private Task MoveAxisAsync(OmniPivotFieldBase<TItem> field)
    {
        if (!AllowConfiguration || _hidden.Contains(field) || IsLastRequired(field) || !Dimensions.Contains(field))
            return Task.CompletedTask;
        if (!_moved.Remove(field)) _moved.Add(field);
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
        Dimensions.Where(x => !IsRowAxis(x) && !_hidden.Contains(x)).Select(FieldName).ToArray(),
        Measures.Where(x => !_hidden.Contains(x)).Select(FieldName).ToArray(),
        _filter?.Trim(), SortIndex == 0 ? null : FieldName(_sortMeasure!), _descending)
    {
        Aggregates = Measures.Where(x => !_hidden.Contains(x)).Select(Function).ToArray()
    };

    private static readonly bool[] AxisTargets = [true, false];
    private OmniPivotFieldBase<TItem>? _dragged;

    private Task DropDimensionAsync(bool rows)
    {
        var field = _dragged;
        _dragged = null;
        return field is null || IsRowAxis(field) == rows ? Task.CompletedTask : MoveAxisAsync(field);
    }
}
