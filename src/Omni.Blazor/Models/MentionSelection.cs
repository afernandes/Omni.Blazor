namespace Omni.Blazor.Models;

/// <summary>Stable mention identity and its current UTF-16 span in the bound text.</summary>
public sealed record MentionSelection(string Id, string Label, int Start, int Length);
