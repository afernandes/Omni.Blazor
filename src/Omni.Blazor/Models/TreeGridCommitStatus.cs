namespace Omni.Blazor.Models;

/// <summary>Only Committed confirms persistence. Unknown requires explicit reconciliation.</summary>
public enum TreeGridCommitStatus
{
    Unknown,
    Committed,
    Rejected,
    Conflict,
    Unavailable
}
