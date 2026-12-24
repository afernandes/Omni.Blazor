using Microsoft.AspNetCore.Components;
using Omni.Blazor.Components;
using Omni.Blazor.Models;

namespace GridBrowser;

public partial class SessionGrid
{
    [Inject] private SessionStock Stock { get; set; } = null!;
    private static readonly int[] Keys = [1];
    private OmniDataGrid<int> _grid = null!;
    private (int Quantity, int Revision) _snapshot;
    private string _text = "";
    private bool _loseReply;
    private int _calls;

    protected override void OnInitialized() => Refresh();

    private void Refresh() => _snapshot = Stock.Read();

    private async Task StageAsync()
    {
        await _grid.SelectRangeAsync(new(0, 0, 0, 0));
        await _grid.PasteRangeAsync(_text);
    }

    private void Resolve() => _grid.ResolveCellConflict(0, 0, true);

    private async Task LoseReplyAsync()
    {
        _loseReply = true;
        try { await CommitAsync(); }
        finally { _loseReply = false; }
    }

    private async Task CommitAsync()
    {
        await _grid.CommitBatchAsync();
        if (_grid.PendingChanges == 0) Refresh();
    }

    private ValueTask<GridBatchResult> SaveAsync(GridBatchCommit<int> request, CancellationToken token)
    {
        token.ThrowIfCancellationRequested();
        _calls++;
        var result = Stock.Write(request);
        if (_loseReply && result.Status == GridBatchStatus.Committed)
            throw new IOException("Reply lost after commit.");
        return ValueTask.FromResult(result);
    }

    private void Confirm()
    {
        if (_grid.UnconfirmedOperation is Guid id && Stock.Confirm(id) && _grid.ReconcileBatch(id, true))
            Refresh();
    }
}
