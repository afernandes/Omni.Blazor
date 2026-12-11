using Omni.Blazor.Models;

namespace Omni.Blazor.Services;

internal sealed class TransferEntry(TransferJob job) : IProgress<TransferProgress>
{
    public TransferJob Job { get; } = job;
    public TransferState State { get; set; }
    public TransferProgress Progress { get; set; }
    public Exception? Failure { get; set; }
    public bool Finished { get; set; }
    public CancellationTokenSource? Cancellation { get; set; }
    public Action<TransferProgress>? ProgressChanged { get; set; }
    public void Report(TransferProgress value) => ProgressChanged?.Invoke(value);
    public TransferSnapshot Snapshot() => new(Job.Id, Job.Name, State, Progress.CompletedBytes, Progress.TotalBytes,
        Finished && State is TransferState.Canceled or TransferState.Failed, Failure);
}
