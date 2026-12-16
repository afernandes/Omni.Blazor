using Omni.Blazor.Models;

namespace Omni.Blazor.Services;

// A message can be submitted multiple times. Each occurrence owns a separate deadline.
internal sealed class NotificationEntry(NotificationMessage message, double duration)
{
    internal NotificationMessage Message { get; } = message;
    internal double Duration { get; } = duration;
    internal CancellationTokenSource? Expiration { get; } = duration > 0 ? new() : null;
}
