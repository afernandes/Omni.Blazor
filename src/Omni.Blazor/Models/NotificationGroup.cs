namespace Omni.Blazor.Models;

/// <summary>Ordered category summary with an authoritative unread count across all its pages.</summary>
public sealed record NotificationGroup(string Id, string Title, int UnreadCount);
