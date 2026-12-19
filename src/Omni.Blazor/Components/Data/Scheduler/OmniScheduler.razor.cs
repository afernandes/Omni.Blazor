using System.Diagnostics.CodeAnalysis;
using Omni.Blazor.Models;

namespace Omni.Blazor.Components;

public partial class OmniScheduler<
    [DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.PublicProperties)] TItem> : IDisposable
{
    private CancellationTokenSource? _load;
    private bool _disposed;

    private async Task InvokeLoadDataAsync()
    {
        if (_disposed || !LoadData.HasDelegate || _selectedView is not { } view) return;

        using var current = new CancellationTokenSource();
        var previous = Interlocked.Exchange(ref _load, current);
        try
        {
            previous?.Cancel();
            if (_disposed || current.IsCancellationRequested) return;
            await LoadData.InvokeAsync(new SchedulerLoadDataEventArgs
            {
                Start = view.StartDate,
                End = view.EndDate,
                View = view,
                CancellationToken = current.Token
            });
        }
        catch (OperationCanceledException) when (current.IsCancellationRequested)
        {
            // The superseded operation owns its token until the callback unwinds.
        }
        finally
        {
            Interlocked.CompareExchange(ref _load, null, current);
        }
    }

    private void CancelLoad() => Interlocked.Exchange(ref _load, null)?.Cancel();

    public void Dispose()
    {
        if (_disposed) return;
        _disposed = true;
        _pendingLoad = false;
        _views.Clear();
        _selectedView = null;
        CancelLoad();
    }
}
