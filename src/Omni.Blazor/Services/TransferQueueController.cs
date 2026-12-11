using System.Diagnostics;
using System.Threading.Channels;
using Omni.Blazor.Models;

namespace Omni.Blazor.Services;

/// <summary>Bounded, cancellable transfer queue. The creator owns asynchronous disposal. Retries start a fresh provider attempt.</summary>
public sealed class TransferQueueController : IAsyncDisposable
{
    private readonly object _sync = new();
    private readonly Channel<TransferEntry> _queue;
    private readonly Dictionary<string, TransferEntry> _entries = new(StringComparer.Ordinal);
    private readonly CancellationTokenSource _lifetime = new();
    private readonly Task[] _workers;
    private readonly int _capacity;
    private bool _disposed;
    private Task? _disposeTask;

    /// <summary>Creates a queue retaining at most capacity jobs, with 1–16 workers.</summary>
    public TransferQueueController(int capacity = 50, int concurrency = 2)
    {
        if (capacity is < 1 or > 1000) throw new ArgumentOutOfRangeException(nameof(capacity));
        if (concurrency is < 1 or > 16) throw new ArgumentOutOfRangeException(nameof(concurrency));
        _capacity = capacity;
        _queue = Channel.CreateBounded<TransferEntry>(capacity);
        _workers = Enumerable.Range(0, concurrency).Select(_ => RunWorkerAsync()).ToArray();
    }

    /// <summary>Raised after state changes. UI consumers must marshal to their renderer.</summary>
    public event Action? Changed;
    /// <summary>Immutable snapshot of retained jobs in enqueue order.</summary>
    public IReadOnlyList<TransferSnapshot> Items { get { lock (_sync) return _entries.Values.Select(x => x.Snapshot()).ToArray(); } }

    /// <summary>Enqueues a uniquely identified replayable job; capacity includes completed jobs until removed.</summary>
    public void Enqueue(TransferJob job)
    {
        ArgumentNullException.ThrowIfNull(job);
        ArgumentException.ThrowIfNullOrWhiteSpace(job.Id);
        ArgumentNullException.ThrowIfNull(job.Execute);
        lock (_sync)
        {
            ObjectDisposedException.ThrowIf(_disposed, this);
            if (_entries.Count >= _capacity) throw new InvalidOperationException("Transfer queue capacity reached.");
            if (_entries.ContainsKey(job.Id)) throw new ArgumentException("Transfer IDs must be unique.", nameof(job));
            var entry = new TransferEntry(job);
            _entries.Add(job.Id, entry);
            if (!_queue.Writer.TryWrite(entry)) { _entries.Remove(job.Id); throw new InvalidOperationException("Transfer queue is full."); }
        }
        Raise();
    }

    /// <summary>Requests cancellation; a provider must honor its token before a running job can be retried.</summary>
    public void Cancel(string id)
    {
        CancellationTokenSource? source = null;
        lock (_sync)
        {
            if (_disposed || !_entries.TryGetValue(id, out var entry) || entry.Finished) return;
            if (entry.State == TransferState.Queued) entry.Finished = true;
            entry.State = TransferState.Canceled;
            source = entry.Cancellation;
        }
        try { source?.Cancel(); } catch (ObjectDisposedException) { }
        Raise();
    }

    /// <summary>Restarts a failed or fully canceled job. Partial/resumable semantics belong to the provider.</summary>
    public bool Retry(string id)
    {
        lock (_sync)
        {
            if (_disposed || !_entries.TryGetValue(id, out var previous) || !previous.Snapshot().CanRetry) return false;
            var entry = new TransferEntry(previous.Job);
            if (!_queue.Writer.TryWrite(entry)) return false;
            _entries[id] = entry;
        }
        Raise();
        return true;
    }

    /// <summary>Removes a completed, failed or fully canceled job.</summary>
    public bool Remove(string id)
    {
        lock (_sync)
        {
            if (!_entries.TryGetValue(id, out var entry) || !entry.Finished) return false;
            _entries.Remove(id);
        }
        Raise();
        return true;
    }

    private async Task RunWorkerAsync()
    {
        await foreach (var entry in _queue.Reader.ReadAllAsync())
        {
            CancellationTokenSource source;
            lock (_sync)
            {
                if (_disposed || entry.Finished || !_entries.TryGetValue(entry.Job.Id, out var current) || !ReferenceEquals(current, entry)) continue;
                source = CancellationTokenSource.CreateLinkedTokenSource(_lifetime.Token);
                entry.Cancellation = source;
                entry.State = TransferState.Running;
                entry.ProgressChanged = value => UpdateProgress(entry, value);
            }
            Raise();
            try
            {
                await entry.Job.Execute(entry, source.Token).ConfigureAwait(false);
                lock (_sync) entry.State = source.IsCancellationRequested ? TransferState.Canceled : TransferState.Completed;
            }
            catch (OperationCanceledException) when (source.IsCancellationRequested) { lock (_sync) entry.State = TransferState.Canceled; }
            catch (Exception error) { lock (_sync) { entry.State = TransferState.Failed; entry.Failure = error; } }
            finally
            {
                lock (_sync) { entry.Finished = true; entry.Cancellation = null; entry.ProgressChanged = null; }
                source.Dispose();
                Raise();
            }
        }
    }

    private void UpdateProgress(TransferEntry entry, TransferProgress progress)
    {
        lock (_sync)
        {
            if (_disposed || entry.State != TransferState.Running || progress.CompletedBytes < entry.Progress.CompletedBytes
                || progress.CompletedBytes < 0 || progress.TotalBytes < progress.CompletedBytes) return;
            entry.Progress = progress;
        }
        Raise();
    }

    private void Raise()
    {
        Delegate[] callbacks;
        lock (_sync) callbacks = _disposed ? [] : Changed?.GetInvocationList() ?? [];
        foreach (Action callback in callbacks)
        {
            try { callback(); }
            catch (Exception error) { Trace.TraceError("Transfer queue observer failed: {0}", error); }
        }
    }

    /// <inheritdoc />
    public ValueTask DisposeAsync()
    {
        TaskCompletionSource completion;
        lock (_sync)
        {
            if (_disposeTask is not null) return new(_disposeTask);
            _disposed = true;
            Changed = null;
            completion = new(TaskCreationOptions.RunContinuationsAsynchronously);
            _disposeTask = completion.Task;
        }
        Utilities.TaskObserver.Observe(DisposeCoreAsync(completion), operation: "TransferQueueController.Dispose");
        return new(completion.Task);
    }

    private async Task DisposeCoreAsync(TaskCompletionSource completion)
    {
        try
        {
            _queue.Writer.TryComplete();
            Exception? cancellationError = null;
            try { _lifetime.Cancel(); }
            catch (Exception error) { cancellationError = error; }
            await Task.WhenAll(_workers).ConfigureAwait(false);
            lock (_sync) _entries.Clear();
            if (cancellationError is not null) throw cancellationError;
            completion.TrySetResult();
        }
        catch (Exception error) { completion.TrySetException(error); }
        finally { _lifetime.Dispose(); }
    }
}
