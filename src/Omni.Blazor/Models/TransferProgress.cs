namespace Omni.Blazor.Models;

/// <summary>Measured transfer progress. A null total means the total is unknown.</summary>
public readonly record struct TransferProgress(long CompletedBytes, long? TotalBytes = null);
