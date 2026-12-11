namespace Omni.Blazor.Models;

/// <summary>Immutable transfer status. Failure is diagnostic information and must not be displayed verbatim.</summary>
public sealed record TransferSnapshot(string Id, string Name, TransferState State, long CompletedBytes, long? TotalBytes, bool CanRetry, Exception? Failure = null);
