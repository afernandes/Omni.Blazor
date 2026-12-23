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

    private void Reset() => _version++;

    private void Switch()
    {
        _useOmni = !_useOmni;
        Reset();
    }

    private async Task SortAsync()
    {
        if (_useOmni)
            await _omni.ApplyViewStateAsync(_omni.CaptureViewState() with
            {
                Sort = [new(nameof(Entry.N), SortDirection.Ascending)]
            });
        else
            _radzen.OrderBy(nameof(Entry.N));
    }

    private async Task FilterAsync()
    {
        if (_useOmni)
            await _omni.ApplyViewStateAsync(_omni.CaptureViewState() with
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
        if (_useOmni)
            await _omni.GroupByAsync(nameof(Entry.Category));
        else
        {
            _radzen.Groups.Add(new Radzen.GroupDescriptor { Property = nameof(Entry.Category), Title = "Category" });
            await _radzen.Reload();
        }
    }
}
