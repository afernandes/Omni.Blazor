using System.Net;

namespace Omni.Blazor.Models;

/// <summary>Opt-in retries for idempotent option reads. One initial call is always made.</summary>
public sealed record OptionRetryPolicy
{
    /// <summary>Additional attempts, clamped to zero through three.</summary>
    public int MaxRetries { get; init; } = 1;

    /// <summary>Initial delay, doubled per retry up to five seconds.</summary>
    public TimeSpan Delay { get; init; } = TimeSpan.FromMilliseconds(200);

    /// <summary>Optional transient error classifier. Cancellation is never retried.</summary>
    public Func<Exception, bool>? ShouldRetry { get; init; }

    internal bool CanRetry(Exception error, int retry) =>
        retry < Math.Clamp(MaxRetries, 0, 3)
        && error is not OperationCanceledException
        && (ShouldRetry?.Invoke(error) ?? error switch
        {
            TimeoutException => true,
            HttpRequestException http => http.StatusCode is null or HttpStatusCode.RequestTimeout
                or HttpStatusCode.TooManyRequests or >= HttpStatusCode.InternalServerError,
            _ => false
        });

    internal TimeSpan DelayFor(int retry) =>
        TimeSpan.FromMilliseconds(Math.Clamp(Delay.TotalMilliseconds * (1 << retry), 0, 5000));
}
