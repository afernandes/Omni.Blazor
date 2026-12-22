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

    /// <summary>Full-query branch and group totals. Use the first sibling in server order for a group.</summary>
    [Parameter] public Func<TreeGridQuery, CancellationToken, ValueTask<IReadOnlyDictionary<TreeGridSubtotalKey, TreeGridSummary>>>? SubtotalProvider { get; set; }

    private Dictionary<TreeGridSubtotalKey, TreeGridSummary> _subtotals = [];

    private static bool ValidSummary(TreeGridSummary result) => result.Count == 0 ? result == default :
        result.Count > 0 && result.Minimum is not null && result.Maximum is not null && result.Minimum <= result.Maximum;

    private CancellationTokenSource? _summaryRequest;
    private bool _summaryPending;
    private bool _summaryFailed;

    private void InvalidateSummary()
    {
        var previous = _summaryRequest;
        _summaryRequest = null;
        _subtotals.Clear();
        _summaryPending = (SummaryProvider is not null || SubtotalProvider is not null) && !IsDisposed;
        _summaryFailed = false;
        RemoteSummary = null;
        previous?.Cancel();
    }

    private async Task LoadSummaryAsync()
    {
        if (IsDisposed || !_summaryPending) return;
        _summaryPending = false;
        using var source = new CancellationTokenSource();
        _summaryRequest = source;
        try
        {
            var query = CaptureQuery();
            var subtotals = SubtotalProvider;
            if (SummaryProvider is { } provider)
            {
                var result = await provider(query, source.Token);
                if (source.IsCancellationRequested || IsDisposed || _summaryRequest != source) return;
                if (!ValidSummary(result)) throw new InvalidOperationException("Invalid remote tree aggregate.");
                RemoteSummary = result;
            }
            if (subtotals is not null)
            {
                var totals = await subtotals(query, source.Token);
                if (source.IsCancellationRequested || IsDisposed || _summaryRequest != source) return;
                if (totals.Count > 100000 || totals.Any(pair => pair.Key.RowKey is null || !ValidSummary(pair.Value)))
                    throw new InvalidOperationException("Invalid remote subtotals.");
                _subtotals = new(totals);
            }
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
