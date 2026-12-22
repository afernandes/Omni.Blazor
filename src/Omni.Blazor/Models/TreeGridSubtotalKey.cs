namespace Omni.Blazor.Models;

/// <summary>Branch key, or first sibling key of a group with its grouping field.</summary>
public sealed record TreeGridSubtotalKey(object RowKey, string? GroupField = null);
