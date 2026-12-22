namespace Omni.Blazor.Models;

/// <summary>Full remote query, independent of loaded pages, local expansion and virtual scrolling.</summary>
public sealed record TreeGridQuery(string? Search, FilterLogic Logic, IReadOnlyList<TreeGridFilterGroup> Filters,
    IReadOnlyList<SortDescriptor> Sorts, IReadOnlyList<string> Groups);
