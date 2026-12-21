using Microsoft.AspNetCore.Components;
using Omni.Blazor.Models;

namespace Omni.Blazor.Components;

public partial class OmniPivotGrid<TItem>
{
    /// <summary>Optional cancellable provider of pre-aggregated matrices. Replaces local Data/dimension processing.</summary>
    [Parameter] public Func<PivotAggregateRequest, CancellationToken, ValueTask<PivotAggregatePage>>? AggregateProvider { get; set; }
    /// <summary>Maximum remote page size, from 1 to 1,000. Default 50.</summary>
    [Parameter] public int AggregatePageSize { get; set; } = 50;
    /// <summary>Maximum remote aggregate columns. Default 256.</summary>
    [Parameter] public int MaxAggregateColumns { get; set; } = 256;
    /// <summary>Diagnostic callback for failed remote aggregation or local numeric overflow. UI messages remain localized.</summary>
    [Parameter] public EventCallback<Exception> AggregationFailed { get; set; }

    private readonly ItemsProviderCoordinator<PivotAggregatePage> _aggregateRequests = new();
    private readonly List<(string? Parent, int Page)> _aggregateParents = [];
    private PivotAggregatePage? _aggregatePage;
    private string? _aggregateParent;
    private int _aggregatePageIndex;
    private long _aggregateVersion;
    private bool _aggregateLoading, _aggregateError, _aggregateDisposed;

    protected override void OnInitialized()
    {
        base.OnInitialized();
        RegisterParameter<(Delegate?, int, int, int, int)>(nameof(AggregateProvider))
            .WithParameter(() => (AggregateProvider, AggregatePageSize, MaxAggregateColumns, MaxCells, MaxDimensions))
            .WithChangeHandler(async _ =>
            {
                _aggregateParents.Clear();
                _aggregateParent = null;
                _aggregatePageIndex = 0;
                await RefreshAggregatesAsync();
            }).Attach();
    }

    /// <summary>Reloads the current remote matrix page. Newer requests supersede older ones.</summary>
    public async Task RefreshAggregatesAsync(CancellationToken cancellationToken = default)
    {
        if (_aggregateDisposed) return;
        long version = ++_aggregateVersion;
        _aggregateRequests.CancelCurrent();
        _aggregatePage = null;
        _aggregateError = false;
        var provider = AggregateProvider;
        if (provider is null) { _aggregateLoading = false; StateHasChanged(); return; }
        if (AggregatePageSize is < 1 or > 1000 || MaxAggregateColumns is < 1 or > 10000 || MaxCells < 1 || MaxDimensions < 1)
            throw new InvalidOperationException("Invalid remote pivot limits.");
        var request = new PivotAggregateRequest(_aggregateParent, checked(_aggregatePageIndex * AggregatePageSize), AggregatePageSize, MaxAggregateColumns, MaxCells)
        {
            Configuration = CurrentConfiguration()
        };
        _aggregateLoading = true;
        StateHasChanged();
        try
        {
            var response = await _aggregateRequests.LoadAsync(async (_, token) => new([await provider(request, token)], 1), new(null, 0, 1), TimeSpan.Zero, cancellationToken);
            if (_aggregateDisposed || version != _aggregateVersion || response is null) return;
            var page = response.Items[0];
            if (page.Columns.Count > request.MaxColumns || page.Rows.Count > request.Take || (long)page.Columns.Count * page.Rows.Count > request.MaxCells
                || page.TotalCount < page.Rows.Count || page.TotalCount < 0
                || page.Columns.Any(x => string.IsNullOrWhiteSpace(x.Id)) || page.Columns.Select(x => x.Id).Distinct(StringComparer.Ordinal).Count() != page.Columns.Count
                || page.Rows.Any(x => string.IsNullOrWhiteSpace(x.Id) || x.Values.Count != page.Columns.Count)
                || page.Rows.Select(x => x.Id).Distinct(StringComparer.Ordinal).Count() != page.Rows.Count)
                throw new InvalidOperationException("The aggregate provider returned an invalid or oversized matrix.");
            _remoteChartPage = 0;
            _aggregatePage = new(Array.AsReadOnly(page.Columns.ToArray()), Array.AsReadOnly(page.Rows.Select(x => x with { Values = Array.AsReadOnly(x.Values.ToArray()) }).ToArray()), page.TotalCount);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested || version != _aggregateVersion || _aggregateDisposed) { }
        catch (Exception error)
        {
            if (!_aggregateDisposed && version == _aggregateVersion) { _aggregateError = true; await AggregationFailed.InvokeAsync(error); }
        }
        finally { if (!_aggregateDisposed && version == _aggregateVersion) { _aggregateLoading = false; StateHasChanged(); } }
    }

    private async Task DrillAggregateAsync(PivotAggregateRow row)
    {
        if (_aggregateLoading || !row.HasChildren || !AllowDrillDown || _aggregateParents.Count >= MaxDimensions) return;
        _aggregateParents.Add((_aggregateParent, _aggregatePageIndex));
        _aggregateParent = row.Id;
        _aggregatePageIndex = 0;
        await RefreshAggregatesAsync();
    }

    private async Task BackAggregateAsync()
    {
        if (_aggregateLoading || _aggregateParents.Count == 0) return;
        (_aggregateParent, _aggregatePageIndex) = _aggregateParents[^1];
        _aggregateParents.RemoveAt(_aggregateParents.Count - 1);
        await RefreshAggregatesAsync();
    }

    private async Task ChangeAggregatePageAsync(int delta)
    {
        if (_aggregateLoading || _aggregatePage is null) return;
        int next = _aggregatePageIndex + delta;
        if (next < 0 || (long)next * AggregatePageSize >= _aggregatePage.TotalCount) return;
        _aggregatePageIndex = next;
        await RefreshAggregatesAsync();
    }

    /// <summary>Cancels pending remote aggregation.</summary>
    public void Dispose() { _aggregateDisposed = true; _aggregateRequests.Dispose(); }
}
