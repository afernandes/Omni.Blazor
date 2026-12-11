namespace Omni.Blazor.Models;

/// <summary>Lifecycle state of a queued transfer.</summary>
public enum TransferState
{
    /// <summary>Waiting for a worker.</summary>
    Queued,
    /// <summary>The provider is transferring data.</summary>
    Running,
    /// <summary>The provider completed successfully.</summary>
    Completed,
    /// <summary>Cancellation was requested.</summary>
    Canceled,
    /// <summary>The provider failed.</summary>
    Failed
}
