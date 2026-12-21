namespace Omni.Blazor.Models;

/// <summary>One row in the full remote preorder sequence. The root level is zero.</summary>
public sealed record TreeGridExportRow<TItem>(TItem Item, int Level);
