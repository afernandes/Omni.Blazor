using System.Diagnostics;
using Omni.Blazor.Components;
using Omni.Blazor.Models;
using Radzen.Blazor;

namespace GridBrowser;

public partial class Operations
{
    private static readonly Entry[] Rows = Enumerable.Range(1, 100).Reverse().Select(n => new Entry(n)).ToArray();
    private OmniDataGrid<Entry> _omni = null!;
    private RadzenDataGrid<Entry> _radzen = null!;
    private RadzenDataGridColumn<Entry> _number = null!;
    private bool _useOmni = true;
    private int _version;

    private bool _restore;
    private long _start;
    private long _queryStart;
    private int _profileVersion;
    private double _prepareMs;
    private double _rowSpanMs;
    private double _captureMs;
    private double _firstRowMs;
    private int _rendered;

    // Both grids invalidate themselves. Re-rendering the harness here would
    // also pass a new Columns fragment to the grid for the same command.
    protected override bool ShouldRender() => _start == 0;

    private void Reset()
    {
        _start = 0;
        _version++;
    }

    private void Start()
    {
        _queryStart = 0;
        _rendered = 0;
        _captureMs = 0;
        _start = Stopwatch.GetTimestamp();
    }

    private void Publish()
    {
        _start = 0;
        _profileVersion = _version;
    }

    private object ObserveKey(object key)
    {
        if (_start != 0 && _rendered == 0 && _queryStart == 0)
            _queryStart = Stopwatch.GetTimestamp();
        return key;
    }

    private string? ObserveRow(Entry row)
    {
        if (_start == 0) return null;
        var elapsed = Stopwatch.GetElapsedTime(_start).TotalMilliseconds;
        if (++_rendered == 1)
        {
            _prepareMs = _queryStart == 0 ? 0 : Stopwatch.GetElapsedTime(_start, _queryStart).TotalMilliseconds;
            _firstRowMs = elapsed;
        }
        _rowSpanMs = elapsed - _firstRowMs;
        return null;
    }

    private DataGridViewState Capture()
    {
        var state = _omni.CaptureViewState();
        _captureMs = Stopwatch.GetElapsedTime(_start).TotalMilliseconds;
        return state;
    }

    private void Switch()
    {
        _useOmni = !_useOmni;
        Reset();
    }

    private async Task SortAsync()
    {
        Start();
        if (_useOmni && !_restore)
            await _omni.SetSortAsync(nameof(Entry.N), SortDirection.Ascending);
        else if (_useOmni)
            await _omni.ApplyViewStateAsync(Capture() with
            {
                Sort = [new(nameof(Entry.N), SortDirection.Ascending)]
            });
        else
            _radzen.OrderBy(nameof(Entry.N));
    }

    private async Task FilterAsync()
    {
        Start();
        if (_useOmni && !_restore)
            await _omni.SetColumnFilterAsync(nameof(Entry.N), FilterOperator.GreaterThan, "50");
        else if (_useOmni)
            await _omni.ApplyViewStateAsync(Capture() with
            {
                Filters = [new(nameof(Entry.N), FilterOperator.GreaterThan, "50")]
            });
        else
        {
            _number.SetFilterOperator(Radzen.FilterOperator.GreaterThan);
            _number.SetFilterValue(50);
            await _radzen.ApplyFilter(_number);
        }
    }

    private async Task GroupAsync()
    {
        Start();
        if (_useOmni)
            await _omni.GroupByAsync(nameof(Entry.Category));
        else
        {
            _radzen.Groups.Add(new Radzen.GroupDescriptor { Property = nameof(Entry.Category), Title = "Category" });
            await _radzen.Reload();
        }
    }
}
