namespace Omni.Blazor.Models;

/// <summary>A durable notification whose read state is authoritative on the provider.</summary>
public sealed record NotificationItem(string Id, string Title, string? Body, DateTimeOffset CreatedAt, bool IsRead = false, string? Href = null)
{
    /// <summary>Optional Omni icon name, overriding the severity icon.</summary>
    public string? Icon { get; init; }

    /// <summary>Persistent event severity. Null gives a neutral presentation.</summary>
    public NotificationSeverity? Severity { get; init; }

    /// <summary>Ordered actions. The first available action is displayed inline.</summary>
    public IReadOnlyList<NotificationAction> Actions { get; init; } = [];
}
