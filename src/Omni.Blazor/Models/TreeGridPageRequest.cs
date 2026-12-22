namespace Omni.Blazor.Models;

/// <summary>A sibling page under ParentKey (null for roots), or a depth-first page for export.</summary>
public sealed record TreeGridPageRequest(TreeGridQuery Query, object? ParentKey, int Skip, int Take, bool Export = false);
