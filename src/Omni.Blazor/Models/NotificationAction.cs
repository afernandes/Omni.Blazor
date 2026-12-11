namespace Omni.Blazor.Models;

/// <summary>A contextual command or navigation link. Only commands explicitly marked retryable offer retry after failure.</summary>
public sealed record NotificationAction(string Id, string Label, string? Href = null, bool CanRetry = false);
