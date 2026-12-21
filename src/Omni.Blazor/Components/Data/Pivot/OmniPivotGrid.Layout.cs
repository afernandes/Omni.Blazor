using System.Text.Json;
using Omni.Blazor.Serialization;
using Microsoft.AspNetCore.Components;
using Omni.Blazor.Models;

namespace Omni.Blazor.Components;

public partial class OmniPivotGrid<TItem>
{
    /// <summary>Enable explicit browser save and restore. Use unique stable titles and scope the key per user.</summary>
    [Parameter] public string? LayoutKey { get; set; }

    private readonly Dictionary<OmniPivotFieldBase<TItem>, int> _positions = [];
    private readonly Dictionary<OmniPivotValue<TItem>, AggregateFunction> _functions = [];
    private static readonly AggregateFunction[] Functions = Enum.GetValues<AggregateFunction>();
    private int _configurationVersion;
    private bool _layoutBusy;
    private string? _layoutStatus;

    private void Forget(OmniPivotFieldBase<TItem> field)
    {
        _configurationVersion++;
        _members.Remove(field);
        _filterAxis.Remove(field);
        _hidden.Remove(field);
        _moved.Remove(field);
        _positions.Remove(field);
        if (field == _dragged) _dragged = null;
        if (field == _sortMeasure) _sortMeasure = null;
        if (field is OmniPivotValue<TItem> measure) _functions.Remove(measure);
    }

    private int Position(OmniPivotFieldBase<TItem> field) =>
        AllowConfiguration ? _positions.GetValueOrDefault(field, int.MaxValue) : int.MaxValue;

    private AggregateFunction Function(OmniPivotValue<TItem> measure) =>
        AllowConfiguration ? _functions.GetValueOrDefault(measure, measure.Aggregate) : measure.Aggregate;

    private string FunctionName(AggregateFunction function) => function switch
    {
        AggregateFunction.Sum => Texts.PivotSum,
        AggregateFunction.Count => Texts.PivotCount,
        AggregateFunction.Average => Texts.PivotAverage,
        AggregateFunction.Min => Texts.PivotMin,
        AggregateFunction.Max => Texts.PivotMax,
        _ => throw new ArgumentOutOfRangeException(nameof(function))
    };

    private Task ChangeFunctionAsync(OmniPivotValue<TItem> measure, AggregateFunction function)
    {
        if (!AllowConfiguration || !Enum.IsDefined(function) || !_registeredValues.Contains(measure))
            return Task.CompletedTask;
        _functions[measure] = function;
        return ConfigurationChangedAsync();
    }

    private List<OmniPivotFieldBase<TItem>> Peers(OmniPivotFieldBase<TItem> field) =>
        (field is OmniPivotValue<TItem> ? Measures.Cast<OmniPivotFieldBase<TItem>>() :
            Dimensions.Where(x => IsRowAxis(x) == IsRowAxis(field) && _filterAxis.Contains(x) == _filterAxis.Contains(field))).Where(x => !_hidden.Contains(x)).ToList();

    private Task ShiftAsync(OmniPivotFieldBase<TItem> field, int offset)
    {
        var peers = Peers(field);
        var from = peers.IndexOf(field);
        var to = from + offset;
        if (!AllowConfiguration || from < 0 || to < 0 || to >= peers.Count) return Task.CompletedTask;
        (peers[from], peers[to]) = (peers[to], peers[from]);
        for (int i = 0; i < peers.Count; i++) _positions[peers[i]] = i;
        return ConfigurationChangedAsync();
    }

    /// <summary>Snapshot the current axes, measures, functions and filter.</summary>
    public PivotConfiguration CaptureLayout() => CurrentConfiguration() ??
        throw new InvalidOperationException("Enable AllowConfiguration before capturing a layout.");

    /// <summary>Restore only compatible layouts. Invalid or ambiguous names leave the current matrix unchanged.</summary>
    public async Task<bool> ApplyLayoutAsync(PivotConfiguration layout)
    {
        if (_aggregateDisposed || !AllowConfiguration ||
            layout is not { Rows.Count: > 0, Columns: not null, Measures.Count: > 0, Aggregates: not null } ||
            layout.Filters is null || layout.Rows.Count + layout.Columns.Count + layout.Filters.Count > MaxDimensions ||
            layout.Filters.Values.Any(values => values is null || values.Any(value => value is null)) ||
            (layout.Aggregates.Count != 0 && layout.Aggregates.Count != layout.Measures.Count) ||
            layout.Aggregates.Any(function => !Enum.IsDefined(function))) return false;
        var fields = new Dictionary<string, OmniPivotFieldBase<TItem>>(StringComparer.Ordinal);
        foreach (var field in AvailableFields)
            if (!fields.TryAdd(FieldName(field), field)) return false;
        var names = layout.Rows.Concat(layout.Columns).Concat(layout.Measures).Concat(layout.Filters.Keys).ToArray();
        if (names.Distinct().Count() != names.Length || names.Any(name => name is null || !fields.ContainsKey(name)) ||
            layout.Rows.Concat(layout.Columns).Concat(layout.Filters.Keys).Any(name => fields[name] is OmniPivotValue<TItem>) ||
            layout.Measures.Any(name => fields[name] is not OmniPivotValue<TItem>) ||
            (layout.OrderBy is not null && !layout.Measures.Contains(layout.OrderBy))) return false;
        _rowTotals = layout.RowTotals;
        _columnTotals = layout.ColumnTotals;
        _subtotals = layout.Subtotals;
        _members.Clear();
        _filterAxis.Clear();
        _positions.Clear();
        _hidden.Clear();
        _moved.Clear();
        _functions.Clear();
        foreach (var (name, field) in fields)
        {
            int index = Array.IndexOf(names, name);
            if (index < 0) { _hidden.Add(field); continue; }
            _positions[field] = index;
            if (field is OmniPivotValue<TItem> measure)
            {
                if (layout.Aggregates.Count > 0)
                    _functions[measure] = layout.Aggregates[index - layout.Rows.Count - layout.Columns.Count];
            }
            else if (layout.Filters.TryGetValue(name, out var members))
            {
                _filterAxis.Add(field);
                _members[field] = new(members, StringComparer.Ordinal);
            }
            else if ((field is OmniPivotRow<TItem>) != layout.Rows.Contains(name)) _moved.Add(field);
        }
        _filter = layout.Search;
        _sortMeasure = layout.OrderBy is null ? null : (OmniPivotValue<TItem>)fields[layout.OrderBy];
        _descending = layout.Descending;
        await ConfigurationChangedAsync();
        return true;
    }

    private async Task PersistLayoutAsync(bool save)
    {
        if (_layoutBusy || string.IsNullOrWhiteSpace(LayoutKey)) return;
        _layoutBusy = true;
        var key = LayoutKey;
        var version = _configurationVersion;
        try
        {
            bool success = save ? await LayoutStorage.SavePivotAsync(key, CaptureLayout()) :
                await LayoutStorage.LoadPivotAsync(key) is { } layout && key == LayoutKey &&
                version == _configurationVersion && await ApplyLayoutAsync(layout);
            if (!_aggregateDisposed && key == LayoutKey)
                _layoutStatus = success ? save ? Texts.GridViewSaved : Texts.GridViewApplied : Texts.GridViewUnavailable;
        }
        finally { _layoutBusy = false; }
    }

    private const int MaxLayoutLength = 65_536;

    /// <summary>Share field names, filters and presentation settings without source records.</summary>
    public string ExportLayoutJson()
    {
        var json = JsonSerializer.Serialize(CaptureLayout(), OmniJsonSerializerContext.Default.PivotConfiguration);
        return json.Length <= MaxLayoutLength ? json : throw new InvalidOperationException("Pivot layout exceeds 64 Ki characters.");
    }

    /// <summary>Apply a bounded JSON layout only after validating its fields against this grid.</summary>
    public async Task<bool> ImportLayoutJsonAsync(string json)
    {
        if (string.IsNullOrWhiteSpace(json) || json.Length > MaxLayoutLength) return false;
        PivotConfiguration? layout;
        try { layout = JsonSerializer.Deserialize(json, OmniJsonSerializerContext.Default.PivotConfiguration); }
        catch (JsonException) { return false; }
        return layout is not null && await ApplyLayoutAsync(layout);
    }
}
