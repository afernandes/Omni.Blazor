using System.Diagnostics;
using Omni.Blazor.Models;

namespace Omni.Blazor.Services;

// A message can be submitted multiple times. Each occurrence owns a separate deadline.
internal sealed class NotificationEntry(NotificationMessage message, double duration)
{
    internal NotificationMessage Message { get; } = message;
    internal double Duration { get; } = duration;
    internal CancellationTokenSource? Expiration { get; private set; } = duration > 0 ? new() : null;
    internal double Remaining { get; private set; } = duration;
    private long _started = duration > 0 ? Stopwatch.GetTimestamp() : 0;

    // Access serialized by NotificationService. Detach first so a completing
    // delay cannot dismiss a paused or subsequently resumed occurrence.
    internal CancellationTokenSource? Pause()
    {
        var previous = Expiration;
        if (previous is null) return null;
        Expiration = null;
        Remaining = Math.Max(1, Remaining - Stopwatch.GetElapsedTime(_started).TotalMilliseconds);
        return previous;
    }

    internal CancellationTokenSource? Resume()
    {
        if (Duration <= 0 || Expiration is not null) return null;
        _started = Stopwatch.GetTimestamp();
        return Expiration = new CancellationTokenSource();
    }
}
