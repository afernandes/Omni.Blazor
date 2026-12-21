using System.Globalization;
using Microsoft.AspNetCore.Components;
using Omni.Blazor.Models;
using Omni.Blazor.Utilities;

namespace Omni.Blazor.Components;

public partial class OmniPivotGrid<TItem>
{
    /// <summary>Flat data source to pivot.</summary>
    [Parameter] public IReadOnlyList<TItem>? Data { get; set; }

    /// <summary>Maximum input records aggregated locally. Default 50,000.</summary>
    [Parameter] public int MaxDataItems { get; set; } = 50_000;

    /// <summary>Maximum dimension depth across both axes. Default 8.</summary>
    [Parameter] public int MaxDimensions { get; set; } = 8;

    /// <summary>Maximum materialized cells including measures. Default 100,000.</summary>
    [Parameter] public int MaxCells { get; set; } = 100_000;

    /// <summary>Message displayed when local aggregation exceeds a configured limit.</summary>
    [Parameter] public string? LimitText { get; set; }

    /// <summary>True when the current input exceeds local aggregation limits.</summary>
    public bool LimitExceeded { get; private set; }

    /// <summary>Row dimension declarations (<c>OmniPivotRow</c>).</summary>
    [Parameter] public RenderFragment? Rows { get; set; }

    /// <summary>Column dimension declarations (<c>OmniPivotColumn</c>).</summary>
    [Parameter] public RenderFragment? Columns { get; set; }

    /// <summary>Value/measure declarations (<c>OmniPivotValue</c>).</summary>
    [Parameter] public RenderFragment? Values { get; set; }

    /// <summary>Show local row totals or a selected column of the remote page. Missing values are omitted.</summary>
    [Parameter] public bool ShowChart { get; set; }

    /// <summary>Shows a right-hand totals column (per measure, per row group).</summary>
    [Parameter] public bool ShowRowTotals { get; set; }

    /// <summary>Shows a bottom totals row (per measure, per column group) + grand total.</summary>
    [Parameter] public bool ShowColumnTotals { get; set; }

    /// <summary>Lets the user expand/collapse row and column groups. Default true.</summary>
    [Parameter] public bool AllowDrillDown { get; set; } = true;

    /// <summary>Text shown when there's nothing to pivot.</summary>
    [Parameter] public string? EmptyText { get; set; }

    /// <summary>Label of the totals column/row headers.</summary>
    [Parameter] public string? TotalsText { get; set; }

    /// <summary>Label of the grand-total footer cell.</summary>
    [Parameter] public string? GrandTotalText { get; set; }

    private readonly List<OmniPivotFieldBase<TItem>> _rows = new();
    private readonly List<OmniPivotFieldBase<TItem>> _cols = new();
    private readonly List<OmniPivotValue<TItem>> _values = new();
    private readonly HashSet<string> _collapsedRows = new();
    private readonly HashSet<string> _collapsedCols = new();
    private bool _dirty = true;

    private string RootCss => CssBuilder.Default("omni-pivot").AddClass(Class).Build();

    // ─── Registration ──────────────────────────────────────────────────────
    internal void AddRow(OmniPivotRow<TItem> f) { if (!_registeredRows.Contains(f)) { _registeredRows.Add(f); MarkDirty(); } }
    internal void RemoveRow(OmniPivotRow<TItem> f) { if (_registeredRows.Remove(f)) { Forget(f); MarkDirty(); } }
    internal void AddColumn(OmniPivotColumn<TItem> f) { if (!_registeredCols.Contains(f)) { _registeredCols.Add(f); MarkDirty(); } }
    internal void RemoveColumn(OmniPivotColumn<TItem> f) { if (_registeredCols.Remove(f)) { Forget(f); MarkDirty(); } }
    internal void AddValue(OmniPivotValue<TItem> f) { if (!_registeredValues.Contains(f)) { _registeredValues.Add(f); MarkDirty(); } }
    internal void RemoveValue(OmniPivotValue<TItem> f) { if (_registeredValues.Remove(f)) { Forget(f); MarkDirty(); } }

    private void MarkDirty() { _dirty = true; StateHasChanged(); }

    protected override void OnParametersSet() => _dirty = true;

    private void ToggleCol(string pathKey) { if (!_collapsedCols.Remove(pathKey)) _collapsedCols.Add(pathKey); MarkDirty(); }
    private void ToggleRow(string pathKey) { if (!_collapsedRows.Remove(pathKey)) _collapsedRows.Add(pathKey); MarkDirty(); }

    // ─── Model (render-ready) ──────────────────────────────────────────────
    private bool _empty;
    private bool _localAggregationError;
    private int _rowLevels, _colLevels;
    private List<List<PivotColumnCell>> _colHeaderRows = new();
    private List<PivotNode<TItem>> _visibleColLeaves = new();
    private List<PivotBodyRow> _bodyRows = new();
    private object?[][] _colTotals = System.Array.Empty<object?[]>();
    private object?[] _grand = System.Array.Empty<object?>();

    private void EnsureModel()
    {
        if (!_dirty) return;
        _dirty = false;
        _localAggregationError = false;
        try { BuildModel(); }
        catch (OverflowException error)
        {
            _localAggregationError = true;
            ClearModel();
            TaskObserver.Observe(InvokeAsync(() => AggregationFailed.InvokeAsync(error)), operation: "OmniPivotGrid.AggregationFailed");
        }
    }

    private bool IsColCollapsed(PivotNode<TItem> n) => AllowDrillDown && !n.IsLeaf && _collapsedCols.Contains(n.PathKey);

    private void RejectModel()
    {
        LimitExceeded = true;
        ClearModel();
    }

    private void ClearModel()
    {
        _sources = [];
        _bodyRows.Clear();
        _visibleColLeaves.Clear();
        _colHeaderRows.Clear();
        _colTotals = [];
        _grand = [];
    }
    private bool IsRowCollapsed(PivotNode<TItem> n) => AllowDrillDown && !n.IsLeaf && _collapsedRows.Contains(n.PathKey);

    private void BuildModel()
    {
        _sources = [];
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(MaxDataItems);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(MaxDimensions);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(MaxCells);
        LimitExceeded = false;
        ConfigureFields();
        var data = Data ?? System.Array.Empty<TItem>();
        _rowLevels = _rows.Count;
        _colLevels = _cols.Count;
        var V = _values.Count;

        _empty = data.Count == 0 || _rows.Count == 0 || _values.Count == 0;
        if (_empty) { _bodyRows = new(); _visibleColLeaves = new(); _colHeaderRows = new(); return; }
        if (data.Count > MaxDataItems || _rows.Count + _cols.Count + (AllowConfiguration ? _filterAxis.Count(x => !_hidden.Contains(x)) : 0) > MaxDimensions || _values.Count > MaxCells)
        {
            RejectModel();
            return;
        }

        if (AllowConfiguration && _members.Count > 0)
        {
            var activeFilters = _members.Where(pair => pair.Value.Count > 0 && !_hidden.Contains(pair.Key)).ToArray();
            data = data.Where(item => activeFilters.All(pair =>
                pair.Value.Contains(pair.Key.KeyText(pair.Key.GetValue(item))))).ToArray();
            if (data.Count == 0)
            {
                _empty = true;
                ClearModel();
                return;
            }
        }

        if (AllowConfiguration && !string.IsNullOrWhiteSpace(_filter))
        {
            string term = _filter.Trim();
            var dimensions = _rows.Concat(_cols).ToArray();
            data = data.Where(item => dimensions.Any(field =>
                field.GetValue(item)?.ToString()?.Contains(term, StringComparison.CurrentCultureIgnoreCase) == true)).ToArray();
            if (data.Count == 0)
            {
                _empty = true;
                ClearModel();
                return;
            }
        }

        // Build trees.
        var indices = Enumerable.Range(0, data.Count).ToList();
        var rowTree = BuildLevel(data, indices, _rows, 0, "", null);
        var colTree = _cols.Count == 0
            ? new List<PivotNode<TItem>>()
            : BuildLevel(data, indices, _cols, 0, "", null);

        // Visible (frontier) leaves.
        var rowLeaves = new List<PivotNode<TItem>>();
        foreach (var r in rowTree) CollectRowLeaves(r, rowLeaves);

        _visibleColLeaves = new();
        if (_cols.Count == 0)
        {
            _visibleColLeaves.Add(new PivotNode<TItem> { Indices = indices, PathKey = "" }); // single virtual column
        }
        else
        {
            foreach (var c in colTree) CollectColLeaves(c, _visibleColLeaves);
        }

        // Column header rows (with colspan/rowspan).
        _colHeaderRows = new();
        for (int i = 0; i < _cols.Count; i++) _colHeaderRows.Add(new List<PivotColumnCell>());
        foreach (var c in colTree) FillColHeaders(c, 0, V);

        // ── Aggregation (single bucketed pass) ──
        var C = _visibleColLeaves.Count;
        var R = rowLeaves.Count;
        if ((long)R * C > MaxCells / V)
        {
            RejectModel();
            return;
        }

        // Resolve both axes before aggregation so column and grand totals follow
        // source order even if groups sort differently (floating-point sums).
        // Position belongs to the occurrence, even when distinct items compare equal.
        var positions = new (int Row, int Column)[data.Count];
        for (int ri = 0; ri < R; ri++)
            foreach (var index in rowLeaves[ri].Indices)
                positions[index].Row = ri;
        for (int ci = 0; ci < C; ci++)
            foreach (var index in _visibleColLeaves[ci].Indices)
                positions[index].Column = ci;

        PivotAccumulator[] Measures()
        {
            var result = new PivotAccumulator[V];
            for (int vi = 0; vi < V; vi++) result[vi] = new PivotAccumulator(Function(_values[vi]));
            return result;
        }

        // Project the measure just once per item, including when all totals are shown.
        var cell = new PivotAccumulator[R][][];
        var rowTotal = new PivotAccumulator[R][];
        var groups = new Dictionary<PivotNode<TItem>, PivotAccumulator[]>();
        if (AllowConfiguration && _subtotals)
        {
            foreach (var leaf in rowLeaves)
                for (var node = leaf.Parent; node is not null && !groups.ContainsKey(node); node = node.Parent)
                {
                    if ((long)R * C + groups.Count + 1 > MaxCells / V)
                    {
                        RejectModel();
                        return;
                    }
                    groups.Add(node, Measures());
                }
        }
        var columnTotal = new PivotAccumulator[C][];
        var grandTotal = ColumnsTotalVisible ? Measures() : null;
        if (ColumnsTotalVisible)
            for (int ci = 0; ci < C; ci++) columnTotal[ci] = Measures();

        for (int ri = 0; ri < R; ri++)
        {
            cell[ri] = new PivotAccumulator[C][];
            for (int ci = 0; ci < C; ci++) cell[ri][ci] = Measures();
            rowTotal[ri] = Measures();
        }

        for (int index = 0; index < data.Count; index++)
        {
            var item = data[index];
            var (ri, ci) = positions[index];
            for (int vi = 0; vi < V; vi++)
            {
                var val = _values[vi].GetValue(item);
                if (ci >= 0)
                {
                    cell[ri][ci][vi].Add(val);
                    if (ColumnsTotalVisible) columnTotal[ci][vi].Add(val);
                }
                rowTotal[ri][vi].Add(val);
                grandTotal?[vi].Add(val);
                if (groups.Count > 0)
                    for (var node = rowLeaves[ri].Parent; node is not null; node = node.Parent)
                        groups[node][vi].Add(val);
            }
        }

        _colTotals = new object?[C][];
        _grand = new object?[V];
        if (grandTotal is not null)
        {
            for (int ci = 0; ci < C; ci++)
            {
                _colTotals[ci] = new object?[V];
                for (int vi = 0; vi < V; vi++)
                    _colTotals[ci][vi] = columnTotal[ci][vi].Finalize(Function(_values[vi]));
            }
            for (int vi = 0; vi < V; vi++) _grand[vi] = grandTotal[vi].Finalize(Function(_values[vi]));
        }

        // ── Body rows (row headers with rowspan merging) ──
        if (DrillThrough.HasDelegate)
            _sources = data.Select((item, index) => (positions[index].Row, positions[index].Column, item)).ToArray();
        _bodyRows = new();
        var active = new int[Math.Max(1, _rows.Count)];
        for (int ri = 0; ri < R; ri++)
        {
            var leaf = rowLeaves[ri];
            var path = PathTo(leaf);
            var headers = new List<PivotRowCell>();
            for (int p = 0; p <= leaf.Level; p++)
            {
                if (active[p] > 0) { active[p]--; continue; }
                var node = path[p];
                bool atLeaf = p == leaf.Level;
                int rowspan = RowLeafCount(node);
                int colspan = atLeaf ? (_rows.Count - leaf.Level) : 1;
                headers.Add(new PivotRowCell
                {
                    Subtotals = groups.TryGetValue(node, out var totals)
                        ? totals.Select((value, i) => value.Finalize(Function(_values[i]))).ToArray() : [],
                    Text = node.Field.KeyText(node.Key),
                    RowSpan = rowspan,
                    ColSpan = colspan,
                    Indent = p,
                    HasChildren = !node.IsLeaf,
                    Collapsed = atLeaf && !node.IsLeaf
                    ,
                    PathKey = node.PathKey
                });
                active[p] = rowspan - 1;
            }

            var values = new object?[C * V];
            for (int ci = 0; ci < C; ci++)
                for (int vi = 0; vi < V; vi++)
                    values[ci * V + vi] = cell[ri][ci][vi].Finalize(Function(_values[vi]));

            var rowTotals = new object?[V];
            for (int vi = 0; vi < V; vi++) rowTotals[vi] = rowTotal[ri][vi].Finalize(Function(_values[vi]));

            _bodyRows.Add(new PivotBodyRow
            {
                Headers = headers,
                Values = values,
                RowTotals = rowTotals,
                ChartCategory = ShowChart || DrillThrough.HasDelegate ? string.Join(" / ", path.Select(n => n.Field.KeyText(n.Key))) : ""
            });
        }
    }

    private List<PivotNode<TItem>> BuildLevel(
        IReadOnlyList<TItem> data, IReadOnlyList<int> indices,
        IReadOnlyList<OmniPivotFieldBase<TItem>> fields, int level, string parentKey, PivotNode<TItem>? parent)
    {
        var nodes = new List<PivotNode<TItem>>();
        if (level >= fields.Count) return nodes;
        var field = fields[level];
        var groups = indices.GroupBy(index => field.GetValue(data[index])).OrderBy(g => g.Key, PivotKeyComparer.Instance).ToList();
        if (AllowConfiguration && _sortMeasure is { } measure && _values.Contains(measure) && IsRowAxis(field))
        {
            object? Total(IEnumerable<int> group)
            {
                var accumulator = new PivotAccumulator(Function(measure));
                foreach (var index in group) accumulator.Add(measure.GetValue(data[index]));
                return accumulator.Finalize(Function(measure));
            }
            groups = _descending
                ? groups.OrderByDescending(group => Total(group), PivotKeyComparer.Instance).ToList()
                : groups.OrderBy(group => Total(group), PivotKeyComparer.Instance).ToList();
        }
        foreach (var g in groups)
        {
            var groupIndices = g.ToList();
            // Length framing keeps separators, empty strings and null distinct.
            var segment = g.Key?.ToString();
            var pathKey = segment is null ? parentKey + "-:" : $"{parentKey}{segment.Length}:{segment}";
            var node = new PivotNode<TItem> { Key = g.Key, Field = field, Level = level, Indices = groupIndices, PathKey = pathKey, Parent = parent };
            node.Children = BuildLevel(data, groupIndices, fields, level + 1, pathKey, node);
            nodes.Add(node);
        }
        return nodes;
    }

    private void CollectRowLeaves(PivotNode<TItem> n, List<PivotNode<TItem>> acc)
    {
        if (n.IsLeaf || IsRowCollapsed(n)) acc.Add(n);
        else foreach (var c in n.Children) CollectRowLeaves(c, acc);
    }
    private void CollectColLeaves(PivotNode<TItem> n, List<PivotNode<TItem>> acc)
    {
        if (n.IsLeaf || IsColCollapsed(n)) acc.Add(n);
        else foreach (var c in n.Children) CollectColLeaves(c, acc);
    }

    private int RowLeafCount(PivotNode<TItem> n)
    {
        if (n.IsLeaf || IsRowCollapsed(n)) return 1;
        return n.Children.Sum(RowLeafCount);
    }
    private int ColLeafCount(PivotNode<TItem> n)
    {
        if (n.IsLeaf || IsColCollapsed(n)) return 1;
        return n.Children.Sum(ColLeafCount);
    }

    private void FillColHeaders(PivotNode<TItem> n, int level, int V)
    {
        bool frontier = n.IsLeaf || IsColCollapsed(n);
        _colHeaderRows[level].Add(new PivotColumnCell
        {
            Text = n.Field.KeyText(n.Key),
            ColSpan = (frontier ? 1 : ColLeafCount(n)) * Math.Max(1, V),
            RowSpan = frontier ? (_cols.Count - level) : 1,
            HasChildren = !n.IsLeaf,
            Collapsed = IsColCollapsed(n),
            PathKey = n.PathKey
        });
        if (!frontier) foreach (var c in n.Children) FillColHeaders(c, level + 1, V);
    }

    private static List<PivotNode<TItem>> PathTo(PivotNode<TItem> leaf)
    {
        var list = new List<PivotNode<TItem>>();
        for (var n = leaf; n is not null; n = n.Parent) list.Add(n);
        list.Reverse();
        return list;
    }

    // Orders group keys: nulls last, then natural (IComparable) or string.


    private const int ChartPageSize = 12;
    private int _chartPage;
    private int _chartMeasure;
    private int ChartOffset => Math.Min(_chartPage, Math.Max(0, _bodyRows.Count - 1) / ChartPageSize) * ChartPageSize;
    private int ChartMeasure => Math.Clamp(_chartMeasure, 0, _values.Count - 1);

    private ChartSeries BuildChartSeries(int offset, int measure) => new()
    {
        Type = ChartSeriesType.Column,
        Title = _values[measure].GetTitle(),
        Points = _bodyRows.Skip(offset).Take(ChartPageSize)
            .Where(row => row.RowTotals[measure] is not null)
            .Select(row => new ChartDataPoint
            {
                Category = row.ChartCategory,
                Value = Convert.ToDouble(row.RowTotals[measure], CultureInfo.InvariantCulture)
            }).ToArray()
    };
}
