namespace Omni.Blazor.Models;

/// <summary>All authorized rows matching Query, except ExcludedKeys. Skip and Top are zero and must be ignored.
/// Reapply authorization, query version and filter validation on the server before any bulk operation.</summary>
public sealed record GridResultSelection<TItem>(
    GridState<TItem> Query,
    long QueryVersion,
    IReadOnlyList<object> ExcludedKeys);
