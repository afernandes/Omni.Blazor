namespace Omni.Blazor.Models;

/// <summary>Conflict rows are current server copies. Unavailable means the write definitely did not occur.</summary>
public sealed record TreeGridCommitResult<TItem>(TreeGridCommitStatus Status, string? Message = null,
    IReadOnlyList<TItem>? Conflicts = null, IReadOnlyList<TreeGridIssue>? Issues = null);
