namespace Omni.Blazor.Models;

/// <summary>Insert, remove or move one item. A null destination identifies the root collection.</summary>
public sealed record TreeGridChange<TItem>(TreeGridOperation Operation, TItem Item, object? ParentKey = null);
