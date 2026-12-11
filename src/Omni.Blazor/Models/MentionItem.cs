namespace Omni.Blazor.Models;

/// <summary>Suggestion with a stable backend identity and user-facing label.</summary>
public sealed record MentionItem(string Id, string Label);
