using Microsoft.Extensions.Logging;
using Omni.Blazor.Models;
using Omni.Blazor.Utilities;

namespace Omni.Blazor.Services;

/// <summary>
/// Stores toast notifications for the current scope and coordinates their expiration.
/// </summary>
public class NotificationService : IDisposable
{
    private readonly object _sync = new();
    private readonly List<NotificationEntry> _entries = [];
    private NotificationEntry[]? _visible;
    internal IReadOnlyList<NotificationEntry> Entries
    {
        get
        {
            lock (_sync) return _visible ??= [.. _entries];
        }
    }

    private readonly ILogger<NotificationService>? _logger;
    private NotificationMessage[]? _snapshot;
    private int _position = (int)NotificationPosition.TopRight;
    private int _disposeState;

    /// <summary>
    /// Initializes a new notification service.
    /// </summary>
    public NotificationService()
    {
    }

    /// <summary>
    /// Initializes a new notification service with background-error logging.
    /// </summary>
    public NotificationService(ILogger<NotificationService> logger)
    {
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    /// <summary>
    /// Gets a stable snapshot of the active notifications.
    /// </summary>
    public IReadOnlyList<NotificationMessage> Messages
    {
        get
        {
            lock (_sync) return _snapshot ??= _entries.Select(entry => entry.Message).ToArray();
        }
    }

    /// <summary>
    /// Gets or sets where notifications are rendered.
    /// </summary>
    public NotificationPosition Position
    {
        get => (NotificationPosition)Volatile.Read(ref _position);
        set
        {
            if (Interlocked.Exchange(ref _position, (int)value) == (int)value) return;
            lock (_sync)
            {
                if (_entries.Count == 0) return;
            }

            OnChange?.Invoke();
        }
    }

    /// <summary>
    /// Raised after the observable notification state changes.
    /// </summary>
    public event Action? OnChange;

    /// <summary>
    /// Adds a notification and schedules its expiration when a positive duration is configured.
    /// </summary>
    public void Notify(NotificationMessage message)
    {
        ArgumentNullException.ThrowIfNull(message);

        var duration = message.Duration;
        if (!double.IsFinite(duration) || duration > uint.MaxValue - 1)
            throw new ArgumentOutOfRangeException(nameof(message), duration, "Invalid notification duration.");

        NotificationEntry entry;
        CancellationTokenSource? expiration;
        lock (_sync)
        {
            ThrowIfDisposed();
            entry = new NotificationEntry(message, duration);
            expiration = entry.Expiration;
            _entries.Add(entry);
            InvalidateSnapshots();
        }

        if (expiration is not null)
            TaskObserver.Observe(ExpireAsync(entry, expiration, duration), operation: "NotificationService.Expire");

        OnChange?.Invoke();
    }

    /// <summary>
    /// Adds a notification from its common values.
    /// </summary>
    public void Notify(
        NotificationSeverity severity,
        string? summary,
        string? detail = null,
        double duration = 4000)
        => Notify(new NotificationMessage
        {
            Severity = severity,
            Summary = summary,
            Detail = detail,
            Duration = duration
        });

    /// <summary>
    /// Adds an informational notification.
    /// </summary>
    public void Info(string summary, string? detail = null, double duration = 4000)
        => Notify(NotificationSeverity.Info, summary, detail, duration);

    /// <summary>
    /// Adds a success notification.
    /// </summary>
    public void Success(string summary, string? detail = null, double duration = 4000)
        => Notify(NotificationSeverity.Success, summary, detail, duration);

    /// <summary>
    /// Adds a warning notification.
    /// </summary>
    public void Warning(string summary, string? detail = null, double duration = 4500)
        => Notify(NotificationSeverity.Warning, summary, detail, duration);

    /// <summary>
    /// Adds an error notification.
    /// </summary>
    public void Error(string summary, string? detail = null, double duration = 6000)
        => Notify(NotificationSeverity.Error, summary, detail, duration);

    /// <summary>
    /// Removes one occurrence of a notification.
    /// </summary>
    public void Remove(NotificationMessage message)
    {
        ArgumentNullException.ThrowIfNull(message);

        RemoveCore(message, null);
    }

    internal void Dismiss(NotificationEntry entry) => RemoveCore(entry.Message, entry);

    private void RemoveCore(NotificationMessage message, NotificationEntry? occurrence)
    {
        lock (_sync)
        {
            ThrowIfDisposed();
            occurrence ??= _entries.Find(entry => ReferenceEquals(entry.Message, message));
            if (occurrence is null || !_entries.Remove(occurrence)) return;
            InvalidateSnapshots();
        }

        CancelSafely(occurrence.Expiration);
        try
        {
            message.OnClose?.Invoke(message);
        }
        finally
        {
            OnChange?.Invoke();
        }
    }

    /// <summary>
    /// Removes all notifications and cancels their pending expirations.
    /// </summary>
    public void Clear()
    {
        CancellationTokenSource[] expirationSources;
        lock (_sync)
        {
            ThrowIfDisposed();
            expirationSources = DrainExpirations();
            InvalidateSnapshots();
        }

        Cancel(expirationSources);
        OnChange?.Invoke();
    }

    /// <inheritdoc />
    public void Dispose()
    {
        if (Interlocked.Exchange(ref _disposeState, 1) != 0)
        {
            return;
        }

        CancellationTokenSource[] expirationSources;
        lock (_sync)
        {
            expirationSources = DrainExpirations();
            InvalidateSnapshots();
            OnChange = null;
        }

        Cancel(expirationSources);
        GC.SuppressFinalize(this);
    }

    internal void SetPaused(NotificationEntry entry, bool paused)
    {
        if (entry.Duration <= 0) return;
        double remaining;
        CancellationTokenSource? source;
        lock (_sync)
        {
            if (_disposeState != 0 || !_entries.Contains(entry)) return;
            source = paused ? entry.Pause() : entry.Resume();
            remaining = entry.Remaining;
        }

        if (source is null) return;
        if (paused) CancelSafely(source);
        else TaskObserver.Observe(ExpireAsync(entry, source, remaining), operation: "NotificationService.Resume");
    }

    private async Task ExpireAsync(
        NotificationEntry entry,
        CancellationTokenSource expirationSource,
        double remaining)
    {
        try
        {
            await Task.Delay(
                TimeSpan.FromMilliseconds(remaining),
                expirationSource.Token).ConfigureAwait(false);

            var removed = false;
            lock (_sync)
            {
                if (_disposeState == 0 && ReferenceEquals(entry.Expiration, expirationSource) && _entries.Remove(entry))
                {
                    InvalidateSnapshots();
                    removed = true;
                }
            }

            if (removed)
            {
                try
                {
                    entry.Message.OnClose?.Invoke(entry.Message);
                }
                finally
                {
                    foreach (var observer in Delegate.EnumerateInvocationList(OnChange))
                    {
                        try
                        {
                            observer();
                        }
                        catch (Exception exception)
                        {
                            LogExpirationFailure(exception);
                        }
                    }
                }
            }
        }
        catch (OperationCanceledException) when (expirationSource.IsCancellationRequested)
        {
        }
        catch (Exception exception)
        {
            LogExpirationFailure(exception);
        }
        finally
        {
            expirationSource.Dispose();
        }
    }

    private void LogExpirationFailure(Exception exception)
    {
        const string message = "An exception occurred while expiring a notification.";
        if (_logger is not null) _logger.LogError(exception, message);
        else System.Diagnostics.Trace.TraceError("{0} {1}", message, exception);
    }

    private CancellationTokenSource[] DrainExpirations()
    {
        var sources = _entries.Select(entry => entry.Expiration).OfType<CancellationTokenSource>().ToArray();
        _entries.Clear();
        return sources;
    }

    private static void Cancel(CancellationTokenSource[] sources)
    {
        foreach (var source in sources)
        {
            CancelSafely(source);
        }
    }

    private static void CancelSafely(CancellationTokenSource? source)
    {
        if (source is null) return;

        try
        {
            source.Cancel();
        }
        catch (ObjectDisposedException)
        {
            // The expiration task owns disposal and may have completed concurrently.
        }
    }

    private void InvalidateSnapshots()
    {
        // Materialize each view only when requested. Published arrays remain stable.
        _visible = null;
        _snapshot = null;
    }

    private void ThrowIfDisposed() => ObjectDisposedException.ThrowIf(_disposeState != 0, this);
}
