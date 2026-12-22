namespace Omni.Blazor.Models;

/// <summary>Unknown requires reconciliation. Unavailable guarantees no write occurred.</summary>
public enum GridBatchStatus
{
    Unknown,
    Committed,
    Rejected,
    Conflict,
    Unavailable
}
