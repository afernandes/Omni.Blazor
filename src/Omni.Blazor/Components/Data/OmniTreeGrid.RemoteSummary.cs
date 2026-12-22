using Microsoft.AspNetCore.Components;
using Omni.Blazor.Models;

namespace Omni.Blazor.Components;

public partial class OmniTreeGrid<TItem>
{
    /// <summary>Compute the grand total on the provider's full query. Local branch summaries remain view-scoped.</summary>
    [Parameter] public Func<TreeGridQuery, CancellationToken, ValueTask<TreeGridSummary>>? SummaryProvider { get; set; }

    /// <summary>Change this value when external constraints or remote data change.</summary>
    [Parameter] public long SummaryVersion { get; set; }

    /// <summary>Latest completed provider total. Null while loading or after failure.</summary>
    public TreeGridSummary? RemoteSummary { get; private set; }

    private CancellationTokenSource? _summaryRequest;
    private bool _summaryPending;
    private bool _summaryFailed;

    private void InvalidateSummary()
    {
        var previous = _summaryRequest;
        _summaryRequest = null;
        _summaryPending = SummaryProvider is not null && !IsDisposed;
        _summaryFailed = false;
        RemoteSummary = null;
        previous?.Cancel();
    }

    private async Task LoadSummaryAsync()
    {
        if (IsDisposed || !_summaryPending || SummaryProvider is not { } provider) return;
        _summaryPending = false;
        using var source = new CancellationTokenSource();
        _summaryRequest = source;
        try
        {
            var query = new TreeGridQuery(_query, _logic, _criteria.Select(CopyGroup).ToArray(),
                _sorts.ToArray(), _groups.ToArray());
            var result = await provider(query, source.Token);
            if (source.IsCancellationRequested || IsDisposed || _summaryRequest != source) return;
            if (result.Count < 0 || (result.Count == 0 ? result != default :
                result.Minimum is null || result.Maximum is null || result.Minimum > result.Maximum))
                throw new InvalidOperationException("Invalid remote tree aggregate.");
            RemoteSummary = result;
        }
        catch (OperationCanceledException) when (source.IsCancellationRequested) { }
        catch (Exception error)
        {
            if (_summaryRequest != source || IsDisposed) return;
            _summaryFailed = true;
            await NotifyLoadFailedAsync(error);
        }
        finally
        {
            if (_summaryRequest == source && !IsDisposed)
            {
                _summaryRequest = null;
                StateHasChanged();
            }
        }
    }
}
